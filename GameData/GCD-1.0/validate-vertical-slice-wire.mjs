// Local contract fixtures only; no server, auth, database or Unity proof.
import assert from 'node:assert/strict';
import {readFileSync,writeFileSync} from 'node:fs';
import {loadSlice,generate} from '../generate-vertical-slice-dtos.mjs';
import {loadCatalog,manifest} from '../resolve-implementation.mjs';
const spec=loadSlice();
for(const [name,content] of Object.entries(generate(spec)))assert.equal(readFileSync(new URL('../contracts/vertical-slice-v1/'+name,import.meta.url),'utf8'),content,'generated drift '+name);
const equal=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const timestamp=v=>typeof v==='string'&&/^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(?:\.\d{1,3})?Z$/.test(v)&&Number.isFinite(Date.parse(v))&&new Date(v).toISOString().slice(0,19)===v.slice(0,19);
function valid(s,v){
 if(s.oneOf)return s.oneOf.filter(x=>valid(x,v)).length===1;
 if(s.anyOf)return s.anyOf.some(x=>valid(x,v));
 if(s.enum)return s.enum.some(x=>equal(x,v));
 if(s.type==='null')return v===null;
 if(s.type==='boolean')return typeof v==='boolean';
 if(s.type==='integer')return Number.isSafeInteger(v)&&v>=(s.minimum??Number.MIN_SAFE_INTEGER)&&v<=(s.maximum??Number.MAX_SAFE_INTEGER);
 if(s.type==='string')return typeof v==='string'&&[...v].length>=(s.minLength??0)&&[...v].length<=(s.maxLength??Infinity)&&(!s.pattern||new RegExp(s.pattern).test(v))&&(!s.format||(s.format==='date-time'&&timestamp(v)));
 if(s.type==='array')return Array.isArray(v)&&v.length>=(s.minItems??0)&&v.length<=(s.maxItems??Infinity)&&(!s.uniqueItems||new Set(v.map(x=>JSON.stringify(x))).size===v.length)&&v.every(x=>valid(s.items,x));
 if(s.type==='object')return !!v&&typeof v==='object'&&!Array.isArray(v)&&s.required.every(k=>Object.hasOwn(v,k))&&Object.entries(v).every(([k,x])=>Object.hasOwn(s.properties,k)&&valid(s.properties[k],x));
 throw Error('unsupported schema');
}
function sample(s){
 if(s.oneOf||s.anyOf)return sample((s.oneOf??s.anyOf)[0]);
 if(s.enum)return s.enum[0];
 if(s.type==='null')return null;
 if(s.type==='boolean')return true;
 if(s.type==='integer')return s.minimum??0;
 if(s.type==='string')return s.pattern?'12345678-1234-4234-8234-123456789abc':s.format?'2026-12-08T00:00:00Z':'fixture';
 if(s.type==='array')return Array.from({length:s.minItems??0},()=>sample(s.items));
 if(s.type==='object')return Object.fromEntries(s.required.map(k=>[k,sample(s.properties[k])]));
 throw Error('unsupported fixture');
}
// Test-only raw JSON scanner catches decoded duplicate keys before JSON.parse. Not a production HTTP decoder.
function rawParse(s){
 if(typeof s!=='string'||Buffer.byteLength(s)>1048576)throw Error('fixture size');
 let i=0;
 const ws=()=>{while(i<s.length&&/[ \n\r\t]/.test(s[i]))i++;};
 function str(){
  ws();const start=i;if(s[i++]!=='"')throw Error('expected string');
  while(i<s.length){const c=s[i++];if(c==='\\'){i++;continue;}if(c==='"'){const v=JSON.parse(s.slice(start,i));if([...v].some(x=>x.length===1&&x.charCodeAt(0)>=0xd800&&x.charCodeAt(0)<=0xdfff))throw Error('unpaired surrogate');return v;}}
  throw Error('unterminated string');
 }
 function value(depth){
  if(depth>64)throw Error('depth');ws();const c=s[i];
  if(c==='{'){i++;ws();const seen=new Set();if(s[i]==='}'){i++;return;}while(true){const k=str();if(seen.has(k))throw Error('duplicate key');seen.add(k);ws();if(s[i++]!==':')throw Error('colon');value(depth+1);ws();const end=s[i++];if(end==='}')return;if(end!==',')throw Error('comma');}}
  if(c==='['){i++;ws();if(s[i]===']'){i++;return;}while(true){value(depth+1);ws();const end=s[i++];if(end===']')return;if(end!==',')throw Error('comma');}}
  if(c==='"'){str();return;}
  const m=/^(?:true|false|null|-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?)/.exec(s.slice(i));if(!m)throw Error('value');i+=m[0].length;
 }
 value(0);ws();if(i!==s.length)throw Error('trailing data');return JSON.parse(s);
}
let checks=0;
const test=(v,msg)=>{assert.ok(v,msg);checks++;};
test(Object.keys(spec.endpoints).length===30,'30 operations');
test(spec.scope.core.length===24&&spec.scope.companion.length===6,'slice vs companion');
const plan=JSON.parse(readFileSync(new URL('../design/vertical-slice-wire-v1.json',import.meta.url)));const fixtures=[];
const pascal=s=>s.split(/[^a-zA-Z0-9]+/).filter(Boolean).map(x=>x[0].toUpperCase()+x.slice(1)).join('');
const actions=loadCatalog('screen_actions',{role:'contract'}).data;
const errors=new Set(loadCatalog('error_catalog',{role:'contract'}).data.map(x=>x.id));
for(const [endpoint,e] of Object.entries(spec.endpoints)){
 if(!endpoint.startsWith('session.')&&!Object.hasOwn(plan.tutorial,endpoint)&&!plan.p1_companion_proposals.includes(endpoint))test(actions.some(x=>x.endpoint===endpoint&&x.feature==='P1'),'pinned action '+endpoint);
 if(Object.hasOwn(plan.tutorial,endpoint)||plan.p1_companion_proposals.includes(endpoint))test(!actions.some(x=>x.endpoint===endpoint),'local contract only '+endpoint);
 const req=sample(e.request);fixtures.push({type:pascal(endpoint)+'Request',value:req});test(valid(e.request,rawParse(JSON.stringify(req))),'request '+endpoint);
 test(!valid(e.request,{...req,owner_id:'foreign'}),'no client owner '+endpoint);
 if(Object.hasOwn(req,'request_id'))test(!valid(e.request,{...req,request_id:'00000000-0000-0000-0000-000000000000'}),'nonzero uuid');
 for(const b of e.response.oneOf){
  const v=sample(b);fixtures.push({type:pascal(endpoint)+'Response'+pascal(v.status),value:v});test(valid(e.response,rawParse(JSON.stringify(v))),'response '+endpoint+' '+v.status);
  test(!valid(e.response,{...v,seed:'secret'}),'no seed');
  if(b.properties.error_code)for(const code of b.properties.error_code.enum)test(errors.has(code),'pinned error '+code);
 }
}
for(const s of ['{"x":1,"x":2}','{"x":1,"\\u0078":2}','{"a":{"x":1,"x":2}}','{"x":1,}','[1,]','{"x":"\\ud800"}','{}{}']){assert.throws(()=>rawParse(s));checks++;}
for(const v of ['2026-02-30T00:00:00Z','2026-12-08T24:00:00Z','2026-12-08T00:00:00+07:00'])test(!timestamp(v),'invalid UTC');
test(timestamp('2026-12-08T00:00:00.123Z'),'valid UTC');
const takeover=spec.endpoints['session.takeover'];const req=sample(takeover.request);
test(!valid(takeover.request,{...req,confirm:false}),'no implicit takeover');
const battle=spec.endpoints['battle.resolve'];const b=sample(battle.request);
test(!valid(battle.request,{...b,payload:{...b.payload,stage_id:'PVE_005'}}),'slice stage cap');
test(!valid(battle.request,{...b,payload:{...b.payload,seed:1}}),'no seed');
test(!valid(battle.response,{status:'pending',request_id:b.request_id,battle_id:'b',retry_after_ms:0}),'positive retry');
const stages=loadCatalog('pve_stages').data;
test(stages[0].recommended_age==='juvenile','do not bypass first battle age');
const tutorials=loadCatalog('tutorial_steps').data.filter(x=>x.section==='mandatory');
test(tutorials.length===11,'tutorial scope');
test(tutorials.find(x=>x.id==='TUT_010').structured.cost.food===50,'tutorial first feed');
test(tutorials.find(x=>x.id==='TUT_006').structured.reward.dragon_species_id==='DRG_001','starter');
test(!manifest.deployment_allowed&&!spec.production_allowed,'no deployment');
test(plan.tutorial_mapping.length===11,'all mandatory steps mapped');
for(const [i,t] of tutorials.entries()){
 const m=plan.tutorial_mapping[i];test(m.id===t.id&&m.endpoint===t.structured.action&&m.event===t.structured.completion_event&&m.previous_event===t.structured.previous_event&&m.once_key===t.structured.server_once_key,'exact mapping '+t.id);
 test(Object.hasOwn(spec.endpoints,m.endpoint),'typed step '+t.id);
}
for(const name of ['region.profile_confirm','tutorial.find_egg','tutorial.build_farm','tutorial.complete']){
 const e=spec.endpoints[name];const v=sample(e.request);
 test(Object.keys(v.payload).length===0,'server derived payload '+name);
 test(!valid(e.request,{...v,payload:{grant:999}}),'no client grant '+name);
}
const feed=spec.endpoints['tutorial.feed'];const first=sample(feed.response.oneOf[0]);
test(first.result.consumed_food===50&&first.result.level===2&&first.result.age==='baby','fixed first feed');
test(!valid(feed.response,{...first,result:{...first.result,level:3}}),'no extra level');
test(valid(feed.response,{...first,result:{...first.result,age:'juvenile'}}),'settled age is not forced back to baby');
test(!valid(feed.request,{...sample(feed.request),payload:{dragon_id:'d',food_qty:0}}),'no client first feed quantity');
test(spec.endpoints['tutorial.hatch_complete'].response.oneOf[0].properties.result.properties.species_id.enum[0]==='DRG_001','fixed hatch species');
test(spec.endpoints['tutorial.build_farm'].response.oneOf[0].properties.result.properties.initial_buffer_food.enum[0]===200,'fixed farm buffer');
if(process.argv[2]==='--fixtures'&&process.argv[3])writeFileSync(process.argv[3],JSON.stringify(fixtures,null,2)+'\n');
console.log(JSON.stringify({status:'offline_shape_checks',operations:30,checks,generated_drift:false,blocked_tutorial_mapping:tutorials.filter(x=>!Object.hasOwn(spec.endpoints,x.structured.action)).map(x=>x.id),companion:6,limits:'Fixture shape and strict raw scanner checks only; no live decoder, authentication, semantic admission, database or Unity tests.'}));
