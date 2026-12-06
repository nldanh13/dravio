// Kiểm ux_action_additions.json (mã màn và thao tác do khung UX/UI thêm): không trùng GSD, mã lỗi có trong error_catalog, màn tồn tại.
// Chạy: node GameData/GCD-1.0/validate-ux-additions.mjs
import { readFileSync } from 'node:fs';
const dir = new URL('.', import.meta.url);
const load = (f) => JSON.parse(readFileSync(new URL(f, dir), 'utf8'));
const add = load('ux_action_additions.json').data;
const gsdScreens = new Set(load('ui_screens.json').data.map((s) => s.id));
const gsdActions = new Set(load('screen_actions.json').data.map((a) => a.id));
const errs = new Set(load('error_catalog.json').data.map((e) => e.id));
const errors = [];
const scr = new Set();
for (const s of add.screens) {
  if (gsdScreens.has(s.id)) errors.push(`màn ${s.id} đã có trong ui_screens.json`);
  if (scr.has(s.id)) errors.push(`màn trùng ${s.id}`);
  scr.add(s.id);
}
const ids = new Set();
for (const a of add.actions) {
  if (!/^UI_[a-z_]+$/.test(a.id)) errors.push(`${a.id}: mã sai dạng`);
  if (gsdActions.has(a.id)) errors.push(`${a.id}: đã có trong screen_actions.json`);
  if (ids.has(a.id)) errors.push(`${a.id}: trùng`);
  ids.add(a.id);
  if (!gsdScreens.has(a.screen_id) && !scr.has(a.screen_id)) errors.push(`${a.id}: màn ${a.screen_id} không tồn tại`);
  for (const e of a.error_codes) if (!errs.has(e)) errors.push(`${a.id}: mã lỗi ${e} không có trong error_catalog`);
  if (!['local', 'query', 'preview', 'mutation'].includes(a.operation)) errors.push(`${a.id}: operation sai`);
  if ((a.operation === 'mutation') !== a.request_id_required) errors.push(`${a.id}: request_id_required phải khớp mutation`);
  if (!['none', 'cost', 'irreversible', 'hold', 'type_word'].includes(a.confirmation)) errors.push(`${a.id}: confirmation sai`);
}
console.log(`${add.screens.length} màn mới, ${add.actions.length} thao tác mới`);
if (errors.length) { console.error(errors.join('\n')); process.exit(1); }
console.log('OK');
