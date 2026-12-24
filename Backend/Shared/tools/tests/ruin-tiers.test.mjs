import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const read = path => readFileSync(new URL('../../../../' + path, import.meta.url), 'utf8');

test('Expeditions.cs pays the ruin tiers and landing gifts written in the data files', () => {
  const rules = read('Backend/Shared/Domain/State/Expeditions.cs'), map = read('Backend/Shared/Domain/State/WorldCatalog.cs');
  for (const t of JSON.parse(read('Backend/Shared/tools/ruin-tiers.json')).tiers)
    assert.ok(rules.includes(`(${t.tier}, "${t.stat_key}", "${t.encounter_stage_id}", ${t.first_win_reward.gold})`), t.tech_id);
  const gifts = JSON.parse(read('GameData/GCD-1.0/world_pois.json')).data.filter(p => p.first_discovery_reward);
  assert.equal(gifts.length, 3);
  for (const p of gifts) {
    const [[id, amount]] = Object.entries(p.first_discovery_reward);
    assert.match(map, new RegExp(`Poi\\("${p.id}".*, "${id}", ${amount}\\);`));
  }
});
