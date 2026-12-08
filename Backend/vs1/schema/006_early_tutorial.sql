-- VS1-G: local-review first two tutorial handlers. Never a production region proof.
-- This deliberately stops before leader.create; no fake dragon or farm progression.
begin;
create table game.local_tutorial (
 uid uuid primary key references game.accounts(uid),
 config_version bigint not null check(config_version between 1 and 9007199254740991),
 fixture_region_until timestamptz not null check(isfinite(fixture_region_until)),
 completed smallint not null default 0 check(completed between 0 and 2),
 intro_started_at timestamptz,
 starter_buildings jsonb not null check(jsonb_typeof(starter_buildings)='array'),
 check ((completed=0)=(intro_started_at is null))
);
alter table game.local_tutorial enable row level security;
revoke all on game.local_tutorial from public,anon,authenticated,service_role;

-- Server-only local fixture enrollment. Coordinates are candidate layout inputs
-- from the test runner, not a client payload or an approved production island.
-- Wallet must already be initialized from pinned catalog; no new asset grants.
create function game.enroll_local_tutorial(p_uid uuid,p_config bigint,p_region_until timestamptz,p_buildings jsonb)
returns void language plpgsql security invoker set search_path=pg_catalog as $$
begin
 perform game.lock_active_account(p_uid);
 if p_config is null or p_config not between 1 and 9007199254740991
   or p_region_until is null or not isfinite(p_region_until) or p_region_until<=clock_timestamp()
   or jsonb_typeof(p_buildings) is distinct from 'array' then
   raise exception 'Invalid local tutorial fixture' using errcode='22023';
 end if;
 if jsonb_array_length(p_buildings)<>3
   or (select count(distinct b->>'building_id') from jsonb_array_elements(p_buildings) b)<>3
   or (select count(distinct b->>'def_id') from jsonb_array_elements(p_buildings) b)<>3
   or exists(select 1 from jsonb_array_elements(p_buildings) b
     where b->>'def_id' not in ('BLD_001','BLD_002','BLD_003') or b->'level' is distinct from '1'::jsonb)
   or (select count(*) from game.balances where uid=p_uid)<>6
   or exists(select 1 from game.sessions where uid=p_uid)
   or exists(select 1 from game.accounts where uid=p_uid and revision<>0) then
   raise exception 'Invalid initial tutorial state' using errcode='23514';
 end if;
 insert into game.local_tutorial(uid,config_version,fixture_region_until,starter_buildings)
 values(p_uid,p_config,p_region_until,p_buildings);
end;
$$;

-- Build only the pre-leader read model from actual local tutorial state + wallet.
-- No production layout/obstacles, biological or economy catch-up implied.
create function game.early_tutorial_snapshot(p_uid uuid,p_as_of timestamptz)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype; rev bigint; resources jsonb; prefix jsonb;
begin
 perform game.lock_active_account(p_uid);
 select * into s from game.local_tutorial where uid=p_uid;
 if not found then raise exception 'Local tutorial fixture not enrolled' using errcode='P0001'; end if;
 select revision into rev from game.accounts where uid=p_uid;
 select jsonb_agg(jsonb_build_object('resource_id',resource,'amount',amount,'reserved',reserved) order by resource)
 into resources from game.balances where uid=p_uid;
 select coalesce(jsonb_agg('TUT_'||lpad(g::text,3,'0') order by g),'[]'::jsonb)
 into prefix from generate_series(1,s.completed::integer) g;
 return jsonb_build_object('revision',rev,'as_of',game.wire_time(p_as_of),
  'tutorial_completed',prefix,'hq_level',1,'wallet',resources,'buildings',s.starter_buildings,
  'active_dragons','[]'::jsonb,'owned_count',0,'preserved_count',0,
  'eggs','[]'::jsonb,'jobs','[]'::jsonb,'quests','[]'::jsonb,
  'tutorial_state',jsonb_build_object('leader',null,'intro_started_at',game.wire_time(s.intro_started_at),
    'starter_egg_id',null,'starter_hatch_job_id',null,'starter_dragon_id',null,'starter_farm_id',null));
end;
$$;

-- Local bootstrap preparation only; the adapter still verifies JWT, region policy,
-- and calls bootstrap_projection. No active production feature grant.
create function game.refresh_early_tutorial(p_uid uuid,p_config bigint)
returns void language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype; at_time timestamptz;
begin
 perform game.lock_active_account(p_uid);
 select * into s from game.local_tutorial where uid=p_uid;
 if not found or s.config_version is distinct from p_config or s.fixture_region_until<=clock_timestamp() then
  raise exception 'Local fixture denied' using errcode='P0001';
 end if;
 at_time:=date_trunc('milliseconds',clock_timestamp());
 perform game.publish_projection(p_uid,p_config,game.early_tutorial_snapshot(p_uid,at_time),null);
end;
$$;

-- Only two synchronous mutation endpoints. Caller supplies server-derived identity
-- and canonical hash after full raw/typed request validation. Config is read from
-- the enrolled local fixture, not accepted as current config from the client.
-- Exact receipt recovery precedes revision/gate checks. NOT_READY is a terminal
-- attempt; clients use a fresh ID after the timer, never mutate a pending envelope.
create function game.run_early_tutorial(p_uid uuid,p_session uuid,p_epoch bigint,p_request uuid,
 p_endpoint text,p_hash text,p_config bigint,p_expected bigint,p_payload jsonb)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype; admission jsonb; at_time timestamptz; step_no integer;
 step_id text; mode text; err text; rev bigint; snap jsonb; change jsonb;
begin
 if p_endpoint is null or p_endpoint not in ('region.profile_confirm','intro.complete_or_skip')
   or jsonb_typeof(p_payload) is distinct from 'object' then
  raise exception 'Unsupported local tutorial command' using errcode='22023';
 end if;
 if p_endpoint='region.profile_confirm' then
   if p_payload<>'{}'::jsonb then raise exception 'Invalid region payload' using errcode='22023'; end if;
   step_no:=1;
 else
   mode:=p_payload->>'mode';
   if mode is null or mode not in ('skip','complete') or p_payload<>jsonb_build_object('mode',mode) then
     raise exception 'Invalid intro payload' using errcode='22023';
   end if;
   step_no:=2;
 end if;
 perform game.require_session(p_uid,p_session,p_epoch);
 select * into s from game.local_tutorial where uid=p_uid;
 if not found then raise exception 'Local fixture denied' using errcode='P0001'; end if;
 at_time:=date_trunc('milliseconds',clock_timestamp());
 -- Early tutorial has no timed resource/dragon jobs. Refresh only the watermark
 -- of its actual state; never advance a general gameplay catch-up cursor here.
 if s.fixture_region_until>at_time and s.config_version=p_config and not exists(
    select 1 from game.read_projections where uid=p_uid and retry_after_ms is not null
 ) then perform game.publish_projection(p_uid,p_config,game.early_tutorial_snapshot(p_uid,at_time),null); end if;
 admission:=game.admit_sync(p_uid,p_session,p_epoch,p_request,p_endpoint,p_hash,p_config,p_expected,
   s.config_version,s.fixture_region_until>at_time and game.projection_ready(p_uid,p_config,at_time));
 if admission->>'status'='receipt' then return admission->'receipt'; end if;
 if admission->>'status'<>'admitted' then
   return admission; -- INTERNAL nonterminal; no fabricated gameplay wire response.
 end if;
 step_id:='TUT_'||lpad(step_no::text,3,'0');
 if s.completed>=step_no then err:='ALREADY_CLAIMED';
 elsif s.completed<>step_no-1 then err:='REQ_MISSING';
 elsif step_no=2 and at_time<s.intro_started_at+
     (case when mode='skip' then interval '3 seconds' else interval '15 seconds' end) then err:='NOT_READY';
 end if;
 if err is not null then
   return game.finish_sync(p_uid,p_session,p_epoch,p_request,'rejected',null,err,'{}');
 end if;
 if not game.claim_once(p_uid,p_request,'tutorial:'||step_id) then
   raise exception 'Tutorial claim and state disagree' using errcode='23514';
 end if;
 update game.local_tutorial set completed=step_no,
   intro_started_at=case when step_no=1 then at_time else intro_started_at end where uid=p_uid;
 update game.accounts set revision=revision+1 where uid=p_uid returning revision into rev;
 snap:=game.early_tutorial_snapshot(p_uid,at_time);
 change:=(snap-'buildings'-'active_dragons'-'eggs'-'jobs'-'quests')||jsonb_build_object(
  'buildings_upsert','[]'::jsonb,'buildings_removed','[]'::jsonb,
  'dragons_upsert','[]'::jsonb,'dragons_removed','[]'::jsonb,
  'eggs_upsert','[]'::jsonb,'eggs_removed','[]'::jsonb,
  'jobs_upsert','[]'::jsonb,'jobs_removed','[]'::jsonb,
  'quests_upsert','[]'::jsonb,'quests_removed','[]'::jsonb);
 insert into game.revision_log(uid,revision,config_version,delta) values(p_uid,rev,p_config::text,change);
 perform game.publish_projection(p_uid,p_config,snap,null);
 return game.finish_sync(p_uid,p_session,p_epoch,p_request,'committed',jsonb_build_object('step_id',step_id),null,null);
end;
$$;
revoke all on all functions in schema game from public,anon,authenticated,service_role;
commit;
