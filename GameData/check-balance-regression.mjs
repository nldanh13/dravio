// Frozen reference: legacy 10 Hz prototype (three seeds per profile) and six 365-day budgets.
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

function simulate(name) {
  const path = fileURLToPath(new URL('./GCD-1.0/' + name + '.mjs', import.meta.url));
  return JSON.parse(execFileSync(process.execPath, [path], { encoding: 'utf8' }));
}

const winsFloor = [9, 9, 9, 0, 9, 8, 9, 1, 9, 8, 9, 3, 9, 9, 8, 1, 8, 9, 9, 0];
const bossHpCeilings = new Map([['PVE_004', 0.5952380952380952], ['PVE_020', 0.9165566714490674]]);
const combat = simulate('simulate-combat-10hz-prototype');
assert.equal(combat.length, winsFloor.length * 9);
const failures = [];
for (const [index, floor] of winsFloor.entries()) {
  const stage = 'PVE_' + String(index + 1).padStart(3, '0');
  const rows = combat.filter(row => row.stage === stage);
  const cases = new Set(rows.map(row => row.profile + '/' + row.seed));
  for (const profile of ['balanced', 'attack_only', 'support_only']) {
    for (const seed of [11, 29, 73]) assert(cases.has(profile + '/' + seed), stage + ' missing case');
  }
  assert(rows.every(row => typeof row.win === 'boolean'), stage + ' missing outcome');
  const wins = rows.filter(row => row.win).length;
  if (wins < floor) failures.push(stage + ': ' + wins + '/9 below reference ' + floor);
  if (bossHpCeilings.has(stage)) {
    const remaining = rows.map(row => row.enemy_hp_fraction);
    assert(remaining.every(value => Number.isFinite(value) && value >= 0 && value <= 1));
    if (Math.max(...remaining) > bossHpCeilings.get(stage) + 1e-9) {
      failures.push(stage + ': worst-case remaining enemy HP increased');
    }
    console.log(stage, 'defeats', rows.filter(row => row.outcome === 'team_defeated').length,
      'timeouts', rows.filter(row => row.outcome === 'timeout').length);
  }
  if (!wins) console.warn('::warning::' + stage + ' has zero wins across all nine prototype runs');
}

const goldCeilings = new Map([
  ['2/active', 65883973], ['2/casual', 65621803],
  ['3/active', 67650399], ['3/casual', 67654343],
  ['4/active', 67804327], ['4/casual', 67790689],
]);
for (const row of simulate('simulate-budget-365')) {
  const key = row.visits_per_day + '/' + row.policy;
  const ceiling = goldCeilings.get(key);
  assert(goldCeilings.delete(key), 'Unexpected budget scenario ' + key);
  assert.equal(row.days, 365);
  const gold = row.resources.gold;
  assert(Number.isSafeInteger(gold) && gold >= 0, key + ' invalid gold');
  const totalGold = categories => Object.values(categories).reduce((sum, category) => sum + (category.gold ?? 0), 0);
  assert.equal(gold, 1500 + totalGold(row.earned) - totalGold(row.spent), key + ' gold reconciliation');
  assert.equal(row.hq, 25, key + ' progression stalled before HQ25');
  console.log(key + ' ending gold: ' + gold + ' (reference ' + ceiling + ')');
  if (gold > ceiling) failures.push(key + ' ending gold exceeds reference by ' + (gold - ceiling));
}
assert.equal(goldCeilings.size, 0, 'Missing budget scenarios');
if (failures.length) throw Error(failures.join('\n'));
