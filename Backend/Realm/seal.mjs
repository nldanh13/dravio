// Session seal for the social socket: every command after `auth` carries a
// strictly increasing `seq` and a truncated HMAC over the exact JSON bytes.
//
//   frame = hex(HMAC-SHA256(key, json)[0..16]) + "." + json,  json.seq = last + 1
//   key   = HMAC-SHA256(token bytes, "dravio-seal-v1|" + nonce)
//
// The nonce is fresh per connection and the key is never sent, so a captured
// frame cannot be replayed on this or any later connection, reordered, or
// edited in flight. It does not stop a bot that holds the player's own token:
// that is what device attestation and server-side validation are for.
import { createHmac, randomBytes, timingSafeEqual } from 'node:crypto';

const MAC_BYTES = 16, MAC_HEX = MAC_BYTES * 2;
export const SEAL_LABEL = 'dravio-seal-v1|';

export function sealMode(value = process.env.DRAVIO_REALM_SEAL ?? 'optional') {
  if (!['off', 'optional', 'required'].includes(value)) throw Error('DRAVIO_REALM_SEAL');
  return value;
}

export function sealKey(token, nonce) {
  return createHmac('sha256', Buffer.from(token, 'hex')).update(SEAL_LABEL + nonce).digest();
}

export function sealFrame(key, json) {
  return createHmac('sha256', key).update(json).digest().subarray(0, MAC_BYTES).toString('hex') + '.' + json;
}

// `token` must already be authenticated (64 lowercase hex). Returns the nonce
// to announce and a verifier that yields the parsed command, or null.
export function openSeal(token, nonce = randomBytes(32).toString('hex')) {
  let key = sealKey(token, nonce), last = 0;
  return {
    nonce,
    open(text) {
      if (!key || typeof text !== 'string' || text.length <= MAC_HEX + 1 || text[MAC_HEX] !== '.') return null;
      const mac = text.slice(0, MAC_HEX), json = text.slice(MAC_HEX + 1);
      if (!/^[0-9a-f]+$/.test(mac)) return null;
      const expected = createHmac('sha256', key).update(json).digest().subarray(0, MAC_BYTES);
      if (!timingSafeEqual(expected, Buffer.from(mac, 'hex'))) return null;
      let data;
      try { data = JSON.parse(json); } catch { return null; }
      if (!data || typeof data !== 'object' || Array.isArray(data) || data.seq !== last + 1) return null;
      last = data.seq;
      delete data.seq;
      return data;
    },
    close() { key = null; },
    get seq() { return last; },
  };
}
