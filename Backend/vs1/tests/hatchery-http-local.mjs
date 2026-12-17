// Run through run-local.sh --race / --pve-e2e on a fresh disposable account.
import assert from 'node:assert/strict';
import {randomUUID} from 'node:crypto';
import {setTimeout as sleep} from 'node:timers/promises';
import {disposableDatabase,literal,startLocalHttp} from './local-http-fixture.mjs';
import {provisionLocalTutorial} from './local-tutorial-account.mjs';
import {exerciseHatchery} from './hatchery-http-fixture.mjs';
import {fixtureRules} from '../lib/p1-fixture.mjs';

const db=await disposableDatabase();
const {signup,identity,approvedName}=await provisionLocalTutorial(db);
const uid=literal(identity.uid);
let reject;
const server=await startLocalHttp(db,undefined,undefined,(actor,endpoint,raw,base)=>{
 const plan=base(actor,endpoint,raw);
 if(reject!==endpoint)return plan;
 reject=null;
 return {...plan,validate:body=>{plan.validate(body);throw Error('Synthetic pre-commit validation failure');}};
});
try{
 assert.equal(server.supportsHatch,true);
 const wire=async(endpoint,body,{status=200}={})=>{
  const r=await fetch(server.base+'/'+endpoint,{method:'POST',headers:{'content-type':'application/json',
   authorization:'Bearer '+signup.access_token},body:JSON.stringify(body),signal:AbortSignal.timeout(30000)});
  const response=await r.json();
  assert.equal(r.status,status,endpoint+' '+JSON.stringify(response));
  return response;
 };
 const boot=()=>wire('session.bootstrap',{protocol_version:1,app_version:'hatchery-quest'});
 let revision=(await boot()).revision;
 const step=async(endpoint,payload={})=>{
  const request={request_id:randomUUID(),session_epoch:1,config_version:1,expected_revision:revision,payload};
  const receipt=await wire(endpoint,request);
  assert.equal(receipt.status,'committed',endpoint+' '+receipt.error_code);
  revision=receipt.revision;
  return receipt.result;
 };
 await step('region.profile_confirm');
 await sleep(3100);
 await step('intro.complete_or_skip',{mode:'skip'});
 await step('leader.create',{name:approvedName,template:'m'});
 const {egg_id}=await step('tutorial.find_egg');
 const hatch=await step('tutorial.place_egg',{egg_id,nest_id:'tutorial-2'});
 await db.sql("update game.local_tutorial set hatch_end_at=hatch_end_at-interval '8 seconds' where uid="+uid);
 const {dragon_id}=await step('tutorial.hatch_complete',{job_id:hatch.job_id});
 await step('tutorial.dragon_seen',{dragon_id});
 const farm=await step('tutorial.build_farm');
 await step('building.collect',{building_id:farm.building_id});
 await step('tutorial.feed',{dragon_id});
 await step('tutorial.complete');
 const upgrade=await step('building.upgrade',{building_id:'tutorial-0',target_level:2,target_step:1});
 await db.sql("update game.local_build_jobs set ready_at=clock_timestamp()-interval '1 second' where uid="+uid+
  " and job_id="+literal(upgrade.job.job_id));
 const ready=await boot();
 assert.equal(ready.snapshot.hq_level,2);
 revision=ready.revision;
 const quest=fixtureRules().quests.QST_001;
 await step('quest.claim',{quest_id:quest.id,period_id:'lifetime'});
 const result=await exerciseHatchery({db,uid:identity.uid,wire,species:quest.reward.egg_species_id,
  failNext:endpoint=>{reject=endpoint;}});
 console.log(JSON.stringify({status:'PASS',quest:quest.id,hatchery:result,scope:'disposable loopback HTTP fixture'}));
}finally{await server.close();}
