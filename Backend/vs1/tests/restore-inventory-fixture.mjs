// Private setup for the logical restore test. Requires the completed HTTP
// tutorial account in the disposable database; never a public grant endpoint.
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { literal,localCommandSql } from './local-http-fixture.mjs';

function command(fixture,endpoint,payload,requestId=randomUUID()) {
  const envelope={session_epoch:fixture.epoch,config_version:fixture.config,payload};
  if(!endpoint.endsWith('preview'))envelope.request_id=requestId;
  return localCommandSql(fixture.identity,endpoint,Buffer.from(JSON.stringify(envelope)));
}
async function execute(sql,plan,prefix='',suffix='') {
  return plan.validate(Buffer.from(await sql(prefix+plan.statement+suffix)));
}
const json=async(sql,statement)=>JSON.parse(await sql(statement));

export async function prepareInventoryRestore(sql) {
  const candidates=await json(sql,"select jsonb_agg(jsonb_build_object('uid',t.uid,'sessionId',s.verified_session_id,'epoch',s.epoch,'config',t.config_version)) from game.local_tutorial t join game.sessions s using(uid) where t.completed=11 and s.revoked_at is null and exists(select 1 from game.request_registry r where r.uid=t.uid and r.endpoint='craft.commit' and r.state='committed')");
  assert.equal(candidates?.length,1,'one completed HTTP inventory account required');
  const {uid,sessionId,epoch,config}=candidates[0];
  const fixture={identity:{uid,sessionId},epoch,config:Number(config)},u=literal(uid);
  // Test setup changes only this synthetic account. HQ2 earns the already
  // pinned QST_001 right; a full nest exercises its real overflow handler.
  await sql("begin;select game.lock_active_account("+u+");update game.local_tutorial set starter_buildings=(select jsonb_agg(case when b->>'def_id'='BLD_001' then b||'{\"level\":2}'::jsonb else b end order by ord) from jsonb_array_elements(starter_buildings) with ordinality t(b,ord)) where uid="+u+";select game.local_farm_journal("+u+",1,date_trunc('milliseconds',clock_timestamp()));commit;");
  const rules=await json(sql,"select game.farm_rules()->'p1'");
  const nest=await json(sql,"select b from game.local_tutorial t,lateral jsonb_array_elements(t.starter_buildings) b where uid="+u+" and b->>'def_id'='BLD_003'");
  const capacity=Math.min(rules.egg_storage.max_slots,rules.egg_storage.base_slots+
    Math.floor(nest.level/2)*rules.egg_storage.slots_per_two_nest_levels);
  const stored=Number(await sql('select count(*) from game.local_reward_eggs where uid='+u+' and stored'));
  assert.ok(stored<capacity);
  const species=rules.species[rules.quests.QST_001.reward.egg_species_id];
  for(let index=stored;index<capacity;index++) {
    await sql("insert into game.local_reward_eggs(uid,source_key,species_id,genome,rarity,config,stored) values("+
      [u,literal('restore-capacity-fixture:'+index),literal(species.id),literal(JSON.stringify(species.genome_baseline))+'::jsonb',literal(species.base_rarity),fixture.config,'true'].join(',')+")");
  }
  const entitlement=await execute(sql,command(fixture,'quest.claim',{quest_id:'QST_001',period_id:'lifetime'}));
  assert.equal(entitlement.status,'committed');
  assert.equal(entitlement.result.grants.entitlement_ids.length,1,'full nest must retain an overflow entitlement');
  const inboxId=entitlement.result.grants.entitlement_ids[0];
  const egg=await json(sql,'select to_jsonb(e) from game.local_reward_eggs e where uid='+u+' and inbox_id='+literal(inboxId));
  assert.equal(egg.stored,false);
  assert.equal(egg.source_key,'lifetime:QST_001');
  assert.equal(egg.species_id,species.id);
  // Replenish exactly one recipe's private test inputs, then issue a real
  // bound preview immediately before the dump. No fabricated preview row.
  const recipe=rules.recipes.REC_002;
  for(const item of recipe.input_items)await sql('insert into game.local_items(uid,item_id,qty) values('+
    [u,literal(item.id),item.qty].join(',')+') on conflict(uid,item_id) do update set qty=game.local_items.qty+excluded.qty');
  const preview=await execute(sql,command(fixture,'craft.preview',{recipe_id:recipe.id,quantity:1}));
  assert.equal(preview.status,'ok');assert.equal(preview.result.eligible,true);
  const ticket=await json(sql,'select to_jsonb(t) from game.local_previews t where uid='+u+' and id='+literal(preview.result.preview_id));
  assert.equal(ticket.session_epoch,epoch);assert.equal(ticket.action,'craft.commit');
  return {...fixture,egg,ticket,preview:preview.result,recipe,capacity,nest};
}

export async function verifyInventoryRestore(sql,fixture) {
  const u=literal(fixture.identity.uid),ticketId=literal(fixture.ticket.id);
  const eggQuery='select to_jsonb(e) from game.local_reward_eggs e where uid='+u+' and id='+literal(fixture.egg.id);
  const ticketQuery='select to_jsonb(t) from game.local_previews t where uid='+u+' and id='+ticketId;
  assert.deepEqual(await json(sql,eggQuery),fixture.egg,'pending egg identity/genome must survive restore');
  assert.deepEqual(await json(sql,ticketQuery),fixture.ticket,'preview binding must survive restore');
  const payload={recipe_id:fixture.recipe.id,quantity:1,preview_id:fixture.ticket.id};
  // Each tamper is confined to a rolled-back transaction in the RESTORED DB.
  // The real handler must reject it without consuming the original ticket.
  const invalid={epoch:'session_epoch=session_epoch+1',config:'config=config+1',revision:'revision=revision+1',
    expiry:"expires=clock_timestamp()-interval '1 second'",payload:"payload=jsonb_set(payload,'{quantity}','2')"};
  const beforeInvalid=await json(sql,'select jsonb_build_object(\'revision\',(select revision from game.accounts where uid='+u+'),\'registry\',(select count(*) from game.request_registry where uid='+u+'),\'ledger\',(select count(*) from game.ledger_entries where uid='+u+'))');
  for(const [name,assignment] of Object.entries(invalid)) {
    const plan=command(fixture,'craft.commit',payload);
    const result=await execute(sql,plan,'begin;update game.local_previews set '+assignment+' where id='+ticketId+';',';rollback;');
    assert.equal(result.status,'rejected',name);assert.equal(result.error_code,'PREVIEW_EXPIRED',name);
    assert.deepEqual(await json(sql,ticketQuery),fixture.ticket,name+' preserves ticket after rollback');
  }
  const afterInvalid=await json(sql,'select jsonb_build_object(\'revision\',(select revision from game.accounts where uid='+u+'),\'registry\',(select count(*) from game.request_registry where uid='+u+'),\'ledger\',(select count(*) from game.ledger_entries where uid='+u+'))');
  assert.deepEqual(afterInvalid,beforeInvalid);
  const balances=await json(sql,'select jsonb_object_agg(resource,amount) from game.balances where uid='+u);
  const items=await json(sql,'select jsonb_object_agg(item_id,qty) from game.local_items where uid='+u);
  const gearCount=Number(await sql('select count(*) from game.local_gear where uid='+u));
  const craft=command(fixture,'craft.commit',payload);
  const crafted=await execute(sql,craft);
  assert.equal(crafted.status,'committed','restored live preview can still commit');
  assert.deepEqual(await execute(sql,craft),crafted,'consumed preview does not break exact receipt replay');
  const reused=await execute(sql,command(fixture,'craft.commit',payload));
  assert.equal(reused.error_code,'PREVIEW_EXPIRED','new request cannot reuse consumed preview');
  assert.equal(Number(await sql('select count(*) from game.local_gear where uid='+u)),gearCount+1);
  const afterBalances=await json(sql,'select jsonb_object_agg(resource,amount) from game.balances where uid='+u);
  const afterItems=await json(sql,'select jsonb_object_agg(item_id,qty) from game.local_items where uid='+u);
  for(const cost of fixture.preview.cost.resources)assert.equal(afterBalances[cost.resource_id],balances[cost.resource_id]-cost.amount);
  for(const cost of fixture.preview.cost.items)assert.equal(afterItems[cost.item_id],items[cost.item_id]-cost.quantity);
  assert.equal(await sql('select count(*) from game.local_previews where id='+ticketId),'0');

  const mailPayload={entitlement_id:fixture.egg.inbox_id};
  const fullRequest=command(fixture,'mail.claim',mailPayload),full=await execute(sql,fullRequest);
  assert.equal(full.error_code,'FEATURE_LOCKED','full restored nest keeps the pending egg');
  assert.deepEqual(await json(sql,eggQuery),fixture.egg);
  // Private fixture setup opens exactly the next catalog nest slot. No egg
  // row is deleted, reminted or changed to make room for delivery.
  const nextNest=fixture.nest.level+2-(fixture.nest.level%2);
  await sql("begin;select game.lock_active_account("+u+");update game.local_tutorial set starter_buildings=(select jsonb_agg(case when b->>'def_id'='BLD_003' then b||jsonb_build_object('level',"+nextNest+") else b end order by ord) from jsonb_array_elements(starter_buildings) with ordinality t(b,ord)) where uid="+u+";select game.local_farm_journal("+u+",1,date_trunc('milliseconds',clock_timestamp()));commit;");
  assert.deepEqual(await execute(sql,fullRequest),full,'old rejected identity does not become a new claim');
  const mail=command(fixture,'mail.claim',mailPayload),delivered=await execute(sql,mail);
  assert.equal(delivered.status,'committed');assert.equal(delivered.ledger_ids.length,0,'delivery does not repeat quest gold');
  assert.deepEqual(await execute(sql,mail),delivered);
  const repeated=await execute(sql,command(fixture,'mail.claim',mailPayload));
  assert.equal(repeated.error_code,'ALREADY_CLAIMED');
  assert.deepEqual(await json(sql,eggQuery),{...fixture.egg,stored:true},'delivery preserves the original egg');
  assert.equal(await sql('select count(*) from game.reward_claims where uid='+u+' and claim_key='+literal('egg:'+fixture.egg.inbox_id)),'1');
  assert.deepEqual(await json(sql,'select jsonb_object_agg(resource,amount) from game.balances where uid='+u),afterBalances);
  assert.equal(Number(await sql('select count(*) from game.local_reward_eggs where uid='+u+' and stored')),fixture.capacity+1);
  return {nonempty_pending_egg:true,nonempty_preview:true,preview_rejections:Object.keys(invalid),
    restored_preview_commits_once:true,full_nest_preserves_egg:true,egg_delivery_once:true,egg_identity_unchanged:true};
}
