import assert from 'node:assert/strict';
import {existsSync, readFileSync, readdirSync} from 'node:fs';
import {dirname, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';

const toolsDir = dirname(fileURLToPath(import.meta.url));
const clientDir = resolve(toolsDir, '..');
const projectVersionPath = resolve(clientDir, 'ProjectSettings', 'ProjectVersion.txt');
assert.ok(existsSync(projectVersionPath), 'Client/ProjectSettings/ProjectVersion.txt is required');
const projectVersion = readFileSync(projectVersionPath, 'utf8').match(/^m_EditorVersion:\s*(\S+)/m)?.[1];
assert.ok(projectVersion?.startsWith('6000.'), `Unity 6 project version required, got ${projectVersion ?? 'missing'}`);

const sourceRoot = resolve(clientDir, 'Assets', '_Project');
const files = [];
const metas = [];
function walk(dir) {
  for (const entry of readdirSync(dir, {withFileTypes: true})) {
    const path = resolve(dir, entry.name);
    if (entry.isDirectory()) walk(path);
    else if (entry.isFile() && entry.name.endsWith('.cs')) files.push(path);
    else if (entry.isFile() && entry.name.endsWith('.meta')) metas.push(path);
  }
}
walk(sourceRoot);

const guids = new Map();
for (const path of metas) {
  const guid = readFileSync(path, 'utf8').match(/^guid:[ \t]*([a-f0-9]{32})[ \t]*\r?$/m)?.[1];
  assert.ok(guid, `Invalid Unity GUID: ${path}`);
  assert.ok(!guids.has(guid), `Duplicate Unity GUID: ${path} and ${guids.get(guid)}`);
  guids.set(guid, path);
}
const legacy = [];
for (const path of files) {
  const text = readFileSync(path, 'utf8');
  if (/\bFindObjects?OfType\s*</.test(text)) legacy.push(path);
}
assert.deepEqual(legacy, [], `legacy Unity object lookup remains: ${legacy.join(', ')}`);
console.log(JSON.stringify({status: 'PASS', unity: projectVersion, csharp_files: files.length, legacy_object_lookups: 0, validated_meta_files: metas.length}));
