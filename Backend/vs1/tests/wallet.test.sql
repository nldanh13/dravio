begin;
create extension if not exists pgtap with schema extensions;
set local search_path=public,extensions,pg_catalog;
select no_plan();
insert into auth.users(id) values ('14000000-0000-4000-8000-000000000001');
insert into auth.sessions(id,user_id,created_at,updated_at) values ('24000000-0000-4000-8000-000000000001','14000000-0000-4000-8000-000000000001',now(),now());
insert into game.accounts(uid) values ('14000000-0000-4000-8000-000000000001');
-- Fixture-only amounts. Production provisioner must use opening-wallet resolver.
select game.initialize_wallet('14000000-0000-4000-8000-000000000001','34000000-0000-4000-8000-000000000001',1,'{"gold":100,"food":50,"wood":0,"stone":0,"crystal":0,"diamond":0}');
select game.initialize_wallet('14000000-0000-4000-8000-000000000001','34000000-0000-4000-8000-000000000099',1,'{"gold":100,"food":50,"wood":0,"stone":0,"crystal":0,"diamond":0}');
select is(count(*)::integer,6,'six wallet rows, retry no top-up') from game.balances;
select is(sum(delta),150::numeric,'initial ledger is exact') from game.ledger_entries;
select game.bind_session('14000000-0000-4000-8000-000000000001','24000000-0000-4000-8000-000000000001',now()+interval '1 hour');
create function pg_temp.admit_wallet(req uuid) returns jsonb language sql as $$
 select game.admit_sync('14000000-0000-4000-8000-000000000001','24000000-0000-4000-8000-000000000001',1,req,'building.create',repeat('d',64),1,null,1,true)
$$;
create function pg_temp.commit_wallet(req uuid) returns jsonb language plpgsql as $$
declare rev bigint;
begin
 update game.accounts set revision=revision+1 where uid='14000000-0000-4000-8000-000000000001' returning revision into rev;
 insert into game.revision_log(uid,revision,config_version,delta) values ('14000000-0000-4000-8000-000000000001',rev,'1','{}');
 return game.finish_sync('14000000-0000-4000-8000-000000000001','24000000-0000-4000-8000-000000000001',1,req,'committed','{}',null,null);
end;
$$;
select pg_temp.admit_wallet('34000000-0000-4000-8000-000000000002');
select game.wallet_hold('14000000-0000-4000-8000-000000000001','34000000-0000-4000-8000-000000000002','44000000-0000-4000-8000-000000000001','54000000-0000-4000-8000-000000000001','gold',60);
select is(reserved,60::bigint,'hold is not debit') from game.balances where resource='gold';
select is(amount,100::bigint,'balance unchanged by hold') from game.balances where resource='gold';
select throws_ok($q$select game.wallet_post('14000000-0000-4000-8000-000000000001','34000000-0000-4000-8000-000000000002','gold',-41,'fixture','x')$q$,'23514',null,'cannot spend reserved amount');
select pg_temp.commit_wallet('34000000-0000-4000-8000-000000000002');
select pg_temp.admit_wallet('34000000-0000-4000-8000-000000000003');
select game.wallet_close_hold('14000000-0000-4000-8000-000000000001','34000000-0000-4000-8000-000000000003','44000000-0000-4000-8000-000000000001','54000000-0000-4000-8000-000000000001','gold',true);
select is(amount,40::bigint,'consume debits held amount once') from game.balances where resource='gold';
select is(reserved,0::bigint,'consume removes hold') from game.balances where resource='gold';
select throws_ok($q$select game.wallet_close_hold('14000000-0000-4000-8000-000000000001','34000000-0000-4000-8000-000000000003','44000000-0000-4000-8000-000000000001','54000000-0000-4000-8000-000000000001','gold',true)$q$,'23514',null,'hold cannot be consumed again');
select pg_temp.commit_wallet('34000000-0000-4000-8000-000000000003');
select pg_temp.admit_wallet('34000000-0000-4000-8000-000000000004');
select game.wallet_hold('14000000-0000-4000-8000-000000000001','34000000-0000-4000-8000-000000000004','44000000-0000-4000-8000-000000000002','54000000-0000-4000-8000-000000000002','gold',20);
select game.wallet_close_hold('14000000-0000-4000-8000-000000000001','34000000-0000-4000-8000-000000000004','44000000-0000-4000-8000-000000000002','54000000-0000-4000-8000-000000000002','gold',false);
select is(amount,40::bigint,'release cannot mint gold') from game.balances where resource='gold';
select ok(game.claim_once('14000000-0000-4000-8000-000000000001','34000000-0000-4000-8000-000000000004','fixture:once'),'claim first wins');
select ok(not game.claim_once('14000000-0000-4000-8000-000000000001','34000000-0000-4000-8000-000000000004','fixture:once'),'claim duplicate false');
select game.wallet_post('14000000-0000-4000-8000-000000000001','34000000-0000-4000-8000-000000000004','gold',7,'fixture','once');
select pg_temp.commit_wallet('34000000-0000-4000-8000-000000000004');
select is(amount,47::bigint,'reward grant only once in fixture') from game.balances where resource='gold';
select throws_ok($q$update game.ledger_entries set delta=99$q$,'23514',null,'ledger append only');
select ok(not has_function_privilege('authenticated','game.wallet_post(uuid,uuid,text,bigint,text,text)','EXECUTE'),'no public wallet grant');
set constraints all immediate;
select pass('deferred wallet and registry invariants hold');
select * from finish();
rollback;
