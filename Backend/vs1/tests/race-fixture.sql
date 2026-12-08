-- Disposable DB only. Synthetic claims; never copied into migrations.
begin;
create schema vs1_fixture;
revoke all on schema vs1_fixture from public,anon,authenticated,service_role;
insert into auth.users(id) values
 ('15000000-0000-4000-8000-000000000001'),('15000000-0000-4000-8000-000000000002');
insert into auth.sessions(id,user_id,created_at,updated_at) values
 ('25000000-0000-4000-8000-000000000001','15000000-0000-4000-8000-000000000001',now(),now()),
 ('25000000-0000-4000-8000-000000000002','15000000-0000-4000-8000-000000000002',now(),now());
insert into game.accounts(uid) values
 ('15000000-0000-4000-8000-000000000001'),('15000000-0000-4000-8000-000000000002');
-- psql variable is a quoted JSON literal obtained from the pinned resolver.
select game.initialize_wallet('15000000-0000-4000-8000-000000000001','35000000-0000-4000-8000-000000000001',1,:'opening'::jsonb);
select game.initialize_wallet('15000000-0000-4000-8000-000000000002','35000000-0000-4000-8000-000000000001',1,:'opening'::jsonb);
select game.bind_session('15000000-0000-4000-8000-000000000001','25000000-0000-4000-8000-000000000001',now()+interval '2 hours');
select game.bind_session('15000000-0000-4000-8000-000000000002','25000000-0000-4000-8000-000000000002',now()+interval '2 hours');

create function vs1_fixture.claim(p_uid uuid,p_session uuid,p_request uuid,p_key text)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare admission jsonb; h text; rev bigint;
begin
  -- Synthetic fixed payload, fixture only; no client-mint endpoint.
  h:=encode(sha256(convert_to(p_key,'UTF8')),'hex');
  admission:=game.admit_sync(p_uid,p_session,1,p_request,'quest.claim',h,1,null,1,true);
  if admission->>'status'='receipt' then return admission->'receipt'; end if;
  if admission->>'status'<>'admitted' then raise exception 'Fixture not admitted'; end if;
  if not game.claim_once(p_uid,p_request,p_key) then
    return game.finish_sync(p_uid,p_session,1,p_request,'rejected',null,'ALREADY_CLAIMED','{}');
  end if;
  perform game.wallet_post(p_uid,p_request,'gold',7,'fixture',p_key);
  update game.accounts set revision=revision+1 where uid=p_uid returning revision into rev;
  insert into game.revision_log(uid,revision,config_version,delta) values(p_uid,rev,'1','{}');
  return game.finish_sync(p_uid,p_session,1,p_request,'committed','{}',null,null);
end;
$$;
revoke all on all functions in schema vs1_fixture from public,anon,authenticated,service_role;
commit;
