// Device attestation for sensitive actions (guest account creation, opening
// the 4X map, event trades once those exist). The server issues a single-use
// challenge bound to account + action; the client returns either a Google Play
// Integrity verdict or an Apple App Attest assertion over that challenge.
// Every check fails closed. See SECURITY.md for the rollout and key setup.
import { createHash, createPublicKey, createVerify, randomBytes, timingSafeEqual, X509Certificate } from 'node:crypto';
import { createBreaker } from './breaker.mjs';
import { ensureSchema } from './schema.mjs';

const sha256 = (...parts) => { const h = createHash('sha256'); for (const p of parts) h.update(p); return h.digest(); };
const b64url = bytes => Buffer.from(bytes).toString('base64url');
const same = (a, b) => a.length === b.length && timingSafeEqual(a, b);
export const ACTIONS = new Set(['guest_create', 'map_unlock', 'event_trade']);
const CHALLENGE_MS = 120000;

// ---- Minimal CBOR (RFC 8949) for App Attest: maps, arrays, byte/text strings, unsigned ints.
export function decodeCbor(buffer) {
  let pos = 0;
  const need = n => { if (pos + n > buffer.length) throw Error('CBOR truncated'); };
  function length(info) {
    if (info < 24) return info;
    const size = {24:1, 25:2, 26:4, 27:8}[info];
    if (!size) throw Error('CBOR length');
    need(size);
    const value = size === 8 ? Number(buffer.readBigUInt64BE(pos)) : buffer.readUIntBE(pos, size);
    pos += size;
    if (!Number.isSafeInteger(value)) throw Error('CBOR length');
    return value;
  }
  function item(depth) {
    if (depth > 8) throw Error('CBOR depth');
    need(1);
    const head = buffer[pos++], major = head >> 5, n = length(head & 31);
    if (major === 0) return n;
    if (major === 2 || major === 3) {
      need(n);
      const bytes = buffer.subarray(pos, pos += n);
      return major === 2 ? Buffer.from(bytes) : bytes.toString('utf8');
    }
    if (major === 4) { if (n > 64) throw Error('CBOR size'); return Array.from({length:n}, () => item(depth + 1)); }
    if (major === 5) {
      if (n > 64) throw Error('CBOR size');
      const map = new Map();
      for (let i = 0; i < n; i++) { const k = item(depth + 1); map.set(k, item(depth + 1)); }
      return map;
    }
    throw Error('CBOR type');
  }
  const value = item(0);
  if (pos !== buffer.length) throw Error('CBOR trailing');
  return value;
}

function authData(bytes) {
  if (!Buffer.isBuffer(bytes) || bytes.length < 37) throw Error('authData');
  const out = { rpIdHash: bytes.subarray(0, 32), flags: bytes[32], counter: bytes.readUInt32BE(33) };
  if (bytes.length > 37) {
    if (bytes.length < 55) throw Error('authData');
    out.aaguid = bytes.subarray(37, 53);
    const idLength = bytes.readUInt16BE(53);
    if (bytes.length < 55 + idLength) throw Error('authData');
    out.credentialId = bytes.subarray(55, 55 + idLength);
  }
  return out;
}

// ---- Challenges: random, single use, bound to one account and one action.
export function challenges({ now = Date.now, ttl = CHALLENGE_MS, perAccount = 4 } = {}) {
  const open = new Map();
  const sweep = () => { const t = now(); for (const [k, v] of open) if (v.expires <= t) open.delete(k); };
  return {
    issue(accountId, action) {
      if (!ACTIONS.has(action)) throw Error('Unknown action');
      sweep();
      let held = 0;
      for (const v of open.values()) if (v.accountId === accountId) held++;
      if (held >= perAccount) throw Error('Too many challenges');
      const nonce = b64url(randomBytes(32));
      open.set(nonce, { accountId, action, expires: now() + ttl });
      return nonce;
    },
    // Consumes the challenge whether or not the evidence later verifies.
    take(nonce, accountId, action) {
      const entry = typeof nonce === 'string' ? open.get(nonce) : undefined;
      if (entry) open.delete(nonce);
      return !!entry && entry.expires > now() && entry.accountId === accountId && entry.action === action;
    },
    get size() { return open.size; },
  };
}

// Play Integrity standard requests carry `requestHash`; the client must set it
// to bindingHash(). Classic requests carry the nonce itself.
export const bindingHash = (accountId, action, nonce) => b64url(sha256(`dravio-attest-v1|${accountId}|${action}|${nonce}`));

// `payload` is the decoded tokenPayloadExternal from decodeIntegrityToken.
export function checkPlayIntegrity(payload, { accountId, action, nonce }, policy, now = Date.now()) {
  const req = payload?.requestDetails, app = payload?.appIntegrity, device = payload?.deviceIntegrity;
  if (!req || !app || !device) return 'missing verdict';
  if (req.requestPackageName !== policy.packageName || app.packageName !== policy.packageName) return 'package';
  const bound = req.requestHash !== undefined
    ? req.requestHash === bindingHash(accountId, action, nonce) : req.nonce === nonce;
  if (!bound) return 'binding';
  const at = Number(req.timestampMillis);
  if (!Number.isFinite(at) || Math.abs(now - at) > CHALLENGE_MS) return 'stale';
  if (app.appRecognitionVerdict !== 'PLAY_RECOGNIZED') return 'app';
  if (!Array.isArray(app.certificateSha256Digest) ||
      !app.certificateSha256Digest.some(d => policy.certificateDigests.includes(d))) return 'signing certificate';
  const labels = device.deviceRecognitionVerdict;
  const required = policy.strongIntegrity ? 'MEETS_STRONG_INTEGRITY' : 'MEETS_DEVICE_INTEGRITY';
  if (!Array.isArray(labels) || !labels.includes(required)) return 'device';
  if (policy.requireLicensed && payload.accountDetails?.appLicensingVerdict !== 'LICENSED') return 'license';
  return null;
}

// Server-side decode. `accessToken()` returns an OAuth token for a service
// account with the Play Integrity API scope (workload identity or a KMS-held
// key, never a key file in the repo).
// Google outages fail fast through the breaker instead of holding every
// login for the full timeout; the caller still fails closed.
export function playIntegrityDecoder({ packageName, accessToken, fetch = globalThis.fetch,
  breaker = createBreaker('play-integrity') }) {
  const call = async token => {
    const res = await fetch(`https://playintegrity.googleapis.com/v1/${encodeURIComponent(packageName)}:decodeIntegrityToken`, {
      method: 'POST', signal: AbortSignal.timeout(5000),
      headers: { Authorization: 'Bearer ' + await accessToken(), 'Content-Type': 'application/json' },
      body: JSON.stringify({ integrity_token: token }),
    });
    // 400 is a bad token from one client, not an unhealthy service: it must
    // not trip the breaker for everyone else.
    if (res.status === 400) return { rejected: 'Integrity decode 400' };
    if (!res.ok) throw Error('Integrity decode ' + res.status);
    return { payload: (await res.json()).tokenPayloadExternal };
  };
  return async token => {
    if (typeof token !== 'string' || token.length > 16384) throw Error('Integrity token');
    const r = await breaker.run(() => call(token));
    if (r.rejected) throw Error(r.rejected);
    return r.payload;
  };
}

// ---- App Attest key registration (attestation object), per Apple's
// "Validating apps that connect to your server". `root` is the Apple App
// Attestation Root CA, loaded from a pinned file by the operator.
const NONCE_OID = Buffer.from('06092a864886f763640802', 'hex'); // 1.2.840.113635.100.8.2
const AAGUID_PROD = Buffer.from('appattest\0\0\0\0\0\0\0'), AAGUID_DEV = Buffer.from('appattestdevelop');

function certificateNonce(der) {
  const at = der.indexOf(NONCE_OID);
  if (at < 0) return null;
  // extnValue OCTET STRING { SEQUENCE { [1] { OCTET STRING(32) nonce } } }
  const tail = der.subarray(at + NONCE_OID.length, at + NONCE_OID.length + 64);
  const marker = tail.indexOf(Buffer.from([0x04, 0x20]), 6);
  return marker < 0 || marker + 34 > tail.length ? null : tail.subarray(marker + 2, marker + 34);
}

export function verifyAppAttestation({ attestation, keyId, challenge, appId, root, development = false, now = new Date() }) {
  const object = decodeCbor(attestation);
  if (!(object instanceof Map) || object.get('fmt') !== 'apple-appattest') throw Error('format');
  const statement = object.get('attStmt'), data = object.get('authData');
  const chain = statement instanceof Map ? statement.get('x5c') : null;
  if (!Array.isArray(chain) || chain.length !== 2 || !Buffer.isBuffer(data)) throw Error('statement');
  const [leaf, intermediate] = chain.map(der => new X509Certificate(der));
  for (const cert of [leaf, intermediate]) {
    if (new Date(cert.validFrom) > now || new Date(cert.validTo) < now) throw Error('certificate date');
  }
  if (!leaf.verify(intermediate.publicKey) || !intermediate.verify(root.publicKey) ||
      !intermediate.checkIssued(root) || !leaf.checkIssued(intermediate)) throw Error('certificate chain');
  const nonce = sha256(data, sha256(challenge));
  const embedded = certificateNonce(leaf.raw);
  if (!embedded || !same(embedded, nonce)) throw Error('nonce');
  const point = leaf.publicKey.export({ format: 'der', type: 'spki' }).subarray(-65);
  const id = Buffer.from(keyId, 'base64');
  if (!same(sha256(point), id)) throw Error('key id');
  const parsed = authData(data);
  if (!same(parsed.rpIdHash, sha256(appId)) || parsed.counter !== 0) throw Error('authData');
  if (!parsed.aaguid || !same(parsed.aaguid, development ? AAGUID_DEV : AAGUID_PROD)) throw Error('environment');
  if (!parsed.credentialId || !same(parsed.credentialId, id)) throw Error('credential');
  return { publicKey: leaf.publicKey.export({ format: 'pem', type: 'spki' }), counter: 0 };
}

// ---- App Attest assertion for each later sensitive action.
export function verifyAppAssertion({ assertion, clientData, publicKey, counter, appId }) {
  const object = decodeCbor(assertion);
  const signature = object instanceof Map ? object.get('signature') : null;
  const data = object instanceof Map ? object.get('authenticatorData') : null;
  if (!Buffer.isBuffer(signature) || !Buffer.isBuffer(data)) throw Error('assertion');
  const nonce = sha256(data, sha256(clientData));
  const verify = createVerify('sha256');
  verify.update(nonce);
  if (!verify.verify(createPublicKey(publicKey), signature)) throw Error('signature');
  const parsed = authData(data);
  if (!same(parsed.rpIdHash, sha256(appId))) throw Error('app id');
  if (!(parsed.counter > counter)) throw Error('counter');
  return { counter: parsed.counter };
}

// The challenge text the client signs (App Attest clientData) or hashes into
// requestHash (Play Integrity). Account and action are inside the signature.
export const clientData = (accountId, action, nonce) => Buffer.from(`dravio-attest-v1|${accountId}|${action}|${nonce}`);

export async function ensureDeviceKeys(pool) {
  await ensureSchema(pool, `CREATE TABLE IF NOT EXISTS dravio_device_keys (
    realm_id text NOT NULL, account_id uuid NOT NULL, key_id text NOT NULL,
    public_key text NOT NULL, counter bigint NOT NULL CHECK (counter >= 0),
    created_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (realm_id, account_id, key_id),
    FOREIGN KEY (realm_id, account_id) REFERENCES dravio_profiles)`);
}

// One gate for all sensitive actions. `mode` off|monitor|enforce: monitor
// reports failures without blocking so a rollout can measure false positives.
export function attestationGate({ pool, realmId, mode = 'off', android, ios, store = challenges(), report = () => {} }) {
  if (!['off', 'monitor', 'enforce'].includes(mode)) throw Error('attestation mode');
  async function check(accountId, action, evidence) {
    if (!store.take(evidence?.nonce, accountId, action)) return 'challenge';
    const nonce = evidence.nonce;
    if (evidence.platform === 'android' && android) {
      const payload = await android.decode(evidence.token);
      return checkPlayIntegrity(payload, { accountId, action, nonce }, android.policy);
    }
    if (evidence.platform === 'ios' && ios) {
      const data = clientData(accountId, action, nonce);
      if (evidence.attestation) {
        const key = verifyAppAttestation({ attestation: Buffer.from(evidence.attestation, 'base64'),
          keyId: evidence.keyId, challenge: data, appId: ios.appId, root: ios.root, development: ios.development });
        const added = await pool.query(`INSERT INTO dravio_device_keys(realm_id,account_id,key_id,public_key,counter)
          VALUES($1,$2,$3,$4,0) ON CONFLICT DO NOTHING`, [realmId, accountId, evidence.keyId, key.publicKey]);
        return added.rowCount ? null : 'key reused';
      }
      const { rows } = await pool.query(`SELECT public_key,counter FROM dravio_device_keys
        WHERE realm_id=$1 AND account_id=$2 AND key_id=$3`, [realmId, accountId, evidence.keyId]);
      if (!rows.length) return 'unknown key';
      const { counter } = verifyAppAssertion({ assertion: Buffer.from(evidence.assertion ?? '', 'base64'),
        clientData: data, publicKey: rows[0].public_key, counter: Number(rows[0].counter), appId: ios.appId });
      // Compare-and-set: two concurrent assertions cannot both advance.
      const moved = await pool.query(`UPDATE dravio_device_keys SET counter=$4
        WHERE realm_id=$1 AND account_id=$2 AND key_id=$3 AND counter<$4`, [realmId, accountId, evidence.keyId, counter]);
      return moved.rowCount ? null : 'counter';
    }
    return 'platform';
  }
  return {
    challenge: (accountId, action) => store.issue(accountId, action),
    // Resolves true when the action may proceed.
    async require(accountId, action, evidence) {
      if (!ACTIONS.has(action)) throw Error('Unknown action');
      if (mode === 'off') return true;
      let failure;
      try { failure = await check(accountId, action, evidence); }
      catch { failure = 'invalid evidence'; }
      if (failure) report({ action, failure });
      return !failure || mode === 'monitor';
    },
  };
}
