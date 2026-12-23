// Test expectations only. Runtime rules are still resolved by the backend.
import assert from 'node:assert/strict';
import { mkdirSync, realpathSync, writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { loadCatalog, manifest } from '../../../../GameData/resolve-implementation.mjs';

export function careExpectations() {
  assert.equal(manifest.deployment_allowed, false);
  const tutorial = loadCatalog('tutorial_steps').data.find(row => row.id === 'TUT_010');
  assert.equal(manifest.feature_flags[tutorial.feature], true);
  const levels = loadCatalog('dragon_xp_levels').data;
  const initial = levels.find(row => row.level === tutorial.structured.reward.dragon_level);
  const target = levels.find(row => row.level === initial.level + 1);
  const food = target.cumulative_xp - initial.cumulative_xp;
  assert.ok(Number.isSafeInteger(food) && food > 0);
  // D05/D06 manual feeding grants one XP per food, including at full satiety.
  // The separate one-time tutorial exception is represented by initial_xp.
  return {
    format_version: 1,
    initial_level: initial.level,
    initial_xp: initial.cumulative_xp,
    target_level: target.level,
    target_xp: target.cumulative_xp,
    food_qty: food,
  };
}

const canonical = path => {
  const value = realpathSync(path);
  return process.platform === 'win32' ? value.toLowerCase() : value;
};
if (process.argv[1] && canonical(process.argv[1]) === canonical(fileURLToPath(import.meta.url))) {
  assert.equal(process.argv.length, 3, 'Supply the test output JSON path');
  const output = resolve(process.argv[2]);
  mkdirSync(dirname(output), { recursive: true });
  writeFileSync(output, JSON.stringify(careExpectations()) + '\n', 'utf8');
}
