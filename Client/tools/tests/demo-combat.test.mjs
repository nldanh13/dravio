import assert from 'node:assert/strict';
import {spawnSync} from 'node:child_process';
import {readFileSync} from 'node:fs';
import {test} from 'node:test';
import {fileURLToPath} from 'node:url';
import {loadCatalog} from '../../../GameData/resolve-implementation.mjs';

const fixtures = new URL('../../Assets/_Project/Domain/Fixtures/', import.meta.url);

test('the Demo combat projection is current without rewriting the client', () => {
  const cli = fileURLToPath(new URL('../generate-demo-combat.mjs', import.meta.url));
  const file = new URL('DemoCombatCatalog.Generated.cs', fixtures);
  const before = readFileSync(file, 'utf8');
  const check = spawnSync(process.execPath, [cli], {encoding:'utf8'});
  assert.equal(check.status, 0, check.stderr);
  assert.deepEqual(JSON.parse(check.stdout), {status:'PASS', dragons:30, enemies:25, stages:20});
  assert.equal(readFileSync(file, 'utf8'), before);
});

test('battle snapshots cover each pinned lineup, encounter and skill reference', () => {
  const projected = readFileSync(new URL('DemoCombatCatalog.Generated.cs', fixtures), 'utf8');
  const skills = new Set(loadCatalog('skills').data.map(s => s.id));
  const species = loadCatalog('dragons').data;
  const enemies = loadCatalog('enemies').data;
  const stages = loadCatalog('pve_stages').data;
  for (const row of [...species, ...enemies]) {
    const {hp, atk, def} = row.base_stats;
    assert.ok(projected.includes('"' + row.id + '", (' + [hp, atk, def].join(', ') + ', '), row.id);
    for (const id of row.skill_ids ?? [row.innate_skill_id]) assert.ok(skills.has(id), id);
  }
  for (const stage of stages) {
    for (const row of stage.enemy_lineup) assert.ok(enemies.some(e => e.id === row.enemy_id), row.enemy_id);
    assert.equal(projected.includes('"' + stage.id + '"'), !!stage.boss_phase_config?.length);
  }
});
