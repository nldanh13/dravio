// Read-only audit. The frozen pack itself is draft_native_lqa_required.
import assert from 'node:assert/strict';
import {readFileSync,readdirSync,writeFileSync} from 'node:fs';
import {dirname,resolve,relative} from 'node:path';
import {fileURLToPath} from 'node:url';
const tools=dirname(fileURLToPath(import.meta.url)), root=resolve(tools,'../..');
const source='GameData/localization/ui-copy-and-errors-vi-en-v1.json';
const pack=JSON.parse(readFileSync(resolve(root,source),'utf8'));
assert.equal(pack.status,'draft_native_lqa_required'); assert.equal(pack.production_allowed,false);
const pinned=new Map(), table=new Map();
function register(map,key,vi,en){
 assert.ok(typeof key==='string' && typeof vi==='string' && typeof en==='string' && vi.length && en.length,'Invalid localization row');
 assert.ok(!map.has(key),'Duplicate key: '+key);map.set(key,[vi,en]);
}
for(const rows of Object.values(pack.common_ui))for(const x of rows)register(pinned,x.key,x.vi,x.en);
for(const x of pack.error_messages){
 register(pinned,x.message_key,x.message_vi,x.message_en);
 if(x.cta_key)register(pinned,x.cta_key,x.cta_vi,x.cta_en);
}
const code=readFileSync(resolve(root,'Client/Assets/_Project/Core/Text/UiStrings.cs'),'utf8');
const row=/^\s*add\(("(?:[^"\\]|\\.)*"), ("(?:[^"\\]|\\.)*"), ("(?:[^"\\]|\\.)*")\);\s*$/;
const params=s=>[...new Set([...s.matchAll(/\{([a-zA-Z0-9_]+)\}/g)].map(m=>m[1]))].sort();
for(const line of code.split(/\r?\n/)){
 if(!/^\s*add\(/.test(line))continue;
 const m=line.match(row);assert.ok(m,'Unsupported UiStrings registration; review parser');
 const [key,vi,en]=m.slice(1).map(JSON.parse);
 register(table,key,vi,en);
 assert.deepEqual(params(vi),params(en),'VI/EN parameter mismatch: '+key);
}
const matched=[],draft=[],different=[];
for(const [key,values] of table){
 if(!pinned.has(key))draft.push(key);
 else if(JSON.stringify(values)===JSON.stringify(pinned.get(key)))matched.push(key);
 else different.push(key);
}
const actions=JSON.parse(readFileSync(resolve(root,'GameData/GCD-1.0/screen_actions.json'),'utf8')).data;
const endpoints=JSON.parse(readFileSync(resolve(root,'GameData/contracts/vertical-slice-v1/schema.json'),'utf8')).endpoints;
const missingWire=actions.filter(x=>x.feature==='P1'&&x.endpoint&&!Object.hasOwn(endpoints,x.endpoint))
 .map(x=>({id:x.id,screen:x.screen_id,endpoint:x.endpoint})).sort((a,b)=>a.id<b.id?-1:a.id>b.id?1:0);
const inventory={source,pack_status:pack.status,production_allowed:pack.production_allowed,
 matched_pack_needs_native_lqa:matched.sort(),client_only_draft:draft.sort(),different_from_pack_needs_review:different.sort(),
 pack_keys_not_registered:[...pinned.keys()].filter(k=>!table.has(k)).sort(),p1_missing_wire_actions:missingWire};
const target=resolve(tools,'lqa-key-inventory.json');
if(process.argv.includes('--write'))writeFileSync(target,JSON.stringify(inventory,null,2)+'\n');
else assert.deepEqual(JSON.parse(readFileSync(target,'utf8')),inventory,'LQA inventory changed; review and regenerate');
const missing=[],dynamic=[],literal=new Set();
const project=resolve(root,'Client/Assets/_Project');
function scan(dir){
 for(const e of readdirSync(dir,{withFileTypes:true})){
  const p=resolve(dir,e.name);
  if(e.isDirectory()){if(e.name!=='Tests')scan(p);continue;}
  if(!e.name.endsWith('.cs')||e.name==='UiStrings.cs')continue;
  const lines=readFileSync(p,'utf8').split(/\r?\n/);
  for(let i=0;i<lines.length;i++){
   for(const m of lines[i].matchAll(/\bLoc\.(?:Get|Format)\s*\(\s*("(?:[^"\\]|\\.)*"|[^,\)]+)/g)){
    const tail=lines[i].slice(m.index+m[0].length).trimStart();
    if(m[1].startsWith('"')&&(tail.startsWith(',')||tail.startsWith(')'))){
     const key=JSON.parse(m[1]);literal.add(key);
     if(!table.has(key))missing.push({key,path:relative(project,p),line:i+1});
    }else dynamic.push({path:relative(project,p),line:i+1});
   }
  }
 }
}
for(const folder of ['Core','Domain','UI','App'])scan(resolve(project,folder));
console.log(JSON.stringify({status:'PASS',registered:table.size,pack:pinned.size,matched:matched.length,client_draft:draft.length,
 differs:different.length,pack_unregistered:inventory.pack_keys_not_registered.length,static_literal_keys:literal.size,
 unresolved_literal_sites:missing.length,dynamic_sites:dynamic.length,p1_missing_wire_actions:missingWire.length,production_allowed:false}));
if(process.argv.includes('--report'))console.log(JSON.stringify({missing,dynamic},null,2));
// Audit deliberately reports rather than silently changes unreviewed copy.
