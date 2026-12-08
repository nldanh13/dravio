begin;
create extension if not exists pgtap with schema extensions;
set local search_path=public,extensions,pg_catalog;
select no_plan();
-- Disposable Auth row fixtures, NOT real sign-in/token verification.
insert into auth.users(id) values
 ('11000000-0000-4000-8000-000000000001'),('11000000-0000-4000-8000-000000000002');
insert into auth.sessions(id,user_id,created_at,updated_at) values
 ('22000000-0000-4000-8000-000000000001','11000000-0000-4000-8000-000000000001',now(),now()),
 ('22000000-0000-4000-8000-000000000002','11000000-0000-4000-8000-000000000001',now(),now()),
 ('22000000-0000-4000-8000-000000000003','11000000-0000-4000-8000-000000000002',now(),now()),
 ('22000000-0000-4000-8000-000000000004','11000000-0000-4000-8000-000000000001',now(),now());
insert into game.accounts(uid) values
 ('11000000-0000-4000-8000-000000000001'),('11000000-0000-4000-8000-000000000002');

select is(game.bind_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000001',now()+interval '1 hour'),
 '{"status":"bound","session_epoch":1}'::jsonb,'first bind epoch 1');
select is(game.bind_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000002',now()+interval '1 hour'),
 '{"status":"takeover_required","expected_previous_epoch":1}'::jsonb,'new binding requires takeover');
select is(game.bind_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000001',now()+interval '1 hour')->>'session_epoch','1','same binding does not increment');
select throws_ok($q$select game.bind_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000003',now()+interval '1 hour')$q$,'28000',null,'other UID cannot bind');
select throws_ok($q$select game.takeover_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000002','33000000-0000-4000-8000-000000000001',1,false,1,now()+interval '1 hour')$q$,'22023',null,'confirmation mandatory');

create temp table test_receipt as
select game.takeover_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000002','33000000-0000-4000-8000-000000000001',1,true,1,now()+interval '1 hour') as receipt;
select is(receipt->>'session_epoch','2','confirmed takeover increments once') from test_receipt;
select is(game.takeover_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000002','33000000-0000-4000-8000-000000000001',1,true,2,now()+interval '2 hours'),receipt,'retry returns original receipt even after config update') from test_receipt;
select throws_ok($q$select game.takeover_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000002','33000000-0000-4000-8000-000000000001',2,true,1,now()+interval '1 hour')$q$,'P0001','REQUEST_CONFLICT','same key changed input');
select throws_ok($q$select game.takeover_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000001','33000000-0000-4000-8000-000000000001',1,true,1,now()+interval '1 hour')$q$,'P0001','SESSION_REPLACED','old binding cannot read receipt');
select throws_ok($q$select game.takeover_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000004','33000000-0000-4000-8000-000000000002',1,true,1,now()+interval '1 hour')$q$,'P0001','SESSION_REPLACED','stale epoch cannot take over');
select throws_ok($q$select game.require_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000001',1)$q$,'P0001','SESSION_REPLACED','old session cannot mutate');
select lives_ok($q$select game.require_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000002',2)$q$,'current session accepted');
select is(count(*)::integer,1,'only one takeover receipt recorded') from game.request_registry;
select is(revision,0::bigint,'takeover does not change gameplay revision') from game.accounts where uid='11000000-0000-4000-8000-000000000001';
select ok(not has_function_privilege('authenticated','game.takeover_session(uuid,uuid,uuid,bigint,boolean,bigint,timestamptz)','EXECUTE'),'no direct client takeover function');
update game.sessions set expires_at=now()-interval '1 second' where uid='11000000-0000-4000-8000-000000000001';
select is(game.bind_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000002',now()+interval '1 hour')->>'status','takeover_required','expired binding requires explicit takeover');
select throws_ok($q$select game.require_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000002',2)$q$,'P0001','SESSION_REPLACED','expired gameplay binding denied');
delete from auth.sessions where id='22000000-0000-4000-8000-000000000002';
select throws_ok($q$select game.bind_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000002',now()+interval '1 hour')$q$,'28000',null,'deleted auth session denied');
update game.accounts set status='locked' where uid='11000000-0000-4000-8000-000000000001';
select throws_ok($q$select game.bind_session('11000000-0000-4000-8000-000000000001','22000000-0000-4000-8000-000000000001',now()+interval '1 hour')$q$,'P0001',null,'locked account denied');
select * from finish();
rollback;
