// Rollback and concurrent-claim checks for an earned quest or PvE egg. Only the
// disposable account clocks are adjusted, never grants or roster entries.
import assert from 'node:assert/strict';
import {randomUUID} from 'node:crypto';
import {applyReadDelta} from '../lib/read-model.mjs';
import {hatcheryRules} from '../lib/hatchery-rules.mjs';
import {manualCareRules} from '../lib/manual-care-rules.mjs';
import {literal} from './local-http-fixture.mjs';

export async function exerciseHatchery({db,uid,wire,species,failNext,juvenile=false}){
 const rules=hatcheryRules();
 const boot=async()=>{
  const r=await wire('session.bootstrap',{protocol_version:1,app_version:'hatchery-http'});
  assert.equal(r.status,'ready');
  return r.snapshot;
 };
 let state=await boot();
 const initial=state.active_dragons[0],egg=state.eggs.find(e=>e.species_id===species);
 assert.ok(egg,'earned egg must be present before preview');
 const {egg_id}=egg,base={session_epoch:1,config_version:1};
 const command=payload=>({...base,request_id:randomUUID(),payload});
 const refresh=async()=>{
  const result=await wire('session.delta',{...base,since_revision:state.revision});
  assert.equal(result.status,'delta');
  state=applyReadDelta(state,result);
 };
 const attemptRollback=async(endpoint,request)=>{
  if(!failNext)return;
  failNext(endpoint);
  await wire(endpoint,request,{status:500});
  assert.equal(await db.sql('select count(*) from game.request_registry where uid='+literal(uid)+
    ' and request_id='+literal(request.request_id)),'0','failed validation must roll back the request');
 };
 const preview=payload=>wire('egg.hatch_preview',{...base,payload});
 assert.equal((await preview({egg_id:'foreign'})).error_code,'NOT_OWNED');
 const quote=await preview({egg_id});
 assert.equal(quote.status,'ok');
 assert.equal(quote.revision,state.revision);
 const {eligible,cost,duration_seconds,counts,slot_ids,preview_id}=quote.result;
 assert.equal(eligible,true);
 assert.deepEqual(cost,{resources:[],items:[]});
 assert.equal(duration_seconds,rules.species[species].hatch_seconds);
 assert.deepEqual(counts,{...rules.caps[state.hq_level],active:1,owned:1,pending_hatch:0});
 assert.equal(slot_ids.length,1);
 const terms={egg_id,slot_id:slot_ids[0],preview_id};
 await wire('egg.hatch_start',command({...terms,duration_seconds:0}),{status:400});
 assert.equal((await wire('egg.hatch_start',command({...terms,preview_id:randomUUID()}))).error_code,'PREVIEW_EXPIRED');
 const start=command(terms);
 await attemptRollback('egg.hatch_start',start);
 const [started,replay]=await Promise.all([start,start].map(req=>wire('egg.hatch_start',req)));
 assert.equal(started.status,'committed');
 assert.deepEqual(replay,started);
 assert.deepEqual(started.ledger_ids,[]);
 assert.equal(started.result.reserved_owned_slot,true);
 const {job_id,ready_at}=started.result.job;
 assert.ok(Math.abs(Date.parse(ready_at)-Date.parse(started.server_time)-duration_seconds*1000)<10000);
 await wire('egg.hatch_start',{...start,payload:{...terms,slot_id:'foreign'}},{status:409});
 await refresh();
 assert.equal(state.eggs.length,0,'delta removes the incubating egg');
 assert.equal(state.owned_count,1);
 const pending=state.jobs.find(j=>j.job_id===job_id);
 assert.equal(pending.state,'started');
 assert.equal(pending.end_at,ready_at);
 assert.equal(pending.target_id,egg_id);
 assert.equal((await boot()).jobs.find(j=>j.job_id===job_id).state,'started');
 const early=command({job_id});
 const denied=await wire('egg.hatch_claim',early);
 assert.equal(denied.error_code,'NOT_READY');

 // No fixture clock controls exist on the HTTP surface.
 // A real 30-minute incubation outlasts the 10-minute binding. Expiration
 // requires explicit confirmation even on the same Auth session.
 await db.sql("update game.sessions set expires_at=clock_timestamp()-interval '1 second' where uid="+literal(uid));
 await wire('egg.hatch_claim',early,{status:409});
 const expired=await wire('session.bootstrap',{protocol_version:1,app_version:'hatchery-http'});
 assert.equal(expired.status,'takeover_required');
 const takeover=await wire('session.takeover',{protocol_version:1,request_id:randomUUID(),
  expected_previous_epoch:expired.expected_previous_epoch,confirm:true});
 assert.equal(takeover.session_epoch,2);
 base.session_epoch=takeover.session_epoch;
 start.session_epoch=base.session_epoch;
 early.session_epoch=base.session_epoch;
 state=await boot();
 assert.equal(state.jobs.find(j=>j.job_id===job_id).state,'started');

 const age=juvenile?rules.species[species].juvenile_seconds:0;
 const elapsed=(duration_seconds+age+5)+" seconds";
 await db.sql("update game.local_hatch_jobs set started_at=started_at-"+literal(elapsed)+"::interval,"+
  "ready_at=ready_at-"+literal(elapsed)+"::interval where uid="+literal(uid)+" and job_id="+literal(job_id)+" and claim_request_id is null");
 await refresh();
 assert.equal(state.jobs.find(j=>j.job_id===job_id).state,'ready');
 assert.equal(state.owned_count,1,'server clock alone never claims a reward');
 assert.deepEqual(await wire('egg.hatch_claim',early),denied);
 const a=command({job_id}),b=command({job_id});
 await attemptRollback('egg.hatch_claim',a);
 const results=await Promise.all([a,a,b,b].map(req=>wire('egg.hatch_claim',req)));
 assert.deepEqual(results[0],results[1]);
 assert.deepEqual(results[2],results[3]);
 const responses=[results[0],results[2]];
 assert.deepEqual(responses.map(r=>r.status).sort(),['committed','rejected']);
 assert.equal(responses.find(r=>r.status==='rejected').error_code,'ALREADY_CLAIMED');
 const claim=responses.find(r=>r.status==='committed');
 assert.equal(claim.result.destination,'active');
 assert.equal(claim.result.species_id,species);
 assert.deepEqual(claim.result.counts,{...counts,active:2,owned:2});
 assert.deepEqual(claim.ledger_ids,[]);
 await refresh();
 assert.equal(state.owned_count,2);
 assert.equal(state.jobs.some(j=>j.job_id===job_id),false);
 const {dragon_id}=claim.result;
 const child=state.active_dragons.find(d=>d.dragon_id===dragon_id);
 assert.equal(child.species_id,species);
 assert.equal(child.age,juvenile?'juvenile':'baby');
 assert.equal(child.level,1);
 const food_qty=manualCareRules().levels.find(l=>l.level===2).cumulative_xp;
 const food=s=>s.wallet.find(r=>r.resource_id==='food').amount;
 const before=food(state);
 const feed=command({dragon_id,food_qty});
 const fed=await wire('dragon.feed',feed);
 assert.equal(fed.status,'committed');
 assert.equal(fed.result.xp_granted,food_qty);
 assert.deepEqual(await wire('dragon.feed',feed),fed);
 const restored=await boot();
 assert.equal(food(restored),before-food_qty);
 assert.equal(restored.active_dragons.find(d=>d.dragon_id===dragon_id).level,2);
 assert.equal(restored.active_dragons.find(d=>d.dragon_id===initial.dragon_id).level,initial.level);
 assert.equal(restored.owned_count,2);
 assert.equal(restored.eggs.length,0);
 assert.deepEqual(await wire('egg.hatch_start',start),started);
 return {species,duration_seconds,concurrent_claims:2,granted_dragons:1,exact_replay:true,child_level:2,
  rollback_checked:Boolean(failNext),confirmed_takeover:true,controlled_clock:true};
}
