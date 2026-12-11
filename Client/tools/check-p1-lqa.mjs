// Read-only review; no writes to GameData or runtime route projection.
import assert from 'node:assert/strict';
import {readFileSync, readdirSync, writeFileSync} from 'node:fs';
import {dirname, resolve, relative} from 'node:path';
import {fileURLToPath} from 'node:url';
const root = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
const read = p => readFileSync(resolve(root,p),'utf8');
const json = p => JSON.parse(read(p));
const pack = json('GameData/localization/ui-copy-and-errors-vi-en-v1.json');
const pinned = new Map();
for (const row of [...Object.values(pack.common_ui).flat(),
  ...pack.error_messages.flatMap(e => [
    {key:e.message_key,vi:e.message_vi,en:e.message_en},
    {key:e.cta_key,vi:e.cta_vi,en:e.cta_en}
  ])]) {
  if (!row.key) continue;
  assert.equal(typeof row.vi,'string',row.key);
  assert.equal(typeof row.en,'string',row.key);
  if (pinned.has(row.key)) assert.deepEqual(pinned.get(row.key),[row.vi,row.en],row.key);
  pinned.set(row.key,[row.vi,row.en]);
}
const source = read('Client/Assets/_Project/Core/Text/UiStrings.cs');
const pattern = /^(\s*add\()("(?:\\.|[^"\\])*"),\s*("(?:\\.|[^"\\])*"),\s*("(?:\\.|[^"\\])*")(\);)$/gm;
const rows = new Map();
for (const m of source.matchAll(pattern)) {
  const [key,vi,en] = m.slice(2,5).map(x=>JSON.parse(x));
  assert(!rows.has(key),'Duplicate registration: '+key);
  assert(vi.trim() && en.trim(),'Empty copy: '+key);
  rows.set(key,[vi,en]);
  if (pinned.has(key)) assert.deepEqual([vi,en],pinned.get(key),'Pinned copy drift: '+key);
}
assert.equal(rows.size,source.split(/\r?\n/).filter(l=>/^\s*add\(/.test(l)).length,'Unparsed registration');
const actions = json('GameData/GCD-1.0/screen_actions.json').data;
const schema = json('GameData/contracts/vertical-slice-v1/schema.json').endpoints;
const sort = (a,b)=>a<b?-1:a>b?1:0;
const report = {
  pack_status:pack.status, production_allowed:pack.production_allowed, registered_keys:rows.size,
  pack_overlap_keys:[...rows.keys()].filter(k=>pinned.has(k)).sort(sort),
  client_only_draft_keys:[...rows.keys()].filter(k=>!pinned.has(k)).sort(sort),
  p1_missing_wire_actions:actions.filter(x=>x.feature==='P1'&&x.endpoint&&!Object.hasOwn(schema,x.endpoint))
    .map(x=>({id:x.id,screen:x.screen_id,endpoint:x.endpoint})).sort((a,b)=>sort(a.id,b.id))
};
const target = resolve(root,'Client/tools/p1-lqa-inventory.json');
if(process.argv.includes('--write')) writeFileSync(target,JSON.stringify(report,null,2)+'\n');
else assert.deepEqual(report,JSON.parse(readFileSync(target,'utf8')),'LQA inventory stale; review before regenerating');
// Literal call-site audit (dynamic keys and hard-coded copy still require LQA).
const missing = [];
function walk(dir) {
  for(const entry of readdirSync(dir,{withFileTypes:true})) {
    const path = resolve(dir,entry.name);
    if(entry.isDirectory()) walk(path);
    else if(entry.name.endsWith('.cs')) {
      const content = readFileSync(path,'utf8');
      for(const m of content.matchAll(/\bLoc\.(?:Get|Format)\(\s*"([^"]+)"\s*[,)]/g))
        if(!rows.has(m[1])) missing.push({path:relative(root,path),key:m[1]});
    }
  }
}
for(const dir of ['App','UI','Domain']) walk(resolve(root,'Client/Assets/_Project',dir));
console.log(JSON.stringify({status:'PASS',registered:rows.size,pack_overlap:report.pack_overlap_keys.length,
  client_only_drafts:report.client_only_draft_keys.length,missing_wire_actions:report.p1_missing_wire_actions.length,
  literal_unregistered_candidates:missing},null,2));
