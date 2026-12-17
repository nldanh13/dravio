import assert from 'node:assert/strict';
import {spawnSync} from 'node:child_process';
import {appendFileSync, copyFileSync, mkdirSync, mkdtempSync, readFileSync, rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {dirname, join} from 'node:path';
import {test} from 'node:test';
import {fileURLToPath} from 'node:url';
import {loadCatalog, manifest} from '../../../GameData/resolve-implementation.mjs';

const root = fileURLToPath(new URL('../../../', import.meta.url));
const generator = 'Client/tools/generate-demo-inheritance.mjs';
const projection = 'Client/Assets/_Project/Domain/State/DemoInheritanceCatalog.Generated.cs';
const run = (base, ...args) => spawnSync(process.execPath, [join(base, generator), ...args], {encoding: 'utf8'});

test('Demo breeding projection matches the pinned catalogs without writing', () => {
  const result = run(root);
  assert.equal(result.status, 0, result.stderr);
  assert.deepEqual(JSON.parse(result.stdout), {status: 'PASS', species: 30, traits: 10, rarity_cap: 4});
});

test('all Demo parent pairs and species weights match the P1 breeding catalog', () => {
  const source = readFileSync(join(root, 'Client/Assets/_Project/Domain/State/BreedCatalog.cs'), 'utf8');
  const pairs = loadCatalog('breeding').data;
  const rows = source.split(/\r?\n/).map(s => s.trim()).filter(s => s.startsWith('c.Pair('));
  assert.equal(pairs.length, 90);
  const expected = pairs.map(pair => {
    assert.equal(pair.feature, 'P1');
    assert.equal(pair.child_species_weights.reduce((n, child) => n + child.probability_bp, 0), 10000);
    const ids = pair.parent_species_ids.map(id => JSON.stringify(id));
    const weights = pair.child_species_weights.map(c => '(' + JSON.stringify(c.id) + ', ' + c.probability_bp + ')');
    return 'c.Pair(' + [...ids, ...weights].join(', ') + ');';
  });
  assert.deepEqual(rows.sort(), expected.sort());
});

test('changed inheritance data is rejected before writing the projection', t => {
  const copy = mkdtempSync(join(tmpdir(), 'dravio-inheritance-'));
  t.after(() => rmSync(copy, {recursive: true, force: true}));
  const paths = [generator, projection, 'GameData/implementation-profile.json', 'GameData/resolve-implementation.mjs',
    ...['genetics_rules', 'genetics', 'genome_expression_rules', 'dragons', 'skills'].map(k => manifest.lookup[k])];
  for (const path of paths) {
    mkdirSync(dirname(join(copy, path)), {recursive: true});
    copyFileSync(join(root, path), join(copy, path));
  }
  appendFileSync(join(copy, manifest.lookup.genetics), ' ');
  const result = run(copy, '--write');
  assert.notEqual(result.status, 0);
  assert.match(result.stderr, /Catalog drift: genetics/);
  assert.deepEqual(readFileSync(join(copy, projection)), readFileSync(join(root, projection)));
});
