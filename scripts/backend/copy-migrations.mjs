import { readFileSync, mkdirSync, copyFileSync, existsSync } from 'node:fs';
import { resolve, basename } from 'node:path';
import assert from 'node:assert/strict';
const target=resolve(process.argv[2]??'.');
assert.ok(basename(target).startsWith('dravio-replay-'),'Use a new isolated dravio-replay-* directory');
const dir=resolve(target,'supabase','migrations');
assert.ok(!existsSync(dir)||readFileSync(resolve(target,'supabase','config.toml'),'utf8').length>0,'Initialize local project first');
mkdirSync(dir,{recursive:true});
const manifest=JSON.parse(readFileSync(new URL('../../docs/online/sql/MANIFEST.json',import.meta.url),'utf8'));
for(const m of manifest){
  assert.match(m.path,/^\d{14}_[a-z0-9_]+\.sql$/);
  const destination=resolve(dir,m.path);
  assert.ok(!existsSync(destination),'Migration destination must be fresh');
  copyFileSync(new URL('../../docs/online/sql/'+m.path,import.meta.url),destination);
}
console.log('Copied '+manifest.length+' archived migrations to isolated local project.');
