// Chặn các lời gọi phụ thuộc văn hóa của máy người chơi trong mã Unity (không gồm test).
// Trên máy đặt tiếng Việt/Đức/Pháp, "1.5" đọc theo văn hóa máy thành 15 hoặc ném lỗi; trên máy
// tiếng Thổ Nhĩ Kỳ "island".ToUpper() thành "İSLAND". CulturePolicy.Apply() đặt Invariant lúc khởi động
// làm lưới an toàn, còn mã vẫn phải tường minh: truyền CultureInfo.InvariantCulture (hoặc NumberFormatInfo
// của Fmt/Locales khi hiển thị) và dùng ToUpperInvariant/ToLowerInvariant.
// Chạy: node Client/tools/check-culture.mjs   (thoát mã 1 nếu có vi phạm)
import {readFileSync, readdirSync, statSync} from 'node:fs';
import {join, relative, resolve, dirname} from 'node:path';
import {fileURLToPath} from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../Assets/_Project');

// Xóa chú thích, giữ nguyên chuỗi (định dạng số nằm trong chuỗi) và số dòng.
export function stripComments(source) {
  return source.replace(/@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|\/\/[^\r\n]*|\/\*[\s\S]*?\*\//g,
    m => m.startsWith('/') ? m.replace(/[^\r\n]/g, ' ') : m);
}

// Phần đối số của lời gọi bắt đầu ngay sau dấu "(" tại vị trí start.
function callArgs(code, start) {
  let depth = 0;
  for (let i = start; i < code.length; i++) {
    const ch = code[i];
    if (ch === '"') { i++; while (i < code.length && code[i] !== '"') { if (code[i] === '\\') i++; i++; } continue; }
    if ('([{'.includes(ch)) depth++;
    else if (')]}'.includes(ch)) { if (depth === 0) return code.slice(start, i); depth--; }
  }
  return code.slice(start);
}

const provider = /CultureInfo|NumberFormatInfo|DateTimeFormatInfo|\bnfi\b|IFormatProvider/;
const rules = [
  {re: /\.(ToUpper|ToLower)\(\s*\)/g, ok: () => false,
    why: m => `${m[1]}() dùng văn hóa máy; đổi sang ${m[1]}Invariant()`},
  {re: /\b(float|double|decimal|Single|Double|Decimal|DateTime|DateTimeOffset|TimeSpan)\.(Try)?Parse(Exact)?\(/g,
    ok: args => provider.test(args), why: m => `${m[0]}...) thiếu CultureInfo.InvariantCulture`},
  {re: /\bConvert\.To(Single|Double|Decimal|DateTime)\(/g, ok: args => provider.test(args),
    why: m => `${m[0]}...) thiếu CultureInfo.InvariantCulture`},
  // Định dạng có phần thập phân hoặc nhóm nghìn: "0.##", "#,0", "F2", "N0".
  {re: /\.ToString\(\s*"([^"]*[.,#][^"]*|[FfNnCcPpEe]\d+)"\s*\)/g, ok: () => false,
    why: m => `ToString("${m[1]}") dùng văn hóa máy; truyền CultureInfo.InvariantCulture hoặc dùng Fmt`},
];

export function findViolations(source) {
  const code = stripComments(source);
  const out = [];
  for (const rule of rules) {
    for (const m of code.matchAll(rule.re)) {
      const args = callArgs(code, m.index + m[0].length);
      if (rule.ok(args)) continue;
      out.push({line: code.slice(0, m.index).split('\n').length, message: rule.why(m)});
    }
  }
  return out.sort((a, b) => a.line - b.line);
}

function* sources(dir) {
  for (const name of readdirSync(dir)) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) { if (name !== 'Tests') yield* sources(path); }
    else if (name.endsWith('.cs')) yield path;
  }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const errors = [];
  let files = 0;
  for (const file of sources(root)) {
    files++;
    for (const v of findViolations(readFileSync(file, 'utf8')))
      errors.push(`${relative(root, file)}:${v.line}: ${v.message}`);
  }
  if (errors.length) {
    console.error(errors.join('\n'));
    console.error(`check-culture: ${errors.length} lời gọi phụ thuộc văn hóa máy`);
    process.exit(1);
  }
  console.log(`check-culture: ${files} tệp C#, không có lời gọi phụ thuộc văn hóa máy`);
}
