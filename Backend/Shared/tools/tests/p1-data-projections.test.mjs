import assert from 'node:assert/strict';
import {test} from 'node:test';
import {readFileSync} from 'node:fs';
import {join} from 'node:path';
import {fileURLToPath} from 'node:url';
import {auditBuildingCatalog, clientPath} from '../check-building-catalog.mjs';
import {fixtureRules} from '../../../vs1/lib/p1-fixture.mjs';
import {loadCatalog} from '../../../../GameData/resolve-implementation.mjs';

const root = fileURLToPath(new URL('../../../../', import.meta.url));
const clientSource = readFileSync(join(root, clientPath), 'utf8');

test('building check covers the full existing subset and records resolver provenance', () => {
  const report = auditBuildingCatalog(clientSource);
  assert.deepEqual(report.conflicts, []);
  assert.equal(report.status, 'PASS');
  assert.equal(report.buildings, 9);
  assert.equal(report.levels, 225);
  assert.deepEqual(report.source_catalogs.map(row => row.key), ['buildings', 'building_levels', 'hq_levels']);
  for (const row of report.source_catalogs) assert.match(row.git_blob_sha, /^[a-f0-9]{40}$/);
});

const lastLevelRow = [...clientSource.matchAll(/^[ \t]*L\([^\n]+\),[ \t]*$/gm)].at(-1)?.[0];
assert.ok(lastLevelRow, 'Expected a literal final level row');

test('building check reports a late-level nested cost conflict with its source ID', () => {
  const edited = lastLevelRow.replace(/(\("[^"]+", )(\d+)/, (_, prefix, amount) => prefix + (Number(amount) + 1));
  const report = auditBuildingCatalog(clientSource.replace(lastLevelRow, edited));
  assert.equal(report.status, 'FAIL');
  assert.deepEqual(report.conflicts.map(({id, field, source}) => ({id, field, source})), [{
    id: 'BLD_011', field: 'levels[25].CostEachStep',
    source: {path: 'GameData/GCD-1.0/building_levels_release.json', id: 'BLD_011_25'},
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

const questSource = readFileSync(join(root, 'Backend/Shared/Domain/State/QuestCatalog.cs'), 'utf8');
test('quest previews agree with VS1 lifetime, daily, weekly and daily chest rules', () => {
  checkQuestCatalog(questSource);
});

test('quest preview check catches changed targets, grants and unreviewed tasks', () => {
  assert.throws(() => checkQuestCatalog(questSource.replace('"DLY_04", "collect_food", 200', '"DLY_04", "collect_food", 20')), /DLY_04/);
  assert.throws(() => checkQuestCatalog(questSource.replace('200, "QST_021"', '200, "QST_020"')), /QST_022 predecessor/);
  assert.throws(() => checkQuestCatalog(questSource.replace('E("DRG_021")', 'E("DRG_022")')), /QST_001 reward/);
  assert.throws(() => checkQuestCatalog(questSource.replace('AddWeekly("WEEKLY_MATERIALS"', 'AddWeekly("WKL_06"')));
});

test('the two flagged weekly gifts match reward_tables', () => {
  const tables = loadCatalog('reward_tables').data;
  for (const id of ['WEEKLY_ENHANCE', 'WEEKLY_PVE_BOOKS']) {
    const {trigger, threshold, reward} = tables.find(t => t.id === id);
    const grants = reward.items.map(i => `I("${i.id}", ${i.qty})`).join(', ');
    assert.ok(questSource.includes(`AddExtra("${id}", "${trigger}", ${threshold}, new[] { ${grants} });`), id);
  }
});

test('work preview uses the release thresholds for new tasks and stopping work', () => {
  const rules = readFileSync(join(root, 'Backend/Shared/Domain/State/P1Rules.cs'), 'utf8');
  const biology = loadCatalog('biology_rules').data;
  const min = Number(rules.match(/public int HungerNormalMin = (\d+);/)[1]);
  const stop = Number(rules.match(/public int EnergyStopBelow = (\d+);/)[1]);
  for (let value = 0; value <= 100; value++) {
    const band = biology.hunger_bands.find(b => b.min <= value && value <= b.max);
    assert.equal(value >= min, band.new_job);
  }
  assert.equal(stop, biology.energy_stop_below);
});

test('teaching uses the level, price and era factors of skill_learning_rules', () => {
  const rules = JSON.parse(readFileSync(join(root, 'GameData/GCD-1.0/skill_learning_rules.json'), 'utf8')).data.teaching;
  const read = name => readFileSync(join(root, 'Backend/Shared/Domain/State', name), 'utf8');
  const [, level, gold] = read('SkillTeaching.cs').match(/TeacherLevel = (\d+), GoldBase = (\d+);/);
  const [, eras] = read('GearCatalog.cs').match(/EraMultiplier = \{([^}]+)\}/);
  assert.deepEqual([+level, +gold, eras.split(',').map(Number)], [rules.teacher_min_skill_level, rules.gold_base, rules.era_multipliers]);
  assert.ok(rules.same_family && rules.both_owned_idle && rules.teacher_retains_skill_and_level && rules.learner_starts_level === 1);
});
