import test from 'node:test';
import assert from 'node:assert/strict';
import {execFileSync, spawnSync} from 'node:child_process';
import {copyFileSync, mkdtempSync, mkdirSync, readFileSync, realpathSync, rmSync, symlinkSync, writeFileSync} from 'node:fs';
import {tmpdir} from 'node:os';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {EDITOR_VERSION, consoleJson, isWithin, makePlan, preparePlan} from '../unity-validation-plan.mjs';

function fixture(t) {
  const root = mkdtempSync(path.join(tmpdir(), 'dravio-unity-plan-'));
  t.after(() => rmSync(root, {recursive: true, force: true}));
  const repo = path.join(root, 'checkout with spaces & symbols');
  mkdirSync(path.join(repo, 'Client/ProjectSettings'), {recursive: true});
  mkdirSync(path.join(repo, 'Client/Packages'), {recursive: true});
  writeFileSync(path.join(repo, 'Client/ProjectSettings/ProjectVersion.txt'), 'm_EditorVersion: ' + EDITOR_VERSION + '\n');
  writeFileSync(path.join(repo, 'Client/Packages/manifest.json'), '{"dependencies":{"com.unity.test-framework":"1.4.6","com.unity.ugui":"2.0.0"}}\n');
  writeFileSync(path.join(repo, 'Client/Packages/packages-lock.json'), JSON.stringify({dependencies: {
    'com.unity.test-framework': {version: '1.8.0', source: 'builtin'},
    'com.unity.ugui': {version: '2.6.0', source: 'builtin'},
    'com.example.unlisted': {version: '7.8.9', url: 'https://example.invalid/unrelated'},
  }}));
  const git = (...args) => execFileSync('git', ['-C', repo, ...args], {encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe']}).trim();
  git('init'); git('add', '.');
  const hooks = path.join(root, 'empty-hooks'); mkdirSync(hooks);
  git('-c', 'core.hooksPath=' + hooks, '-c', 'user.name=Test', '-c', 'user.email=test@example.invalid', '-c', 'commit.gpgsign=false', 'commit', '-m', 'Fixture');
  return {root, repo, git, output: path.join(root, 'evidence with spaces')};
}

test('four exact Editor suites retain path arguments and keep gameplay separate from LQA', t => {
  const f = fixture(t), plan = makePlan(f.repo, f.output);
  assert.equal(plan.expected_unity_version, EDITOR_VERSION);
  assert.equal(plan.test_framework_version, '1.4.6');
  assert.equal(plan.test_framework_version_source, 'Client/Packages/manifest.json');
  assert.deepEqual(plan.package_versions, {
    observed_at: 'preflight_before_unity',
    declared_source: 'Client/Packages/manifest.json',
    resolved_source: 'Client/Packages/packages-lock.json',
    lock_status: 'read',
    entries: {
      'com.unity.test-framework': {declared: '1.4.6', resolved_from_lock: '1.8.0', lock_package_source: 'builtin'},
      'com.unity.ugui': {declared: '2.0.0', resolved_from_lock: '2.6.0', lock_package_source: 'builtin'},
    },
  });
  assert.deepEqual(plan.suites.map(s => [s.id, s.platform]), [
    ['editmode', 'EditMode'], ['startup', 'PlayMode'], ['gameplay', 'PlayMode'], ['lqa', 'PlayMode'],
  ]);
  for (const s of plan.suites) {
    assert.ok(s.arguments.includes('-runTests') && s.arguments.includes('-batchmode'));
    assert.ok(!s.arguments.includes('-quit') && !s.arguments.includes('-nographics'));
    assert.equal(s.arguments[s.arguments.indexOf('-projectPath') + 1], plan.project);
    assert.equal(s.arguments[s.arguments.indexOf('-testResults') + 1], s.xml);
    assert.equal(s.arguments[s.arguments.indexOf('-logFile') + 1], s.log);
    assert.ok(!isWithin(f.repo, s.xml));
    assert.ok(Array.isArray(s.required_cases));
    assert.equal(new Set(s.required_cases).size, s.required_cases.length, 'required cases must not repeat');
    assert.ok(s.required_cases.every(name => name.startsWith('Dravio.Tests.') && !name.endsWith('.')));
    assert.equal(s.arguments.filter(a => a === '-testFilter' || a === '-testCategory').length, s.id === 'editmode' ? 0 : 1);
  }
  assert.equal(plan.suites[1].arguments[plan.suites[1].arguments.indexOf('-testFilter') + 1], 'Dravio.Tests.AuthoritativeStartupSmokeTests');
  assert.equal(plan.suites[2].arguments[plan.suites[2].arguments.indexOf('-testCategory') + 1], 'Gameplay');
  assert.equal(plan.suites[3].arguments[plan.suites[3].arguments.indexOf('-testCategory') + 1], 'LQA');
  const selected = plan.suites.flatMap(s => s.required_cases);
  assert.equal(new Set(selected).size, selected.length, 'each required case runs in only one suite');
  assert.equal(plan.scope.manual_http_playtest, 'not_run');
  assert.equal(plan.scope.android_device, 'not_run');
});

test('required case lists match the selected startup, gameplay and LQA methods in this checkout', t => {
  const f = fixture(t), plan = makePlan(f.repo, f.output);
  const selected = {startup: [], gameplay: [], lqa: []};
  for (const name of ['AuthoritativeStartupSmokeTests', 'AuthoritativeCanvasTests', 'IslandBuilderMotionTests', 'IslandDragonMotionTests',
    'UiDisplayCameraTests', 'UiShellTests', 'ResponsiveTextLayoutTests', 'DemoBreedingTests', 'IslandZoomTests']) {
    const parts = name === 'AuthoritativeCanvasTests'
      ? [name, 'AuthoritativeCanvasDragonMoodTests', 'AuthoritativeQuestCardTests', 'AuthoritativeDragonWorkTests',
        'AuthoritativeQuestGuideTests', 'AuthoritativePlacementTests', 'AuthoritativeHarvestReactionTests',
        'AuthoritativeBuildCatalogTests', 'AuthoritativeDragonCareTests', 'AuthoritativeRewardGridTests',
        'AuthoritativeLandscapeTests', 'AuthoritativeHarvestAllTests', 'AuthoritativeIslandBattleTests',
        'AuthoritativeHatcheryTests', 'AuthoritativeIslandPairTests', 'AuthoritativeGrowthTests'] : [name];
    const source = parts.map(part => readFileSync(new URL('../../Assets/_Project/Tests/PlayMode/' + part + '.cs',
      import.meta.url), 'utf8')).join('\n');
    const classOffset = source.indexOf('class ' + name);
    assert.ok(classOffset >= 0, name);
    const classGameplay = /\[Category\("Gameplay"\)\]/.test(source.slice(0, classOffset));
    for (const method of source.matchAll(/((?:\[[^\]]+\]\s*)+)public\s+(?:IEnumerator|void)\s+(\w+)\s*\(/g)) {
      if (!/\b(?:UnityTest|Test)\b/.test(method[1])) continue;
      const full = 'Dravio.Tests.' + name + '.' + method[2];
      const gameplay = classGameplay || /Category\("Gameplay"\)/.test(method[1]);
      const lqa = /Category\("LQA"\)/.test(method[1]);
      assert.ok(!(gameplay && lqa), full + ' must not run in both categories');
      if (name === 'AuthoritativeStartupSmokeTests') selected.startup.push(full);
      if (gameplay) selected.gameplay.push(full);
      if (lqa) selected.lqa.push(full);
    }
  }
  for (const id of Object.keys(selected)) {
    assert.ok(selected[id].length > 0, id + ' selection must not be empty');
    assert.deepEqual([...plan.suites.find(s => s.id === id).required_cases].sort(), selected[id].sort(),
      id + ': update both selection and exact result requirements when adding/removing/renaming a case');
  }
});

test('missing or malformed package lock remains explicit file evidence without changing suite selection', t => {
  const f = fixture(t), lock = path.join(f.repo, 'Client/Packages/packages-lock.json');
  const suites = makePlan(f.repo, f.output, {now: new Date('2026-12-13T00:00:00Z'), nonce: 'same-plan'}).suites;
  for (const value of [null, '{', 'null', '{"dependencies":[]}']) {
    if (value === null) rmSync(lock);
    else writeFileSync(lock, value);
    const plan = makePlan(f.repo, f.output, {now: new Date('2026-12-13T00:00:00Z'), nonce: 'same-plan'});
    assert.equal(plan.package_versions.lock_status, value === null ? 'missing' : 'invalid');
    assert.equal(plan.package_versions.entries['com.unity.test-framework'].declared, '1.4.6');
    assert.equal(plan.package_versions.entries['com.unity.test-framework'].resolved_from_lock, null);
    assert.equal(plan.package_versions.entries['com.unity.ugui'].declared, '2.0.0');
    assert.equal(plan.package_versions.entries['com.unity.ugui'].resolved_from_lock, null);
    assert.deepEqual(plan.suites, suites);
  }
});

test('package evidence allows only selected versions and excludes arbitrary package references', t => {
  const f = fixture(t), lock = path.join(f.repo, 'Client/Packages/packages-lock.json');
  writeFileSync(lock, JSON.stringify({dependencies: {
    'com.unity.test-framework': {version: '1.8.1-pre.2+build.4', source: 'registry', url: 'https://example.invalid/registry'},
    'com.unity.ugui': {version: 'file:/private/local-package', source: 'unrecognized-source'},
    'com.example.unlisted': {version: '9.9.9'},
  }}));
  const metadata = makePlan(f.repo, f.output).package_versions;
  assert.equal(metadata.entries['com.unity.test-framework'].resolved_from_lock, '1.8.1-pre.2+build.4');
  assert.equal(metadata.entries['com.unity.test-framework'].lock_package_source, 'registry');
  assert.equal(metadata.entries['com.unity.ugui'].resolved_from_lock, null);
  assert.equal(metadata.entries['com.unity.ugui'].lock_package_source, null);
  assert.deepEqual(Object.keys(metadata.entries), ['com.unity.test-framework', 'com.unity.ugui']);
  assert.doesNotMatch(JSON.stringify(metadata), /example\.invalid|private|com\.example\.unlisted/);
});

test('output inside checkout or project, and relative output, fail before creating evidence', t => {
  const f = fixture(t);
  for (const dest of [f.repo, path.join(f.repo, 'evidence'), path.join(f.repo, 'Client/Logs')]) {
    assert.throws(() => preparePlan(f.repo, dest), /outside the repository/);
  }
  assert.throws(() => makePlan(f.repo, 'relative-evidence'), /absolute path/);
});

test('native identity normalizes checkout aliases and output ancestors without admitting subdirectories', t => {
  const f = fixture(t), repoAlias = path.join(f.root, 'checkout-alias'), outputAlias = path.join(f.root, 'evidence-alias');
  const linkType = process.platform === 'win32' ? 'junction' : 'dir';
  mkdirSync(f.output);
  symlinkSync(f.repo, repoAlias, linkType);
  symlinkSync(f.output, outputAlias, linkType);
  // On Windows the real TEMP can itself contain RUNNER~1. Preserve that input;
  // exercise a case variant too rather than relocating or skipping the fixture.
  const input = process.platform === 'win32' ? repoAlias.toUpperCase() : repoAlias;
  const plan = makePlan(input, path.join(outputAlias, 'new-subdirectory'));
  assert.equal(plan.repository, realpathSync.native(input));
  assert.equal(path.relative(realpathSync.native(f.repo), plan.repository), '');
  assert.equal(plan.project, realpathSync.native(path.join(f.repo, 'Client')));
  assert.equal(path.dirname(plan.output), path.join(realpathSync.native(f.output), 'new-subdirectory'));
  assert.equal(plan.source.commit, f.git('rev-parse', 'HEAD'));
  assert.throws(() => makePlan(path.join(input, 'Client'), f.output), /repository root/);
});

test('existing output junction/symlink cannot redirect artifacts into the checkout', t => {
  const f = fixture(t), alias = path.join(f.root, 'outside-looking-link');
  symlinkSync(f.repo, alias, process.platform === 'win32' ? 'junction' : 'dir');
  const input = process.platform === 'win32' ? alias.toUpperCase() : alias;
  assert.throws(() => preparePlan(f.repo, path.join(input, 'new-output/subdir')), /outside the repository/);
});

test('CLI invoked through a filesystem alias emits a plan and still rejects an invalid checkout', t => {
  const f = fixture(t), alias = path.join(f.root, 'tool-entry-alias');
  symlinkSync(fileURLToPath(new URL('..', import.meta.url)), alias, process.platform === 'win32' ? 'junction' : 'dir');
  const script = path.join(alias, 'unity-validation-plan.mjs');
  const run = repository => spawnSync(process.execPath, [script, '--repository', repository, '--output', f.output], {encoding: 'utf8'});
  const valid = run(f.repo);
  assert.equal(valid.status, 0, valid.stderr);
  assert.equal(JSON.parse(valid.stdout).source.commit, f.git('rev-parse', 'HEAD'));
  const invalid = run(path.join(f.repo, 'Client'));
  assert.equal(invalid.status, 2);
  assert.equal(invalid.stdout, '');
  assert.match(invalid.stderr, /repository root/);
});

test('CLI copied into the native TEMP fixture executes instead of silently importing', t => {
  const f = fixture(t), script = path.join(f.root, 'copied-unity-validation-plan.mjs');
  copyFileSync(fileURLToPath(new URL('../unity-validation-plan.mjs', import.meta.url)), script);
  const run = repository => spawnSync(process.execPath, [script, '--repository', repository, '--output', f.output], {encoding: 'utf8'});
  const valid = run(f.repo);
  assert.equal(valid.status, 0, valid.stderr);
  const plan = JSON.parse(valid.stdout);
  assert.equal(plan.source.commit, f.git('rev-parse', 'HEAD'));
  assert.deepEqual(JSON.parse(readFileSync(path.join(plan.output, 'plan.json'), 'utf8')), plan);
  const invalid = run(path.join(f.root, 'nonexistent-checkout'));
  assert.equal(invalid.status, 2);
  assert.equal(invalid.stdout, '');
  assert.match(invalid.stderr, /Unity validation preflight:/);
});

test('Windows containment handles case, sibling prefix and another drive', () => {
  assert.equal(isWithin('B:\\Dravio\\Dravio', 'b:\\dravio\\DRAVIO\\Client\\Logs', path.win32), true);
  assert.equal(isWithin('B:\\Dravio\\Dravio', 'B:\\Dravio\\Dravio-evidence', path.win32), false);
  assert.equal(isWithin('B:\\Dravio\\Dravio', 'C:\\Evidence', path.win32), false);
});

test('PowerShell 5.1 receives Unicode paths intact even with a legacy console code page', () => {
  const value = {project: 'B:\\Dự án\\Rồng Mộc 🐉', arguments: ['-projectPath', 'B:\\Dự án\\Rồng Mộc 🐉']};
  const encoded = consoleJson(value);
  assert.match(encoded, /^[\x00-\x7f]*$/);
  assert.deepEqual(JSON.parse(encoded), value);
});

test('Editor/framework version drift is blocked and dirty checkout remains explicit', t => {
  const f = fixture(t), original = makePlan(f.repo, f.output);
  assert.equal(original.source.commit, f.git('rev-parse', 'HEAD'));
  assert.equal(original.source.dirty_at_start, false);
  writeFileSync(path.join(f.repo, 'uncommitted.txt'), 'not part of the recorded commit');
  assert.equal(makePlan(f.repo, f.output).source.dirty_at_start, true);
  writeFileSync(path.join(f.repo, 'Client/ProjectSettings/ProjectVersion.txt'), 'm_EditorVersion: 6000.6.11f1\n');
  assert.throws(() => makePlan(f.repo, f.output), /Review the runner/);
  writeFileSync(path.join(f.repo, 'Client/ProjectSettings/ProjectVersion.txt'), 'm_EditorVersion: ' + EDITOR_VERSION + '\n');
  writeFileSync(path.join(f.repo, 'Client/Packages/manifest.json'), '{"dependencies":{"com.unity.test-framework":"2.0.0"}}\n');
  assert.throws(() => makePlan(f.repo, f.output), /changing the test framework/);
});

test('each prepared run gets a fresh directory and cannot reuse a stale passing XML', t => {
  const f = fixture(t), first = preparePlan(f.repo, f.output);
  writeFileSync(first.suites[0].xml, '<test-run result="Passed"/>');
  const second = preparePlan(f.repo, f.output);
  assert.notEqual(second.output, first.output);
  assert.notEqual(second.suites[0].xml, first.suites[0].xml);
  assert.equal(readFileSync(first.suites[0].xml, 'utf8'), '<test-run result="Passed"/>');
  const recorded = JSON.parse(readFileSync(path.join(second.output, 'plan.json'), 'utf8'));
  assert.deepEqual(recorded, second);
});
