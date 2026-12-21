// Lifetime rules for Unity C# that a compile does not catch.
//
// 1. A subscription to an event that outlives the subscriber (any `static
//    event`, and the shared island state `State.Changed`) must be a named
//    method, and the same file must remove it with `-=`. A lambda cannot be
//    removed, so a closed window keeps receiving the event and touches
//    destroyed objects (MissingReferenceException, leaked RAM) after a fast
//    island ↔ world-map switch.
// 2. No `async void`: exceptions escape and nothing can cancel the call. Use
//    a Task polled from a coroutine (CommandBus) or a socket inbox drained on
//    the main thread (RealmSocket), owned by a component that disposes it.
// 3. No Handheld.Vibrate(): use Dravio.Core.Haptics (system haptic constants,
//    respects the Settings toggle).
//
// The repo has no UniTask; these rules stand in for destroyCancellationToken.
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join, relative, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const codeOnly = source => source.replace(/@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|\/\/[^\r\n]*|\/\*[\s\S]*?\*\//g,
  value => value.replace(/[^\r\n]/g, ' '));

function walk(dir, out = []) {
  for (const name of readdirSync(dir)) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) { if (name !== 'Tests') walk(path, out); }
    else if (name.endsWith('.cs')) out.push(path);
  }
  return out;
}

const lineOf = (code, index) => code.slice(0, index).split('\n').length;

export function check(files) {
  const problems = [];
  const codes = files.map(([path, source]) => [path, codeOnly(source)]);
  // Owner.Event for every static event, plus the shared island state.
  const longLived = new Set(['State.Changed']);
  const declaredIn = new Map();
  for (const [path, code] of codes)
    for (const m of code.matchAll(/\bstatic\s+event\s+[\w<>.,\s]+?\s(\w+)\s*;/g)) {
      const owner = [...code.slice(0, m.index).matchAll(/\b(?:class|struct)\s+(\w+)/g)].pop()?.[1];
      longLived.add(`${owner}.${m[1]}`);
      declaredIn.set(m[1], [...(declaredIn.get(m[1]) ?? []), path]);
    }
  for (const [path, code] of codes) {
    for (const m of code.matchAll(/([\w.]+)\s*\+=\s*([^;]+);/g)) {
      const target = m[1], handler = m[2].trim();
      const parts = target.split('.'), name = parts.pop();
      const qualified = parts.length ? `${parts.pop()}.${name}` : null;
      const matches = target.endsWith('State.Changed') || (qualified && longLived.has(qualified)) ||
        (!qualified && (declaredIn.get(name) ?? []).includes(path));
      if (!matches) continue;
      const line = lineOf(code, m.index);
      if (/=>|\bdelegate\b/.test(handler)) {
        problems.push(`${path}:${line}: ${target} += lambda; dùng hàm có tên và gỡ bằng -=`);
        continue;
      }
      const method = handler.split('.').pop();
      const removal = new RegExp(`\\b${name}\\s*-=\\s*[\\w.]*\\b${method}\\b`);
      if (!removal.test(code)) problems.push(`${path}:${line}: ${target} += ${handler} nhưng file không gỡ (-=)`);
    }
    for (const m of code.matchAll(/\basync\s+void\b/g))
      problems.push(`${path}:${lineOf(code, m.index)}: async void`);
    for (const m of code.matchAll(/\bHandheld\s*\.\s*Vibrate\s*\(/g))
      problems.push(`${path}:${lineOf(code, m.index)}: Handheld.Vibrate(); dùng Dravio.Core.Haptics`);
  }
  return problems;
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const root = join(dirname(fileURLToPath(import.meta.url)), '..', 'Assets', '_Project');
  const files = walk(root).map(p => [relative(join(root, '..', '..'), p), readFileSync(p, 'utf8')]);
  const problems = check(files);
  for (const p of problems) console.error(p);
  console.log(`${files.length} file C#, ${problems.length} lỗi vòng đời`);
  process.exit(problems.length ? 1 : 0);
}
