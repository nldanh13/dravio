// Design-time keyed localization view. Uses pinned catalog resolver; never exposes gameplay fields.
import {readFileSync} from 'node:fs';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';
import {loadCatalog,manifest} from './resolve-implementation.mjs';
const spec=JSON.parse(readFileSync(new URL('./localization/core-vi-en-v1.json',import.meta.url),'utf8'));
const fields={dragons:['name','species_combat_niche'],skills:['name','description'],quests:['name','description'],items:['name']};
export function project(){
 const index={},seen=new Set();
 for(const [table,names] of Object.entries(fields)){
  const source=manifest.catalogs.find(x=>x.path===manifest.lookup[table]);
  assert.equal(spec.source_blob_shas[table],source.git_blob_sha,'Localization source drift: '+table);
  const rows=loadCatalog(table).data;
  assert.equal(Object.keys(spec.keys[table]).length,rows.length);
  index[table]=rows.map(row=>{
   const keys=spec.keys[table][row.id];assert.ok(keys);
   assert.deepEqual(Object.keys(keys).sort(),names.map(n=>n+'_key').sort());
   for(const n of names){
    const k=keys[n+'_key'];assert.equal(k,table+'.'+row.id+'.'+n);assert.ok(!seen.has(k));seen.add(k);
    assert.equal(spec.locales.vi[k],row[n+'_vi'],'Vietnamese source drift '+k);
    assert.ok(typeof spec.locales.en[k]==='string'&&spec.locales.en[k].trim().length>0,'Missing English '+k);
   }
   return {id:row.id,...keys};
  });
 }
 for(const locale of ['vi','en'])assert.deepEqual(Object.keys(spec.locales[locale]).sort(),[...seen].sort(),'Missing or orphan locale key '+locale);
 const skillNames=spec.locales.en;
 for(const item of loadCatalog('items').data.filter(x=>x.kind==='skill_scroll')){
  assert.equal(skillNames['items.'+item.id+'.name'],skillNames['skills.'+item.learn_skill_id+'.name']+' Scroll','Scroll naming drift');
 }
 for(const q of loadCatalog('quests').data){
  const d=spec.locales.en['quests.'+q.id+'.description'];
  const tokens=d.match(/\d[\d,]*/g)??[];
  assert.ok(tokens.some(t=>Number(t.replaceAll(',',''))===q.threshold),'Quest threshold copy drift '+q.id);
  if(q.reward.egg_species_id)assert.ok(d.includes(skillNames['dragons.'+q.reward.egg_species_id+'.name']),'Quest species copy drift');
 }
 return index;
}
const pack=process.argv[2];
const index=project();
if(!['keys','en','vi','check'].includes(pack)||process.argv.length!==3)throw Error('Use node GameData/project-core-localization.mjs keys|en|vi|check');
const data=pack==='keys'?index:pack==='check'?{records:Object.values(index).reduce((a,x)=>a+x.length,0),keys:Object.keys(spec.locales.en).length,coverage:{en:1,vi:1},status:spec.status,production_allowed:false}:spec.locales[pack];
const version=createHash('sha256').update(JSON.stringify({schema:1,pack,data})).digest('hex');
console.log(JSON.stringify({schema:1,pack,version,data}));
