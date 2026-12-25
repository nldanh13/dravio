// Mirror achievements.json in AchievementCatalog.cs (D20-Detail §5). Run with --write after the source changes.
import assert from 'node:assert/strict';
import {readFileSync, writeFileSync} from 'node:fs';
import {loadCatalog} from '../../../GameData/resolve-implementation.mjs';

const text = value => value == null ? 'null' : JSON.stringify(value);
const rows = loadCatalog('achievements').data.map(a => {
  assert.deepEqual([a.claim_once, a.combat_buff, a.title_effect ?? 'cosmetic_only'], [true, 0, 'cosmetic_only'], a.id);
  assert.deepEqual(Object.keys(a.reward).filter(k => !['leader_xp', 'items'].includes(k)), [], a.id);
  const items = a.reward.items ?? [];
  assert.ok(items.length <= 1 && items.every(i => i.qty === 1), a.id);
  const values = [a.id, a.title, a.name_vi, a.description_vi, a.progress_event_id].map(text);
  return `            c.Add(${[...values, a.threshold, text(a.previous_milestone_id), a.reward.leader_xp ?? 0, text(items[0]?.id)].join(', ')});`;
});
const target = new URL('../Domain/State/AchievementCatalog.cs', import.meta.url);
const current = readFileSync(target, 'utf8').replaceAll('\r\n', '\n');
const expected = current.replace(/(?: {12}c\.Add\(.*\);\n)+/, rows.join('\n') + '\n');
if (process.argv.includes('--write')) writeFileSync(target, expected);
else assert.equal(current, expected, 'Run node Backend/Shared/tools/generate-achievements.mjs --write');
console.log(`PASS ${rows.length} achievements`);
