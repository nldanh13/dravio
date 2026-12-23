import test from 'node:test';
import assert from 'node:assert/strict';
import { heavyOps, heavyBucket, HEAVY_BURST } from '../social.mjs';
import { slotStatus } from '../dr.mjs';

test('heavy social commands draw from a slow per-account bucket', () => {
  for (const op of ['create', 'join', 'leave', 'report', 'ticket', 'kick', 'transfer', 'disband'])
    assert.ok(heavyOps.has(op), op);
  for (const op of ['refresh', 'watch', 'chat', 'challenge'])
    assert.ok(!heavyOps.has(op), op);
  const allow = heavyBucket();
  for (let i = 0; i < HEAVY_BURST; i++) assert.equal(allow(), true);
  assert.equal(allow(), false, 'burst spent: the next heavy command waits about 10 s');
});

const fake = (mb, slots) => ({
  async query(sql) {
    if (sql.includes('pg_settings')) return { rows: mb === null ? [] : [{ mb }] };
    return { rows: slots };
  },
});

test('replication slots: unbounded cap, lost, unreserved and stalled slots are problems', async () => {
  const ok = await slotStatus(fake('4096', [{ name: 'replica_a', type: 'physical', active: true, status: 'reserved', retained: 1e6 }]));
  assert.deepEqual(ok.problems, []);
  assert.equal(ok.maxSlotWalKeepMb, 4096);

  const bad = await slotStatus(fake('-1', [
    { name: 'cdc', type: 'logical', active: false, status: 'extended', retained: 3 * 1024 ** 3 },
    { name: 'gone', type: 'physical', active: false, status: 'lost', retained: null },
    { name: 'near', type: 'physical', active: true, status: 'unreserved', retained: 5e9 },
  ]));
  assert.deepEqual(bad.problems, ['SLOT_WAL_UNBOUNDED', 'SLOT_INACTIVE_RETAINING:cdc', 'SLOT_LOST:gone', 'SLOT_UNRESERVED:near']);
  assert.equal(bad.ok, false);
  assert.equal(bad.slots[1].retainedMb, null);
});
