import { test } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, mkdirSync, writeFileSync, readFileSync, rmSync, symlinkSync } from 'node:fs';
import { randomBytes } from 'node:crypto';
import { join } from 'node:path';
import { tmpdir } from 'node:os';
import { bucket, exclusive, hash, roster, validateProfiles } from '../staging.mjs';
import { backup, restore } from '../staging-backup.mjs';

test('closed roster rejects duplicate/unknown keys, path injection and public permissions', { skip: process.platform === 'win32' }, t => {
  const parent = mkdtempSync(join(tmpdir(), 'alpha-policy-'));
  t.after(() => rmSync(parent, { recursive: true, force: true }));
  const root = join(parent, 'live');
  mkdirSync(root, { mode: 0o700 });
  const file = join(root, 'invites.json');
  const a = { id: 'tester-a', sha256: hash(randomBytes(32)) };
  const b = { id: 'tester-b', sha256: hash(randomBytes(32)) };
  const set = rows => writeFileSync(file, JSON.stringify(rows), { mode: 0o600 });
  for (const bad of [[], [a, a], [a, {...b, sha256: a.sha256}], [{...a,id:'../escape'}], [{...a, token:'x'}], Array.from({length:51},(_,i)=>({...a,id:'a'+i}))]) {
    set(bad); assert.throws(() => roster(root));
  }
  set([a,b]);
  const list = roster(root);
  assert.equal(list.size,2);
  validateProfiles(root,list);
  if (process.platform !== 'win32') {
    symlinkSync(join(parent,'missing'),join(root,'profiles','tester-a','island.sav'));
    assert.throws(() => validateProfiles(root,list));
  }
});

test('bounded bucket recovers on monotonic time; backup refuses live writer, corruption and overwrite', { skip: process.platform === 'win32' }, t => {
  let time = 10;
  const take = bucket(2,1,()=>time);
  assert.ok(take()); assert.ok(take()); assert.ok(!take());
  time += 1000; assert.ok(take()); assert.ok(!take());
  const parent = mkdtempSync(join(tmpdir(),'alpha-backup-'));
  t.after(() => rmSync(parent,{recursive:true,force:true}));
  const root = join(parent,'live'), archive = join(parent,'archive'), recovered = join(parent,'recovered');
  mkdirSync(root,{mode:0o700});
  writeFileSync(join(root,'invites.json'),JSON.stringify([{id:'tester',sha256:hash(randomBytes(32))}]),{mode:0o600});
  validateProfiles(root,roster(root));
  const directory = join(root,'profiles','tester');
  const data = randomBytes(32), header = Buffer.alloc(40);
  header.writeUInt32LE(0x31495344); header.writeInt32LE(data.length,4);
  Buffer.from(hash(data),'hex').copy(header,8);
  const save = Buffer.concat([header,data]);
  for (const name of ['island.sav','island.bak']) writeFileSync(join(directory,name),save,{mode:0o600});
  writeFileSync(join(directory,'island.lock'),Buffer.from([1]),{mode:0o600});
  const unlock = exclusive(root);
  assert.throws(()=>backup(root,archive));
  unlock();
  assert.deepEqual(backup(root,archive),{files:4,profiles:1});
  assert.throws(()=>backup(root,archive));
  assert.deepEqual(restore(archive,recovered),{files:4,profiles:1});
  assert.deepEqual(readFileSync(join(recovered,'profiles','tester','island.sav')),save);
  assert.throws(()=>restore(archive,recovered));
  writeFileSync(join(archive,'profiles','tester','island.sav'),Buffer.from('broken'));
  assert.throws(()=>restore(archive,join(parent,'broken')));
});
