import test from 'node:test';
import assert from 'node:assert/strict';
import { createHash, createSign, randomUUID, X509Certificate } from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { chmodSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { once } from 'node:events';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import pg from 'pg';
import { createClient } from 'redis';
import { WebSocket, WebSocketServer } from 'ws';
import { clientAddress, connectionCap, edgePolicy, limitUpgrades, prefixOf } from '../edge.mjs';
import { openSeal, sealFrame, sealKey, sealMode } from '../seal.mjs';
import { secret } from '../secrets.mjs';
import { attestationGate, bindingHash, challenges, checkPlayIntegrity, clientData, decodeCbor,
  ensureDeviceKeys, verifyAppAssertion, verifyAppAttestation } from '../attestation.mjs';
import { addOperator, decideGrant, disableOperator, ensureAdmin, proposeGrant, valueOf, verifyAudit } from '../admin.mjs';
import { ensureAccounts, leaseRealm, provision } from '../accounts.mjs';

const sha = (...p) => { const h = createHash('sha256'); for (const x of p) h.update(x); return h.digest(); };
// Shared with Client/Assets/_Project/Tests/EditMode/SessionSealTests.cs.
const sealVector = '4ce2601ad41dce1196532165135d60df.{"seq":1,"op":"refresh"}';
const database = process.env.DRAVIO_TEST_DATABASE_URL, redisUrl = process.env.DRAVIO_TEST_REDIS_URL;

async function isolated(t, prefix) {
  const schema = prefix + randomUUID().replaceAll('-', '');
  const admin = new pg.Pool({ connectionString: database });
  await admin.query('CREATE SCHEMA ' + schema);
  const pool = new pg.Pool({ connectionString: database, options: '-c search_path=' + schema });
  // Hooks run in registration order; later resources close first via `cleanup`.
  const cleanup = [];
  t.after(async () => {
    for (const step of cleanup.reverse()) await step();
    await pool.end();
    try { await admin.query('DROP SCHEMA ' + schema + ' CASCADE'); } finally { await admin.end(); }
  });
  return { pool, schema, cleanup };
}

test('edge groups clients by /24 and /48 and trusts only a loopback proxy', () => {
  assert.equal(prefixOf('203.0.113.7'), '203.0.113.0/24');
  assert.equal(prefixOf('::ffff:203.0.113.99'), '203.0.113.0/24');
  assert.equal(prefixOf('2001:db8:abcd:12::1'), '2001:0db8:abcd::/48');
  assert.equal(prefixOf('2001:db8::1'), '2001:0db8:0000::/48');
  for (const bad of ['', 'x', null, '1.2.3', '::1::2']) assert.equal(prefixOf(bad), 'unknown');
  const req = (peer, xff) => ({ socket: { remoteAddress: peer }, headers: xff ? { 'x-forwarded-for': xff } : {} });
  assert.equal(clientAddress(req('198.51.100.1', '1.1.1.1'), false), '198.51.100.1');
  assert.equal(clientAddress(req('127.0.0.1', '1.1.1.1'), true), '1.1.1.1');
  assert.equal(clientAddress(req('198.51.100.1', '1.1.1.1'), true), null, 'remote peer cannot claim an address');
  assert.equal(clientAddress(req('127.0.0.1', '1.1.1.1, 2.2.2.2'), true), null, 'proxy must overwrite, not append');
  assert.equal(clientAddress(req('127.0.0.1'), true), null);
  const cap = connectionCap({ perPrefix: 2, total: 3 });
  const a = cap.admit('a'), b = cap.admit('a');
  assert.ok(a && b);
  assert.equal(cap.admit('a'), null);
  const c = cap.admit('b');
  assert.ok(c);
  assert.equal(cap.admit('c'), null, 'global total');
  a(); a();
  assert.ok(cap.admit('a'));
  assert.equal(cap.size, 3);
  assert.deepEqual(edgePolicy({}), { trustProxy: false, perPrefix: 64 });
  assert.throws(() => edgePolicy({ DRAVIO_REALM_TRUST_PROXY: 'yes' }));
  assert.throws(() => edgePolicy({ DRAVIO_REALM_PREFIX_CONNECTIONS: '0' }));
});

test('upgrade cap rejects excess sockets before the WebSocket handler and frees on close', async t => {
  const server = createServer();
  let reached = 0, limited = 0;
  const wss = new WebSocketServer({ noServer: true });
  server.on('upgrade', (req, socket, head) => { reached++; wss.handleUpgrade(req, socket, head, () => {}); });
  const cap = limitUpgrades(server, { trustProxy: false, perPrefix: 2, total: 10, onLimited: () => limited++ });
  server.listen(0, '127.0.0.1');
  await once(server, 'listening');
  t.after(() => { for (const c of wss.clients) c.terminate(); server.close(); });
  const { port } = server.address();
  const open = () => new Promise(resolve => {
    const ws = new WebSocket('ws://127.0.0.1:' + port);
    ws.on('error', () => resolve({ ws, ok: false }));
    ws.on('unexpected-response', (_q, res) => resolve({ ws, ok: false, status: res.statusCode }));
    ws.on('upgrade', () => resolve({ ws, ok: true }));
  });
  const first = await open(), second = await open(), third = await open();
  assert.equal(third.status, 503);
  assert.equal(reached, 2);
  assert.equal(limited, 1);
  first.ws.terminate();
  await new Promise(r => setTimeout(r, 100));
  assert.equal(cap.size, 1);
  const again = await open();
  assert.equal(reached, 3);
  second.ws.terminate(); again.ws.terminate();
});

test('session seal rejects replay, reorder, tamper and frames from another session', () => {
  const token = 'ab'.repeat(32);
  const session = openSeal(token, 'n1'), other = openSeal(token, 'n2');
  const key = sealKey(token, 'n1');
  const f1 = sealFrame(key, JSON.stringify({ op: 'refresh', seq: 1 }));
  const f2 = sealFrame(key, JSON.stringify({ op: 'watch', x: 1, y: 2, seq: 2 }));
  assert.equal(other.open(f1), null, 'nonce binds the key to one connection');
  assert.equal(session.open(f2), null, 'out of order');
  assert.deepEqual(session.open(f1), { op: 'refresh' });
  assert.equal(session.open(f1), null, 'replay');
  assert.equal(session.open(f2.replace('"x":1', '"x":9')), null, 'tamper');
  assert.equal(session.open(f2.slice(1)), null);
  assert.equal(session.open('{"op":"refresh","seq":2}'), null, 'unsealed');
  assert.deepEqual(session.open(f2), { op: 'watch', x: 1, y: 2 });
  assert.equal(session.seq, 2);
  session.close();
  assert.equal(session.open(sealFrame(key, JSON.stringify({ op: 'refresh', seq: 3 }))), null);
  // Fixed vector shared with Client/DotnetTests SessionSealTests.
  assert.equal(sealFrame(sealKey('00'.repeat(32), '11'.repeat(32)), '{"seq":1,"op":"refresh"}'), sealVector);
  assert.equal(sealMode(undefined), 'optional');
  assert.throws(() => sealMode('on'));
});

test('secrets come from owner-only files and file mode refuses plain environment values', async t => {
  const dir = mkdtempSync(join(tmpdir(), 'dravio-secret-'));
  t.after(() => rmSync(dir, { recursive: true, force: true }));
  const file = join(dir, 'db');
  writeFileSync(file, 'postgres://u:p@h/db\n', { mode: 0o600 });
  assert.equal(await secret('DATABASE_URL', { DATABASE_URL_FILE: file }), 'postgres://u:p@h/db');
  assert.equal(await secret('DATABASE_URL', { DATABASE_URL: 'x' }), 'x');
  await assert.rejects(secret('DATABASE_URL', { DATABASE_URL: 'x', DRAVIO_REALM_SECRETS: 'file' }));
  await assert.rejects(secret('DATABASE_URL', { DATABASE_URL: 'x', DATABASE_URL_FILE: file }));
  await assert.rejects(secret('DATABASE_URL', { DATABASE_URL_FILE: 'db' }));
  if (process.platform !== 'win32') {
    chmodSync(file, 0o644);
    await assert.rejects(secret('DATABASE_URL', { DATABASE_URL_FILE: file }), /_FILE/);
  }
});

const policy = { packageName: 'vn.dravio.game', certificateDigests: ['cert-digest'], strongIntegrity: false };
function verdict(over = {}) {
  return {
    requestDetails: { requestPackageName: 'vn.dravio.game', timestampMillis: String(1_000_000), ...over.request },
    appIntegrity: { appRecognitionVerdict: 'PLAY_RECOGNIZED', packageName: 'vn.dravio.game', certificateSha256Digest: ['cert-digest'], ...over.app },
    deviceIntegrity: { deviceRecognitionVerdict: ['MEETS_DEVICE_INTEGRITY'], ...over.device },
  };
}

test('Play Integrity verdict must bind account, action and nonce on a recognised device', () => {
  const ctx = { accountId: 'acc', action: 'guest_create', nonce: 'N' };
  const hash = bindingHash('acc', 'guest_create', 'N');
  const ok = v => checkPlayIntegrity(v, ctx, policy, 1_000_500);
  assert.equal(ok(verdict({ request: { requestHash: hash } })), null);
  assert.equal(ok(verdict({ request: { nonce: 'N' } })), null);
  assert.equal(ok(verdict({ request: { requestHash: bindingHash('acc', 'event_trade', 'N') } })), 'binding');
  assert.equal(ok(verdict({ request: { requestHash: hash, requestPackageName: 'evil' } })), 'package');
  assert.equal(ok(verdict({ request: { requestHash: hash }, app: { appRecognitionVerdict: 'UNRECOGNIZED_VERSION' } })), 'app');
  assert.equal(ok(verdict({ request: { requestHash: hash }, app: { certificateSha256Digest: ['resigned'] } })), 'signing certificate');
  assert.equal(ok(verdict({ request: { requestHash: hash }, device: { deviceRecognitionVerdict: ['MEETS_VIRTUAL_INTEGRITY'] } })), 'device');
  assert.equal(ok(verdict({ request: { requestHash: hash }, device: { deviceRecognitionVerdict: [] } })), 'device');
  assert.equal(checkPlayIntegrity(verdict({ request: { requestHash: hash } }), ctx, policy, 1_200_001), 'stale');
  assert.equal(checkPlayIntegrity(verdict({ request: { requestHash: hash } }), ctx, { ...policy, strongIntegrity: true }, 1_000_500), 'device');
  assert.equal(ok(null), 'missing verdict');
});

test('challenges are single use, expire and belong to one account and action', () => {
  let now = 0;
  const store = challenges({ now: () => now, perAccount: 2 });
  const n = store.issue('a', 'map_unlock');
  assert.equal(store.take(n, 'b', 'map_unlock'), false, 'wrong account also burns the nonce');
  assert.equal(store.take(n, 'a', 'map_unlock'), false);
  const m = store.issue('a', 'map_unlock');
  assert.equal(store.take(m, 'a', 'event_trade'), false);
  const k = store.issue('a', 'event_trade');
  store.issue('a', 'event_trade');
  assert.throws(() => store.issue('a', 'event_trade'), /Too many/);
  now = 200000;
  assert.equal(store.take(k, 'a', 'event_trade'), false, 'expired');
  assert.ok(store.issue('a', 'guest_create'));
  assert.throws(() => store.issue('a', 'admin'), /Unknown action/);
});

// ---- App Attest fixtures: a private root -> intermediate -> leaf chain whose
// leaf carries the nonce extension exactly where Apple places it.
const cbor = {
  head: (major, n) => n < 24 ? Buffer.from([major << 5 | n]) : n < 256 ? Buffer.from([major << 5 | 24, n])
    : Buffer.from([major << 5 | 25, n >> 8, n & 255]),
  bytes: b => Buffer.concat([cbor.head(2, b.length), b]),
  text: s => Buffer.concat([cbor.head(3, Buffer.byteLength(s)), Buffer.from(s)]),
  map: entries => Buffer.concat([cbor.head(5, entries.length), ...entries.flat()]),
  array: items => Buffer.concat([cbor.head(4, items.length), ...items]),
};
// Root and intermediate CA, then a leaf for the existing leaf.key that
// carries the nonce extension exactly where Apple places it.
function chain(dir, nonce) {
  const run = (...args) => execFileSync('openssl', args, { cwd: dir, stdio: 'pipe' });
  for (const k of ['root', 'mid']) run('ecparam', '-name', 'prime256v1', '-genkey', '-noout', '-out', k + '.key');
  run('req', '-x509', '-new', '-key', 'root.key', '-subj', '/CN=Test Root', '-days', '2', '-out', 'root.pem',
    '-addext', 'basicConstraints=critical,CA:true', '-addext', 'keyUsage=critical,keyCertSign');
  writeFileSync(join(dir, 'ca.ext'), 'basicConstraints=critical,CA:true\nkeyUsage=critical,keyCertSign\n');
  run('req', '-new', '-key', 'mid.key', '-subj', '/CN=Test Mid', '-out', 'mid.csr');
  run('x509', '-req', '-in', 'mid.csr', '-CA', 'root.pem', '-CAkey', 'root.key', '-CAcreateserial', '-days', '2', '-extfile', 'ca.ext', '-out', 'mid.pem');
  writeFileSync(join(dir, 'leaf.ext'), '1.2.840.113635.100.8.2=DER:3024a1220420' + nonce.toString('hex') + '\n');
  run('req', '-new', '-key', 'leaf.key', '-subj', '/CN=leaf', '-out', 'leaf.csr');
  run('x509', '-req', '-in', 'leaf.csr', '-CA', 'mid.pem', '-CAkey', 'mid.key', '-CAcreateserial', '-days', '2', '-extfile', 'leaf.ext', '-out', 'leaf.pem');
  const cert = name => new X509Certificate(readFileSync(join(dir, name)));
  return { leaf: cert('leaf.pem').raw, mid: cert('mid.pem').raw, root: cert('root.pem') };
}
function leafPoint(dir) {
  const pem = execFileSync('openssl', ['ec', '-in', 'leaf.key', '-pubout'], { cwd: dir, stdio: 'pipe' });
  return { point: Buffer.from(pem.toString().split('\n').filter(l => l && !l.startsWith('-')).join(''), 'base64').subarray(-65),
    key: readFileSync(join(dir, 'leaf.key')) };
}
function authData(appId, counter, credential) {
  const counterBytes = Buffer.alloc(4); counterBytes.writeUInt32BE(counter);
  const base = Buffer.concat([sha(appId), Buffer.from([credential ? 0x41 : 0x01]), counterBytes]);
  if (!credential) return base;
  const len = Buffer.alloc(2); len.writeUInt16BE(credential.length);
  return Buffer.concat([base, Buffer.from('appattestdevelop'), len, credential]);
}

test('App Attest registration checks chain, nonce, key id and environment; assertions need a rising counter',
  { timeout: 20000 }, t => {
    const dir = mkdtempSync(join(tmpdir(), 'dravio-attest-'));
    t.after(() => rmSync(dir, { recursive: true, force: true }));
    execFileSync('openssl', ['ecparam', '-name', 'prime256v1', '-genkey', '-noout', '-out', 'leaf.key'], { cwd: dir });
    const { point, key } = leafPoint(dir);
    const keyId = sha(point), appId = 'TEAMID1234.vn.dravio.game';
    const challenge = clientData('acc', 'guest_create', 'N1');
    const data = authData(appId, 0, keyId);
    const nonce = sha(data, sha(challenge));
    const { leaf, mid, root } = chain(dir, nonce);
    const object = (x5c, auth = data) => cbor.map([[cbor.text('fmt'), cbor.text('apple-appattest')],
      [cbor.text('attStmt'), cbor.map([[cbor.text('x5c'), cbor.array(x5c.map(cbor.bytes))], [cbor.text('receipt'), cbor.bytes(Buffer.alloc(4))]])],
      [cbor.text('authData'), cbor.bytes(auth)]]);
    const args = { attestation: object([leaf, mid]), keyId: keyId.toString('base64'), challenge, appId, root, development: true };
    const registered = verifyAppAttestation(args);
    assert.match(registered.publicKey, /BEGIN PUBLIC KEY/);
    assert.throws(() => verifyAppAttestation({ ...args, development: false }), /environment/);
    assert.throws(() => verifyAppAttestation({ ...args, appId: 'OTHER.app' }), /authData/);
    assert.throws(() => verifyAppAttestation({ ...args, challenge: clientData('acc', 'guest_create', 'N2') }), /nonce/);
    assert.throws(() => verifyAppAttestation({ ...args, keyId: Buffer.alloc(32).toString('base64') }), /key id/);
    assert.throws(() => verifyAppAttestation({ ...args, root: new X509Certificate(leaf) }), /chain/);
    assert.throws(() => verifyAppAttestation({ ...args, attestation: object([leaf]) }), /statement/);
    assert.throws(() => decodeCbor(Buffer.concat([object([leaf, mid]), Buffer.from([0])])), /trailing/);

    const assertion = (counter, signed = challenge) => {
      const auth = authData(appId, counter);
      const signer = createSign('sha256'); signer.update(sha(auth, sha(signed)));
      return cbor.map([[cbor.text('signature'), cbor.bytes(signer.sign(key))], [cbor.text('authenticatorData'), cbor.bytes(auth)]]);
    };
    const base = { clientData: challenge, publicKey: registered.publicKey, appId };
    assert.deepEqual(verifyAppAssertion({ ...base, assertion: assertion(1), counter: 0 }), { counter: 1 });
    assert.throws(() => verifyAppAssertion({ ...base, assertion: assertion(1), counter: 1 }), /counter/);
    assert.throws(() => verifyAppAssertion({ ...base, assertion: assertion(5, clientData('acc', 'event_trade', 'N1')), counter: 0 }), /signature/);
    assert.throws(() => verifyAppAssertion({ ...base, appId: 'X.y', assertion: assertion(2), counter: 0 }), /app id/);
  });

test('attestation gate: off passes, monitor reports, enforce blocks; App Attest keys and counters persist',
  { skip: !database, timeout: 15000 }, async t => {
    const { pool } = await isolated(t, 'attest_');
    await ensureAccounts(pool, 'r', 5000);
    await ensureDeviceKeys(pool);
    const { accountId } = await provision(pool, 'r');
    const reports = [];
    const android = { policy, decode: async token => JSON.parse(token) };
    const now = Date.now();
    const enforce = attestationGate({ pool, realmId: 'r', mode: 'enforce', android, report: r => reports.push(r) });
    const good = nonce => JSON.stringify(verdict({ request: { requestHash: bindingHash(accountId, 'guest_create', nonce), timestampMillis: String(now) } }));
    let nonce = enforce.challenge(accountId, 'guest_create');
    assert.equal(await enforce.require(accountId, 'guest_create', { platform: 'android', nonce, token: good(nonce) }), true);
    assert.equal(await enforce.require(accountId, 'guest_create', { platform: 'android', nonce, token: good(nonce) }), false, 'replayed challenge');
    nonce = enforce.challenge(accountId, 'guest_create');
    assert.equal(await enforce.require(accountId, 'guest_create', { platform: 'android', nonce, token: 'not json' }), false);
    nonce = enforce.challenge(accountId, 'guest_create');
    assert.equal(await enforce.require(accountId, 'guest_create', { platform: 'ios', nonce }), false, 'no iOS config');
    assert.deepEqual(reports.map(r => r.failure), ['challenge', 'invalid evidence', 'platform']);
    const monitor = attestationGate({ pool, realmId: 'r', mode: 'monitor', android, report: r => reports.push(r) });
    assert.equal(await monitor.require(accountId, 'map_unlock', {}), true);
    assert.equal(reports.at(-1).failure, 'challenge');
    assert.equal(await attestationGate({ pool, realmId: 'r' }).require(accountId, 'map_unlock'), true);
    await assert.rejects(enforce.require(accountId, 'give_gems', {}), /Unknown action/);
  });

test('admin grants need a second checker above threshold and the audit log is append-only',
  { skip: !database, timeout: 15000 }, async t => {
    const { pool } = await isolated(t, 'admin_');
    await ensureAccounts(pool, 'r', 5000);
    const { accountId } = await provision(pool, 'r');
    await ensureAdmin(pool);
    await ensureAdmin(pool);
    const rules = { threshold: 100, kinds: { gem: { unit: 1, max: 10000 }, gold: { unit: 0.01, max: 1000000 } } };
    assert.equal(valueOf([{ kind: 'gold', qty: 150 }], rules), 2);
    for (const bad of [[], [{ kind: 'mythic_dragon', qty: 1 }], [{ kind: 'gem', qty: 0 }], [{ kind: 'gem', qty: 1, x: 1 }], [{ kind: 'gem', qty: 1e9 }]])
      assert.throws(() => valueOf(bad, rules));
    const maker = await addOperator(pool, 'cs.an', 'maker');
    const checker = await addOperator(pool, 'ops.binh', 'checker');
    const both = await addOperator(pool, 'lead.chi', 'both');
    const small = await proposeGrant(pool, maker.token, { realmId: 'r', accountId, items: [{ kind: 'gem', qty: 10 }], reason: 'outage 21/12' }, rules);
    assert.equal(small.state, 'approved');
    const big = await proposeGrant(pool, maker.token, { realmId: 'r', accountId, items: [{ kind: 'gem', qty: 5000 }], reason: 'outage 21/12' }, rules);
    assert.equal(big.state, 'pending');
    await assert.rejects(proposeGrant(pool, checker.token, { realmId: 'r', accountId, items: [{ kind: 'gem', qty: 1 }], reason: 'test' }, rules), /cannot propose/);
    await assert.rejects(decideGrant(pool, maker.token, big.grantId, true), /cannot check/);
    const own = await proposeGrant(pool, both.token, { realmId: 'r', accountId, items: [{ kind: 'gem', qty: 900 }], reason: 'self dealing' }, rules);
    await assert.rejects(decideGrant(pool, both.token, own.grantId, true), /own grant/);
    // Even raw SQL cannot self-approve, edit, delete or rewrite the log.
    await assert.rejects(pool.query(`UPDATE dravio_admin_grants SET state='approved', checker=maker WHERE grant_id=$1`, [own.grantId]), /second/);
    await assert.rejects(pool.query(`INSERT INTO dravio_admin_grants(grant_id,realm_id,account_id,items,value,reason,needs_checker,maker,state)
      VALUES($1,'r',$2,'[]',1,'raw sql',false,'cs.an','approved')`, [randomUUID(), accountId]), /pending/);
    assert.deepEqual(await decideGrant(pool, checker.token, big.grantId, true), { grantId: big.grantId, state: 'approved' });
    await assert.rejects(decideGrant(pool, both.token, big.grantId, false), /not pending/);
    await assert.rejects(pool.query(`UPDATE dravio_admin_grants SET items='[{"kind":"gem","qty":99999}]' WHERE grant_id=$1`, [big.grantId]), /immutable/);
    await assert.rejects(pool.query('DELETE FROM dravio_admin_grants WHERE grant_id=$1', [big.grantId]), /never deleted/);
    await assert.rejects(pool.query(`UPDATE dravio_admin_audit_logs SET operator_id='nobody'`), /append-only/);
    await assert.rejects(pool.query('DELETE FROM dravio_admin_audit_logs'), /append-only/);
    await assert.rejects(pool.query('TRUNCATE dravio_admin_audit_logs'), /append-only/);
    await disableOperator(pool, 'ops.binh');
    const late = await proposeGrant(pool, maker.token, { realmId: 'r', accountId, items: [{ kind: 'gem', qty: 200 }], reason: 'after leave' }, rules);
    await assert.rejects(decideGrant(pool, checker.token, late.grantId, true), /Invalid operator/);
    const audit = await verifyAudit(pool);
    assert.equal(audit.ok, true);
    assert.ok(audit.rows >= 9);
    const actions = (await pool.query('SELECT action FROM dravio_admin_audit_logs ORDER BY seq')).rows.map(r => r.action);
    assert.deepEqual(actions.slice(0, 4), ['operator.add', 'operator.add', 'operator.add', 'grant.propose']);
    // Someone who drops the trigger and edits a row is detected by the chain.
    await pool.query('ALTER TABLE dravio_admin_audit_logs DISABLE TRIGGER dravio_audit_frozen');
    await pool.query(`UPDATE dravio_admin_audit_logs SET detail='{"value":1}' WHERE action='grant.approve' AND seq=(SELECT max(seq) FROM dravio_admin_audit_logs WHERE action='grant.approve')`);
    assert.equal((await verifyAudit(pool)).ok, false);
  });

test('social socket: sealed sessions accept only signed, ordered frames; required mode refuses unsealed auth',
  { skip: !database || !redisUrl, timeout: 20000 }, async t => {
    const { pool, schema, cleanup } = await isolated(t, 'seal_');
    const redis = createClient({ url: redisUrl });
    await redis.connect();
    cleanup.push(() => { if (redis.isOpen) redis.destroy(); });
    const realmId = schema;
    await ensureAccounts(pool, realmId, 5000);
    const { accountId, token } = await provision(pool, realmId);
    const lease = await leaseRealm(pool, realmId, assert.fail);
    cleanup.push(() => lease.release());
    const { startSocial } = await import('../social.mjs');
    async function start(mode) {
      process.env.DRAVIO_REALM_SOCIAL_PORT = '0';
      process.env.DRAVIO_REALM_SEAL = mode;
      const social = await startSocial({ pool, redis, realmId, fence: lease.fence,
        authenticate: async tk => tk === token ? accountId : null,
        meter: () => ({ ready: true, workers: 1, limit: 4 }) });
      delete process.env.DRAVIO_REALM_SEAL;
      social.onProfile(accountId, JSON.stringify({ ready: true, hq: 3, name: 'Thủ lĩnh An', team: [], flights: [], sites: [] }));
      return social;
    }
    function connect(port) {
      const ws = new WebSocket('ws://127.0.0.1:' + port);
      const inbox = [];
      let wake;
      ws.on('message', m => { inbox.push(JSON.parse(m.toString())); wake?.(); });
      const closed = new Promise(r => ws.on('close', code => r(code)));
      const next = async op => {
        for (;;) {
          const i = inbox.findIndex(m => m.op === op);
          if (i >= 0) return inbox.splice(i, 1)[0];
          await new Promise(r => { wake = r; });
        }
      };
      return { ws, next, closed, opened: once(ws, 'open') };
    }
    const social = await start('optional');
    let shut = false;
    cleanup.push(async () => { if (!shut) await social.shutdown(); });
    const c = connect(social.port);
    await c.opened;
    c.ws.send(JSON.stringify({ op: 'auth', token, client_version: 2, seal: 1 }));
    const { nonce } = await c.next('seal');
    assert.match(nonce, /^[a-f0-9]{64}$/);
    const key = sealKey(token, nonce);
    await c.next('state');
    c.ws.send(sealFrame(key, JSON.stringify({ op: 'watch', x: 3, y: 3, seq: 1 })));
    assert.deepEqual((await c.next('state')).watch, { x: 3, y: 3 });
    c.ws.send(sealFrame(key, JSON.stringify({ op: 'watch', x: 4, y: 4, seq: 1 })));
    assert.equal(await c.closed, 4009, 'replayed seq closes the socket');
    // Legacy clients still work while the mode is optional.
    const legacy = connect(social.port);
    await legacy.opened;
    legacy.ws.send(JSON.stringify({ op: 'auth', token, client_version: 2 }));
    await legacy.next('state');
    legacy.ws.close();
    await legacy.closed;
    await social.shutdown(); shut = true;

    const strict = await start('required');
    cleanup.push(() => strict.shutdown());
    const s = connect(strict.port);
    await s.opened;
    s.ws.send(JSON.stringify({ op: 'auth', token, client_version: 2 }));
    assert.equal((await s.next('error')).code, 'CLIENT_UPDATE_REQUIRED');
    assert.equal(await s.closed, 4006);
  });
