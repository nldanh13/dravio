// ENGINE_V1 snapshot_v1 and seed_v1 (D13 Detail §3, §11). Server-only.
// The derived seed is private: never place it in a DTO, receipt, replay or log.
import { createHash, createHmac } from 'node:crypto';

function canonical(value) {
  if (value === null || typeof value === 'boolean' || typeof value === 'string') return JSON.stringify(value);
  if (typeof value === 'number') { if (!Number.isSafeInteger(value)) throw new TypeError('snapshot_v1 numbers must be safe integers'); return String(value); }
  if (Array.isArray(value)) return '[' + value.map(canonical).join(',') + ']';
  if (typeof value === 'object') return '{' + Object.keys(value).sort().map((k) => JSON.stringify(k) + ':' + canonical(value[k])).join(',') + '}';
  throw new TypeError('snapshot_v1 unsupported value');
}
export const SNAPSHOT_CODEC = 'snapshot_v1';
export const SEED_DERIVATION = 'seed_v1';
export function canonicalSnapshot(input) { return canonical(input); }
export function snapshotHash(input) { return createHash('sha256').update(canonical(input), 'utf8').digest('hex'); }
export function deriveSeedHex(serverSecret, battleId) {
  if (!(serverSecret instanceof Uint8Array) || serverSecret.length < 32) throw new TypeError('seed_v1 secret must be at least 32 bytes');
  if (typeof battleId !== 'string' || battleId.length === 0) throw new TypeError('seed_v1 battle id');
  const seed = createHmac('sha256', serverSecret).update(battleId, 'utf8').digest('hex').slice(0, 32);
  if (/^0+$/.test(seed)) throw new RangeError('seed_v1 zero state');
  return seed;
}
