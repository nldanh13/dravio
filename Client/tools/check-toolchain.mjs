// Toolchain lock (risk batch 6): a build must not change because a CI runner
// or a laptop silently picked up another Unity, .NET SDK, Node major, GitHub
// Action branch or unlocked dependency. Source of truth: /toolchain.json.
// Unity bundles its own Gradle, Android SDK/NDK and JDK, so the Unity patch
// (with revision) pins those too; no custom Gradle templates are allowed.
import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs';
import { dirname, join, relative, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../..');

export function checkWorkflow(name, text, lock) {
  const problems = [];
  for (const [, value] of text.matchAll(/^\s*node-version:\s*['"]?([^'"\s#]+)/gm))
    if (value !== lock.node) problems.push(`${name}: node-version ${value} ≠ ${lock.node}`);
  for (const [, value] of text.matchAll(/^\s*dotnet-version:\s*['"]?([^'"\s#]+)/gm))
    if (value !== lock.dotnet) problems.push(`${name}: dotnet-version ${value} ≠ ${lock.dotnet}`);
  for (const [, value] of text.matchAll(/^\s*unityVersion:\s*['"]?([^'"\s#]+)/gm))
    if (value !== lock.unity) problems.push(`${name}: unityVersion ${value} ≠ ${lock.unity}`);
  for (const [, action, ref] of text.matchAll(/^\s*-?\s*uses:\s*([^@\s]+)@([^\s#]+)/gm))
    if (!/^v\d+(\.\d+){0,2}$/.test(ref) && !/^[0-9a-f]{40}$/.test(ref))
      problems.push(`${name}: ${action}@${ref} must be a release tag or commit SHA, not a branch`);
  if (/\bnpm (install|i)\b(?![^\n]*--no-save)/.test(text)) problems.push(`${name}: use npm ci (lockfile), not npm install`);
  return problems;
}

export function checkUnityManifest(manifest) {
  const problems = [];
  for (const [name, version] of Object.entries(manifest.dependencies ?? {}))
    if (!/^\d+\.\d+\.\d+(-[\w.]+)?$/.test(version)) problems.push(`Packages/manifest.json: ${name}@${version} is not an exact version`);
  return problems;
}

function npmProjects(dir, found = []) {
  for (const entry of readdirSync(dir)) {
    if (entry === 'node_modules' || entry.startsWith('.')) continue;
    const path = join(dir, entry);
    if (statSync(path).isDirectory()) npmProjects(path, found);
    else if (entry === 'package.json') {
      const pkg = JSON.parse(readFileSync(path, 'utf8'));
      // Unity packages (UPM) also use package.json; they carry a "unity" field.
      if (!pkg.unity && (pkg.dependencies || pkg.devDependencies)) found.push(dir);
    }
  }
  return found;
}

export function checkAll() {
  const lock = JSON.parse(readFileSync(join(root, 'toolchain.json'), 'utf8'));
  const problems = [];
  const project = readFileSync(join(root, 'Client/ProjectSettings/ProjectVersion.txt'), 'utf8');
  if (!project.includes(`m_EditorVersion: ${lock.unity}\n`) ||
      !project.includes(`m_EditorVersionWithRevision: ${lock.unity} (${lock.unityRevision})`))
    problems.push(`ProjectVersion.txt ≠ Unity ${lock.unity} (${lock.unityRevision})`);
  const sdk = JSON.parse(readFileSync(join(root, 'global.json'), 'utf8')).sdk ?? {};
  if (sdk.version !== lock.dotnetSdkFloor || sdk.rollForward !== 'latestFeature' || sdk.allowPrerelease !== false)
    problems.push(`global.json must pin SDK ${lock.dotnetSdkFloor} with rollForward latestFeature and no prerelease`);
  problems.push(...checkUnityManifest(JSON.parse(readFileSync(join(root, 'Client/Packages/manifest.json'), 'utf8'))));
  if (!existsSync(join(root, 'Client/Packages/packages-lock.json'))) problems.push('Client/Packages/packages-lock.json missing');
  const android = join(root, 'Client/Assets/Plugins/Android');
  for (const dir of [android, join(root, 'Client/Assets/_Project/Plugins/Android')])
    if (existsSync(dir)) for (const file of readdirSync(dir))
      if (/^(mainTemplate|baseProjectTemplate|launcherTemplate|settingsTemplate)\.gradle$|^gradleTemplate\.properties$/.test(file))
        problems.push(`${relative(root, join(dir, file))}: custom Gradle template unpins Unity's bundled Gradle; review toolchain.json`);
  for (const dir of npmProjects(root))
    if (!existsSync(join(dir, 'package-lock.json'))) problems.push(`${relative(root, dir)}: package-lock.json missing`);
  const workflows = join(root, '.github/workflows');
  for (const file of readdirSync(workflows).filter(f => /\.ya?ml$/.test(f)))
    problems.push(...checkWorkflow(file, readFileSync(join(workflows, file), 'utf8'), lock));
  return problems;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const problems = checkAll();
  if (problems.length) {
    console.error('Toolchain lock violated:\n' + problems.map(p => '  - ' + p).join('\n'));
    process.exit(1);
  }
  console.log('Toolchain lock OK');
}
