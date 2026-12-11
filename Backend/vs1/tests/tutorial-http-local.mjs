// End-to-end fixture: actual local Auth -> HTTP raw wire -> DB transaction ->
// pre-commit response validator -> client read model. No external project.
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { setTimeout as sleep } from 'node:timers/promises';
import { authCall,verifyLocalAccessToken } from '../lib/local-auth.mjs';
import { decodeReadResponse,applyReadDelta } from '../lib/read-model.mjs';
import { disposableDatabase,literal,localCommandSql,startLocalHttp } from './local-http-fixture.mjs';
import { provisionLocalTutorial } from './local-tutorial-account.mjs';
const db=await disposableDatabase();
const {credentials,signup,identity,opening}=await provisionLocalTutorial(db);
const uid=literal(identity.uid);
let rejectFarmResponse=false,rejectBuildResponse=false;
const server=await startLocalHttp({auth:db.auth,transact:(statement,validate)=>db.transact(statement,raw=>{
 const result=validate(raw);
 if(rejectFarmResponse&&statement.includes('tutorial.build_farm')){rejectFarmResponse=false;throw Error('Synthetic validation failure');}
 if(rejectBuildResponse&&statement.includes('building.create')){rejectBuildResponse=false;throw Error('Synthetic build validation failure');}
 return result;
})});
let token=signup.access_token,epoch=1,state,steps=0;
const saved=new Map();
const wire=async(endpoint,body,{auth=token,status=200}={})=>{
 const r=await fetch(server.base+'/'+endpoint,{method:'POST',headers:{'content-type':'application/json',authorization:'Bearer '+auth},
  body:typeof body==='string'?body:JSON.stringify(body),signal:AbortSignal.timeout(30000)});
 const result=await r.json();
 assert.equal(r.status,status,endpoint+' '+JSON.stringify(result));
 return result;
};
const bootstrap=()=>wire('session.bootstrap',{protocol_version:1,app_version:'local-test'});
const normalized=o=>JSON.parse(JSON.stringify(o));
async function refresh(){
 const result=await wire('session.delta',{session_epoch:epoch,config_version:1,since_revision:state.revision});
 const checked=decodeReadResponse('session.delta',Buffer.from(JSON.stringify(result)),{expectedEpoch:epoch,expectedConfig:1,since:state.revision});
 state=normalized(checked.status==='delta'?applyReadDelta(state,checked):checked.snapshot);
}
function envelope(payload){return {request_id:randomUUID(),session_epoch:epoch,config_version:1,expected_revision:state.revision,payload};}
async function step(endpoint,payload={},req=envelope(payload)){
 const receipt=await wire(endpoint,req);
 assert.equal(receipt.status,'committed',endpoint);
 assert.equal(receipt.request_id,req.request_id);
 assert.deepEqual(await wire(endpoint,req),receipt,'exact retry '+endpoint);
 saved.set(endpoint,{req,receipt});steps++;
 await refresh();
 assert.equal(state.tutorial_completed.length,steps);
 return receipt;
}
try{
 const start=await bootstrap();assert.equal(start.status,'ready');state=start.snapshot;
 assert.equal(state.revision,0);assert.equal(state.wallet.find(w=>w.resource_id==='food').amount,opening.food);
 const malformed=await wire('session.bootstrap','{"protocol_version":1,"protocol_version":1,"app_version":"x"}',{status:400});assert.equal(malformed.error,'FIXTURE_MALFORMED');
 const tampered=token.split('.');tampered[2]=(tampered[2][0]==='A'?'B':'A')+tampered[2].slice(1);
 await wire('session.bootstrap',{protocol_version:1,app_version:'local-test'},{auth:tampered.join('.'),status:401});
 await wire('dragon.feed',{}, {status:404});
 await step('region.profile_confirm');
 await sleep(3100);
 await step('intro.complete_or_skip',{mode:'skip'});
 await step('leader.create',{name:'Moc Long',template:'m'});
 const egg=await step('tutorial.find_egg');
 const hatch=await step('tutorial.place_egg',{egg_id:egg.result.egg_id,nest_id:'tutorial-2'});
 assert.equal(state.jobs.length,1);
 assert.equal(state.active_dragons.length,0);
 await sleep(7100);
 const born=await step('tutorial.hatch_complete',{job_id:hatch.result.job_id});
 assert.equal(state.active_dragons.length,1);assert.equal(state.jobs.length,0);
 await step('tutorial.dragon_seen',{dragon_id:born.result.dragon_id});
 const farmReq=envelope({});
 rejectFarmResponse=true;
 await wire('tutorial.build_farm',farmReq,{status:500});
 assert.equal(await db.sql("select count(*) from game.local_tutorial_farms where uid="+uid),'0');
 assert.equal(await db.sql("select count(*) from game.request_registry where uid="+uid+" and request_id="+literal(farmReq.request_id)),'0');
 const farm=await step('tutorial.build_farm',{},farmReq);
 assert.equal(state.buildings.find(b=>b.building_id===farm.result.building_id).buffer_amount,200);
 await step('building.collect',{building_id:farm.result.building_id});
 assert.equal(state.wallet.find(w=>w.resource_id==='food').amount,opening.food+200);
 const feed=await step('tutorial.feed',{dragon_id:born.result.dragon_id});
 assert.equal(feed.result.level,2);assert.equal(feed.result.age,'baby');
 assert.equal(state.wallet.find(w=>w.resource_id==='food').amount,opening.food+150);
 await step('tutorial.complete');
 assert.equal(steps,11);
 const login=await authCall(db.auth,'/token?grant_type=password',{body:credentials});
 const oldToken=token;token=login.access_token;
 const challenge=await bootstrap();assert.equal(challenge.status,'takeover_required');assert.ok(!Object.hasOwn(challenge,'snapshot'));
 const takeover={protocol_version:1,request_id:randomUUID(),expected_previous_epoch:1,confirm:true};
 const changed=await wire('session.takeover',takeover);
 assert.equal(changed.session_epoch,2);assert.deepEqual(await wire('session.takeover',takeover),changed);
 await wire('session.delta',{session_epoch:1,config_version:1,since_revision:state.revision},{auth:oldToken,status:409});
 epoch=2;const reconnect=await bootstrap();assert.equal(reconnect.status,'ready');state=reconnect.snapshot;
 assert.equal(state.tutorial_completed.length,11);assert.equal(state.active_dragons[0].dragon_id,born.result.dragon_id);
 assert.equal(state.active_dragons[0].level,2);
 const original=saved.get('tutorial.feed');
 assert.deepEqual(await wire('tutorial.feed',{...original.req,session_epoch:2}),original.receipt);
 await wire('tutorial.feed',{...original.req,session_epoch:2,payload:{dragon_id:'foreign'}},{status:409});
 // Advance the farm production origin in the disposable fixture to ensure a
 // nonempty buffer independent of the speed of the HTTP test machine.
 await db.sql("update game.local_tutorial_farms set created_at=created_at-interval '1 minute' where uid="+uid);
 const harvest=envelope({building_id:farm.result.building_id});
 const receipts=await Promise.all(Array.from({length:4},()=>wire('building.collect',harvest)));
 const collected=receipts[0].result.entries[0].collected;
 assert.ok(collected>0);
 assert.equal(receipts[0].ledger_ids.length,1);
 for(const receipt of receipts)assert.deepEqual(receipt,receipts[0]);
 await refresh();
 assert.equal(state.wallet.find(w=>w.resource_id==='food').amount,opening.food+150+collected);
 const totals=JSON.parse(await db.sql("select jsonb_build_object('claims',(select count(*) from game.reward_claims where uid="+uid+" and claim_key like 'tutorial:%'),'food',(select sum(delta) from game.ledger_entries where uid="+uid+" and resource='food'),'dragons',(select count(*) from game.local_starter_dragons where uid="+uid+"),'farms',(select count(*) from game.local_tutorial_farms where uid="+uid+"))"));
 assert.deepEqual(totals,{claims:11,food:opening.food+150+collected,dragons:1,farms:1});
 // Race different definitions so the losing command tests cell occupancy,
 // not the per-definition limit. Omit optional revision to exercise the lock.
 const build=(def_id,x,y)=>{
   const req=envelope({def_id,x,y,rotation:0});delete req.expected_revision;return req;
 };
 const pair=[build('BLD_005',-15,-15),build('BLD_006',-15,-15)];
 const beforeBuild=await db.sql("select amount from game.balances where resource='gold' and uid="+uid);
 const buildPlan=localCommandSql(await verifyLocalAccessToken(db.auth,token),'building.create',
   Buffer.from(JSON.stringify(pair[0])));
 // End this disposable psql backend after the full handler has executed but
 // before commit. Its footprint, debit and request row must all disappear.
 await assert.rejects(db.sql("begin;"+buildPlan.statement+";select pg_terminate_backend(pg_backend_pid());commit"),
   /terminating connection due to administrator command/);
 assert.equal(await db.sql("select count(*) from game.local_build_jobs where uid="+uid),'0');
 assert.equal(await db.sql("select amount from game.balances where resource='gold' and uid="+uid),beforeBuild);
 rejectBuildResponse=true;
 await wire('building.create',pair[0],{status:500});
 assert.equal(await db.sql("select amount from game.balances where resource='gold' and uid="+uid),beforeBuild);
 assert.equal(await db.sql("select count(*) from game.local_build_jobs where uid="+uid),'0');
 assert.equal(await db.sql("select count(*) from game.request_registry where uid="+uid+" and request_id="+literal(pair[0].request_id)),'0');
 const placement=await Promise.all(pair.map(req=>wire('building.create',req)));
 assert.deepEqual(placement.map(r=>r.status).sort(),['committed','rejected']);
 assert.equal(placement.find(r=>r.status==='rejected').error_code,'CELL_OCCUPIED');
 const winner=placement.findIndex(r=>r.status==='committed');
 assert.deepEqual(await wire('building.create',pair[winner]),placement[winner]);
 const other=pair[1-winner].payload.def_id;
 assert.equal((await wire('building.create',build(other,15,15))).error_code,'CELL_OCCUPIED');
 const lastWorker=await Promise.all([
   wire('building.create',build(other,8,8)),
   wire('building.create',build('BLD_007',8,-15))
 ]);
 assert.deepEqual(lastWorker.map(r=>r.status).sort(),['committed','rejected']);
 assert.equal(lastWorker.find(r=>r.status==='rejected').error_code,'NO_BUILDER');
 await refresh();assert.equal(state.jobs.length,2);
 await db.sql("update game.local_build_jobs set ready_at=clock_timestamp()-interval '1 minute' where uid="+uid);
 await refresh();assert.equal(state.jobs.length,0);
 const made=state.buildings.find(b=>b.building_id===placement[winner].result.building_id);
 assert.equal(made.level,1);assert.ok(made.buffer_amount>0);
 const produced=await wire('building.collect',envelope({building_id:made.building_id}));
 assert.ok(produced.result.entries[0].collected>=made.buffer_amount);
 // Leave an in-flight paid job for the logical restore check.
 assert.equal((await wire('building.create',build('BLD_008',-15,8))).status,'committed');
 console.log(JSON.stringify({construction:{overlap:placement.map(r=>r.status),last_worker:lastWorker.map(r=>r.status),
   build_crash_before_commit:'rolled back',completed_producers:2,collected:produced.result.entries[0],pending_restore_jobs:1}}));
 console.log(JSON.stringify({status:'PASS',tutorial_http:{steps,exact_retries:11,real_local_auth:true,precommit_validation_rollback:true,
  takeover_epoch:2,stale_session_denied:true,changed_payload_denied:true,final_food:totals.food,dragons:totals.dragons,farms:totals.farms,
  final_level:2,age:'baby',revision:state.revision},limits:'Loopback fixture only, privileged disposable psql; not production service or Unity/device evidence'}));
}finally{await server.close();}
