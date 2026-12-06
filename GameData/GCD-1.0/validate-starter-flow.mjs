import assert from 'node:assert/strict';
import { loadCatalog, manifest } from '../resolve-implementation.mjs';

const data = key => loadCatalog(key).data;
const starter = data('dragons').find(row => row.id === 'DRG_001');
const recipe = data('recipes').find(row => row.id === 'REC_002');
const fang = data('equipment').find(row => row.id === recipe.output.gear_id);
const rules = data('equipment_rules');
assert.equal(fang.id, 'GEA_001');
assert(fang.compatible_family_ids.includes(starter.family_id));
assert.equal(recipe.required_hq, fang.required_unlock_hq);
assert.equal(fang.min_dragon_level, rules.slot_unlock_level[fang.slot]);

const steps = data('tutorial_steps').filter(row => manifest.feature_flags[row.feature]);
const mandatory = steps.filter(row => row.section === 'mandatory');
const visited = new Set();
let event = null;
while (event !== 'tutorial_done') {
  const next = mandatory.filter(row => row.structured.previous_event === event);
  assert.equal(next.length, 1, 'Missing or ambiguous step after ' + event);
  const step = next[0];
  assert(!visited.has(step.id), 'Cycle at ' + step.id);
  assert(step.structured.advance_only_after_commit && step.structured.replay_safe);
  visited.add(step.id);
  event = step.structured.completion_event;
}
assert.equal(visited.size, mandatory.length, 'Unreachable mandatory step');
assert(!steps.some(row => row.id === 'TUT_026'), 'Deferred P2 journey entered P1');

const scrolls = data('items').filter(item => item.feature === 'P1' && item.kind === 'skill_scroll');
const skills = data('skills');
for (const scroll of scrolls) {
  assert.equal(skills.filter(skill => skill.learn_scroll_id === scroll.id).length, 1, scroll.id);
}
const events = new Set(data('progress_event_rules').map(row => row.id));
for (const achievement of data('achievements')) {
  assert(events.has(achievement.progress_event_id), achievement.id);
  assert.equal(achievement.claim_rule.entitlement_key, 'uid:' + achievement.id);
}
