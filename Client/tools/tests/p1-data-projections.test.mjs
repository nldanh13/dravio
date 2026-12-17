import assert from 'node:assert/strict';
import {test} from 'node:test';
import {copyFileSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {dirname, join} from 'node:path';
import {fileURLToPath} from 'node:url';
import {spawnSync} from 'node:child_process';
import {auditBuildingCatalog, clientPath, placementPath} from '../check-building-catalog.mjs';
import {fixtureRules} from '../../../Backend/vs1/lib/p1-fixture.mjs';
import {loadCatalog} from '../../../GameData/resolve-implementation.mjs';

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

// Compare the catalog used by the Editor cards with the same manifest-resolved
// inputs used by VS1 p1_record_task. The simulator has one additional table.
function checkQuestCatalog(source) {
  const {quests, daily, weekly} = fixtureRules();
  const rows = source.split(/\r?\n/).map(line => line.trim())
    .filter(line => /^(AddMain|AddDaily|AddWeekly|DailyChest)\("/.test(line))
    .filter(line => !line.startsWith('AddWeekly("WEEKLY_MATERIALS",'));
  const expected = [
    ...Object.values(quests).map(q => ['AddMain', q]),
    ...daily.tasks.map(q => ['AddDaily', q]),
    ['DailyChest', {id: daily.claim_all_id, threshold: daily.required_completed, reward: daily.claim_all}],
    ...weekly.milestones.map(q => ['AddWeekly', q]),
  ];
  assert.equal(rows.length, expected.length);
  for (const [method, task] of expected) {
    const {id, progress_event_id, trigger, threshold, reward} = task;
    const prefix = method + '("' + id + '", ' +
      (method === 'DailyChest' ? '' : '"' + (progress_event_id ?? trigger) + '", ') + threshold + ', ';
    const row = rows.find(line => line.startsWith(prefix));
    assert.ok(row && threshold > 0, id + ' missing or trigger/target changed');
    if (method === 'AddMain') {
      assert.ok(row.startsWith(prefix + JSON.stringify(task.previous_milestone_id) + ', '), id + ' predecessor changed');
      const destination = {hq_level:'building', build_steps:'building', feed_food:'dragon_profile',
        collect_food:'island', collect_gold:'island', collect_wood:'island', collect_stone:'island'}[progress_event_id];
      if (destination) {
        assert.deepEqual(task.unlock_requirements, {tutorial_done:true, feature:'P1'}, id);
        assert.equal(task.navigation_target, destination, id);
        assert.equal(task.visibility, 'show next unclaimed milestone in chain; count progress even before visible', id);
      }
    }
    const {items = [], egg_species_id, ...resources} = reward;
    const grants = Object.entries(resources).map(([key, n]) => 'R("' + key + '", ' + n + ')');
    for (const item of items) grants.push('I("' + item.id + '", ' + item.qty + ')');
    if (egg_species_id) grants.push('E("' + egg_species_id + '")');
    assert.ok(row.endsWith('new[] { ' + grants.join(', ') + ' });'), id + ' reward preview differs from VS1');
  }
}

const questSource = readFileSync(join(root, 'Client/Assets/_Project/Domain/State/QuestCatalog.cs'), 'utf8');
test('quest previews agree with VS1 lifetime, daily, weekly and daily chest rules', () => {
  checkQuestCatalog(questSource);
});

test('quest preview check catches changed targets, grants and unreviewed tasks', () => {
  assert.throws(() => checkQuestCatalog(questSource.replace('"DLY_04", "collect_food", 200', '"DLY_04", "collect_food", 20')), /DLY_04/);
  assert.throws(() => checkQuestCatalog(questSource.replace('200, "QST_021"', '200, "QST_020"')), /QST_022 predecessor/);
  assert.throws(() => checkQuestCatalog(questSource.replace('E("DRG_021")', 'E("DRG_022")')), /QST_001 reward/);
  assert.throws(() => checkQuestCatalog(questSource.replace('AddWeekly("WEEKLY_MATERIALS"', 'AddWeekly("WKL_06"')));
});

// D05.14–17 / D11.19–24 give ten percentage points per production star.
// Match every literal case and the fail-closed fallback, including on Windows.
function checkProductionAptitude(source) {
  const species = loadCatalog('dragons').data.filter(row => row.feature === 'P1');
  const ages = loadCatalog('biology_rules').data.age_activity;
  const table = (method, rows) => {
    const block = source.match(new RegExp('static int ' + method + '\\(string \\w+\\) => \\w+ switch\\s*\\{([^}]*)\\};'));
    assert.ok(block, method);
    const cases = block[1].trim().split(/\r?\n/).map(line => line.trim());
    assert.deepEqual(cases, [...rows.map(([key, value]) => `"${key}" => ${value},`), '_ => 0,'], method);
  };
  table('ProductionStars', species.map(row => [row.id, row.work_stars.production]));
  table('BonusPerStar', Object.entries(ages).map(([age, values]) => [age, 100 * values.production]));
}

const aptitudeSource = readFileSync(join(root, 'Client/Assets/_Project/Domain/State/LocalProductionAptitude.cs'), 'utf8');
test('production aptitude covers the pinned P1 species and age effects', () => {
  checkProductionAptitude(aptitudeSource);
});

test('production aptitude check rejects changed stars, age scaling and unreviewed species', () => {
  assert.throws(() => checkProductionAptitude(aptitudeSource.replace('"DRG_001" => 3', '"DRG_001" => 4')), /ProductionStars/);
  assert.throws(() => checkProductionAptitude(aptitudeSource.replace('"juvenile" => 75', '"juvenile" => 100')), /BonusPerStar/);
  assert.throws(() => checkProductionAptitude(aptitudeSource.replace('"DRG_001"', '"DRG_999"')), /ProductionStars/);
});

test('work preview uses the release thresholds for new tasks and stopping work', () => {
  const rules = readFileSync(join(root, 'Client/Assets/_Project/Domain/State/P1Rules.cs'), 'utf8');
  const biology = loadCatalog('biology_rules').data;
  const min = Number(rules.match(/public int HungerNormalMin = (\d+);/)[1]);
  const stop = Number(rules.match(/public int EnergyStopBelow = (\d+);/)[1]);
  for (let value = 0; value <= 100; value++) {
    const band = biology.hunger_bands.find(b => b.min <= value && value <= b.max);
    assert.equal(value >= min, band.new_job);
  }
  assert.equal(stop, biology.energy_stop_below);
});
