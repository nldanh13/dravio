import test from 'node:test';
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { mkdtemp, readdir, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import pg from 'pg';
import { simulate } from '../battle.mjs';
import { createBattleInputs, loadBattleInput, MAX_CAPTURE_BYTES } from '../battle-inputs.mjs';
import { replayInput } from '../replay-battle.mjs';
import { takeCapture } from '../worker.mjs';

const url = process.env.DRAVIO_TEST_DATABASE_URL;
const squad = (atk, element) => [0, 1, 2].map(i => ({ atk: atk + i, def: 20, hp: 400, element,
  factors: { fire: 120, water: 80, earth: 100 } }));

test('worker capture is read once and removed', async () => {
  const directory = await mkdtemp(join(tmpdir(), 'dravio-capture-'));
  try {
    assert.equal(await takeCapture(directory), null);
    await writeFile(join(directory, 'battle-input.bin'), Buffer.from([1, 2, 3]));
    assert.deepEqual([...await takeCapture(directory)], [1, 2, 3]);
    assert.deepEqual(await readdir(directory), []);
  } finally { await rm(directory, { recursive: true, force: true }); }
});

test('battle inputs: duel replays exactly, tampering is detected, retention prunes',
  { skip: !url && 'needs DRAVIO_TEST_DATABASE_URL' }, async t => {
  const schema = 'inputs_' + randomUUID().replaceAll('-', '').slice(0, 12);
  const pool = new pg.Pool({ connectionString: url, max: 2, options: `-c search_path=${schema}` });
  t.after(async () => { await pool.query(`DROP SCHEMA ${schema} CASCADE`); await pool.end(); });
  await pool.query(`CREATE SCHEMA ${schema}`);
  const inputs = await createBattleInputs({ pool, realmId: 'home', build: 'test-build' });

  const match = randomUUID(), left = squad(60, 'fire'), right = squad(55, 'water');
  const { rounds } = simulate(match, left, right);
  const player = randomUUID();
  const id = await inputs.recordDuel(player, { match, left, right, rounds });
  const row = await loadBattleInput(pool, id);
  assert.equal(row.kind, 'duel');
  assert.equal(row.build, 'test-build');
  assert.equal((await replayInput(row)).same, true);
  row.duel.left[0].atk += 30;
  assert.equal((await replayInput(row)).same, false, 'changed stats must not reproduce');

  // A PvE capture is stored as-is; a damaged copy is refused before running C#.
  const pve = await loadBattleInput(pool, await inputs.recordPve(player, Buffer.from('capture')));
  assert.equal(pve.capture.toString(), 'capture');
  pve.capture = Buffer.from('changed');
  assert.deepEqual(await replayInput(pve), { same: false, detail: 'capture damaged' });
  assert.equal(await inputs.recordPve(player, Buffer.alloc(MAX_CAPTURE_BYTES + 1)), null);
  assert.equal(inputs.stats.skipped, 1);

  await pool.query(`UPDATE dravio_battle_inputs SET created_at = now() - interval '73 hours' WHERE input_id=$1`, [id]);
  assert.equal(await inputs.prune(), 1);
  assert.equal(await loadBattleInput(pool, id), null);
  assert.ok(await loadBattleInput(pool, pve.id), 'recent input kept');
});
