// Closed P1 alpha: a dedicated private directory and a fixed invitation roster.
// No client-supplied path, user-controlled metric label or shared profile.
import { createHash } from 'node:crypto';
import { lstatSync, realpathSync, readFileSync, existsSync, mkdirSync, rmdirSync, readdirSync } from 'node:fs';
import { isAbsolute, join, resolve } from 'node:path';

export const hash = value => createHash('sha256').update(value).digest('hex');
export const validToken = value => typeof value === 'string' && /^[a-f0-9]{64}$/.test(value);
export const validId = value => typeof value === 'string' && /^[a-z0-9][a-z0-9_-]{0,31}$/.test(value);
export const maxPlayers = 50;

export function privatePath(path, directory) {
  if (!isAbsolute(path) || realpathSync(path) !== resolve(path)) throw Error('Private path required');
  const s = lstatSync(path);
  if ((directory ? !s.isDirectory() : !s.isFile() || s.nlink !== 1) ||
      (s.mode & 0o077) || (process.getuid && s.uid !== process.getuid())) throw Error('Private ownership required');
  return s;
}

export function roster(root) {
  privatePath(root, true);
  const file = join(root, 'invites.json');
  if (privatePath(file, false).size > 8192) throw Error('Roster too large');
  const rows = JSON.parse(readFileSync(file, 'utf8'));
  if (!Array.isArray(rows) || !rows.length || rows.length > maxPlayers) throw Error('Invalid roster');
  const identities = new Set(), tokens = new Map();
  for (const row of rows) {
    if (!row || Object.keys(row).length !== 2 || !validId(row.id) || !validToken(row.sha256) ||
        identities.has(row.id) || tokens.has(row.sha256)) throw Error('Invalid roster');
    identities.add(row.id);
    const directory = join(root, 'profiles', row.id);
    tokens.set(row.sha256, directory);
  }
  return tokens;
}

export function exclusive(root) {
  privatePath(root, true);
  const lock = join(root, '.alpha-lock');
  mkdirSync(lock, { mode: 0o700 }); // fail closed; never silently steal stale lock
  return () => rmdirSync(lock);
}

export function validateProfiles(root, tokens) {
  const profiles = join(root, 'profiles');
  if (!existsSync(profiles)) mkdirSync(profiles, { mode: 0o700 });
  privatePath(profiles, true);
  const all = new Set([...readdirSync(profiles).map(id => {
    if (!validId(id)) throw Error('Invalid profile directory');
    return join(profiles, id);
  }), ...tokens.values()]);
  // Preserve profiles from revoked invites, and keep backup size bounded.
  if (all.size > maxPlayers) throw Error('Profile capacity exceeded');
  for (const directory of all) {
    // Dangling symlinks still cause mkdir to fail; existing links are rejected.
    if (!existsSync(directory)) mkdirSync(directory, { mode: 0o700 });
    privatePath(directory, true);
    for (const name of ['island.sav', 'island.bak', 'island.lock', 'island.tmp']) {
      const path = join(directory, name);
      try { privatePath(path, false); } catch (e) { if (e.code !== 'ENOENT') throw e; }
      // realpath on a dangling symlink raises ENOENT: explicitly reject it.
      try { if (lstatSync(path).isSymbolicLink()) throw Error('Unsafe profile'); }
      catch (e) { if (e.code !== 'ENOENT') throw e; }
    }
  }
}

export function bucket(capacity, perSecond, now = () => performance.now()) {
  let previous = now(), tokens = capacity;
  return () => {
    const time = now();
    tokens = Math.min(capacity, tokens + Math.max(0, time - previous) * perSecond / 1000);
    previous = time;
    if (tokens < 1) return false;
    tokens--;
    return true;
  };
}
