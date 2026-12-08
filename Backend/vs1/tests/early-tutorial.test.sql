begin;
create extension if not exists pgtap with schema extensions;
set local search_path=public,extensions,pg_catalog;
select no_plan();
insert into auth.users(id) values ('17000000-0000-4000-8000-000000000001');
insert into auth.sessions(id,user_id,created_at,updated_at) values
 ('27000000-0000-4000-8000-000000000001','17000000-0000-4000-8000-000000000001',now(),now());
insert into game.accounts(uid) values ('17000000-0000-4000-8000-000000000001');
select game.initialize_wallet('17000000-0000-4000-8000-000000000001','37000000-0000-4000-8000-000000000001',1,'{"gold":1500,"food":500,"wood":1000,"stone":600,"crystal":0,"diamond":50}');
select game.enroll_local_tutorial('17000000-0000-4000-8000-000000000001',1,now()+interval '1 hour',
 '[{"building_id":"hq","def_id":"BLD_001","level":1,"x":-6,"y":0,"rotation":0,"buffer_amount":0,"buffer_resource":null},
 {"building_id":"builder","def_id":"BLD_002","level":1,"x":0,"y":0,"rotation":0,"buffer_amount":0,"buffer_resource":null},
 {"building_id":"nest","def_id":"BLD_003","level":1,"x":5,"y":0,"rotation":0,"buffer_amount":0,"buffer_resource":null}]');
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select is(game.bootstrap_projection('17000000-0000-4000-8000-000000000001','27000000-0000-4000-8000-000000000001',now()+interval '1 hour',1)->>'status','ready','real starter state projected');
create function pg_temp.step(req uuid,endpoint text,rev bigint,payload jsonb) returns jsonb language sql as $$
 select game.run_early_tutorial('17000000-0000-4000-8000-000000000001','27000000-0000-4000-8000-000000000001',1,req,endpoint,
 encode(sha256(convert_to(endpoint||rev::text||payload::text,'UTF8')),'hex'),1,rev,payload)
$$;
select is(pg_temp.step('37000000-0000-4000-8000-000000000002','intro.complete_or_skip',0,'{"mode":"skip"}')->>'error_code','REQ_MISSING','intro cannot bypass region');
create temp table saved as select pg_temp.step('37000000-0000-4000-8000-000000000003','region.profile_confirm',0,'{}') receipt;
select is(receipt->'result'->>'step_id','TUT_001','region proof advances step one') from saved;
select is(pg_temp.step('37000000-0000-4000-8000-000000000003','region.profile_confirm',0,'{}'),receipt,'exact retry same receipt despite newer revision') from saved;
select is(pg_temp.step('37000000-0000-4000-8000-000000000004','region.profile_confirm',1,'{}')->>'error_code','ALREADY_CLAIMED','new ID cannot repeat region');
select is(pg_temp.step('37000000-0000-4000-8000-000000000005','intro.complete_or_skip',1,'{"mode":"skip"}')->>'error_code','NOT_READY','skip blocked before 3 seconds');
select pg_sleep(3.1);
select is(pg_temp.step('37000000-0000-4000-8000-000000000006','intro.complete_or_skip',1,'{"mode":"complete"}')->>'error_code','NOT_READY','complete still blocked before 15 seconds');
select is(pg_temp.step('37000000-0000-4000-8000-000000000007','intro.complete_or_skip',1,'{"mode":"skip"}')->'result'->>'step_id','TUT_002','skip succeeds after server timer');
select is(revision,2::bigint,'two committed revisions only') from game.accounts;
select is(count(*)::integer,2,'one claim per step') from game.reward_claims where claim_key like 'tutorial:%';
select is(amount,500::bigint,'intro and region do not mint or spend') from game.balances where resource='food';
select is(game.read_projection('17000000-0000-4000-8000-000000000001','27000000-0000-4000-8000-000000000001',1,1,0,1)->'changes'->1->'tutorial_completed','["TUT_001","TUT_002"]'::jsonb,'delta exposes ordered prefix');
select is((select snapshot->'tutorial_completed' from game.read_projections),'["TUT_001","TUT_002"]'::jsonb,'snapshot agrees with committed progression');
select ok(not has_function_privilege('authenticated','game.run_early_tutorial(uuid,uuid,bigint,uuid,text,text,bigint,bigint,jsonb)','EXECUTE'),'local fixture not public RPC');
set constraints all immediate;
select * from finish();
rollback;
