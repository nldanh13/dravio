// Chiếu phần P1 của GameData sang data/catalog.json và data/pve.json cho client Godot.
// Chỉ đọc qua resolver (manifest + SHA), không đọc JSON theo glob và không đổi số nào.
//   node Client/tools/generate-catalog.mjs           kiểm tệp hiện có còn khớp
//   node Client/tools/generate-catalog.mjs --write   ghi lại tệp
import { readFileSync, writeFileSync } from 'node:fs';
import { loadCatalog } from '../../GameData/resolve-implementation.mjs';

const locale = file => JSON.parse(readFileSync(new URL('../../GameData/localization/' + file, import.meta.url), 'utf8')).locales;
const packs = [locale('core-vi-en-v1.json'), locale('p1-player-facing-vi-en-v2.json')];
const text = key => {
  const pack = packs.find(p => key in p.vi && key in p.en);
  if (!pack) throw Error('Missing localization ' + key);
  return [pack.vi[key], pack.en[key]];
};
const data = id => loadCatalog(id).data;
const isP1 = row => row.feature === 'P1';
const cost = o => Object.fromEntries(Object.entries(o ?? {}).filter(([, v]) => v > 0));
const reward = r => ({
  resources: Object.fromEntries(Object.entries(r).filter(([k, v]) => typeof v === 'number' && !k.startsWith('dragon_xp'))),
  items: Object.fromEntries((r.items ?? []).map(i => [i.id, i.qty])),
  egg: r.egg_species_id ?? '',
});

// BLD_002 (Nhà thợ xây) không có trong tập công trình client P1 mà máy chủ nhận xây.
const P1_BUILDINGS = ['BLD_001', 'BLD_003', 'BLD_004', 'BLD_005', 'BLD_006', 'BLD_007', 'BLD_008', 'BLD_010', 'BLD_011'];
const hq = data('hq_levels'), levels = data('building_levels');
const buildings = data('buildings').filter(b => P1_BUILDINGS.includes(b.id)).map(b => {
  if (!isP1(b)) throw Error(b.id + ' is not P1');
  if (b.footprint[0] !== b.footprint[1]) throw Error(b.id + ' footprint');
  const rows = b.id === 'BLD_001'
    ? hq.map((row, i) => ({ min_hq: Math.max(1, i), cost: cost(i ? hq[i - 1].next_upgrade.cost : {}), seconds: i ? hq[i - 1].next_upgrade.seconds : 0, rate: 0, capacity: 0 }))
    : levels.filter(l => l.building_id === b.id).sort((x, y) => x.level - y.level)
      .map(l => ({ min_hq: l.min_hq, cost: cost(l.cost_each_step), seconds: l.seconds_each_step, rate: l.rate_per_hour, capacity: l.capacity }));
  if (rows.length !== b.max_level) throw Error(b.id + ' levels');
  return {
    id: b.id, name: text(`buildings.${b.id}.name`), footprint: b.footprint[0], unlock_hq: b.unlock_hq,
    produces: b.produces ?? '', prebuilt: b.prebuilt, first_build_free: b.first_build_free, max_instances: b.max_instances,
    second_hq: b.second_instance?.hq ?? 0, second_cost: cost(b.second_instance?.cost), levels: rows,
  };
});
if (buildings.length !== P1_BUILDINGS.length) throw Error('P1 building set changed');

const quest = (tab, id, event, threshold, r, extra = {}) => ({ id, tab, event, threshold, previous: '', name: ['', ''], reward: reward(r), ...extra });
const tables = Object.fromEntries(data('reward_tables').map(t => [t.id, t]));
const daily = tables.DAILY, weekly = tables.WEEKLY, materials = tables.WEEKLY_MATERIALS;
const quests = [
  ...data('quests').filter(isP1).map(q => quest('main', q.id, q.progress_event_id, q.threshold, q.reward,
    { previous: q.previous_milestone_id ?? '', name: text(`quests.${q.id}.name`) })),
  ...daily.tasks.map(t => quest('daily', t.id, t.trigger, t.threshold, t.reward)),
  quest('daily', daily.claim_all_id, 'daily_claimed', daily.required_completed, daily.claim_all),
  ...weekly.milestones.map(t => quest('weekly', t.id, t.trigger, t.threshold, t.reward)),
  quest('weekly', materials.id, materials.trigger, materials.threshold, materials.reward),
];
const stages = data('pve_stages').filter(isP1), details = new Map(data('item_details').map(d => [d.id, d]));
const gear = data('equipment_rules'), genetics = data('genetics_rules'), eggs = data('egg_storage_rules');
const progression = data('progression_rules'), learning = data('skill_learning_rules');
// Mỗi loại nguồn một dòng, giữ màn thấp nhất. Nguồn chưa mở ở P1 (sự kiện, liên minh, tháp, tiến hóa, cốt truyện) không ghi.
const itemSources = refs => {
  const seen = new Map();
  for (const ref of refs) {
    if (/^(EVT_|ALB_|TOWER|EVOLUTION|STQ_)/.test(ref)) continue;
    const pve = /^PVE_(\d+):(first|repeat)_win$/.exec(ref);
    const kind = pve ? 'pve_' + pve[2] : ref.startsWith('PVE_DAILY') ? 'pve_daily' : ref.startsWith('DAILY') ? 'daily' : ref.startsWith('WEEKLY') ? 'weekly'
      : ref.startsWith('QST_') ? 'main' : ref.startsWith('REC_') ? 'recipe' : ref.startsWith('ACH_') ? 'achievement' : ref.startsWith('FAMILY_RELIC') ? 'family'
      : null;
    if (!kind) throw Error('Unknown item source ' + ref);
    if (!seen.has(kind)) seen.set(kind, [kind, pve ? Number(pve[1]) : 0]);
  }
  return [...seen.values()];
};
const catalog = {
  _comment: 'Sinh bởi tools/generate-catalog.mjs từ GameData (release_candidate). Không sửa tay.',
  buildings,
  species: data('dragons').filter(isP1).map(d => {
    const stage = stages.find(s => s.id === d.source);
    return {
      id: d.id, name: text(`dragons.${d.id}.name`), element: d.primary_element, size: d.size, colors: d.colors,
      family: d.family_id, rarity: d.base_rarity, hatch_seconds: d.hatch_seconds_common, niche: text(`dragons.${d.id}.species_combat_niche`),
      source: d.source, source_hq: stage?.unlock_hq ?? 0, source_previous: stage?.previous_stage_id ?? '',
    };
  }),
  // Tên họ chỉ có tiếng Việt trong GameData.
  families: data('families').map(f => ({ id: f.id, name: [f.name_vi, f.name_vi], compatible: f.compatible_family_ids })),
  items: data('items').filter(isP1).map(i => {
    const detail = details.get(i.id);
    return {
      id: i.id, name: text(`items.${i.id}.name`), category: detail.ui_category, action: detail.use_action,
      seconds: /speedup$/.test(detail.ui_category) ? i.value : 0, sources: itemSources(detail.acquisition_refs),
    };
  }),
  skills: data('skills').filter(isP1).map(s => ({
    id: s.id, name: text(`skills.${s.id}.name`), description: text(`skills.${s.id}.description`), kind: s.kind, effect: s.effect,
    values: s.values_by_level, cooldowns: s.cooldown_seconds_by_level, scroll: s.learn_scroll_id,
  })),
  gear: data('equipment').filter(isP1).map(g => ({
    id: g.id, name: text(`equipment.${g.id}.name`), slot: g.slot, rarity: g.rarity, min_level: g.min_dragon_level,
    stat: g.stat, value: g.base_value, percent: g.stat_unit !== 'flat', steps: g.enhance_step_pct, families: g.compatible_family_ids,
  })),
  recipes: data('recipes').filter(isP1).map(r => ({
    id: r.id, station: r.station_id, inputs: Object.fromEntries(r.input_items.map(i => [i.id, i.qty])), gold: r.cost.gold ?? 0,
    item: r.output.item_id ?? '', gear: r.output.gear_id ?? '', qty: r.output.qty, batch_max: r.batch_max, min_hq: r.required_hq,
  })),
  breeding: data('breeding').filter(isP1).map(b => ({ parents: b.parent_species_ids, children: Object.fromEntries(b.child_species_weights.map(c => [c.id, c.probability_bp])) })),
  rules: {
    rarities: gear.rarity_order,
    owned_cap: progression.dragon_roster_policy.ownership_cap_by_hq.map(row => row.owned_cap),
    era: hq.map(row => row.era),
    egg_base: eggs.base_slots, egg_max: eggs.max_slots, egg_per_two_nest_levels: eggs.slots_per_two_nest_levels,
    hatch_rarity: genetics.hatch.rarity_multipliers, hatch_min: genetics.hatch.base_seconds_by_size.small, hatch_max: genetics.hatch.max_seconds,
    breed: {
      satiety: genetics.breed_requirements.hunger, energy: genetics.breed_requirements.energy, health: genetics.breed_requirements.health,
      food: genetics.breed_cost.food, gold: genetics.breed_cost.gold, cost_rarity: genetics.breed_cost.rarity_multipliers, cost_era: genetics.breed_cost.era_multipliers,
      seconds: genetics.breed_time.base_seconds, seconds_max: genetics.breed_time.max_seconds, time_rarity: genetics.breed_time.rarity_multipliers, time_size: genetics.breed_time.size_multipliers,
      rest: genetics.cooldown.base_seconds, rest_max: genetics.cooldown.max_seconds, rest_size: genetics.cooldown.size_multipliers, rest_rarity: genetics.cooldown.rarity_increment,
      rarity_weights: genetics.rarity_delta_weights.map(w => [w.delta, Math.round(w.p * 10000)]), rarity_cap: genetics.rarity_cap_index,
      primary_bp: Math.round(genetics.element.primary_parent_probability * 10000),
    },
    skills: { learned_max: learning.learned_max, slot_unlocks: learning.slot_unlocks },
    gear: {
      slot_levels: ['attack', 'defense', 'support'].map(slot => gear.slot_unlock_level[slot]), max_enhance: gear.max_enhance, presets: gear.presets_per_dragon,
      gold: gear.enhance_gold_base.map(gold => gold * gear.era_multiplier[0]), stones: gear.enhance_stones, stone: gear.enhance_stone_id,
      success: gear.success_percent, pity: gear.pity_fail_max,
    },
  },
  quests,
};
// Mẫu hiệu ứng của kỹ năng theo cách chọn mục tiêu (AN04 §4.1). Đòn một mục tiêu tầm dưới 3 ô là đánh gần.
const SHAPES = {
  cone_3_tiles: 'cone', enemy_cone: 'cone', enemy_circle_self: 'nova', radius_2_tiles: 'nova', enemy_circle_target: 'burst', allies_circle_self: 'pulse', self: 'aura',
  lowest_hp_ally: 'beam', lowest_hp_other_ally: 'beam', highest_missing_hp_ally: 'beam', highest_atk_ally: 'beam', nearest_other_ally: 'beam', frontline_ally_pair: 'beam',
};
const shape = s => {
  if (s.kind !== 'active') return 'proc';
  const known = SHAPES[s.target] ?? (s.target.includes('enemy') ? s.range_tiles < 3 ? 'strike' : 'projectile' : null);
  if (!known) throw Error('No effect shape for ' + s.id);
  return known;
};
// Dữ liệu trận PvE để riêng: chỉ màn đánh PvE nạp tệp này.
const pveStages = data('pve_stages').filter(isP1).map(s => ({
  id: s.id, unlock_hq: s.unlock_hq, previous: s.previous_stage_id ?? '', level: s.recommended_dragon_level, team: s.recommended_team_size,
  foes: s.enemy_lineup.map(e => ({ id: e.enemy_id, level: e.level })), first_win: reward(s.first_win), repeat_win: reward(s.repeat_win),
  boss_phases: (s.boss_phase_config ?? []).map(p => ({ action: p.action, telegraph: p.telegraph_seconds })), environment: s.battlefield.environment_id, timeout: s.timeout_seconds,
}));
const foes = new Set(pveStages.flatMap(s => s.foes.map(f => f.id)));
const pve = {
  _comment: catalog._comment,
  stages: pveStages,
  enemies: data('enemies').filter(e => foes.has(e.id)).map(e => ({ id: e.id, element: e.primary_element, boss: e.boss, ranged: e.basic_attack.range_tiles > 2 })),
  matchups: Object.fromEntries(data('elements').map(e => [e.id, Object.fromEntries(Object.entries(e.matchups).filter(([, v]) => v !== 1))])),
  skills: Object.fromEntries(data('skills').filter(isP1).map(s => [s.id, { name: text(`skills.${s.id}.name`), shape: shape(s), effect: s.effect }])),
};
for (const [name, content] of [['catalog', catalog], ['pve', pve]]) {
  const file = new URL(`../data/${name}.json`, import.meta.url), json = JSON.stringify(content, null, 1) + '\n';
  if (process.argv.includes('--write')) writeFileSync(file, json);
  else if (readFileSync(file, 'utf8').replaceAll('\r\n', '\n') !== json) throw Error('Run node Client/tools/generate-catalog.mjs --write');
}
console.log(`PASS ${buildings.length} buildings, ${catalog.species.length} species, ${quests.length} quests, ${pveStages.length} stages`);
