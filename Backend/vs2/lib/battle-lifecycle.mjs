// BATTLE_TX_V1 transition planner, LOCAL REVIEW ONLY.
// No DB, clock, random, I/O, receipt or reward writes. Not a lock manager.
// The future SQL adapter must re-read all rows under UID lock, use DB clock,
// atomically apply the returned transition and verify actual reservation rows.
// Never trust a client for any argument to this module.
const integer=(n,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(n)&&n>=min&&n<=max;
const id=v=>typeof v==='string'&&v.length>0&&v.length<=128;
const uuid=v=>typeof v==='string'&&/^(?!00000000-0000-0000-0000-000000000000$)[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/u.test(v);
const digest=v=>typeof v==='string'&&/^[a-f0-9]{64}$/u.test(v);
const need=(condition,label)=>{if(!condition)throw new TypeError('Invalid trusted battle fixture: '+label);};
const frozen=o=>Object.freeze(o);
const terminal=j=>j.state==='committed'||j.state==='aborted';
const action=(kind,fields={})=>frozen({kind,...fields});
const stableJobKeys=['uid','battle_id','request_id','payload_hash','snapshot_hash','engine_version','config_version','config_checksum','created_at_ms','deadline_at_ms'];
export function compileBattleLifecycle(manifest,loadCatalog){
 need(manifest.profile==='release_candidate'&&manifest.production_ready===false&&manifest.deployment_allowed===false,'profile');
 need(manifest.battle_transaction_policy.contract==='BATTLE_TX_V1'&&manifest.battle_transaction_policy.runtime_deployed===false,'manifest policy');
 const c=loadCatalog('mutation_contract',{role:'contract'}).data.battle_transaction_contract,l=c.limits;
 need(c.id==='BATTLE_TX_V1'&&c.status==='implementation_design_not_deployed','contract');
 need(l.max_active_battles_per_uid===1&&integer(l.lease_seconds,1)&&integer(l.absolute_deadline_seconds,l.lease_seconds)&&integer(l.max_simulation_attempts,1),'limits');
 need(integer(l.pending_poll_after_ms,1)&&c.fencing.monotone_attempt&&c.fencing.expired_worker_rejected&&c.reservation.cleanup_only_if_owner_matches&&c.reservation.never_release_by_ttl_alone,'fencing');
 need(c.settlement.no_charge_or_reward_on_abort&&c.settlement.ledger_and_outbox_same_transaction&&c.settlement.unrelated_state_changes_do_not_invalidate_snapshot,'settlement');
 const p=c.phases.find(x=>x.id==='simulate');
 need(p&&p.transaction===false&&p.db_io===false&&p.db_connection_held===false&&integer(p.max_ticks,1)&&integer(p.max_replay_bytes,1),'simulation bounds');
 return frozen({lease_ms:l.lease_seconds*1000,deadline_ms:l.absolute_deadline_seconds*1000,
  max_attempts:l.max_simulation_attempts,poll_ms:l.pending_poll_after_ms,max_ticks:p.max_ticks,max_replay_bytes:p.max_replay_bytes});
}
// A job already exists because transaction A created an immutable snapshot,
// server seed, shared request registry admission and all reservation rows.
// This planner deliberately cannot create a job, calculate a payload hash,
// allocate identifiers, or bypass exact-retry lookup.
function validateJob(r,j,now){
 need(j&&id(j.uid)&&uuid(j.battle_id)&&uuid(j.request_id)&&digest(j.payload_hash)&&digest(j.snapshot_hash)&&digest(j.config_checksum)&&id(j.engine_version)&&integer(j.config_version,1),'identity');
 need(integer(j.created_at_ms)&&integer(j.deadline_at_ms)&&j.deadline_at_ms-j.created_at_ms===r.deadline_ms&&integer(now,j.created_at_ms),'clock');
 need(['prepared','running','committed','aborted'].includes(j.state)&&integer(j.attempt,0,r.max_attempts),'state');
 need(Array.isArray(j.dragon_ids)&&j.dragon_ids.length>=1&&j.dragon_ids.length<=5&&j.dragon_ids.every(id)&&new Set(j.dragon_ids).size===j.dragon_ids.length,'team');
 if(j.state==='prepared')need(j.attempt===0&&j.lease_until_ms===null,'prepared');
 if(j.state==='running')need(j.attempt>=1&&integer(j.lease_until_ms,j.created_at_ms,j.deadline_at_ms),'running');
 if(terminal(j))need(j.lease_until_ms===null,'terminal');
}
// Evidence is an adapter-provided consistent view under the same UID lock.
// A reservation owned by a DIFFERENT battle must never be released.
function owns(j,v){
 return v.active_battle_id===j.battle_id&&Array.isArray(v.reservations)&&
  v.reservations.length===j.dragon_ids.length&&new Set(v.reservations.map(x=>x.dragon_id)).size===j.dragon_ids.length&&
  j.dragon_ids.every(id=>v.reservations.some(x=>x.dragon_id===id&&x.uid===j.uid&&x.battle_id===j.battle_id));
}
function evidence(v){
 need(v&&typeof v.account_eligible==='boolean'&&typeof v.emergency_stop==='boolean'&&typeof v.engine_available==='boolean','policy evidence');
}
function abort(j,reason){
 return action('abort_atomic',{expected_state:j.state,expected_attempt:j.attempt,battle_id:j.battle_id,
  uid:j.uid,error_code:'BATTLE_ABORTED',reason,
  // No gameplay loss, reward or cost. Adapter must write terminal rejection
  // and release ONLY rows WHERE uid & battle_id match, in one transaction.
  release_only_battle_id:j.battle_id});
}
function unchanged(j){return action('read_terminal',{battle_id:j.battle_id,state:j.state});}
function pending(j,r){return action('pending',{battle_id:j.battle_id,retry_after_ms:r.poll_ms});}
export function planClaim(r,j,v,now){
 validateJob(r,j,now);evidence(v);
 if(terminal(j))return unchanged(j);
 if(!owns(j,v))return action('inconsistent_reservation',{battle_id:j.battle_id});
 if(!v.account_eligible||v.emergency_stop)return abort(j,'POLICY_REVOKED');
 if(now>=j.deadline_at_ms)return abort(j,'DEADLINE');
 // A live worker retains its lease. Missing engine on a different worker
 // cannot abort a live attempt. No new seed/snapshot and no extra claim.
 if(j.state==='running'&&now<j.lease_until_ms)return pending(j,r);
 if(j.attempt>=r.max_attempts)return abort(j,'ATTEMPTS_EXHAUSTED');
 if(!v.engine_available)return abort(j,'PINNED_ENGINE_UNAVAILABLE');
 return action('claim_atomic',{uid:j.uid,battle_id:j.battle_id,expected_state:j.state,
  expected_attempt:j.attempt,attempt:j.attempt+1,
  lease_until_ms:now+Math.min(r.lease_ms,j.deadline_at_ms-now)});
}
// Worker ticket is server-only, copied from the claimed immutable job.
// Reject stale fence BEFORE considering policy abort; an old worker cannot
// mutate even when a newer attempt is running. Recovery handles revocation.
export function planFinalize(r,j,v,ticket,result,now){
 validateJob(r,j,now);evidence(v);
 if(terminal(j))return unchanged(j);
 if(!ticket||j.state!=='running'||ticket.uid!==j.uid||ticket.battle_id!==j.battle_id||
   ticket.attempt!==j.attempt||now>=j.lease_until_ms||now>=j.deadline_at_ms||
   !stableJobKeys.every(k=>ticket[k]===j[k]))
   return action('stale_worker',{battle_id:j.battle_id});
 if(!owns(j,v))return action('inconsistent_reservation',{battle_id:j.battle_id});
 if(!v.account_eligible||v.emergency_stop)return abort(j,'POLICY_REVOKED');
 // A worker that has computed the pinned version is not invalidated by
 // normal feature/config rollout or unrelated account revision changes.
 // This checks only minimum result invariants, NOT full replay validation,
 // team contributions, reward rules or engine correctness.
 need(result&&integer(result.ticks,1,r.max_ticks)&&integer(result.replay_bytes,0,r.max_replay_bytes),'result bounds');
 need(result.battle_id===j.battle_id&&result.snapshot_hash===j.snapshot_hash&&
  result.engine_version===j.engine_version&&result.config_version===j.config_version&&result.config_checksum===j.config_checksum,'result version');
 need(Array.isArray(result.team_ids)&&result.team_ids.length===j.dragon_ids.length&&
  result.team_ids.every((id,i)=>id===j.dragon_ids[i]),'result team');
 need((result.outcome==='win'&&result.reason==='objective_complete')||
  (result.outcome==='loss'&&result.reason==='team_defeated')||
  (result.outcome==='loss'&&result.reason==='timeout'&&result.ticks===r.max_ticks),'result outcome');
 return action('finalize_candidate',{uid:j.uid,battle_id:j.battle_id,expected_state:'running',expected_attempt:j.attempt,
  release_only_battle_id:j.battle_id,finalize_at_ms:now,
  // Reward classification, receipt and actual atomic write are intentionally
  // absent. The adapter must verify full output and settle under DB lock.
  outcome:result.outcome,reason:result.reason});
}
