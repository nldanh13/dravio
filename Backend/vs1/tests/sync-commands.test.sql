begin;
create extension if not exists pgtap with schema extensions;
set local search_path=public,extensions,pg_catalog;
select no_plan();
insert into auth.users(id) values ('13000000-0000-4000-8000-000000000001'),('13000000-0000-4000-8000-000000000002');
insert into auth.sessions(id,user_id,created_at,updated_at) values
 ('23000000-0000-4000-8000-000000000001','13000000-0000-4000-8000-000000000001',now(),now()),
 ('23000000-0000-4000-8000-000000000002','13000000-0000-4000-8000-000000000002',now(),now());
insert into game.accounts(uid) values ('13000000-0000-4000-8000-000000000001'),('13000000-0000-4000-8000-000000000002');
select game.bind_session('13000000-0000-4000-8000-000000000001','23000000-0000-4000-8000-000000000001',now()+interval '1 hour');
select game.bind_session('13000000-0000-4000-8000-000000000002','23000000-0000-4000-8000-000000000002',now()+interval '1 hour');
-- Fixture helper is transaction-local and NOT a runtime endpoint.
create function pg_temp.admit(req uuid, h text, cfg bigint=1, current_cfg bigint=1, allowed boolean=true, expected bigint=null)
returns jsonb language sql as $$
 select game.admit_sync('13000000-0000-4000-8000-000000000001','23000000-0000-4000-8000-000000000001',1,
 req,'quest.claim',repeat(h,64),cfg,expected,current_cfg,allowed)
$$;
select is(pg_temp.admit('33000000-0000-4000-8000-000000000001','a')->>'status','admitted','first request admitted');
select is(pg_temp.admit('33000000-0000-4000-8000-000000000001','a')->>'status','pending','duplicate cannot execute again');
select throws_ok($q$select pg_temp.admit('33000000-0000-4000-8000-000000000001','b')$q$,'P0001','REQUEST_CONFLICT','same ID changed hash');
select throws_ok($q$set constraints game.sync_must_finish immediate$q$,'23514','Unfinished synchronous command','unfinished command cannot commit');
select throws_ok($q$select game.finish_sync('13000000-0000-4000-8000-000000000001','23000000-0000-4000-8000-000000000001',1,'33000000-0000-4000-8000-000000000001','committed','{}',null,null)$q$,'23514','Incomplete synchronous settlement','cannot commit without revision');
create temp table saved as select game.finish_sync('13000000-0000-4000-8000-000000000001','23000000-0000-4000-8000-000000000001',1,'33000000-0000-4000-8000-000000000001','rejected',null,'NOT_READY','{}') as receipt;
select is(pg_temp.admit('33000000-0000-4000-8000-000000000001','a',1,2,false)->'receipt',receipt,'exact terminal retry precedes new gate/config') from saved;
select throws_ok($q$update game.request_registry set receipt='{}' where request_id='33000000-0000-4000-8000-000000000001'$q$,'23514',null,'terminal receipt immutable');
select throws_ok($q$delete from game.request_registry where request_id='33000000-0000-4000-8000-000000000001'$q$,'23514',null,'durable identity cannot be deleted');
select throws_ok($q$select pg_temp.admit('33000000-0000-4000-8000-000000000002','c',1,2)$q$,'P0001','VERSION_MISMATCH','new stale config rejected');
select throws_ok($q$select pg_temp.admit('33000000-0000-4000-8000-000000000002','c',1,1,true,1)$q$,'P0001','VERSION_MISMATCH','new stale revision rejected');
select is(pg_temp.admit('33000000-0000-4000-8000-000000000002','c',1,1,false)->>'status','blocked','blocked admission not terminal');
select is(count(*)::integer,1,'no row persisted for transient/new gate failure') from game.request_registry;
select is(pg_temp.admit('33000000-0000-4000-8000-000000000002','c')->>'status','admitted','same ID may retry after gate opens');
select throws_ok($q$select game.finish_sync('13000000-0000-4000-8000-000000000001','23000000-0000-4000-8000-000000000001',1,'33000000-0000-4000-8000-000000000002','rejected',null,'BUSY','{}')$q$,'23514',null,'transient busy cannot become receipt');
-- Simulated handler writes (not gameplay): one journal revision, no asset grant.
update game.accounts set revision=1 where uid='13000000-0000-4000-8000-000000000001';
insert into game.revision_log(uid,revision,config_version,delta) values ('13000000-0000-4000-8000-000000000001',1,'1','{}');
select is(game.finish_sync('13000000-0000-4000-8000-000000000001','23000000-0000-4000-8000-000000000001',1,'33000000-0000-4000-8000-000000000002','committed','{}',null,null)->>'revision','1','fixture receipt records committed revision');
select throws_ok($q$select game.admit_sync('13000000-0000-4000-8000-000000000001','23000000-0000-4000-8000-000000000002',1,'33000000-0000-4000-8000-000000000002','quest.claim',repeat('c',64),1,null,1,true)$q$,'28000',null,'foreign Auth binding cannot read receipt');
select ok(not has_function_privilege('authenticated','game.admit_sync(uuid,uuid,bigint,uuid,text,text,bigint,bigint,bigint,boolean)','EXECUTE'),'no public admission RPC');
set constraints game.sync_must_finish immediate;
select * from finish();
rollback;
