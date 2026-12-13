-- LOCAL DISPOSABLE REVIEW ONLY. Not part of VS1 or a deployed migration.
-- Base lifecycle also runs in the abort-only HTTP probe. Only the VS2 runner installs settlement.
begin;
create table game.local_battle_fixture_roster (
 uid uuid not null references game.accounts(uid),
 dragon_id uuid not null unique,
 primary key(uid,dragon_id)
);
create table game.local_battle_jobs (
 battle_id uuid primary key,
 uid uuid not null,
 request_id uuid not null,
 engine_version text not null check(length(engine_version) between 1 and 128),
 config_checksum text not null check(config_checksum ~ '^[0-9a-f]{64}$'),
 snapshot jsonb not null check(jsonb_typeof(snapshot)='object' and octet_length(snapshot::text)<=1048576),
 snapshot_hash text not null check(snapshot_hash=encode(sha256(convert_to(snapshot::text,'UTF8')),'hex')),
 seed_private bytea not null check(octet_length(seed_private)=32),
 created_at timestamptz not null check(isfinite(created_at)),
 deadline_at timestamptz not null check(deadline_at=created_at+interval '120 seconds'),
 attempt integer not null default 0 check(attempt between 0 and 3),
 lease_until timestamptz,
 state text not null default 'prepared',
 dragon_ids uuid[] not null check(cardinality(dragon_ids) between 1 and 5 and array_ndims(dragon_ids)=1 and array_position(dragon_ids,null) is null),
 unique(uid,battle_id),
 unique(uid,request_id),
 foreign key(uid,request_id) references game.request_registry(uid,request_id),
 check((state='prepared' and attempt=0 and lease_until is null)
    or (state='running' and attempt between 1 and 3 and lease_until is not null and lease_until>created_at and lease_until<=deadline_at)
    or (state in ('aborted','committed') and lease_until is null))
);
create unique index local_battle_one_active_uid on game.local_battle_jobs(uid) where state in ('prepared','running');
create index local_battle_recovery on game.local_battle_jobs(state,lease_until,deadline_at) where state in ('prepared','running');
create table game.local_battle_reservations (
 dragon_id uuid primary key,
 uid uuid not null,
 battle_id uuid not null,
 foreign key(uid,dragon_id) references game.local_battle_fixture_roster(uid,dragon_id),
 foreign key(uid,battle_id) references game.local_battle_jobs(uid,battle_id)
);
create index local_battle_res_owner on game.local_battle_reservations(uid,battle_id);

-- The immutable result doubles as the progress outbox (one event per battle).
create table game.local_battle_results(
 uid uuid not null, battle_id uuid primary key,
 stage_id text not null check (stage_id in ('PVE_001','PVE_002','PVE_003','PVE_004')),
 finalized_at timestamptz not null,
 reward_kind text not null check(reward_kind in ('first_win','repeat_win','none')),
 receipt jsonb not null, xp_grants jsonb not null,
 foreign key(uid,battle_id) references game.local_battle_jobs(uid,battle_id)
);
alter table game.local_battle_results enable row level security;
create unique index local_first_win on game.local_battle_results(uid,stage_id) where reward_kind='first_win';
create trigger local_result_immutable before update or delete on game.local_battle_results
 for each row execute function game.deny_asset_history_edit();

-- Protect shared namespace for battle rows, including terminal abort identity.
-- Committed jobs require the private settlement record and matching receipt.
create function game.local_battle_registry_guard() returns trigger
language plpgsql security invoker set search_path=pg_catalog as $$
begin
 if tg_op='INSERT' then
   if new.endpoint='battle.resolve' and (new.state<>'pending' or new.sync_xid is not null) then
     raise exception 'Battle fixture requires pending registry' using errcode='23514';
   end if;
   return new;
 end if;
 if old.endpoint='battle.resolve' then
   if tg_op='DELETE' then raise exception 'Battle identity immutable' using errcode='23514'; end if;
   if old.state<>'pending' or new.state not in ('rejected','committed') or
      (new.uid,new.request_id,new.endpoint,new.payload_hash,new.config_version,new.created_at,new.sync_xid,new.sync_revision_before,new.takeover_session_id)
      is distinct from
      (old.uid,old.request_id,old.endpoint,old.payload_hash,old.config_version,old.created_at,old.sync_xid,old.sync_revision_before,old.takeover_session_id)
      or (new.state='rejected' and new.receipt->>'error_code' is distinct from 'BATTLE_ABORTED')
   then raise exception 'Battle identity or terminal receipt immutable' using errcode='23514'; end if;
 elsif tg_op='UPDATE' and new.endpoint='battle.resolve' then
   raise exception 'Cannot convert other command to battle' using errcode='23514';
 end if;
 if tg_op='DELETE' then return old; end if;
 return new;
end;
$$;
create trigger local_battle_registry_guard before insert or update or delete on game.request_registry
for each row execute function game.local_battle_registry_guard();

create function game.local_battle_job_guard() returns trigger
language plpgsql security invoker set search_path=pg_catalog as $$
begin
 if tg_op='DELETE' then raise exception 'Battle job immutable' using errcode='23514'; end if;
 if old.state in ('aborted','committed') or
    (new.battle_id,new.uid,new.request_id,new.engine_version,new.config_checksum,new.snapshot,new.snapshot_hash,new.seed_private,new.created_at,new.deadline_at,new.dragon_ids)
    is distinct from
    (old.battle_id,old.uid,old.request_id,old.engine_version,old.config_checksum,old.snapshot,old.snapshot_hash,old.seed_private,old.created_at,old.deadline_at,old.dragon_ids)
    or not ((new.state='running' and new.attempt=old.attempt+1 and (old.state='prepared' or old.lease_until<=clock_timestamp()))
         or (new.state='committed' and old.state='running' and new.attempt=old.attempt
             and clock_timestamp()<old.lease_until and clock_timestamp()<old.deadline_at)
         or (new.state='aborted' and new.attempt=old.attempt))
 then raise exception 'Invalid battle transition' using errcode='23514'; end if;
 return new;
end;
$$;
create trigger local_battle_job_guard before update or delete on game.local_battle_jobs
for each row execute function game.local_battle_job_guard();

-- Check the complete committed state, not intermediate rows. The three
-- deferred triggers prevent orphan registry/jobs/reservations and partial abort.
create function game.check_local_battle(p_uid uuid,p_request uuid) returns void
language plpgsql security invoker set search_path=pg_catalog as $$
declare r game.request_registry%rowtype; j game.local_battle_jobs%rowtype; reserved uuid[];
begin
 select * into r from game.request_registry where uid=p_uid and request_id=p_request;
 if not found or r.endpoint<>'battle.resolve' then return; end if;
 select * into j from game.local_battle_jobs where uid=p_uid and request_id=p_request;
 if not found then raise exception 'Battle registry missing job' using errcode='23514'; end if;
 select coalesce(array_agg(dragon_id order by dragon_id),'{}'::uuid[]) into reserved
 from game.local_battle_reservations where uid=j.uid and battle_id=j.battle_id;
 if (select count(distinct x) from unnest(j.dragon_ids) as t(x))<>cardinality(j.dragon_ids) then
    raise exception 'Duplicate battle team' using errcode='23514';
 end if;
 if j.state in ('prepared','running') then
   if r.state<>'pending' or r.sync_xid is not null or reserved is distinct from
     (select array_agg(x order by x) from unnest(j.dragon_ids) as t(x))
   then raise exception 'Incomplete battle reservation' using errcode='23514'; end if;
 elsif j.state='committed' then
   if r.state<>'committed' or r.receipt->>'status' is distinct from 'committed'
      or r.receipt->>'request_id' is distinct from j.request_id::text
      or r.receipt->'result'->>'battle_id' is distinct from j.battle_id::text
      or cardinality(reserved)<>0 or not exists(
       select 1 from game.local_battle_results b where b.uid=j.uid and b.battle_id=j.battle_id
         and b.receipt=r.receipt and b.finalized_at=r.terminal_at)
   then raise exception 'Incomplete battle settlement' using errcode='23514'; end if;
 else
   if r.state<>'rejected' or r.receipt->>'status' is distinct from 'rejected'
     or r.receipt->>'request_id' is distinct from j.request_id::text
     or cardinality(reserved)<>0
     or exists(select 1 from game.ledger_entries where uid=j.uid and request_id=j.request_id)
     or exists(select 1 from game.reward_claims where uid=j.uid and request_id=j.request_id)
   then raise exception 'Incomplete battle abort' using errcode='23514'; end if;
 end if;
end;
$$;
create function game.require_committed_result() returns trigger
language plpgsql set search_path=pg_catalog as $$
begin
 if not exists(select 1 from game.local_battle_jobs where uid=new.uid and battle_id=new.battle_id
   and state='committed' and snapshot->>'stage_id'=new.stage_id)
 then raise exception 'Result without committed battle' using errcode='23514';end if;
 return null;
end;
$$;
create constraint trigger result_requires_commit after insert on game.local_battle_results
 deferrable initially deferred for each row execute function game.require_committed_result();
create function game.local_battle_registry_check() returns trigger
language plpgsql security invoker set search_path=pg_catalog as $$
begin
 if new.endpoint='battle.resolve' then perform game.check_local_battle(new.uid,new.request_id); end if;
 return null;
end;
$$;
create constraint trigger local_battle_registry_check after insert or update on game.request_registry
deferrable initially deferred for each row execute function game.local_battle_registry_check();
create function game.local_battle_job_check() returns trigger
language plpgsql security invoker set search_path=pg_catalog as $$
begin
 if not exists(select 1 from game.request_registry where uid=new.uid and request_id=new.request_id and endpoint='battle.resolve') then
   raise exception 'Battle job requires shared battle registry' using errcode='23514';
 end if;
 perform game.check_local_battle(new.uid,new.request_id);
 return null;
end;
$$;
create constraint trigger local_battle_job_check after insert or update on game.local_battle_jobs
deferrable initially deferred for each row execute function game.local_battle_job_check();
create function game.local_battle_res_check() returns trigger
language plpgsql security invoker set search_path=pg_catalog as $$
declare req uuid;
begin
 if tg_op<>'INSERT' then
   select request_id into req from game.local_battle_jobs where uid=old.uid and battle_id=old.battle_id;
   perform game.check_local_battle(old.uid,req);
 end if;
 if tg_op<>'DELETE' then
   select request_id into req from game.local_battle_jobs where uid=new.uid and battle_id=new.battle_id;
   perform game.check_local_battle(new.uid,req);
 end if;
 return null;
end;
$$;
create constraint trigger local_battle_res_check after insert or update or delete on game.local_battle_reservations
deferrable initially deferred for each row execute function game.local_battle_res_check();

-- Fixture only. p_hash is a test identity, NOT a resolved battle wire hash;
-- expected_revision policy and trusted actual combat snapshot are still open.
-- The roster is deliberately separate from real dragons. No real admission.
create function game.local_battle_prepare_fixture(
 p_uid uuid,p_session uuid,p_epoch bigint,p_request uuid,p_hash text,p_config bigint,
 p_current_config bigint,p_allowed boolean,p_dragon_ids uuid[],p_snapshot jsonb,p_engine text,p_checksum text
) returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare r game.request_registry%rowtype; j game.local_battle_jobs%rowtype; at_time timestamptz; bid uuid;
begin
 perform game.require_session(p_uid,p_session,p_epoch);
 if p_request is null or p_request='00000000-0000-0000-0000-000000000000'::uuid or
    p_hash is null or p_hash !~ '^[0-9a-f]{64}$' or p_config is null or p_config not between 1 and 9007199254740991
 then raise exception 'Invalid fixture identity' using errcode='22023'; end if;
 select * into r from game.request_registry where uid=p_uid and request_id=p_request;
 if found then
   if r.endpoint<>'battle.resolve' or r.payload_hash<>p_hash or r.config_version<>p_config::text then
     raise exception 'REQUEST_CONFLICT' using errcode='P0001';
   end if;
   if r.receipt is not null then return jsonb_build_object('status','receipt','receipt',r.receipt); end if;
   select * into j from game.local_battle_jobs where uid=p_uid and request_id=p_request;
   if not found then raise exception 'Missing battle fixture job' using errcode='23514'; end if;
   return jsonb_build_object('status','pending','battle_id',j.battle_id);
 end if;
 if p_current_config is distinct from p_config then raise exception 'VERSION_MISMATCH' using errcode='P0001'; end if;
 if p_allowed is distinct from true then return jsonb_build_object('status','blocked'); end if;
 if exists(select 1 from game.local_battle_jobs where uid=p_uid and state in ('prepared','running')) then
   return jsonb_build_object('status','busy');
 end if;
 if p_dragon_ids is null or cardinality(p_dragon_ids) not between 1 and 5 or array_ndims(p_dragon_ids)<>1 or
   (select count(distinct x) from unnest(p_dragon_ids) as t(x))<>cardinality(p_dragon_ids)
 then raise exception 'LINEUP_INVALID' using errcode='P0001'; end if;
 if exists(select 1 from unnest(p_dragon_ids) as t(x) where not exists(
   select 1 from game.local_battle_fixture_roster d where d.uid=p_uid and d.dragon_id=t.x))
 then raise exception 'NOT_OWNED' using errcode='P0001'; end if;
 if exists(select 1 from game.local_battle_reservations where dragon_id=any(p_dragon_ids)) then
   return jsonb_build_object('status','busy');
 end if;
 at_time:=clock_timestamp();bid:=gen_random_uuid();
 insert into game.request_registry(uid,request_id,endpoint,payload_hash,config_version,state,created_at)
 values(p_uid,p_request,'battle.resolve',p_hash,p_config::text,'pending',at_time);
 insert into game.local_battle_jobs(battle_id,uid,request_id,engine_version,config_checksum,snapshot,snapshot_hash,seed_private,created_at,deadline_at,dragon_ids)
 values(bid,p_uid,p_request,p_engine,p_checksum,p_snapshot,encode(sha256(convert_to(p_snapshot::text,'UTF8')),'hex'),
   sha256(uuid_send(gen_random_uuid())||uuid_send(gen_random_uuid())),at_time,at_time+interval '120 seconds',p_dragon_ids);
 insert into game.local_battle_reservations(dragon_id,uid,battle_id)
 select x,p_uid,bid from unnest(p_dragon_ids) as t(x);
 return jsonb_build_object('status','prepared','battle_id',bid);
end;
$$;

-- Worker-only lock order: UID (including locked/deleting), then job, then
-- owner reservations. No locks survive caller COMMIT; no CPU in this function.
create function game.local_battle_claim_fixture(p_uid uuid,p_battle uuid,p_engine_available boolean,p_emergency_stop boolean)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare a game.accounts%rowtype; j game.local_battle_jobs%rowtype; at_time timestamptz; why text; body jsonb;
begin
 select * into a from game.accounts where uid=p_uid for update;
 if not found then raise exception 'Missing battle owner' using errcode='P0001'; end if;
 select * into j from game.local_battle_jobs where uid=p_uid and battle_id=p_battle for update;
 if not found then raise exception 'Missing battle fixture job' using errcode='P0001'; end if;
 if j.state in ('aborted','committed') then
   select receipt into body from game.request_registry where uid=p_uid and request_id=j.request_id;
   return jsonb_build_object('status','receipt','receipt',body);
 end if;
 perform game.check_local_battle(j.uid,j.request_id);
 at_time:=clock_timestamp();
 if a.status<>'active' or p_emergency_stop is distinct from false then why:='POLICY_REVOKED';
 elsif at_time>=j.deadline_at then why:='DEADLINE';
 elsif j.state='running' and at_time<j.lease_until then return jsonb_build_object('status','pending','battle_id',j.battle_id,'retry_after_ms',1000);
 elsif j.attempt>=3 then why:='ATTEMPTS_EXHAUSTED';
 elsif p_engine_available is distinct from true then why:='PINNED_ENGINE_UNAVAILABLE';
 end if;
 if why is not null then
   body:=jsonb_build_object('request_id',j.request_id,'status','rejected','revision',a.revision,
     'server_time',to_char(at_time at time zone 'UTC','YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'),'error_code','BATTLE_ABORTED','error_params','{}'::jsonb);
   update game.local_battle_jobs set state='aborted',lease_until=null where battle_id=j.battle_id;
   delete from game.local_battle_reservations where uid=j.uid and battle_id=j.battle_id;
   update game.request_registry set state='rejected',receipt=body,terminal_at=at_time where uid=j.uid and request_id=j.request_id;
   return jsonb_build_object('status','receipt','receipt',body,'internal_reason',why);
 end if;
 update game.local_battle_jobs set state='running',attempt=attempt+1,lease_until=least(at_time+interval '15 seconds',deadline_at)
 where battle_id=j.battle_id returning * into j;
 -- Internal ticket only. Never return this object to a public client.
 return jsonb_build_object('status','claimed','battle_id',j.battle_id,'attempt',j.attempt,
  'lease_until',j.lease_until,'snapshot_hash',j.snapshot_hash,'engine_version',j.engine_version,'config_checksum',j.config_checksum);
end;
$$;
-- Check-only transaction B prerequisite. Cannot finalize, grant or release.
-- Future settlement MUST recheck under the same transaction; don't reuse a
-- successful check after releasing the UID lock.
create function game.local_battle_check_fence_fixture(
 p_uid uuid,p_battle uuid,p_attempt integer,p_snapshot_hash text,p_engine text,p_config bigint,p_checksum text
) returns text language plpgsql security invoker set search_path=pg_catalog as $$
declare a game.accounts%rowtype; j game.local_battle_jobs%rowtype; cfg text; at_time timestamptz;
begin
 select * into a from game.accounts where uid=p_uid for update;
 if not found then return 'stale_worker'; end if;
 select * into j from game.local_battle_jobs where uid=p_uid and battle_id=p_battle for update;
 if not found then return 'stale_worker'; end if;
 if j.state in ('aborted','committed') then return 'terminal'; end if;
 select config_version into cfg from game.request_registry where uid=j.uid and request_id=j.request_id;
 at_time:=clock_timestamp();
 if j.state<>'running' or p_attempt is distinct from j.attempt or p_snapshot_hash is distinct from j.snapshot_hash or
    p_engine is distinct from j.engine_version or p_config::text is distinct from cfg or p_checksum is distinct from j.config_checksum
    or at_time>=j.lease_until or at_time>=j.deadline_at then return 'stale_worker'; end if;
 if a.status<>'active' then return 'policy_blocked'; end if;
 perform game.check_local_battle(j.uid,j.request_id);
 return 'fence_valid';
end;
$$;

alter table game.local_battle_fixture_roster enable row level security;
alter table game.local_battle_jobs enable row level security;
alter table game.local_battle_reservations enable row level security;
revoke all on all tables in schema game from public,anon,authenticated,service_role;
revoke all on all functions in schema game from public,anon,authenticated,service_role;
commit;
