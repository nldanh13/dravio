// Build a bounded Editor test plan; no Unity, Auth, descriptor or network access.
import assert from 'node:assert/strict';
import {execFileSync} from 'node:child_process';
import {randomUUID} from 'node:crypto';
import {existsSync, mkdirSync, readFileSync, realpathSync, statSync, writeFileSync} from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

export const EDITOR_VERSION = '6000.6.10f1';
export const TEST_FRAMEWORK_VERSION = '1.4.6';

// Diagnostic snapshot of selected checkout files, not a claim about packages
// loaded by the Editor. Unity can update its resolution after this preflight.
function packageVersionEvidence(project, manifest) {
  let locked = null, lockStatus;
  try {
    const data = JSON.parse(readFileSync(path.join(project, 'Packages/packages-lock.json'), 'utf8'));
    if (data?.dependencies && typeof data.dependencies === 'object' && !Array.isArray(data.dependencies)) {
      locked = data.dependencies;
      lockStatus = 'read';
    } else lockStatus = 'invalid';
  } catch (error) {
    lockStatus = error.code === 'ENOENT' ? 'missing' : error instanceof SyntaxError ? 'invalid' : 'unavailable';
  }
  // Package references may be file paths or repository URLs. Record versions
  // only, and never copy registry URLs or unrelated package metadata into logs.
  const version = value => typeof value === 'string' && /^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?(?:\+[0-9A-Za-z.-]+)?$/.test(value) ? value : null;
  const entries = {};
  for (const id of ['com.unity.test-framework', 'com.unity.ugui']) {
    const item = locked?.[id];
    entries[id] = {
      declared: version(manifest.dependencies?.[id]),
      resolved_from_lock: version(item?.version),
      lock_package_source: ['builtin', 'registry', 'git', 'local', 'embedded'].includes(item?.source) ? item.source : null,
    };
  }
  return {
    observed_at: 'preflight_before_unity',
    declared_source: 'Client/Packages/manifest.json',
    resolved_source: 'Client/Packages/packages-lock.json',
    lock_status: lockStatus,
    entries,
  };
}

// Windows PowerShell 5.1 may decode native stdout using its console code page.
// ASCII JSON escapes preserve Unicode paths without changing the user's console.
export const consoleJson = value => JSON.stringify(value).replace(/[^\x00-\x7f]/g,
  char => '\\u' + char.charCodeAt(0).toString(16).padStart(4, '0'));

export function isWithin(root, target, paths = path) {
  const relative = paths.relative(root, target);
  return relative === '' || (relative !== '..' && !relative.startsWith('..' + paths.sep) && !paths.isAbsolute(relative));
}

// Resolve junctions/symlinks even when the final output directory is new.
function canonicalFutureDirectory(input) {
  assert.ok(path.isAbsolute(input), 'OutputRoot must be an absolute path');
  let ancestor = path.resolve(input);
  const suffix = [];
  while (!existsSync(ancestor)) {
    suffix.unshift(path.basename(ancestor));
    const parent = path.dirname(ancestor);
    assert.notEqual(parent, ancestor, 'Cannot resolve output directory');
    ancestor = parent;
  }
  assert.ok(statSync(ancestor).isDirectory(), 'Output ancestor must be a directory');
  return path.join(realpathSync.native(ancestor), ...suffix);
}

export function makePlan(repositoryRoot, outputRoot, {now = new Date(), nonce = randomUUID()} = {}) {
  // Native resolution expands Windows 8.3 names as well as junctions. Use it
  // consistently: Git may report the long name for a short-name TEMP checkout.
  const repo = realpathSync.native(repositoryRoot);
  const git = (...args) => execFileSync('git', ['-C', repo, ...args], {encoding: 'utf8', windowsHide: true}).trim();
  const gitRoot = realpathSync.native(git('rev-parse', '--show-toplevel'));
  assert.equal(path.relative(repo, gitRoot), '', 'Run from the Dravio repository root');
  const project = realpathSync.native(path.join(repo, 'Client'));
  assert.ok(isWithin(repo, project), 'Client must be inside this checkout');
  const version = readFileSync(path.join(project, 'ProjectSettings/ProjectVersion.txt'), 'utf8')
    .match(/^m_EditorVersion:\s*(\S+)\s*$/m)?.[1];
  assert.equal(version, EDITOR_VERSION, 'Review the runner before changing the project Editor version');
  const packages = JSON.parse(readFileSync(path.join(project, 'Packages/manifest.json'), 'utf8'));
  assert.equal(packages.dependencies['com.unity.test-framework'], TEST_FRAMEWORK_VERSION,
    'Review the runner before changing the test framework version');
  const output = canonicalFutureDirectory(outputRoot ?? path.join(path.dirname(repo), path.basename(repo) + '-evidence'));
  assert.ok(!isWithin(repo, output), 'Evidence output must be outside the repository');
  const commit = git('rev-parse', 'HEAD');
  assert.match(commit, /^[0-9a-f]{40}$/);
  assert.match(nonce, /^[a-zA-Z0-9-]+$/);
  assert.ok(Number.isFinite(now.getTime()), 'Invalid run timestamp');
  const run = path.join(output, 'unity-' + now.toISOString().replaceAll(/[:.]/g, '-') + '-' + commit.slice(0, 8) + '-' + nonce);
  const definitions = [
    {id: 'editmode', platform: 'EditMode', assembly: 'Dravio.Tests.EditMode', filter: [], required_case: null},
    {id: 'startup', platform: 'PlayMode', assembly: 'Dravio.Tests.PlayMode',
      filter: ['-testFilter', 'Dravio.Tests.AuthoritativeStartupSmokeTests'], required_case: 'Dravio.Tests.AuthoritativeStartupSmokeTests.'},
    {id: 'lqa', platform: 'PlayMode', assembly: 'Dravio.Tests.PlayMode',
      filter: ['-testCategory', 'LQA'], required_case: 'Dravio.Tests.UiShellTests.P1_text_overflow_matrix_vi_en_100_to_200'},
  ];
  const suites = definitions.map(d => ({
    id: d.id, platform: d.platform, assembly: d.assembly, required_case: d.required_case,
    xml: path.join(run, d.id + '.xml'), log: path.join(run, d.id + '.log'),
    arguments: ['-batchmode', '-projectPath', project, '-runTests', '-testPlatform', d.platform,
      '-assemblyNames', d.assembly, ...d.filter, '-testResults', path.join(run, d.id + '.xml'), '-logFile', path.join(run, d.id + '.log')],
  }));
  return {
    format_version: 1, repository: repo, project, output: run, created_utc: now.toISOString(),
    source: {commit, dirty_at_start: git('status', '--porcelain', '--untracked-files=normal').length > 0},
    expected_unity_version: version,
    // Legacy field remains the manifest declaration for existing consumers.
    test_framework_version: packages.dependencies['com.unity.test-framework'],
    test_framework_version_source: 'Client/Packages/manifest.json',
    package_versions: packageVersionEvidence(project, packages),
    scope: {automated: 'Editor EditMode, mock checkpoint smoke, demo-screen LQA; not live HTTP',
      manual_http_playtest: 'not_run', windows_dpapi_http: 'not_run', android_device: 'not_run', native_lqa: 'not_run'},
    suites,
  };
}

export function preparePlan(repositoryRoot, outputRoot) {
  const plan = makePlan(repositoryRoot, outputRoot);
  mkdirSync(path.dirname(plan.output), {recursive: true});
  mkdirSync(plan.output); // Never reuse stale XML or overwrite an earlier run.
  writeFileSync(path.join(plan.output, 'plan.json'), JSON.stringify(plan, null, 2) + '\n');
  return plan;
}

// ESM's URL can retain an 8.3 spelling even when argv resolves to its long name.
// Normalize both filesystem paths, including case handling on Windows.
if (process.argv[1] && path.relative(realpathSync.native(fileURLToPath(import.meta.url)),
  realpathSync.native(process.argv[1])) === '') {
  try {
    assert.ok(Number(process.versions.node.split('.')[0]) >= 22, 'Node 22 or newer is required');
    const args = process.argv.slice(2), values = {};
    for (let i = 0; i < args.length; i += 2) {
      assert.ok(['--repository', '--output'].includes(args[i]) && args[i + 1] && !values[args[i]], 'Expected --repository PATH [--output ABSOLUTE_PATH]');
      values[args[i]] = args[i + 1];
    }
    assert.ok(values['--repository'], 'Repository root is required');
    process.stdout.write(consoleJson(preparePlan(values['--repository'], values['--output'])) + '\n');
  } catch (error) {
    console.error('Unity validation preflight: ' + error.message);
    process.exitCode = 2;
  }
}
