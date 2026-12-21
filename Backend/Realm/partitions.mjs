// Daily range partitions for high-volume, append-only realm tables.
//
// Expired rows leave by DROP TABLE of a whole day instead of DELETE, so
// retention costs no vacuum, no index bloat and no I/O spike however large
// the table grows. Every table keeps a DEFAULT partition as a safety net for
// rows outside the created days (clock skew, a test moving sent_at back);
// only that small partition is still trimmed by a bounded DELETE.
//
// Reads keep their own `> now() - interval 'N days'` filter, so a day that
// waits a little longer for its DROP is never shown to players.
export const PARTITIONED = Object.freeze({
  dravio_messages: { column: 'sent_at', retentionDays: 30 },
  dravio_guild_log: { column: 'at', retentionDays: 30 },
});

const DAY = 86_400_000;
const ident = name => { if (!/^[a-z_][a-z0-9_]*$/.test(name)) throw Error('identifier'); return name; };
const dayStart = ms => Math.floor(ms / DAY) * DAY;
const stamp = ms => new Date(ms).toISOString().slice(0, 10).replaceAll('-', '');
export const partitionName = (table, ms) => `${table}_p${stamp(ms)}`;

// Before the CREATE TABLE ... PARTITION BY block: move a plain table that an
// older build created out of the way, freeing its name and index names.
export async function detachLegacy(db, table) {
  ident(table);
  const kind = (await db.query('SELECT relkind FROM pg_class WHERE oid=to_regclass($1)', [table])).rows[0]?.relkind;
  if (kind !== 'r') return null;
  const legacy = table + '_unpartitioned';
  await db.query(`ALTER TABLE ${table} RENAME TO ${legacy}`);
  const indexes = await db.query(`SELECT indexname FROM pg_indexes WHERE schemaname=current_schema() AND tablename=$1`, [legacy]);
  for (const { indexname } of indexes.rows)
    await db.query(`ALTER INDEX ${ident(indexname)} RENAME TO ${ident((indexname + '_unpartitioned').slice(-63))}`);
  return legacy;
}

// After the partitioned table exists: copy rows still inside retention, then
// drop the old table. Columns are matched by name.
export async function adoptLegacy(db, table, legacy, now = Date.now()) {
  if (!legacy) return 0;
  const { column, retentionDays } = PARTITIONED[table];
  const cols = (await db.query(`SELECT a.column_name FROM information_schema.columns a
    JOIN information_schema.columns b ON b.table_schema=a.table_schema AND b.column_name=a.column_name AND b.table_name=$2
    WHERE a.table_schema=current_schema() AND a.table_name=$1 ORDER BY a.ordinal_position`, [legacy, table])).rows
    .map(r => ident(r.column_name)).join(',');
  await ensurePartitions(db, table, { now, backDays: retentionDays + 1 });
  const copied = await db.query(`INSERT INTO ${table} (${cols}) SELECT ${cols} FROM ${ident(legacy)}
    WHERE ${column} > $1`, [new Date(now - (retentionDays + 1) * DAY)]);
  await db.query(`DROP TABLE ${ident(legacy)}`);
  return copied.rowCount;
}

// Creates the DEFAULT partition and one partition per UTC day from
// now - backDays to now + aheadDays. Existing ones are left alone, so the
// common call issues only one catalog read.
export async function ensurePartitions(db, table, { now = Date.now(), backDays = 0, aheadDays = 3 } = {}) {
  ident(table);
  const wanted = [];
  for (let d = -backDays; d <= aheadDays; d++) wanted.push(dayStart(now) + d * DAY);
  const names = [table + '_default', ...wanted.map(ms => partitionName(table, ms))];
  const have = new Set((await db.query(`SELECT c.relname FROM pg_inherits i JOIN pg_class c ON c.oid=i.inhrelid
    WHERE i.inhparent=to_regclass($1)`, [table])).rows.map(r => r.relname));
  let created = 0;
  if (!have.has(names[0])) { await db.query(`CREATE TABLE ${names[0]} PARTITION OF ${table} DEFAULT`); created++; }
  for (const ms of wanted) {
    const name = partitionName(table, ms);
    if (have.has(name)) continue;
    await db.query(`CREATE TABLE ${name} PARTITION OF ${table} FOR VALUES FROM ('${new Date(ms).toISOString()}') TO ('${new Date(ms + DAY).toISOString()}')`);
    created++;
  }
  return created;
}

// Drops day partitions whose whole range is older than retention, and trims
// the DEFAULT partition in a bounded batch.
export async function dropExpired(db, table, now = Date.now()) {
  const { column, retentionDays } = PARTITIONED[ident(table)];
  const cutoff = now - retentionDays * DAY;
  const parts = (await db.query(`SELECT c.relname FROM pg_inherits i JOIN pg_class c ON c.oid=i.inhrelid
    WHERE i.inhparent=to_regclass($1)`, [table])).rows.map(r => r.relname);
  const dropped = [];
  for (const name of parts) {
    const m = name.match(/_p(\d{4})(\d{2})(\d{2})$/);
    if (!m || name !== `${table}_p${m[1]}${m[2]}${m[3]}`) continue;
    const end = Date.UTC(+m[1], +m[2] - 1, +m[3]) + DAY;
    if (end <= cutoff) { await db.query(`DROP TABLE ${ident(name)}`); dropped.push(name); }
  }
  const trimmed = await db.query(`DELETE FROM ${table}_default WHERE ctid IN (
    SELECT ctid FROM ${table}_default WHERE ${column} < $1 LIMIT 1000 FOR UPDATE SKIP LOCKED)`, [new Date(cutoff)]);
  return { dropped, trimmed: trimmed.rowCount };
}

// One maintenance pass for every partitioned table. Runs in its own short
// transaction with a lock timeout: if chat traffic holds the parent lock the
// pass is skipped and retried a minute later instead of stalling sends.
export async function maintainPartitions(pool, now = Date.now()) {
  const db = await pool.connect();
  try {
    await db.query('BEGIN');
    await db.query("SET LOCAL lock_timeout = '2s'");
    await db.query('SELECT pg_advisory_xact_lock(93421, 3)');
    const out = {};
    for (const table of Object.keys(PARTITIONED)) {
      if (!(await db.query('SELECT to_regclass($1) AS t', [table])).rows[0].t) continue;
      out[table] = { created: await ensurePartitions(db, table, { now }), ...await dropExpired(db, table, now) };
    }
    await db.query('COMMIT');
    return out;
  } catch (e) {
    await db.query('ROLLBACK').catch(() => {});
    throw e;
  } finally { db.release(); }
}
