// Offline P1 snapshot bundle; never copy over an existing player directory.
// The lock is shared with server.mjs. Only run as the dedicated alpha OS user.
import { copyFileSync, existsSync, lstatSync, mkdirSync, readFileSync, readdirSync,
  rmSync, writeFileSync } from 'node:fs';
import { constants } from 'node:fs';
import { dirname, isAbsolute, join, relative, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { exclusive, hash, privatePath, roster, validId } from './staging.mjs';

const allowed = new Set(['island.sav', 'island.bak', 'island.lock']);
const maxSave = 32 * 1024 * 1024 + 40;
const validFile = path => path === 'invites.json' ||
  (path.split('/').length === 3 && path.split('/')[0] === 'profiles' &&
    validId(path.split('/')[1]) && allowed.has(path.split('/')[2]));

function inspect(path, name) {
  const size = privatePath(path, false).size;
  if (size > (name === 'invites.json' ? 8192 : name.endsWith('/island.lock') ? 1 : maxSave))
    throw Error('Invalid snapshot size');
  const data = readFileSync(path);
  if (/island\.(sav|bak)$/.test(name) && (data.length < 41 ||
      data.readUInt32LE() !== 0x31495344 || data.readInt32LE(4) !== data.length - 40 ||
      hash(data.subarray(40)) !== data.subarray(8, 40).toString('hex'))) throw Error('Damaged snapshot');
  return { bytes: size, sha256: hash(data) };
}

function files(root) {
  roster(root);
  const profiles = join(root, 'profiles');
  privatePath(profiles, true);
  const result = ['invites.json'];
  const ids = readdirSync(profiles);
  if (ids.length > 50 || ids.some(id => !validId(id))) throw Error('Invalid profiles');
  for (const id of ids.sort()) {
    const dir = join(profiles, id);
    privatePath(dir, true);
    const names = readdirSync(dir);
    for (const name of names) {
      if (!allowed.has(name) && name !== 'island.tmp') throw Error('Unexpected profile file');
      privatePath(join(dir, name), false);
      if (allowed.has(name)) result.push('profiles/' + id + '/' + name);
    }
    const marker = names.includes('island.lock') && lstatSync(join(dir, 'island.lock')).size;
    if (!names.includes('island.sav') && (marker || names.includes('island.bak')))
      throw Error('Missing committed snapshot');
  }
  return result;
}

function newDirectory(source, destination) {
  if (!isAbsolute(destination) || !isAbsolute(source) ||
      resolve(source) === resolve(destination) || !relative(source, destination).startsWith('..' + '/'))
    throw Error('Separate absolute destination required');
  privatePath(dirname(destination), true);
  mkdirSync(destination, { mode: 0o700 }); // no overwrite, even empty directory
}

function copy(root, dest, names) {
  mkdirSync(join(dest, 'profiles'), { mode: 0o700 });
  const manifest = {};
  for (const name of names) {
    if (!validFile(name)) throw Error('Unexpected file');
    const from = join(root, name), to = join(dest, name);
    manifest[name] = inspect(from, name);
    if (name !== 'invites.json') mkdirSync(dirname(to), { recursive: true, mode: 0o700 });
    copyFileSync(from, to, constants.COPYFILE_EXCL);
    if (JSON.stringify(inspect(to, name)) !== JSON.stringify(manifest[name])) throw Error('Copy mismatch');
  }
  return manifest;
}

function verified(root) {
  privatePath(root, true);
  const file = join(root, 'manifest.json');
  if (privatePath(file, false).size > 32768) throw Error('Invalid manifest');
  const manifest = JSON.parse(readFileSync(file, 'utf8'));
  const names = files(root);
  if (manifest.version !== 1 || !manifest.files ||
      Object.keys(manifest.files).length !== names.length) throw Error('Invalid manifest');
  for (const name of names) {
    const actual = inspect(join(root, name), name), expected = manifest.files[name];
    if (actual.bytes !== expected?.bytes || actual.sha256 !== expected?.sha256) throw Error('Checksum mismatch');
  }
  return names;
}

export function backup(root, dest) {
  const unlock = exclusive(root);
  try {
    const names = files(root);
    newDirectory(root, dest);
    try {
      const manifest = copy(root, dest, names);
      writeFileSync(join(dest, 'manifest.json'), JSON.stringify({ version: 1, files: manifest }), { flag: 'wx', mode: 0o600 });
      verified(dest);
      return { files: names.length, profiles: names.filter(n => n.endsWith('/island.sav')).length };
    } catch (error) { rmSync(dest, { recursive: true, force: true }); throw error; }
  } finally { unlock(); }
}

export function restore(root, dest) {
  const unlock = exclusive(root);
  try {
    const names = verified(root);
    newDirectory(root, dest);
    try {
      copy(root, dest, names);
      return { files: names.length, profiles: names.filter(n => n.endsWith('/island.sav')).length };
    } catch (error) { rmSync(dest, { recursive: true, force: true }); throw error; }
  } finally { unlock(); }
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  process.umask(0o077);
  try {
    const [op, root, dest, ...extra] = process.argv.slice(2);
    if (extra.length || !['backup', 'restore'].includes(op)) throw Error('Invalid arguments');
    console.log(JSON.stringify((op === 'backup' ? backup : restore)(root, dest)));
  } catch {
    process.stderr.write('Closed Alpha backup/restore failed. Check locks, paths, permissions and integrity.\n');
    process.exitCode = 1;
  }
}
