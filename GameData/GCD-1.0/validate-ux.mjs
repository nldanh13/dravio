// Kiểm tra chéo ux_specs, perf_budgets, measurements. Chạy: node GameData/GCD-1.0/validate-ux.mjs
import { readFileSync } from 'node:fs';
const dir = new URL('.', import.meta.url);
const load = (f) => JSON.parse(readFileSync(new URL(f, dir), 'utf8'));
const ux = load('ux_specs.json'), perf = load('perf_budgets.json'), ms = load('measurements.json');
const errors = [];
const mIds = new Set(ms.data.map((m) => m.id));
const tiers = new Set(perf.data.device_tiers.map((t) => t.id).concat('all'));
const used = new Set();
const ids = new Set();
for (const f of [ux, perf, ms]) if (f.schema_version !== '1.0.0' || !f.source_gdd_commit) errors.push('header thiếu');
const rows = [...ux.data.specs, ...ux.data.tap_budgets];
for (const s of rows) {
  if (ids.has(s.id)) errors.push(`trùng id ${s.id}`);
  ids.add(s.id);
  if (s.measurement_id) { if (!mIds.has(s.measurement_id)) errors.push(`${s.id}: ${s.measurement_id} không tồn tại`); used.add(s.measurement_id); }
  if (!['platform', 'research', 'proposal'].includes(s.source_type)) errors.push(`${s.id}: source_type sai`);
  if (s.source_type !== 'proposal' && !s.source_url) errors.push(`${s.id}: thiếu nguồn`);
  if (s.applies_to_tier && !tiers.has(s.applies_to_tier)) errors.push(`${s.id}: tier sai`);
  for (const [k, v] of Object.entries(s.limit ?? { max_taps: s.max_taps })) {
    const vals = Array.isArray(v) ? v : [v];
    if (typeof v !== 'string' && vals.some((x) => typeof x !== 'number' || !Number.isFinite(x) || x < 0)) errors.push(`${s.id}.${k}: số không hợp lệ`);
  }
  const l = s.limit ?? {};
  for (const [a, b] of [['min_dp', 'max_dp'], ['min_ms', 'max_ms'], ['median_min_min', 'median_max_min']]) if (a in l && b in l && l[a] > l[b]) errors.push(`${s.id}: ${a} > ${b}`);
}
for (const m of ms.data) {
  if (!/^M-\d{2}$/.test(m.id)) errors.push(`${m.id}: id sai`);
  if (m.stage === 'live') { if (!m.pass && !['M-30', 'M-31'].includes(m.id)) errors.push(`${m.id}: thiếu pass`); used.add(m.id); }
}
for (const id of mIds) if (!used.has(id)) errors.push(`${id}: không thông số nào dùng`);
const d = ux.data.specs.find((s) => s.id === 'perf.frame.low_30fps').limit;
if (d.p95_max_ms > 1000 / 30 + 0.05) errors.push('ngân sách khung 30 fps sai');
console.log(`${rows.length} thông số, ${ms.data.length} phép đo, ${perf.data.device_tiers.length} hạng máy, ${perf.data.network_profiles.length} hồ sơ mạng`);
if (errors.length) { console.error(errors.join('\n')); process.exit(1); }
console.log('OK');
