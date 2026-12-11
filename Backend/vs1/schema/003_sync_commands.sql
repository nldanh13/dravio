-- VS1-C: trusted synchronous command primitives; no public RPC or gameplay grant.
begin;
alter table game.request_registry
  add column sync_xid xid8,
  add column sync_revision_before bigint,
  add constraint sync_marker_pair check (
    (sync_xid is null and sync_revision_before is null) or
    (sync_xid is not null and sync_revision_before is not null and sync_revision_before >= 0)
  );

-- Ordinary commands must reach a terminal state in their admission transaction.
-- Battle pending and takeover remain on their dedicated paths in the SAME registry.
create function game.check_sync_terminal() returns trigger
language plpgsql security invoker set search_path=pg_catalog as $$
begin
  if new.sync_xid is not null and exists (
    select 1 from game.request_registry
    where uid=new.uid and request_id=new.request_id and state='pending'
  ) then
    raise exception 'Unfinished synchronous command' using errcode='23514';
  end if;
  return null;
end;
$$;
create constraint trigger sync_must_finish after insert or update on game.request_registry
deferrable initially deferred for each row execute function game.check_sync_terminal();

-- Protect the admitted identity and terminal receipt from accidental rewriting/deletion.
-- Tombstone pruning for these rows needs a separately reviewed retention procedure.
create function game.protect_sync_registry() returns trigger
language plpgsql security invoker set search_path=pg_catalog as $$
begin
  if old.sync_xid is not null then
    if tg_op='DELETE' then
      raise exception 'Cannot delete synchronous command identity' using errcode='23514';
    end if;
    if old.state<>'pending' or
       (new.uid,new.request_id,new.endpoint,new.payload_hash,new.config_version,new.sync_xid,new.sync_revision_before,new.created_at)
       is distinct from
       (old.uid,old.request_id,old.endpoint,old.payload_hash,old.config_version,old.sync_xid,old.sync_revision_before,old.created_at)
       or new.state='pending' then
      raise exception 'Cannot rewrite synchronous command identity or receipt' using errcode='23514';
    end if;
  end if;
  if tg_op='DELETE' then return old; end if;
  return new;
end;
$$;
create trigger sync_registry_guard before update or delete on game.request_registry
for each row execute function game.protect_sync_registry();

-- p_hash from the trusted raw decoder only. p_current_config and p_new_allowed
-- must be resolved by the server under the UID transaction (not client fields).
-- They are not a substitute for the missing config/policy/catch-up/endpoint handlers.
create function game.admit_sync(
 p_uid uuid,p_session uuid,p_epoch bigint,p_request uuid,p_endpoint text,
 p_hash text,p_config bigint,p_expected bigint,p_current_config bigint,p_new_allowed boolean
) returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare r game.request_registry%rowtype; rev bigint; xid xid8;
begin
  if p_request is null or p_request='00000000-0000-0000-0000-000000000000'::uuid
    or p_hash is null or p_hash !~ '^[0-9a-f]{64}$'
    or p_config is null or p_config not between 1 and 9007199254740991
    or (p_expected is not null and p_expected not between 0 and 9007199254740991)
    or p_endpoint is null or p_endpoint not in (
      'region.profile_confirm','intro.complete_or_skip','leader.create','tutorial.find_egg',
      'tutorial.place_egg','tutorial.hatch_complete','tutorial.dragon_seen','tutorial.build_farm',
      'tutorial.feed','tutorial.complete','dragon.feed','dragon.feed_all','building.collect',
      'building.collect_all','building.create','building.upgrade','egg.hatch_start',
      'egg.hatch_claim','quest.claim','mail.claim','skill.learn','skill.equip','skill.upgrade',
      'gear.equip','gear.unequip','gear.enhance','craft.commit')
    or (p_expected is null and p_endpoint in (
      'region.profile_confirm','intro.complete_or_skip','leader.create','tutorial.find_egg',
      'tutorial.place_egg','tutorial.hatch_complete','tutorial.dragon_seen','tutorial.build_farm',
      'tutorial.feed','tutorial.complete','dragon.feed_all','building.collect_all')) then
    raise exception 'Invalid synchronous command parameters' using errcode='22023';
  end if;
  perform game.require_session(p_uid,p_session,p_epoch);
  select * into r from game.request_registry where uid=p_uid and request_id=p_request;
  if found then
    if r.endpoint<>p_endpoint or r.payload_hash<>p_hash or r.config_version<>p_config::text then
      raise exception 'REQUEST_CONFLICT' using errcode='P0001';
    end if;
    if r.receipt is not null and r.state in ('committed','rejected') then
      return jsonb_build_object('status','receipt','receipt',r.receipt);
    end if;
    if r.tombstoned_at is not null then
      return jsonb_build_object('status','tombstoned');
    end if;
    -- Never execute a second copy, even within the same transaction.
    return jsonb_build_object('status','pending');
  end if;
  -- Admission checks follow exact receipt recovery. No registry row for transient failure.
  if p_current_config is distinct from p_config then
    raise exception 'VERSION_MISMATCH' using errcode='P0001';
  end if;
  if p_new_allowed is distinct from true then
    return jsonb_build_object('status','blocked');
  end if;
  select revision into rev from game.accounts where uid=p_uid;
  if rev>9007199254740991 then raise exception 'Revision outside wire range' using errcode='22023'; end if;
  if p_expected is not null and p_expected<>rev then
    raise exception 'VERSION_MISMATCH' using errcode='P0001';
  end if;
  xid:=pg_current_xact_id();
  insert into game.request_registry(uid,request_id,endpoint,payload_hash,config_version,state,sync_xid,sync_revision_before)
    values(p_uid,p_request,p_endpoint,p_hash,p_config::text,'pending',xid,rev);
  return jsonb_build_object('status','admitted','revision_before',rev);
end;
$$;

-- Call after the trusted handler applies ALL domain writes in the same transaction.
-- A committed state-changing result needs exactly one revision and its journal row.
-- No-op semantics, actual typed result validation and complete ledger reconciliation
-- remain unimplemented. Rejected handlers must not mutate assets; the checks below
-- catch ledger/claim/revision effects, not every possible domain-table write.
create function game.finish_sync(
 p_uid uuid,p_session uuid,p_epoch bigint,p_request uuid,p_status text,
 p_result jsonb,p_error_code text,p_error_params jsonb
) returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare r game.request_registry%rowtype; rev bigint; at_time timestamptz; receipt_body jsonb; ids jsonb;
begin
  perform game.require_session(p_uid,p_session,p_epoch);
  select * into r from game.request_registry where uid=p_uid and request_id=p_request;
  if not found or r.state<>'pending' or r.sync_xid is distinct from pg_current_xact_id() then
    raise exception 'No admitted synchronous command in this transaction' using errcode='P0001';
  end if;
  select revision into rev from game.accounts where uid=p_uid;
  if rev>9007199254740991 then raise exception 'Revision outside wire range' using errcode='22023'; end if;
  at_time:=clock_timestamp();
  receipt_body:=jsonb_build_object('request_id',p_request,'status',p_status,'revision',rev,
    'server_time',to_char(at_time at time zone 'UTC','YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'));
  if p_status='committed' then
    if jsonb_typeof(p_result) is distinct from 'object' or p_error_code is not null or p_error_params is not null
      or rev<>r.sync_revision_before+1 or not exists (
        select 1 from game.revision_log where uid=p_uid and revision=rev and config_version=r.config_version
      ) then raise exception 'Incomplete synchronous settlement' using errcode='23514'; end if;
    select coalesce(jsonb_agg(id order by line_no),'[]'::jsonb) into ids
      from game.ledger_entries where uid=p_uid and request_id=p_request;
    receipt_body:=receipt_body||jsonb_build_object('result',p_result,'ledger_ids',ids);
  elsif p_status='rejected' then
    if p_result is not null or p_error_code is null or p_error_code='' or
       p_error_code in ('BUSY','BATTLE_BUSY','SESSION_REPLACED','VERSION_MISMATCH','REQUEST_CONFLICT')
       or jsonb_typeof(p_error_params) is distinct from 'object' or rev<>r.sync_revision_before
       or exists (select 1 from game.ledger_entries where uid=p_uid and request_id=p_request)
       or exists (select 1 from game.reward_claims where uid=p_uid and request_id=p_request)
    then raise exception 'Invalid terminal rejection' using errcode='23514'; end if;
    receipt_body:=receipt_body||jsonb_build_object('error_code',p_error_code,'error_params',p_error_params);
  else raise exception 'Invalid terminal status' using errcode='22023';
  end if;
  update game.request_registry set state=p_status,receipt=receipt_body,terminal_at=at_time
    where uid=p_uid and request_id=p_request;
  return receipt_body;
end;
$$;
revoke all on all functions in schema game from public,anon,authenticated,service_role;
commit;
