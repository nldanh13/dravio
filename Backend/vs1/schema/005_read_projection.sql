-- VS1-F: owner-scoped read projection. Derived cache, never gameplay authority.
-- Domain writers must publish the complete typed projection and journal atomically.
begin;
create table game.read_projections (
  uid uuid primary key references game.accounts(uid),
  revision bigint not null check (revision between 0 and 9007199254740991),
  config_version bigint not null check (config_version between 1 and 9007199254740991),
  as_of timestamptz not null check (isfinite(as_of)),
  snapshot jsonb not null check (jsonb_typeof(snapshot)='object'),
  retry_after_ms integer check (retry_after_ms>0),
  published_at timestamptz not null default now()
);
alter table game.read_projections enable row level security;
revoke all on game.read_projections from public,anon,authenticated,service_role;

create function game.wire_time(p_time timestamptz) returns text
language sql stable strict security invoker set search_path=pg_catalog as $$
  select to_char(p_time at time zone 'UTC','YYYY-MM-DD"T"HH24:MI:SS.MS"Z"');
$$;

-- Snapshot must originate in the trusted projection builder after all domain writes.
-- JS typed/semantic validation is mandatory, not implied by this storage check.
create function game.publish_projection(p_uid uuid,p_config bigint,p_snapshot jsonb,p_retry_after_ms integer)
returns void language plpgsql security invoker set search_path=pg_catalog as $$
declare v_revision bigint; v_time timestamptz; v_now timestamptz; previous game.read_projections%rowtype;
begin
  perform game.lock_active_account(p_uid);
  select revision into v_revision from game.accounts where uid=p_uid;
  v_now:=clock_timestamp();
  if p_config is null or p_config not between 1 and 9007199254740991
     or jsonb_typeof(p_snapshot) is distinct from 'object'
     or jsonb_typeof(p_snapshot->'revision') is distinct from 'number'
     or p_snapshot->'revision' is distinct from to_jsonb(v_revision)
     or jsonb_typeof(p_snapshot->'as_of') is distinct from 'string'
     or (p_retry_after_ms is not null and p_retry_after_ms<=0)
     or octet_length(p_snapshot::text)>1000000 then
    raise exception 'Invalid projection metadata' using errcode='23514';
  end if;
  v_time:=(p_snapshot->>'as_of')::timestamptz;
  if not isfinite(v_time) or v_time>v_now or game.wire_time(v_time)<>p_snapshot->>'as_of' then
    raise exception 'Invalid projection watermark' using errcode='23514';
  end if;
  if jsonb_typeof(p_snapshot->'wallet') is distinct from 'array' then
    raise exception 'Invalid projection wallet' using errcode='23514';
  end if;
  if jsonb_array_length(p_snapshot->'wallet')<>6
    or (select count(*) from game.balances where uid=p_uid)<>6
    or (select count(distinct item->>'resource_id') from jsonb_array_elements(p_snapshot->'wallet') item)<>6
    or exists (
      select 1 from jsonb_array_elements(p_snapshot->'wallet') item
      where not exists (
        select 1 from game.balances b where b.uid=p_uid and b.resource=item->>'resource_id'
          and item->'amount'=to_jsonb(b.amount) and item->'reserved'=to_jsonb(b.reserved)
      )
    ) then
    raise exception 'Projection wallet differs from authority' using errcode='23514';
  end if;
  select * into previous from game.read_projections where uid=p_uid;
  if found then
    if v_revision<previous.revision or v_time<previous.as_of
      or (v_revision=previous.revision and (p_config<>previous.config_version
        or (p_snapshot-'as_of') is distinct from (previous.snapshot-'as_of'))) then
      raise exception 'Projection regression or same-revision state change' using errcode='23514';
    end if;
  end if;
  if v_revision>0 and not exists(
    select 1 from game.revision_log where uid=p_uid and revision=v_revision and config_version=p_config::text
  ) then raise exception 'Projection missing journal revision' using errcode='23514'; end if;
  insert into game.read_projections(uid,revision,config_version,as_of,snapshot,retry_after_ms,published_at)
    values(p_uid,v_revision,p_config,v_time,p_snapshot,p_retry_after_ms,v_now)
    on conflict(uid) do update set revision=excluded.revision,config_version=excluded.config_version,
      as_of=excluded.as_of,snapshot=excluded.snapshot,retry_after_ms=excluded.retry_after_ms,published_at=excluded.published_at;
end;
$$;

-- This is a freshness guard for the trusted admission adapter, not a catch-up engine.
-- All required domain settlement must have occurred up to p_required_as_of.
create function game.projection_ready(p_uid uuid,p_config bigint,p_required_as_of timestamptz)
returns boolean language plpgsql security invoker set search_path=pg_catalog as $$
begin
  perform game.lock_active_account(p_uid);
  return exists(select 1 from game.read_projections p join game.accounts a using(uid)
    where p.uid=p_uid and p.config_version=p_config and p.revision=a.revision
      and p.retry_after_ms is null and p.as_of>=p_required_as_of);
end;
$$;

-- Private session read; p_config is the server-resolved config, p_client_config
-- is the submitted version for delta. No stale snapshot, no silent truncation.
-- Delta result is a candidate: trusted adapter still validates semantics and shape.
create function game.read_projection(p_uid uuid,p_session uuid,p_epoch bigint,p_config bigint,
 p_since bigint,p_client_config bigint) returns jsonb
language plpgsql security invoker set search_path=pg_catalog as $$
declare p game.read_projections%rowtype; rev bigint; now_text text; meta jsonb;
  n bigint; bytes numeric; changes jsonb;
begin
  perform game.require_session(p_uid,p_session,p_epoch);
  select revision into rev from game.accounts where uid=p_uid;
  select * into p from game.read_projections where uid=p_uid;
  if not found or p.revision<>rev or p.config_version is distinct from p_config then
    raise exception 'Read projection unavailable or stale' using errcode='P0001';
  end if;
  if p_since is not null and (p_since<0 or p_since>rev or p_client_config is distinct from p_config) then
    raise exception 'VERSION_MISMATCH' using errcode='P0001';
  end if;
  now_text:=game.wire_time(clock_timestamp());
  meta:=jsonb_build_object('server_time',now_text,'session_epoch',p_epoch,'config_version',p_config,'revision',rev);
  if p.retry_after_ms is not null then
    return meta||jsonb_build_object('status','syncing','snapshot',p.snapshot,'retry_after_ms',p.retry_after_ms);
  end if;
  if p_since is null or rev-p_since>1000 then
    return meta||jsonb_build_object('status','ready','snapshot',p.snapshot);
  end if;
  select count(*),coalesce(sum(octet_length(delta::text)),0) into n,bytes
    from game.revision_log where uid=p_uid and revision>p_since and revision<=rev
      and config_version=p_config::text;
  if n<>rev-p_since or bytes>1000000 then
    return meta||jsonb_build_object('status','ready','snapshot',p.snapshot);
  end if;
  select coalesce(jsonb_agg(delta order by revision),'[]'::jsonb) into changes
    from game.revision_log where uid=p_uid and revision>p_since and revision<=rev
      and config_version=p_config::text;
  if exists(select 1 from jsonb_array_elements(changes) with ordinality c(item,pos)
    where item->'revision' is distinct from to_jsonb(p_since+pos)) then
    return meta||jsonb_build_object('status','ready','snapshot',p.snapshot);
  end if;
  if octet_length(changes::text)>1000000 then
    return meta||jsonb_build_object('status','ready','snapshot',p.snapshot);
  end if;
  return meta||jsonb_build_object('status','delta','from_revision',p_since,'changes',changes);
end;
$$;

-- First session bind and read are one transaction. No snapshot leaked for a
-- different binding; if projection is missing the first bind rolls back.
create function game.bootstrap_projection(p_uid uuid,p_session uuid,p_expires_at timestamptz,p_config bigint)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare binding jsonb;
begin
  binding:=game.bind_session(p_uid,p_session,p_expires_at);
  if binding->>'status'='takeover_required' then
    return binding||jsonb_build_object('server_time',game.wire_time(clock_timestamp()));
  end if;
  return game.read_projection(p_uid,p_session,(binding->>'session_epoch')::bigint,p_config,null,null);
end;
$$;

revoke all on all functions in schema game from public,anon,authenticated,service_role;
commit;
