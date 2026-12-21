// Runtime hygiene rules (risk batch 6), checked on source without Unity:
// 1. Never read or assign Renderer.material/.materials. The getter silently
//    clones a Material that is only freed with the scene; use sharedMaterial
//    plus MaterialPropertyBlock (WorldKit) or an owned material you Destroy.
// 2. Resources/ stays small and closed (Client/tools/resources-budget.json):
//    Unity loads its whole index at startup, slowing a cold start on Android.
import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs';
import { dirname, join, relative, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../..');

// Blank out strings and comments, keep line breaks for line numbers.
export function codeOnly(source) {
  return source.replace(/@"(?:""|[^"])*"|\$?"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|\/\/[^\r\n]*|\/\*[\s\S]*?\*\//g,
    value => value.replace(/[^\r\n]/g, ' '));
}

export function materialUses(source) {
  const code = codeOnly(source), hits = [];
  for (const m of code.matchAll(/\.\s*materials?\b/g))
    hits.push(code.slice(0, m.index).split('\n').length);
  return hits;
}

function walk(dir, visit) {
  for (const entry of readdirSync(dir)) {
    const path = join(dir, entry);
    if (statSync(path).isDirectory()) walk(path, visit);
    else visit(path);
  }
}

export function resourcesProblems(budget, base = root) {
  const problems = [];
  const folder = join(base, budget.folder);
  walk(join(base, 'Client/Assets'), path => {
    const rel = relative(base, path);
    if (/(^|\/)Resources\//.test(rel) && !rel.startsWith(budget.folder + '/'))
      problems.push(`${rel}: only ${budget.folder} may be a Resources folder; use Addressables`);
  });
  if (!existsSync(folder)) return problems;
  for (const entry of readdirSync(folder)) {
    const name = entry.replace(/\.meta$/, '');
    if (!budget.allowed.includes(name)) problems.push(`${budget.folder}/${entry}: not in resources-budget.json; use Addressables`);
  }
  let bytes = 0, files = 0;
  walk(folder, path => {
    if (path.endsWith('.meta')) return;
    bytes += statSync(path).size;
    files++;
  });
  if (bytes > budget.maxBytes) problems.push(`Resources/ is ${bytes} bytes > budget ${budget.maxBytes}`);
  if (files > budget.maxFiles) problems.push(`Resources/ has ${files} files > budget ${budget.maxFiles}`);
  return problems;
}

export function checkAll() {
  const problems = [];
  walk(join(root, 'Client/Assets/_Project'), path => {
    if (!path.endsWith('.cs')) return;
    for (const line of materialUses(readFileSync(path, 'utf8')))
      problems.push(`${relative(root, path)}:${line}: .material/.materials clones a Material; use sharedMaterial + MaterialPropertyBlock`);
  });
  const budget = JSON.parse(readFileSync(join(root, 'Client/tools/resources-budget.json'), 'utf8'));
  problems.push(...resourcesProblems(budget));
  return problems;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const problems = checkAll();
  if (problems.length) {
    console.error('Runtime hygiene violated:\n' + problems.map(p => '  - ' + p).join('\n'));
    process.exit(1);
  }
  console.log('Runtime hygiene OK (no .material, Resources/ within budget)');
}
