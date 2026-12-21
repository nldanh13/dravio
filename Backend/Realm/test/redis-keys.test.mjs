import test from 'node:test';
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { createClient } from 'redis';
import { realmKey, migrateLegacyKeys } from '../redis-keys.mjs';
import { key as killKey, channel } from '../killswitch.mjs';
import { streamKey } from '../events.mjs';

// Redis Cluster hashes only the text inside the first {...}.
const hashTag = k => k.match(/\{([^}]+)\}/)?.[1];

test('every realm key shares one hash tag, so multi-key commands survive a cluster', () => {
  const keys = [killKey('home'), channel('home'), streamKey('home'), realmKey('home', 'guild', 'changed')];
  assert.deepEqual(keys, ['dravio:{home}:kill', 'dravio:{home}:kill:changed', 'dravio:{home}:events', 'dravio:{home}:guild:changed']);
  assert.ok(keys.every(k => hashTag(k) === 'home'));
  assert.throws(() => realmKey('Home'), /realm id/);
  assert.throws(() => realmKey('a}b'), /realm id/);
});

test('legacy keys move once at startup and keep paused features paused',
  { skip: !process.env.DRAVIO_TEST_REDIS_URL && 'needs DRAVIO_TEST_REDIS_URL' }, async t => {
  const redis = createClient({ url: process.env.DRAVIO_TEST_REDIS_URL });
  await redis.connect();
  const realm = 'keys-' + randomUUID().slice(0, 8);
  t.after(async () => { await redis.del([killKey(realm), streamKey(realm), 'dravio:' + realm + ':kill']); redis.destroy(); });
  await redis.hSet('dravio:' + realm + ':kill', 'breeding', '{"reason":"egg loop"}');
  await redis.xAdd('dravio:' + realm + ':events', '*', { e: '1' });
  assert.deepEqual(await migrateLegacyKeys(redis, realm), ['kill', 'events']);
  assert.equal(await redis.hGet(killKey(realm), 'breeding'), '{"reason":"egg loop"}');
  assert.equal(await redis.xLen(streamKey(realm)), 1);
  assert.equal(await redis.exists('dravio:' + realm + ':kill'), 0);
  // Second run is a no-op and never overwrites the new key.
  await redis.hSet('dravio:' + realm + ':kill', 'chat', '{}');
  assert.deepEqual(await migrateLegacyKeys(redis, realm), []);
  assert.equal(await redis.hGet(killKey(realm), 'chat'), null);
});
