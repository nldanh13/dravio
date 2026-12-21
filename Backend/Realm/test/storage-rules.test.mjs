import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { scan, scanDirectory } from '../ddl-lint.mjs';
import { SPAN_ATTRIBUTES, labelSet, otlpPayload } from '../trace.mjs';

test('every foreign key in the realm schema has an index and no key is 32-bit', () => {
  const result = scanDirectory(fileURLToPath(new URL('..', import.meta.url)));
  assert.deepEqual(result.problems, []);
  assert.ok(result.foreignKeys >= 29, 'the scan still sees the schema');
});

test('the lint catches a missing FK index, a partial index and serial keys', () => {
  const sql = (body) => [['x.mjs', 'await q(`' + body + '`)']];
  assert.match(scan(sql(`CREATE TABLE IF NOT EXISTS c (id uuid PRIMARY KEY, p uuid REFERENCES parent)`)).problems[0],
    /c\(p\) → parent/);
  assert.deepEqual(scan(sql(`CREATE TABLE c (a text, p uuid, PRIMARY KEY (p,a), FOREIGN KEY (p) REFERENCES parent)`)).problems, []);
  assert.equal(scan(sql(`CREATE TABLE c (a text, p uuid, FOREIGN KEY (a,p) REFERENCES parent);
    CREATE INDEX IF NOT EXISTS c_p ON c (p, a DESC)`)).problems.length, 0, 'column order inside the prefix is free');
  assert.equal(scan(sql(`CREATE TABLE c (p uuid REFERENCES parent);
    CREATE INDEX c_p ON c (p) WHERE p IS NOT NULL`)).problems.length, 1, 'a partial index does not cover the FK check');
  assert.equal(scan([['y.mjs', "await q(`CREATE TABLE c (p uuid REFERENCES parent)`);\n" +
    "await createIndexConcurrently(pool, 'c_p', 'ON c (p)');"]]).problems.length, 0);
  const narrow = scan(sql(`CREATE TABLE l (id serial PRIMARY KEY); CREATE TABLE m (id int GENERATED ALWAYS AS IDENTITY);
    CREATE TABLE ok (id bigint GENERATED ALWAYS AS IDENTITY, n bigserial)`)).problems;
  assert.equal(narrow.length, 2);
  assert.match(narrow.join('\n'), /l\.id là serial/);
});

test('metric and span labels stay bounded', () => {
  const label = labelSet(3);
  assert.equal(label('UI_breed_confirm'), 'UI_breed_confirm');
  assert.equal(label('player 42'), 'other', 'not a name');
  assert.equal(label('x'.repeat(65)), 'other');
  assert.equal(label('a'), 'a');
  assert.equal(label('b'), 'b');
  assert.equal(label('c'), 'other', 'past the cap a new value collapses');
  assert.equal(label('a'), 'a', 'known values keep their label');

  const payload = otlpPayload('s', 'r', [{ traceId: 't', spanId: 's', name: 'n', start: 1n, end: 2n,
    attributes: { 'dravio.endpoint': 'UI_x', account_id: 'u-1', 'dravio.trace': 'abc' } }]);
  const keys = payload.resourceSpans[0].scopeSpans[0].spans[0].attributes.map(a => a.key);
  assert.deepEqual(keys, ['dravio.endpoint']);
  assert.ok(SPAN_ATTRIBUTES.every(k => !/account|player|uid|guild|trace/.test(k)));
});

const url = process.env.DRAVIO_TEST_DATABASE_URL;
test('two hosts building the same index at boot do not drop each other\'s build', { skip: !url && 'needs DRAVIO_TEST_DATABASE_URL', timeout: 30000 }, async t => {
  const pg = (await import('pg')).default;
  const { randomUUID } = await import('node:crypto');
  const { createIndexConcurrently } = await import('../schema.mjs');
  const name = 'fkidx_' + randomUUID().replaceAll('-', '').slice(0, 12);
  const pools = [0, 1].map(() => new pg.Pool({ connectionString: url, max: 2, options: `-c search_path=${name}` }));
  t.after(async () => {
    await pools[0].query(`DROP SCHEMA IF EXISTS ${name} CASCADE`);
    await Promise.all(pools.map(p => p.end()));
  });
  await pools[0].query(`CREATE SCHEMA ${name}`);
  await pools[0].query('CREATE TABLE child (id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, parent uuid)');
  await pools[0].query('INSERT INTO child (parent) SELECT gen_random_uuid() FROM generate_series(1, 50000)');
  const built = await Promise.all(pools.map(p => createIndexConcurrently(p, 'child_parent', 'ON child (parent)')));
  assert.deepEqual(built.sort(), [false, true], 'one host builds, the other finds it valid');
  const { rows: [state] } = await pools[0].query(`SELECT i.indisvalid FROM pg_index i JOIN pg_class c ON c.oid=i.indexrelid
    JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname=$1 AND c.relname='child_parent'`, [name]);
  assert.equal(state.indisvalid, true);
});
