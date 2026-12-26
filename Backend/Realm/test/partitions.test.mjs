import test from 'node:test';
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import pg from 'pg';
import { detachLegacy, adoptLegacy, ensurePartitions, dropExpired, partitionName } from '../partitions.mjs';

const url = process.env.WINGS_TEST_DATABASE_URL;
const DAY = 86_400_000;
const now = Date.UTC(2026, 11, 21, 15);

test('chat partitions: legacy table adopted, expired days dropped, default trimmed',
  { skip: !url && 'needs WINGS_TEST_DATABASE_URL' }, async t => {
  const db = new pg.Client({ connectionString: url });
  await db.connect();
  const schema = 'parts_' + randomUUID().replaceAll('-', '').slice(0, 12);
  t.after(async () => { await db.query(`DROP SCHEMA ${schema} CASCADE`); await db.end(); });
  await db.query(`CREATE SCHEMA ${schema}; SET search_path=${schema}`);

  // A plain table and index as an older build created them.
  await db.query(`CREATE TABLE wings_messages (realm_id text NOT NULL, body text NOT NULL,
      sent_at timestamptz NOT NULL, message_id uuid NOT NULL DEFAULT gen_random_uuid());
    CREATE INDEX wings_messages_expiry ON wings_messages (realm_id,sent_at)`);
  for (const [body, age] of [['old', 40], ['recent', 3], ['today', 0]])
    await db.query('INSERT INTO wings_messages (realm_id,body,sent_at) VALUES ($1,$2,$3)', ['home', body, new Date(now - age * DAY)]);

  const legacy = await detachLegacy(db, 'wings_messages');
  assert.equal(legacy, 'wings_messages_unpartitioned');
  assert.equal(await detachLegacy(db, 'wings_messages'), null, 'nothing left to detach');
  await db.query(`CREATE TABLE wings_messages (realm_id text NOT NULL, body text NOT NULL,
      sent_at timestamptz NOT NULL, message_id uuid NOT NULL DEFAULT gen_random_uuid()) PARTITION BY RANGE (sent_at);
    CREATE INDEX IF NOT EXISTS wings_messages_expiry ON wings_messages (realm_id,sent_at)`);
  assert.equal(await adoptLegacy(db, 'wings_messages', legacy, now), 2, 'rows past retention are not copied');
  assert.equal((await db.query("SELECT to_regclass('wings_messages_unpartitioned') AS t")).rows[0].t, null);
  assert.equal((await db.query("SELECT 1 FROM pg_indexes WHERE schemaname=current_schema() AND indexname='wings_messages_expiry' AND tablename='wings_messages'")).rowCount, 1,
    'the index name was freed and recreated on the partitioned table');
  const where = (await db.query('SELECT body, tableoid::regclass::text AS part FROM wings_messages ORDER BY body')).rows;
  assert.deepEqual(where, [{ body: 'recent', part: partitionName('wings_messages', now - 3 * DAY) },
    { body: 'today', part: partitionName('wings_messages', now) }]);

  // Idempotent: a second pass creates nothing.
  assert.equal(await ensurePartitions(db, 'wings_messages', { now }), 0);
  // A row moved before every created day lands in DEFAULT and is trimmed there.
  await db.query("INSERT INTO wings_messages (realm_id,body,sent_at) VALUES ('home','stray',$1)", [new Date(now - 90 * DAY)]);
  assert.equal((await db.query("SELECT tableoid::regclass::text AS p FROM wings_messages WHERE body='stray'")).rows[0].p, 'wings_messages_default');

  // 35 days later the 'recent' day (and every day before the cutoff) is dropped whole.
  const later = now + 35 * DAY;
  await ensurePartitions(db, 'wings_messages', { now: later });
  const { dropped, trimmed } = await dropExpired(db, 'wings_messages', later);
  assert.ok(dropped.includes(partitionName('wings_messages', now - 3 * DAY)));
  assert.ok(dropped.includes(partitionName('wings_messages', now)));
  assert.equal(trimmed, 1);
  assert.equal((await db.query('SELECT count(*)::int AS n FROM wings_messages')).rows[0].n, 0);
  assert.equal((await dropExpired(db, 'wings_messages', later)).dropped.length, 0);
});
