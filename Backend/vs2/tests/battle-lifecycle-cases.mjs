// A deterministic in-memory harness applying plans as a serialized test
// double. Does not prove real SQL locks/CAS, recovery or concurrent settlement.
export function runLifecycleCases(assert,r,claim,finish){
 let n=0;
 const eq=(a,b,label)=>{assert.equal(a,b,label);n++;};
 const fixture=()=>({uid:'u1',battle_id:'30000000-0000-4000-8000-000000000001',request_id:'30000000-0000-4000-8000-000000000002',
  payload_hash:'a'.repeat(64),snapshot_hash:'b'.repeat(64),config_checksum:'c'.repeat(64),engine_version:'fixture-v1',config_version:1,
  created_at_ms:0,deadline_at_ms:r.deadline_ms,attempt:0,lease_until_ms:null,state:'prepared',dragon_ids:['d1','d2']});
 const evidence=j=>({account_eligible:true,emergency_stop:false,engine_available:true,active_battle_id:j.battle_id,
  reservations:j.dragon_ids.map(dragon_id=>({dragon_id,uid:j.uid,battle_id:j.battle_id}))});
 const output=j=>({battle_id:j.battle_id,snapshot_hash:j.snapshot_hash,engine_version:j.engine_version,config_version:j.config_version,
  config_checksum:j.config_checksum,team_ids:[...j.dragon_ids],outcome:'win',reason:'objective_complete',ticks:100,replay_bytes:200});
 const apply=(j,p)=>{if(p.kind==='claim_atomic'){assert.equal(p.expected_attempt,j.attempt);assert.equal(p.expected_state,j.state);return {...j,state:'running',attempt:p.attempt,lease_until_ms:p.lease_until_ms};}
  if(p.kind==='abort_atomic')return {...j,state:'aborted',lease_until_ms:null};
  if(p.kind==='finalize_candidate')return {...j,state:'committed',lease_until_ms:null};
  return j;};
 let j=fixture(),v=evidence(j);
 eq(r.lease_ms,15000,'lease');eq(r.deadline_ms,120000,'deadline');eq(r.max_attempts,3,'attempt limit');
 let p=claim(r,j,v,0);eq(p.kind,'claim_atomic','first claim');eq(p.attempt,1,'fence 1');eq(p.lease_until_ms,15000,'lease deadline');
 j=apply(j,p);const old={...j},result=output(j);
 for(let i=0;i<100;i++)eq(claim(r,j,v,i).kind,'pending','duplicate live claim');
 eq(claim(r,j,{...v,engine_available:false},100).kind,'pending','other worker cannot abort live engine');
 eq(finish(r,j,v,old,result,14999).kind,'finalize_candidate','last valid millisecond');
 eq(finish(r,j,v,old,result,15000).kind,'stale_worker','exact expiry');
 p=claim(r,j,v,15000);eq(p.attempt,2,'reclaim fence');j=apply(j,p);
 eq(j.snapshot_hash,old.snapshot_hash,'snapshot unchanged');eq(j.payload_hash,old.payload_hash,'payload unchanged');
 eq(finish(r,j,{...v,emergency_stop:true},old,result,15001).kind,'stale_worker','stale worker cannot abort newer attempt');
 const current={...j};
 eq(finish(r,j,v,{...current,config_checksum:'d'.repeat(64)},result,15001).kind,'stale_worker','wrong version ticket');
 eq(finish(r,j,v,current,result,15001).kind,'finalize_candidate','valid retry');
 eq(finish(r,j,{...v,account_eligible:false},current,result,15001).kind,'abort_atomic','account locked');
 eq(finish(r,j,{...v,emergency_stop:true},current,result,15001).kind,'abort_atomic','emergency stop');
 const foreign={...v,reservations:[{...v.reservations[0],battle_id:'foreign'},v.reservations[1]]};
 eq(claim(r,j,foreign,15001).kind,'inconsistent_reservation','do not release foreign');
 eq(finish(r,j,foreign,current,result,15001).kind,'inconsistent_reservation','no finalize without reservation');
 for(const bad of [{...result,replay_bytes:65537},{...result,ticks:1801},{...result,team_ids:['d2','d1']},
  {...result,config_version:2},{...result,outcome:'loss',reason:'timeout',ticks:1799}]){
  assert.throws(()=>finish(r,j,v,current,bad,15001),TypeError);n++;
 }
 eq(finish(r,j,v,current,{...result,outcome:'loss',reason:'timeout',ticks:1800},15001).kind,'finalize_candidate','timeout gameplay loss');
 const committed=apply(j,finish(r,j,v,current,result,15001));
 eq(claim(r,committed,v,90000).kind,'read_terminal','terminal replay no simulation');
 eq(finish(r,committed,v,old,result,90001).kind,'read_terminal','terminal no double finalize');
 j=apply(j,claim(r,j,v,30000));eq(j.attempt,3,'third claim');
 p=claim(r,j,v,45000);eq(p.kind,'abort_atomic','attempt exhaustion');eq(p.error_code,'BATTLE_ABORTED','not gameplay loss');
 const aborted=apply(j,p);eq(finish(r,aborted,v,j,result,45001).kind,'read_terminal','late worker no release');
 j=fixture();v=evidence(j);
 eq(claim(r,j,v,120000).reason,'DEADLINE','exact deadline');
 eq(claim(r,j,{...v,engine_available:false},0).reason,'PINNED_ENGINE_UNAVAILABLE','missing pinned engine');
 p=claim(r,j,v,119999);eq(p.lease_until_ms,120000,'clamp lease');
 j=apply(j,p);eq(finish(r,j,v,j,output(j),120000).kind,'stale_worker','no late finalize');
 // 1,000 deterministic recovery traces: each uses monotonic time,
 // arbitrary worker delays and either valid finalize or expiry/reclaim.
 let seed=0x5abf11e0,finished=0,aborts=0;
 const rand=()=>seed=(Math.imul(seed,1664525)+1013904223)>>>0;
 for(let i=0;i<1000;i++){
  let job=fixture(),view=evidence(job),now=rand()%5000;
  let count=0;
  while(job.state!=='committed'&&job.state!=='aborted'){
   if(++count>10)throw Error('Unbounded trace');
   const plan=claim(r,job,view,now);
   if(plan.kind==='abort_atomic'){job=apply(job,plan);aborts++;break;}
   if(plan.kind!=='claim_atomic')throw Error('Unexpected claim '+plan.kind);
   const prev=job;job=apply(job,plan);
   assert.equal(job.attempt,prev.attempt+1);
   assert.equal(job.snapshot_hash,prev.snapshot_hash);
   const ticket={...job};
   now+=rand()%22000;
   const final=finish(r,job,view,ticket,output(job),now);
   if(now<job.lease_until_ms){
    assert.equal(final.kind,'finalize_candidate');job=apply(job,final);finished++;
   }else{
    assert.equal(final.kind,'stale_worker');
   }
  }
  assert.equal(claim(r,job,view,Math.max(now,job.created_at_ms)).kind,'read_terminal');
 }
 eq(finished+aborts,1000,'all traces terminal');assert.ok(finished>0&&aborts>0);
 return {assertions:n,trace_cases:1000,committed_model:finished,aborted_model:aborts};
}
