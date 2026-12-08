-- Local founder only; no generic hatch, genetics, age transitions or combat.
begin;
create table game.local_founder_rules(
 singleton boolean primary key check(singleton),
 rules jsonb not null check(jsonb_typeof(rules)='object')
);
create table game.local_starter_dragons(
 uid uuid primary key references game.local_tutorial(uid),
 dragon_id uuid not null unique,
 hatch_job_id uuid not null unique,
 born_at timestamptz not null,
 evaluated_at timestamptz not null check(evaluated_at>=born_at),
 species_id text not null check(species_id='DRG_001'),
 level integer not null default 1 check(level=1),
 satiety_milli integer not null check(satiety_milli between 0 and 100000),
 energy_milli integer not null check(energy_milli between 0 and 100000),
 health_milli integer not null check(health_milli between 0 and 100000),
 founder_private jsonb not null check(jsonb_typeof(founder_private)='object'),
 grant_request_id uuid not null,
 foreign key(uid,grant_request_id) references game.request_registry(uid,request_id)
);
alter table game.local_founder_rules enable row level security;
alter table game.local_starter_dragons enable row level security;
revoke all on game.local_founder_rules,game.local_starter_dragons from public,anon,authenticated,service_role;
alter table game.local_tutorial drop constraint local_tutorial_completed_check,
 add constraint local_tutorial_completed_check check(completed between 0 and 7),
 drop constraint local_hatch_state,
 add constraint local_hatch_state check(
  (completed<5 and starter_hatch_job_id is null and hatch_end_at is null) or
  (completed>=5 and starter_hatch_job_id is not null and hatch_end_at is not null and isfinite(hatch_end_at)));

-- Only the disposable runner installs the resolver-verified founder data.
create function game.founder_rules() returns jsonb language plpgsql stable security invoker set search_path=pg_catalog as $$
declare r jsonb;
begin
 select rules into r from game.local_founder_rules where singleton;
 if not found then raise exception 'Local founder config unavailable' using errcode='P0001'; end if;
 return r;
end;
$$;

-- Short idle-only catch-up, absolute calculation from birth to avoid accumulated
-- rounding loss. Long gaps remain blocked at last coherent checkpoint.
create function game.local_idle_satiety(p_born timestamptz,p_at timestamptz) returns integer
language plpgsql stable security invoker set search_path=pg_catalog as $$
declare r jsonb:=game.founder_rules(); seconds numeric;
begin
 seconds:=extract(epoch from p_at-p_born);
 if seconds<0 or seconds>(r->>'local_idle_limit_seconds')::integer then
  raise exception 'Local idle catch-up outside supported interval' using errcode='P0001';
 end if;
 return (r->>'initial_satiety_milli')::integer-floor(seconds*(r->>'idle_loss_milli_per_hour')::integer/3600)::integer;
end;
$$;

-- The existing builder remains the pre-hatch source; augment only with a real
-- owner-bound dragon. Founder genome and innate ownership stay private.
alter function game.early_tutorial_snapshot(uuid,timestamptz) rename to pre_hatch_snapshot;
create function game.early_tutorial_snapshot(p_uid uuid,p_as_of timestamptz) returns jsonb
language plpgsql security invoker set search_path=pg_catalog as $$
declare snap jsonb; d game.local_starter_dragons%rowtype;
begin
 snap:=game.pre_hatch_snapshot(p_uid,p_as_of);
 select * into d from game.local_starter_dragons where uid=p_uid;
 if found then
  snap:=snap||jsonb_build_object('owned_count',1,'active_dragons',jsonb_build_array(jsonb_build_object(
   'dragon_id',d.dragon_id,'species_id',d.species_id,'level',d.level,'age','baby',
   'satiety_milli',d.satiety_milli,'energy_milli',d.energy_milli,'health_milli',d.health_milli,
   'activity','idle','equipped_skill_ids','[]'::jsonb)));
  snap:=jsonb_set(snap,'{tutorial_state,starter_dragon_id}',to_jsonb(d.dragon_id));
 end if;
 return snap;
end;
$$;

create function game.local_hatch_journal(p_uid uuid,p_config bigint,p_at timestamptz,p_remove_job uuid,p_dragon_changed boolean,p_sync boolean)
returns bigint language plpgsql security invoker set search_path=pg_catalog as $$
declare rev bigint; snap jsonb; change jsonb;
begin
 perform game.lock_active_account(p_uid);
 update game.accounts set revision=revision+1 where uid=p_uid returning revision into rev;
 snap:=game.early_tutorial_snapshot(p_uid,p_at);
 change:=(snap-'buildings'-'active_dragons'-'eggs'-'jobs'-'quests')||jsonb_build_object(
  'buildings_upsert','[]'::jsonb,'buildings_removed','[]'::jsonb,
  'dragons_upsert',case when p_dragon_changed then snap->'active_dragons' else '[]'::jsonb end,'dragons_removed','[]'::jsonb,
  'eggs_upsert','[]'::jsonb,'eggs_removed','[]'::jsonb,'jobs_upsert','[]'::jsonb,
  'jobs_removed',case when p_remove_job is not null then jsonb_build_array(p_remove_job) else '[]'::jsonb end,
  'quests_upsert','[]'::jsonb,'quests_removed','[]'::jsonb);
 insert into game.revision_log(uid,revision,config_version,delta) values(p_uid,rev,p_config::text,change);
 perform game.publish_projection(p_uid,p_config,snap,case when p_sync then 1000 else null end);
 return rev;
end;
$$;

-- Shared settlement for explicit command and reconnect worker. UID lock and
-- durable claim key serialize both paths, with one dragon per local tutorial UID.
-- Internal caller must have registered a server-generated pending request;
-- explicit caller must have a pending synchronous request in this transaction.
create function game.settle_local_founder(p_uid uuid,p_request uuid,p_config bigint)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype; r jsonb; at_time timestamptz; checkpoint timestamptz;
 d_id uuid; sync_needed boolean;
begin
 perform game.lock_active_account(p_uid);
 select * into s from game.local_tutorial where uid=p_uid;
 at_time:=date_trunc('milliseconds',clock_timestamp());
 if not found or s.completed<>5 or s.config_version<>p_config or s.hatch_end_at>at_time then
   raise exception 'Founder settlement not eligible' using errcode='23514';
 end if;
 if not exists(select 1 from game.request_registry where uid=p_uid and request_id=p_request and config_version=p_config::text
    and ((endpoint='tutorial.hatch_complete' and state='pending' and sync_xid=pg_current_xact_id())
       or (endpoint='internal.tutorial.hatch' and state='pending' and sync_xid=pg_current_xact_id()))) then
   raise exception 'Missing founder settlement request' using errcode='23514';
 end if;
 r:=game.founder_rules();
 sync_needed:=extract(epoch from at_time-s.hatch_end_at)>(r->>'local_idle_limit_seconds')::integer;
 checkpoint:=case when sync_needed then s.hatch_end_at else at_time end;
 d_id:=gen_random_uuid();
 insert into game.reward_claims(uid,claim_key,request_id) values(p_uid,'tutorial:TUT_006',p_request);
 insert into game.local_starter_dragons(uid,dragon_id,hatch_job_id,born_at,evaluated_at,species_id,
   satiety_milli,energy_milli,health_milli,founder_private,grant_request_id)
 values(p_uid,d_id,s.starter_hatch_job_id,s.hatch_end_at,checkpoint,r->>'species_id',
   game.local_idle_satiety(s.hatch_end_at,checkpoint),(r->>'initial_energy_milli')::integer,
   (r->>'initial_health_milli')::integer,r-'local_idle_limit_seconds'-'idle_loss_milli_per_hour',p_request);
 update game.local_tutorial set completed=6 where uid=p_uid;
 perform game.local_hatch_journal(p_uid,p_config,checkpoint,s.starter_hatch_job_id,true,sync_needed);
 return jsonb_build_object('step_id','TUT_006','dragon_id',d_id,'species_id',r->>'species_id');
end;
$$;

-- Private lazy worker. A reconnect adapter calls this BEFORE a read in the same
-- UID transaction. It is not a scheduled service. It never changes binding.
create function game.catch_up_local_founder(p_uid uuid,p_config bigint) returns void
language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype; d game.local_starter_dragons%rowtype; p game.read_projections%rowtype;
 at_time timestamptz; req uuid; result_body jsonb; satiety integer; rev bigint;
begin
 perform game.lock_active_account(p_uid);
 select * into s from game.local_tutorial where uid=p_uid;
 if not found or s.config_version is distinct from p_config or s.fixture_region_until<=clock_timestamp() then
  raise exception 'Local fixture denied' using errcode='P0001';
 end if;
 at_time:=date_trunc('milliseconds',clock_timestamp());
 if s.completed<5 then
   perform game.publish_projection(p_uid,p_config,game.early_tutorial_snapshot(p_uid,at_time),null);
 elsif s.completed=5 then
   if at_time<s.hatch_end_at then
     perform game.publish_projection(p_uid,p_config,game.early_tutorial_snapshot(p_uid,at_time),null);
     return;
   end if;
   req:=gen_random_uuid();
   select revision into rev from game.accounts where uid=p_uid;
   insert into game.request_registry(uid,request_id,endpoint,payload_hash,config_version,state,sync_xid,sync_revision_before,created_at)
     values(p_uid,req,'internal.tutorial.hatch',encode(sha256(convert_to(s.starter_hatch_job_id::text,'UTF8')),'hex'),p_config::text,
      'pending',pg_current_xact_id(),rev,at_time);
   result_body:=game.settle_local_founder(p_uid,req,p_config);
   select revision into rev from game.accounts where uid=p_uid;
   update game.request_registry set state='committed',terminal_at=clock_timestamp(),receipt=jsonb_build_object('internal',true,'status','committed','result',result_body,'revision',rev)
      where uid=p_uid and request_id=req;
 else
   select * into d from game.local_starter_dragons where uid=p_uid;
   if not found then raise exception 'Missing local founder' using errcode='23514'; end if;
   if extract(epoch from at_time-d.born_at)>(game.founder_rules()->>'local_idle_limit_seconds')::integer then
     select * into p from game.read_projections where uid=p_uid;
     perform game.publish_projection(p_uid,p_config,p.snapshot,1000);
     return;
   end if;
   satiety:=game.local_idle_satiety(d.born_at,at_time);
   update game.local_starter_dragons set evaluated_at=at_time,satiety_milli=satiety where uid=p_uid;
   if satiety<>d.satiety_milli then
     perform game.local_hatch_journal(p_uid,p_config,at_time,null,true,false);
   else
     perform game.publish_projection(p_uid,p_config,game.early_tutorial_snapshot(p_uid,at_time),null);
   end if;
 end if;
end;
$$;

-- Replace the old fail-closed refresh. Existing bootstrap/delta callers must
-- explicitly invoke this in a trusted transaction; no public RPC is added.
create or replace function game.refresh_early_tutorial(p_uid uuid,p_config bigint) returns void
language plpgsql security invoker set search_path=pg_catalog as $$
begin perform game.catch_up_local_founder(p_uid,p_config); end;
$$;

-- TUT006/007. A hatch command is the only local settlement allowed through the
-- previous hatch-specific syncing state; no general admission gate bypass.
create function game.run_local_tutorial(p_uid uuid,p_session uuid,p_epoch bigint,p_request uuid,
 p_endpoint text,p_hash text,p_config bigint,p_expected bigint,p_payload jsonb)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype; d game.local_starter_dragons%rowtype; admission jsonb;
 at_time timestamptz; allowed boolean; err text; result_body jsonb; v_id text; step_no integer;
begin
 if p_endpoint in ('region.profile_confirm','intro.complete_or_skip','leader.create','tutorial.find_egg','tutorial.place_egg') then
   return game.run_early_tutorial(p_uid,p_session,p_epoch,p_request,p_endpoint,p_hash,p_config,p_expected,p_payload);
 end if;
 if p_endpoint='tutorial.hatch_complete' then step_no:=6;v_id:=p_payload->>'job_id';
   if jsonb_typeof(p_payload->'job_id') is distinct from 'string' or p_payload<>jsonb_build_object('job_id',v_id) then raise exception 'Invalid hatch payload' using errcode='22023'; end if;
 elsif p_endpoint='tutorial.dragon_seen' then step_no:=7;v_id:=p_payload->>'dragon_id';
   if jsonb_typeof(p_payload->'dragon_id') is distinct from 'string' or p_payload<>jsonb_build_object('dragon_id',v_id) then raise exception 'Invalid dragon payload' using errcode='22023'; end if;
 else raise exception 'Unsupported local tutorial command' using errcode='22023';
 end if;
 perform game.require_session(p_uid,p_session,p_epoch);
 select * into s from game.local_tutorial where uid=p_uid;
 if not found then raise exception 'Local fixture denied' using errcode='P0001'; end if;
 at_time:=date_trunc('milliseconds',clock_timestamp());
 select * into d from game.local_starter_dragons where uid=p_uid;
 allowed:=s.fixture_region_until>at_time and
  ((step_no=6 and s.completed=5) or
    (s.completed<5) or
    (s.completed>=6 and d.dragon_id is not null and game.projection_ready(p_uid,p_config,d.evaluated_at) and extract(epoch from at_time-d.born_at)<=(game.founder_rules()->>'local_idle_limit_seconds')::integer));
 admission:=game.admit_sync(p_uid,p_session,p_epoch,p_request,p_endpoint,p_hash,p_config,p_expected,s.config_version,allowed);
 if admission->>'status'='receipt' then return admission->'receipt'; end if;
 if admission->>'status'<>'admitted' then return admission; end if;
 if s.completed>=step_no then err:='ALREADY_CLAIMED';
 elsif s.completed<>step_no-1 then err:='REQ_MISSING';
 elsif step_no=6 and v_id is distinct from s.starter_hatch_job_id::text then err:='NOT_OWNED';
 elsif step_no=6 and at_time<s.hatch_end_at then err:='NOT_READY';
 elsif step_no=7 and v_id is distinct from d.dragon_id::text then err:='NOT_OWNED';
 end if;
 if err is not null then return game.finish_sync(p_uid,p_session,p_epoch,p_request,'rejected',null,err,'{}'); end if;
 if step_no=6 then
   result_body:=game.settle_local_founder(p_uid,p_request,p_config);
 else
   if not game.claim_once(p_uid,p_request,'tutorial:TUT_007') then raise exception 'Tutorial claim mismatch' using errcode='23514'; end if;
   update game.local_starter_dragons set evaluated_at=at_time,satiety_milli=game.local_idle_satiety(d.born_at,at_time) where uid=p_uid;
   update game.local_tutorial set completed=7 where uid=p_uid;
   perform game.local_hatch_journal(p_uid,p_config,at_time,null,true,false);
   result_body:='{"step_id":"TUT_007"}';
 end if;
 return game.finish_sync(p_uid,p_session,p_epoch,p_request,'committed',result_body,null,null);
end;
$$;
revoke all on all functions in schema game from public,anon,authenticated,service_role;
commit;
