// ENGINE_V1: deterministic PvE battle engine (D13 Detail §§2–11, approved
// 2026-12-15, see Backend/vs2/ENGINE_CONTRACT_PROPOSAL.md).
//
// Pure module: no I/O, clock, Math.random or floating point in battle logic.
// Input is an immutable server snapshot (stats already assembled by the server
// from the DB); the private seed never appears in the result or the replay.
// This module does not admit requests, persist anything or grant rewards.
import { baseDamage, durationTicks } from './combat-math.mjs';
import { compileElementDamageRules, elementalDamageComponents } from './element-damage.mjs';
import { seedPrivateRng, privateChanceBp } from './seeded-rolls.mjs';
import { compileStatComponents, enemyComponents } from './combat-stat-components.mjs';
import { encodeReplay, toBase64 } from './battle-replay.mjs';

export const ENGINE_VERSION = 'ENGINE_V1';

const need = (ok, label) => { if (!ok) throw new TypeError('ENGINE_V1: ' + label); };
const isInt = (x, min = 0, max = Number.MAX_SAFE_INTEGER) => Number.isSafeInteger(x) && x >= min && x <= max;
const cmp = (a, b) => (a < b ? -1 : a > b ? 1 : 0);
function deepFreeze(x) { if (x && typeof x === 'object') { for (const v of Object.values(x)) deepFreeze(v); Object.freeze(x); } return x; }

// Catalog decimal (≤ 3 places) to exact milli integer.
function milli(x) {
  const s = String(x);
  need(/^-?\d+(\.\d{1,3})?$/.test(s), 'catalog decimal ' + s);
  const neg = s.startsWith('-');
  const [a, b = ''] = s.replace('-', '').split('.');
  const v = Number(a + b.padEnd(3, '0'));
  return neg ? -v : v;
}
const ticksOf = (seconds) => durationTicks(milli(seconds), 10);
// floor(a * b / d) for non-negative safe integers via BigInt.
function mulDiv(a, b, d) { return Number((BigInt(a) * BigInt(b)) / BigInt(d)); }
// round half up of a/b for non-negative BigInt.
function roundHalfUp(n, d) { return (2n * n + d) / (2n * d); }
function chebyshev(a, b) { return Math.max(Math.abs(a.x - b.x), Math.abs(a.y - b.y)); }
const cell = (v) => Math.floor(v / 1000);

// ---------------------------------------------------------------- rules
const COMBAT_PASSIVES = new Set(['defense_pct', 'dodge_pct', 'accuracy_pct', 'attack_pct', 'attack_speed_pct', 'hp_pct']);
const COMBAT_ACTIVES = new Set(['attack', 'heal_max_hp_pct', 'shield_max_hp_pct', 'slow_duration', 'atk_buff_pct', 'def_buff_pct']);
const PASSIVE_CONDITIONS = new Set(['always', 'while_hp_above_50', 'while_hp_at_or_below_50']);
const ENEMY_PRIORITY = { nearest: 'nearest', lowest_hp: 'lowest_hp', highest_atk: 'strongest' };
const TACTIC_PRIORITIES = ['nearest', 'lowest_hp', 'strongest', 'protect_ally'];
const BOSS_ACTIONS = new Set(['self_shield', 'self_atk_buff', 'self_heal']);

export function compileEngineRules(manifest, load) {
  need(manifest.profile === 'release_candidate' && manifest.production_ready === false && manifest.deployment_allowed === false, 'profile');
  const c = load('combat_rules').data;
  need(c.tick_hz === 10 && c.max_seconds === 180 && c.max_team_size === 5 && c.max_replay_bytes === 65536, 'combat limits');
  need(c.max_shield_hp_percent === 25 && c.hard_cc_max_seconds_in_10s === 3 && c.crit_max_percent === 35 && c.crit_multiplier_max === 1.75, 'combat caps');
  need(c.max_chain_depth === 3 && c.max_child_events_per_tick === 32 && c.friendly_fire === false && c.allow_manual_commands === false, 'combat policy');
  need(c.damage_formula === 'max(1,round(ATK*coef*100/(100+DEF)))', 'damage formula');

  const statuses = {};
  for (const s of load('statuses').data) {
    need(s.stack_rule === 'refresh_no_magnitude_stack' && isInt(s.proc_percent, 0, 100), 'status ' + s.id);
    statuses[s.id] = { id: s.id, effect: s.effect, value: s.value, duration_ticks: ticksOf(s.duration_seconds), proc_bp: s.proc_percent * 100 };
  }
  need(statuses.STS_001?.effect === 'damage_max_hp_per_second' && statuses.STS_002?.effect === 'root' && statuses.STS_004?.effect === 'interrupt' &&
    statuses.STS_007?.effect === 'knockback_tiles' && statuses.STS_008?.effect === 'miss_chance_pp' && statuses.STS_009?.effect === 'attack_percent', 'status effects');

  const elementRows = load('elements').data;
  const elementStatus = Object.fromEntries(elementRows.map((e) => [e.id, e.status_id]));
  const er = load('element_rules').data;
  const reactions = er.reactions.map((r) => {
    need(/^REA_\d{3}$/.test(r.id) && elementStatus[r.element] && statuses[r.target_status], 'reaction ' + r.id);
    const out = { id: r.id, element: r.element, target_status: r.target_status, effect: r.effect, consume_status: r.consume_status === true };
    if (r.effect === 'element_component_multiplier') out.multiplier_milli = milli(r.value);
    else if (r.effect === 'freeze') out.duration_ticks = ticksOf(r.duration_seconds);
    else if (r.effect === 'spread_burn') { need(r.max_targets === 1, 'spread targets'); out.max_targets = 1; }
    else if (r.effect === 'extend_status') out.extend_ticks = ticksOf(r.seconds);
    else need(false, 'unsupported reaction effect ' + r.effect);
    return out;
  }).sort((a, b) => cmp(a.id, b.id));

  const basics = {};
  for (const a of load('basic_attacks').data) basics[a.id] = timing(a, a.element_component === true);

  const specs = load('skill_effect_specs').data;
  const skills = {};
  for (const s of load('skills').data) {
    if (s.feature !== 'P1' || manifest.feature_flags[s.feature] !== true) continue;
    const spec = specs.find((x) => x.id === s.id);
    need(spec && s.values_by_level.length === 5, 'skill spec ' + s.id);
    const base = { id: s.id, kind: s.kind, effect: s.effect, values_milli: s.values_by_level.map(milli) };
    if (s.kind === 'passive') {
      if (!COMBAT_PASSIVES.has(s.effect) || !PASSIVE_CONDITIONS.has(s.activation_guard)) continue; // work-only passive
      skills[s.id] = { ...base, condition: s.activation_guard, combat: true };
    } else if (s.kind === 'trigger') {
      need(s.effect === 'reflect_damage_pct' && s.activation_guard === 'on_direct_damage_received' && spec.stack_rule === 'no_reflect_chain', 'trigger ' + s.id);
      skills[s.id] = { ...base, chance_bp: s.trigger_chance_percent * 100, internal_cooldown_ticks: ticksOf(s.internal_cooldown_seconds), combat: true };
    } else {
      need(s.kind === 'active' && COMBAT_ACTIVES.has(s.effect), 'active skill ' + s.id);
      need(s.cooldown_start === 'end_of_cast' && s.effect_application === 'at_commit' && s.no_target_policy === 'do_not_cast' && s.friendly_fire === false, 'skill policy ' + s.id);
      need([0, 90, 120, 180].includes(s.cone_angle_deg), 'cone angle ' + s.id);
      skills[s.id] = {
        ...base, combat: true, target: s.target, guard: s.activation_guard, max_targets: s.max_targets,
        range: milli(s.range_tiles), radius: milli(s.area_radius_tiles), cone_deg: s.cone_angle_deg,
        windup: ticksOf(s.windup_seconds), commit: ticksOf(s.commit_seconds), recovery: ticksOf(s.recovery_seconds),
        cooldown_ticks: s.cooldown_seconds_by_level.map(ticksOf), duration_ticks: ticksOf(s.duration_seconds),
        slow_pct: s.slow_percent, interruptible: s.interruptible === true, elemental: s.element_component === true,
        interrupt_cooldown_milli: milli(spec.interrupt_cooldown_fraction ?? 0.5),
      };
    }
  }

  const stageRows = load('pve_stages').data.filter((s) => s.feature === 'P1' && manifest.feature_flags.P1 === true);
  const stats = compileStatComponents(manifest, load, stageRows.map((s) => s.id));
  const enemyRows = load('enemies').data;
  const stages = {};
  for (const s of stageRows) {
    need(s.win_condition === 'all_enemies_defeated' && s.timeout_seconds === 180, 'stage ' + s.id);
    const comp = enemyComponents(stats, s.id);
    stages[s.id] = {
      id: s.id, width: comp.width_milli, height: comp.height_milli,
      player_positions: s.battlefield.player_positions.map(([x, y]) => [x * 1000, y * 1000]),
      enemies: comp.enemies.map((e) => {
        const row = enemyRows.find((x) => x.id === e.enemy_id);
        need(ENEMY_PRIORITY[row.ai_target], 'enemy priority ' + row.id);
        for (const id of row.skill_ids) need(skills[id], 'enemy skill ' + id);
        return {
          enemy_id: e.enemy_id, position: e.position, level: e.level, boss: row.boss === true,
          x: e.spawn_milli[0], y: e.spawn_milli[1], stats: e.base_stats_milli,
          elements: [{ id: row.primary_element, affinity: row.element_affinity, mastery_level: 0 }],
          basic: timing(row.basic_attack, true), skill_ids: [...row.skill_ids], priority: ENEMY_PRIORITY[row.ai_target],
        };
      }),
      boss_phases: s.boss_phase_config.map((p) => {
        need(BOSS_ACTIONS.has(p.action) && p.once === true, 'boss phase ' + s.id);
        return { threshold_milli: milli(p.hp_fraction_at_or_below), telegraph: ticksOf(p.telegraph_seconds), action: p.action,
          value_pct: p.value_percent, duration: p.duration_seconds ? ticksOf(p.duration_seconds) : 0 };
      }),
    };
  }
  return deepFreeze({
    engine_version: ENGINE_VERSION, max_ticks: c.tick_hz * c.max_seconds, max_replay_bytes: c.max_replay_bytes,
    shield_cap_pct: c.max_shield_hp_percent, cc_budget_ticks: c.hard_cc_max_seconds_in_10s * 10, cc_window_ticks: 100,
    crit_cap_bp: c.crit_max_percent * 100, crit_mult_cap_milli: milli(c.crit_multiplier_max),
    crit_default_bp: 500, crit_default_mult_milli: 1500, // ENGINE_V1 §5
    max_child_events: c.max_child_events_per_tick, status_gap_ticks: 30, enemy_skill_level: 1,
    statuses, element_status: elementStatus, reactions, basics, skills, stages,
    element: compileElementDamageRules(manifest, load),
  });

  function timing(a, elemental) {
    const windup = ticksOf(a.windup_seconds), commit = ticksOf(a.commit_seconds), recovery = ticksOf(a.recovery_seconds);
    const interval = ticksOf(a.interval_seconds);
    need(windup > 0 && commit > 0 && interval === windup + commit + recovery, 'attack timing');
    return { range: milli(a.range_tiles), coef_milli: milli(a.damage_coefficient), windup, commit, recovery, interval, elemental };
  }
}

// ---------------------------------------------------------------- pure helpers (golden traced)

// ENGINE_V1 §3: one shield per entity; max of remaining and new, capped; new expiry.
export function mergeShield(current, amount, expireTick, capAmount) {
  const remaining = current ? current.amount : 0;
  return { amount: Math.min(capAmount, Math.max(remaining, amount)), expire: expireTick };
}

// ENGINE_V1 §4: hard CC window anchored at first hit, union of time, 3 s per 10 s.
// cc = { window_end, used, hard_until, immune_until }; returns new cc and applied ticks.
export function applyHardCc(cc, tick, durationTicksValue, budget = 30, window = 100) {
  const start = tick + 1, end = start + durationTicksValue;
  let { window_end, used, hard_until, immune_until } = cc;
  if (immune_until > tick) return { cc, applied: 0 };
  if (window_end <= start) { window_end = start + window; used = 0; immune_until = 0; }
  const from = Math.max(hard_until, start);
  const wanted = Math.max(0, end - from);
  const applied = Math.min(wanted, budget - used);
  if (applied > 0) { hard_until = from + applied; used += applied; }
  if (used >= budget) immune_until = window_end;
  return { cc: { window_end, used, hard_until, immune_until }, applied };
}

// ENGINE_V1 §4: smallest reaction id among matches.
export function pickReaction(reactions, hitElements, targetStatusIds) {
  for (const r of reactions) if (hitElements.includes(r.element) && targetStatusIds.includes(r.target_status)) return r;
  return null;
}

// ENGINE_V1 §5: highest-affinity secondary, ties to the lexicographically smaller id.
export function pickSecondary(elements) {
  const sec = elements.slice(1);
  if (sec.length === 0) return null;
  return [...sec].sort((a, b) => b.affinity - a.affinity || cmp(a.id, b.id))[0];
}

// ENGINE_V1 §2: straight step, detour +45, -45, +90, -90, else stay. Corner rule.
export function planStep(from, to, step, occupied, width, height) {
  const dx = to.x - from.x, dy = to.y - from.y;
  if (step <= 0 || (dx === 0 && dy === 0)) return null;
  const dirs = [[dx, dy], [dx - dy, dx + dy], [dx + dy, dy - dx], [-dy, dx], [dy, -dx]];
  for (const [vx, vy] of dirs) {
    const m = Math.max(Math.abs(vx), Math.abs(vy));
    if (m === 0) continue;
    const nx = from.x + Math.trunc((vx * step) / m), ny = from.y + Math.trunc((vy * step) / m);
    if (nx < 0 || ny < 0 || nx > width - 1 || ny > height - 1) continue;
    const ocx = cell(from.x), ocy = cell(from.y), ncx = cell(nx), ncy = cell(ny);
    const key = (x, y) => x + ',' + y;
    if ((ncx !== ocx || ncy !== ocy) && occupied.has(key(ncx, ncy))) continue;
    if (ncx !== ocx && ncy !== ocy && (occupied.has(key(ncx, ocy)) || occupied.has(key(ocx, ncy)))) continue;
    return { x: nx, y: ny };
  }
  return null;
}

// ---------------------------------------------------------------- input validation
function validateInput(rules, input) {
  need(input && typeof input === 'object', 'input');
  need(input.engine_version === ENGINE_VERSION, 'engine version');
  need(typeof input.battle_id === 'string' && /^[A-Za-z0-9_-]{1,128}$/.test(input.battle_id), 'battle id');
  need(typeof input.config_version === 'string' && input.config_version.length > 0, 'config version');
  const stage = rules.stages[input.stage_id];
  need(stage, 'stage');
  need(Array.isArray(input.team) && input.team.length >= 1 && input.team.length <= 5, 'team size');
  const positions = new Set();
  for (const d of input.team) {
    need(isInt(d.position, 0, 4) && !positions.has(d.position), 'team position');
    positions.add(d.position);
    need(typeof d.dragon_id === 'string' && d.dragon_id.length > 0, 'dragon id');
    need(d.stats_milli && ['hp', 'atk', 'def', 'speed'].every((k) => isInt(d.stats_milli[k], k === 'hp' ? 1000 : 0, 100000000)), 'dragon stats');
    need(rules.basics[d.basic_attack_id], 'basic attack');
    need(Array.isArray(d.elements) && d.elements.length >= 1 && d.elements.length <= 3 && new Set(d.elements.map((e) => e.id)).size === d.elements.length, 'elements');
    need(d.elements.every((e, i) => rules.element_status[e.id] && isInt(e.affinity, i === 0 ? 60 : 10, i === 0 ? 100 : 80) && isInt(e.mastery_level, 0, 10)), 'element values');
    need(Array.isArray(d.skills) && d.skills.length <= 5 && new Set(d.skills.map((s) => s.id)).size === d.skills.length, 'skills');
    for (const s of d.skills) need(isInt(s.level, 1, 5) && (rules.skills[s.id] || /^SKL_\d{3}$/.test(s.id)), 'skill ' + s.id);
    need(d.tactics && TACTIC_PRIORITIES.includes(d.tactics.target_priority) && Array.isArray(d.tactics.skill_order), 'tactics');
    const actives = new Set(d.skills.filter((s) => rules.skills[s.id]?.kind === 'active').map((s) => s.id));
    need(d.tactics.skill_order.every((id) => actives.has(id)) && new Set(d.tactics.skill_order).size === d.tactics.skill_order.length, 'skill order');
  }
  return stage;
}

// ---------------------------------------------------------------- simulation
export function simulateBattle(rules, input, privateSeedHex, options = {}) {
  const stage = validateInput(rules, input);
  const trace = options.trace === true;
  let rng = seedPrivateRng(privateSeedHex);
  const chance = (bp) => { const out = privateChanceBp(rng, Math.max(0, Math.min(10000, bp))); rng = out.state; return out.success; };

  const entities = [];
  const make = (side, position, ref, x, y, stats, elements, basic, skillList, priority, skillOrder, boss) => {
    const passive = { defense_pct: [], dodge_pct: 0, accuracy_pct: 0, attack_pct: 0, attack_speed_pct: 0, hp_pct: 0 };
    const actives = [], triggers = [];
    for (const s of skillList) {
      const rule = rules.skills[s.id];
      if (!rule) continue; // non-combat or work skill: no battle effect
      const v = rule.values_milli[s.level - 1];
      if (rule.kind === 'passive') {
        if (rule.effect === 'defense_pct') passive.defense_pct.push({ value_milli: v, condition: rule.condition });
        else passive[rule.effect] += v;
      } else if (rule.kind === 'trigger') triggers.push({ rule, level: s.level, value_milli: v, ready_tick: 0 });
      else actives.push({ rule, level: s.level, value_milli: v, ready_tick: 0 });
    }
    const maxHp = mulDiv(stats.hp, 100000 + passive.hp_pct, 100000);
    const e = {
      id: (side === 'player' ? 'p' : 'e') + position, index: entities.length, side, position, ref, boss: boss === true,
      x, y, max_hp: maxHp, hp: maxHp, alive: true, atk: stats.atk, def: stats.def, speed: stats.speed,
      elements, basic, passive, actives, triggers, priority, skill_order: skillOrder,
      crit_bp: rules.crit_default_bp, crit_mult_milli: rules.crit_default_mult_milli,
      statuses: new Map(), shield: null, buffs: { atk: null, def: null, slow: null },
      cc: { window_end: 0, used: 0, hard_until: 0, immune_until: 0 },
      cast: null, next_basic: 0, target: null, telegraph: null, phases_done: new Set(), last_proc: null,
      moving: false, move_since: 0, dealt: 0, taken: 0,
    };
    entities.push(e);
    return e;
  };
  const team = [...input.team].sort((a, b) => a.position - b.position);
  for (const d of team) {
    const [x, y] = stage.player_positions[d.position];
    const order = d.tactics.skill_order;
    make('player', d.position, d.dragon_id, x, y, d.stats_milli, d.elements.map((e) => ({ ...e })), rules.basics[d.basic_attack_id],
      d.skills, d.tactics.target_priority, order, false);
  }
  for (const en of stage.enemies) {
    const skillList = en.skill_ids.map((id) => ({ id, level: rules.enemy_skill_level }));
    const order = en.skill_ids.filter((id) => rules.skills[id]?.kind === 'active');
    make('enemy', en.position, en.enemy_id, en.x, en.y, en.stats, en.elements, en.basic, skillList, en.priority, order, en.boss);
  }
  // D13 §3 traversal: attacker side first, then position, then entity id.
  entities.sort((a, b) => cmp(a.side === 'player' ? 0 : 1, b.side === 'player' ? 0 : 1) || a.position - b.position || cmp(a.id, b.id));
  entities.forEach((e, i) => { e.index = i; });
  const byId = new Map(entities.map((e) => [e.id, e]));

  const events = [];
  const emit = (ev) => { events.push(ev); };
  const checks = { max_shield_ratio_ok: true, max_cc_used: 0, chain_truncated: 0, crit_ok: true, same_tick_cc_after_commit: 0 };
  let committedThisTick = new Set();
  let tick = 0, outcome = 'loss', reason = 'timeout';

  // ------------------------------------------------ state readers
  const hasStatus = (e, id, t) => { const s = e.statuses.get(id); return s && s.expire > t; };
  const hardCc = (e, t) => e.cc.hard_until > t;
  const atkOf = (e, t) => {
    let atk = mulDiv(e.atk, 100000 + e.passive.attack_pct, 100000);
    if (e.buffs.atk && e.buffs.atk.expire > t) atk = mulDiv(atk, 100000 + e.buffs.atk.value_milli, 100000);
    if (hasStatus(e, 'STS_009', t)) atk = mulDiv(atk, 100 + rules.statuses.STS_009.value, 100);
    return atk;
  };
  const defOf = (e, t, hpStart) => {
    let pct = 0;
    for (const p of e.passive.defense_pct) {
      const above = BigInt(hpStart) * 2n > BigInt(e.max_hp);
      if (p.condition === 'always' || (p.condition === 'while_hp_above_50' && above) || (p.condition === 'while_hp_at_or_below_50' && !above)) pct += p.value_milli;
    }
    let def = mulDiv(e.def, 100000 + pct, 100000);
    if (e.buffs.def && e.buffs.def.expire > t) def = mulDiv(def, 100000 + e.buffs.def.value_milli, 100000);
    return def;
  };
  const moveStep = (e, t) => {
    let pct = 100;
    for (const id of ['STS_003', 'STS_005']) if (hasStatus(e, id, t)) pct += rules.statuses[id].value;
    if (e.buffs.slow && e.buffs.slow.expire > t) pct -= e.buffs.slow.pct;
    pct = Math.max(0, pct);
    return mulDiv(e.speed, pct, 10000); // speed × 10 milli-tile per tick at 100 %
  };
  const basicInterval = (e, t) => {
    let pct = 100000 + e.passive.attack_speed_pct;
    if (hasStatus(e, 'STS_006', t)) pct += rules.statuses.STS_006.value * 1000;
    pct = Math.max(10000, pct);
    return Math.max(e.basic.windup + e.basic.commit, Math.ceil((e.basic.interval * 100000) / pct));
  };
  const living = (side) => entities.filter((e) => e.alive && (side === undefined || e.side === side));
  const opponents = (e) => living(e.side === 'player' ? 'enemy' : 'player');
  const allies = (e) => living(e.side);
  const fracCmp = (a, b) => cmp(BigInt(a.hp) * BigInt(b.max_hp), BigInt(b.hp) * BigInt(a.max_hp));
  const slotCmp = (a, b) => a.position - b.position || cmp(a.id, b.id);
  const nearestCmp = (o) => (a, b) => chebyshev(o, a) - chebyshev(o, b) || slotCmp(a, b);
  const best = (rows, compare) => rows.reduce((m, r) => (m === null || compare(r, m) < 0 ? r : m), null);

  function chooseOpponent(e, priority) {
    const opp = opponents(e);
    const tie = nearestCmp(e);
    if (priority === 'lowest_hp') return best(opp, (a, b) => fracCmp(a, b) || tie(a, b));
    if (priority === 'strongest') return best(opp, (a, b) => atkOf(b, tick) - atkOf(a, tick) || tie(a, b));
    if (priority === 'protect_ally') {
      const ally = best(allies(e).filter((a) => a !== e), (a, b) => fracCmp(a, b) || slotCmp(a, b));
      if (ally) { const threat = best(opp.filter((o) => o.target === ally.id), tie); if (threat) return threat; }
    }
    return best(opp, tie);
  }

  // Skill target sets. Returns { primary, targets[], count } or null.
  function inCone(caster, dir, cand, deg) {
    if (deg === 180 || deg === 0) return true;
    const vx = BigInt(dir.x - caster.x), vy = BigInt(dir.y - caster.y), wx = BigInt(cand.x - caster.x), wy = BigInt(cand.y - caster.y);
    const dot = vx * wx + vy * wy;
    if (wx === 0n && wy === 0n) return true;
    if (deg === 180) return dot >= 0n;
    if (dot < 0n) return false;
    const vv = vx * vx + vy * vy, ww = wx * wx + wy * wy;
    if (deg === 90) return 2n * dot * dot >= vv * ww; // cos 45°
    if (deg === 120) return 4n * dot * dot >= vv * ww; // cos 60°
    return false;
  }
  function selectTargets(e, a, t, coneDir) {
    const r = a.rule;
    const opp = opponents(e), al = allies(e);
    const within = (rows, center, dist) => rows.filter((x) => chebyshev(center, x) <= dist);
    const cap = (rows, center) => [...rows].sort(nearestCmp(center)).slice(0, r.max_targets);
    const enemyPick = (rows, compare) => { const p = best(rows, (x, y) => compare(x, y) || nearestCmp(e)(x, y)); return p ? { primary: p, targets: [p], count: 1 } : null; };
    const inRange = within(opp, e, r.range);
    switch (r.target) {
      case 'self': return { primary: e, targets: [e], count: 1 };
      case 'cone_3_tiles': case 'enemy_cone': {
        const dir = coneDir ?? (e.target ? byId.get(e.target) : null);
        if (!dir) return null;
        const rows = inRange.filter((x) => inCone(e, dir, x, r.cone_deg));
        return rows.length ? { primary: rows[0], targets: cap(rows, e), count: rows.length, dir: { x: dir.x, y: dir.y } } : null;
      }
      case 'radius_2_tiles': case 'enemy_circle_self': {
        const rows = within(opp, e, r.radius);
        return rows.length ? { primary: rows[0], targets: cap(rows, e), count: rows.length } : null;
      }
      case 'enemy_circle_target': {
        const center = e.target ? byId.get(e.target) : null;
        if (!center || !center.alive || chebyshev(e, center) > r.range) return null;
        const rows = within(opp, center, r.radius);
        return { primary: center, targets: cap(rows, center), count: rows.length };
      }
      case 'allies_circle_self': {
        const rows = within(al, e, r.radius);
        return { primary: e, targets: cap(rows, e), count: rows.length };
      }
      case 'lowest_hp_ally': return pickAlly(within(al, e, r.range), (x, y) => fracCmp(x, y));
      case 'lowest_hp_other_ally': return pickAlly(within(al.filter((x) => x !== e), e, r.range), (x, y) => fracCmp(x, y));
      case 'highest_missing_hp_ally': return pickAlly(within(al, e, r.range), (x, y) => (y.max_hp - y.hp) - (x.max_hp - x.hp));
      case 'highest_atk_ally': return pickAlly(within(al, e, r.range), (x, y) => atkOf(y, t) - atkOf(x, t));
      case 'nearest_other_ally': return pickAlly(within(al.filter((x) => x !== e), e, r.range), nearestCmp(e));
      case 'frontline_ally_pair': {
        const opps = opponents(e);
        if (!opps.length) return null;
        const cx = Math.trunc(opps.reduce((s, o) => s + o.x, 0) / opps.length), cy = Math.trunc(opps.reduce((s, o) => s + o.y, 0) / opps.length);
        const rows = within(al, e, r.range).sort((x, y) => chebyshev({ x: cx, y: cy }, x) - chebyshev({ x: cx, y: cy }, y) || cmp(x.id, y.id)).slice(0, r.max_targets);
        return rows.length ? { primary: rows[0], targets: rows, count: rows.length } : null;
      }
      case 'lowest_hp_enemy': return enemyPick(inRange, fracCmp);
      case 'nearest_enemy': return enemyPick(inRange, () => 0);
      case 'highest_atk_enemy_in_range': return enemyPick(inRange, (x, y) => atkOf(y, t) - atkOf(x, t));
      case 'lowest_def_enemy_in_range': return enemyPick(inRange, (x, y) => defOf(x, t, x.hp) - defOf(y, t, y.hp));
      case 'highest_def_enemy_in_range': return enemyPick(inRange, (x, y) => defOf(y, t, y.hp) - defOf(x, t, x.hp));
      case 'furthest_enemy_in_range': return enemyPick(inRange, (x, y) => chebyshev(e, y) - chebyshev(e, x));
      case 'highest_hp_fraction_enemy': return enemyPick(inRange, (x, y) => fracCmp(y, x));
      case 'highest_max_hp_enemy': return enemyPick(inRange, (x, y) => y.max_hp - x.max_hp);
      case 'fastest_enemy_in_range': return enemyPick(inRange, (x, y) => y.speed - x.speed);
      default: need(false, 'unsupported skill target ' + r.target);
    }
    return null;
    function pickAlly(rows, compare) { const p = best(rows, (x, y) => compare(x, y) || slotCmp(x, y)); return p ? { primary: p, targets: [p], count: 1 } : null; }
  }
  function guardOk(e, a, sel) {
    if (!sel) return false;
    const g = a.rule.guard;
    const fracLe = (x, f) => BigInt(x.hp) * 1000n <= BigInt(x.max_hp) * BigInt(f);
    let m;
    if (g === 'target_in_range' || g === 'target_alive' || g === 'always') return sel.targets.length > 0;
    if ((m = /^target_hp_fraction<=([0-9.]+)$/.exec(g))) return fracLe(sel.primary, milli(m[1]));
    if ((m = /^self_hp_fraction<=([0-9.]+)$/.exec(g))) return fracLe(e, milli(m[1]));
    if ((m = /^(enemy|ally)_count_in_area>=(\d+)$/.exec(g))) return sel.count >= Number(m[2]);
    if ((m = /^eligible_ally_count>=(\d+)$/.exec(g))) return sel.targets.length >= Number(m[1]);
    if ((m = /^injured_ally_count>=(\d+)$/.exec(g))) return sel.targets.filter((x) => x.hp < x.max_hp).length >= Number(m[1]);
    need(false, 'unsupported guard ' + g);
    return false;
  }

  // ------------------------------------------------ damage
  function sameElementCount(e, id) { return Math.max(1, allies(e).filter((x) => x.elements[0].id === id).length); }
  // Returns whole-HP damage as milli and metadata. RNG order: miss → crit → proc (D13 §5.6).
  function computeHit(src, dst, coefMilli, elemental, t, start) {
    const missBp = (hasStatus(src, 'STS_008', t) ? rules.statuses.STS_008.value * 100 : 0) + Math.trunc(dst.passive.dodge_pct / 10) - Math.trunc(src.passive.accuracy_pct / 10);
    if (missBp > 0 && chance(missBp)) return { miss: true, damage: 0 };
    const crit = chance(Math.min(rules.crit_cap_bp, src.crit_bp));
    const critMult = crit ? Math.min(rules.crit_mult_cap_milli, src.crit_mult_milli) : 1000;
    if (crit && critMult > rules.crit_mult_cap_milli) checks.crit_ok = false;
    const base = baseDamage(atkOf(src, t), defOf(dst, t, start.hp.get(dst.id)), coefMilli);
    let reaction = null;
    let num, den;
    const hitElements = [];
    if (elemental) {
      const owned = [src.elements[0]];
      const sec = pickSecondary(src.elements);
      if (sec) owned.push(sec);
      const parts = elementalDamageComponents(rules.element, {
        base_hp: base, elemental: true, owned, eligible_secondary: sec ? [sec.id] : [], target_elements: dst.elements.map((x) => x.id),
        modifiers: owned.map((o) => ({ id: o.id, extra_resistance_bp: 0, penetration_bp: 0, same_element_team_count: sameElementCount(src, o.id) })),
      });
      need(parts.kind === 'components_only', 'elemental components');
      for (const c of parts.components) hitElements.push(c.id);
      reaction = pickReaction(rules.reactions, hitElements, [...start.statuses.get(dst.id)]);
      const n0 = BigInt(parts.neutral.numerator), d0 = BigInt(parts.neutral.denominator);
      let en = 0n, ed = 1n;
      for (const c of parts.components) { const cn = BigInt(c.adjusted.numerator), cd = BigInt(c.adjusted.denominator); en = en * cd + cn * ed; ed *= cd; }
      if (reaction?.effect === 'element_component_multiplier') { en *= BigInt(reaction.multiplier_milli); ed *= 1000n; }
      num = n0 * ed + en * d0; den = d0 * ed;
    } else { num = BigInt(base); den = 1n; }
    num *= BigInt(critMult); den *= 1000n;
    let whole = roundHalfUp(num, den);
    if (whole < 1n) whole = 1n;
    return { miss: false, crit, damage: Number(whole) * 1000, elements: hitElements, reaction };
  }
  function dealDamage(src, dst, amount, t, kind) {
    let rest = amount;
    if (dst.shield && dst.shield.expire > t) {
      const absorbed = Math.min(dst.shield.amount, rest);
      dst.shield = { ...dst.shield, amount: dst.shield.amount - absorbed };
      rest -= absorbed;
    }
    dst.hp = Math.max(0, dst.hp - rest);
    dst.taken += amount;
    if (src) src.dealt += amount;
    return rest;
  }

  // ------------------------------------------------ queued effects (applied after all commits of a tick)
  let queue = [];
  let childEvents = 0;
  const enqueue = (fx) => { queue.push(fx); };
  function applyStatus(dst, id, t, source) {
    const s = rules.statuses[id];
    if (!dst.alive) return;
    if (s.effect === 'root') { hardCcApply(dst, s.duration_ticks, t, id); return; }
    if (s.effect === 'interrupt') { interrupt(dst, t, id); return; }
    if (s.effect === 'knockback_tiles') { knockback(dst, source, s.value * 1000); emit({ k: 'status', t, e: dst.index, s: id, on: 1 }); return; }
    dst.statuses.set(id, { expire: t + 1 + s.duration_ticks, applied: t + 1 });
    emit({ k: 'status', t, e: dst.index, s: id, on: 1 });
  }
  function hardCcApply(dst, dur, t, id) {
    const out = applyHardCc(dst.cc, t, dur, rules.cc_budget_ticks, rules.cc_window_ticks);
    dst.cc = out.cc;
    if (out.applied > 0 && committedThisTick.has(dst.id)) checks.same_tick_cc_after_commit++;
    checks.max_cc_used = Math.max(checks.max_cc_used, dst.cc.used);
    if (out.applied > 0) emit({ k: 'status', t, e: dst.index, s: id, on: 1 });
  }
  function interrupt(dst, t, id) {
    if (dst.cast && dst.cast.commit_tick > t && dst.cast.interruptible) {
      if (dst.cast.active) dst.cast.active.ready_tick = t + 1 + mulDiv(dst.cast.active.rule.cooldown_ticks[dst.cast.active.level - 1], dst.cast.active.rule.interrupt_cooldown_milli, 1000);
      dst.cast = null;
      emit({ k: 'status', t, e: dst.index, s: id, on: 1 });
    }
  }
  function knockback(dst, src, dist) {
    if (!src) return;
    const dx = Math.sign(dst.x - src.x), dy = Math.sign(dst.y - src.y);
    if (dx === 0 && dy === 0) return;
    const nx = Math.min(stage.width - 1, Math.max(0, dst.x + dx * dist)), ny = Math.min(stage.height - 1, Math.max(0, dst.y + dy * dist));
    const taken = entities.some((o) => o !== dst && o.alive && cell(o.x) === cell(nx) && cell(o.y) === cell(ny));
    if (!taken) { dst.x = nx; dst.y = ny; }
  }
  function flushQueue(t) {
    const fx = queue; queue = [];
    for (const f of fx) {
      if (f.kind === 'reaction_child' && ++childEvents > rules.max_child_events) { checks.chain_truncated++; continue; }
      const dst = f.dst;
      switch (f.type) {
        case 'status': applyStatus(dst, f.status, t, f.src); break;
        case 'remove_status': dst.statuses.delete(f.status); emit({ k: 'status', t, e: dst.index, s: f.status, on: 0 }); break;
        case 'freeze': if (dst.alive) hardCcApply(dst, f.duration, t, 'REA_002'); break;
        case 'extend': { const s = dst.statuses.get(f.status); if (s) s.expire += f.ticks; break; }
        case 'burn_copy': if (dst.alive) { dst.statuses.set('STS_001', { expire: f.expire, applied: t + 1 }); emit({ k: 'status', t, e: dst.index, s: 'STS_001', on: 1 }); } break;
        case 'shield': if (dst.alive) {
          const capAmt = mulDiv(dst.max_hp, rules.shield_cap_pct, 100);
          const prev = dst.shield && dst.shield.expire > t ? dst.shield : null;
          dst.shield = mergeShield(prev, Math.min(capAmt, f.amount), t + 1 + f.duration, capAmt);
          if (dst.shield.amount > capAmt) checks.max_shield_ratio_ok = false;
          emit({ k: 'heal', t, src: f.src.index, e: dst.index, amt: Math.trunc(dst.shield.amount / 1000), shield: 1 });
        } break;
        case 'buff': if (dst.alive) {
          const cur = dst.buffs[f.stat];
          const active = cur && cur.expire > t ? cur : null;
          const strongest = !active || (f.stat === 'slow' ? f.pct >= active.pct : f.value_milli >= active.value_milli);
          if (strongest) dst.buffs[f.stat] = f.stat === 'slow' ? { pct: f.pct, expire: t + 1 + f.duration } : { value_milli: f.value_milli, expire: t + 1 + f.duration };
          else active.expire = Math.max(active.expire, t + 1 + f.duration);
          emit({ k: 'status', t, e: dst.index, s: f.code, on: 1 });
        } break;
        default: need(false, 'queue type');
      }
    }
  }

  // ------------------------------------------------ commit of one action
  function commitAction(e, t, start) {
    const c = e.cast;
    if (c.kind === 'basic') {
      const dst = byId.get(c.target);
      if (!dst || !dst.alive || chebyshev(e, dst) > e.basic.range) return;
      hit(e, dst, e.basic.coef_milli, e.basic.elemental, t, start, 0);
      return;
    }
    const a = c.active, r = a.rule;
    const sel = selectTargets(e, a, t, c.cone_dir);
    if (!guardOk(e, a, sel)) {
      a.ready_tick = c.end_tick + mulDiv(r.cooldown_ticks[a.level - 1], r.interrupt_cooldown_milli, 1000);
      c.no_effect = true;
      return;
    }
    const v = a.value_milli;
    for (const dst of [...sel.targets].sort(slotCmp)) {
      if (r.effect === 'attack') hit(e, dst, v, r.elemental, t, start, Number(r.id.slice(4)));
      else if (r.effect === 'heal_max_hp_pct') {
        if (!dst.alive) continue;
        const amount = Number(roundHalfUp(BigInt(dst.max_hp) * BigInt(v), 100000n * 1000n)) * 1000;
        const before = dst.hp; dst.hp = Math.min(dst.max_hp, dst.hp + amount);
        emit({ k: 'heal', t, src: e.index, e: dst.index, amt: Math.trunc((dst.hp - before) / 1000), shield: 0 });
      } else if (r.effect === 'shield_max_hp_pct') {
        const amount = Math.trunc(mulDiv(dst.max_hp, v, 100000) / 1000) * 1000;
        enqueue({ type: 'shield', dst, src: e, amount, duration: r.duration_ticks });
      } else if (r.effect === 'slow_duration') {
        enqueue({ type: 'buff', dst, src: e, stat: 'slow', pct: r.slow_pct, duration: Math.ceil(v / 100), code: r.id });
      } else if (r.effect === 'atk_buff_pct' || r.effect === 'def_buff_pct') {
        enqueue({ type: 'buff', dst, src: e, stat: r.effect === 'atk_buff_pct' ? 'atk' : 'def', value_milli: v, duration: r.duration_ticks, code: r.id });
      }
    }
  }
  function hit(src, dst, coefMilli, elemental, t, start, skillNo) {
    const out = computeHit(src, dst, coefMilli, elemental, t, start);
    if (out.miss) { emit({ k: 'hit', t, src: src.index, e: dst.index, dmg: 0, flags: 1, skill: skillNo }); return; }
    const toHp = dealDamage(src, dst, out.damage, t);
    emit({ k: 'hit', t, src: src.index, e: dst.index, dmg: out.damage / 1000, flags: (out.crit ? 2 : 0) | (toHp < out.damage ? 4 : 0), skill: skillNo });
    // reflect trigger (no chain)
    for (const tr of dst.triggers) {
      if (tr.ready_tick > t || !chance(tr.rule.chance_bp)) continue;
      tr.ready_tick = t + tr.rule.internal_cooldown_ticks;
      const back = Math.max(1000, Math.trunc(mulDiv(out.damage, tr.value_milli, 100000) / 1000) * 1000);
      dealDamage(dst, src, back, t);
      emit({ k: 'hit', t, src: dst.index, e: src.index, dmg: back / 1000, flags: 8, skill: Number(tr.rule.id.slice(4)) });
    }
    if (out.reaction) {
      const r = out.reaction;
      emit({ k: 'reaction', t, e: dst.index, r: r.id });
      if (r.effect === 'freeze') enqueue({ type: 'freeze', dst, src, duration: r.duration_ticks, kind: 'reaction_child' });
      if (r.effect === 'extend_status') enqueue({ type: 'extend', dst, src, status: r.target_status, ticks: r.extend_ticks, kind: 'reaction_child' });
      if (r.effect === 'spread_burn') {
        const burn = dst.statuses.get('STS_001');
        const near = best(allies(dst).filter((x) => x !== dst), nearestCmp(dst));
        if (burn && near) enqueue({ type: 'burn_copy', dst: near, src, expire: burn.expire, kind: 'reaction_child' });
      }
      if (r.consume_status) enqueue({ type: 'remove_status', dst, src, status: r.target_status, kind: 'reaction_child' });
    }
    // status proc on primary element, one per source per gap window
    if (elemental && out.elements.length) {
      const sid = rules.element_status[out.elements[0]];
      if (src.last_proc === null || t - src.last_proc >= rules.status_gap_ticks) {
        if (chance(rules.statuses[sid].proc_bp)) { src.last_proc = t; enqueue({ type: 'status', dst, src, status: sid }); }
      }
    }
  }

  // ------------------------------------------------ main loop
  const moveEvent = (e, t) => { emit({ k: 'move', t, e: e.index, x: e.x, y: e.y }); };
  for (let t = 0; t < rules.max_ticks; t++) {
    tick = t;
    childEvents = 0;
    committedThisTick = new Set();
    // 1. expiry
    for (const e of entities) {
      for (const [id, s] of e.statuses) if (s.expire <= t) { e.statuses.delete(id); emit({ k: 'status', t, e: e.index, s: id, on: 0 }); }
      if (e.shield && e.shield.expire <= t) e.shield = null;
    }
    // 2. DoT (burn): once per full second while active (3 s → 3 ticks), ignores dodge.
    for (const e of entities) {
      const b = e.statuses.get('STS_001');
      if (!e.alive || !b || (t - b.applied + 1) % 10 !== 0) continue;
      const dmg = Math.max(1, Number(roundHalfUp(BigInt(e.max_hp) * BigInt(rules.statuses.STS_001.value), 100n * 1000n))) * 1000;
      dealDamage(null, e, dmg, t);
      emit({ k: 'hit', t, src: e.index, e: e.index, dmg: dmg / 1000, flags: 16, skill: 0 });
    }
    // 3. targeting
    for (const e of entities) {
      if (!e.alive || e.cast || hardCc(e, t) || e.telegraph) continue;
      const cur = e.target ? byId.get(e.target) : null;
      if (!cur || !cur.alive) { const n = chooseOpponent(e, e.priority); e.target = n ? n.id : null; }
    }
    // 4. decide + 5. move (sequential occupancy in traversal order)
    for (const e of entities) {
      if (!e.alive || e.cast || hardCc(e, t) || e.telegraph) { if (e.moving) { e.moving = false; moveEvent(e, t); } continue; }
      let started = false;
      for (const id of e.skill_order) {
        const a = e.actives.find((x) => x.rule.id === id);
        if (!a || a.ready_tick > t) continue;
        const sel = selectTargets(e, a, t, null);
        if (!guardOk(e, a, sel)) continue;
        const r = a.rule;
        e.cast = { kind: 'skill', active: a, target: sel.primary.id, start: t, commit_tick: t + r.windup, end_tick: t + r.windup + r.commit + r.recovery,
          interruptible: r.interruptible, cone_dir: sel.dir ?? null };
        a.ready_tick = e.cast.end_tick + r.cooldown_ticks[a.level - 1];
        emit({ k: 'cast', t, e: e.index, skill: Number(r.id.slice(4)), tgt: sel.primary.index });
        started = true;
        break;
      }
      const target = e.target ? byId.get(e.target) : null;
      if (!started && target && chebyshev(e, target) <= e.basic.range) {
        if (t >= e.next_basic) {
          e.cast = { kind: 'basic', target: target.id, start: t, commit_tick: t + e.basic.windup, end_tick: t + e.basic.windup + e.basic.commit, interruptible: true };
          e.next_basic = t + basicInterval(e, t);
          emit({ k: 'cast', t, e: e.index, skill: 0, tgt: target.index });
        }
        started = true; // in range: wait for the next basic, no movement
      }
      if (!started && target) {
        const occupied = new Set(entities.filter((o) => o.alive && o !== e).map((o) => cell(o.x) + ',' + cell(o.y)));
        const next = planStep(e, target, moveStep(e, t), occupied, stage.width, stage.height);
        if (next) {
          e.x = next.x; e.y = next.y;
          if (!e.moving) { e.moving = true; e.move_since = t; }
          else if ((t - e.move_since) % 10 === 9) moveEvent(e, t);
          continue;
        }
      }
      if (e.moving) { e.moving = false; moveEvent(e, t); }
    }
    // 6. commit against the phase-start snapshot of control, statuses and HP.
    const start = { hp: new Map(entities.map((e) => [e.id, e.hp])), statuses: new Map(entities.map((e) => [e.id, new Set([...e.statuses].filter(([, s]) => s.expire > t).map(([id]) => id))])) };
    for (const e of entities) {
      if (e.telegraph && e.telegraph.fire_tick === t && e.alive) {
        const p = e.telegraph.phase;
        if (p.action === 'self_shield') enqueue({ type: 'shield', dst: e, src: e, amount: mulDiv(e.max_hp, p.value_pct, 100), duration: p.duration });
        else if (p.action === 'self_atk_buff') enqueue({ type: 'buff', dst: e, src: e, stat: 'atk', value_milli: p.value_pct * 1000, duration: p.duration, code: 'BOSS' });
        else if (p.action === 'self_heal') {
          const amount = Number(roundHalfUp(BigInt(e.max_hp) * BigInt(p.value_pct), 100000n)) * 1000;
          const before = e.hp; e.hp = Math.min(e.max_hp, e.hp + amount);
          emit({ k: 'heal', t, src: e.index, e: e.index, amt: Math.trunc((e.hp - before) / 1000), shield: 0 });
        }
        e.telegraph = null;
      }
      if (!e.alive || !e.cast || e.cast.commit_tick !== t) continue;
      commitAction(e, t, start);
      committedThisTick.add(e.id);
    }
    // 7. queued statuses, control, shields, buffs and reaction children.
    flushQueue(t);
    for (const e of entities) if (e.cast && e.cast.end_tick <= t + 1 && e.cast.commit_tick <= t) e.cast = null;
    // Hard control from this or earlier ticks interrupts pre-commit casts from t+1.
    for (const e of entities) if (e.cast && hardCc(e, t + 1) && e.cast.commit_tick > t && e.cast.interruptible) interrupt(e, t, 'CC');
    // 8. defeat (simultaneous) and boss phases.
    for (const e of entities) {
      if (e.alive && e.hp <= 0) { e.alive = false; e.cast = null; e.telegraph = null; emit({ k: 'defeat', t, e: e.index }); }
    }
    for (const e of entities) {
      if (!e.alive || !e.boss || e.telegraph) continue;
      const phases = stage.boss_phases;
      for (let i = 0; i < phases.length; i++) {
        if (e.phases_done.has(i)) continue;
        if (BigInt(e.hp) * 1000n <= BigInt(e.max_hp) * BigInt(phases[i].threshold_milli)) {
          e.phases_done.add(i); e.cast = null;
          e.telegraph = { phase: phases[i], fire_tick: t + 1 + phases[i].telegraph };
          emit({ k: 'cast', t, e: e.index, skill: 900 + i, tgt: e.index });
          break;
        }
      }
    }
    // 9. end.
    const players = living('player').length, foes = living('enemy').length;
    if (foes === 0 || players === 0) {
      tick = t + 1;
      if (foes === 0 && players > 0) { outcome = 'win'; reason = 'all_enemies_defeated'; }
      else { outcome = 'loss'; reason = foes === 0 ? 'mutual_defeat' : 'team_defeated'; }
      break;
    }
    tick = t + 1;
  }
  emit({ k: 'end', t: tick, outcome: outcome === 'win' ? 1 : 0 });

  const header = { engine_version: ENGINE_VERSION, config_version: input.config_version, battle_id: input.battle_id, stage_id: input.stage_id, ticks: tick, outcome };
  // Initial coordinates for the header come from the spawn table.
  header.entities = entities.map((e) => {
    const spawn = e.side === 'player' ? stage.player_positions[e.position] : [stage.enemies.find((x) => x.position === e.position).x, stage.enemies.find((x) => x.position === e.position).y];
    return { side: e.side, position: e.position, ref: e.ref, x: spawn[0], y: spawn[1], max_hp: e.max_hp };
  });
  const replay = encodeReplay(header, events);
  const fits = replay.length <= rules.max_replay_bytes;
  const result = {
    engine_version: ENGINE_VERSION, config_version: input.config_version, battle_id: input.battle_id, stage_id: input.stage_id,
    outcome, reason, ticks: tick, seconds_milli: tick * 100,
    replay_bytes: replay.length, replay_base64: fits ? toBase64(replay) : null,
    summary: {
      entities: entities.map((e) => ({ id: e.id, side: e.side, ref: e.ref, alive: e.alive, hp: e.hp / 1000, max_hp: e.max_hp / 1000, dealt: e.dealt / 1000, taken: e.taken / 1000 })),
      chain_truncated: checks.chain_truncated,
    },
  };
  if (trace) result.trace = { events, checks, rng_draws: rng.draws };
  return deepFreeze(result);
}
