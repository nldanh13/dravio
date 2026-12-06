// Kiểm tra chéo animation_specs với families, art_assets, basic_attacks, skills, enemies, boss_profiles, audio_vfx.
// Chạy: node GameData/GCD-1.0/validate-animation.mjs
import { readFileSync } from 'node:fs';
const dir = new URL('.', import.meta.url);
const load = (f) => JSON.parse(readFileSync(new URL(f, dir), 'utf8'));
const an = load('animation_specs.json');
const fam = load('families.json').data, art = load('art_assets.json').data, atk = load('basic_attacks.json').data;
const skills = load('skills.json').data, enemies = load('enemies.json').data, av = load('audio_vfx.json').data;
const A = an.data, errors = [];
const eq = (a, b) => Math.abs(a - b) < 1e-6;
const isQ = (t) => eq(Math.round(t / A.marker_quantum_s) * A.marker_quantum_s, t);
if (an.schema_version !== '1.0.0' || !an.source_gdd_commit) errors.push('header thiếu');

const clips = new Map(A.clips.map((c) => [c.name, c]));
for (const c of A.clips) {
  if (c.marker_unit === 'cycle_fraction') {
    if (c.length_rule !== 'rig.walk_cycle_s') errors.push(`${c.name}: thiếu length_rule`);
    for (const [m, t] of Object.entries(c.markers)) if (t < 0 || t >= 1) errors.push(`${c.name}.${m}: phân số chu kỳ sai`);
    continue;
  }
  if (!(c.length_s > 0) || !isQ(c.length_s)) errors.push(`${c.name}: độ dài phải > 0 và bội số 0,1 s`);
  for (const [m, t] of Object.entries(c.markers)) {
    if (!isQ(t)) errors.push(`${c.name}.${m}: marker không phải bội số 0,1 s`);
    if (t < 0 || t > c.length_s) errors.push(`${c.name}.${m}: marker ngoài clip`);
  }
}
for (const [set, names] of Object.entries(A.clip_sets)) for (const n of names) if (!clips.has(n)) errors.push(`${set}: thiếu clip ${n}`);

const rigByName = new Map(A.rigs.map((r) => [r.rig, r])), rigByCode = new Map(A.rigs.map((r) => [r.code, r]));
for (const r of A.rigs) {
  r.bones_by_lod.forEach((b, i) => { if (b > A.bone_limits_by_lod[i]) errors.push(`${r.code}: LOD${i} ${b} xương > ${A.bone_limits_by_lod[i]}`); });
  if (!(r.bones_by_lod[0] >= r.bones_by_lod[1] && r.bones_by_lod[1] >= r.bones_by_lod[2])) errors.push(`${r.code}: xương không giảm theo LOD`);
  const wf = Math.round(r.walk_cycle_s * A.keyframe_fps);
  if (!eq(wf, r.walk_cycle_s * A.keyframe_fps) || wf % 2) errors.push(`${r.code}: chu kỳ đi phải là số khung chẵn`);
  if (r.sockets.length > 7) errors.push(`${r.code}: quá 7 socket`);
  if (!A.clip_sets[r.clip_set]) errors.push(`${r.code}: clip_set ${r.clip_set} không có`);
  if (A.rideable_rigs.includes(r.code) !== r.sockets.includes('sk_saddle')) errors.push(`${r.code}: sk_saddle không khớp rideable_rigs`);
}
for (const f of fam) {
  const r = rigByName.get(f.rig);
  if (!r) errors.push(`${f.id}: rig ${f.rig} chưa có`);
  else if (r.family_id !== f.id) errors.push(`${f.id}: family_id của rig ${r.code} sai`);
}
const full = new Set(A.clip_sets.dragon_full);
for (const a of art.filter((x) => x.kind === 'dragon_base')) {
  if (!rigByName.has(a.rig)) errors.push(`${a.id}: rig ${a.rig} chưa có`);
  for (const n of a.animations) if (!full.has(n)) errors.push(`${a.id}: clip ${n} thiếu trong bộ rồng`);
}

const contact = clips.get('attack').markers.ev_contact, release = clips.get('skill').markers.ev_release;
for (const b of atk) if (!eq(b.windup_seconds + b.commit_seconds, contact)) errors.push(`${b.id}: windup+commit ${b.windup_seconds + b.commit_seconds} ≠ ev_contact ${contact}`);
for (const e of enemies) {
  const ba = e.basic_attack;
  if (!eq(ba.windup_seconds + ba.commit_seconds, contact)) errors.push(`${e.id}: windup+commit ≠ ev_contact`);
  const code = A.enemy_rig_map[e.id];
  if (!code || !rigByCode.has(code)) errors.push(`${e.id}: chưa có rig`);
}
let active = 0;
for (const s of skills.filter((x) => x.kind === 'active')) {
  active++;
  if (!eq(s.windup_seconds + s.commit_seconds, release)) errors.push(`${s.id}: windup+commit ≠ ev_release ${release}`);
  if (s.windup_seconds + s.commit_seconds + s.recovery_seconds > clips.get('skill').length_s + 1e-6) errors.push(`${s.id}: dài hơn clip skill`);
  if (!Object.values(A.vfx_templates).some((t) => t.includes(s.target))) errors.push(`${s.id}: target ${s.target} chưa có mẫu VFX`);
}
const cue = (ev) => av.find((x) => x.event === ev);
if (!eq(clips.get('hatch').length_s, cue('hatch').duration_seconds)) errors.push('hatch ≠ cue hatch');
if (clips.get('eat').length_s > 0.8) errors.push('eat > 0,8 s (UX06)');
if (A.budgets.anim_cpu_ms_low > 5 || A.budgets.clip_memory_cap_mb > 40) errors.push('ngân sách vượt D21');

console.log(`${A.rigs.length} rig, ${A.clips.length} clip, ${fam.length} họ, ${enemies.length} địch, ${active} kỹ năng chủ động`);
if (errors.length) { console.error(errors.join('\n')); process.exit(1); }
console.log('OK');
