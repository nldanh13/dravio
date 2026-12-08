-- VS1-B: private session primitives. NOT wire endpoints or an Auth adapter.
begin;
alter table game.request_registry add column takeover_session_id uuid;
alter table game.request_registry add constraint registry_takeover_binding
  check ((endpoint = 'session.takeover') = (takeover_session_id is not null));

-- Verified UID/session must originate in the trusted token verifier, never request JSON.
-- Check the live Auth row too; existence is necessary, not sufficient JWT verification.
-- p_expires_at is a trusted gameplay-session policy deadline, not a client clock or JWT exp.
create function game.assert_auth_binding(p_uid uuid, p_session uuid)
returns void language plpgsql security invoker set search_path = pg_catalog as $$
begin
  if p_uid is null or p_session is null or not exists (
    select 1 from auth.sessions s where s.id=p_session and s.user_id=p_uid
      and (s.not_after is null or s.not_after > clock_timestamp())
  ) then
    raise exception 'Invalid auth binding' using errcode='28000';
  end if;
end;
$$;

-- First binding is atomic under the UID lock. No snapshot is fabricated.
-- 'bound' is an internal state; adapter must still settle/read the complete snapshot.
create function game.bind_session(p_uid uuid, p_session uuid, p_expires_at timestamptz)
returns jsonb language plpgsql security invoker set search_path = pg_catalog as $$
declare
  current_session game.sessions%rowtype;
  at_time timestamptz;
begin
  perform game.lock_active_account(p_uid);
  perform game.assert_auth_binding(p_uid,p_session);
  at_time := clock_timestamp();
  if p_expires_at is null or not isfinite(p_expires_at) or p_expires_at <= at_time then
    raise exception 'Invalid trusted deadline' using errcode='22023';
  end if;
  select * into current_session from game.sessions where uid=p_uid;
  if not found then
    insert into game.sessions(uid,verified_session_id,epoch,expires_at,updated_at)
      values(p_uid,p_session,1,p_expires_at,at_time);
    return jsonb_build_object('status','bound','session_epoch',1);
  end if;
  if current_session.verified_session_id=p_session
    and current_session.revoked_at is null and current_session.expires_at>at_time then
    -- Bootstrap does not silently renew or replace an existing gameplay session.
    return jsonb_build_object('status','bound','session_epoch',current_session.epoch);
  end if;
  return jsonb_build_object('status','takeover_required',
    'expected_previous_epoch',current_session.epoch);
end;
$$;

-- Admission check only; call in the SAME transaction as protected state access.
-- This checks neither feature gates nor config, catch-up, or entitlement.
create function game.require_session(p_uid uuid,p_session uuid,p_epoch bigint)
returns void language plpgsql security invoker set search_path = pg_catalog as $$
begin
  perform game.lock_active_account(p_uid);
  perform game.assert_auth_binding(p_uid,p_session);
  if p_epoch is null or not exists (
    select 1 from game.sessions where uid=p_uid and verified_session_id=p_session
      and epoch=p_epoch and revoked_at is null and expires_at>clock_timestamp()
  ) then
    raise exception 'SESSION_REPLACED' using errcode='P0001';
  end if;
end;
$$;

-- Fixed-shape canonical JSON (keys already sorted, only safe positive integers).
-- Unlike ordinary mutations, takeover has no client config_version; on retry use
-- the admitted config from the stored registry row. This choice needs adapter review.
create function game.takeover_hash(p_epoch bigint,p_config bigint)
returns text language sql immutable strict security invoker set search_path=pg_catalog as $$
  select encode(sha256(convert_to(
    format('{"config_version":%s,"endpoint":"session.takeover","payload":{"confirm":true,"expected_previous_epoch":%s,"protocol_version":1}}',
      p_config,p_epoch),'UTF8')),'hex');
$$;

-- Confirmed takeover; trusted adapter must verify token, protocol, region/policy
-- and config before calling. No grants to client/API roles, no public RPC.
create function game.takeover_session(
  p_uid uuid,p_session uuid,p_request uuid,p_expected bigint,p_confirm boolean,
  p_config bigint,p_expires_at timestamptz
) returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare
  s game.sessions%rowtype;
  r game.request_registry%rowtype;
  at_time timestamptz;
  receipt_body jsonb;
  request_hash text;
  account_revision bigint;
begin
  if p_confirm is distinct from true or p_request is null
    or p_request='00000000-0000-0000-0000-000000000000'::uuid
    or p_expected is null or p_expected not between 1 and 9007199254740991
    or p_config is null or p_config not between 1 and 9007199254740991 then
    raise exception 'Invalid takeover parameters' using errcode='22023';
  end if;
  perform game.lock_active_account(p_uid);
  perform game.assert_auth_binding(p_uid,p_session);
  at_time := clock_timestamp();
  select * into s from game.sessions where uid=p_uid;
  if not found then raise exception 'SESSION_REPLACED' using errcode='P0001'; end if;

  select * into r from game.request_registry where uid=p_uid and request_id=p_request;
  if found then
    if r.endpoint <> 'session.takeover' then
      raise exception 'REQUEST_CONFLICT' using errcode='P0001';
    end if;
    -- No receipt or hash comparison result from another binding.
    if r.takeover_session_id is distinct from p_session
      or s.verified_session_id is distinct from p_session
      or s.revoked_at is not null or s.expires_at <= at_time then
      raise exception 'SESSION_REPLACED' using errcode='P0001';
    end if;
    if r.payload_hash <> game.takeover_hash(p_expected,r.config_version::bigint) then
      raise exception 'REQUEST_CONFLICT' using errcode='P0001';
    end if;
    if r.state <> 'committed' or r.receipt is null
      or (r.receipt->>'session_epoch')::bigint is distinct from s.epoch then
      -- Tombstones never admit the same ID again. No new wire error invented.
      raise exception 'SESSION_REPLACED' using errcode='P0001';
    end if;
    return r.receipt;
  end if;

  if s.epoch <> p_expected then
    raise exception 'SESSION_REPLACED' using errcode='P0001';
  end if;
  if s.verified_session_id=p_session and s.revoked_at is null and s.expires_at>at_time then
    -- No replacement when this binding is already active; stale duplicate with a new key.
    raise exception 'SESSION_REPLACED' using errcode='P0001';
  end if;
  if s.epoch >= 9007199254740991 or p_expires_at is null
    or not isfinite(p_expires_at) or p_expires_at<=at_time then
    raise exception 'Invalid trusted deadline or epoch overflow' using errcode='22023';
  end if;
  select revision into account_revision from game.accounts where uid=p_uid;
  if account_revision>9007199254740991 then
    raise exception 'Revision outside wire range' using errcode='22023';
  end if;
  request_hash := game.takeover_hash(p_expected,p_config);
  receipt_body := jsonb_build_object('status','committed','request_id',p_request,
    'server_time',at_time,'session_epoch',s.epoch+1,
    'config_version',p_config,'revision',account_revision);
  update game.sessions set verified_session_id=p_session,epoch=s.epoch+1,
    expires_at=p_expires_at,revoked_at=null,updated_at=at_time where uid=p_uid;
  insert into game.request_registry(uid,request_id,endpoint,payload_hash,config_version,
    state,receipt,terminal_at,created_at,takeover_session_id)
  values(p_uid,p_request,'session.takeover',request_hash,p_config::text,'committed',
    receipt_body,at_time,at_time,p_session);
  return receipt_body;
end;
$$;

revoke all on all functions in schema game from public, anon, authenticated, service_role;
commit;
