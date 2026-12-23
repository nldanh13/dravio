// Design-only P1 localization packs. No runtime permission or gameplay changes.
import {readFileSync} from 'node:fs';
import {createHash} from 'node:crypto';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
import assert from 'node:assert/strict';
import {loadCatalog,manifest} from './resolve-implementation.mjs';
const spec=JSON.parse(readFileSync(new URL('./localization/p1-player-facing-vi-en-v2.json',import.meta.url),'utf8'));
const names=['resources','buildings','pve_stages','enemies','equipment','recipes','ui_screens','screen_actions','tutorial_steps','achievements'];
const legacy=(pack)=>JSON.parse(execFileSync(process.execPath,[fileURLToPath(new URL('./project-core-localization.mjs',import.meta.url)),pack],{encoding:'utf8'})).data;
const fields={resources:['name'],buildings:['name'],pve_stages:['name','description'],enemies:['name','behavior_description'],equipment:['name','description'],recipes:['name'],ui_screens:['name'],screen_actions:['label'],tutorial_steps:['name'],achievements:['name','description']};
const index=legacy('keys'),seen=new Set(),locale={vi:legacy('vi'),en:legacy('en')};
for(const table of names){
 const row=manifest.catalogs.find(x=>x.path===manifest.lookup[table]);
 assert.equal(row.git_blob_sha,spec.source_blob_shas[table],'Pinned localization drift '+table);
 const rows=loadCatalog(table,{role:row.role}).data.filter(x=>!x.feature||x.feature==='P1');
 assert.equal(Object.keys(spec.keys[table]).length,rows.length);
 index[table]=rows.map(x=>{
  const keys=spec.keys[table][x.id];assert.ok(keys,'Missing '+x.id);
  const required=[...fields[table]];
  if(table==='recipes'&&x.description_vi)required.push('description');
  if(table==='achievements'&&typeof x.title==='string'&&x.title.trim())required.push('title');
  if(table==='tutorial_steps'&&['TUT_001','TUT_002','TUT_003','TUT_005','TUT_006','TUT_008','TUT_009','TUT_010','TUT_011'].includes(x.id))required.push('hint');
  assert.deepEqual(Object.keys(keys).sort(),required.map(f=>f+'_key').sort(),'Field coverage '+x.id);
  for(const f of required){
   const k=keys[f+'_key'];assert.equal(k,table+'.'+x.id+'.'+f);assert.ok(!seen.has(k)&&!Object.hasOwn(locale.vi,k));seen.add(k);
   const source=table==='tutorial_steps'&&f==='name'?x.fields[0]:f==='title'?x.title:x[f+'_vi'];
   if(!(table==='tutorial_steps'&&f==='hint'))assert.equal(spec.locales.vi[k],source,'Source text drift '+k);
   for(const l of ['en','vi']){assert.ok(typeof spec.locales[l][k]==='string'&&spec.locales[l][k].trim(),'Missing '+l+' '+k);locale[l][k]=spec.locales[l][k];}
  }
  if(table==='achievements'&&x.id<='ACH_050'){
   const d=spec.locales.en[keys.description_key];
   assert.ok((d.match(/\d+/g)??[]).some(v=>Number(v)===x.threshold),'Achievement threshold copy drift '+x.id);
  }
  return {id:x.id,...keys};
 });
}
for(const l of ['vi','en'])assert.deepEqual(Object.keys(spec.locales[l]).sort(),[...seen].sort(),'Orphan/missing key '+l);
// Additional authored item descriptions; source pins prevent silent copy drift.
const detailPack=JSON.parse(readFileSync(new URL('./localization/p1-item-details-vi-en-v3.json',import.meta.url),'utf8'));
const storyPack=JSON.parse(readFileSync(new URL('./localization/gated-story-vi-en-v1.json',import.meta.url),'utf8'));
for(const [table,sha] of Object.entries(detailPack.source_blob_shas)){
 const pin=manifest.catalogs.find(x=>x.path===manifest.lookup[table]);assert.equal(pin.git_blob_sha,sha,'Item description source drift '+table);
}
const details=loadCatalog('item_details').data.filter(x=>x.feature==='P1');
assert.equal(Object.keys(detailPack.keys.item_details).length,details.length);
const detailSeen=new Set();
index.item_details=details.map(row=>{
 const k='item_details.'+row.id+'.description';
 assert.deepEqual(detailPack.keys.item_details[row.id],{description_key:k});
 assert.ok(!detailSeen.has(k)&&!Object.hasOwn(locale.vi,k));detailSeen.add(k);
 for(const l of ['vi','en']){assert.ok(typeof detailPack.locales[l][k]==='string'&&detailPack.locales[l][k].trim());locale[l][k]=detailPack.locales[l][k];}
 return {id:row.id,description_key:k};
});
for(const l of ['vi','en'])assert.deepEqual(Object.keys(detailPack.locales[l]).sort(),[...detailSeen].sort(),'Item localization coverage');
for(const [table,sha] of Object.entries(storyPack.source_blob_shas)){
 const pin=manifest.catalogs.find(x=>x.path.endsWith('/'+table+'.json'));
 assert.equal(pin.role,'gated_design','Story promotion needs explicit review');assert.equal(pin.git_blob_sha,sha,'Story source drift '+table);
}
const storySeen=new Set();
for(const [table,rows] of Object.entries(storyPack.keys)){
 assert.ok(['story_chapters','story_quests'].includes(table));
 for(const [id,keys] of Object.entries(rows)){
  const expected=table==='story_chapters'?['name','npc_name','summary']:['name','description','npc_name','dialogue_start','dialogue_complete','dialogue_companion'];
  assert.deepEqual(Object.keys(keys).sort(),expected.map(f=>f+'_key').sort());
  for(const f of expected){const k=keys[f+'_key'];assert.equal(k,table+'.'+id+'.'+f);assert.ok(!storySeen.has(k)&&!Object.hasOwn(locale.vi,k));storySeen.add(k);for(const l of ['vi','en'])assert.ok(typeof storyPack.locales[l][k]==='string'&&storyPack.locales[l][k].trim());}
 }
}
assert.equal(Object.keys(storyPack.keys.story_chapters).length,5);assert.equal(Object.keys(storyPack.keys.story_quests).length,25);
for(const l of ['vi','en'])assert.deepEqual(Object.keys(storyPack.locales[l]).sort(),[...storySeen].sort(),'Gated story localization coverage');

// UI copy and all catalog error translations share the same atomic bundle. Copy does not grant feature access.
const ui=JSON.parse(readFileSync(new URL('./localization/ui-copy-and-errors-vi-en-v1.json',import.meta.url),'utf8'));
assert.equal(ui.production_allowed,false);
const errPin=manifest.catalogs.find(x=>x.path===manifest.lookup.error_catalog);
assert.equal(ui.source_blob_shas.error_catalog,errPin.git_blob_sha);
const err=loadCatalog('error_catalog',{role:'contract'}).data;
assert.equal(ui.error_messages.length,err.length);
const uiSeen=new Set();
const addUI=(k,vi,en)=>{assert.ok(typeof k==='string'&&k&&!Object.hasOwn(locale.vi,k)&&!uiSeen.has(k),'UI duplicate '+k);for(const s of [vi,en])assert.ok(typeof s==='string'&&s.trim(),'UI missing copy '+k);const params=s=>[...s.matchAll(/\{([a-zA-Z0-9_]+)\}/g)].map(m=>m[1]).sort();assert.deepEqual(params(vi),params(en),'UI placeholder parity '+k);uiSeen.add(k);locale.vi[k]=vi;locale.en[k]=en;};
index.error_catalog=err.map(x=>{
 const a=ui.error_messages.find(y=>y.id===x.id);assert.ok(a,'Missing error '+x.id);
 for(const field of ['message_key','message_vi','message_en','recovery','parameter_keys'])assert.deepEqual(a[field],x[field],'Error source drift '+x.id+' '+field);
 assert.equal(a.cta_key,'error.'+x.id+'.cta');
 addUI(a.message_key,a.message_vi,a.message_en);addUI(a.cta_key,a.cta_vi,a.cta_en);
 return {id:x.id,message_key:a.message_key,cta_key:a.cta_key};
});
index.ui_copy=Object.values(ui.common_ui).flat().filter(x=>x.feature!=='P2').map(x=>{addUI(x.key,x.vi,x.en);return {id:x.key,text_key:x.key};});
const gatedUI=Object.values(ui.common_ui).flat().filter(x=>x.feature==='P2');assert(gatedUI.every(x=>x.enabled_in_p1===false&&!Object.hasOwn(locale.vi,x.key)));

const summary={ui_copy_records:index.ui_copy.length,error_records:index.error_catalog.length,ui_error_keys:uiSeen.size,gated_ui_keys:gatedUI.length,records:Object.values(index).reduce((a,x)=>a+x.length,0),keys:Object.keys(locale.en).length,additional_records:Object.values(spec.keys).reduce((a,x)=>a+Object.keys(x).length,0),additional_keys:seen.size,item_detail_records:details.length,gated_story_records:30,gated_story_keys:storySeen.size,status:'draft_native_lqa_required',production_allowed:false};
assert.deepEqual(Object.keys(locale.en).sort(),Object.keys(locale.vi).sort());
const pack=process.argv[2];
if(!['keys','en','vi','check'].includes(pack)||process.argv.length!==3)throw Error('Use node GameData/project-p1-localization.mjs keys|en|vi|check');
const data=pack==='keys'?index:pack==='check'?summary:locale[pack];
const bundle_id=createHash('sha256').update(JSON.stringify({schema:4,index,locale})).digest('hex');
const version=createHash('sha256').update(JSON.stringify({schema:4,pack,bundle_id,data})).digest('hex');
console.log(JSON.stringify({schema:4,pack,bundle_id,version,data}));
