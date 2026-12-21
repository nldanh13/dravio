// Kiểm duyệt art skin: mọi PNG trong Client/Assets/_Project/Resources/Skins/<id>/ phải
//  - đặt tên đúng mã slot (Client/tools/skin-slots.json, sinh từ Core/Skin/SkinCatalog.cs),
//  - có dòng "approve <slot> = sha256:<hex> <w>x<h> by:<người duyệt> on:<ngày>" trong skin.txt,
//  - khớp sha256 và kích thước của tệp hiện tại (sửa ảnh thì phải duyệt lại),
//  - đúng cỡ slot (icon/chân dung/minh họa: 1×, 2× hoặc 3×; khung 9-slice/nền: ≥ 1× và đủ chỗ border).
// Model 3D (slot model.*, kind Model): tệp <slot>.fbx, dòng duyệt "approve <slot> = sha256:<hex> tris:<n> by:… on:…"
// với n ≤ max_tris của slot (game đếm lại tam giác lúc nạp và so với n).
// Khóa màu phải có trong bảng màu. Chạy: node Client/tools/check-skins.mjs   (thoát mã 1 nếu có lỗi)
// In dòng approve gợi ý cho ảnh chưa duyệt: node Client/tools/check-skins.mjs --suggest <người duyệt>
import {readFileSync, readdirSync, existsSync, statSync} from 'node:fs';
import {join, dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
import {createHash} from 'node:crypto';

const here = dirname(fileURLToPath(import.meta.url));
const skinsDir = join(here, '..', 'Assets', '_Project', 'Resources', 'Skins');
const externalDir = join(skinsDir, '..', '..', 'AddressableModels');
const fontsDir = join(skinsDir, '..', 'Fonts');
const catalog = JSON.parse(readFileSync(join(here, 'skin-slots.json'), 'utf8'));
const slots = new Map(catalog.slots.map(s => [s.id, s]));
const palette = new Set(catalog.palette);
const suggestIdx = process.argv.indexOf('--suggest');
const reviewer = suggestIdx > 0 ? process.argv[suggestIdx + 1] : null;
const errors = [];
const suggestions = [];

function slotDef(id) {
  if (slots.has(id)) return slots.get(id);
  if (id.startsWith(catalog.species_prefix) && id.length > catalog.species_prefix.length)
    return {id, kind: 'Portrait', size: catalog.species_size, border: 0};
  return null;
}

function pngSize(buf) {
  const sig = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];
  if (buf.length < 24 || sig.some((b, i) => buf[i] !== b) || buf.toString('latin1', 12, 16) !== 'IHDR') return null;
  return [buf.readUInt32BE(16), buf.readUInt32BE(20)];
}

function scaleOk(def, w, h) {
  const [sw, sh] = def.size;
  if (def.kind === 'Frame9' || def.kind === 'Background') return w >= sw && h >= sh && w >= 2 * def.border && h >= 2 * def.border;
  return [1, 2, 3].some(k => w === sw * k && h === sh * k);
}

function parseManifest(file, id) {
  const m = {approvals: new Map()};
  readFileSync(file, 'utf8').split('\n').forEach((raw, i) => {
    const line = raw.trim(), n = i + 1;
    if (!line || line.startsWith('#')) return;
    if (line.startsWith('approve ')) {
      const rest = line.slice(8), eq = rest.indexOf('=');
      if (eq <= 0) return errors.push(`${id}/skin.txt:${n}: approve thiếu '='`);
      const slot = rest.slice(0, eq).trim(), a = {slot};
      if (!slotDef(slot)) return errors.push(`${id}/skin.txt:${n}: slot lạ ${slot}`);
      for (const p of rest.slice(eq + 1).trim().split(/\s+/)) {
        if (p.startsWith('sha256:')) a.sha = p.slice(7).toLowerCase();
        else if (p.startsWith('by:')) a.by = p.slice(3);
        else if (p.startsWith('on:')) a.on = p.slice(3);
        else if (/^\d+x\d+$/.test(p)) [a.w, a.h] = p.split('x').map(Number);
        else if (/^tris:\d+$/.test(p)) a.tris = Number(p.slice(5));
        else errors.push(`${id}/skin.txt:${n}: phần lạ ${p}`);
      }
      if (!/^[0-9a-f]{64}$/.test(a.sha || '')) return errors.push(`${id}/skin.txt:${n}: thiếu sha256`);
      if (!a.by) return errors.push(`${id}/skin.txt:${n}: thiếu người duyệt (by:)`);
      if (!a.on || !/^\d{4}-\d{2}-\d{2}$/.test(a.on)) return errors.push(`${id}/skin.txt:${n}: thiếu ngày duyệt (on:yyyy-mm-dd)`);
      const model = slotDef(slot).kind === 'Model';
      if (model && !a.tris) return errors.push(`${id}/skin.txt:${n}: thiếu số tam giác (tris:)`);
      if (model && a.tris > slotDef(slot).max_tris) return errors.push(`${id}/skin.txt:${n}: ${slot} ${a.tris} tam giác vượt ngân sách ${slotDef(slot).max_tris}`);
      if (!model && !a.w) return errors.push(`${id}/skin.txt:${n}: thiếu kích thước WxH`);
      m.approvals.set(slot, a);
      return;
    }
    const eq = line.indexOf('=');
    if (eq <= 0) return errors.push(`${id}/skin.txt:${n}: thiếu '='`);
    const key = line.slice(0, eq).trim(), value = line.slice(eq + 1).trim();
    if (key === 'name') return;
    if (catalog.fonts.includes(key)) {
      const family = value.split('-')[0];
      if (!/^[A-Za-z0-9-]+$/.test(value) || !existsSync(join(fontsDir, value + '.ttf'))) errors.push(`${id}/skin.txt:${n}: không có font ${value}.ttf trong Resources/Fonts`);
      else if (!existsSync(join(fontsDir, `OFL-${family}.txt`))) errors.push(`${id}/skin.txt:${n}: font ${value} thiếu giấy phép OFL-${family}.txt`);
      return;
    }
    if (catalog.sizes.includes(key)) {
      const [min, max] = catalog.size_range;
      if (!/^\d+$/.test(value) || +value < min || +value > max) errors.push(`${id}/skin.txt:${n}: cỡ chữ sai ${value} (cần ${min}–${max})`);
      return;
    }
    const tintOk = key.startsWith('tint.') && slotDef(key.slice(5));
    if (!palette.has(key) && !tintOk) errors.push(`${id}/skin.txt:${n}: khóa màu lạ ${key}`);
    if (!/^#([0-9a-fA-F]{6}|[0-9a-fA-F]{8})$/.test(value)) errors.push(`${id}/skin.txt:${n}: màu sai ${value}`);
  });
  return m;
}

if (!existsSync(skinsDir)) { console.log('Không có thư mục skin.'); process.exit(0); }
const dirs = readdirSync(skinsDir).filter(d => statSync(join(skinsDir, d)).isDirectory()).sort();
if (existsSync(externalDir))
  for (const d of readdirSync(externalDir)) {
    if (d.endsWith('.meta')) continue;
    if (!dirs.includes(d) || !statSync(join(externalDir, d)).isDirectory())
      errors.push(`AddressableModels/${d}: cần thư mục theo mã skin có sẵn`);
  }
const indexFile = join(skinsDir, 'index.txt');
if (existsSync(indexFile))
  for (const id of readFileSync(indexFile, 'utf8').split('\n').map(s => s.trim()).filter(s => s && !s.startsWith('#')))
    if (!dirs.includes(id)) errors.push(`index.txt: skin ${id} không có thư mục`);

let images = 0, models = 0;
for (const id of dirs) {
  const dir = join(skinsDir, id), mf = join(dir, 'skin.txt');
  if (!existsSync(mf)) { errors.push(`${id}: thiếu skin.txt`); continue; }
  const m = parseManifest(mf, id);
  const pngs = readdirSync(dir).filter(f => f.endsWith('.png'));
  for (const f of pngs) {
    images++;
    const slot = f.slice(0, -4), def = slotDef(slot);
    if (!def) { errors.push(`${id}/${f}: tên không phải mã slot`); continue; }
    if (def.kind === 'Model') { errors.push(`${id}/${f}: slot ${slot} là model, cần tệp .fbx`); continue; }
    const buf = readFileSync(join(dir, f)), size = pngSize(buf);
    if (!size) { errors.push(`${id}/${f}: không phải PNG hợp lệ`); continue; }
    const [w, h] = size, sha = createHash('sha256').update(buf).digest('hex');
    if (!scaleOk(def, w, h)) errors.push(`${id}/${f}: cỡ ${w}x${h} sai, slot cần ${def.size.join('x')} (1×/2×/3×)`);
    const a = m.approvals.get(slot);
    if (!a) {
      errors.push(`${id}/${f}: chưa được duyệt`);
      if (reviewer) suggestions.push(`approve ${slot} = sha256:${sha} ${w}x${h} by:${reviewer} on:${new Date().toISOString().slice(0, 10)}`);
    } else if (a.sha !== sha || a.w !== w || a.h !== h) {
      errors.push(`${id}/${f}: đã đổi sau khi duyệt (cần duyệt lại)`);
      if (reviewer) suggestions.push(`approve ${slot} = sha256:${sha} ${w}x${h} by:${reviewer} on:${new Date().toISOString().slice(0, 10)}`);
    }
  }
  const fbxs = readdirSync(dir).filter(f => f.toLowerCase().endsWith('.fbx'));
  const external = join(externalDir, id);
  const packs = existsSync(external) && statSync(external).isDirectory()
    ? readdirSync(external).filter(f => f.toLowerCase().endsWith('.fbx')) : [];
  for (const f of [...fbxs, ...packs]) {
    models++;
    const slot = f.slice(0, -4), def = slotDef(slot);
    if (!def || def.kind !== 'Model') { errors.push(`${id}/${f}: tên không phải mã slot model`); continue; }
    if (packs.includes(f) && !slot.startsWith('model.dragon.')) { errors.push(`${id}/${f}: gói Addressables chỉ nhận model rồng`); continue; }
    if (packs.includes(f) && fbxs.includes(f)) { errors.push(`${id}/${f}: trùng giữa Resources và AddressableModels`); continue; }
    const sha = createHash('sha256').update(readFileSync(join(packs.includes(f) ? external : dir, f))).digest('hex');
    const a = m.approvals.get(slot);
    const hint = `approve ${slot} = sha256:${sha} tris:<số tam giác game log ra> by:${reviewer} on:${new Date().toISOString().slice(0, 10)}`;
    if (!a) { errors.push(`${id}/${f}: chưa được duyệt`); if (reviewer) suggestions.push(hint); }
    else if (a.sha !== sha) { errors.push(`${id}/${f}: đã đổi sau khi duyệt (cần duyệt lại)`); if (reviewer) suggestions.push(hint); }
  }
  for (const slot of m.approvals.keys()) {
    const file = slot + (slotDef(slot).kind === 'Model' ? '.fbx' : '.png');
    if (![...pngs, ...fbxs, ...packs].includes(file)) errors.push(`${id}/skin.txt: duyệt ${slot} nhưng không có ${file}`);
  }
}

if (suggestions.length) console.log('Dòng approve gợi ý (chỉ thêm sau khi đã xem ảnh):\n' + suggestions.join('\n'));
if (errors.length) { console.error(errors.map(e => 'LỖI ' + e).join('\n')); process.exit(1); }
console.log(`OK ${dirs.length} skin, ${images} ảnh, ${models} model đã duyệt.`);
