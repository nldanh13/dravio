// Boot-time schema statements without the PostgreSQL lock queue trap.
//
// All realms share one database. A DDL statement that waits for a table lock
// also blocks every later read and write of that table behind it, so one host
// restart could freeze chat in every realm for the whole statement_timeout.
// Two rules keep a restart harmless:
//
// 1. Statements whose object already exists are skipped before they ask for
//    a lock. `CREATE INDEX IF NOT EXISTS` and `ALTER TABLE ... ADD COLUMN IF
//    NOT EXISTS` still take SHARE / ACCESS EXCLUSIVE locks when there is
//    nothing to do; on an up-to-date schema a boot now takes no table lock.
// 2. Whatever still has to run does so with a short lock_timeout. If a lock
//    is not granted in time the whole transaction rolls back and is retried
//    with backoff instead of queuing in front of player traffic.
//
// A new index on a table that already holds rows belongs in
// createIndexConcurrently, outside any transaction (see OPERATIONS.md).

export const LOCK_TIMEOUT_MS = 2000;
const LOCK_NOT_AVAILABLE = '55P03';

// Splits a multi-statement script on top-level semicolons, keeping quoted
// strings, dollar-quoted bodies and -- comments intact. Comments are dropped.
export function statements(sql) {
  const out = [];
  let current = '', i = 0;
  while (i < sql.length) {
    const c = sql[i];
    if (c === '-' && sql[i + 1] === '-') {
      const end = sql.indexOf('\n', i);
      i = end < 0 ? sql.length : end;
      continue;
    }
    if (c === "'") {
      let j = i + 1;
      for (;;) {
        j = sql.indexOf("'", j);
        if (j < 0) throw Error('Unterminated string in schema');
        if (sql[j + 1] === "'") { j += 2; continue; }
        break;
      }
      current += sql.slice(i, j + 1);
      i = j + 1;
      continue;
    }
    if (c === '$') {
      const tag = /^\$[A-Za-z_]*\$/.exec(sql.slice(i));
      if (tag) {
        const end = sql.indexOf(tag[0], i + tag[0].length);
        if (end < 0) throw Error('Unterminated dollar quote in schema');
        current += sql.slice(i, end + tag[0].length);
        i = end + tag[0].length;
        continue;
      }
    }
    if (c === ';') {
      if (current.trim()) out.push(current.trim());
      current = '';
      i++;
      continue;
    }
    current += c;
    i++;
  }
  if (current.trim()) out.push(current.trim());
  return out;
}

const INDEX = /^CREATE\s+(?:UNIQUE\s+)?INDEX\s+(?:CONCURRENTLY\s+)?IF\s+NOT\s+EXISTS\s+([a-z_][a-z0-9_]*)\s/i;
const TABLE = /^CREATE\s+TABLE\s+IF\s+NOT\s+EXISTS\s+([a-z_][a-z0-9_]*)\s/i;
const COLUMN = /^ALTER\s+TABLE\s+([a-z_][a-z0-9_]*)\s+ADD\s+COLUMN\s+IF\s+NOT\s+EXISTS\s+([a-z_][a-z0-9_]*)\s/i;

// What an idempotent statement creates, or null when it must always run.
export function target(statement) {
  let m = INDEX.exec(statement);
  if (m) return { kind: 'relation', name: m[1].toLowerCase() };
  m = TABLE.exec(statement);
  if (m) return { kind: 'relation', name: m[1].toLowerCase() };
  m = COLUMN.exec(statement);
  if (m) return { kind: 'column', table: m[1].toLowerCase(), name: m[2].toLowerCase() };
  return null;
}

// Catalog reads take no table locks. Relations are looked up in the current
// schema, the same place the unqualified DDL would create them.
async function present(db, wanted) {
  const relations = [...new Set(wanted.filter(t => t.kind === 'relation').map(t => t.name))];
  const columns = wanted.filter(t => t.kind === 'column');
  const have = new Set();
  if (relations.length) {
    const { rows } = await db.query(`SELECT c.relname FROM pg_class c
      JOIN pg_namespace n ON n.oid=c.relnamespace
      LEFT JOIN pg_index i ON i.indexrelid=c.oid
      WHERE n.nspname=current_schema() AND c.relname=ANY($1) AND coalesce(i.indisvalid,true)`, [relations]);
    for (const r of rows) have.add('relation:' + r.relname);
  }
  if (columns.length) {
    const { rows } = await db.query(`SELECT table_name, column_name FROM information_schema.columns
      WHERE table_schema=current_schema() AND table_name=ANY($1)`, [[...new Set(columns.map(c => c.table))]]);
    for (const r of rows) have.add(`column:${r.table_name}.${r.column_name}`);
  }
  return t => have.has(t.kind === 'relation' ? 'relation:' + t.name : `column:${t.table}.${t.name}`);
}

// Runs only the statements of `sql` whose objects are missing. Statements are
// applied in order; an object created by an earlier statement of the same
// script is detected before the later ones run only if it existed at the
// start, which is fine because every statement stays idempotent.
export async function applySchema(db, sql) {
  const list = statements(sql);
  const targets = list.map(target);
  const exists = await present(db, targets.filter(Boolean));
  let ran = 0;
  for (let k = 0; k < list.length; k++) {
    if (targets[k] && exists(targets[k])) continue;
    await db.query(list[k]);
    ran++;
  }
  return ran;
}

const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));

// One schema transaction with a lock timeout, retried while a lock is busy.
// `advisory` is taken first, before the timeout applies, so two hosts that
// initialize at once still wait for each other as before.
export async function schemaTransaction(pool, fn, {
  advisory = null, lockTimeoutMs = LOCK_TIMEOUT_MS, attempts = 8, backoffMs = 250, onRetry = () => {},
} = {}) {
  for (let attempt = 1; ; attempt++) {
    const db = await pool.connect();
    try {
      await db.query('BEGIN');
      if (advisory) await db.query('SELECT pg_advisory_xact_lock($1,$2)', advisory);
      await db.query(`SET LOCAL lock_timeout = ${Math.floor(lockTimeoutMs)}`);
      const result = await fn(db);
      await db.query('COMMIT');
      return result;
    } catch (error) {
      await db.query('ROLLBACK').catch(() => {});
      if (error?.code !== LOCK_NOT_AVAILABLE || attempt >= attempts) throw error;
      onRetry(attempt);
    } finally { db.release(); }
    const wait = Math.min(backoffMs * 2 ** (attempt - 1), 8000);
    await sleep(wait / 2 + Math.random() * wait / 2);
  }
}

// Shorthand for a script with no other work in its transaction.
export const ensureSchema = (pool, sql, options) => schemaTransaction(pool, db => applySchema(db, sql), options);

// Adds an index to a table that already has rows without blocking writes.
// Must run outside a transaction. A failed concurrent build leaves an
// INVALID index behind; it is dropped and rebuilt on the next attempt.
// Not for partitioned parents: PostgreSQL cannot build those concurrently.
// Realms share one database and boot at the same time, so builds take a
// session advisory lock: a second host must not see another host's index
// mid-build (INVALID) and drop it. The lock is polled with try-lock: a
// session blocked inside pg_advisory_lock holds a snapshot, and the
// concurrent build waits for old snapshots, so the two would deadlock.
export async function createIndexConcurrently(pool, name, definition, {
  lockTimeoutMs = LOCK_TIMEOUT_MS, attempts = 8, backoffMs = 250,
} = {}) {
  if (!/^[a-z_][a-z0-9_]*$/.test(name)) throw Error('index name');
  if (!/^(UNIQUE\s+)?ON\s/i.test(definition.trim())) throw Error('index definition');
  for (let attempt = 1; ; attempt++) {
    const db = await pool.connect();
    let locked = false;
    try {
      for (let wait = 50; !(locked = (await db.query('SELECT pg_try_advisory_lock(93421, 9) AS ok')).rows[0].ok);
        wait = Math.min(wait * 2, 2000)) await sleep(wait);
      await db.query(`SET lock_timeout = ${Math.floor(lockTimeoutMs)}`);
      const { rows: [state] } = await db.query(`SELECT i.indisvalid AS valid FROM pg_class c
        JOIN pg_namespace n ON n.oid=c.relnamespace JOIN pg_index i ON i.indexrelid=c.oid
        WHERE n.nspname=current_schema() AND c.relname=$1`, [name]);
      if (state?.valid) return false;
      if (state) await db.query(`DROP INDEX CONCURRENTLY IF EXISTS ${name}`);
      const unique = /^UNIQUE\s/i.test(definition.trim());
      const rest = definition.trim().replace(/^UNIQUE\s+/i, '');
      await db.query(`CREATE ${unique ? 'UNIQUE ' : ''}INDEX CONCURRENTLY IF NOT EXISTS ${name} ${rest}`);
      return true;
    } catch (error) {
      if (error?.code !== LOCK_NOT_AVAILABLE || attempt >= attempts) throw error;
    } finally {
      await db.query('RESET lock_timeout').catch(() => {});
      if (locked) await db.query('SELECT pg_advisory_unlock(93421, 9)').catch(() => {});
      db.release();
    }
    const wait = Math.min(backoffMs * 2 ** (attempt - 1), 8000);
    await sleep(wait / 2 + Math.random() * wait / 2);
  }
}
