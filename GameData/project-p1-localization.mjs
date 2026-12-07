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
const summary={records:Object.values(index).reduce((a,x)=>a+x.length,0),keys:Object.keys(locale.en).length,additional_records:Object.values(spec.keys).reduce((a,x)=>a+Object.keys(x).length,0),additional_keys:seen.size,status:'draft_native_lqa_required',production_allowed:false};
assert.deepEqual(Object.keys(locale.en).sort(),Object.keys(locale.vi).sort());
const pack=process.argv[2];
if(!['keys','en','vi','check'].includes(pack)||process.argv.length!==3)throw Error('Use node GameData/project-p1-localization.mjs keys|en|vi|check');
const data=pack==='keys'?index:pack==='check'?summary:locale[pack];
const version=createHash('sha256').update(JSON.stringify({schema:2,pack,data})).digest('hex');
console.log(JSON.stringify({schema:2,pack,version,data}));
