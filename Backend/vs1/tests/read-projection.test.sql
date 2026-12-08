begin;
create extension if not exists pgtap with schema extensions;
set local search_path=public,extensions,pg_catalog;
select no_plan();
insert into auth.users(id) values ('16000000-0000-4000-8000-000000000001'),('16000000-0000-4000-8000-000000000002');
insert into auth.sessions(id,user_id,created_at,updated_at) values
 ('26000000-0000-4000-8000-000000000001','16000000-0000-4000-8000-000000000001',now(),now()),
 ('26000000-0000-4000-8000-000000000002','16000000-0000-4000-8000-000000000001',now(),now()),
 ('26000000-0000-4000-8000-000000000003','16000000-0000-4000-8000-000000000002',now(),now());
insert into game.accounts(uid) values ('16000000-0000-4000-8000-000000000001'),('16000000-0000-4000-8000-000000000002');
select game.initialize_wallet('16000000-0000-4000-8000-000000000001','36000000-0000-4000-8000-000000000001',1,'{"gold":100,"food":50,"wood":0,"stone":0,"crystal":0,"diamond":0}');
create function pg_temp.snap(rev bigint) returns jsonb language sql as $$
  select jsonb_build_object('revision',rev,'as_of',game.wire_time(now()),
    'wallet',(select jsonb_agg(jsonb_build_object('resource_id',resource,'amount',amount,'reserved',reserved) order by resource)
      from game.balances where uid='16000000-0000-4000-8000-000000000001'),
    'hq_level',1,'tutorial_completed','[]'::jsonb,'buildings','[]'::jsonb,'active_dragons','[]'::jsonb,
    'owned_count',0,'preserved_count',0,'eggs','[]'::jsonb,'jobs','[]'::jsonb,'quests','[]'::jsonb,
    'tutorial_state','{"leader":null,"intro_started_at":null,"starter_egg_id":null,"starter_hatch_job_id":null,"starter_dragon_id":null,"starter_farm_id":null}'::jsonb)
$$;
create function pg_temp.read(p_since bigint,p_config bigint=1) returns jsonb language sql as $$
 select game.read_projection('16000000-0000-4000-8000-000000000001','26000000-0000-4000-8000-000000000001',1,1,p_since,p_config)
$$;
select throws_ok($q$select game.bootstrap_projection('16000000-0000-4000-8000-000000000001','26000000-0000-4000-8000-000000000001',now()+interval '1 hour',1)$q$,'P0001',null,'no invented snapshot');
select is(count(*)::integer,0,'failed bootstrap does not persist binding') from game.sessions;
select game.publish_projection('16000000-0000-4000-8000-000000000001',1,pg_temp.snap(0),1000);
select ok(not game.projection_ready('16000000-0000-4000-8000-000000000001',1,now()-interval '1 second'),'syncing blocks fresh admission');
select is(game.bootstrap_projection('16000000-0000-4000-8000-000000000001','26000000-0000-4000-8000-000000000001',now()+interval '1 hour',1)->>'status','syncing','bootstrap syncing snapshot');
select ok(not (game.bootstrap_projection('16000000-0000-4000-8000-000000000001','26000000-0000-4000-8000-000000000002',now()+interval '1 hour',1)?'snapshot'),'foreign binding receives challenge only');
select game.publish_projection('16000000-0000-4000-8000-000000000001',1,pg_temp.snap(0),null);
select ok(game.projection_ready('16000000-0000-4000-8000-000000000001',1,now()-interval '1 second'),'ready checkpoint usable at settled time');
select is(pg_temp.read(0)->'changes','[]'::jsonb,'current revision empty delta');
select throws_ok($q$select pg_temp.read(1)$q$,'P0001','VERSION_MISMATCH','future cursor rejected');
select throws_ok($q$select pg_temp.read(0,2)$q$,'P0001','VERSION_MISMATCH','stale client config rejected');
select throws_ok($q$select game.publish_projection('16000000-0000-4000-8000-000000000001',1,pg_temp.snap(0)||'{"wallet":[]}',null)$q$,'23514',null,'projection must agree with authoritative wallet');
select throws_ok($q$select game.publish_projection('16000000-0000-4000-8000-000000000001',1,pg_temp.snap(0)||'{"hq_level":2}',null)$q$,'23514',null,'same revision cannot change state');
update game.accounts set revision=1 where uid='16000000-0000-4000-8000-000000000001';
select throws_ok($q$select pg_temp.read(0)$q$,'P0001',null,'stale projection not exposed');
insert into game.revision_log(uid,revision,config_version,delta) values ('16000000-0000-4000-8000-000000000001',1,'1','{"revision":1}');
select game.publish_projection('16000000-0000-4000-8000-000000000001',1,pg_temp.snap(1),null);
select is(pg_temp.read(0)->>'status','delta','contiguous journal candidate');
-- Generate complete revision *keys* for boundary/fallback tests, not domain wire deltas.
insert into game.revision_log(uid,revision,config_version,delta)
select '16000000-0000-4000-8000-000000000001',g,'1',jsonb_build_object('revision',g) from generate_series(2,1001) g;
update game.accounts set revision=1001 where uid='16000000-0000-4000-8000-000000000001';
select game.publish_projection('16000000-0000-4000-8000-000000000001',1,pg_temp.snap(1001),null);
select is(jsonb_array_length(pg_temp.read(1)->'changes'),1000,'exactly 1000 revisions allowed');
select is(pg_temp.read(0)->>'status','ready','1001 gap falls back to snapshot');
delete from game.revision_log where uid='16000000-0000-4000-8000-000000000001' and revision=500;
select is(pg_temp.read(1)->>'status','ready','missing revision falls back to snapshot');
insert into game.revision_log(uid,revision,config_version,delta) values ('16000000-0000-4000-8000-000000000001',500,'1','{"revision":500}');
update game.revision_log set delta=jsonb_build_object('revision',1001,'padding',repeat('x',1000001)) where uid='16000000-0000-4000-8000-000000000001' and revision=1001;
select is(pg_temp.read(1000)->>'status','ready','oversize delta falls back to snapshot');
select throws_ok($q$select game.read_projection('16000000-0000-4000-8000-000000000001','26000000-0000-4000-8000-000000000003',1,1,0,1)$q$,'28000',null,'other UID cannot read');
select ok(not has_function_privilege('authenticated','game.read_projection(uuid,uuid,bigint,bigint,bigint,bigint)','EXECUTE'),'private read not exposed');
set constraints all immediate;
select * from finish();
rollback;
