// Current-checkout C# / Auth / HTTP / DB fixture. No hosted URL or public seed.
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { spawn } from 'node:child_process';
import { existsSync,realpathSync,statSync } from 'node:fs';
import { resolve } from 'node:path';
import { disposableDatabase,startLocalHttp,literal,localCommandSql } from './local-http-fixture.mjs';
import { provisionLocalTutorial } from './local-tutorial-account.mjs';
import { fixtureRules } from '../lib/p1-fixture.mjs';
import { farmRules } from '../lib/tutorial-farm-rules.mjs';
import { loadCatalog } from '../../../GameData/resolve-implementation.mjs';
let stage='disposable guard';
try {
  const root=realpathSync(process.cwd());
  assert.equal(root,process.env.DRAVIO_VS1_DISPOSABLE);
  assert.match(root,/\/dravio-vs1\.[A-Za-z0-9]+$/);
  assert.equal(statSync(root).mode&0o077,0);
  assert.ok(existsSync(resolve(root,'.dravio-vs1-disposable')));
  assert.ok(!existsSync(resolve(root,'supabase/.temp/project-ref')));
  const dll=process.env.DRAVIO_E2E_DLL;
  assert.ok(dll?.endsWith('/TutorialE2E.dll')&&existsSync(dll));
  const db=await disposableDatabase();
  const account=await provisionLocalTutorial(db),uid=literal(account.identity.uid);
  const server=await startLocalHttp(db);
  const input={origin:server.base+'/',auth_base:db.auth.base,auth_public_key:db.auth.apiKey,
    email:account.credentials.email,password:account.credentials.password,uid:account.identity.uid,initial_food:account.opening.food};
  const sqlJson=async statement=>JSON.parse(await db.sql(statement));
  async function child(mode,extra={}) {
    await new Promise((resolve,reject)=>{
      const process=spawn('dotnet',[dll,...(mode?[mode]:[])],{stdio:['pipe','inherit','inherit']});
      const timer=setTimeout(()=>process.kill(),180000);
      process.on('error',()=>{clearTimeout(timer);reject(Error('Cannot start C# inventory fixture'));});
      process.on('close',code=>{clearTimeout(timer);code===0?resolve():reject(Error('C# inventory fixture failed'));});
      process.stdin.on('error',()=>process.kill());
      process.stdin.end(JSON.stringify({...input,...extra}));
    });
  }
  const epoch=async()=>Number(await db.sql('select epoch from game.sessions where uid='+uid));
  const gold=async()=>Number(await db.sql("select amount from game.balances where uid="+uid+" and resource='gold'"));
  const count=async(table,filter='')=>Number(await db.sql('select count(*) from game.'+table+' where uid='+uid+filter));
  try {
    stage='complete real tutorial in C#';
    await child();
    assert.equal(await count('reward_claims'," and claim_key like 'tutorial:%'"),11);
    assert.equal(await db.sql('select completed from game.local_tutorial where uid='+uid),'11');
    assert.equal(await db.sql('select level from game.local_starter_dragons where uid='+uid),'2');
    stage='private inventory fixture inputs';
    const rules=fixtureRules(),recipe=rules.recipes.REC_002,skill=rules.skills.SKL_001;
    const gearDefinition=rules.gear[recipe.output.gear_id];
    assert.equal(gearDefinition.slot,'attack');
    const stock=new Map(recipe.input_items.map(item=>[item.id,item.qty]));
    for(const [id,qty] of [[skill.learn_scroll_id,1],[rules.book,rules.book_cost[0]],
      [rules.equipment.enhance_stone_id,rules.equipment.enhance_stones[0]]])stock.set(id,(stock.get(id)||0)+qty);
    for(const [id,qty] of stock)await db.sql('insert into game.local_items(uid,item_id,qty) values('+[uid,literal(id),qty].join(',')+')');
    // DLY_04 was earned by the real tutorial harvest. Advance only its expiry
    // in this private fixture so mail.claim has an earned daily entitlement.
    const mailId=await db.sql("with chosen as (select entitlement_id from game.local_reward_rights where uid="+uid+" and source_id='DLY_04' and not claimed order by period_id limit 1) update game.local_reward_rights set expires=clock_timestamp()-interval '1 second' where entitlement_id=(select entitlement_id from chosen) returning entitlement_id");
    assert.match(mailId,/^[0-9a-f-]{36}$/);
    const mailGold=rules.daily.tasks.find(task=>task.id==='DLY_04').reward.gold;
    const beforeGold=await gold();
    const common={scope:'disposable_inventory_only',skill_id:skill.id,scroll_id:skill.learn_scroll_id,
      book_cost:rules.book_cost[0],recipe_id:recipe.id,gear_definition_id:gearDefinition.id,gear_slot:gearDefinition.slot,
      mail_entitlement_id:mailId,mail_gold:mailGold};
    stage='C# skill/craft/enhance/mail and binding checks';
    await child('--p1-fixture',{...common,previous_epoch:await epoch()});
    stage='inventory database reconciliation';
    const dragonId=await db.sql('select dragon_id from game.local_starter_dragons where uid='+uid);
    const learned=await sqlJson('select jsonb_build_object(\'level\',level,\'equipped_slot\',equipped_slot) from game.local_skills where dragon_id='+literal(dragonId)+' and skill_id='+literal(skill.id));
    assert.deepEqual(learned,{level:2,equipped_slot:1});
    for(const [id] of stock)assert.equal(await db.sql('select qty from game.local_items where uid='+uid+' and item_id='+literal(id)),'0');
    const gear=await sqlJson('select to_jsonb(g) from game.local_gear g where uid='+uid);
    assert.equal(await count('local_gear'),1);assert.equal(gear.def_id,gearDefinition.id);
    assert.equal(gear.level,1);assert.equal(gear.failures,0);assert.equal(gear.dragon_id,null);
    assert.equal(await gold(),beforeGold-recipe.cost.gold-rules.equipment.enhance_gold_base[0]*rules.equipment.era_multiplier[0]+mailGold);
    for(const endpoint of ['skill.learn','skill.upgrade','skill.equip','craft.commit','gear.enhance','mail.claim'])
      assert.equal(await count('request_registry'," and state='committed' and endpoint="+literal(endpoint)),1,endpoint+' settles once');
    for(const endpoint of ['craft.commit','gear.enhance','mail.claim'])
      assert.equal(await count('ledger_entries',' and ref_type='+literal(endpoint)),1,endpoint+' posts once');
    assert.equal(await db.sql('select claimed from game.local_reward_rights where entitlement_id='+literal(mailId)),'t');
    assert.equal(await db.sql('select level from game.local_starter_dragons where uid='+uid),'2','ordinary gameplay never levels beyond tutorial');

    stage='real feed with explicit synthetic food input for gear fixture';
    const equipLevel=Math.max(rules.equipment.slot_unlock_level[gearDefinition.slot],gearDefinition.min_dragon_level);
    const xp=loadCatalog('dragon_xp_levels').data.find(row=>row.level===equipLevel).cumulative_xp;
    const tutorial=farmRules(),feedQty=xp-tutorial.feed_total_xp;
    assert.ok(feedQty>0);
    const originalCheck=await db.sql("select pg_get_constraintdef(oid) from pg_constraint where conrelid='game.local_starter_dragons'::regclass and conname='local_first_feed_state'");
    const session=await sqlJson('select jsonb_build_object(\'sessionId\',verified_session_id,\'epoch\',epoch) from game.sessions where uid='+uid);
    const inputRequest=literal(randomUUID());
    // A private disposable test input, recorded in the ledger. Real manual
    // feeding earns the level; no XP write or constraint exception is used.
    await db.sql('begin;select game.admit_sync('+[uid,literal(session.sessionId),session.epoch,inputRequest,"'quest.claim'","repeat('b',64)",1,'null',1,'true'].join(',')+');'+
      'select game.wallet_post('+[uid,inputRequest,"'food'",feedQty,"'care_fixture_input'","'gear-equip'"].join(',')+');'+
      'select game.local_farm_journal('+uid+",1,date_trunc('milliseconds',clock_timestamp()));"+
      'select game.finish_sync('+[uid,literal(session.sessionId),session.epoch,inputRequest,"'committed'","'{}'::jsonb",'null','null'].join(',')+');commit;');
    const careRequest={request_id:randomUUID(),session_epoch:session.epoch,config_version:1,payload:{dragon_id:dragonId,food_qty:feedQty}};
    const carePlan=localCommandSql({uid:account.identity.uid,sessionId:session.sessionId},'dragon.feed',Buffer.from(JSON.stringify(careRequest)));
    const careReceipt=await db.transact(carePlan.statement,carePlan.validate);
    assert.equal(careReceipt.status,'committed');assert.equal(careReceipt.result.xp_granted,feedQty);
    assert.deepEqual(await db.transact(carePlan.statement,carePlan.validate),careReceipt);
    assert.equal(await db.sql('select xp_total from game.local_starter_dragons where uid='+uid),String(xp));
    assert.equal(await count('local_manual_feeds'),1);
    await child('--p1-gear-fixture',{...common,previous_epoch:await epoch(),equip_level:equipLevel,gear_id:gear.id});
    const afterGear=await sqlJson('select to_jsonb(g) from game.local_gear g where uid='+uid);
    assert.deepEqual(afterGear,gear,'equip then unequip preserves gear identity, level and pity');
    assert.equal(await count('request_registry'," and state='committed' and endpoint='gear.equip'"),1);
    assert.equal(await count('request_registry'," and state='committed' and endpoint='gear.unequip'"),1);
    assert.equal(await gold(),beforeGold-recipe.cost.gold-rules.equipment.enhance_gold_base[0]*rules.equipment.era_multiplier[0]+mailGold);
    assert.equal(await db.sql("select pg_get_constraintdef(oid) from pg_constraint where conrelid='game.local_starter_dragons'::regclass and conname='local_first_feed_state'"),originalCheck);
    assert.equal(await db.sql('select count(*) from game.balances b where uid='+uid+' and amount<>(select coalesce(sum(delta),0) from game.ledger_entries l where l.uid=b.uid and l.resource=b.resource)'),'0');
    console.log(JSON.stringify({status:'PASS',scope:'disposable_inventory_only',real_tutorial:true,real_local_auth:true,
      inventory_committed_actions:8,craft_instances:1,enhance_debits:1,mail_grants:1,skill_level:2,equip_level:equipLevel,
      equip_reached_by_manual_feed:true,synthetic_food_input:feedQty,manual_feeds:1,founder_constraints_unchanged:true,ledger_mismatch:0,full_bag_projection:false,unity_or_production:false}));
  } finally {await server.close();}
} catch(error) {
  console.error('P1 HTTP C# fixture failed at '+stage+': '+error.name);
  process.exitCode=1;
}
