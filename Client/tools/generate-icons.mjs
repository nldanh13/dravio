// Vẽ hình trứng, vật phẩm, trang bị và sự kiện thành SVG trong Client/assets/icons.
// Chạy: node Client/tools/generate-icons.mjs --write (không có --write thì chỉ kiểm tệp còn khớp).
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const folder = path.join(root, 'Client/assets/icons');
const read = file => JSON.parse(fs.readFileSync(path.join(root, file), 'utf8'));
const INK = '#5b3a21';

/** Pha [hex] về phía [to] một phần [t]. */
const mix = (hex, to, t) => '#' + [1, 3, 5].map(i => Math.round(parseInt(hex.slice(i, i + 2), 16) * (1 - t) + parseInt(to.slice(i, i + 2), 16) * t).toString(16).padStart(2, '0')).join('');
const light = (hex, t) => mix(hex, '#fffbe8', t);
const dark = (hex, t) => mix(hex, '#2b1a3a', t);

/** Một hình đang vẽ: mỗi màu tô là một dải sáng từ trên trái xuống dưới phải. */
class Icon {
  constructor(size = 128) { this.size = size; this.defs = []; this.body = []; }

  paint(color, up = 0.35, down = 0.22) {
    const id = 'g' + this.defs.length;
    this.defs.push(`<linearGradient id="${id}" x1="0.2" y1="0" x2="0.75" y2="1"><stop offset="0" stop-color="${light(color, up)}"/><stop offset="0.5" stop-color="${color}"/><stop offset="1" stop-color="${dark(color, down)}"/></linearGradient>`);
    return `url(#${id})`;
  }

  /** Khối có viền nâu. */
  shape(d, color, width = 4.5) { return this.add(`<path d="${d}" fill="${this.paint(color)}" stroke="${INK}" stroke-width="${width}" stroke-linejoin="round" stroke-linecap="round"/>`); }

  flat(d, color, opacity = 1) { return this.add(`<path d="${d}" fill="${color}" opacity="${opacity}"/>`); }

  line(d, color, width = 4) { return this.add(`<path d="${d}" fill="none" stroke="${color}" stroke-width="${width}" stroke-linecap="round" stroke-linejoin="round"/>`); }

  disc(x, y, r, color, width = 4.5) { return this.add(`<circle cx="${x}" cy="${y}" r="${r}" fill="${this.paint(color)}" stroke="${INK}" stroke-width="${width}"/>`); }

  dot(x, y, r, color, opacity = 1) { return this.add(`<circle cx="${x}" cy="${y}" r="${r}" fill="${color}" opacity="${opacity}"/>`); }

  /** Đốm sáng bốn cánh. */
  spark(x, y, r, color = '#f7c948') { return this.flat(`M${x} ${y - r}Q${x} ${y} ${x + r} ${y}Q${x} ${y} ${x} ${y + r}Q${x} ${y} ${x - r} ${y}Q${x} ${y} ${x} ${y - r}Z`, color); }

  clip(d) {
    this.defs.push(`<clipPath id="c"><path d="${d}"/></clipPath>`);
    return this.add('<g clip-path="url(#c)">');
  }

  add(text) { this.body.push(text); return this; }

  toString() {
    return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="${this.size}" height="${this.size}">\n<defs>${this.defs.join('')}</defs>\n${this.body.join('\n')}\n</svg>\n`;
  }
}

const SHELL = 'M64 8C90 8 108 50 108 77C108 104 88 120 64 120C40 120 20 104 20 77C20 50 38 8 64 8Z';

/** Vỏ mang màu chính của loài, hoa văn mang màu phụ (dragons.json egg_pattern). */
function egg([base, accent], pattern) {
  const icon = new Icon(256).shape(SHELL, base, 0).clip(SHELL);
  const mark = light(accent, 0.08);
  if (pattern === 'chấm') {
    for (const [x, y, r] of [[40, 48, 8], [70, 30, 6], [88, 60, 10], [58, 72, 11], [30, 82, 7], [82, 94, 8], [50, 104, 7], [104, 88, 6]]) icon.dot(x, y, r, mark);
  } else if (pattern === 'vòng') {
    for (const [y, width] of [[40, 7], [66, 11], [94, 8]]) icon.line(`M12 ${y - 5}Q64 ${y + 17} 116 ${y - 5}`, mark, width);
  } else if (pattern === 'sọc') {
    for (const x of [22, 43, 64, 85, 106]) {
      const top = 64 + (x - 64) * 0.25, bulge = 64 + (x - 64) * 1.35;
      icon.line(`M${top} 4C${bulge} 40 ${bulge} 92 ${top} 124`, mark, 6);
    }
  } else if (pattern === 'vảy') {
    for (let row = 0; row < 7; row++) for (let i = -1; i < 7; i++) {
      const x = 10 + i * 20 + (row % 2) * 10, y = 14 + row * 17;
      icon.line(`M${x - 10} ${y}Q${x - 9} ${y + 14} ${x} ${y + 16}Q${x + 9} ${y + 14} ${x + 10} ${y}`, mark, 3.5);
    }
  } else {
    icon.flat('M10 92Q38 74 64 90T118 84V128H10Z', mark, 0.75);
  }
  icon.flat('M108 60C112 104 86 116 60 112C92 122 118 116 118 80Z', dark(base, 0.5), 0.35);
  icon.add('</g>').flat('M42 30C32 42 29 56 30 66C36 56 44 44 54 32C52 24 47 24 42 30Z', '#ffffff', 0.55).dot(35, 76, 3.5, '#ffffff', 0.5);
  return icon.line(SHELL, INK, 5);
}

const slice = part => {
  if (part >= 1) return 'M64 68m-30 0a30 30 0 1 0 60 0a30 30 0 1 0 -60 0Z';
  const angle = part * 2 * Math.PI;
  return `M64 68V38A30 30 0 ${part > 0.5 ? 1 : 0} 1 ${(64 + 30 * Math.sin(angle)).toFixed(1)} ${(68 - 30 * Math.cos(angle)).toFixed(1)}Z`;
};

/** Đồng hồ bấm giờ: phần tô trên mặt cho biết lâu hay chóng. */
const speedup = (color, part) => new Icon()
  .shape('M54 8H74V24H54Z', color).shape('M98 26L108 36L100 44L90 34Z', color)
  .disc(64, 68, 46, color).disc(64, 68, 35, '#fdf3d8', 3).flat(slice(part), color, 0.75)
  .line('M64 68V42', INK, 5).line('M64 68L78 76', INK, 5).dot(64, 68, 5, INK).line('M30 52Q38 32 56 27', '#ffffff', 4);

const book = () => new Icon()
  .shape('M22 26Q22 16 32 16H98V96H34Q22 96 22 108Z', '#8a5aa8').shape('M22 108Q22 96 34 96H98V114H32Q22 114 22 108Z', '#fdf3d8')
  .line('M34 105H92', '#d9c49a', 3).line('M34 16V95', dark('#8a5aa8', 0.35), 4)
  .shape('M66 32L73 48L90 50L77 61L81 78L66 69L51 78L55 61L42 50L59 48Z', '#f4c84a', 3.5).shape('M82 96V122L89 115L96 122V96Z', '#d9574a', 3).spark(98, 22, 9);

const EMBLEMS = {
  attack: ['#d9574a', icon => icon.flat('M42 84Q44 58 60 40Q58 64 42 84ZM56 88Q60 60 78 40Q74 68 56 88ZM74 86Q78 64 92 48Q90 70 74 86Z', '#d9574a')],
  guard: ['#4f86b8', icon => icon.shape('M64 42L82 48V64Q80 78 64 86Q48 78 46 64V48Z', '#a9d0ea', 3)],
  heal: ['#5f9f58', icon => icon.shape('M57 46H71V58H83V72H71V84H57V72H45V58H57Z', '#bfe08a', 3)],
  slow: ['#8a62b4', icon => icon.line('M64 64Q70 60 70 66Q68 74 60 72Q50 66 56 56Q66 46 78 56Q86 70 74 82', '#8a62b4', 6)],
  work: ['#c98a3a', icon => icon.shape('M66 56L74 64L52 88L43 80Z', '#a5713f', 3).shape('M54 46L68 38L92 60L84 72L74 64L66 56Z', '#c9ced4', 3)],
};

/** Cuộn giấy buộc nơ, dấu giữa trang cho biết loại kỹ năng. */
function scroll(kind) {
  const [color, draw] = EMBLEMS[kind];
  const icon = new Icon().shape('M28 24H100V106H28Z', '#fdf0cf');
  draw(icon);
  return icon.shape('M20 14H108Q116 14 116 23T108 32H20Q12 32 12 23T20 14Z', color).shape('M20 96H108Q116 96 116 105T108 114H20Q12 114 12 105T20 96Z', color)
    .line('M22 20H70', '#ffffff', 3.5).line('M22 102H60', '#ffffff', 3.5);
}

const SEALS = {
  ITM_081: ['#6b9e52', 'M64 38Q92 52 84 88Q52 92 44 70Q42 50 64 38Z', 'M52 86Q62 70 72 56'],
  ITM_082: ['#c84e38', 'M38 78Q44 44 88 40Q82 54 88 62Q76 62 74 74Q62 68 56 80Q48 74 38 78Z', 'M48 66Q62 52 80 46'],
  ITM_083: ['#817c73', 'M38 84L46 54L64 40L84 50L92 84Z', 'M64 40L60 62L72 84M60 62L46 54'],
  ITM_084: ['#3b91a2', 'M42 88Q34 68 56 64Q74 62 66 52Q58 46 50 52Q50 38 66 38Q86 42 82 60Q78 72 62 74Q54 76 60 82Q72 86 86 76Q84 92 66 92Q50 94 42 88Z', ''],
  ITM_085: ['#d8a33d', 'M84 36Q90 66 62 82L50 92L46 88L52 78Q48 48 84 36Z', 'M54 82Q68 66 78 46'],
  ITM_086: ['#3f76ad', 'M64 36Q88 64 82 78Q76 92 64 92T46 78Q40 64 64 36Z', 'M54 74Q56 82 64 84'],
};

const seal = ([color, mark, vein]) => {
  const icon = new Icon().shape('M46 92L38 122L54 114L62 124L66 94ZM82 92L90 122L74 114L66 124L62 94Z', '#d9574a', 4).disc(64, 62, 50, '#e6b84c').disc(64, 62, 39, light(color, 0.55), 3).shape(mark, color, 3.5);
  if (vein) icon.line(vein, light(color, 0.55), 3);
  return icon.line('M26 46Q34 26 52 19', '#ffffff', 4);
};

const crystal = (icon, color) => icon.shape('M64 10L94 42L82 104L64 118L46 104L34 42Z', color)
  .flat('M64 14L48 44L64 112L46 102L37 43Z', '#ffffff', 0.35).line('M34 42L52 50H76L94 42M52 50L64 12L76 50L64 116Z', dark(color, 0.3), 2.5);

const ITEMS = {
  ITM_001: book,
  ITM_002: () => speedup('#7fb8d6', 1 / 60 * 3),
  ITM_003: () => speedup('#4f9bc4', 5 / 60),
  ITM_004: () => speedup('#4b7fc0', 15 / 60),
  ITM_005: () => speedup('#7a62c0', 1),
  ITM_006: () => new Icon().shape('M44 22L78 14L70 44L98 58L62 112L52 76L26 66Z', '#b58be0').flat('M46 26L74 19L58 60L32 64Z', '#ffffff', 0.4).line('M70 44L52 76', dark('#b58be0', 0.35), 3).spark(100, 26, 12).spark(26, 98, 9),
  ITM_007: () => new Icon().shape('M20 96Q30 112 64 112T108 96L98 84H30Z', '#e6b84c').disc(64, 58, 42, '#a274dc').flat('M64 30Q82 48 78 66Q72 80 62 80Q46 76 50 60Q58 62 60 52Q60 42 64 30Z', '#ffe9a8').line('M34 46Q40 30 54 25', '#ffffff', 5).spark(104, 20, 11),
  ITM_008: () => new Icon().shape('M64 10Q104 30 100 66Q94 100 64 120Q34 100 28 66Q24 30 64 10Z', '#4b9a86').line('M44 40Q64 56 84 40M38 62Q64 82 90 62M46 86Q64 98 82 86', light('#4b9a86', 0.55), 5).line('M64 24V108', '#e6b84c', 4).flat('M56 18Q34 32 36 60Q42 36 60 24Z', '#ffffff', 0.45),
  ITM_009: () => new Icon().shape('M34 34L72 14L106 42L102 88L62 114L24 86Z', '#8fa6b8').line('M84 52Q74 38 58 44Q42 54 48 72Q58 88 76 82', '#fdf3d8', 8).flat('M92 42L88 64L70 54Z', '#fdf3d8').flat('M38 38L68 22L52 40L34 60Z', '#ffffff', 0.4),
  ITM_010: () => new Icon().shape('M14 88L24 50L52 28L88 34L114 72L104 104L36 108Z', '#8a7462').flat('M28 52L52 34L66 40L42 64Z', '#ffffff', 0.25).shape('M52 58L64 48L76 58L70 72L56 72Z', '#e99a4c', 3).shape('M82 76L92 70L100 80L94 92L84 90Z', '#e99a4c', 3).shape('M34 82L44 76L52 86L46 96L36 94Z', '#e99a4c', 3),
  ITM_011: () => new Icon().shape('M34 22Q64 8 94 22L98 34Q64 22 30 34Z', '#a5713f').shape('M30 94Q64 106 98 94L94 108Q64 120 34 108Z', '#a5713f').shape('M36 32Q64 22 92 32Q98 64 92 96Q64 106 36 96Q30 64 36 32Z', '#e8d3a0').line('M35 44Q64 56 93 42M34 58Q64 70 94 56M34 72Q64 84 94 70M36 86Q64 98 92 84', '#b5945a', 3.5).line('M92 78Q114 80 110 102Q106 114 116 118', INK, 7).line('M92 78Q114 80 110 102Q106 114 116 118', '#e8d3a0', 3.5),
  ITM_012: () => new Icon().shape('M36 12L52 22H76L92 12L106 28L94 44Q92 64 98 84L112 102L94 116L78 104H50L34 116L16 102L30 84Q36 64 34 44L22 28Z', '#c98f5c').line('M46 34Q42 62 44 92M82 34Q86 62 84 92', light('#c98f5c', 0.5), 4).flat('M54 44Q64 38 74 44Q70 60 74 82Q64 88 54 82Q58 60 54 44Z', '#ffffff', 0.18),
  ITM_013: () => new Icon().shape('M52 18Q82 34 78 64Q72 92 46 106Q18 86 18 58Q22 30 52 18Z', '#7ec4c0').shape('M84 34Q112 48 110 74Q104 100 82 114Q58 100 56 74Q60 46 84 34Z', '#a9dcd2').line('M68 60Q84 72 100 60M66 82Q82 94 100 82', '#ffffff', 4).line('M34 40Q28 52 30 66', '#ffffff', 4),
  ITM_087: () => new Icon().shape('M50 12H78V30H50Z', '#a5713f').shape('M54 28H74V48Q104 60 104 86Q104 116 64 116T24 86Q24 60 54 48Z', '#d6efe2').flat('M29 80Q64 68 99 80Q102 112 64 112T29 80Z', '#7cc04f').shape('M64 104V84Q48 84 46 68Q62 66 64 80Q68 60 86 60Q86 80 66 84Z', '#4f9a45', 3).line('M36 70Q42 58 54 54', '#ffffff', 4.5).dot(84, 96, 4, '#fffbe8', 0.8).dot(44, 100, 3, '#fffbe8', 0.8),
  ITM_088: () => crystal(new Icon(), '#46a5b0').spark(100, 24, 12).spark(26, 96, 9),
};
for (const id in SEALS) ITEMS[id] = () => seal(SEALS[id]);
for (const kind in EMBLEMS) ITEMS['scroll.' + kind] = () => scroll(kind);

/** Răng nanh đeo dây; giáp ngực; bùa treo. Kiểu trang trí nói lên chất liệu. */
const fang = (color, deco) => deco(new Icon().line('M30 34Q64 4 98 34', INK, 9).line('M30 34Q64 4 98 34', '#c98f5c', 4.5)
  .shape('M38 34H92Q96 84 48 118Q62 82 38 34Z', color).flat('M46 38H58Q68 74 60 98Q64 70 46 38Z', '#ffffff', 0.4)).shape('M34 24H96V42H34Z', '#a5713f').dot(48, 33, 3.5, '#f4c84a').dot(65, 33, 3.5, '#f4c84a').dot(82, 33, 3.5, '#f4c84a');
const armor = (color, deco) => deco(new Icon().shape('M36 14L50 24Q64 32 78 24L92 14L114 36L100 56Q100 92 64 116Q28 92 28 56L14 36Z', color).flat('M36 20L24 36L36 54Q36 82 52 98Q42 70 46 28Z', '#ffffff', 0.3));
const charm = (color, deco) => deco(new Icon().line('M44 34Q64 -4 84 34', INK, 8).line('M44 34Q64 -4 84 34', '#d9574a', 4).disc(64, 72, 42, color).disc(64, 72, 31, light(color, 0.45), 3).line('M32 58Q38 44 52 38', '#ffffff', 4));

const GEAR = {
  GEA_001: () => fang('#c49a63', i => i.line('M54 56Q66 60 78 54M58 74Q66 78 76 70', dark('#c49a63', 0.35), 3)),
  GEA_002: () => armor('#a09a8c', i => i.line('M42 50L56 60L48 78M86 46L74 62L84 76M56 60H74', dark('#a09a8c', 0.4), 3.5)),
  GEA_003: () => charm('#c98246', i => i.shape('M64 50L70 65L86 66L74 76L78 92L64 83L50 92L54 76L42 66L58 65Z', '#e9a868', 3)),
  GEA_004: () => fang('#d3dbe4', i => i.spark(76, 58, 11, '#ffffff').spark(66, 82, 7, '#ffffff')),
  GEA_005: () => armor('#8fb4e6', i => i.shape('M64 38L80 56L64 92L48 56Z', '#d9c4f6', 3).line('M48 56H80M58 56L64 90L70 56', '#8a6ac0', 2.5).spark(98, 26, 10)),
  GEA_006: () => charm('#a58a4c', i => i.line('M64 52V92M50 60H78M50 60Q48 74 56 80M78 60Q80 74 72 80', '#6b4f22', 5)),
  GEA_007: () => fang('#eaf1f8', i => i.shape('M50 66Q44 56 54 52Q58 42 68 48Q80 44 80 56Q88 62 80 68Q66 74 50 66Z', '#b9d6ef', 3)),
  GEA_008: () => armor('#4f9cc4', i => i.line('M36 54Q46 42 56 54T76 54T94 52M38 74Q48 62 58 74T78 74T90 70', '#d9f0f8', 5)),
  GEA_009: () => charm('#7fae55', i => i.shape('M64 48Q86 58 80 86Q56 92 48 74Q48 56 64 48Z', '#4f8f45', 3).line('M54 88Q64 74 72 62', '#d8efb0', 3)),
  GEA_010: () => fang('#a9c3d6', i => i.line('M66 50V82M54 58L78 74M78 58L54 74', '#ffffff', 4)),
};

/** Quyển sách mở trên tờ lịch cuối tuần. */
const EVENTS = {
  weekend: () => new Icon().shape('M18 26Q18 18 26 18H102Q110 18 110 26V104Q110 112 102 112H26Q18 112 18 104Z', '#fbf1d8').shape('M18 26Q18 18 26 18H102Q110 18 110 26V44H18Z', '#d9574a').line('M42 10V28M86 10V28', INK, 9).line('M42 11V27M86 11V27', '#e6b84c', 4)
    .shape('M64 62Q46 50 26 56V98Q46 92 64 104Q82 92 102 98V56Q82 50 64 62Z', '#4b9a86').shape('M64 64Q48 54 32 59V92Q48 88 64 98Q80 88 96 92V59Q80 54 64 64Z', '#ffffff', 3).line('M64 66V96', INK, 3).line('M40 68L54 70M40 78L54 80M74 70L88 68M74 80L88 78', '#b5945a', 3.5).spark(100, 52, 12),
};

const files = {};
for (const id in EVENTS) files[`event.${id}.svg`] = EVENTS[id]();
const patterns = Object.fromEntries(read('GameData/GCD-1.0/dragons.json').data.map(row => [row.id, row.egg_pattern]));
const catalog = read('Client/data/catalog.json');
for (const species of catalog.species) files[`egg.${species.id}.svg`] = egg(species.colors, patterns[species.id]);
for (const item of catalog.items) if (item.category !== 'skill_scroll' && !ITEMS[item.id]) throw new Error(`Chưa vẽ ${item.id} ${item.name[0]}`);
for (const id in ITEMS) files[`item.${id}.svg`] = ITEMS[id]();
for (const gear of catalog.gear) {
  if (!GEAR[gear.id]) throw new Error(`Chưa vẽ ${gear.id} ${gear.name[0]}`);
  files[`gear.${gear.id}.svg`] = GEAR[gear.id]();
}

const write = process.argv.includes('--write');
const stale = [];
if (write) fs.mkdirSync(folder, { recursive: true });
for (const [name, icon] of Object.entries(files)) {
  const file = path.join(folder, name), text = String(icon);
  if (fs.existsSync(file) && fs.readFileSync(file, 'utf8') === text) continue;
  if (write) fs.writeFileSync(file, text);
  else stale.push(name);
}
if (stale.length) {
  console.error(`Hình chưa khớp: ${stale.join(', ')}. Chạy node Client/tools/generate-icons.mjs --write.`);
  process.exit(1);
}
console.log(`${Object.keys(files).length} hình: OK`);
