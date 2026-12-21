// Disaster recovery: archiver health (RPO exposure) and point-in-time restore
// drills (measured RTO). Runs on a staging or operator machine with the
// PostgreSQL server binaries of the same major version as production.
//
//   DATABASE_URL=... node dr.mjs status [--max-rpo 60]
//       Reads pg_stat_archiver and pg_replication_slots on the live cluster.
//       Exit 2 when WAL archiving is off, failing, or the last archived
//       segment is older than the RPO, or when replication slots can pin WAL
//       without bound (max_slot_wal_keep_size unset, lost or stuck slot).
//
//   node dr.mjs drill --base <dir> --wal <dir> [--target <ISO time>] [--max-rto 1800]
//       Restores a base backup (pg_basebackup -Fp output, or an extracted
//       tar) into a throwaway cluster on a private Unix socket with no TCP
//       listener, replays archived WAL up to --target (or the end of the
//       archive), promotes it, counts profiles per realm and reports how long
//       it took. The source backup and archive are opened read-only; the
//       throwaway cluster is deleted afterwards. Exit 2 when RTO is exceeded.
//
// PG_BIN selects the binaries (default: pg_ctl on PATH).
import { spawn, spawnSync } from 'node:child_process';
import { cpSync, existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync, chmodSync, appendFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const bin = name => process.env.PG_BIN ? join(process.env.PG_BIN, name) : name;

function args(list) {
  const out = {};
  for (let i = 0; i < list.length; i += 2) {
    if (!list[i]?.startsWith('--') || list[i + 1] === undefined) throw Error('Usage');
    out[list[i].slice(2)] = list[i + 1];
  }
  return out;
}

export async function archiverStatus(client, maxRpoSeconds = 60) {
  const settings = (await client.query(`SELECT current_setting('archive_mode') AS mode,
    current_setting('archive_timeout') AS timeout, current_setting('wal_level') AS level`)).rows[0];
  const s = (await client.query(`SELECT archived_count::int, failed_count::int, last_archived_wal,
    extract(epoch FROM now()-last_archived_time)::float8 AS age, extract(epoch FROM now()-last_failed_time)::float8 AS failed_age,
    last_failed_time > coalesce(last_archived_time,'-infinity') AS failing FROM pg_stat_archiver`)).rows[0];
  const problems = [];
  if (settings.mode === 'off') problems.push('ARCHIVE_MODE_OFF');
  if (settings.level === 'minimal') problems.push('WAL_LEVEL_MINIMAL');
  if (s.failing) problems.push('ARCHIVE_FAILING');
  if (s.age === null) problems.push('NOTHING_ARCHIVED');
  else if (s.age > maxRpoSeconds) problems.push('RPO_EXCEEDED');
  // archive_timeout bounds RPO only when it is set below the target.
  const timeout = settings.timeout.endsWith('min') ? parseInt(settings.timeout) * 60 : parseInt(settings.timeout);
  if (!(timeout > 0 && timeout <= maxRpoSeconds)) problems.push('ARCHIVE_TIMEOUT_ABOVE_RPO');
  return { ok: problems.length === 0, problems, archiveMode: settings.mode, archiveTimeout: settings.timeout,
    archived: s.archived_count, failed: s.failed_count, lastArchivedWal: s.last_archived_wal,
    lastArchivedAgeSeconds: s.age === null ? null : Math.round(s.age), maxRpoSeconds };
}

// Replication slots (read replicas, CDC) make the primary keep every WAL
// segment until the consumer confirms it. A consumer that stops for hours can
// fill the disk and take every realm down. max_slot_wal_keep_size caps that:
// PostgreSQL invalidates the slot (wal_status 'lost') instead of filling the
// disk. Problems: the cap is unset, a slot is already lost or about to be
// ('unreserved'), or an inactive slot holds more than warnBytes.
export async function slotStatus(client, warnBytes = 2 * 1024 ** 3) {
  const cap = (await client.query(`SELECT setting::bigint AS mb FROM pg_settings WHERE name='max_slot_wal_keep_size'`)).rows[0];
  const slots = (await client.query(`SELECT slot_name AS name, slot_type AS type, active, wal_status AS status,
    pg_wal_lsn_diff(pg_current_wal_lsn(), restart_lsn)::float8 AS retained FROM pg_replication_slots ORDER BY slot_name`)).rows;
  const problems = [];
  const capMb = cap ? Number(cap.mb) : -1;
  if (!(capMb > 0)) problems.push('SLOT_WAL_UNBOUNDED');
  for (const s of slots) {
    if (s.status === 'lost') problems.push('SLOT_LOST:' + s.name);
    else if (s.status === 'unreserved') problems.push('SLOT_UNRESERVED:' + s.name);
    else if (!s.active && s.retained > warnBytes) problems.push('SLOT_INACTIVE_RETAINING:' + s.name);
  }
  return { ok: problems.length === 0, problems, maxSlotWalKeepMb: capMb > 0 ? capMb : null,
    slots: slots.map(s => ({ name: s.name, type: s.type, active: s.active, walStatus: s.status,
      retainedMb: s.retained === null ? null : Math.round(s.retained / 1024 ** 2) })) };
}

function run(program, params, options = {}) {
  const r = spawnSync(program, params, { encoding: 'utf8', ...options });
  if (r.status !== 0) throw Object.assign(Error(program + ' failed'), { detail: (r.stderr || '').slice(-400) });
  return r.stdout;
}

const quote = s => "'" + String(s).replaceAll("'", "''") + "'";

export async function drill({ base, wal, target = null, maxRtoSeconds = 1800, query = null }) {
  const started = Date.now();
  base = resolve(base); wal = resolve(wal);
  if (!existsSync(join(base, 'PG_VERSION')) || !existsSync(wal)) throw Error('Missing base backup or WAL archive');
  if (target !== null && Number.isNaN(Date.parse(target))) throw Error('Invalid target');
  const root = mkdtempSync(join(tmpdir(), 'dravio-drill-'));
  const data = join(root, 'data'), socket = join(root, 'run');
  let started_pg = false;
  try {
    // Copy, never restore in place: the drill must not touch the backup set.
    cpSync(base, data, { recursive: true });
    chmodSync(data, 0o700);
    for (const f of ['postmaster.pid', 'standby.signal']) rmSync(join(data, f), { force: true });
    writeFileSync(join(data, 'recovery.signal'), '');
    run('mkdir', ['-p', socket]);
    appendFileSync(join(data, 'postgresql.auto.conf'), [
      '', '# dravio drill',
      `restore_command = ${quote(`cp "${wal}/%f" "%p"`)}`,
      "archive_mode = 'off'", "listen_addresses = ''", `unix_socket_directories = ${quote(socket)}`,
      "port = 5432", "recovery_target_action = 'promote'", "recovery_target_timeline = 'latest'",
      ...(target ? [`recovery_target_time = ${quote(new Date(target).toISOString().replace('T', ' ').replace('Z', '+00'))}`] : []), '',
    ].join('\n'));
    run(bin('pg_ctl'), ['-D', data, '-l', join(root, 'log'), '-w', '-t', String(maxRtoSeconds), 'start']);
    started_pg = true;
    const psql = sql => run(bin('psql'), ['-h', socket, '-p', '5432', '-d', 'postgres', '-XAtq', '-c', sql],
      { env: { ...process.env, PGUSER: process.env.DRILL_PGUSER ?? 'postgres' } }).trim();
    // Wait for promotion (end of recovery).
    for (let i = 0; ; i++) {
      if (psql('SELECT pg_is_in_recovery()') === 'f') break;
      if ((Date.now() - started) / 1000 > maxRtoSeconds) throw Error('Recovery did not finish within RTO');
      await new Promise(r => setTimeout(r, 250));
    }
    const database = process.env.DRILL_PGDATABASE ?? 'dravio';
    const scalar = sql => run(bin('psql'), ['-h', socket, '-p', '5432', '-d', database, '-XAtq', '-c', sql],
      { env: { ...process.env, PGUSER: process.env.DRILL_PGUSER ?? 'postgres' } }).trim();
    const has = scalar("SELECT to_regclass('dravio_profiles') IS NOT NULL") === 't';
    const realms = has ? scalar(`SELECT coalesce(json_agg(r ORDER BY realm_id),'[]') FROM (SELECT realm_id,
      count(*)::int AS profiles, count(snapshot)::int AS islands, max(updated_at) AS last_write
      FROM dravio_profiles GROUP BY realm_id) r`) : '[]';
    const custom = query ? scalar(query) : null;
    const rto = (Date.now() - started) / 1000;
    const recoveredTo = JSON.parse(realms).reduce((m, r) => r.last_write > m ? r.last_write : m, null);
    return { ok: has && rto <= maxRtoSeconds, rtoSeconds: Math.round(rto * 10) / 10, maxRtoSeconds,
      target, recoveredTo, realms: JSON.parse(realms), ...(query ? { query: custom } : {}) };
  } catch (error) {
    // Attach the end of the throwaway server log; it holds no credentials.
    try { error.detail = readFileSync(join(root, 'log'), 'utf8').slice(-1200); } catch {}
    throw error;
  } finally {
    if (started_pg) spawnSync(bin('pg_ctl'), ['-D', data, '-m', 'immediate', '-w', 'stop'], { stdio: 'ignore' });
    rmSync(root, { recursive: true, force: true });
  }
}

async function main() {
  const [command, ...rest] = process.argv.slice(2);
  if (command === 'status') {
    const o = args(rest);
    const { secret } = await import('./secrets.mjs');
    const databaseUrl = await secret('DATABASE_URL');
    if (!databaseUrl) throw Error('Usage');
    const { default: pg } = await import('pg');
    const client = new pg.Client({ connectionString: databaseUrl, application_name: 'dravio-dr' });
    await client.connect();
    try {
      const status = await archiverStatus(client, Number(o['max-rpo'] ?? 60));
      const slots = await slotStatus(client);
      console.log(JSON.stringify({ ...status, ok: status.ok && slots.ok,
        problems: [...status.problems, ...slots.problems], replicationSlots: slots }, null, 2));
      if (!status.ok || !slots.ok) process.exitCode = 2;
    } finally { await client.end(); }
  } else if (command === 'drill') {
    const o = args(rest);
    if (!o.base || !o.wal) throw Error('Usage');
    const result = await drill({ base: o.base, wal: o.wal, target: o.target ?? null,
      maxRtoSeconds: Number(o['max-rto'] ?? 1800) });
    console.log(JSON.stringify(result, null, 2));
    if (!result.ok) process.exitCode = 2;
  } else throw Error('Usage');
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  main().catch(error => {
    // Never print connection strings; PostgreSQL's own log stays in the temp dir.
    console.error(error.message === 'Usage' ? 'Read OPERATIONS.md (Phục hồi thảm họa) for usage.'
      : 'DR command failed: ' + error.message + (error.detail ? '\n' + error.detail : ''));
    process.exitCode = 1;
  });
}
