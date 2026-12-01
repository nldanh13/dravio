import { readFileSync } from 'node:fs';
import { createHash } from 'node:crypto';
import assert from 'node:assert/strict';
const root = new URL('../../docs/online/sql/', import.meta.url);
const manifest = JSON.parse(readFileSync(new URL('MANIFEST.json', root), 'utf8'));
assert.ok(Array.isArray(manifest) && manifest.length >= 13, 'Missing baseline migrations');
let prev = '';
const paths = new Set();
for (const m of manifest) {
  assert.match(m.version, /^\d{14}$/);
  assert.ok(m.version > prev, 'Migrations must be in strictly increasing order');
  assert.match(m.path, /^\d{14}_[a-z0-9_]+\.sql$/);
  assert.ok(m.path.startsWith(m.version + '_') && !paths.has(m.path), 'Invalid or duplicate file');
  assert.match(m.md5, /^[a-f0-9]{32}$/);
  const sql = readFileSync(new URL(m.path, root), 'utf8');
  assert.equal([...sql].length, m.chars, m.path + ': character count mismatch');
  assert.equal(createHash('md5').update(sql, 'utf8').digest('hex'), m.md5, m.path + ': checksum mismatch');
  prev = m.version;
  paths.add(m.path);
}
console.log('Verified ' + manifest.length + ' archived migration files. No SQL executed.');
