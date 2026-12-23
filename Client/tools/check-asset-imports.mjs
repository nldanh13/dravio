// Kiểm .meta của ảnh và âm thanh theo Client/tools/asset-import-rules.json (cùng luật với
// Editor/DravioAssetImportRules.cs). Bắt trường hợp tệp được nhập ở máy chưa có postprocessor
// hoặc ai đó sửa tay .meta: Read/Write bật, mipmap cho UI, thiếu ASTC Android, nhạc không Streaming,
// ảnh gốc quá lớn. Chạy: node Client/tools/check-asset-imports.mjs   (thoát mã 1 nếu có lỗi)
import {readFileSync, readdirSync, existsSync, openSync, readSync, closeSync} from 'node:fs';
import {join, dirname, relative, extname} from 'node:path';
import {fileURLToPath} from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const client = join(here, '..');
const rules = JSON.parse(readFileSync(join(here, 'asset-import-rules.json'), 'utf8'));
// TextureImporterFormat / AudioClipLoadType theo giá trị số trong .meta.
const FORMAT = {ASTC_4x4: 48, ASTC_5x5: 49, ASTC_6x6: 50, ASTC_8x8: 51};
const LOAD = {DecompressOnLoad: 0, CompressedInMemory: 1, Streaming: 2};
const COMPRESSION = {PCM: 0, Vorbis: 1, ADPCM: 2, MP3: 3};
const TEXTURE = new Set(['.png', '.jpg', '.jpeg', '.tga', '.psd', '.exr', '.tif', '.tiff']);
const AUDIO = new Set(['.wav', '.mp3', '.ogg', '.aif', '.aiff', '.flac']);

function* walk(dir) {
  for (const e of readdirSync(dir, {withFileTypes: true})) {
    const p = join(dir, e.name);
    if (e.isDirectory()) yield* walk(p);
    else yield p;
  }
}

const num = (text, key) => {
  const m = text.match(new RegExp(`^\\s*${key}: (-?\\d+)`, 'm'));
  return m ? Number(m[1]) : undefined;
};
function platform(text, target) {
  const blocks = text.split(/\n  - serializedVersion: \d+\n/).slice(1);
  return blocks.find(b => new RegExp(`^\\s*buildTarget: ${target}$`, 'm').test(b));
}
function pngSize(file) {
  const fd = openSync(file, 'r');
  const buf = Buffer.alloc(24);
  readSync(fd, buf, 0, 24, 0);
  closeSync(fd);
  return buf.toString('latin1', 12, 16) === 'IHDR' ? [buf.readUInt32BE(16), buf.readUInt32BE(20)] : null;
}

export function checkTexture(path, meta, size) {
  const errors = [];
  const say = msg => errors.push(`${path}: ${msg}`);
  const skin = path.startsWith(rules.skins.path);
  const limit = skin ? rules.skins.maxSourcePixels : rules.maxSourcePixels;
  if (size && Math.max(...size) > limit) say(`ảnh gốc ${size.join('x')} vượt ${limit}px`);
  if (!path.includes(rules.readWriteFolder) && num(meta, 'isReadable') !== 0) say('Read/Write đang bật (chỉ cho phép trong ReadWrite/)');
  const max = num(meta, 'maxTextureSize');
  if (skin) {
    if (num(meta, 'enableMipMap') !== 0) say('skin UI không được bật mipmap');
    return errors;
  }
  const rule = rules.textures.find(r => path.includes(r.match));
  const sprite = rule.sprite || num(meta, 'textureType') === 8 || num(meta, 'textureType') === 2;
  if (sprite && num(meta, 'enableMipMap') !== 0) say('ảnh UI/Sprite không được bật mipmap');
  // UI 9-slice cần FullRect; sprite đặt trong thế giới phải cắt sát viền (Tight) để giảm overdraw.
  if (!rule.sprite && num(meta, 'textureType') === 8 && num(meta, 'spriteMeshType') !== 1)
    say(`sprite trong thế giới phải dùng spriteMeshType Tight (nhóm ${rule.name})`);
  if (max > rule.maxSize) say(`maxTextureSize ${max} > ${rule.maxSize} (nhóm ${rule.name})`);
  const android = platform(meta, 'Android');
  if (!android || num(android, 'overridden') !== 1 || num(android, 'textureFormat') !== FORMAT[rule.android])
    say(`thiếu override Android ${rule.android} (nhóm ${rule.name})`);
  else if (num(android, 'maxTextureSize') > rule.maxSize) say(`Android maxTextureSize > ${rule.maxSize}`);
  return errors;
}

export function checkAudio(path, meta) {
  const rule = rules.audio.find(r => path.includes(r.match));
  const errors = [];
  const defaults = meta.split(/\n  defaultSettings:\n/)[1] ?? '';
  if (num(defaults, 'loadType') !== LOAD[rule.loadType])
    errors.push(`${path}: loadType phải là ${rule.loadType} (nhóm ${rule.name})`);
  if (num(defaults, 'compressionFormat') !== COMPRESSION[rule.compression])
    errors.push(`${path}: nén phải là ${rule.compression} (nhóm ${rule.name})`);
  const ext = extname(path).toLowerCase();
  if (!rule.sources.includes(ext))
    errors.push(`${path}: tệp nguồn ${ext} không dùng cho nhóm ${rule.name}; dùng ${rule.sources.join(' hoặc ')}`);
  return errors;
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const errors = [];
  let textures = 0, audio = 0;
  for (const file of walk(join(client, 'Assets'))) {
    const ext = extname(file).toLowerCase();
    if (!TEXTURE.has(ext) && !AUDIO.has(ext)) continue;
    const path = relative(client, file).replaceAll('\\', '/');
    if (!existsSync(file + '.meta')) { errors.push(`${path}: thiếu .meta (hãy mở Unity để nhập)`); continue; }
    const meta = readFileSync(file + '.meta', 'utf8');
    if (TEXTURE.has(ext)) { textures++; errors.push(...checkTexture(path, meta, ext === '.png' ? pngSize(file) : null)); }
    else { audio++; errors.push(...checkAudio(path, meta)); }
  }
  for (const e of errors) console.error('✗ ' + e);
  console.log(`Đã kiểm ${textures} ảnh, ${audio} âm thanh: ${errors.length ? errors.length + ' lỗi' : 'đạt'}.`);
  process.exit(errors.length ? 1 : 0);
}
