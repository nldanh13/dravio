// Additional real HTTP/SQL care cases on the disposable tutorial actor. No
// food grants or XP writes; the existing caller owns Auth and loopback server.
import assert from 'node:assert/strict';
import {randomUUID} from 'node:crypto';
import {manualCareRules} from '../lib/manual-care-rules.mjs';
import {farmRules} from '../lib/tutorial-farm-rules.mjs';
import {literal} from './local-http-fixture.mjs';

export async function exerciseManualCare({db,uid,dragonId,epoch,wire,refresh,crashBeforeCommit,rejectNextValidation}){
 const u=literal(uid),rules=manualCareRules(),tutorial=farmRules();
 const command=food_qty=>({session_epoch:epoch,config_version:1,request_id:randomUUID(),payload:{dragon_id:dragonId,food_qty}});
 const state=async()=>JSON.parse(await db.sql("select jsonb_build_object('revision',(select revision from game.accounts where uid="+u+"),"+
  "'dragon',(select to_jsonb(d) from game.local_starter_dragons d where uid="+u+"),"+
  "'food',(select amount from game.balances where uid="+u+" and resource='food'),"+
  "'ledger',(select count(*) from game.ledger_entries where uid="+u+"),"+
  "'feeds',(select count(*) from game.local_manual_feeds where uid="+u+"))"));
 let stage='normal tutorial XP';
 try{
  await refresh();
  const before=await state(),xp=rules.levels.find(row=>row.level===3).cumulative_xp;
  assert.equal(before.dragon.xp_total,tutorial.feed_total_xp);assert.equal(before.feeds,0);
  const qty=xp-before.dragon.xp_total,request=command(qty);
  assert.ok(qty>0&&before.food>=qty);
  stage='crash rollback';
  await crashBeforeCommit('dragon.feed',request);
  assert.deepEqual(await state(),before,'crash must roll back XP, hunger checkpoint, debit, revision and journal');
  stage='precommit validator rollback';
  rejectNextValidation();await wire('dragon.feed',request,{status:500});
  assert.deepEqual(await state(),before,'response rejection must roll back the complete feed');
  assert.equal(await db.sql('select count(*) from game.request_registry where uid='+u+' and request_id='+literal(request.request_id)),'0');
  stage='same-request race';
  const repeated=await Promise.all(Array.from({length:4},()=>wire('dragon.feed',request)));
  repeated.forEach(value=>assert.deepEqual(value,repeated[0]));
  assert.equal(repeated[0].status,'committed');assert.equal(repeated[0].result.consumed_food,qty);
  assert.equal(repeated[0].result.xp_granted,qty);assert.equal(repeated[0].ledger_ids.length,1);
  const fed=await state();assert.equal(fed.dragon.level,3);assert.equal(fed.dragon.xp_total,xp);
  assert.equal(fed.food,before.food-qty);assert.equal(fed.feeds,1);
  assert.equal(fed.dragon.fed_at,before.dragon.fed_at);assert.equal(fed.dragon.born_at,before.dragon.born_at);
  stage='immutable conflicts and terminal rejections';
  assert.equal((await wire('dragon.feed',{...request,payload:{...request.payload,food_qty:qty+1}},{status:409})).error,'REQUEST_CONFLICT');
  assert.equal((await wire('dragon.feed',{...command(1),payload:{dragon_id:'foreign',food_qty:1}})).error_code,'NOT_OWNED');
  assert.equal((await wire('dragon.feed',command(fed.food+1))).error_code,'INSUFFICIENT_FOOD');
  assert.equal((await wire('dragon.feed',command(rules.unsupported_at_xp-xp))).error_code,'FEATURE_LOCKED');
  assert.equal((await wire('dragon.feed',{...request,session_epoch:epoch-1},{status:409})).error,'SESSION_REPLACED');
  assert.deepEqual(await state(),fed,'rejections and conflicts do not settle or spend');
  stage='different-request final-food race';
  assert.ok(fed.food>0);
  const competitors=[command(fed.food),command(fed.food)];
  const raced=await Promise.all(competitors.map(value=>wire('dragon.feed',value)));
  assert.deepEqual(raced.map(value=>value.status).sort(),['committed','rejected']);
  assert.equal(raced.find(value=>value.status==='rejected').error_code,'INSUFFICIENT_FOOD');
  const winner=raced.findIndex(value=>value.status==='committed');
  assert.deepEqual(await wire('dragon.feed',competitors[winner]),raced[winner]);
  assert.deepEqual(await wire('dragon.feed',request),repeated[0],'earlier receipt remains exact after another feed');
  const after=await state();assert.equal(after.food,0);assert.equal(after.feeds,2);
  assert.equal(after.dragon.xp_total,xp+fed.food);
  assert.equal(await db.sql("select count(*) from game.ledger_entries where uid="+u+" and ref_type='dragon_feed'"),'2');
  assert.equal(await db.sql("select count(*) from game.balances b where uid="+u+" and amount<>(select coalesce(sum(delta),0) from game.ledger_entries l where l.uid=b.uid and l.resource=b.resource)"),'0');
  await refresh();
  return {committed_feeds:2,same_request_race:4,final_food_race:raced.map(value=>value.status),
   crash_rollback:true,response_validation_rollback:true,exact_replay:true,ledger_mismatch:0,
   reached_level_three:true,final_level:after.dragon.level,final_food:after.food,xp_total:after.dragon.xp_total,
   scope:'manual care on disposable HTTP actor; inherited construction/inventory fixture setup'};
 }catch(error){throw Object.assign(new Error('Manual care HTTP fixture failed at '+stage),{cause:error});}
}
