begin;
create extension if not exists pgtap with schema extensions;
set local search_path = public, extensions, pg_catalog;
select no_plan();

select ok(not has_schema_privilege('anon','game','USAGE'), 'anon cannot access private schema');
select ok(not has_schema_privilege('authenticated','game','USAGE'), 'authenticated cannot access private schema');
select ok(not has_schema_privilege('service_role','game','USAGE'), 'service_role not a direct writer');
select ok(not has_function_privilege('authenticated','game.lock_active_account(uuid)','EXECUTE'), 'internal lock not callable by client');
select ok(bool_and(c.relrowsecurity), 'all private tables have RLS')
from pg_class c join pg_namespace n on n.oid=c.relnamespace where n.nspname='game' and c.relkind='r';
select is(count(*)::integer,30,'private foundation, construction, inventory, entitlement, care and hatchery tables')
from pg_class c join pg_namespace n on n.oid=c.relnamespace where n.nspname='game' and c.relkind='r';
select ok(not exists(
  select 1 from pg_class c join pg_namespace n on n.oid=c.relnamespace
  cross join (values ('anon'),('authenticated'),('service_role')) as r(role_name)
  where n.nspname='game' and c.relkind='r'
    and (has_table_privilege(r.role_name,c.oid,'SELECT') or
         has_table_privilege(r.role_name,c.oid,'INSERT') or
         has_table_privilege(r.role_name,c.oid,'UPDATE') or
         has_table_privilege(r.role_name,c.oid,'DELETE'))
), 'all client/API roles lack direct table privileges');

-- Fake users only; the entire test is rolled back. Not Auth provider evidence.
insert into auth.users(id) values ('10000000-0000-4000-8000-000000000001'),('10000000-0000-4000-8000-000000000002');
insert into game.accounts(uid) select id from auth.users
where id in ('10000000-0000-4000-8000-000000000001','10000000-0000-4000-8000-000000000002');
select lives_ok($q$select game.lock_active_account('10000000-0000-4000-8000-000000000001')$q$, 'active account can be locked by DB owner');
select throws_ok($q$select game.lock_active_account('10000000-0000-4000-8000-000000000003')$q$,'P0001',null,'missing account cannot be locked');
insert into game.balances(uid,resource,amount) values ('10000000-0000-4000-8000-000000000001','gold',100);
select throws_ok($q$update game.balances set reserved=101$q$,'23514',null,'reservation cannot exceed balance');
select throws_ok($q$update game.balances set amount=-1$q$,'23514',null,'negative balance rejected');
select throws_ok($q$insert into game.balances(uid,resource) values ('10000000-0000-4000-8000-000000000001','fake')$q$,'23514',null,'unknown resource rejected');

insert into game.request_registry(uid,request_id,endpoint,payload_hash,config_version,state)
values ('10000000-0000-4000-8000-000000000001','20000000-0000-4000-8000-000000000001','quest.claim',repeat('a',64),'fixture','pending'),
       ('10000000-0000-4000-8000-000000000002','20000000-0000-4000-8000-000000000001','quest.claim',repeat('a',64),'fixture','pending'),
       ('10000000-0000-4000-8000-000000000001','20000000-0000-4000-8000-000000000002','quest.claim',repeat('b',64),'fixture','pending');
select is(count(*)::integer,3,'request keys scoped by UID') from game.request_registry;
select throws_ok($q$insert into game.request_registry select * from game.request_registry where uid='10000000-0000-4000-8000-000000000001' limit 1$q$,'23505',null,'duplicate registry key blocked');
select throws_ok($q$update game.request_registry set state='committed',terminal_at=now() where uid='10000000-0000-4000-8000-000000000001'$q$,'23514',null,'terminal requires receipt or valid tombstone');
select throws_ok($q$update game.request_registry set state='committed',terminal_at=now(),tombstoned_at=now() where uid='10000000-0000-4000-8000-000000000001'$q$,'23514',null,'premature receipt pruning blocked');
insert into game.reward_claims(uid,claim_key,request_id) values ('10000000-0000-4000-8000-000000000001','fixture:reward','20000000-0000-4000-8000-000000000001');
select throws_ok($q$insert into game.reward_claims(uid,claim_key,request_id) values ('10000000-0000-4000-8000-000000000001','fixture:reward','20000000-0000-4000-8000-000000000002')$q$,'23505',null,'second request cannot claim same reward key');
select throws_ok($q$insert into game.ledger_entries(uid,request_id,line_no,resource,delta,ref_type,ref_id) values ('10000000-0000-4000-8000-000000000001','20000000-0000-4000-8000-000000000003',1,'gold',100,'fixture','test')$q$,'23503',null,'ledger must reference same owner request');

set local role anon;
select throws_ok($q$select * from game.accounts$q$,'42501',null,'anon direct read denied');
reset role;
set local role authenticated;
select throws_ok($q$select * from game.accounts$q$,'42501',null,'authenticated direct read denied');
select throws_ok($q$update game.balances set amount=999$q$,'42501',null,'authenticated direct mutation denied');
reset role;
select * from finish();
rollback;
