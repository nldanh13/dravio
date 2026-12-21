import test from 'node:test';
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import pg from 'pg';
import { statements, target, applySchema, schemaTransaction, createIndexConcurrently } from '../schema.mjs';

test('schema scripts split on top-level semicolons only', () => {
  const list = statements(`
    -- leading comment; with a semicolon
    CREATE TABLE IF NOT EXISTS a (x text CHECK (x ~ '^[a;b]$'), y text DEFAULT 'it''s;');
    CREATE OR REPLACE FUNCTION f() RETURNS trigger LANGUAGE plpgsql AS
      $$ BEGIN RAISE EXCEPTION 'no; way'; END $$;
    CREATE INDEX IF NOT EXISTS a_x ON a (x)`);
  assert.equal(list.length, 3);
  assert.match(list[0], /it''s;'\)$/);
  assert.match(list[1], /END \$\$$/);
  assert.deepEqual(target(list[0]), { kind: 'relation', name: 'a' });
  assert.equal(target(list[1]), null);
  assert.deepEqual(target(list[2]), { kind: 'relation', name: 'a_x' });
  assert.deepEqual(target('CREATE UNIQUE INDEX IF NOT EXISTS u ON a (x) WHERE y IS NULL'), { kind: 'relation', name: 'u' });
  assert.deepEqual(target('ALTER TABLE dravio_members ADD COLUMN IF NOT EXISTS rank smallint'),
    { kind: 'column', table: 'dravio_members', name: 'rank' });
  assert.throws(() => statements("SELECT 'open"), /Unterminated/);
});

const url = process.env.DRAVIO_TEST_DATABASE_URL;
const script = `
  CREATE TABLE IF NOT EXISTS t (id int PRIMARY KEY, body text);
  CREATE INDEX IF NOT EXISTS t_body ON t (body);
  ALTER TABLE t ADD COLUMN IF NOT EXISTS extra int`;

test('an up-to-date schema boots without waiting on a busy table', { skip: !url && 'needs DRAVIO_TEST_DATABASE_URL', timeout: 20000 }, async t => {
  const name = 'schema_' + randomUUID().replaceAll('-', '').slice(0, 12);
  const pool = new pg.Pool({ connectionString: url, max: 4, options: `-c search_path=${name}` });
  const writer = new pg.Client({ connectionString: url, options: `-c search_path=${name}` });
  await writer.connect();
  t.after(async () => {
    await writer.query('ROLLBACK').catch(() => {});
    await writer.query(`DROP SCHEMA IF EXISTS ${name} CASCADE`);
    await writer.end(); await pool.end();
  });
  await writer.query(`CREATE SCHEMA ${name}`);

  assert.equal(await schemaTransaction(pool, db => applySchema(db, script)), 3, 'first boot creates everything');

  // A long write holds ROW EXCLUSIVE. The old CREATE INDEX IF NOT EXISTS and
  // ADD COLUMN IF NOT EXISTS would queue behind it and block later readers.
  await writer.query('BEGIN');
  await writer.query('INSERT INTO t VALUES (1, $1)', ['busy']);
  const started = Date.now();
  assert.equal(await schemaTransaction(pool, db => applySchema(db, script), { lockTimeoutMs: 200, attempts: 1 }), 0);
  assert.ok(Date.now() - started < 1000, 'no lock wait on an existing schema');

  // Real DDL behind the busy writer fails fast, then succeeds once it is gone.
  const retries = [];
  const pending = schemaTransaction(pool, db => db.query('ALTER TABLE t ADD COLUMN later int'),
    { lockTimeoutMs: 100, attempts: 6, backoffMs: 50, onRetry: n => retries.push(n) });
  await new Promise(r => setTimeout(r, 300));
  const reader = await pool.query('SELECT count(*)::int AS n FROM t');
  assert.equal(reader.rows[0].n, 0, 'readers are not stuck behind the waiting ALTER');
  await writer.query('COMMIT');
  await pending;
  assert.ok(retries.length >= 1, 'lock timeouts were retried');
  await assert.rejects(
    (async () => { await writer.query('BEGIN'); await writer.query('LOCK TABLE t IN ROW EXCLUSIVE MODE');
      try { await schemaTransaction(pool, db => db.query('ALTER TABLE t ADD COLUMN never int'), { lockTimeoutMs: 50, attempts: 2, backoffMs: 10 }); }
      finally { await writer.query('ROLLBACK'); } })(),
    e => e.code === '55P03', 'gives up after the last attempt');

  // Concurrent index on a populated table, idempotent.
  await pool.query("INSERT INTO t (id, body) SELECT g, 'b' || g FROM generate_series(10, 500) g");
  assert.equal(await createIndexConcurrently(pool, 't_id_body', 'ON t (id, body)'), true);
  assert.equal(await createIndexConcurrently(pool, 't_id_body', 'ON t (id, body)'), false);
  await assert.rejects(createIndexConcurrently(pool, 'bad name', 'ON t (id)'), /index name/);
});
