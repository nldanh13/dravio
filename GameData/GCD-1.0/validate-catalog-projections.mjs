import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { loadCatalog } from '../resolve-implementation.mjs';

const exporter = fileURLToPath(new URL('../project-species-skills.mjs', import.meta.url));
function project(pack) {
  return JSON.parse(execFileSync(process.execPath, [exporter, pack], { encoding: 'utf8' })).data;
}
const appearance = project('appearance');
const translations = project('vi');
const server = project('server');
for (const name of ['dragons', 'skills']) {
  const expected = loadCatalog(name).data.map(row => row.id);
  assert.deepEqual(server[name].map(row => row.id), expected);
  assert.deepEqual(translations[name].map(row => row.id), expected);
  for (const row of translations[name]) {
    assert(Object.keys(row).every(key => key === 'id' || key.endsWith('_vi')));
  }
  for (const row of server[name]) {
    assert(!Object.keys(row).some(key => key.endsWith('_vi') || key === 'notes'));
  }
}
assert.deepEqual(appearance.dragons.map(row => row.id), server.dragons.map(row => row.id));
const publicVisualFields = new Set(['id', 'adult_length_m', 'colors', 'marking', 'horn_shape', 'egg_pattern', 'asset_id', 'profile_id']);
for (const row of appearance.dragons) assert(Object.keys(row).every(key => publicVisualFields.has(key)));
