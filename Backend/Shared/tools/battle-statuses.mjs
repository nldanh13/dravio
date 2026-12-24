// The elemental statuses and reactions the battle engine plays (D09-Detail §6). Units stand still on the battlefield,
// so root, slow and knockback would do nothing: they are left out, and so is every reaction that builds on them.
// Being wet slows nobody here either, but it opens two reactions.
import assert from 'node:assert/strict';

const PLAYED = {
  STS_001: 'damage_max_hp_per_second', STS_004: 'interrupt', STS_005: 'move_speed_percent',
  STS_006: 'attack_speed_percent', STS_008: 'miss_chance_pp', STS_009: 'attack_percent',
};

export const battleStatuses = (elements, statuses) => elements.filter(e => PLAYED[e.status_id]).map(e => {
  const s = statuses.find(row => row.id === e.status_id);
  assert.ok(s.effect === PLAYED[s.id] && s.stack_rule === 'refresh_no_magnitude_stack' && (s.duration_seconds > 0 || s.effect === 'interrupt'), s.id);
  return { id: s.id, element: e.id, chance: s.proc_percent, seconds: s.duration_seconds, value: Math.abs(s.value) };
});

export const battleReactions = rules => rules.reactions.filter(r => PLAYED[r.target_status]).map(r => {
  const value = { element_component_multiplier: r.value, freeze: r.duration_seconds, spread_burn: r.max_targets }[r.effect];
  assert.ok(value > 0, r.id);
  return { id: r.id, element: r.element, status: r.target_status, effect: r.effect, value, consume: !!r.consume_status };
});
