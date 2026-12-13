// Restore proof for nonempty immutable manual care history. Uses the existing
// disposable SQL adapter and minimal Auth dependencies; no credential restore.
import assert from 'node:assert/strict';
import {decodeSyncCommand} from '../lib/slice-contract.mjs';
import {literal,localCommandSql} from './local-http-fixture.mjs';

const historySql="select coalesce(jsonb_agg(jsonb_build_object('event',to_jsonb(e),'receipt',r.receipt,'config',r.config_version,"+
 "'revision_before',r.sync_revision_before,'sessionId',s.verified_session_id,'epoch',s.epoch) order by e.uid,e.ordinal),'[]') "+
 "from game.local_manual_feeds e join game.request_registry r using(uid,request_id) join game.sessions s using(uid) where s.revoked_at is null";
const checkpointSql="select coalesce(jsonb_agg(jsonb_build_object('uid',d.uid,'state',game.local_manual_care_state(d.uid,d.evaluated_at)) order by d.uid),'[]') "+
 "from game.local_starter_dragons d where exists(select 1 from game.local_manual_feeds e where e.uid=d.uid)";
const json=async(sql,text)=>JSON.parse(await sql(text));

export function assertExactCareReplay(plan,raw,storedReceipt){
 // The strict raw decoder intentionally creates null-prototype objects. Check
 // both sides through that decoder so prototypes cannot mask an exact-value
 // mismatch or make an identical PostgreSQL JSON receipt fail comparison.
 assert.deepEqual(plan.validate(Buffer.from(raw)),plan.validate(Buffer.from(JSON.stringify(storedReceipt))),
  'restore replay returns the exact original feed receipt');
}

export async function captureCareRestore(sql){
 const history=await json(sql,historySql),checkpoints=await json(sql,checkpointSql);
 assert.ok(history.length>=2,'backup must contain multiple committed ordinary feeds');
 assert.ok(checkpoints.length>0);
 return {history,checkpoints};
}

export async function verifyCareRestore(sql,expected){
 assert.deepEqual(await json(sql,historySql),expected.history,'feed event/request/receipt identities survive restore');
 for(const record of expected.history){
  const event=record.event;
  const request={request_id:event.request_id,session_epoch:record.epoch,config_version:Number(record.config),
   payload:{dragon_id:event.dragon_id,food_qty:event.food_qty}};
  // A committed command either omitted the optional revision, or named the
  // exact revision captured by admission. Recover only a matching canonical
  // raw command; never trust a test-supplied hash instead of the wire decoder.
  const raw=[request,{...request,expected_revision:record.revision_before}]
   .map(value=>Buffer.from(JSON.stringify(value)))
   .find(bytes=>decodeSyncCommand('dragon.feed',bytes).payloadHash===event.payload_hash);
  assert.ok(raw,'restored request hash has a supported exact command preimage');
  const plan=localCommandSql({uid:event.uid,sessionId:record.sessionId},'dragon.feed',raw);
  assertExactCareReplay(plan,await sql(plan.statement),record.receipt);
 }
 assert.deepEqual(await json(sql,"begin;set local timezone='Asia/Ho_Chi_Minh';"+checkpointSql+";rollback;"),expected.checkpoints,
  'restore proof is independent of the PostgreSQL connection timezone');
 const progressed=await json(sql,"begin;set local timezone='Asia/Ho_Chi_Minh';do $$ declare d record;begin "+
  "for d in select uid,evaluated_at from game.local_starter_dragons where exists(select 1 from game.local_manual_feeds e where e.uid=local_starter_dragons.uid) loop "+
  "perform game.settle_local_founder_idle(d.uid,d.evaluated_at+interval '0.000001 seconds');end loop;end $$;"+
  "set constraints all immediate;"+checkpointSql+";rollback;");
 assert.equal(progressed.length,expected.checkpoints.length);
 for(let i=0;i<progressed.length;i++){
  const before=expected.checkpoints[i],after=progressed[i];assert.equal(after.uid,before.uid);
  assert.equal(after.state.hunger_units,before.state.hunger_units-1);
  assert.equal(after.state.xp_total,before.state.xp_total);assert.equal(after.state.level,before.state.level);
  assert.equal(after.state.ordinal,before.state.ordinal);assert.equal(after.state.anchor_hash,before.state.anchor_hash);
 }
 await assert.rejects(sql("begin;update game.local_manual_feeds set food_qty=food_qty+1 where uid="+
  literal(expected.history[0].event.uid)+";rollback;"),/Asset history is append-only/);
 assert.deepEqual(await json(sql,checkpointSql),expected.checkpoints,'rolled-back restore probes do not advance the checkpoint');
 return {manual_feed_rows:expected.history.length,exact_receipts:expected.history.length,
  timezone_independent:true,microsecond_remainder_preserved:true,history_immutable:true};
}
