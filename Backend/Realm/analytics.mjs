// Drain the realm's analytics stream (events.mjs) into an append-only data
// lake of gzip NDJSON files partitioned by realm, UTC date and hour:
//
//   <out>/realm=<id>/dt=YYYY-MM-DD/hour=HH/part-<first>_<last>.ndjson.gz
//
// DuckDB, ClickHouse (s3/file table functions) and Spark read this layout
// directly; sync it to Cloudflare R2/S3 with your object-store tool. Stream
// entries are acknowledged only after the file is fsynced and renamed into
// place, so a crash replays a batch instead of losing it (the consumer group
// reclaims entries idle for 60 s). Run one exporter per realm:
//
//   REDIS_URL=... node analytics.mjs export <realm> <out-dir> [--once]
import { createHash } from 'node:crypto';
import { mkdir, open, rename, stat } from 'node:fs/promises';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { gzipSync } from 'node:zlib';
import { streamKey } from './events.mjs';

export const GROUP = 'lake';

function partition(ts) {
  const d = new Date(Number.isFinite(ts) ? ts : Date.now()).toISOString();
  return { dt: d.slice(0, 10), hour: d.slice(11, 13) };
}

async function exists(path) {
  try { await stat(path); return true; } catch { return false; }
}

async function writeDurable(path, bytes) {
  const tmp = path + '.partial';
  const fh = await open(tmp, 'w', 0o640);
  try { await fh.writeFile(bytes); await fh.sync(); } finally { await fh.close(); }
  await rename(tmp, path);
}

// Write one batch of stream entries. Returns ids that may be acknowledged.
export async function writeBatch(out, realmId, entries) {
  const groups = new Map();
  for (const { id, message } of entries) {
    let event;
    try { event = JSON.parse(message.e); } catch { event = null; }
    if (!event || event.realm !== realmId) event = { v: 0, type: 'invalid', ts: Date.now(), realm: realmId };
    const { dt, hour } = partition(event.ts);
    const k = dt + '/' + hour;
    if (!groups.has(k)) groups.set(k, { dt, hour, ids: [], lines: [] });
    const g = groups.get(k);
    g.ids.push(id);
    g.lines.push(JSON.stringify({ ...event, id }));
  }
  const done = [];
  for (const g of groups.values()) {
    const dir = join(out, 'realm=' + realmId, 'dt=' + g.dt, 'hour=' + g.hour);
    await mkdir(dir, { recursive: true, mode: 0o750 });
    const name = 'part-' + g.ids[0].replace('-', '.') + '_' + g.ids.at(-1).replace('-', '.') + '-' +
      createHash('sha256').update(g.ids.join(',')).digest('hex').slice(0, 8) + '.ndjson.gz';
    const path = join(dir, name);
    // A replay of an already written batch (crash after rename, before ack).
    if (!await exists(path)) await writeDurable(path, gzipSync(g.lines.join('\n') + '\n'));
    done.push(...g.ids);
  }
  return done;
}

export async function exportOnce(redis, realmId, out, { consumer = 'exporter', count = 5000, block = 0, idleMs = 60000 } = {}) {
  const key = streamKey(realmId);
  try { await redis.xGroupCreate(key, GROUP, '0', { MKSTREAM: true }); }
  catch (error) { if (!String(error?.message).includes('BUSYGROUP')) throw error; }
  let written = 0;
  // Entries delivered to a crashed exporter first.
  const claimed = await redis.xAutoClaim(key, GROUP, consumer, idleMs, '0-0', { COUNT: count });
  let entries = claimed.messages.filter(Boolean);
  if (!entries.length) {
    const read = await redis.xReadGroup(GROUP, consumer, { key, id: '>' }, { COUNT: count, ...(block ? { BLOCK: block } : {}) });
    entries = read?.[0]?.messages ?? [];
  }
  if (entries.length) {
    const ids = await writeBatch(out, realmId, entries);
    await redis.xAck(key, GROUP, ids);
    await redis.xDel(key, ids);
    written = ids.length;
  }
  return written;
}

async function main() {
  const [command, realmId, dir, flag] = process.argv.slice(2);
  if (command !== 'export' || !/^[a-z0-9][a-z0-9_-]{0,47}$/.test(realmId ?? '') || !dir ||
      (flag && flag !== '--once')) throw Error('Usage');
  const { secret } = await import('./secrets.mjs');
  const url = await secret('REDIS_URL');
  if (!url) throw Error('Usage');
  const { createClient } = await import('redis');
  const redis = createClient({ url, socket: { connectTimeout: 4000 } });
  redis.on('error', () => {});
  await redis.connect();
  const out = resolve(dir);
  let stopping = false;
  process.on('SIGINT', () => { stopping = true; });
  process.on('SIGTERM', () => { stopping = true; });
  let total = 0;
  try {
    for (;;) {
      const n = await exportOnce(redis, realmId, out, { block: flag ? 0 : 5000 });
      total += n;
      if (stopping || (flag && n === 0)) break;
    }
  } finally { redis.destroy(); }
  console.log(JSON.stringify({ realmId, exported: total }));
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  main().catch(error => {
    console.error(error.message === 'Usage' ? 'Usage: REDIS_URL=... node analytics.mjs export <realm> <out-dir> [--once]'
      : 'Analytics export failed. Check REDIS_URL and the output directory.');
    process.exitCode = 1;
  });
}
