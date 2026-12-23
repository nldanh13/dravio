import assert from 'node:assert/strict';
import { EventEmitter } from 'node:events';
import test from 'node:test';
import pg from 'pg';
import { evictStale, poolOptions } from '../db.mjs';

// Minimal stand-in for pg.Client, driven by the real pg-pool.
class FakeClient extends EventEmitter {
  constructor() { super(); this._queryable = true; this._ending = false; FakeClient.made++; }
  connect(callback) { setImmediate(() => callback(null)); }
  query(text, ...rest) {
    const error = text === 'WRITE' ? Object.assign(Error('read-only'), { code: '25006' })
      : text === 'DUP' ? Object.assign(Error('duplicate'), { code: '23505' }) : null;
    const callback = typeof rest.at(-1) === 'function' ? rest.at(-1) : null;
    if (callback) { setImmediate(() => callback(error, error ? undefined : { rows: [] })); return undefined; }
    return error ? Promise.reject(error) : Promise.resolve({ rows: [] });
  }
  end() { this._ending = true; this._queryable = false; setImmediate(() => this.emit('end')); return Promise.resolve(); }
}
FakeClient.made = 0;

test('pool options bound socket lifetime and keep explicit settings', () => {
  const o = poolOptions({ max: 4, idleTimeoutMillis: 5 });
  assert.equal(o.maxLifetimeSeconds, 300);
  assert.equal(o.keepAlive, true);
  assert.equal(o.idleTimeoutMillis, 5);
  assert.equal(o.max, 4);
});

test('a client that saw a read-only error is destroyed, not reused', async () => {
  FakeClient.made = 0;
  let evicted = 0;
  const pool = evictStale(new pg.Pool({ Client: FakeClient, max: 1 }), () => evicted++);
  const first = await pool.connect();
  await assert.rejects(first.query('WRITE'), { code: '25006' });
  first.release();
  assert.equal(evicted, 1);
  assert.equal(first._ending, true);
  const second = await pool.connect();
  assert.notEqual(second, first);
  second.release();
  assert.equal(FakeClient.made, 2);
  await pool.end();
});

test('pool.query read-only failures and ordinary errors', async () => {
  FakeClient.made = 0;
  let evicted = 0;
  const pool = evictStale(new pg.Pool({ Client: FakeClient, max: 1 }), () => evicted++);
  await assert.rejects(pool.query('DUP'), { code: '23505' });
  const kept = await pool.connect();
  await kept.query('SELECT 1');
  await assert.rejects(kept.query('DUP'), { code: '23505' });
  kept.release();
  assert.equal(evicted, 0);
  await assert.rejects(pool.query('WRITE'), { code: '25006' });
  assert.equal(evicted, 1);
  await pool.end();
});
