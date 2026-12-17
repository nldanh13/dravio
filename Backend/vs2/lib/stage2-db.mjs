// Private disposable worker. Each generator runs to completion inside one
// transaction. The worker computes between claim and finalize without psql.
import { createHash } from 'node:crypto';
import { isDeepStrictEqual } from 'node:util';
import { manualCareRules } from '../../vs1/lib/manual-care-rules.mjs';
import { literal } from '../../vs1/tests/local-http-fixture.mjs';
import { decodeSliceResponse } from '../../vs1/lib/slice-contract.mjs';
import { battleFixtureIdentity } from './battle-http-fixture.mjs';
import { localFounderGrowth } from './local-founder-growth.mjs';
import { localDragonNeeds } from './local-dragon-needs.mjs';
import { projectIdleFounder } from './founder-growth.mjs';
import { needsCheckpoint, settleDragonNeeds } from './dragon-needs.mjs';
import { localPveRules } from './local-pve-rules.mjs';
import { preflightNewPve } from './pve-preflight.mjs';
import { localBattleLifecycle } from './local-battle-lifecycle.mjs';
import { planClaim, planFinalize } from './battle-lifecycle.mjs';
import { localPveRewardRules } from './local-pve-reward-rules.mjs';
import { planPveReward } from './pve-reward-plan.mjs';
import { configChecksum } from './stage2-rules.mjs';
import { manifest, loadCatalog } from '../../../GameData/resolve-implementation.mjs';
import { localBattleEngineRules } from './local-battle-engine-rules.mjs';
import { simulateBattle, ENGINE_VERSION } from './battle-engine.mjs';
import { assembleBattleInput } from './battle-snapshot.mjs';
import { compileStatComponents } from './combat-stat-components.mjs';

const json=value=>literal(JSON.stringify(value))+'::jsonb';
const workerView=(uid,id)=>`select game.local_worker_view(${literal(uid)},${literal(id)})`;
const engine='local-worker-v1';
// Pinned engines this private worker can run. 'local-worker-v1' keeps the
// scripted-outcome fixture; ENGINE_V1 computes the outcome from the snapshot.
const ENGINES=new Set([engine,ENGINE_VERSION]);
const statRules=compileStatComponents(manifest,loadCatalog,Object.keys(localBattleEngineRules.stages));
const speciesRows=loadCatalog('dragons').data;
const ENGINE_REASON={all_enemies_defeated:'objective_complete',team_defeated:'team_defeated',mutual_defeat:'team_defeated',timeout:'timeout'};
const care=manualCareRules();

function rest(checkpoint,end){
  const from=checkpoint.as_of_ms;
  const segments=from===end?[]:[{from_ms:from,to_ms:end,mode:'rest',
    proof:'trusted-needs-segment',no_feed_or_modifier_events:true,no_due_auto_feed:true}];
  const result=settleDragonNeeds(localDragonNeeds,checkpoint,segments,end);
  if(result.status!=='projected')throw Error('Unproven rest interval');
  return result.checkpoint;
}

// SQL 013 owns the journal. Recompute from immutable event anchors before
// allowing COMMIT, including natural health via settleDragonNeeds.
export function verifyFounderRead({events,feeds,prior,at_ms,snapshot,founder_id,hatched_pve,hatchlings}){
  // The tutorial history proves only the starter. Independently match the
  // remaining active roster to the server's settled hatchling projection.
  const roster=snapshot.active_dragons;
  const dragon=roster.find(d=>d.dragon_id===founder_id);
  const others=roster.filter(d=>d.dragon_id!==founder_id);
  if(!founder_id||!dragon||others.length+1!==roster.length||
     !isDeepStrictEqual(others,hatched_pve===true?hatchlings:[])||snapshot.tutorial_completed.length!==11||
     !Number.isSafeInteger(events.birth)||!Number.isSafeInteger(events.feed)||
     at_ms-events.birth>localFounderGrowth.tutorial_checkpoint_limit_ms)throw Error('Unsupported history');
  const history={manual_checkpoint:feeds.at(-1),born_at_ms:events.birth,first_feed_at_ms:events.feed,species_id:dragon.species_id,
    proof:'idle-active-founder-only',tutorial_completed:11,first_feed_full:true,
    other_growth_modifiers:false,other_biology_events:false};
  const projection=projectIdleFounder(localFounderGrowth,history,{...prior,active:true,activity:dragon.activity},at_ms);
  if(projection.status!=='projected')throw Error('Founder checkpoint mismatch');
  const newborn=needsCheckpoint(localDragonNeeds,{hunger:100,energy:100,health:100},events.birth);
  const fed=rest(newborn,events.feed);
  let cursor={...fed,hunger_units:localDragonNeeds.max_units};
  for(const f of feeds){
    const before=rest(cursor,f.at);
    const elapsed=f.at-events.birth;
    const {baby_ms,juvenile_ms}=localFounderGrowth;
    const age=elapsed<baby_ms?'baby':elapsed<baby_ms+juvenile_ms?'juvenile':'adult';
    const cost=care.food_per_hunger_point[age];
    const hunger=Math.min(localDragonNeeds.max_units,before.hunger_units+f.qty*localDragonNeeds.max_units/100/cost);
    if(!Number.isSafeInteger(f.qty)||f.qty<=0||before.hunger_units*1000!==f.before||hunger*1000!==f.after)
      throw Error('Manual care history divergence');
    cursor={...before,hunger_units:hunger};
  }
  const now=rest(cursor,at_ms);
  // VS1 displays full minus floor(loss), i.e. ceil(remaining exact hunger).
  if(dragon.age!==projection.snapshot.age||dragon.level!==prior.level||
     dragon.satiety_milli!==projection.snapshot.satiety_milli||
     dragon.satiety_milli!==Math.ceil(now.hunger_units/3600)||
     dragon.energy_milli!==Math.floor(now.energy_units/3600)||
     dragon.health_milli!==Math.floor(now.health_units/3600))throw Error('SQL biology divergence');
  return dragon;
}

export function* readStage(identity,epoch,config){
  if(!Number.isSafeInteger(epoch)||!Number.isSafeInteger(config))throw Error("Invalid stage read");
  const row=yield `select game.local_stage_read(${literal(identity.uid)},${literal(identity.sessionId)},${epoch},${config})`;
  verifyFounderRead(row);
  return row;
}

export function* prepareBattle(identity,raw,{engineVersion=engine}={}){
  if(!ENGINES.has(engineVersion))throw Error('Unknown engine');
  const {envelope:e,payloadHash}=battleFixtureIdentity(raw);
  const uid=literal(identity.uid),session=literal(identity.sessionId),req=literal(e.request_id);
  const existing=yield `select game.require_session(${uid},${session},${e.session_epoch});
    select coalesce((select jsonb_build_object('endpoint',endpoint,'hash',payload_hash,'receipt',receipt,
     'battle_id',(select battle_id from game.local_battle_jobs where uid=${uid} and request_id=${req}))
     from game.request_registry where uid=${uid} and request_id=${req}),'{}'::jsonb)`;
  if(existing.endpoint){
    if(existing.endpoint!=='battle.resolve'||existing.hash!==payloadHash)throw Error('REQUEST_CONFLICT');
    if(existing.receipt)return existing.receipt;
    if(!existing.battle_id)throw Error('Missing admitted battle');
    return {status:'pending',request_id:e.request_id,battle_id:existing.battle_id,retry_after_ms:localBattleLifecycle.poll_ms};
  }
  // require_session already holds the account lock. Compare the sealed
  // request with the revision at admission, before this transaction's
  // clock settlement can journal hunger or an age transition. Use the
  // settled roster and stage gates below, preserving the exact wire hash.
  const {config,revision}=yield `select jsonb_build_object('config',game.local_fixture_config(${uid},${session}),
    'revision',revision) from game.accounts where uid=${uid}`;
  const {snapshot,won_stages,active,founder_id,hatched_pve}=yield* readStage(identity,e.session_epoch,config);
  const dragons=snapshot.active_dragons.map(d=>({...d,active:true,owner_uid:identity.uid}));
  const account={uid:identity.uid,config_version:config,session_epoch:e.session_epoch,
    revision,hq_level:snapshot.hq_level,policy_allowed:true,tutorial_done:true,
    battle_active:active,won_stages,dragons};
  const candidate=preflightNewPve(localPveRules,account,e);
  if(candidate.status!=='eligible_for_snapshot')return candidate;
  if(engineVersion!==ENGINE_VERSION&&candidate.selection.some(d=>d.dragon_id!==founder_id))
    return {status:'ineligible',error_code:'DRAGON_INELIGIBLE'};
  const ids=candidate.selection.map(d=>literal(d.dragon_id)+'::uuid');
  const frozen={...candidate,dragons,encounter:localPveRules.stages.find(s=>s.id===candidate.stage_id)};
  if(engineVersion===ENGINE_VERSION)
    frozen.battle_input=assembleBattleInput(localBattleEngineRules,statRules,speciesRows,candidate,dragons,config);
  // The 014 Stage 2 fixture has no hatchery relations. Never put unselected
  // dragons or preserved hatchlings in the reservation roster.
  const hatchRoster=hatched_pve===true
    ?`union all select uid,dragon_id from game.local_hatched_dragons where uid=${uid} and roster_mode='active'`:'';
  const prepared=yield `insert into game.local_battle_fixture_roster(uid,dragon_id)
    select uid,dragon_id from (select uid,dragon_id from game.local_starter_dragons where uid=${uid}
      ${hatchRoster}) active_roster where dragon_id=any(array[${ids.join(',')}]) on conflict do nothing;
    select game.local_battle_prepare_fixture(${uid},${session},${e.session_epoch},${req},${literal(payloadHash)},
      ${e.config_version},${config},true,array[${ids.join(',')}],${json(frozen)},${literal(engineVersion)},${literal(configChecksum)})`;
  if(prepared.status!=='prepared')throw Error('Admission state changed');
  return {status:'pending',request_id:e.request_id,battle_id:prepared.battle_id,retry_after_ms:localBattleLifecycle.poll_ms};
}

export function* claimBattle(uid,id){
  const view=yield workerView(uid,id);
  if(view.receipt)return view.receipt;
  const {job,evidence,now}=view;
  evidence.engine_available=job.config_checksum===configChecksum&&ENGINES.has(job.engine_version);
  const action=planClaim(localBattleLifecycle,job,evidence,now);
  if(action.kind==='pending')return action;
  if(!['claim_atomic','abort_atomic'].includes(action.kind))throw Error('Reservation mismatch');
  const claim=yield `select game.local_battle_claim_fixture(${literal(uid)},${literal(id)},
    ${evidence.engine_available},${!evidence.account_eligible})`;
  if(claim.status==='receipt')return claim.receipt;
  if(claim.status!=='claimed'||claim.attempt!==action.attempt)throw Error('Claim mismatch');
  return {ticket:{...job,attempt:claim.attempt},snapshot:view.snapshot,seed:view.seed};
}

export function* finalizeBattle(ticket,result){
  const view=yield workerView(ticket.uid,ticket.battle_id);
  if(view.receipt)return view.receipt;
  const {job,now,evidence,history,snapshot}=view;
  const action=planFinalize(localBattleLifecycle,job,evidence,ticket,result,now);
  if(action.kind==='abort_atomic'){
    const abort=yield `select game.local_battle_claim_fixture(${literal(job.uid)},${literal(job.battle_id)},true,true)`;
    return abort.receipt;
  }
  if(action.kind!=='finalize_candidate')throw Error(action.kind);
  if(job.config_checksum!==configChecksum||!ENGINES.has(job.engine_version))throw Error('Unsupported fixture result');
  if(job.engine_version===engine&&result.replay_bytes!==0)throw Error('Unsupported fixture result');
  // Never trust the worker's outcome for ENGINE_V1: recompute it from the
  // immutable snapshot and private seed under this transaction.
  if(job.engine_version===ENGINE_VERSION){
    const expected=engineResult(job,snapshot,view.seed);
    for(const k of ['outcome','reason','ticks','replay_bytes','replay_sha256'])
      if(result[k]!==expected[k])throw Error('Engine result mismatch');
  }
  const plan=planPveReward(localPveRewardRules,{uid:job.uid,battle_id:job.battle_id,
    team_ids:job.dragon_ids,stage_id:snapshot.stage_id,outcome:action.outcome},history,now);
  const receipt=yield `select game.local_stage_finalize(${literal(job.uid)},${literal(job.battle_id)},
    ${json(ticket)},${json(result)},${json(plan)})`;
  return decodeSliceResponse('battle.resolve',Buffer.from(JSON.stringify(receipt)));
}

// ENGINE_V1 worker computation between claim (A') and finalize (B). Pure: the
// snapshot and seed come from the claimed job; nothing is read from the client.
function engineResult(job,snapshot,seedHex){
  if(!snapshot.battle_input||!/^[0-9a-f]{64}$/.test(seedHex))throw Error('Missing ENGINE_V1 snapshot');
  // seed_v1 in production is HMAC(server_secret, battle_id); the fixture keeps
  // its persisted random 32-byte seed and uses the first 128 bits.
  const out=simulateBattle(localBattleEngineRules,{...snapshot.battle_input,battle_id:job.battle_id},seedHex.slice(0,32));
  if(out.replay_base64===null)throw Error('Replay over budget');
  const {battle_id,snapshot_hash,engine_version,config_version,config_checksum,dragon_ids}=job;
  return {battle_id,snapshot_hash,engine_version,config_version,config_checksum,team_ids:dragon_ids,
    outcome:out.outcome,reason:ENGINE_REASON[out.reason],ticks:out.ticks,replay_bytes:out.replay_bytes,
    replay_sha256:createHash('sha256').update(out.replay_base64).digest('hex'),replay_base64:out.replay_base64};
}
export function runEngine(worker){
  if(worker.ticket?.engine_version!==ENGINE_VERSION)throw Error('Not an ENGINE_V1 job');
  return engineResult(worker.ticket,worker.snapshot,worker.seed);
}
