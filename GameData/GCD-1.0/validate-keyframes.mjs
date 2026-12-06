// Kiểm tra animation_keyframes.json với hợp đồng xương trong animation_specs.json.
// Chạy: node GameData/GCD-1.0/validate-keyframes.mjs
import { readFileSync } from 'node:fs';
const dir = new URL('.', import.meta.url);
const load = (f) => JSON.parse(readFileSync(new URL(f, dir), 'utf8'));
const kf = load('animation_keyframes.json').data, spec = load('animation_specs.json').data;
const rigs = Object.fromEntries(spec.rigs.map((r) => [r.code, r]));
const errors = [];
const wild = (pat, s) => new RegExp('^' + pat.replace(/\*/g, '.*') + '$').test(s);
const names = new Set();
for (const c of kf.clips) {
  if (names.has(c.name)) errors.push(`trùng clip ${c.name}`);
  names.add(c.name);
  const refRig = c.reference_rig ?? kf.reference_rig, ref = new Set(rigs[refRig].bones.map((b) => b.name));
  if (!Number.isInteger(c.frames) || c.frames <= 0) errors.push(`${c.name}: frames sai`);
  for (const [m, f] of Object.entries(c.markers)) if (f < 0 || f > c.frames) errors.push(`${c.name}.${m}: ngoài clip`);
  for (const t of c.tracks) {
    if (!ref.has(t.bone)) errors.push(`${c.name}: ${t.bone} không có trong ${refRig}`);
    if (!['rot', 'pos'].includes(t.channel) || !['x', 'y', 'z'].includes(t.axis)) errors.push(`${c.name}.${t.bone}: kênh/trục sai`);
    const k = t.keys;
    if (k[0][0] !== 0 || k.at(-1)[0] !== c.frames) errors.push(`${c.name}.${t.bone}.${t.channel}${t.axis}: phải có key ở 0 và ${c.frames}`);
    for (let i = 1; i < k.length; i++) if (k[i][0] <= k[i - 1][0]) errors.push(`${c.name}.${t.bone}: khung không tăng`);
    for (const [, v, e] of k) if (!Number.isFinite(v) || !kf.easing.includes(e)) errors.push(`${c.name}.${t.bone}: giá trị/easing sai`);
    if (c.loop && Math.abs(k[0][1] - k.at(-1)[1]) > 1e-6) errors.push(`${c.name}.${t.bone}: clip lặp nhưng đầu ≠ cuối`);
  }
  for (const fam of c.families) {
    const rule = kf.family[fam], rig = rigs[fam];
    if (!rule || !rig) { errors.push(`${c.name}: họ ${fam} không có`); continue; }
    const bones = new Set(rig.bones.map((b) => b.name)), seen = new Set();
    const drops = [...rule.drop, ...((c.family_drop ?? {})[fam] ?? [])];
    for (const t of c.tracks) {
      if (drops.some((p) => wild(p, t.bone))) continue;
      const b = rule.bone_map[t.bone] ?? t.bone;
      if (!bones.has(b)) errors.push(`${c.name}@${fam}: xương ${b} không có`);
      if (t.channel === 'pos' && !rig.animated_position_bones.includes(b)) errors.push(`${c.name}@${fam}: ${b} không được có kênh vị trí`);
      const key = `${b}.${t.channel}.${t.axis}`;
      if (seen.has(key)) errors.push(`${c.name}@${fam}: hai track trùng ${key}`);
      seen.add(key);
    }
  }
}
console.log(`${kf.clips.length} clip mở rộng, ${Object.keys(kf.family).length} họ`);
if (errors.length) { console.error(errors.join('\n')); process.exit(1); }
console.log('OK');
