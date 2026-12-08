-- Local-only TUT_003–005. Name approval is explicitly preloaded by server/test.
-- No real moderation service, no hatch claim, no genetics, no new production gate.
begin;
alter table game.local_tutorial drop constraint local_tutorial_completed_check,
 add constraint local_tutorial_completed_check check(completed between 0 and 5),
 add column leader_name text, add column leader_template text,
 add column starter_egg_id uuid, add column starter_hatch_job_id uuid, add column hatch_end_at timestamptz,
 add constraint local_leader_state check (
   (completed<3 and leader_name is null and leader_template is null) or
   (completed>=3 and leader_name is not null and char_length(leader_name) between 3 and 16 and leader_template is not null and leader_template in ('m','f'))),
 add constraint local_egg_state check ((completed>=4)=(starter_egg_id is not null)),
 add constraint local_hatch_state check (
   (completed<5 and starter_hatch_job_id is null and hatch_end_at is null) or
   (completed=5 and starter_hatch_job_id is not null and hatch_end_at is not null and isfinite(hatch_end_at)));
create table game.local_approved_names(
 uid uuid not null references game.local_tutorial(uid), name text not null check(char_length(name) between 3 and 16),
 valid_until timestamptz not null check(isfinite(valid_until)),
 primary key(uid,name)
);
alter table game.local_approved_names enable row level security;
revoke all on game.local_approved_names from public,anon,authenticated,service_role;

create or replace function game.early_tutorial_snapshot(p_uid uuid,p_as_of timestamptz)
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
  'eggs',case when s.completed=4 then jsonb_build_array(jsonb_build_object('egg_id',s.starter_egg_id,'species_id','DRG_001')) else '[]'::jsonb end,
  'jobs',case when s.completed=5 then jsonb_build_array(jsonb_build_object('job_id',s.starter_hatch_job_id,'kind','hatch','state','started','target_id',s.starter_egg_id,'end_at',game.wire_time(s.hatch_end_at))) else '[]'::jsonb end,'quests','[]'::jsonb,
  'tutorial_state',jsonb_build_object('leader',case when s.completed>=3 then jsonb_build_object('template',s.leader_template,'name',s.leader_name) else null end,'intro_started_at',game.wire_time(s.intro_started_at),
    'starter_egg_id',s.starter_egg_id,'starter_hatch_job_id',s.starter_hatch_job_id,'starter_dragon_id',null,'starter_farm_id',null));
end;
$$;

create or replace function game.run_early_tutorial(p_uid uuid,p_session uuid,p_epoch bigint,p_request uuid,
 p_endpoint text,p_hash text,p_config bigint,p_expected bigint,p_payload jsonb)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype; admission jsonb; at_time timestamptz; step_no integer;
 step_id text; mode text; err text; rev bigint; snap jsonb; change jsonb; result_body jsonb;
 egg_id uuid; hatch_id uuid; nest_id text; v_name text; v_template text; hatch_end timestamptz;
begin
 if p_endpoint is null or p_endpoint not in ('region.profile_confirm','intro.complete_or_skip','leader.create','tutorial.find_egg','tutorial.place_egg')
   or jsonb_typeof(p_payload) is distinct from 'object' then
  raise exception 'Unsupported local tutorial command' using errcode='22023';
 end if;
 if p_endpoint='region.profile_confirm' then
   if p_payload<>'{}'::jsonb then raise exception 'Invalid region payload' using errcode='22023'; end if;
   step_no:=1;
 elsif p_endpoint='intro.complete_or_skip' then
   mode:=p_payload->>'mode';
   if mode is null or mode not in ('skip','complete') or p_payload<>jsonb_build_object('mode',mode) then
     raise exception 'Invalid intro payload' using errcode='22023';
   end if;
   step_no:=2;
 elsif p_endpoint='leader.create' then
   v_name:=p_payload->>'name'; v_template:=p_payload->>'template';
   if jsonb_typeof(p_payload->'name') is distinct from 'string' or v_template is null or v_template not in ('m','f') or char_length(v_name) not between 3 and 16 or p_payload<>jsonb_build_object('name',v_name,'template',v_template) then
     raise exception 'Invalid leader payload' using errcode='22023'; end if;
   step_no:=3;
 elsif p_endpoint='tutorial.find_egg' then
   if p_payload<>'{}'::jsonb then raise exception 'Invalid find egg payload' using errcode='22023'; end if;
   step_no:=4;
 else
   nest_id:=p_payload->>'nest_id';
   if jsonb_typeof(p_payload->'egg_id') is distinct from 'string' or jsonb_typeof(p_payload->'nest_id') is distinct from 'string' or p_payload<>jsonb_build_object('egg_id',p_payload->>'egg_id','nest_id',nest_id) then
     raise exception 'Invalid place egg payload' using errcode='22023'; end if;
   step_no:=5;
 end if;
 perform game.require_session(p_uid,p_session,p_epoch);
 select * into s from game.local_tutorial where uid=p_uid;
 if not found then raise exception 'Local fixture denied' using errcode='P0001'; end if;
 at_time:=date_trunc('milliseconds',clock_timestamp());
 -- Early tutorial has no timed resource/dragon jobs. Refresh only the watermark
 -- of its actual state; never advance a general gameplay catch-up cursor here.
 if s.completed<5 and s.fixture_region_until>at_time and s.config_version=p_config and not exists(
    select 1 from game.read_projections where uid=p_uid and retry_after_ms is not null
 ) then perform game.publish_projection(p_uid,p_config,game.early_tutorial_snapshot(p_uid,at_time),null); end if;
 admission:=game.admit_sync(p_uid,p_session,p_epoch,p_request,p_endpoint,p_hash,p_config,p_expected,
   s.config_version,s.completed<5 and s.fixture_region_until>at_time and game.projection_ready(p_uid,p_config,at_time));
 if admission->>'status'='receipt' then return admission->'receipt'; end if;
 if admission->>'status'<>'admitted' then
   return admission; -- INTERNAL nonterminal; no fabricated gameplay wire response.
 end if;
 step_id:='TUT_'||lpad(step_no::text,3,'0');
 if s.completed>=step_no then err:='ALREADY_CLAIMED';
 elsif s.completed<>step_no-1 then err:='REQ_MISSING';
 elsif step_no=2 and at_time<s.intro_started_at+
     (case when mode='skip' then interval '3 seconds' else interval '15 seconds' end) then err:='NOT_READY';
 elsif step_no=3 and not exists(select 1 from game.local_approved_names n where n.uid=p_uid and n.name=v_name and n.valid_until>at_time) then err:='NAME_REJECTED';
 elsif step_no=5 and ((p_payload->>'egg_id') is distinct from s.starter_egg_id::text or not exists(select 1 from jsonb_array_elements(s.starter_buildings) b where b->>'def_id'='BLD_003' and b->>'building_id'=nest_id)) then err:='NOT_OWNED';
 end if;
 if err is not null then
   return game.finish_sync(p_uid,p_session,p_epoch,p_request,'rejected',null,err,'{}');
 end if;
 if not game.claim_once(p_uid,p_request,'tutorial:'||step_id) then
   raise exception 'Tutorial claim and state disagree' using errcode='23514';
 end if;
 result_body:=jsonb_build_object('step_id',step_id);
 if step_no=3 then result_body:=result_body||jsonb_build_object('leader',jsonb_build_object('template',v_template,'name',v_name));
 elsif step_no=4 then egg_id:=gen_random_uuid(); result_body:=result_body||jsonb_build_object('egg_id',egg_id);
 elsif step_no=5 then hatch_id:=gen_random_uuid(); hatch_end:=at_time+interval '7 seconds'; result_body:=result_body||jsonb_build_object('job_id',hatch_id,'end_at',game.wire_time(hatch_end)); end if;
 update game.local_tutorial t set completed=step_no,
   intro_started_at=case when step_no=1 then at_time else t.intro_started_at end,
   leader_name=case when step_no=3 then v_name else t.leader_name end,
   leader_template=case when step_no=3 then v_template else t.leader_template end,
   starter_egg_id=case when step_no=4 then egg_id else t.starter_egg_id end,
   starter_hatch_job_id=case when step_no=5 then hatch_id else t.starter_hatch_job_id end,
   hatch_end_at=case when step_no=5 then hatch_end else t.hatch_end_at end where t.uid=p_uid;
 update game.accounts set revision=revision+1 where uid=p_uid returning revision into rev;
 snap:=game.early_tutorial_snapshot(p_uid,at_time);
 change:=(snap-'buildings'-'active_dragons'-'eggs'-'jobs'-'quests')||jsonb_build_object(
  'buildings_upsert','[]'::jsonb,'buildings_removed','[]'::jsonb,
  'dragons_upsert','[]'::jsonb,'dragons_removed','[]'::jsonb,
  'eggs_upsert',case when step_no=4 then snap->'eggs' else '[]'::jsonb end,
  'eggs_removed',case when step_no=5 then jsonb_build_array(s.starter_egg_id) else '[]'::jsonb end,
  'jobs_upsert',case when step_no=5 then snap->'jobs' else '[]'::jsonb end,'jobs_removed','[]'::jsonb,
  'quests_upsert','[]'::jsonb,'quests_removed','[]'::jsonb);
 insert into game.revision_log(uid,revision,config_version,delta) values(p_uid,rev,p_config::text,change);
 perform game.publish_projection(p_uid,p_config,snap,case when step_no=5 then 1000 else null end);
 return game.finish_sync(p_uid,p_session,p_epoch,p_request,'committed',result_body,null,null);
end;
$$;
-- Freeze the early tutorial read watermark once a hatch job exists. The next
-- increment must settle the completed job before marking the projection ready.
create or replace function game.refresh_early_tutorial(p_uid uuid,p_config bigint)
returns void language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype; at_time timestamptz; previous game.read_projections%rowtype;
begin
 perform game.lock_active_account(p_uid);
 select * into s from game.local_tutorial where uid=p_uid;
 if not found or s.config_version is distinct from p_config or s.fixture_region_until<=clock_timestamp() then
  raise exception 'Local fixture denied' using errcode='P0001';
 end if;
 if s.completed=5 then
   select * into previous from game.read_projections where uid=p_uid;
   if not found then raise exception 'Hatch settlement unavailable' using errcode='P0001'; end if;
   perform game.publish_projection(p_uid,p_config,previous.snapshot,1000);
   return;
 end if;
 at_time:=date_trunc('milliseconds',clock_timestamp());
 perform game.publish_projection(p_uid,p_config,game.early_tutorial_snapshot(p_uid,at_time),null);
end;
$$;
revoke all on all functions in schema game from public,anon,authenticated,service_role;
commit;
