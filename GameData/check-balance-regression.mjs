// Frozen reference: legacy 10 Hz prototype (three seeds per profile) and six 365-day budgets.
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

function simulate(name) {
  const path = fileURLToPath(new URL('./GCD-1.0/' + name + '.mjs', import.meta.url));
  return JSON.parse(execFileSync(process.execPath, [path], { encoding: 'utf8' }));
}

const winsFloor = [9, 9, 9, 0, 9, 8, 9, 1, 9, 8, 9, 3, 9, 9, 8, 1, 8, 9, 9, 0];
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
  console.log(key + ' ending gold: ' + gold + ' (reference ' + ceiling + ')');
  if (gold > ceiling) failures.push(key + ' ending gold exceeds reference by ' + (gold - ceiling));
}
assert.equal(goldCeilings.size, 0, 'Missing budget scenarios');
if (failures.length) throw Error(failures.join('\n'));
