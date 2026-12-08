-- Trusted loopback integration read wrappers. No grants or production policy.
begin;
create function game.local_fixture_config(p_uid uuid,p_session uuid) returns bigint
language plpgsql security invoker set search_path=pg_catalog as $$
declare v bigint;
begin
 perform game.lock_active_account(p_uid);
 perform game.assert_auth_binding(p_uid,p_session);
 select config_version into v from game.local_tutorial where uid=p_uid and fixture_region_until>clock_timestamp();
 if not found then raise exception 'Local fixture denied' using errcode='P0001';end if;
 return v;
end;
$$;
create function game.local_read_bootstrap(p_uid uuid,p_session uuid) returns jsonb
language plpgsql security invoker set search_path=pg_catalog as $$
declare v bigint; binding jsonb; epoch bigint;
begin
 v:=game.local_fixture_config(p_uid,p_session);
 binding:=game.bind_session(p_uid,p_session,clock_timestamp()+interval '10 minutes');
 if binding->>'status'='takeover_required' then
  return binding||jsonb_build_object('server_time',game.wire_time(clock_timestamp()));
 end if;
 epoch:=(binding->>'session_epoch')::bigint;
 perform game.require_session(p_uid,p_session,epoch);
 perform game.refresh_early_tutorial(p_uid,v);
 return game.read_projection(p_uid,p_session,epoch,v,null,null);
end;
$$;
create function game.local_read_delta(p_uid uuid,p_session uuid,p_epoch bigint,p_config bigint,p_since bigint)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare v bigint; rev bigint;
begin
 perform game.require_session(p_uid,p_session,p_epoch);
 v:=game.local_fixture_config(p_uid,p_session);
 select revision into rev from game.accounts where uid=p_uid;
 if p_config is distinct from v or p_since is null or p_since<0 or p_since>rev then
   raise exception 'VERSION_MISMATCH' using errcode='P0001';
 end if;
 perform game.refresh_early_tutorial(p_uid,v);
 return game.read_projection(p_uid,p_session,p_epoch,v,p_since,p_config);
end;
$$;
create function game.local_takeover(p_uid uuid,p_session uuid,p_request uuid,p_expected bigint,p_confirm boolean)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare v bigint; receipt jsonb;
begin
 v:=game.local_fixture_config(p_uid,p_session);
 receipt:=game.takeover_session(p_uid,p_session,p_request,p_expected,p_confirm,v,clock_timestamp()+interval '10 minutes');
 -- Existing takeover stores PostgreSQL timestamptz serialization. Normalize
 -- at the local wire boundary, identically on replay; do not rewrite registry.
 return jsonb_set(receipt,'{server_time}',to_jsonb(game.wire_time((receipt->>'server_time')::timestamptz)));
end;
$$;
revoke all on all functions in schema game from public,anon,authenticated,service_role;
commit;
