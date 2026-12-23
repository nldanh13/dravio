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
const catalog = {
  _comment: 'Sinh bởi tools/generate-catalog.mjs từ GameData (release_candidate). Không sửa tay.',
  buildings,
  species: data('dragons').filter(isP1).map(d => ({ id: d.id, name: text(`dragons.${d.id}.name`), element: d.primary_element, size: d.size, colors: d.colors })),
  items: data('items').filter(isP1).map(i => ({ id: i.id, name: text(`items.${i.id}.name`) })),
  quests,
};
// Dữ liệu trận PvE để riêng: chỉ màn đánh PvE nạp tệp này.
const stages = data('pve_stages').filter(isP1).map(s => ({
  id: s.id, unlock_hq: s.unlock_hq, previous: s.previous_stage_id ?? '', level: s.recommended_dragon_level, team: s.recommended_team_size,
  foes: s.enemy_lineup.map(e => ({ id: e.enemy_id, level: e.level })), first_win: reward(s.first_win), repeat_win: reward(s.repeat_win),
  boss_phases: s.boss_phase_config?.length ?? 0, environment: s.battlefield.environment_id, timeout: s.timeout_seconds,
}));
const foes = new Set(stages.flatMap(s => s.foes.map(f => f.id)));
const pve = {
  _comment: catalog._comment,
  stages,
  enemies: data('enemies').filter(e => foes.has(e.id)).map(e => ({ id: e.id, element: e.primary_element, boss: e.boss })),
  matchups: Object.fromEntries(data('elements').map(e => [e.id, Object.fromEntries(Object.entries(e.matchups).filter(([, v]) => v !== 1))])),
  skills: Object.fromEntries(data('skills').filter(isP1).map(s => [s.id, text(`skills.${s.id}.name`)])),
};
for (const [name, content] of [['catalog', catalog], ['pve', pve]]) {
  const file = new URL(`../data/${name}.json`, import.meta.url), json = JSON.stringify(content, null, 1) + '\n';
  if (process.argv.includes('--write')) writeFileSync(file, json);
  else if (readFileSync(file, 'utf8').replaceAll('\r\n', '\n') !== json) throw Error('Run node Client/tools/generate-catalog.mjs --write');
}
console.log(`PASS ${buildings.length} buildings, ${catalog.species.length} species, ${quests.length} quests, ${stages.length} stages`);
