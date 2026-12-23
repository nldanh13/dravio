import test from 'node:test';
import assert from 'node:assert/strict';
import { hqProgress } from '../events.mjs';

test('progress.hq fires on first sight per session and on level-up only', () => {
  const p = hqProgress();
  assert.deepEqual(p.observe('a', 3), { hq: 3, from: null });
  assert.equal(p.observe('a', 3), null, 'routine profile pushes are silent');
  assert.deepEqual(p.observe('a', 4), { hq: 4, from: 3 });
  assert.equal(p.observe('a', 2), null, 'never backwards');
  for (const bad of [undefined, null, 0, -1, 1.5, '5']) assert.equal(p.observe('b', bad), null);
  p.forget('a');
  assert.deepEqual(p.observe('a', 4), { hq: 4, from: null }, 'next session dates offline level-ups');
});
