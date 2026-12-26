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
  explore: ['#3b91a2', icon => icon.disc(64, 64, 24, '#d6eef2', 3.5).shape('M64 44L71 64H57Z', '#d9574a', 2.5).shape('M64 84L57 64H71Z', '#ffffff', 2.5)],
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

/** Ngọc tròn nạm vàng, dấu bên trong nói chỉ số. */
const gem = (color, mark) => new Icon().shape('M40 14H88L116 48L64 118L12 48Z', color).flat('M40 14H88L80 34H48Z', '#ffffff', 0.45).line('M12 48L48 34H80L116 48M48 34L40 14M80 34L88 14', dark(color, 0.3), 2.5).shape(mark, '#fdf3d8', 3).spark(98, 22, 10);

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
  ITM_014: () => gem('#d9574a', 'M50 84L60 52L64 44L68 52L78 84L64 74Z'),
  ITM_015: () => gem('#4f86b8', 'M64 44L80 50V64Q78 78 64 86Q50 78 48 64V50Z'),
  ITM_016: () => gem('#5fae58', 'M64 84Q44 70 46 58Q50 46 64 56Q78 46 82 58Q84 70 64 84Z'),
  ITM_017: () => new Icon().shape('M22 20H94Q106 20 106 32V108H34Q22 108 22 96Z', '#4b7fc0').line('M36 36H92M36 52H92M36 68H92M36 84H92M44 30V98M60 30V98M76 30V98M92 30V98', '#7fa9da', 1.5)
    .line('M50 40Q78 46 84 40Q82 72 54 90Q64 64 50 40Z', '#ffffff', 4).line('M40 96L52 88M88 34L96 28', '#ffffff', 3).shape('M20 14H40V32H20Z', '#e6b84c', 4),
  ITM_018: () => new Icon().shape('M24 74Q64 58 104 74L96 104Q64 122 32 104Z', '#a5713f').flat('M30 74Q64 40 98 74Q64 88 30 74Z', '#cbb4f2').shape('M46 62L54 44L62 62L54 72Z', '#d9c4f6', 3).shape('M66 60L76 34L86 58L76 72Z', '#b58be0', 3).spark(36, 36, 9, '#d9c4f6').spark(98, 28, 11).spark(60, 20, 7, '#ffffff').line('M36 92Q64 104 92 92', light('#a5713f', 0.4), 3.5),
  ITM_019: () => new Icon().shape('M14 82L86 40L114 56L42 100Z', '#9aa6ae').shape('M14 82L42 100V116L14 98Z', '#7c878f').shape('M42 100L114 56V72L42 116Z', '#8d989f').flat('M24 82L84 47L92 51L32 87Z', '#ffffff', 0.4).line('M58 82L82 68M72 82L90 72', dark('#9aa6ae', 0.3), 3).shape('M40 22L62 8L100 34L92 44Z', '#d3dbe4', 4).spark(100, 20, 9),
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

/** Trang bị bậc cao: chất liệu cho màu và dấu ở giữa, số sao dưới đáy là bậc. */
const MATERIALS = {
  Wooden: ['#c49a63', i => i.line('M52 56Q64 60 76 54M54 70Q64 74 74 68', dark('#c49a63', 0.35), 3)],
  Stone: ['#a09a8c', i => i.line('M52 48L62 58L54 72M76 50L68 62L76 74', dark('#a09a8c', 0.4), 3.5)],
  Bronze: ['#c98246', i => i.shape('M64 48L69 60L82 61L72 69L75 82L64 75L53 82L56 69L46 61L59 60Z', '#e9a868', 3)],
  Silver: ['#d3dbe4', i => i.spark(68, 56, 11, '#ffffff').spark(58, 74, 7, '#ffffff')],
  Crystal: ['#8fb4e6', i => i.shape('M64 44L77 60L64 86L51 60Z', '#d9c4f6', 3).line('M51 60H77', '#8a6ac0', 2.5)],
  Ancient: ['#a58a4c', i => i.line('M64 48V82M52 55H76M52 55Q50 68 57 74M76 55Q78 68 71 74', '#6b4f22', 4.5)],
  Cloud: ['#eaf1f8', i => i.shape('M50 70Q44 60 54 56Q58 46 68 52Q80 48 80 60Q86 66 78 72Q64 77 50 70Z', '#b9d6ef', 3)],
  Wave: ['#4f9cc4', i => i.line('M46 58Q54 48 62 58T80 58M46 74Q54 64 62 74T80 74', '#d9f0f8', 4.5)],
  Leaf: ['#7fae55', i => i.shape('M64 46Q82 56 77 80Q57 84 50 69Q50 54 64 46Z', '#4f8f45', 3).line('M56 80Q64 68 70 58', '#d8efb0', 3)],
  Mist: ['#a9c3d6', i => i.line('M64 48V80M52 56L76 72M76 56L52 72', '#ffffff', 4)],
  Elder: ['#c99a35', i => i.shape('M64 46Q80 54 78 68Q76 82 64 84Q52 82 50 68Q48 54 64 46Z', '#8a3b2e', 3).spark(64, 66, 13)],
  Mythic: ['#c4453d', i => i.shape('M64 42Q78 58 75 70Q72 84 62 84Q50 80 52 66Q60 66 60 58Q60 50 64 42Z', '#ffd36a', 3)],
  Primordial: ['#7a5fc4', i => i.line('M64 46A20 20 0 0 1 84 66', '#ff8f7a', 6).line('M84 66A20 20 0 0 1 64 86', '#ffe07a', 6).line('M64 86A20 20 0 0 1 44 66', '#8fe0a0', 6).line('M44 66A20 20 0 0 1 64 46', '#8fd0ff', 6).spark(64, 66, 11, '#ffffff')],
};
const PIECES = { attack: fang, defense: armor, support: charm };
const TIERS = { Uncommon: 2, Rare: 3, Epic: 4, Legendary: 5, Mythic: 6, Primordial: 7 };
const STAR = 'M0 -9L2.6 -3.2L9 -2.6L4.2 1.6L5.6 8L0 4.6L-5.6 8L-4.2 1.6L-9 -2.6L-2.6 -3.2Z';
function forged(gear) {
  const [color, mark] = MATERIALS[gear.name[1].split(' ')[0]], stars = TIERS[gear.rarity];
  // Răng nanh thon và lệch phải nên dấu nhỏ hơn và dời theo.
  const place = gear.slot === 'attack' ? i => mark(i.add('<g transform="translate(18 6) scale(0.8)">')).add('</g>') : mark;
  const icon = PIECES[gear.slot](color, place), gap = Math.min(18, 92 / stars);
  for (let i = 0; i < stars; i++) icon.add(`<path transform="translate(${(64 + (i - (stars - 1) / 2) * gap).toFixed(1)} 115)" d="${STAR}" fill="#ffd34f" stroke="${INK}" stroke-width="2.5" stroke-linejoin="round" paint-order="stroke"/>`);
  return icon;
}

/** Quyển sách mở trên tờ lịch cuối tuần. */
const EVENTS = {
  weekend: () => new Icon().shape('M18 26Q18 18 26 18H102Q110 18 110 26V104Q110 112 102 112H26Q18 112 18 104Z', '#fbf1d8').shape('M18 26Q18 18 26 18H102Q110 18 110 26V44H18Z', '#d9574a').line('M42 10V28M86 10V28', INK, 9).line('M42 11V27M86 11V27', '#e6b84c', 4)
    .shape('M64 62Q46 50 26 56V98Q46 92 64 104Q82 92 102 98V56Q82 50 64 62Z', '#4b9a86').shape('M64 64Q48 54 32 59V92Q48 88 64 98Q80 88 96 92V59Q80 54 64 64Z', '#ffffff', 3).line('M64 66V96', INK, 3).line('M40 68L54 70M40 78L54 80M74 70L88 68M74 80L88 78', '#b5945a', 3.5).spark(100, 52, 12),
};

/** Huy hiệu sự kiện: vòng vàng quanh mặt màu, dấu ở giữa. */
const medal = (color, rim = '#e6b84c') => new Icon().disc(64, 64, 56, rim).disc(64, 64, 45, color, 3).add('<path d="M31 46Q42 27 64 27" fill="none" stroke="#ffffff" stroke-width="5" stroke-linecap="round" opacity="0.5"/>');
const lantern = (i, x, y) => i.line(`M${x} ${y - 24}V${y + 26}`, INK, 3).shape(`M${x - 15} ${y}Q${x - 15} ${y - 16} ${x} ${y - 16}Q${x + 15} ${y - 16} ${x + 15} ${y}Q${x + 15} ${y + 16} ${x} ${y + 16}Q${x - 15} ${y + 16} ${x - 15} ${y}Z`, '#e0503c', 3).line(`M${x - 6} ${y - 14}Q${x - 10} ${y} ${x - 6} ${y + 14}M${x + 6} ${y - 14}Q${x + 10} ${y} ${x + 6} ${y + 14}`, '#ffd36a', 2.5);
const COSMETICS = {
  brick: () => medal('#8fb9c9').shape('M34 68H62V86H34Z', '#d9764a', 3.5).shape('M66 68H94V86H66Z', '#c8623a', 3.5).shape('M50 46H78V64H50Z', '#e58a5a', 3.5),
  builder: () => medal('#5f8f6a').add('<g transform="rotate(38 64 64)">').shape('M59 48H69V96H59Z', '#c08a4e', 3.5).shape('M42 32H82Q90 32 90 42V50H42Z', '#b9c4cc', 3.5).add('</g>').spark(92, 88, 11, '#ffe89a'),
  warm: () => medal('#e79a6b').shape('M64 90Q34 70 34 53Q34 38 48 38Q58 38 64 49Q70 38 80 38Q94 38 94 53Q94 70 64 90Z', '#d9483f', 3.5).flat('M44 50Q46 44 52 44', '#ffffff', 0.6).spark(64, 63, 11, '#ffe89a'),
  nest: () => medal('#8fc2a0').shape('M64 34Q80 48 80 63Q80 78 64 78Q48 78 48 63Q48 48 64 34Z', '#fbf1d8', 3.5).dot(58, 58, 4, '#e0a04a').dot(70, 66, 5, '#e0a04a').shape('M32 68Q64 86 96 68Q94 96 64 96Q34 96 32 68Z', '#a8733c', 3.5).line('M42 80L56 90M58 82L74 92M74 82L86 88', '#e0b070', 3),
  family: () => medal('#fbf1d8', '#8a6bd1'),
  knower: () => medal('#6d5fb0').shape('M64 48Q50 40 34 44V82Q50 78 64 87Q78 78 94 82V44Q78 40 64 48Z', '#fffdf2', 3.5).line('M64 49V85', INK, 3).shape('M49 54L60 60L55 72L43 66Z', '#5fae7c', 2.5).spark(79, 63, 11, '#e6a02c'),
  guest: () => medal('#d98aa0').add('<g transform="rotate(-14 64 64)">').shape('M34 48H94V58Q87 64 94 70V80H34V70Q41 64 34 58Z', '#fff3cf', 3.5).line('M76 52V76', '#b5945a', 3).spark(56, 64, 12, '#e0503c').add('</g>'),
  stall: () => medal('#7fb3d3').shape('M42 60H86V90H42Z', '#c08a4e', 3.5).shape('M34 60L42 38H86L94 60Q88 68 79 61Q71 68 64 61Q57 68 49 61Q40 68 34 60Z', '#fff3cf', 3.5).flat('M44 40H54L49 60Q43 65 37 59ZM68 40H78L79 60Q72 65 65 60Z', '#e0503c').shape('M54 74H74V90H54Z', '#7a4e26', 3),
  'festival.1': () => medal('#a8d08a').line('M36 90Q56 80 66 62Q76 46 92 40', '#7a4e26', 7).add([[52, 60], [80, 66], [72, 38]].map(([x, y]) => [0, 72, 144, 216, 288].map(a => `<ellipse cx="${x}" cy="${y - 8}" rx="6" ry="8" transform="rotate(${a} ${x} ${y})" fill="#f58fb0" stroke="${INK}" stroke-width="1.5"/>`).join('') + `<circle cx="${x}" cy="${y}" r="4" fill="#ffd34f"/>`).join('')),
  'festival.2': () => medal('#4fa9c9').line('M50 92V66M50 78L36 64V52M50 74L62 60V44M50 66V48', '#ef6f5a', 9).disc(82, 68, 13, '#fffdf2', 3).dot(78, 63, 4, '#ffffff').dot(76, 42, 4, '#d8f2f6').dot(88, 48, 3, '#d8f2f6'),
  'festival.3': () => lantern(medal('#33406e').dot(48, 50, 17, '#ffe89a').dot(56, 46, 15, '#465488'), 76, 66),
  'festival.4': () => medal('#22345e').flat('M26 62Q44 36 62 52Q82 68 102 46V60Q82 84 62 68Q44 54 28 78Z', '#6fe0b0', 0.9).flat('M30 76Q48 58 64 72Q84 86 98 70V78Q82 96 64 84Q48 74 34 88Z', '#a58cf0', 0.85).spark(48, 40, 8, '#ffffff').spark(84, 40, 6, '#ffffff'),
};
/** Dấu của sáu ngày lễ, trong ô 128; huy hiệu thu nhỏ dấu này vào giữa mặt. */
const FEASTS = {
  new_year: ['#33406e', i => i.add(Array.from({ length: 12 }, (_, k) => `<path d="M64 ${k % 2 ? 34 : 24}V${k % 2 ? 48 : 46}" transform="rotate(${30 * k} 64 64)" stroke="${INK}" stroke-width="13" stroke-linecap="round"/><path d="M64 ${k % 2 ? 34 : 24}V${k % 2 ? 48 : 46}" transform="rotate(${30 * k} 64 64)" stroke="${['#ff8a6b', '#ffe07a', '#8fe0c8'][k % 3]}" stroke-width="7" stroke-linecap="round"/>`).join('')).spark(64, 64, 17, '#fff6c8')],
  tet: ['#5fa37a', i => i.shape('M30 18H98V110H30Z', '#d9402f').shape('M30 18H98Q92 44 64 46Q36 44 30 18Z', '#b52d22', 4).add([0, 72, 144, 216, 288].map(a => `<ellipse cx="64" cy="60" rx="9.5" ry="13" transform="rotate(${a} 64 74)" fill="#ffd34f" stroke="${INK}" stroke-width="3"/>`).join('')).dot(64, 74, 6, '#c9621a')],
  valentine: ['#f0a3bd', i => i.shape('M50 92Q18 68 18 48Q18 32 33 32Q44 32 50 44Q56 32 67 32Q82 32 82 48Q82 68 50 92Z', '#e0506f').shape('M84 104Q62 88 62 74Q62 62 73 62Q80 62 84 70Q88 62 95 62Q106 62 106 74Q106 88 84 104Z', '#ff9cb0', 4)],
  mid_autumn: ['#2f4f7a', i => i.line('M64 6V26M64 100V122', INK, 6).shape('M64 18L76 50L110 50L83 70L93 104L64 84L35 104L45 70L18 50L52 50Z', '#e8503c').shape('M64 42L70 58H87L74 68L79 85L64 75L49 85L54 68L41 58H58Z', '#ffe07a', 3)],
  halloween: ['#5a4a86', i => i.shape('M58 34Q56 18 72 16L74 26Q68 28 70 36Z', '#6f9a4a', 4).shape('M64 36Q104 26 108 68Q108 106 80 108Q64 112 48 108Q20 106 20 68Q24 26 64 36Z', '#f08a2e').line('M50 38Q38 70 50 106M78 38Q90 70 78 106', '#c9621a', 4).flat('M36 62L54 66L42 76ZM92 62L74 66L86 76ZM38 86Q64 102 90 86Q86 100 64 100Q42 100 38 86Z', '#4a2a12')],
  christmas: ['#3f7d5a', i => i.shape('M56 96H72V116H56Z', '#8a6240').shape('M64 12L88 44H78L98 70H86L106 98H22L42 70H30L50 44H40Z', '#4f9a5c').dot(56, 56, 5, '#ffd34f').dot(76, 64, 5, '#e8503c').dot(50, 84, 5, '#e8503c').dot(70, 86, 5, '#ffd34f').dot(88, 90, 4, '#8fd0ff').add(`<path transform="translate(64 14) scale(1.5)" d="${STAR}" fill="#ffd34f" stroke="${INK}" stroke-width="2.5" stroke-linejoin="round"/>`)],
};
for (const [id, [color, draw]] of Object.entries(FEASTS)) COSMETICS['holiday.' + id] = () => draw(medal(color).add('<g transform="translate(23 23) scale(0.64)">')).add('</g>');
Object.assign(COSMETICS, {
  return: () => medal('#8fcfd6').shape('M28 78Q46 62 64 64Q88 62 100 78Q92 92 64 92Q36 92 28 78Z', '#f3dca6', 3.5).line('M66 68Q70 52 62 40', '#8a6240', 6).shape('M62 42Q46 28 36 42Q48 40 62 42Q58 28 74 26Q70 34 62 42Q78 34 88 46Q74 42 62 42Z', '#5fa35c', 3).line('M40 84Q48 80 56 84', '#d0b070', 3),
  old_friend: () => medal('#c9a0d8').shape('M34 62Q34 42 50 42Q58 42 64 50Q70 42 78 42Q94 42 94 62Q94 78 64 92Q34 78 34 62Z', '#fff3cf', 3.5).line('M48 62Q56 74 64 66Q72 74 80 62', '#c98a4a', 4).dot(50, 56, 3.5, INK).dot(78, 56, 3.5, INK),
});
const petals = (n, color, heart) => i => i.add(Array.from({ length: n }, (_, k) => `<ellipse cx="64" cy="38" rx="17" ry="24" transform="rotate(${360 / n * k} 64 64)" fill="${color}" stroke="${INK}" stroke-width="4"/>`).join('')).disc(64, 64, 12, heart, 3);
const shell = i => i.shape('M64 104L20 62Q22 24 64 22Q106 24 108 62Z', '#f7a58c').line('M64 98V34M58 96L38 40M70 96L90 40M52 90L26 58M76 90L102 58', '#c9614a', 4);
/** Dấu của mười ba mùa, theo đúng thứ tự trong năm. */
const SEASONS = [
  petals(5, '#f7c948', '#d9574a'),
  petals(5, '#f8b4cb', '#e0708f'),
  i => i.shape('M64 14Q98 56 98 80Q98 112 64 112Q30 112 30 80Q30 56 64 14Z', '#5aa9d6').flat('M46 78Q46 96 60 100Q42 100 40 80Z', '#ffffff', 0.7),
  shell,
  i => i.line('M18 50H78Q94 50 94 36Q94 24 82 24Q72 24 72 34M18 70H98Q112 70 112 84Q112 98 98 98Q88 98 88 88M18 90H62', INK, 14).line('M18 50H78Q94 50 94 36Q94 24 82 24Q72 24 72 34M18 70H98Q112 70 112 84Q112 98 98 98Q88 98 88 88M18 90H62', '#8fdcd0', 7),
  i => i.disc(64, 64, 25, '#ffb93a').add(Array.from({ length: 8 }, (_, k) => `<path d="M58 28L64 10L70 28Z" transform="rotate(${45 * k} 64 64)" fill="#ff8a4a" stroke="${INK}" stroke-width="3.5" stroke-linejoin="round"/>`).join('')),
  i => i.dot(64, 88, 26, '#ffe86a', 0.45).shape('M52 66Q24 40 26 26Q48 24 62 58Z', '#dff2e4', 3.5).shape('M76 66Q104 40 102 26Q80 24 66 58Z', '#dff2e4', 3.5).shape('M64 44Q78 48 78 74Q78 104 64 106Q50 104 50 74Q50 48 64 44Z', '#5a6b52').flat('M53 80H75Q74 100 64 102Q54 100 53 80Z', '#ffe23a'),
  i => i.line('M64 114V40', INK, 9).line('M64 113V40', '#c9942e', 4).add([[64, 26, 0], [48, 44, -28], [80, 44, 28], [48, 66, -28], [80, 66, 28], [48, 88, -28], [80, 88, 28]].map(([x, y, a]) => `<ellipse cx="${x}" cy="${y}" rx="9" ry="15" transform="rotate(${a} ${x} ${y})" fill="#f2c04a" stroke="${INK}" stroke-width="3.5"/>`).join('')),
  i => i.shape('M78 14A50 50 0 1 0 110 86A44 44 0 0 1 78 14Z', '#ffe08a').spark(92, 46, 12, '#ffffff'),
  i => i.line('M64 116V80', INK, 7).shape('M64 12L74 34L90 28L86 48L112 48L98 64L106 74L82 78L86 92L64 84L42 92L46 78L22 74L30 64L16 48L42 48L38 28L54 34Z', '#e0692e').line('M64 80V36M64 72L44 58M64 72L84 58', '#a8431c', 3.5),
  i => i.shape('M8 104L46 34L66 68L82 46L120 104Z', '#8a9bb4').flat('M46 34L56 52L46 58L36 52Z', '#ffffff').add('<path d="M12 90Q32 78 50 90T88 90T118 88" fill="none" stroke="#eef3f7" stroke-width="10" stroke-linecap="round" opacity="0.95"/>'),
  i => i.shape('M14 82Q34 16 56 40Q78 66 114 20V62Q78 108 56 80Q36 56 14 108Z', '#5fd6aa').flat('M22 82Q38 34 56 54Q78 82 108 42V54Q78 94 56 68Q38 48 22 92Z', '#b49cf5', 0.8),
  i => i.line('M64 14V114M21 39L107 89M107 39L21 89M50 22L64 34L78 22M50 106L64 94L78 106M22 56L40 50L36 32M106 72L88 78L92 96M106 56L88 50L92 32M22 72L40 78L36 96', INK, 13).line('M64 14V114M21 39L107 89M107 39L21 89M50 22L64 34L78 22M50 106L64 94L78 106M22 56L40 50L36 32M106 72L88 78L92 96M106 56L88 50L92 32M22 72L40 78L36 96', '#d6f1fb', 6),
];

/** Trang phục thủ lĩnh: lớp vẽ chồng khớp lên hai ảnh portrait.leader, khung 400 x 503. Lớp trên thân được cắt theo vòng tròn của ảnh. */
const LINE = `stroke="${INK}" stroke-width="4" stroke-linejoin="round" stroke-linecap="round"`;
const outfit = (tones, body, clipped = true) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 400 503" width="400" height="503">\n<defs><clipPath id="c"><circle cx="198" cy="251" r="190"/></clipPath>${tones.map(([from, to], i) => `<linearGradient id="t${i}" x1="0.2" y1="0" x2="0.8" y2="1"><stop offset="0" stop-color="${from}"/><stop offset="1" stop-color="${to}"/></linearGradient>`).join('')}</defs>\n<g${clipped ? ' clip-path="url(#c)"' : ''}>${body}</g>\n</svg>\n`;
const blossom = (x, y, scale) => `<g transform="translate(${x} ${y}) scale(${scale})">${[0, 72, 144, 216, 288].map(a => `<ellipse cx="0" cy="-9" rx="6.5" ry="9" transform="rotate(${a})" fill="#ffd34f" stroke="${INK}" stroke-width="1.7"/>`).join('')}<circle r="4" fill="#c9621a"/></g>`;
const scarf = (from, to, stripe, extra = '') => outfit([[from, to]], `<path d="M232 366Q262 372 262 400L268 466H222L220 392Z" fill="url(#t0)" ${LINE}/><path d="M222 418H264M223 437H266" stroke="${stripe}" stroke-width="8"/><path d="M136 324Q198 368 260 324Q282 344 270 372Q198 412 126 372Q114 344 136 324Z" fill="url(#t0)" ${LINE}/><path d="M150 341L142 378M176 353L172 389M222 353L226 389M246 341L254 378" stroke="${stripe}" stroke-width="8" stroke-linecap="round"/>${extra}`);
const OUTFITS = {
  'holiday.christmas': outfit([['#e8574a', '#b52d27'], ['#ffffff', '#e6e0d4']], `<path d="M62 200Q62 74 176 56Q292 38 352 128Q376 166 366 200Q352 190 338 150Q340 194 332 210Q200 164 62 200Z" fill="url(#t0)" ${LINE}/><path d="M250 82Q312 92 338 150" fill="none" stroke="#a82a22" stroke-width="6" stroke-linecap="round"/><path d="M36 222Q82 166 198 161Q314 166 360 222" fill="none" stroke="${INK}" stroke-width="68" stroke-linecap="round"/><path d="M36 222Q82 166 198 161Q314 166 360 222" fill="none" stroke="#efeae0" stroke-width="60" stroke-linecap="round"/><path d="M40 210Q84 156 198 151Q312 156 356 210" fill="none" stroke="#ffffff" stroke-width="26" stroke-linecap="round"/><circle cx="364" cy="166" r="27" fill="url(#t1)" ${LINE}/>`, false),
  'holiday.tet': outfit([['#e8503f', '#c02a24']], `<path d="M150 340Q198 374 246 340Q292 348 312 420L322 466H74L84 420Q104 348 150 340Z" fill="url(#t0)" ${LINE}/><path d="M160 328Q198 352 236 328L240 352Q198 378 156 352Z" fill="#c22d25" ${LINE}/><path d="M198 366Q236 380 262 424" fill="none" stroke="#ffd34f" stroke-width="5" stroke-linecap="round"/>${[[204, 370], [230, 384], [250, 404]].map(([x, y]) => `<circle cx="${x}" cy="${y}" r="5" fill="#ffd34f" stroke="${INK}" stroke-width="2"/>`).join('')}${blossom(132, 394, 1.1)}${blossom(170, 420, 0.9)}${blossom(280, 414, 0.8)}`),
  'holiday.halloween': outfit([['#6b579f', '#3f3169'], ['#8a74c4', '#5a4690']], `<path d="M150 342Q96 352 70 420L56 470H340L326 420Q300 352 246 342Z" fill="url(#t0)" ${LINE}/><path d="M198 376Q150 368 122 312Q118 360 146 390Q172 406 198 404Q224 406 250 390Q278 360 274 312Q246 368 198 376Z" fill="url(#t1)" ${LINE}/><circle cx="198" cy="392" r="16" fill="#f0a13a" ${LINE}/><path d="M190 389h5M201 389h5M189 397q9 7 18 0" stroke="#4a2a12" stroke-width="3" fill="none" stroke-linecap="round"/><path d="M104 402l6 12 12 2-9 8 3 12-12-6-11 6 2-12-9-8 12-2ZM290 402l5 10 10 2-8 7 2 10-9-5-10 5 2-10-8-7 11-2Z" fill="#ffd34f"/>`),
  'season.1': scarf('#f07a6a', '#cf4636', '#ffe9a8', blossom(244, 372, 1.5)),
  'season.12': scarf('#5f8fd0', '#3a5f9e', '#d6f1fb'),
};

/** Dấu nhỏ trên đầu rồng và trên nóc Học viện: đĩa kem viền màu, một hình to ở giữa. */
const sign = edge => { const icon = new Icon(); return icon.add(`<circle cx="64" cy="64" r="56" fill="#fff8e7" stroke="${edge}" stroke-width="9"/>`); };
const SIGNS = {
  hungry: () => sign('#d97a1e').disc(62, 73, 28, '#f09a34').flat('M88 50a13 13 0 0 0 2 20a13 13 0 0 0 14 14L116 60Z', '#fff8e7').shape('M62 45Q64 24 88 25Q86 45 62 45Z', '#6fae4a').dot(51, 64, 5, '#fff3d0', 0.8),
  tired: () => sign('#5b6fb8').line('M34 46H62L34 84H62', '#4a5ca6', 10).line('M72 34H92L72 60H92', '#7f90d0', 8),
  sick: () => sign('#c9473d').shape('M64 98C24 72 28 36 48 36C57 36 62 42 64 48C66 42 71 36 80 36C100 36 104 72 64 98Z', '#e5645a').line('M64 54V78M52 66H76', '#fffbe8', 8),
  evolved: () => sign('#a5681b').spark(64, 64, 40, '#f2b12e').spark(94, 38, 13).spark(35, 92, 11),
  research: () => sign('#3f8c86').shape('M64 48Q46 34 26 40V86Q46 81 64 94Q82 81 102 86V40Q82 34 64 48Z', '#8fd0c4').line('M64 50V92', '#2f6f6a', 6).line('M37 54Q46 52 54 58M37 69Q46 67 54 73M91 54Q82 52 74 58M91 69Q82 67 74 73', '#fffbe8', 6),
};

const files = {};
for (const id in SIGNS) files[`sign.${id}.svg`] = SIGNS[id]();
for (const id in OUTFITS) files[`outfit.${id}.svg`] = OUTFITS[id];
for (const id in COSMETICS) files[`cosmetic.${id}.svg`] = COSMETICS[id]();
for (const id in FEASTS) files[`holiday.${id}.svg`] = FEASTS[id][1](new Icon());
SEASONS.forEach((draw, i) => { files[`season.${i + 1}.svg`] = draw(new Icon()); });
for (const id in EVENTS) files[`event.${id}.svg`] = EVENTS[id]();
const patterns = Object.fromEntries(read('GameData/GCD-1.0/dragons.json').data.map(row => [row.id, row.egg_pattern]));
const catalog = read('Client/data/catalog.json');
for (const species of catalog.species) files[`egg.${species.id}.svg`] = egg(species.colors, patterns[species.id]);
for (const item of catalog.items) if (item.category !== 'skill_scroll' && !ITEMS[item.id]) throw new Error(`Chưa vẽ ${item.id} ${item.name[0]}`);
for (const id in ITEMS) files[`item.${id}.svg`] = ITEMS[id]();
for (const gear of catalog.gear) {
  if (!GEAR[gear.id] && !gear.lines) throw new Error(`Chưa vẽ ${gear.id} ${gear.name[0]}`);
  files[`gear.${gear.id}.svg`] = gear.lines ? forged(gear) : GEAR[gear.id]();
}

const write = process.argv.includes('--write');
const stale = [];
if (write) fs.mkdirSync(folder, { recursive: true });
for (const [name, icon] of Object.entries(files)) {
  const file = path.join(folder, name), text = String(icon);
  // Git với core.autocrlf=true có thể đổi LF thành CRLF khi lấy hình về Windows.
  if (fs.existsSync(file) && fs.readFileSync(file, 'utf8').replaceAll('\r\n', '\n') === text) continue;
  if (write) fs.writeFileSync(file, text);
  else stale.push(name);
}
if (stale.length) {
  console.error(`Hình chưa khớp: ${stale.join(', ')}. Chạy node Client/tools/generate-icons.mjs --write.`);
  process.exit(1);
}
console.log(`${Object.keys(files).length} hình: OK`);
