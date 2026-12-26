// Chiếu phần P1 của GameData sang data/catalog.json và data/pve.json cho client Godot,
// cây nghiên cứu P2 cùng Học viện sang data/research.json, quần đảo P2 sang data/world.json, và cốt truyện sang data/story.json.
// P1 chỉ đọc qua resolver (manifest + SHA). Phần P2 còn khóa trong manifest nên đọc thẳng tệp nguồn,
// như Backend/Shared/tools/generate-research.mjs. Không đổi số nào.
//   node Client/tools/generate-catalog.mjs           kiểm tệp hiện có còn khớp
//   node Client/tools/generate-catalog.mjs --write   ghi lại tệp
import { readFileSync, writeFileSync } from 'node:fs';
import { loadCatalog } from '../../GameData/resolve-implementation.mjs';
import { battleReactions, battleStatuses } from '../../Backend/Shared/tools/battle-statuses.mjs';
import { APPLIED_SPECIALIZATIONS, playable } from '../../Backend/Shared/tools/research-applied.mjs';

// GameData chỉ có tên họ tiếng Việt; tên tiếng Anh theo đúng chữ của sáu Ấn cổ (ITM_081 đến ITM_086).
const FAMILY_NAMES = { FAM_001: 'Woodland', FAM_002: 'Winged', FAM_003: 'Stone', FAM_004: 'Serpent', FAM_005: 'Sky', FAM_006: 'Sea' };
const locale = file => JSON.parse(readFileSync(new URL('../../GameData/localization/' + file, import.meta.url), 'utf8')).locales;
const packs = [locale('core-vi-en-v1.json'), locale('p1-player-facing-vi-en-v2.json')];
const text = key => {
  const pack = packs.find(p => key in p.vi && key in p.en);
  if (!pack) throw Error('Missing localization ' + key);
  return [pack.vi[key], pack.en[key]];
};
const data = id => loadCatalog(id).data;
const strings = JSON.parse(readFileSync(new URL('../data/strings.json', import.meta.url), 'utf8'));
const source = name => JSON.parse(readFileSync(new URL('../../GameData/GCD-1.0/' + name, import.meta.url), 'utf8')).data;
// Hai bậc đầu đã được duyệt với hình tạm; các bậc sau chờ duyệt.
const EVOLUTION_TIERS = ['E1', 'E2', 'E3'];
const evolutions = source('evolutions.json').filter(e => EVOLUTION_TIERS.includes(e.tier)).sort((a, b) => EVOLUTION_TIERS.indexOf(a.tier) - EVOLUTION_TIERS.indexOf(b.tier)), dragons = data('dragons');
const isP1 = row => row.feature === 'P1';
const cost = o => Object.fromEntries(Object.entries(o ?? {}).filter(([, v]) => v > 0));
const reward = r => ({
  resources: Object.fromEntries(Object.entries(r).filter(([k, v]) => typeof v === 'number' && !k.startsWith('dragon_xp') && k !== 'builder_unlock')),
  items: Object.fromEntries((r.items ?? []).map(i => [i.id, i.qty])),
  egg: r.egg_species_id ?? '',
});

const liveops = JSON.parse(readFileSync(new URL('../../GameData/design/liveops-28d-v1.json', import.meta.url), 'utf8'));
for (const t of liveops.templates) if (strings['ui.fest.name.' + t.id]?.[0] !== t.name_vi) throw Error('Name of ' + t.id);
liveops.year_schedule.cycles.forEach((c, i) => { if (strings['ui.fest.season.' + (i + 1)]?.[0] !== c.theme_vi) throw Error('Name of season ' + (i + 1)); });
const festivals = {
  first_week: (Date.parse(liveops.year_schedule.example_epoch_utc + 'T00:00:00Z') / 86400000 + 3) / 7,
  milestones: liveops.scoring.milestones_days, weeks: liveops.templates.map(t => t.id),
  // Ngày lễ âm lịch chỉ có ở những năm GameData đã ghi; ngày sinh nhật game chờ ngày ra mắt.
  holidays: liveops.holidays.list.filter(h => h.calendar !== 'launch_date').map(h => {
    const id = h.id.slice(4).toLowerCase();
    if (!h.name_vi.startsWith(strings['ui.fest.holiday.' + id]?.[0])) throw Error('Name of ' + h.id);
    return { id, date: h.calendar === 'solar' ? h.anchor : '', lunar: Object.values(liveops.holidays.lunar_table[h.anchor] ?? {}), before: h.days_before, after: h.days_after };
  }),
  returning: liveops.year_schedule.cycles.map(c => liveops.returning_festivals.festivals.findIndex(f => f.id === c.festival_id) + 1),
};

// BLD_002 (Nhà thợ xây) không có trong tập công trình client P1 mà máy chủ nhận xây.
const P1_BUILDINGS = ['BLD_001', 'BLD_003', 'BLD_004', 'BLD_005', 'BLD_006', 'BLD_007', 'BLD_008', 'BLD_010', 'BLD_011'];
// Máy chủ chỉ tính phần bảo vệ của Kho cơ bản; Kho tinh thể chưa có tác dụng này.
const WAREHOUSE = 'BLD_008';
const hq = data('hq_levels'), levels = data('building_levels');
const buildings = data('buildings').filter(b => P1_BUILDINGS.includes(b.id)).map(b => {
  if (!isP1(b)) throw Error(b.id + ' is not P1');
  if (b.footprint[0] !== b.footprint[1]) throw Error(b.id + ' footprint');
  const rows = b.id === 'BLD_001'
    ? hq.map((row, i) => ({ min_hq: Math.max(1, i), cost: cost(i ? hq[i - 1].next_upgrade.cost : {}), seconds: i ? hq[i - 1].next_upgrade.seconds : 0, rate: 0, capacity: 0 }))
    : levels.filter(l => l.building_id === b.id).sort((x, y) => x.level - y.level)
      .map(l => ({ min_hq: l.min_hq, cost: cost(l.cost_each_step), seconds: l.seconds_each_step, rate: l.rate_per_hour, capacity: l.capacity, ...(b.id === WAREHOUSE && { protection: l.protection_each_resource }) }));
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
const MORE_WEEKLY = ['WEEKLY_ENHANCE', 'WEEKLY_PVE_BOOKS'];
const daily = tables.DAILY, weekly = tables.WEEKLY, materials = tables.WEEKLY_MATERIALS;
const quests = [
  ...data('quests').filter(isP1).map(q => quest('main', q.id, q.progress_event_id, q.threshold, q.reward,
    { previous: q.previous_milestone_id ?? '', name: text(`quests.${q.id}.name`) })),
  ...daily.tasks.map(t => quest('daily', t.id, t.trigger, t.threshold, t.reward)),
  quest('daily', daily.claim_all_id, 'daily_claimed', daily.required_completed, daily.claim_all),
  ...weekly.milestones.map(t => quest('weekly', t.id, t.trigger, t.threshold, t.reward)),
  quest('weekly', materials.id, materials.trigger, materials.threshold, materials.reward),
  // Còn là đề xuất trong GameData: chỉ hiện khi máy chủ mở DRAVIO_WEEKLY.
  ...MORE_WEEKLY.map(id => quest('weekly', id, tables[id].trigger, tables[id].threshold, tables[id].reward, { extra: true })),
];
const stages = data('pve_stages').filter(isP1), details = new Map(data('item_details').map(d => [d.id, d]));
// Kiểu vẽ của từng hoa văn: 1 chấm, 2 sọc, 3 gợn, 4 mạch rẽ.
const MOTIFS = Object.fromEntries([
  ['đốm rêu', 'chấm nấm', 'đốm sao', 'bông tuyết', 'sương đốm', 'bọt sóng', 'đốm vực sâu'],
  ['vệt than', 'sọc cát', 'vằn tối', 'vệt lông', 'dải mây', 'vân gỗ', 'tia sáng', 'tia nắng'],
  ['gợn nước', 'gợn sóng', 'vòng gió', 'quầng bình minh', 'lưỡi trăng', 'viền hoàng hôn'],
  ['gân lá', 'nhánh dương xỉ', 'tia sét', 'vết nứt đá', 'mạch quặng', 'rãnh nham', 'vân băng', 'vân băng biển', 'nhánh san hô'],
].flatMap((names, i) => names.map(name => [name, i + 1])));
const temper = data('genome_expression_rules').personality, tempers = ['calm_calm', 'calm_active', 'active_active'];
const gear = data('equipment_rules'), genetics = data('genetics_rules'), eggs = data('egg_storage_rules');
const feeding = data('biology_rules').auto_feed;
const progression = data('progression_rules'), learning = data('skill_learning_rules');
// Mỗi loại nguồn một dòng, giữ màn thấp nhất. Nguồn chưa mở ở P1 (sự kiện, liên minh, tháp, EX, cốt truyện) không ghi.
const itemSources = refs => {
  const seen = new Map();
  for (const ref of refs) {
    if (/^(EVT_|ALB_|TOWER|EVOLUTION_CODEX:EX|STQ_)/.test(ref)) continue;
    if (ref === 'P2_WEEKLY_CRAFT' || ref === 'P2_BLUEPRINT') { seen.set(ref, [ref === 'P2_BLUEPRINT' ? 'blueprint' : 'craft_weekly', 0]); continue; }
    const pve = /^PVE_(\d+):(?:(first|repeat)_win|ITM_\d+)$/.exec(ref);
    const kind = pve ? 'pve_' + (pve[2] ?? 'gift') : ref === 'WEEKLY_SCROLL_CHOICE' ? 'scroll_weekly' : MORE_WEEKLY.includes(ref) ? 'weekly_more' : ref.startsWith('PVE_DAILY') ? 'pve_daily' : ref.startsWith('DAILY') ? 'daily' : ref.startsWith('WEEKLY') ? 'weekly'
      : ref.startsWith('QST_') ? 'main' : ref.startsWith('REC_') ? 'recipe' : ref.startsWith('ACH_') ? 'achievement' : ref.startsWith('EVOLUTION') ? 'evolution' : ref.startsWith('FAMILY_RELIC') ? 'family'
      : null;
    if (!kind) throw Error('Unknown item source ' + ref);
    if (!seen.has(kind)) seen.set(kind, [kind, pve ? Number(pve[1]) : 0]);
  }
  if (seen.has('weekly')) seen.delete('weekly_more');
  return [...seen.values()];
};
// Các chuỗi thành tựu mà máy chủ có đếm. Chuỗi tiến hóa chỉ hiện khi máy chủ mở tiến hóa; ba thành tựu lẻ chưa có bộ đếm.
const ACHIEVEMENT_EVENTS = ['owned_species_discovered', 'breed_eggs', 'build_steps', 'pve_first_wins', 'evolve_success'];
// Trang bị bậc cao (P2) còn khóa trong bảng phát hành nên đọc thẳng tệp nguồn; `forge` đánh dấu thứ chỉ hiện khi máy chủ mở DRAVIO_FORGE.
// Gói bản địa hóa chưa có tên tiếng Anh của trang bị P2: ghép từ tên chất liệu và loại món đã có ở P1.
const MATERIALS = { 'Gỗ': 'Wooden', 'Đá': 'Stone', 'Đồng': 'Bronze', 'Bạc': 'Silver', 'Tinh thể': 'Crystal', 'Cổ': 'Ancient', 'Mây': 'Cloud', 'Sóng': 'Wave', 'Lá': 'Leaf', 'Sương': 'Mist', 'Cổ đại': 'Elder', 'Thần thoại': 'Mythic', 'Nguyên thủy': 'Primordial' };
const PIECES = { 'Nanh': 'Fang', 'Giáp': 'Armor', 'Bùa': 'Charm' };
const gearName = vi => {
  const [, piece, material, tier = ''] = /^(\S+) (.+?)( I{1,3}V?| IV)?$/.exec(vi);
  if (!PIECES[piece] || !MATERIALS[material]) throw Error('Chưa có tên tiếng Anh của ' + vi);
  return [vi, `${MATERIALS[material]} ${PIECES[piece]}${tier}`];
};
const isForge = row => row.feature === 'P2', upgrades = new Map(source('gear_upgrade_paths.json').map(p => [p.source_definition_id, p.eligible_output_ids]));
const [formGifts, tierGifts] = ['EVOLUTION_CODEX', 'EVOLUTION_MILESTONES'].map(id => source('reward_tables.json').find(t => t.id === id));
const forgeGifts = ['P2_WEEKLY_CRAFT', 'P2_BLUEPRINT'].map(id => source('reward_tables.json').find(t => t.id === id));
// Kỹ năng thám hiểm (P2) và cuộn của chúng, cũng còn khóa: chỉ có khi máy chủ mở DRAVIO_SCROLLS.
const weeklyScroll = source('reward_tables.json').find(t => t.id === 'WEEKLY_SCROLL_CHOICE'), fieldSkills = source('skills.json').filter(s => s.feature === 'P2');
const skillOnly = new Map(source('skill_effect_specs.json').map(s => [s.id, /^(?:cargo_kind|gather_node_type)_(\w+)$/.exec(s.activation_guard)?.[1]]));
const skillGifts = source('pve_stages.json').flatMap(s => s.first_win.extra_claims ?? []);
const skillRow = s => ({
  id: s.id, name: text(`skills.${s.id}.name`), description: text(`skills.${s.id}.description`), kind: s.kind, effect: s.effect,
  values: s.values_by_level, cooldowns: s.cooldown_seconds_by_level, scroll: s.learn_scroll_id, ...(skillOnly.get(s.id) && { only: skillOnly.get(s.id) }),
});
const [advanced] = source('equipment_rules.json').blueprint_unlocks, dragonSockets = [1, 1, 2, 2, 3, 3, 3]; // D05-Detail §2
const itemRow = (i, extra = {}) => {
  const detail = details.get(i.id);
  return {
    id: i.id, name: text(`items.${i.id}.name`), category: detail.ui_category, action: detail.use_action,
    seconds: /speedup$/.test(detail.ui_category) ? i.value : 0, sources: itemSources(detail.acquisition_refs), ...extra,
  };
};
const gearRow = (g, name, extra = {}) => ({
  id: g.id, name, slot: g.slot, rarity: g.rarity, min_level: g.min_dragon_level,
  stat: g.stat, value: g.base_value, percent: g.stat_unit !== 'flat', steps: g.enhance_step_pct, families: g.compatible_family_ids,
  upgrades: upgrades.get(g.id) ?? [], ...extra,
});
const recipeRow = (r, extra = {}) => ({
  id: r.id, station: r.station_id, inputs: Object.fromEntries(r.input_items.map(i => [i.id, i.qty])), gold: r.cost.gold ?? 0,
  item: r.output.item_id ?? '', gear: r.output.gear_id ?? '', qty: r.output.qty, batch_max: r.batch_max, min_hq: r.required_hq, ...extra,
});
const catalog = {
  _comment: 'Sinh bởi tools/generate-catalog.mjs từ GameData (release_candidate). Không sửa tay.',
  buildings,
  species: data('dragons').filter(isP1).map(d => {
    const stage = stages.find(s => s.id === d.source);
    return {
      id: d.id, name: text(`dragons.${d.id}.name`), element: d.primary_element, size: d.size, colors: d.colors,
      family: d.family_id, rarity: d.base_rarity, hatch_seconds: d.hatch_seconds_common, niche: text(`dragons.${d.id}.species_combat_niche`),
      source: d.source, source_hq: stage?.unlock_hq ?? 0, source_previous: stage?.previous_stage_id ?? '',
      work: d.work_stars.production, build: d.work_stars.build,
    };
  }),
  families: data('families').map(f => ({ id: f.id, name: [f.name_vi, FAMILY_NAMES[f.id]], compatible: f.compatible_family_ids })),
  items: [
    ...data('items').filter(isP1).map(i => itemRow(i)),
    ...source('items.json').filter(i => forgeGifts.some(t => t.id === i.sources[0])).map(i => itemRow(i, i.effect ? { stat: i.effect.stat + '_pct', percent: i.effect.percent } : {})),
    ...fieldSkills.map(s => itemRow(source('items.json').find(i => i.id === s.learn_scroll_id))),
  ],
  skills: [...data('skills').filter(isP1), ...fieldSkills].map(skillRow),
  scrolls: {
    weekly: { id: weeklyScroll.id, event: weeklyScroll.trigger, wins: weeklyScroll.threshold },
    gifts: Object.fromEntries(skillGifts.map(c => [c.items[0].id, c.claim_id])),
  },
  gear: [
    ...data('equipment').filter(isP1).map(g => gearRow(g, text(`equipment.${g.id}.name`))),
    ...source('equipment.json').filter(isForge).map(g => gearRow(g, gearName(g.name_vi), { sockets: g.socket_count, lines: g.substat_count, options: g.substat_options })),
  ],
  recipes: [
    ...data('recipes').filter(isP1).map(r => recipeRow(r)),
    ...source('recipes.json').filter(isForge).map(r => recipeRow(r, { forge: true, blueprint: r.required_unlock_id === advanced.id })),
  ],
  breeding: data('breeding').filter(isP1).map(b => ({ parents: b.parent_species_ids, children: Object.fromEntries(b.child_species_weights.map(c => [c.id, c.probability_bp])) })),
  achievements: ACHIEVEMENT_EVENTS.map(event => ({ event, steps: data('achievements').filter(a => isP1(a) && a.progress_event_id === event).map(a => ({
    id: a.id, goal: a.threshold, reward: { resources: { leader_xp: a.reward.leader_xp }, items: Object.fromEntries(a.reward.items.map(i => [i.id, i.qty])), egg: '' },
  })) })),
  forge: {
    weekly: { id: forgeGifts[0].id, days: forgeGifts[0].threshold, items: Object.fromEntries(forgeGifts[0].reward.items.map(i => [i.id, i.qty])) },
    blueprint: { id: forgeGifts[1].id, hq: forgeGifts[1].threshold, wins: forgeGifts[1].additional_requirements.pve_first_wins, item: advanced.item_id, unlock: advanced.id, unlock_hq: advanced.hq_min },
  },
  rules: {
    evolution: {
      tiers: EVOLUTION_TIERS.map(tier => {
        const e = evolutions.find(e => e.tier === tier);
        return { hq: e.required_hq, level: e.required_level, age: ['juvenile', 'adult'].indexOf(e.required_age) + 1, skill: e.required_skill_level,
          cost: Object.fromEntries(Object.entries(e.cost).filter(([, amount]) => amount > 0)), seconds: e.seconds,
          ...(e.items?.length && { items: Object.fromEntries(e.items.map(i => [i.id, i.qty])) }), ...(e.lineage_rule_id && { lineage: true }) };
      }),
      cap: evolutions[0].level_cap_bonus, attempts: source('evolution_rules.json').base_attempts, extra: source('evolution_rules.json').extension_max, essence: source('evolution_rules.json').extension_essence_item_id,
      caps: progression.rarity_level_cap,
      gifts: { xp: EVOLUTION_TIERS.map(tier => formGifts.reward_by_tier[tier].dragon_xp), form: Object.values(formGifts.reward_by_tier.E1.items[0]), tier: Object.values(tierGifts.reward.items[0]) },
    },
    rarities: gear.rarity_order,
    owned_cap: progression.dragon_roster_policy.ownership_cap_by_hq.map(row => row.owned_cap),
    era: hq.map(row => row.era),
    crew_speed: data('builder_rules').combined_speeds.map(speed => Math.round(speed * 100)),
    auto_feed: {
      below: feeding.trigger_hunger_below, to: feeding.target_hunger, reserve_percent: Math.round(feeding.reserve_protected_food_fraction * 100),
      protection_base: data('resources').find(r => r.id === 'food').protection_base, protection_building: 'BLD_008',
      protection_by_level: levels.filter(l => l.building_id === 'BLD_008').sort((x, y) => x.level - y.level).map(l => l.protection_each_resource),
    },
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
    genes: {
      potentials: genetics.potential_loci, stars: genetics.star_thresholds,
      // Gen ngoại hình và kiểu trội che kiểu lặn; rỗng khi cả hai cùng hiện.
      looks: Object.fromEntries(data('genetics').slice(0, data('genome_expression_rules').appearance_diploid_count)
        .map(g => [g.id, g.expression === 'codominant' ? '' : g.alleles[0]])),
      // Dự báo lúc lai: độ lệch quanh trung bình bố mẹ và tổng tiềm năng tối đa theo độ hiếm.
      sigma: genetics.polygenic_sigma, budgets: genetics.potential_budgets,
    },
    // Tính cách chỉ đổi cách rồng cư xử trên đảo, theo thứ tự calm_calm, calm_active, active_active.
    personality: {
      idle: tempers.map(t => { const a = temper.activity[t]; return [a.walk, a.rest, a.observe, a.signature]; }),
      social: tempers.map(t => temper.sociability[t].social_attempt_probability),
    },
    skills: { learned_max: learning.learned_max, slot_unlocks: learning.slot_unlocks, teaching: {
      level: learning.teaching.teacher_min_skill_level, gold: learning.teaching.gold_base, eras: learning.teaching.era_multipliers,
    } },
    gear: {
      slot_levels: ['attack', 'defense', 'support'].map(slot => gear.slot_unlock_level[slot]), max_enhance: gear.max_enhance, presets: gear.presets_per_dragon,
      gold: gear.enhance_gold_base.map(gold => gold * gear.era_multiplier[0]), stones: gear.enhance_stones, stone: gear.enhance_stone_id,
      success: gear.success_percent, pity: gear.pity_fail_max,
      dragon_sockets: dragonSockets, line_values: gear.substat_roll.value_options_percent, line_weights: gear.substat_roll.value_weights.map(w => Math.round(w * 100)),
    },
  },
  quests,
  obstacles: data('obstacles').map(o => {
    if (strings['ui.obs.name.' + o.id]?.[0] !== o.name_vi) throw Error('Name of ' + o.id);
    const [[resource, amount]] = Object.entries(o.reward);
    return { id: o.id, size: o.footprint[0], gold: o.cost.gold, seconds: o.seconds, resource, amount, era_factors: o.era_cost_reward_multipliers };
  }),
  road_prices: data('roads').map((r, i) => {
    if (r.era !== i + 1 || strings['ui.road.name.' + r.era]?.[0] !== r.name_vi) throw Error('Name of ' + r.id);
    return r.cost.gold;
  }),
  mastery: (rules => ({
    exp: rules.mastery_exp_to_level, bonus: rules.mastery_bonus_percent, base: rules.mastery_individual_cap.base, max: rules.mastery_individual_cap.max,
    win: rules.mastery_xp_per_battle.win, loss: rules.mastery_xp_per_battle.loss, synergy: [0, 0, 2, 3, 4, 5].map(n => n && rules.team_synergy_pct[n]),
  }))(data('element_rules')),
  battle_statuses: battleStatuses(data('elements'), data('statuses')),
  battle_reactions: battleReactions(data('element_rules')),
  layouts: { hq: source('island_rules.json').layout_slots_unlock_hq, cooldown: source('island_rules.json').layout_switch_cooldown_seconds },
  // Chờ mở trong manifest nên đọc thẳng tệp nguồn; máy chủ chỉ bán khi có cờ.
  decorations: source('decorations.json').map(d => {
    if (strings['ui.decor.name.' + d.id]?.[0] !== d.name_vi) throw Error('Name of ' + d.id);
    return { id: d.id, size: d.footprint[0], gold: d.cost.gold, hq: d.unlock_hq };
  }),
  // Tốc độ chưa dùng trong trận nên không kể, để không hứa điều chưa có.
  evolutions: evolutions.map(e => {
    const look = source('evolution_visuals.json').find(v => v.id === e.id), tier = EVOLUTION_TIERS.indexOf(e.tier) + 1;
    if (strings['ui.evo.name.' + e.id]?.[0] !== e.name_vi) throw Error('Name of ' + e.id);
    return {
      id: e.id, name: strings['ui.evo.name.' + e.id], species: e.species_id, tier, from: tier === 1 ? '' : e.from_id, branch: e.branch,
      // Bậc một và bậc ba đòi tiềm năng. base là tiềm năng của loài, cho rồng không có bố mẹ.
      ...(e.required_gene && { gene: e.required_gene.locus, least: e.required_gene.min,
        base: dragons.find(d => d.id === e.species_id).genome_baseline[genetics.potential_loci.indexOf(e.required_gene.locus)] }),
      gains: { hp: e.stat_bonus_pct.hp, atk: e.stat_bonus_pct.atk, def: e.stat_bonus_pct.def }, tint: look.palette.base, accent: look.palette.accent,
    };
  }),
  // Gen ngoại hình vẽ lên thân rồng: độ lệch màu của bảng B so với bảng A, vì model tô theo chân dung chứ không theo mã màu này.
  phenotypes: Object.fromEntries(source('species_phenotypes.json').map(({ id, loci: l }) => {
    if (!MOTIFS[l.pattern_a.variant.motif] || l.pattern_b.variant.motif !== l.pattern_a.variant.motif) throw Error('Motif of ' + id);
    return [id, {
      base: [l.base_color.palette_a.hex, l.base_color.palette_b.hex], second: [l.secondary_color.palette_a.hex, l.secondary_color.palette_b.hex],
      base_share: l.base_color.heterozygous.coverage[1], second_share: l.secondary_color.heterozygous.coverage[1],
      eye: l.eye_color.variant.hex, motif: MOTIFS[l.pattern_a.variant.motif], flanks: l.pattern_a.variant.coverage, ends: l.pattern_b.variant.coverage,
      edge: l.scale_b.variant.accent_color, edge_width: l.scale_b.variant.edge_width_ratio,
      horn: l.horn.variant.length_multiplier, tail: l.tail.variant.tip_scale, glow: l.vfx.variant.color, glow_power: l.vfx.variant.emission,
    }];
  })),
  // Bốn sự kiện tuần (LIVEOPS_28D_V1). Tuần đếm từ thứ Hai, giờ UTC, như Festivals.cs.
  festivals,
  land: data('island_expansions').map(e => ({ grid: e.grid[0], hq: e.unlock_hq, seconds: e.seconds, cost: e.cost })),
  // Thẻ Hành trình đầu tiên. Bước 10 là P2 nên máy chủ đổi thành Nhà chính 4, cùng phần thưởng (S04 §5).
  journey: data('tutorial_steps').filter(s => s.section === 'first_journey').map(s => {
    const { completion_event: event, quest_reward: r } = s.structured;
    return { id: s.id, event: isP1(s) ? event : 'hq4', reward: reward(r), builder: r.builder_unlock ?? 0 };
  }),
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
// Học viện và 52 nút nghiên cứu. Tên nằm ở data/strings.json vì GameData chỉ có tiếng Việt; ở đây chỉ kiểm cho khớp.
const techs = source('research.json'), open = playable(techs);
const specs = source('specializations.json').filter(s => APPLIED_SPECIALIZATIONS.includes(s.effect));
const weekend = source('event_catalog.json').find(e => e.id === 'EVT_RESEARCH_WEEKEND');
if (strings['ui.event.weekend.name']?.[0] !== weekend.name_vi) throw Error('Name of ' + weekend.id);
const academy = source('buildings.json').find(b => b.id === 'BLD_009');
const research = {
  _comment: catalog._comment,
  academy: {
    id: academy.id, name: strings['ui.research.title'], footprint: academy.footprint[0], unlock_hq: academy.unlock_hq,
    produces: '', prebuilt: false, first_build_free: false, max_instances: 1, second_hq: 0, second_cost: {},
    levels: source('building_levels_release.json').filter(l => l.building_id === academy.id).sort((x, y) => x.level - y.level)
      .map(l => ({ min_hq: l.min_hq, cost: cost(l.cost_each_step), seconds: l.seconds_each_step, rate: 0, capacity: 0 })),
  },
  nodes: techs.map(t => {
    const id = t.canonical_id;
    if (strings['ui.research.name.' + id]?.[0] !== t.name_vi) throw Error('Name of ' + id);
    return {
      id, branch: t.branch_key, era: t.era, unlock_hq: t.unlock_hq, playable: open.has(id),
      prerequisites: Object.fromEntries(t.canonical_prerequisites.map(p => [p.id, p.level])),
      // Nút chưa có tác dụng trên máy chủ thì chưa kể tác dụng, để không hứa điều chưa có.
      effects: open.has(id) ? t.effects.map(e => ({ stat: e.stat_key, values: e.values_by_level, cap: e.research_cap ?? 0 })) : [],
      levels: t.levels.map(l => ({ cost: cost(l.cost), seconds: l.seconds })),
    };
  }),
  // Chuyên môn công trình (D04-Detail §5) và ngưỡng xong miễn phí, theo thời đại I–V.
  specializations: specs.map(s => {
    if (strings['ui.spec.name.' + s.id.split('_')[2]]?.[0] !== s.name_vi) throw Error('Name of ' + s.id);
    return { id: s.id, type: s.building_id, effect: s.effect, values: s.values };
  }),
  specialization_change: {
    second_tier_era: specs[0].unlock_era[1], cost_percent: Math.round(specs[0].switch_cost_fraction * 100),
    seconds: [1, 2, 3, 4, 5].map(era => specs[0].switch_seconds_by_era[Math.max(2, era)]),
  },
  // Cuối tuần đầu mỗi tháng (D20.35). Lịch viết trong event_rules.gd, khớp ResearchWeekend.cs.
  weekend: { cut: weekend.effect.research_duration_reduction_pct, seconds: weekend.duration_seconds },
  free_finish: source('builder_rules.json').free_finish_thresholds_seconds.map(f => f.seconds),
};
// Bản đồ quần đảo: điểm và tuyến. Tên cũng nằm ở data/strings.json.
const ruins = JSON.parse(readFileSync(new URL('../../Backend/Shared/tools/ruin-tiers.json', import.meta.url), 'utf8'));
const world = {
  _comment: catalog._comment,
  pois: source('world_pois.json').map(p => {
    if (strings['ui.world.name.' + p.id]?.[0] !== p.name_vi) throw Error('Name of ' + p.id);
    return { id: p.id, type: p.type, resource: p.resource ?? '', tier: p.tier ?? 0, x: p.position[0], y: p.position[1], min_hq: p.min_hq, stock: p.stock ?? 0 };
  }),
  ruins: { poi: ruins.poi_id, tiers: ruins.tiers.map(t => ({ tier: t.tier, tech: t.tech_id, stat: t.stat_key, stage: t.encounter_stage_id, gold: t.first_win_reward.gold })) },
  routes: source('world_routes.json').map(r => ({ from: r.from_id, to: r.to_id, tiles: r.distance_tiles, sea: r.terrain === 'sea' })),
};
// Hành trình đảo: 5 chương, 25 nhiệm vụ. Lời thoại có gói chữ riêng, còn chờ người bản ngữ duyệt tiếng Anh.
const tale = locale('gated-story-vi-en-v1.json');
const line = (key, original) => {
  if (!tale.en[key] || tale.vi[key] !== original) throw Error('Story text ' + key);
  return [tale.vi[key], tale.en[key]];
};
const story = {
  _comment: catalog._comment,
  chapters: source('story_chapters.json').map(c => {
    const key = `story_chapters.${c.id}.`;
    return { id: c.id, name: line(key + 'name', c.name_vi), npc: line(key + 'npc_name', c.npc_name_vi), summary: line(key + 'summary', c.summary_vi), hq: c.recommended_hq };
  }),
  quests: source('story_quests.json').map(q => {
    if (!q.claim_once || !q.retroactive || q.mandatory_for_hq) throw Error('Rules of ' + q.id);
    const said = (name, field = name) => line(`story_quests.${q.id}.${name}`, q[field + '_vi']);
    return {
      id: q.id, chapter: q.chapter_id, event: q.progress_event_id, threshold: q.threshold, previous: q.previous_story_quest_id ?? '', reward: reward(q.reward),
      name: said('name'), task: said('description'), start: said('dialogue_start'), complete: said('dialogue_complete'), companion: said('dialogue_companion'),
    };
  }),
};
for (const [name, content] of [['catalog', catalog], ['pve', pve], ['research', research], ['world', world], ['story', story]]) {
  const file = new URL(`../data/${name}.json`, import.meta.url), json = JSON.stringify(content, null, 1) + '\n';
  if (process.argv.includes('--write')) writeFileSync(file, json);
  else if (readFileSync(file, 'utf8').replaceAll('\r\n', '\n') !== json) throw Error('Run node Client/tools/generate-catalog.mjs --write');
}
console.log(`PASS ${buildings.length} buildings, ${catalog.species.length} species, ${quests.length} quests, ${pveStages.length} stages`);
