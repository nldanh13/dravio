// Behaviour events for analytics (OLAP), kept out of the gameplay database.
// The host appends to a capped Redis Stream with XADD and never waits on it
// for a gameplay acknowledgement; analytics.mjs drains the stream in batches
// to partitioned NDJSON.gz files that DuckDB/ClickHouse read directly (local
// disk, or Cloudflare R2/S3 once synced). Nothing here queries PostgreSQL.
//
// Players appear only as a keyed pseudonym (HMAC-SHA256 of the account id
// with DRAVIO_ANALYTICS_SALT), so the lake can be joined per player without
// holding real account ids. No names, tokens, chat, payloads or devices.
import { createHmac } from 'node:crypto';
import { realmKey } from './redis-keys.mjs';

export const streamKey = realmId => realmKey(realmId, 'events');
export const SCHEMA = 1;

export function pseudonym(salt, accountId) {
  return createHmac('sha256', salt).update(accountId).digest('hex').slice(0, 32);
}

export function createEvents({ redis, realmId, salt, maxLen = 1000000, inflight = 2000 }) {
  if (!/^[0-9a-f]{64}$/.test(salt ?? '')) throw Error('DRAVIO_ANALYTICS_SALT');
  const stats = { emitted: 0, dropped: 0 };
  let pending = 0;
  const key = streamKey(realmId);
  return {
    stats,
    player: accountId => pseudonym(salt, accountId),
    emit(type, fields = {}) {
      // Back-pressure: drop instead of queueing unbounded memory when Redis
      // is slow. Analytics loss never blocks or fails a player command.
      if (!redis.isReady || pending >= inflight) { stats.dropped++; return; }
      pending++;
      const body = JSON.stringify({ v: SCHEMA, type, ts: Date.now(), realm: realmId, ...fields });
      redis.xAdd(key, '*', { e: body }, { TRIM: { strategy: 'MAXLEN', strategyModifier: '~', threshold: maxLen } })
        .then(() => { stats.emitted++; }, () => { stats.dropped++; })
        .finally(() => { pending--; });
    },
  };
}

export const noEvents = { stats: null, player: () => null, emit() {} };

// Progression-wall telemetry: one `progress.hq` event the first time a
// session sees a player at an HQ level and on every level-up. The lake keeps
// min(ts) per player and level, so offline level-ups are still dated by the
// next visit, and P50/P90 time-to-level comes from a plain query
// (OPERATIONS.md, "Bức tường tiến độ"). No per-tick events.
export function hqProgress() {
  const seen = new Map();
  return {
    observe(accountId, hq) {
      if (!Number.isInteger(hq) || hq < 1) return null;
      const before = seen.get(accountId);
      if (before !== undefined && hq <= before) return null;
      seen.set(accountId, hq);
      return { hq, from: before ?? null };
    },
    forget(accountId) { seen.delete(accountId); },
  };
}
