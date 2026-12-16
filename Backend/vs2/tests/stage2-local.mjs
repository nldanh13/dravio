// Real disposable Auth and SQL, controlled hatch origin and worker outputs.
// This exercises transaction boundaries independently of combat balance.
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { setTimeout as sleep } from 'node:timers/promises';
import { disposableDatabase, localCommandSql, literal } from '../../vs1/tests/local-http-fixture.mjs';
import { provisionLocalTutorial } from '../../vs1/tests/local-tutorial-account.mjs';
import { readStage, prepareBattle, claimBattle, finalizeBattle, runEngine } from '../lib/stage2-db.mjs';
import { localFounderGrowth } from '../lib/local-founder-growth.mjs';

const bytes=v=>Buffer.from(JSON.stringify(v));
let phase='guard';
try {
  const root=process.cwd();
  assert.equal(process.env.DRAVIO_VS2_DISPOSABLE,root);
  assert.match(root,/\/dravio-vs2\.[A-Za-z0-9]+$/);
  const db=await disposableDatabase();
  const run=steps=>db.transact(steps,JSON.parse);
  const {identity}=await provisionLocalTutorial(db);
  const uid=literal(identity.uid);
  const scalar=sql=>db.sql(sql);
  console.log('PostgreSQL server '+await scalar('show server_version'));
  const rev=async()=>Number(await scalar('select revision from game.accounts where uid='+uid));
  const command=async(endpoint,body)=>{
    phase=endpoint;
    const plan=localCommandSql(identity,endpoint,bytes(body));
    return db.transact(plan.statement,plan.validate);
  };
  const step=async(endpoint,payload={})=>{
    const receipt=await command(endpoint,{session_epoch:1,request_id:randomUUID(),config_version:1,
      expected_revision:await rev(),payload});
    assert.equal(receipt.status,'committed');
    return receipt.result;
  };
  await command('session.bootstrap',{protocol_version:1,app_version:'local-stage2'});
  await step('region.profile_confirm');
  await sleep(3100);
  await step('intro.complete_or_skip',{mode:'skip'});
  await step('leader.create',{name:'Moc Long',template:'m'});
  const egg=await step('tutorial.find_egg');
  const hatch=await step('tutorial.place_egg',{egg_id:egg.egg_id,nest_id:'tutorial-2'});
  // Set a controlled deadline BEFORE the birth event exists. Never edit the event.
  await scalar(`update game.local_tutorial set hatch_end_at=date_trunc('milliseconds',clock_timestamp())
    -interval '4854 seconds' where uid=${uid}`);
  const {dragon_id}=await step('tutorial.hatch_complete',{job_id:hatch.job_id});
  await step('tutorial.dragon_seen',{dragon_id});
  const farm=await step('tutorial.build_farm');
  await step('building.collect',{building_id:farm.building_id});
  await step('tutorial.feed',{dragon_id});
  await step('tutorial.complete');
  phase='founder';
  const before=await run(readStage(identity,1,1));
  assert.equal(before.snapshot.active_dragons[0].age,'baby');
  const request=stage_id=>({request_id:randomUUID(),session_epoch:1,config_version:1,payload:{stage_id,
    lineup:[{dragon_id,position:0}],tactics:[{dragon_id,target_priority:'nearest',skill_order:[]}]}});
  const prepare=e=>run(prepareBattle(identity,bytes(e)));
  assert.equal((await prepare(request('PVE_001'))).error_code,'DRAGON_INELIGIBLE');
  await assert.rejects(scalar(`update game.local_founder_events set effective_at=now() where uid=${uid}`));
  const until=before.events.birth+localFounderGrowth.baby_ms-before.at_ms;
  await sleep(until+100);
  const oldRev=await rev();
  await assert.rejects(db.transact(readStage(identity,1,1),()=>{throw Error('rollback checkpoint');}),/rollback checkpoint/);
  assert.equal(await rev(),oldRev);
  const reads=await Promise.all([run(readStage(identity,1,1)),run(readStage(identity,1,1))]);
  for(const r of reads)assert.equal(r.snapshot.active_dragons[0].age,'juvenile');
  const delta=await command('session.delta',{session_epoch:1,config_version:1,since_revision:oldRev});
  assert.equal(delta.changes[0].dragons_upsert[0].age,'juvenile');
  assert.equal(await scalar(`select count(*) from game.local_founder_events where uid=${uid} and event='juvenile'
    and effective_at=(select born_at from game.local_starter_dragons where uid=${uid})+interval '4860 seconds'`),'1');
  console.log('PASS DRG_001 baby -> juvenile, 4860s, immutable events, rollback, concurrent reads and delta');
  const count=async table=>Number(await scalar(`select count(*) from game.${table} where uid=${uid}`));
  await assert.rejects(scalar(`update game.local_starter_dragons set xp_total=xp_total+1 where uid=${uid}`));
  const feedRequest=async qty=>({session_epoch:1,request_id:randomUUID(),config_version:1,
    expected_revision:await rev(),payload:{dragon_id,food_qty:qty}});
  const feed=body=>command('dragon.feed',body);
  const firstFeed=await feedRequest(1);
  const fed=await feed(firstFeed);
  assert.equal(fed.status,'committed');
  assert.equal(fed.result.xp_granted,1);
  phase='stage gates';
  assert.equal((await prepare(request('PVE_002'))).error_code,'STAGE_LOCKED');
  async function battle(stage,outcome='win',fault=false,dueUpgrade){
    phase=stage+' prepare';
    const e=request(stage);
    const pending=await prepare(e);
    assert.equal(pending.status,'pending');
    assert.deepEqual(await prepare(e),pending);
    assert.equal((await prepare(request(stage))).error_code,'BATTLE_BUSY');
    await assert.rejects(prepare({...e,expected_revision:0}),/REQUEST_CONFLICT/);
    assert.equal(await count('local_battle_reservations'),1);
    if(fault){
      assert.equal((await feed(await feedRequest(1))).error_code,'DRAGON_BUSY');
      assert.deepEqual(await feed(firstFeed),fed);
    }
    if(dueUpgrade){
      // Controlled time between prepare and finalize, with no intervening read.
      // Preserve all previous production, then run 60s at L1 and at least 120s at L2.
      await scalar(`begin;select game.lock_active_account(${uid});
        update game.local_tutorial_farms set created_at=created_at-interval '180 seconds',
          evaluated_at=evaluated_at-interval '180 seconds' where uid=${uid};
        update game.local_build_jobs j set ready_at=f.evaluated_at+interval '60 seconds'
          from game.local_tutorial_farms f where f.uid=j.uid and j.uid=${uid} and j.job_id=${literal(dueUpgrade)};
        commit`);
    }
    phase=stage+' claim';
    const worker=await run(claimBattle(identity.uid,pending.battle_id));
    const {ticket}=worker;
    assert.equal(ticket.attempt,1);
    assert.equal(worker.snapshot.stage_id,stage);
    assert.equal((await run(claimBattle(identity.uid,pending.battle_id))).kind,'pending');
    // A closed psql transaction separates this private test vector from B.
    const {battle_id,snapshot_hash,engine_version,config_version,config_checksum,dragon_ids}=ticket;
    const result={battle_id,snapshot_hash,engine_version,config_version,config_checksum,team_ids:dragon_ids,
      outcome,reason:outcome==='win'?'objective_complete':'team_defeated',ticks:100,replay_bytes:0};
    const finalize=()=>run(finalizeBattle(ticket,result));
    if(fault){
      phase='rollback and stale worker';
      await assert.rejects(run(finalizeBattle({...ticket,attempt:2},result)),/stale_worker/);
      const saved=await rev();
      await assert.rejects(db.transact(finalizeBattle(ticket,result),()=>{throw Error('rollback B');}),/rollback B/);
      assert.equal(await rev(),saved);
      assert.equal(await count('local_battle_results'),0);
      assert.equal(await count('local_battle_reservations'),1);
    }
    phase=stage+' finalize';
    const [receipt,retry]=await Promise.all([finalize(),finalize()]);
    assert.equal(receipt.status,'committed');
    assert.deepEqual(receipt,retry);
    assert.deepEqual(await prepare(e),receipt);
    assert.equal(await count('local_battle_reservations'),0);
    return receipt;
  }
  const first=await battle('PVE_001','win',true);
  assert.equal(first.result.grants.resources[0].amount,80);
  const secondFeed=await feedRequest(2);
  const [a,b]=await Promise.all([feed(secondFeed),feed(secondFeed)]);
  assert.deepEqual(a,b);
  assert.equal(a.result.xp_granted,2);
  assert.equal(await scalar(`select xp_before from game.local_manual_feeds where uid=${uid} and ordinal=2`),'131');
  await run(readStage(identity,1,1));
  assert.equal((await battle('PVE_001','loss')).ledger_ids.length,0);
  await battle('PVE_002');
  assert.equal((await prepare(request('PVE_003'))).error_code,'STAGE_LOCKED');
  // Synthetic HQ2 fixture for the gated stages only.
  await scalar(`begin;select game.lock_active_account(${uid});
    update game.local_tutorial set starter_buildings=jsonb_set(starter_buildings,'{0,level}','2') where uid=${uid};
    select game.local_farm_journal(${uid},1,date_trunc('milliseconds',clock_timestamp()));commit`);
  const upgrade=await step('building.upgrade',{building_id:farm.building_id,target_level:2,target_step:1});
  const stage3=await battle('PVE_003','win',false,upgrade.job.job_id);
  phase='farm upgrade during battle';
  assert.equal(await count('local_build_jobs'),0);
  assert.equal(await count('local_build_events'),1);
  // Inspect the battle publication itself. A later refresh must not be needed
  // to transfer the farm, settle both levels, or remove the job from the delta.
  assert.equal(await scalar(`select p.level=2 and p.origin_at=f.evaluated_at+interval '60 seconds'
    and p.produced=floor(extract(epoch from r.as_of-p.origin_at)*
      (game.farm_rules()->'build_levels'->'BLD_004_2'->>'rate_per_hour')::int/3600)
    and p.buffer=f.buffer_amount-f.produced_total+p.produced+
      floor(extract(epoch from p.origin_at-f.created_at)*(game.farm_rules()->>'rate_per_hour')::int/3600)
    and r.as_of=${literal(stage3.server_time)}::timestamptz and r.revision=${stage3.revision}
    and d.delta->'jobs_removed' ? ${literal(upgrade.job.job_id)}
    and r.snapshot->'buildings' @> jsonb_build_array(jsonb_build_object(
      'building_id',p.building_id,'level',2,'buffer_amount',p.buffer))
    from game.local_producers p join game.local_tutorial_farms f on f.uid=p.uid and f.building_id::text=p.building_id
    join game.read_projections r on r.uid=p.uid join game.revision_log d on d.uid=r.uid and d.revision=r.revision
    where p.uid=${uid}`),'t');
  await battle('PVE_004');
  for(const stage of ['PVE_001','PVE_002','PVE_003'])assert.equal((await battle(stage)).ledger_ids.length,2);
  const capped=await battle('PVE_004');
  assert.equal(capped.ledger_ids.length,0);
  phase='reconciliation';
  assert.equal(await count('local_battle_results'),9);
  assert.equal(await count('local_reward_eggs'),4);
  assert.equal(await scalar(`select count(*) from game.reward_claims where uid=${uid} and claim_key like 'pve:%'`),'7');
  assert.equal(await scalar(`select count(*) from game.ledger_entries where uid=${uid} and ref_type='battle.resolve'`),'14');
  assert.equal(await scalar(`select count(*) from game.local_items where uid=${uid} and item_id in ('ITM_063','ITM_064')`),'0');
  await command('session.bootstrap',{protocol_version:1,app_version:'local-stage2'});
  assert.deepEqual(await feed(firstFeed),fed);
  assert.deepEqual(await feed(secondFeed),a);
  assert.equal(await count('local_manual_feeds'),2);
  assert.equal(await scalar(`select sum(delta) from game.ledger_entries where uid=${uid} and ref_type='dragon_feed'`),'-3');
  assert.equal(await scalar(`select xp_total from game.local_starter_dragons where uid=${uid}`),'703');
  await assert.rejects(scalar(`update game.local_starter_dragons set xp_total=700 where uid=${uid}`));
  await run(readStage(identity,1,1));
  assert.equal(await scalar(`select count(*) from game.local_battle_results where uid=${uid} and reward_kind='repeat_win'
    and (finalized_at at time zone 'UTC')::date=((receipt->>'server_time')::timestamptz at time zone 'UTC')::date`),'3');
  // ENGINE_V1: the worker computes the outcome from the frozen snapshot and
  // private seed; finalize recomputes it and stores replay_v1 once.
  async function engineBattle(stage){
    phase=stage+' ENGINE_V1';
    const e=request(stage);
    const pending=await run(prepareBattle(identity,bytes(e),{engineVersion:'ENGINE_V1'}));
    assert.equal(pending.status,'pending');
    const worker=await run(claimBattle(identity.uid,pending.battle_id));
    assert.equal(worker.ticket.engine_version,'ENGINE_V1');
    assert.equal(worker.snapshot.battle_input.team[0].dragon_id,dragon_id);
    const result=runEngine(worker);
    assert.deepEqual(runEngine(worker),result);
    const flipped={...result,outcome:result.outcome==='win'?'loss':'win',reason:result.outcome==='win'?'team_defeated':'objective_complete'};
    await assert.rejects(run(finalizeBattle(worker.ticket,flipped)),/Engine result mismatch/);
    const [receipt,retry]=await Promise.all([run(finalizeBattle(worker.ticket,result)),run(finalizeBattle(worker.ticket,result))]);
    assert.equal(receipt.status,'committed');
    assert.deepEqual(receipt,retry);
    assert.equal(receipt.result.outcome,result.outcome);
    assert.deepEqual(receipt.result.summary,{ticks:result.ticks,reason:result.reason});
    assert.deepEqual(receipt.result.replay,{codec_version:'replay_v1',bytes:result.replay_bytes,ref:pending.battle_id});
    assert.equal(await scalar(`select encode(bytes,'base64') from game.local_battle_replays where uid=${uid} and battle_id=${literal(pending.battle_id)}`).then(x=>x.replaceAll('\n','').replaceAll('\n','')),result.replay_base64);
    await assert.rejects(scalar(`update game.local_battle_replays set codec_version='replay_v1' where uid=${uid}`));
    return {stage,outcome:result.outcome,ticks:result.ticks,replay_bytes:result.replay_bytes};
  }
  const engineRuns=[await engineBattle('PVE_001'),await engineBattle('PVE_002')];
  assert.equal(await count('local_battle_replays'),2);
  console.log(JSON.stringify({engine:'ENGINE_V1',runs:engineRuns}));
  console.log(JSON.stringify({status:'PASS',stages:4,first:4,repeat:3,loss:1,capped:1,ledger:14,
    eggs:4,xp:703,manual_feeds:2,busy_denied:true,rollback:true,stale_fenced:true,concurrent_finalize:true,worker_results:'synthetic',hq2:'fixture'}));
}catch(error){
  // Redact SQL, credentials and worker state.
  console.error('Stage 2 failure at '+phase+': '+error.name+' '+(error.code??'')+' '+(error.stack?.split('\n').find(l=>l.includes('stage2-local.mjs:'))??''));
  process.exitCode=1;
}
