import test from 'node:test';
import assert from 'node:assert/strict';
import { manifest, loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { localBattleEngineRules as R } from '../lib/local-battle-engine-rules.mjs';
import { simulateBattle, mergeShield, applyHardCc, pickReaction, pickSecondary, planStep } from '../lib/battle-engine.mjs';
import { decodeReplay } from '../lib/battle-replay.mjs';
import { snapshotHash, deriveSeedHex, canonicalSnapshot } from '../lib/battle-codec.mjs';
import { compileStatComponents, dragonBaseStats } from '../lib/combat-stat-components.mjs';

const stageIds = Object.keys(R.stages).sort();
const statRules = compileStatComponents(manifest, loadCatalog, stageIds);
const species = loadCatalog('dragons').data.filter((d) => d.feature === 'P1');
const activeSkills = Object.values(R.skills).filter((s) => s.kind === 'active').map((s) => s.id);
const otherSkills = Object.values(R.skills).filter((s) => s.kind !== 'active').map((s) => s.id);

// Deterministic test-input generator (not engine RNG).
function lcg(seed) { let s = seed >>> 0; return () => { s = (Math.imul(s, 1664525) + 1013904223) >>> 0; return s; }; }
const loci = ['hp', 'atk', 'def', 'speed', 'build', 'production', 'cargo', 'gather'];
function makeInput(n, stageId, level, size) {
  const next = lcg(n * 7919 + 17);
  const pick = (a) => a[next() % a.length];
  const team = [];
  for (let position = 0; position < size; position++) {
    const sp = pick(species);
    const potential = Object.fromEntries(loci.map((k) => [k, 5]));
    const stats = dragonBaseStats(statRules, { species_id: sp.id, rarity: 'Common', level, evolutions: 0, potential_mutation_extra: 0, potential });
    const skillIds = [...new Set([pick(activeSkills), pick(activeSkills), pick(otherSkills)])];
    const elements = [{ id: sp.primary_element, affinity: 60 + (next() % 41), mastery_level: next() % 11 }];
    if (next() % 3 === 0) { const sec = pick(['fire', 'water', 'ice', 'light']); if (sec !== sp.primary_element) elements.push({ id: sec, affinity: 10 + (next() % 71), mastery_level: next() % 11 }); }
    team.push({
      dragon_id: 'D' + n + '_' + position, position, stats_milli: stats, basic_attack_id: sp.basic_attack_id, elements,
      skills: skillIds.map((id) => ({ id, level: 1 + (next() % 5) })),
      tactics: { target_priority: pick(['nearest', 'lowest_hp', 'strongest', 'protect_ally']), skill_order: skillIds.filter((id) => R.skills[id].kind === 'active') },
    });
  }
  return { engine_version: 'ENGINE_V1', battle_id: 'BTL_' + n, config_version: 'release_candidate', stage_id: stageId, team };
}
const seedOf = (n) => ((n + 1) * 2654435761 >>> 0).toString(16).padStart(8, '0').repeat(4);

test('golden: shield merge keeps one shield, max amount, new expiry, capped (ENGINE_V1 §3)', () => {
  assert.deepEqual(mergeShield(null, 50000, 60, 100000), { amount: 50000, expire: 60 });
  assert.deepEqual(mergeShield({ amount: 80000, expire: 40 }, 50000, 70, 100000), { amount: 80000, expire: 70 });
  assert.deepEqual(mergeShield({ amount: 20000, expire: 40 }, 50000, 70, 100000), { amount: 50000, expire: 70 });
  assert.deepEqual(mergeShield({ amount: 90000, expire: 40 }, 150000, 70, 100000), { amount: 100000, expire: 70 });
});

test('golden: hard control window, union and 3 s budget (ENGINE_V1 §4)', () => {
  const zero = { window_end: 0, used: 0, hard_until: 0, immune_until: 0 };
  let s = applyHardCc(zero, 10, 10); // root 1 s at tick 10 → active 11..20
  assert.deepEqual(s, { cc: { window_end: 111, used: 10, hard_until: 21, immune_until: 0 }, applied: 10 });
  s = applyHardCc(s.cc, 15, 10); // overlaps 16..25: union adds only 21..25
  assert.deepEqual(s.cc, { window_end: 111, used: 15, hard_until: 26, immune_until: 0 });
  assert.equal(s.applied, 5);
  s = applyHardCc(s.cc, 40, 20); // gap: adds 41..55 but only 15 left
  assert.deepEqual(s.cc, { window_end: 111, used: 30, hard_until: 56, immune_until: 111 });
  assert.equal(s.applied, 15);
  assert.equal(applyHardCc(s.cc, 60, 10).applied, 0); // immune until the window ends
  const fresh = applyHardCc(s.cc, 111, 10); // window ended: a new window opens at 112
  assert.deepEqual(fresh.cc, { window_end: 212, used: 10, hard_until: 122, immune_until: 0 });
});

test('golden: smallest reaction id wins, secondary tie goes to smaller id (ENGINE_V1 §4–5)', () => {
  const rs = [{ id: 'REA_001', element: 'lightning', target_status: 'STS_005' }, { id: 'REA_002', element: 'ice', target_status: 'STS_005' }];
  assert.equal(pickReaction(rs, ['ice', 'lightning'], ['STS_005']).id, 'REA_001');
  assert.equal(pickReaction(rs, ['ice'], ['STS_005']).id, 'REA_002');
  assert.equal(pickReaction(rs, ['fire'], ['STS_005']), null);
  assert.equal(pickSecondary([{ id: 'wood', affinity: 80 }, { id: 'water', affinity: 40 }, { id: 'fire', affinity: 40 }]).id, 'fire');
  assert.equal(pickSecondary([{ id: 'wood', affinity: 80 }]), null);
  for (const r of R.reactions.slice(1)) assert.ok(r.id > R.reactions[0].id, 'reactions sorted by id');
});

test('golden: movement step, detours and corner rule (ENGINE_V1 §2)', () => {
  const none = new Set();
  assert.deepEqual(planStep({ x: 2000, y: 2000 }, { x: 9000, y: 2000 }, 110, none, 12000, 8000), { x: 2110, y: 2000 }); // speed 11
  // straight cell (3,2) taken: +45° lands in (3,2) too, −45° cuts the corner of (3,2), so +90° sidesteps
  const blocked = new Set(['3,2']);
  assert.deepEqual(planStep({ x: 2950, y: 2000 }, { x: 9000, y: 2000 }, 110, blocked, 12000, 8000), { x: 2950, y: 2110 });
  // straight cell taken, +45° free → diagonal detour
  assert.deepEqual(planStep({ x: 2950, y: 2500 }, { x: 9000, y: 2500 }, 110, new Set(['3,2']), 12000, 8000), { x: 2950, y: 2610 });
  // diagonal into (3,3) with (3,2) taken: corner rule rejects, tries next detour
  const corner = new Set(['3,2']);
  const step = planStep({ x: 2950, y: 2950 }, { x: 9000, y: 9000 }, 110, corner, 12000, 12000);
  assert.ok(step === null || !(Math.floor(step.x / 1000) === 3 && Math.floor(step.y / 1000) === 3));
  // candidates outside the field are skipped; a sidestep inside the own cell is allowed
  assert.deepEqual(planStep({ x: 11950, y: 7950 }, { x: 11950, y: 9000 }, 110, none, 12000, 8000), { x: 11840, y: 7950 });
  assert.equal(planStep({ x: 2000, y: 2000 }, { x: 9000, y: 2000 }, 0, none, 12000, 8000), null);
});

test('every P1 stage resolves with an appropriate team', () => {
  for (const [i, id] of stageIds.entries()) {
    const level = Math.min(40, R.stages[id].enemies[0].level + 2);
    const result = simulateBattle(R, makeInput(i, id, level, 5), seedOf(i));
    assert.ok(['win', 'loss'].includes(result.outcome));
    assert.ok(result.ticks >= 1 && result.ticks <= 1800);
  }
});

test('1000 battles: byte-identical replays, input order independence, bounds and CPU', () => {
  let maxBytes = 0, maxMs = 0, sameTick = 0, wins = 0, reactions = 0;
  const times = [];
  for (let n = 0; n < 1000; n++) {
    const stageId = stageIds[n % stageIds.length];
    const level = 1 + (n % 40);
    const input = makeInput(n, stageId, level, 1 + (n % 5));
    const t0 = performance.now();
    const a = simulateBattle(R, input, seedOf(n), { trace: true });
    const ms = performance.now() - t0;
    times.push(ms); maxMs = Math.max(maxMs, ms);
    const b = simulateBattle(R, input, seedOf(n));
    const reversed = simulateBattle(R, { ...input, team: [...input.team].reverse() }, seedOf(n));
    assert.equal(a.replay_base64, b.replay_base64, 'same input + seed → same bytes');
    assert.equal(a.replay_base64, reversed.replay_base64, 'team array order does not matter');
    assert.deepEqual(a.summary, b.summary);
    assert.ok(a.replay_bytes <= 65536 && a.replay_base64 !== null);
    const decoded = decodeReplay(Uint8Array.from(Buffer.from(a.replay_base64, 'base64')));
    assert.equal(decoded.events.length, a.trace.events.length);
    assert.equal(decoded.header.outcome, a.outcome);
    assert.ok(a.trace.checks.max_cc_used <= 30 && a.trace.checks.max_shield_ratio_ok && a.trace.checks.crit_ok);
    if (a.reason === 'mutual_defeat') assert.equal(a.outcome, 'loss');
    assert.ok(!JSON.stringify(a).includes(seedOf(n)), 'seed never leaves the engine');
    maxBytes = Math.max(maxBytes, a.replay_bytes);
    sameTick += a.trace.checks.same_tick_cc_after_commit;
    reactions += a.trace.events.filter((e) => e.k === 'reaction').length;
    if (a.outcome === 'win') wins++;
  }
  times.sort((x, y) => x - y);
  const p99 = times[Math.floor(times.length * 0.99)];
  assert.ok(p99 < 500, 'CPU p99 under 500 ms, got ' + p99);
  console.log(JSON.stringify({ battles: 1000, wins, max_replay_bytes: maxBytes, p99_ms: Math.round(p99), max_ms: Math.round(maxMs), reactions, same_tick_cc_after_commit: sameTick }));
});

test('full-length 5v5 replay stays within 64 KiB', () => {
  // Timeout-length: stage 20 bosses vs. a weak but numerous team still ends; measure the worst case seen.
  let worst = 0;
  for (let n = 0; n < 40; n++) {
    const r = simulateBattle(R, makeInput(5000 + n, 'PVE_020', 40, 5), seedOf(5000 + n));
    worst = Math.max(worst, r.replay_bytes);
    assert.ok(r.replay_bytes <= 65536);
  }
  console.log(JSON.stringify({ stage: 'PVE_020', worst_replay_bytes: worst }));
});

test('snapshot_v1 hash ignores key order; seed_v1 is deterministic and private', () => {
  const a = { b: 1, a: [2, { d: 3, c: 4 }] }, b = { a: [2, { c: 4, d: 3 }], b: 1 };
  assert.equal(canonicalSnapshot(a), canonicalSnapshot(b));
  assert.equal(snapshotHash(a), snapshotHash(b));
  assert.throws(() => snapshotHash({ x: 0.5 }));
  const secret = new Uint8Array(32).fill(7);
  assert.equal(deriveSeedHex(secret, 'BTL_1'), deriveSeedHex(secret, 'BTL_1'));
  assert.notEqual(deriveSeedHex(secret, 'BTL_1'), deriveSeedHex(secret, 'BTL_2'));
  assert.match(deriveSeedHex(secret, 'BTL_1'), /^[0-9a-f]{32}$/);
  assert.throws(() => deriveSeedHex(new Uint8Array(8), 'BTL_1'));
});

test('invalid input is rejected before simulation', () => {
  const ok = makeInput(1, 'PVE_001', 5, 1);
  assert.throws(() => simulateBattle(R, { ...ok, engine_version: 'ENGINE_V0' }, seedOf(1)));
  assert.throws(() => simulateBattle(R, { ...ok, stage_id: 'PVE_999' }, seedOf(1)));
  assert.throws(() => simulateBattle(R, { ...ok, team: [...ok.team, { ...ok.team[0] }] }, seedOf(1)), /position/);
  const badOrder = { ...ok.team[0], tactics: { ...ok.team[0].tactics, skill_order: ['SKL_999'] } };
  assert.throws(() => simulateBattle(R, { ...ok, team: [badOrder] }, seedOf(1)), /skill order/);
});
