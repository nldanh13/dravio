// Chặn API Unity/.NET đã lỗi thời hoặc không tương thích với bản Unity đang khóa (toolchain.json, 6000.6).
// Từ Unity 6.5 nhiều API InstanceID là lỗi biên dịch (CS0619): một lời gọi lọt vào là cả dự án không
// biên dịch, Game view báo "No cameras rendering". CI không có license Unity nên chặn bằng mẫu tĩnh ở đây.
// Quét Client/Assets/_Project (kể cả Tests), bỏ chú thích; chuỗi giữ nguyên nhưng mẫu chỉ khớp mã.
// Chạy: node Client/tools/check-unity-api.mjs   (thoát mã 1 nếu có vi phạm)
import {readFileSync, readdirSync} from 'node:fs';
import {join, relative, resolve, dirname} from 'node:path';
import {fileURLToPath} from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../Assets/_Project');

export const RULES = [
  {re: /\bGetInstanceID\s*\(/, fix: 'GetEntityId() (kiểu EntityId), hoặc RuntimeHelpers.GetHashCode nếu chỉ cần rải giá trị'},
  {re: /\bInstanceIDToObject\s*\(/, fix: 'Resources.EntityIdToObject / EditorUtility.EntityIdToObject'},
  {re: /\bFindObjectsSortMode\b/, fix: 'FindObjectsByType<T>() không tham số sắp xếp'},
  {re: /\bFind(?:ObjectOfType|ObjectsOfType)\s*[<(]/, fix: 'FindAnyObjectByType / FindObjectsByType'},
  {re: /^\s*#\s*(?:el)?if\b.*\bDEVELOPMENT_BUILD\b/, fix: 'DEBUG hoặc define riêng của dự án (UAC0009)'},
  {re: /\bAssembly\s*\.\s*Load(?:From|File)\s*\(/, fix: 'UnityEngine.Assemblies.CurrentAssemblies.LoadFromPath (UAC0020)'},
  {re: /\bAppDomain\s*\.\s*CurrentDomain\s*\.\s*GetAssemblies\s*\(/, fix: 'CurrentAssemblies.GetLoadedAssemblies()'},
  {re: /\bBinaryFormatter\b/, fix: 'JsonUtility hoặc DataContract (UAC0023)'},
];

// Xóa chú thích và nội dung chuỗi, giữ số dòng.
export function stripCode(source) {
  return source.replace(/@"(?:""|[^"])*"|\$?"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\])*'|\/\/[^\r\n]*|\/\*[\s\S]*?\*\//g,
    m => m.replace(/[^\r\n]/g, ' '));
}

export function scan(source) {
  const issues = [];
  stripCode(source).split(/\r?\n/).forEach((line, i) => {
    for (const rule of RULES) if (rule.re.test(line)) issues.push({line: i + 1, fix: rule.fix, text: line.trim()});
  });
  return issues;
}

function* files(dir) {
  for (const e of readdirSync(dir, {withFileTypes: true})) {
    const p = join(dir, e.name);
    if (e.isDirectory()) yield* files(p);
    else if (e.name.endsWith('.cs')) yield p;
  }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  let count = 0, total = 0;
  for (const file of files(root)) {
    total++;
    for (const issue of scan(readFileSync(file, 'utf8'))) {
      count++;
      console.error(`${relative(root, file)}:${issue.line}: ${issue.text}\n  → dùng ${issue.fix}`);
    }
  }
  if (count) { console.error(`check-unity-api: ${count} lời gọi API lỗi thời`); process.exit(1); }
  console.log(`check-unity-api: ${total} tệp C#, không có API lỗi thời`);
}
