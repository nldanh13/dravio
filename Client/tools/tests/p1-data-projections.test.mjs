import assert from 'node:assert/strict';
import {test} from 'node:test';
import {copyFileSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {dirname, join} from 'node:path';
import {fileURLToPath} from 'node:url';
import {spawnSync} from 'node:child_process';
import {auditBuildingCatalog, clientPath, placementPath} from '../check-building-catalog.mjs';

const root = fileURLToPath(new URL('../../../', import.meta.url));
const generatorPath = 'Client/tools/generate-p1-action-routes.mjs';
const generatedPath = 'Client/Assets/_Project/Core/Network/P1ActionRoutes.Generated.cs';
const screenActionsPath = 'GameData/GCD-1.0/screen_actions.json';
const manifestPath = 'GameData/implementation-profile.json';
const clientSource = readFileSync(join(root, clientPath), 'utf8');

function generatorFixture(t) {
  const fixture = mkdtempSync(join(tmpdir(), 'dravio-client-data-'));
  t.after(() => rmSync(fixture, {recursive: true, force: true}));
  for (const path of [generatorPath, generatedPath, screenActionsPath, manifestPath,
    'GameData/resolve-implementation.mjs', 'GameData/contracts/vertical-slice-v1/schema.json']) {
    mkdirSync(dirname(join(fixture, path)), {recursive: true});
    copyFileSync(join(root, path), join(fixture, path));
  }
  return fixture;
}

function runGenerator(fixture, ...args) {
  return spawnSync(process.execPath, [join(fixture, generatorPath), ...args], {cwd: fixture, encoding: 'utf8'});
}

test('action generator preserves the checked-in C# projection', t => {
  const fixture = generatorFixture(t);
  const before = readFileSync(join(fixture, generatedPath));
  const result = runGenerator(fixture);
  assert.equal(result.status, 0, result.stderr);
  assert.equal(JSON.parse(result.stdout).status, 'PASS');
  assert.deepEqual(readFileSync(join(fixture, generatedPath)), before);
});

test('standalone action generator rejects a changed catalog pin before --write', t => {
  const fixture = generatorFixture(t);
  const before = readFileSync(join(fixture, generatedPath));
  const actions = JSON.parse(readFileSync(join(fixture, screenActionsPath), 'utf8'));
  actions.data[0].label_vi += ' changed';
  writeFileSync(join(fixture, screenActionsPath), JSON.stringify(actions));
  const result = runGenerator(fixture, '--write');
  assert.notEqual(result.status, 0);
  assert.match(result.stderr, /Catalog drift: screen_actions/);
  assert.deepEqual(readFileSync(join(fixture, generatedPath)), before);
});

test('standalone action generator rejects a non-contract role before --write', t => {
  const fixture = generatorFixture(t);
  const before = readFileSync(join(fixture, generatedPath));
  const manifest = JSON.parse(readFileSync(join(fixture, manifestPath), 'utf8'));
  manifest.catalogs.find(row => row.path === screenActionsPath).role = 'baseline';
  writeFileSync(join(fixture, manifestPath), JSON.stringify(manifest));
  const result = runGenerator(fixture, '--write');
  assert.notEqual(result.status, 0);
  assert.match(result.stderr, /Catalog role denied: screen_actions/);
  assert.deepEqual(readFileSync(join(fixture, generatedPath)), before);
});

test('building check covers the full existing subset and records resolver provenance', () => {
  const report = auditBuildingCatalog(clientSource);
  assert.deepEqual(report.conflicts, []);
  assert.equal(report.status, 'PASS');
  assert.equal(report.buildings, 9);
  assert.equal(report.levels, 108);
  assert.deepEqual(report.source_catalogs.map(row => row.key), ['buildings', 'building_levels', 'hq_levels']);
  for (const row of report.source_catalogs) assert.match(row.git_blob_sha, /^[a-f0-9]{40}$/);
});

test('local placement checks EXP_001 and the starter hut even without a scene mesh', () => {
  const placement = readFileSync(join(root, placementPath), 'utf8');
  const report = auditBuildingCatalog(clientSource, placement);
  assert.deepEqual(report.placement.grid, [32, 32]);
  assert.equal(report.placement.definitions, 10);
  assert.equal(report.placement.expansion, 'EXP_001');
  const changed = placement.replace('GridSize = 32;', 'GridSize = 64;')
    .replace('definition == "BLD_002") size = 2;', 'definition == "BLD_002") size = 3;');
  const result = auditBuildingCatalog(clientSource, changed);
  assert.ok(result.conflicts.some(c => c.id === 'EXP_001' && c.field === 'GridSize'));
  assert.ok(result.conflicts.some(c => c.id === 'BLD_002' && c.field === 'placement.footprint'));
});

const lastLevelRow = [...clientSource.matchAll(/^[ \t]*L\([^\n]+\),[ \t]*$/gm)].at(-1)?.[0];
assert.ok(lastLevelRow, 'Expected a literal final level row');

test('building check reports a late-level nested cost conflict with its source ID', () => {
  const edited = lastLevelRow.replace(/(\("[^"]+", )(\d+)/, (_, prefix, amount) => prefix + (Number(amount) + 1));
  const report = auditBuildingCatalog(clientSource.replace(lastLevelRow, edited));
  assert.equal(report.status, 'FAIL');
  assert.deepEqual(report.conflicts.map(({id, field, source}) => ({id, field, source})), [{
    id: 'BLD_011', field: 'levels[12].CostEachStep',
    source: {path: 'GameData/GCD-1.0/building_levels_release.json', id: 'BLD_011_12'},
  }]);
});

test('building check rejects missing and duplicate levels instead of checking a prefix', () => {
  for (const replacement of ['', `${lastLevelRow}\n${lastLevelRow}`]) {
    const report = auditBuildingCatalog(clientSource.replace(lastLevelRow, replacement));
    assert.equal(report.status, 'FAIL');
    assert.ok(report.conflicts.some(row => row.id === 'BLD_011' && row.field === 'levels.length'));
  }
});

test('building check reports second-instance data drift', () => {
  const edited = clientSource.replace('SecondInstanceHq = 18', 'SecondInstanceHq = 19');
  assert.notEqual(edited, clientSource);
  const report = auditBuildingCatalog(edited);
  assert.equal(report.status, 'FAIL');
  assert.ok(report.conflicts.some(row => row.id === 'BLD_007' && row.field === 'SecondInstanceHq' && row.source.id === 'BLD_007'));
});

test('building reader fails closed on unconsumed code or duplicate cost resources', () => {
  const untracked = clientSource.replace('Add(new BuildingDef(', 'UntrackedMutation(); Add(new BuildingDef(');
  assert.throws(() => auditBuildingCatalog(untracked), /Unsupported BuildingCatalog syntax/);
  const duplicateCost = lastLevelRow.replace(/(\("[^"]+", \d+\))/, '$1, $1');
  assert.throws(() => auditBuildingCatalog(clientSource.replace(lastLevelRow, duplicateCost)), /Duplicate cost resource/);
});
