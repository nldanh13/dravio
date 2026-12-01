// Real Auth / REST integration, restricted to disposable localhost stack.
import assert from 'node:assert/strict';
import { randomUUID, randomBytes } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { fixtureClock } from './fixture-clock.mjs';
import { lifecycle } from './local-lifecycle.mjs';
const config=JSON.parse(readFileSync(process.argv[2],'utf8'));
const base=config.API_URL;
assert.ok(base==='http://127.0.0.1:54321'||base==='http://localhost:54321','Refusing non-local URL');
const key=config.PUBLISHABLE_KEY??config.ANON_KEY;
const admin=config.SECRET_KEY??config.SERVICE_ROLE_KEY;
assert.ok(typeof key==='string'&&key.length>20&&typeof admin==='string'&&admin.length>20,'Missing local keys');
const ids=[],tokens=[];
let calls=0;
async function request(path,{body={},token,adminMode=false,method='POST',denied=false}={}){
  const headers={apikey:adminMode?admin:key,'Content-Type':'application/json'};
  if(token)headers.Authorization='Bearer '+token;
  else if(adminMode&&admin.split('.').length===3)headers.Authorization='Bearer '+admin;
  else if(!adminMode&&key.split('.').length===3)headers.Authorization='Bearer '+key;
  const res=await fetch(base+path,{method,headers,body:method==='DELETE'?undefined:JSON.stringify(body),redirect:'error',signal:AbortSignal.timeout(12000)});
  calls++;
  if(denied){assert.ok([401,403,404].includes(res.status),'Expected access denial: '+path+' HTTP '+res.status);return null;}
  assert.ok(res.ok,path+' HTTP '+res.status);
  const raw=await res.text();
  return raw?JSON.parse(raw):null;
}
async function newUser(){
  const email='dravio-local-'+randomUUID()+'@example.com',password=randomBytes(24).toString('hex');
  const r=await request('/auth/v1/admin/users',{adminMode:true,body:{email,password,email_confirm:true}});
  assert.match(r.id,/^[0-9a-f-]{36}$/i);ids.push(r.id);
  return {email,password};
}
async function login(a){
  const r=await request('/auth/v1/token?grant_type=password',{body:a});
  assert.ok(r.access_token&&r.refresh_token,'Auth did not issue a session');tokens.push(r.access_token);
  return r.access_token;
}
const rpc=(op,token,body={},denied=false)=>request('/rest/v1/rpc/dravio_'+op,{token,body,denied});
async function open(token,g){
  const w=await rpc('world_open_v5',token,{p_generation:g});
  assert.equal(w.status,'ready');return w;
}
async function claimNew(t){
  const s=await rpc('play_status',t);
  assert.equal(s.status,'available');
  const r=await rpc('play_claim',t,{p_expected:s.generation});
  assert.equal(r.status,'active');return r.generation;
}
async function wave(items){
  const r=await Promise.allSettled(items);
  const failed=r.find(x=>x.status==='rejected');
  if(failed)throw failed.reason;
  return r.map(x=>x.value);
}
let failed=false;
try{
  await rpc('play_status',undefined,{},true);
  const a=await newUser(),other=await newUser();
  const t=await login(a),foreign=await login(other);
  const g=await claimNew(t),fg=await claimNew(foreign);
  const initial=await open(t,g),independent=await open(foreign,fg);
  assert.equal(initial.gold_micro,150000000);assert.equal(independent.gold_micro,150000000);
  assert.equal(initial.dragons.length,1);assert.notEqual(initial.dragons[0].id,independent.dragons[0].id);
  const d=initial.dragons[0];
  const foreignResult=await rpc('dragon_rename',foreign,{p_generation:fg,p_dragon:d.id,p_expected:d.revision,p_request:randomUUID(),p_name:'No'});
  assert.equal(foreignResult.status,'not_found');
  const renamed=await rpc('dragon_rename',t,{p_generation:g,p_dragon:d.id,p_expected:d.revision,p_request:randomUUID(),p_name:'Alpha'});
  assert.equal(renamed.status,'renamed');
  const care=await rpc('dragon_care',t,{p_generation:g,p_dragon:d.id,p_expected:d.revision+1,p_request:randomUUID(),p_action:'pet'});
  assert.equal(care.status,'cared');
  // Concurrent HTTP calls: independent Auth sessions contend for the same CAS.
  const [b,c]=await wave([login(a),login(a)]);
  const leases=await wave([b,c].map(token=>rpc('play_claim',token,{p_expected:g})));
  assert.equal(leases.filter(x=>x.status==='active'&&x.generation===g+1).length,1);
  assert.equal(leases.filter(x=>x.status==='conflict').length,1);
  const winner=leases[0].status==='active'?b:c;
  const requestId=randomUUID(),buy={p_generation:g+1,p_expected:initial.revision,p_request:requestId};
  const receipts=await wave([rpc('starter_egg_buy',winner,buy),rpc('starter_egg_buy',winner,buy)]);
  assert.ok(receipts.every(r=>r.status==='bought'));
  const after=await open(winner,g+1);
  assert.equal(after.gold_micro,50000000);assert.equal(after.revision,initial.revision+1);
  assert.equal(after.starter_egg.status,'incubating');assert.equal(after.dragons[0].nickname,'Alpha');assert.equal(after.dragons[0].bond,1);
  const early=await rpc('starter_egg_claim',winner,{p_generation:g+1,p_egg:after.starter_egg.id,p_request:randomUUID(),p_habitat:'origin_meadow'});
  assert.equal(early.status,'early');
  const stale=await rpc('online_collect',t,{p_generation:g,p_expected:after.revision,p_request:randomUUID()});
  assert.equal(stale.status,'session_conflict');
  assert.equal((await open(foreign,fg)).gold_micro,150000000);
  await lifecycle({rpc,open,wave,clock:fixtureClock(config,process.argv[2],ids[0]),token:winner,generation:g+1,initial:after});
  await rpc('world_open_v4',winner,{p_generation:g+1},true);
  await request('/auth/v1/logout?scope=global',{token:winner});
  await rpc('play_status',winner,{},true);
  await rpc('play_status',t,{},true);
  await rpc('play_status',foreign);
  console.log('Local Auth/REST integration passed: 2 accounts, 4 sessions, concurrent takeover and duplicate purchase, ownership, early hatch, legacy denial, global logout. '+calls+' requests before cleanup.');
}catch(e){
  // Errors contain only operation/status or synthetic fixture assertions, no auth bodies.
  console.error(e.message);failed=true;
}finally{
  for(const id of ids){
    try{await request('/auth/v1/admin/users/'+id,{adminMode:true,method:'DELETE'});}catch{failed=true;console.error('Local fixture cleanup failed');}
  }
}
if(failed)process.exitCode=1;
