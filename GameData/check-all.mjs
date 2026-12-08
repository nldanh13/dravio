// Kiểm tra toàn bộ GameData: envelope, JSON hợp lệ, ID trùng, tham chiếu chéo, trigger, rồi chạy các validate-*.mjs.
// Chạy: node GameData/check-all.mjs   (thoát mã 1 nếu có lỗi)
import {readFileSync, readdirSync} from 'node:fs';
import {join, dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
import {execFileSync} from 'node:child_process';

const root = dirname(fileURLToPath(import.meta.url));
const dir = join(root, 'GCD-1.0');
const errors = [];
const files = readdirSync(dir).filter(f => f.endsWith('.json')).sort();
const cat = {};

for (const f of files) {
  let j;
  try { j = JSON.parse(readFileSync(join(dir, f), 'utf8')); }
  catch (e) { errors.push(`${f}: JSON không hợp lệ (${e.message})`); continue; }
  for (const k of ['schema_version', 'status', 'data']) if (!(k in j)) errors.push(`${f}: thiếu trường envelope "${k}"`);
  if (j.schema_version && !/^\d+\.\d+\.\d+$/.test(j.schema_version)) errors.push(`${f}: schema_version không theo MAJOR.MINOR.PATCH`);
  cat[f.replace('.json', '')] = j.data;
  if (Array.isArray(j.data)) {
    const seen = new Set();
    for (const r of j.data) {
      if (r && typeof r === 'object' && 'id' in r) {
        if (seen.has(r.id)) errors.push(`${f}: ID trùng ${r.id}`);
        seen.add(r.id);
      }
    }
  }
}

const ids = name => new Set((Array.isArray(cat[name]) ? cat[name] : []).map(r => r.id));
const ref = {
  dragon: ids('dragons'), item: ids('items'), skill: ids('skills'), enemy: ids('enemies'),
  family: ids('families'), element: ids('elements'), status: ids('statuses'), building: ids('buildings'),
};
const rules = [
  [/^(species_id|egg_species_id|owner_species_id)$/, 'dragon', /^DRG_/],
  [/^(item_id|learn_scroll_id)$/, 'item', /^ITM_/],
  [/^(skill_id|innate_skill_id)$/, 'skill', /^SKL_/],
  [/^enemy_id$/, 'enemy', /^ENM_/],
  [/^family_id$/, 'family', /^FAM_/],
  [/^(primary_element|element)$/, 'element', null],
  [/^status_id$/, 'status', /^STS_/],
];
function walk(file, node, path) {
  if (Array.isArray(node)) { node.forEach((v, i) => walk(file, v, `${path}[${i}]`)); return; }
  if (!node || typeof node !== 'object') return;
  for (const [k, v] of Object.entries(node)) {
    if (typeof v === 'string') {
      for (const [re, kind, prefix] of rules) {
        if (re.test(k) && (!prefix || prefix.test(v)) && ref[kind].size && !ref[kind].has(v))
          errors.push(`${file}: ${path}.${k} = ${v} không có trong danh mục ${kind}`);
      }
      if (k === 'id' && path.endsWith('.items') === false && /^ITM_/.test(v) && file !== 'items' && file !== 'item_details' && !ref.item.has(v))
        errors.push(`${file}: ${path}.id = ${v} không có trong items`);
    }
    if (k === 'skill_ids' && Array.isArray(v)) v.forEach(s => { if (!ref.skill.has(s)) errors.push(`${file}: ${path}.skill_ids chứa ${s} không có trong skills`); });
    walk(file, v, `${path}.${k}`);
  }
}
for (const [name, data] of Object.entries(cat)) walk(name, data, name);

// Trigger phải nằm trong danh mục D20 chi tiết §2.
const TRIGGERS = new Set(['hq_level','collect_gold','collect_food','collect_wood','collect_stone','collect_any','feed_food',
  'build_steps','build_steps_or_pve_win','hatch_eggs','breed_eggs','evolve_success','pve_first_wins','rewarded_pve_wins',
  'rewarded_pve_wins_with_family','owned_species_discovered','bred_mutation_discovered','boss_flawless_win','family_collection_complete','visit_dragon_profile','daily_complete']);
function triggers(file, node) {
  if (Array.isArray(node)) return node.forEach(n => triggers(file, n));
  if (!node || typeof node !== 'object') return;
  if (typeof node.trigger === 'string' && !TRIGGERS.has(node.trigger)) errors.push(`${file}: trigger "${node.trigger}" chưa có trong danh mục D20 chi tiết §2`);
  Object.values(node).forEach(v => triggers(file, v));
}
['quests', 'achievements', 'reward_tables'].forEach(n => triggers(n, cat[n]));

// Chạy các script kiểm tra có sẵn.
for (const s of readdirSync(dir).filter(f => /^validate-.*\.mjs$/.test(f)).sort()) {
  try { const output=execFileSync(process.execPath, [join(dir, s)], {stdio: 'pipe'}); if(['validate-quality-gate-v2.mjs','validate-system-review-v2.mjs','validate-p1-diagnostics.mjs','validate-p1-preview-template-semantics.mjs','validate-p1-balance-calibration.mjs','validate-p1-handoff-supplement.mjs','validate-p1-experience-refinement.mjs','validate-vertical-slice-wire.mjs'].includes(s))console.log(output.toString()); console.log(`PASS ${s}`); }
  catch (e) { errors.push(`${s} thất bại: ${(e.stdout || '').toString().slice(-500)}${(e.stderr || '').toString().slice(-500)}`); }
}

console.log(`${files.length} file JSON đã kiểm tra.`);
if (errors.length) { console.error(`${errors.length} lỗi:`); errors.forEach(e => console.error(' - ' + e)); process.exit(1); }
console.log('OK');
