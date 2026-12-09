begin;
create extension if not exists pgtap with schema extensions;
set local search_path=public,extensions,pg_catalog;
select no_plan();
insert into auth.users(id) values ('16000000-0000-4000-8000-000000000001'),('16000000-0000-4000-8000-000000000002');
insert into auth.sessions(id,user_id,created_at,updated_at) values
 ('26000000-0000-4000-8000-000000000001','16000000-0000-4000-8000-000000000001',now(),now()),
 ('26000000-0000-4000-8000-000000000002','16000000-0000-4000-8000-000000000002',now(),now());
insert into game.accounts(uid) select id from auth.users where id in ('16000000-0000-4000-8000-000000000001','16000000-0000-4000-8000-000000000002');
do $$begin
 perform game.bind_session('16000000-0000-4000-8000-000000000001','26000000-0000-4000-8000-000000000001',now()+interval '1 hour');
 perform game.bind_session('16000000-0000-4000-8000-000000000002','26000000-0000-4000-8000-000000000002',now()+interval '1 hour');
end;$$;
insert into game.local_battle_fixture_roster values
 ('16000000-0000-4000-8000-000000000001','46000000-0000-4000-8000-000000000001'),
 ('16000000-0000-4000-8000-000000000002','46000000-0000-4000-8000-000000000002');
-- Temporary convenience functions exist only in this rolled-back test.
create function pg_temp.prepare(p_request uuid,p_hash text default repeat('a',64),p_allowed boolean default true)
returns jsonb language sql as $$
 select game.local_battle_prepare_fixture('16000000-0000-4000-8000-000000000001','26000000-0000-4000-8000-000000000001',
  1,p_request,p_hash,1,1,p_allowed,array['46000000-0000-4000-8000-000000000001'::uuid],'{"fixture":true}'::jsonb,'fixture-v1',repeat('b',64))
$$;
create temp table test_battle as select (pg_temp.prepare('36000000-0000-4000-8000-000000000001')->>'battle_id')::uuid as bid;
select is(count(*)::int,1,'one pending registry') from game.request_registry where endpoint='battle.resolve';
select is(count(*)::int,1,'one reservation') from game.local_battle_reservations;
select is((pg_temp.prepare('36000000-0000-4000-8000-000000000001',repeat('a',64),false)->>'battle_id')::uuid,bid,'exact retry before policy') from test_battle;
select throws_ok($q$select pg_temp.prepare('36000000-0000-4000-8000-000000000001',repeat('z',64))$q$,'22023',null,'malformed hash');
select throws_ok($q$select pg_temp.prepare('36000000-0000-4000-8000-000000000001',repeat('c',64))$q$,'P0001','REQUEST_CONFLICT','changed hash');
select is(pg_temp.prepare('36000000-0000-4000-8000-000000000002')->>'status','busy','one active UID');
select is(count(*)::int,1,'busy no new registry') from game.request_registry;
select throws_ok($q$select game.local_battle_prepare_fixture('16000000-0000-4000-8000-000000000002','26000000-0000-4000-8000-000000000002',1,'36000000-0000-4000-8000-000000000002',repeat('a',64),1,1,true,array['46000000-0000-4000-8000-000000000001'::uuid],'{}','fixture-v1',repeat('b',64))$q$,'P0001','NOT_OWNED','foreign dragon denied');
select throws_ok($q$select game.local_battle_claim_fixture('16000000-0000-4000-8000-000000000002',bid,true,false) from test_battle$q$,'P0001',null,'foreign worker UID denied');
select is(game.local_battle_claim_fixture('16000000-0000-4000-8000-000000000001',bid,true,false)->>'attempt','1','first claim') from test_battle;
select is(game.local_battle_claim_fixture('16000000-0000-4000-8000-000000000001',bid,false,false)->>'status','pending','live worker retains lease') from test_battle;
select is(game.local_battle_check_fence_fixture(uid,battle_id,attempt,snapshot_hash,engine_version,1,config_checksum),'fence_valid','current fence') from game.local_battle_jobs;
select is(game.local_battle_check_fence_fixture(uid,battle_id,0,snapshot_hash,engine_version,1,config_checksum),'stale_worker','stale attempt denied') from game.local_battle_jobs;
select is(game.local_battle_check_fence_fixture(uid,battle_id,attempt,snapshot_hash,engine_version,2,config_checksum),'stale_worker','wrong config denied') from game.local_battle_jobs;
select is(game.local_battle_check_fence_fixture(uid,battle_id,attempt,repeat('d',64),engine_version,1,config_checksum),'stale_worker','wrong snapshot denied') from game.local_battle_jobs;
select throws_ok($q$update game.local_battle_jobs set snapshot='{"changed":true}'$q$,'23514',null,'snapshot immutable');
select throws_ok($q$update game.local_battle_jobs set attempt=2$q$,'23514',null,'cannot reclaim live lease');
select throws_ok($q$delete from game.request_registry where endpoint='battle.resolve'$q$,'23514',null,'durable ID cannot disappear');
set constraints all immediate;
set constraints all deferred;
-- Test corrupt reservation by forcing deferred check inside pgTAP subtransaction.
select throws_ok($q$do $$begin delete from game.local_battle_reservations; set constraints all immediate;end;$$$q$,'23514',null,'partial unlock fails at constraint check');
select is(count(*)::int,1,'failed unlock rolled back') from game.local_battle_reservations;
update game.accounts set status='locked' where uid='16000000-0000-4000-8000-000000000001';
select is(game.local_battle_check_fence_fixture(uid,battle_id,attempt,snapshot_hash,engine_version,1,config_checksum),'policy_blocked','locked account cannot finalize') from game.local_battle_jobs;
create temp table aborted_receipt as select game.local_battle_claim_fixture('16000000-0000-4000-8000-000000000001',bid,true,false)->'receipt' as receipt from test_battle;
select is(receipt->>'error_code','BATTLE_ABORTED','policy abort receipt') from aborted_receipt;
select is(count(*)::int,0,'abort releases reservation') from game.local_battle_reservations;
select is(count(*)::int,0,'no ledger writes') from game.ledger_entries;
select is(count(*)::int,0,'no reward claims') from game.reward_claims;
update game.accounts set status='active' where uid='16000000-0000-4000-8000-000000000001';
select is(pg_temp.prepare('36000000-0000-4000-8000-000000000001')->'receipt',receipt,'exact terminal replay') from aborted_receipt;
select is(game.local_battle_check_fence_fixture(uid,battle_id,attempt,snapshot_hash,engine_version,1,config_checksum),'terminal','old worker terminal') from game.local_battle_jobs;
select is(pg_temp.prepare('36000000-0000-4000-8000-000000000002')->>'status','prepared','new job after abort');
select is(game.local_battle_claim_fixture('16000000-0000-4000-8000-000000000001',bid,true,false)->>'status','receipt','late recovery reads old receipt') from test_battle;
select is(count(*)::int,1,'late recovery preserves new reservation') from game.local_battle_reservations;
-- Seed an already expired worker for the other UID using SQL fixture data.
-- Real claim function still uses DB clock; no sleep and no test clock override.
insert into game.request_registry(uid,request_id,endpoint,payload_hash,config_version,state,created_at)
values('16000000-0000-4000-8000-000000000002','36000000-0000-4000-8000-000000000003','battle.resolve',repeat('a',64),'1','pending',now()-interval '60 seconds');
insert into game.local_battle_jobs(battle_id,uid,request_id,engine_version,config_checksum,snapshot,snapshot_hash,seed_private,created_at,deadline_at,attempt,lease_until,state,dragon_ids)
values('56000000-0000-4000-8000-000000000003','16000000-0000-4000-8000-000000000002','36000000-0000-4000-8000-000000000003','fixture-v1',repeat('b',64),'{}',encode(sha256(convert_to('{}','UTF8')),'hex'),decode(repeat('01',32),'hex'),now()-interval '60 seconds',now()+interval '60 seconds',1,now()-interval '30 seconds','running',array['46000000-0000-4000-8000-000000000002'::uuid]);
insert into game.local_battle_reservations values('46000000-0000-4000-8000-000000000002','16000000-0000-4000-8000-000000000002','56000000-0000-4000-8000-000000000003');
select is(game.local_battle_check_fence_fixture(uid,battle_id,1,snapshot_hash,engine_version,1,config_checksum),'stale_worker','expired lease denied') from game.local_battle_jobs where battle_id='56000000-0000-4000-8000-000000000003';
select is(game.local_battle_claim_fixture('16000000-0000-4000-8000-000000000002','56000000-0000-4000-8000-000000000003',true,false)->>'attempt','2','expired lease reclaim');
select is(encode(seed_private,'hex'),repeat('01',32),'seed preserved') from game.local_battle_jobs where battle_id='56000000-0000-4000-8000-000000000003';
select is(game.local_battle_check_fence_fixture(uid,battle_id,1,snapshot_hash,engine_version,1,config_checksum),'stale_worker','old worker fenced after reclaim') from game.local_battle_jobs where battle_id='56000000-0000-4000-8000-000000000003';
select ok(not has_function_privilege('authenticated','game.local_battle_claim_fixture(uuid,uuid,boolean,boolean)','EXECUTE'),'no client worker execute');
select ok(not has_table_privilege('service_role','game.local_battle_jobs','SELECT'),'no API role snapshot access');
set local role authenticated;
select throws_ok($q$select * from game.local_battle_jobs$q$,'42501',null,'client cannot read private seed');
reset role;
set constraints all immediate;
select * from finish();
rollback;
