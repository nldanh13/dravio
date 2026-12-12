import test from 'node:test';
import assert from 'node:assert/strict';
import {execFileSync} from 'node:child_process';
import {mkdtempSync, mkdirSync, readFileSync, rmSync, symlinkSync, writeFileSync} from 'node:fs';
import {tmpdir} from 'node:os';
import path from 'node:path';
import {EDITOR_VERSION, consoleJson, isWithin, makePlan, preparePlan} from '../unity-validation-plan.mjs';

function fixture(t) {
  const root = mkdtempSync(path.join(tmpdir(), 'dravio-unity-plan-'));
  t.after(() => rmSync(root, {recursive: true, force: true}));
  const repo = path.join(root, 'checkout with spaces & symbols');
  mkdirSync(path.join(repo, 'Client/ProjectSettings'), {recursive: true});
  mkdirSync(path.join(repo, 'Client/Packages'), {recursive: true});
  writeFileSync(path.join(repo, 'Client/ProjectSettings/ProjectVersion.txt'), 'm_EditorVersion: ' + EDITOR_VERSION + '\n');
  writeFileSync(path.join(repo, 'Client/Packages/manifest.json'), '{"dependencies":{"com.unity.test-framework":"1.4.6"}}\n');
  const git = (...args) => execFileSync('git', ['-C', repo, ...args], {encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe']}).trim();
  git('init'); git('add', '.');
  const hooks = path.join(root, 'empty-hooks'); mkdirSync(hooks);
  git('-c', 'core.hooksPath=' + hooks, '-c', 'user.name=Test', '-c', 'user.email=test@example.invalid', '-c', 'commit.gpgsign=false', 'commit', '-m', 'Fixture');
  return {root, repo, git, output: path.join(root, 'evidence with spaces')};
}

test('three exact Editor suites retain path arguments and exclude premature exit/headless rendering', t => {
  const f = fixture(t), plan = makePlan(f.repo, f.output);
  assert.equal(plan.expected_unity_version, EDITOR_VERSION);
  assert.equal(plan.test_framework_version, '1.4.6');
  assert.deepEqual(plan.suites.map(s => [s.id, s.platform]), [['editmode', 'EditMode'], ['startup', 'PlayMode'], ['lqa', 'PlayMode']]);
  for (const s of plan.suites) {
    assert.ok(s.arguments.includes('-runTests') && s.arguments.includes('-batchmode'));
    assert.ok(!s.arguments.includes('-quit') && !s.arguments.includes('-nographics'));
    assert.equal(s.arguments[s.arguments.indexOf('-projectPath') + 1], plan.project);
    assert.equal(s.arguments[s.arguments.indexOf('-testResults') + 1], s.xml);
    assert.equal(s.arguments[s.arguments.indexOf('-logFile') + 1], s.log);
    assert.ok(!isWithin(f.repo, s.xml));
  }
  assert.equal(plan.suites[1].arguments[plan.suites[1].arguments.indexOf('-testFilter') + 1], 'Dravio.Tests.AuthoritativeStartupSmokeTests');
  assert.equal(plan.suites[2].arguments[plan.suites[2].arguments.indexOf('-testCategory') + 1], 'LQA');
  assert.equal(plan.scope.manual_http_playtest, 'not_run');
  assert.equal(plan.scope.android_device, 'not_run');
});

test('output inside checkout or project, and relative output, fail before creating evidence', t => {
  const f = fixture(t);
  for (const dest of [f.repo, path.join(f.repo, 'evidence'), path.join(f.repo, 'Client/Logs')]) {
    assert.throws(() => preparePlan(f.repo, dest), /outside the repository/);
  }
  assert.throws(() => makePlan(f.repo, 'relative-evidence'), /absolute path/);
});

test('existing output junction/symlink cannot redirect artifacts into the checkout', t => {
  const f = fixture(t), alias = path.join(f.root, 'outside-looking-link');
  symlinkSync(f.repo, alias, process.platform === 'win32' ? 'junction' : 'dir');
  assert.throws(() => preparePlan(f.repo, path.join(alias, 'new-output/subdir')), /outside the repository/);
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
