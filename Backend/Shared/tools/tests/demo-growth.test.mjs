import assert from 'node:assert/strict';
import {spawnSync} from 'node:child_process';
import {appendFileSync, copyFileSync, mkdirSync, mkdtempSync, readFileSync, rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {dirname, join} from 'node:path';
import {test} from 'node:test';
import {fileURLToPath} from 'node:url';
import {manifest} from '../../../../GameData/resolve-implementation.mjs';

const root = fileURLToPath(new URL('../../../../', import.meta.url));
const generator = 'Backend/Shared/tools/generate-demo-growth.mjs';
const projection = 'Backend/Shared/Domain/State/DemoGrowthCatalog.Generated.cs';
const run = (base, ...args) => spawnSync(process.execPath, [join(base, generator), ...args], {encoding: 'utf8'});

test('growth stages and neutral biology agree with all pinned P1 species', () => {
  const result = run(root);
  assert.equal(result.status, 0, result.stderr);
  assert.deepEqual(JSON.parse(result.stdout), {status: 'PASS', species: 30, sizes: 3});
});

test('a stale biology pin cannot overwrite the checked-in growth table', t => {
  const copy = mkdtempSync(join(tmpdir(), 'dravio-growth-'));
  t.after(() => rmSync(copy, {recursive: true, force: true}));
  for (const file of [generator, projection, 'GameData/implementation-profile.json',
    'GameData/resolve-implementation.mjs', manifest.lookup.biology_rules,
    manifest.lookup.genome_expression_rules, manifest.lookup.dragons]) {
    mkdirSync(dirname(join(copy, file)), {recursive: true});
    copyFileSync(join(root, file), join(copy, file));
  }
  appendFileSync(join(copy, manifest.lookup.biology_rules), ' ');
  const result = run(copy, '--write');
  assert.notEqual(result.status, 0);
  assert.match(result.stderr, /Catalog drift: biology_rules/);
  assert.deepEqual(readFileSync(join(copy, projection)), readFileSync(join(root, projection)));
});
