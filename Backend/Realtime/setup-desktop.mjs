// Prepare just the runtime dependencies in Client/build (git-ignored). Use a clean directory
// so the build can never include server configuration, tokens or game saves.
import { spawnSync } from 'node:child_process';
import { copyFileSync, existsSync, mkdirSync, mkdtempSync, renameSync, rmSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const [major, minor] = process.versions.node.split('.').map(Number);
if (major < 22 || (major === 22 && minor < 14)) throw Error('Requires Node.js 22.14 or newer.');
const root = fileURLToPath(new URL('.', import.meta.url));
const library = resolve(root, '../../Client/build');
const [rid, id] = process.argv.slice(2);
if (process.argv.length !== 2 &&
    (process.argv.length !== 4 || !['win-x64', 'linux-x64'].includes(rid) || !/^[a-f0-9]{32}$/.test(id))) {
  throw Error('Invalid desktop build target or stage identifier.');
}
const target = rid ? join(library, 'WingsToLightServer-' + id, 'Realtime') : join(library, 'WingsToLightRealtime');
function install(folder, ...options) {
  const run = spawnSync('npm', ['ci', '--ignore-scripts', '--no-bin-links', '--omit=dev', '--no-audit', '--no-fund', ...options], {
    cwd: folder, shell: process.platform === 'win32', stdio: 'inherit', windowsHide: true,
  });
  if (run.error || run.status !== 0) throw Error('Could not install Colyseus.');
}
mkdirSync(library, { recursive: true });
const stage = mkdtempSync(join(library, 'WingsToLightRealtime-'));
try {
  for (const name of ['package.json', 'package-lock.json', 'server.mjs', 'staging.mjs']) copyFileSync(join(root, name), join(stage, name));
  install(stage, '--omit=optional');
  if (rid) {
    // The player must work without Node, npm, or a .NET SDK on the player's PC.
    // Both archives are pinned by integrity in the dedicated runtime lock.
    const scratch = join(stage, 'runtime');
    mkdirSync(scratch);
    for (const file of ['package.json', 'package-lock.json'])
      copyFileSync(join(root, 'runtime', file), join(scratch, file));
    install(scratch, '--include=optional', '--cpu=x64', '--os=' + (rid === 'win-x64' ? 'win32' : 'linux'));
    const bin = rid === 'win-x64' ? 'node.exe' : 'node';
    copyFileSync(join(scratch, 'node_modules', 'node-' + rid, 'bin', bin), join(stage, bin));
    copyFileSync(join(root, 'runtime', 'LICENSE.node.txt'), join(stage, 'LICENSE.node.txt'));
    rmSync(scratch, { recursive: true });
    writeFileSync(join(stage, 'bundled'), bin);
  }
  writeFileSync(join(stage, 'enabled'), '1\n');
  const previous = stage + '-previous';
  if (existsSync(target)) renameSync(target, previous);
  try { renameSync(stage, target); }
  catch (error) {
    if (existsSync(previous)) renameSync(previous, target);
    throw error;
  }
  if (existsSync(previous)) rmSync(previous, { recursive: true });
  console.log('Wings to Light · Colyseus is ready for desktop builds.');
} finally {
  rmSync(stage, { force: true, recursive: true });
}
