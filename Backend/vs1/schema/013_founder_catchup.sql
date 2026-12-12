-- Local disposable VS1 upgrade fragment; emitted inside the guarded transaction
-- by lib/founder-catchup-migration.mjs. No production/public route.
-- Existing pre-900s dragons are necessarily baby. Do not change birth/feed,
-- revision, wallet, claims or request identities during migration.
alter table game.local_starter_dragons
 add column juvenile_at timestamptz,
 add column adult_at timestamptz,
 add constraint local_founder_stage_history check (
  (juvenile_at is null or (isfinite(juvenile_at) and juvenile_at>born_at and juvenile_at<=evaluated_at))
  and (adult_at is null or (juvenile_at is not null and isfinite(adult_at) and adult_at>juvenile_at and adult_at<=evaluated_at)));

create function game.local_founder_transition(p_born timestamptz,p_at timestamptz,p_stage text)
returns timestamptz language plpgsql stable security invoker set search_path=pg_catalog as $$
declare r jsonb:=game.founder_rules(); seconds integer; deadline timestamptz;
begin
 if p_born is null or p_at is null or not isfinite(p_born) or not isfinite(p_at)
    or p_at<p_born or extract(epoch from p_at-p_born)>(r->>'local_idle_limit_seconds')::integer then
  raise exception 'Local founder history outside proven interval' using errcode='P0001';
 end if;
 if p_stage='juvenile' then seconds:=(r->>'well_fed_baby_seconds')::int;
 elsif p_stage='adult' then seconds:=(r->>'well_fed_baby_seconds')::int+(r->>'well_fed_juvenile_seconds')::int;
 else raise exception 'Invalid founder stage' using errcode='22023';end if;
 if seconds is null or seconds<=0 then raise exception 'Invalid founder growth config' using errcode='P0001';end if;
 deadline:=p_born+make_interval(secs=>seconds);
 return case when p_at>=deadline then deadline else null end;
end;
$$;

-- Proof is derived from this restricted schema: one server-born active idle
-- founder, one full TUT010 feed, no work/preserve/other care endpoints.
-- The conservative birth-based bound guarantees no point in the history
-- crosses below well-fed (even without the feed). No auto-feed or health
-- boundary is crossed; unchanged full energy/health are required.
create function game.settle_local_founder_idle(p_uid uuid,p_at timestamptz) returns boolean
language plpgsql security invoker set search_path=pg_catalog as $$
declare d game.local_starter_dragons%rowtype; s game.local_tutorial%rowtype; r jsonb:=game.founder_rules();
 sat integer; j timestamptz; a timestamptz; changed boolean;
begin
 perform game.lock_active_account(p_uid);
 select * into strict d from game.local_starter_dragons where uid=p_uid;
 select * into strict s from game.local_tutorial where uid=p_uid;
 if d.species_id is distinct from r->>'species_id' or d.born_at is distinct from s.hatch_end_at
   or p_at<d.evaluated_at or d.energy_milli<>(r->>'initial_energy_milli')::integer
   or d.health_milli<>(r->>'initial_health_milli')::integer
   or not exists(select 1 from game.reward_claims c join game.request_registry q using(uid,request_id)
      where c.uid=p_uid and c.claim_key='tutorial:TUT_006' and c.request_id=d.grant_request_id and q.state='committed')
   or (s.completed>=10) is distinct from (d.fed_at is not null)
   or (d.fed_at is not null and not exists(select 1 from game.reward_claims c join game.request_registry q using(uid,request_id)
      where c.uid=p_uid and c.claim_key='tutorial:TUT_010' and q.endpoint='tutorial.feed' and q.state='committed'))
   or d.satiety_milli is distinct from game.local_idle_satiety(coalesce(d.fed_at,d.born_at),d.evaluated_at)
   or d.juvenile_at is distinct from game.local_founder_transition(d.born_at,d.evaluated_at,'juvenile')
   or d.adult_at is distinct from game.local_founder_transition(d.born_at,d.evaluated_at,'adult') then
  raise exception 'Unproven local founder history' using errcode='P0001';
 end if;
 j:=game.local_founder_transition(d.born_at,p_at,'juvenile');
 a:=game.local_founder_transition(d.born_at,p_at,'adult');
 sat:=game.local_idle_satiety(coalesce(d.fed_at,d.born_at),p_at);
 changed:=sat<>d.satiety_milli or j is distinct from d.juvenile_at or a is distinct from d.adult_at;
 update game.local_starter_dragons set evaluated_at=p_at,satiety_milli=sat,juvenile_at=j,adult_at=a where uid=p_uid;
 return changed;
end;
$$;

create or replace function game.founder_snapshot(p_uid uuid,p_as_of timestamptz) returns jsonb
language plpgsql security invoker set search_path=pg_catalog as $$
declare snap jsonb; d game.local_starter_dragons%rowtype;
begin
 snap:=game.pre_hatch_snapshot(p_uid,p_as_of);
 select * into d from game.local_starter_dragons where uid=p_uid;
 if found then
  snap:=snap||jsonb_build_object('owned_count',1,'active_dragons',jsonb_build_array(jsonb_build_object(
   'dragon_id',d.dragon_id,'species_id',d.species_id,'level',d.level,'age',case when d.adult_at is not null then 'adult' when d.juvenile_at is not null then 'juvenile' else 'baby' end,
   'satiety_milli',d.satiety_milli,'energy_milli',d.energy_milli,'health_milli',d.health_milli,
   'activity','idle','equipped_skill_ids','[]'::jsonb)));
  snap:=jsonb_set(snap,'{tutorial_state,starter_dragon_id}',to_jsonb(d.dragon_id));
 end if;
 return snap;
end;
$$;

create or replace function game.settle_local_founder(p_uid uuid,p_request uuid,p_config bigint)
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
   satiety_milli,energy_milli,health_milli,founder_private,grant_request_id,juvenile_at,adult_at)
 values(p_uid,d_id,s.starter_hatch_job_id,s.hatch_end_at,checkpoint,r->>'species_id',
   game.local_idle_satiety(s.hatch_end_at,checkpoint),(r->>'initial_energy_milli')::integer,
   (r->>'initial_health_milli')::integer,r-'local_idle_limit_seconds'-'idle_loss_milli_per_hour'-'well_fed_baby_seconds'-'well_fed_juvenile_seconds',p_request,
    game.local_founder_transition(s.hatch_end_at,checkpoint,'juvenile'),game.local_founder_transition(s.hatch_end_at,checkpoint,'adult'));
 update game.local_tutorial set completed=6 where uid=p_uid;
 perform game.local_hatch_journal(p_uid,p_config,checkpoint,s.starter_hatch_job_id,true,sync_needed);
 return jsonb_build_object('step_id','TUT_006','dragon_id',d_id,'species_id',r->>'species_id');
end;
$$;

create or replace function game.catch_up_local_founder(p_uid uuid,p_config bigint) returns void
language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype; d game.local_starter_dragons%rowtype; p game.read_projections%rowtype;
 at_time timestamptz; req uuid; result_body jsonb; changed boolean; rev bigint;
begin
 perform game.lock_active_account(p_uid);
 select * into s from game.local_tutorial where uid=p_uid;
 if not found or s.config_version is distinct from p_config or s.fixture_region_until<=clock_timestamp() then
  raise exception 'Local fixture denied' using errcode='P0001';
 end if;
 if s.completed>=8 then raise exception 'Use local farm catch-up dispatcher' using errcode='P0001';end if;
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
   changed:=game.settle_local_founder_idle(p_uid,at_time);
   if changed then
     perform game.local_hatch_journal(p_uid,p_config,at_time,null,true,false);
   else
     perform game.publish_projection(p_uid,p_config,game.early_tutorial_snapshot(p_uid,at_time),null);
   end if;
 end if;
end;
$$;

create or replace function game.run_local_tutorial_1_7(p_uid uuid,p_session uuid,p_epoch bigint,p_request uuid,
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
   perform game.settle_local_founder_idle(p_uid,at_time);
   update game.local_tutorial set completed=7 where uid=p_uid;
   perform game.local_hatch_journal(p_uid,p_config,at_time,null,true,false);
   result_body:='{"step_id":"TUT_007"}';
 end if;
 return game.finish_sync(p_uid,p_session,p_epoch,p_request,'committed',result_body,null,null);
end;
$$;

create or replace function game.settle_local_farm_idle(p_uid uuid,p_at timestamptz) returns boolean
language plpgsql security invoker set search_path=pg_catalog as $$
declare f game.local_tutorial_farms%rowtype; r jsonb:=game.farm_rules();
 produced bigint; buf bigint; changed boolean;
begin
 perform game.lock_active_account(p_uid);
 changed:=game.settle_local_founder_idle(p_uid,p_at);
 select * into f from game.local_tutorial_farms where uid=p_uid;
 if found and not exists(select 1 from game.local_producers p where p.uid=p_uid and p.building_id=f.building_id::text) then
   if p_at<f.evaluated_at then raise exception 'Farm watermark regression' using errcode='23514'; end if;
   produced:=floor(extract(epoch from p_at-f.created_at)*(r->>'rate_per_hour')::integer/3600)::bigint;
   buf:=least((r->>'capacity')::bigint,f.buffer_amount+produced-f.produced_total);
   if produced<f.produced_total or buf<0 then raise exception 'Farm production regression' using errcode='23514'; end if;
   changed:=changed or buf<>f.buffer_amount;
   update game.local_tutorial_farms set buffer_amount=buf,produced_total=produced,evaluated_at=p_at where uid=p_uid;
 end if;
 return changed;
end;
$$;

create or replace function game.run_tutorial_steps(p_uid uuid,p_session uuid,p_epoch bigint,p_request uuid,
 p_endpoint text,p_hash text,p_config bigint,p_expected bigint,p_payload jsonb)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype;d game.local_starter_dragons%rowtype;f game.local_tutorial_farms%rowtype;
 r jsonb;admission jsonb;at_time timestamptz;step_no integer;step_id text;err text;v_id text;cell jsonb;result_body jsonb;
 qty bigint;new_farm uuid;
begin
 if p_endpoint in ('region.profile_confirm','intro.complete_or_skip','leader.create','tutorial.find_egg','tutorial.place_egg','tutorial.hatch_complete','tutorial.dragon_seen') then
   return game.run_local_tutorial_1_7(p_uid,p_session,p_epoch,p_request,p_endpoint,p_hash,p_config,p_expected,p_payload);
 end if;
 if jsonb_typeof(p_payload) is distinct from 'object' then raise exception 'Invalid tutorial payload' using errcode='22023'; end if;
 if p_endpoint='tutorial.build_farm' then step_no:=8;
 elsif p_endpoint='building.collect' then step_no:=9;v_id:=p_payload->>'building_id';
 elsif p_endpoint='tutorial.feed' then step_no:=10;v_id:=p_payload->>'dragon_id';
 elsif p_endpoint='tutorial.complete' then step_no:=11;
 else raise exception 'Unsupported local tutorial command' using errcode='22023';end if;
 if (step_no in (8,11) and p_payload<>'{}'::jsonb)
 or (step_no=9 and (jsonb_typeof(p_payload->'building_id') is distinct from 'string' or p_payload<>jsonb_build_object('building_id',v_id)))
 or (step_no=10 and (jsonb_typeof(p_payload->'dragon_id') is distinct from 'string' or p_payload<>jsonb_build_object('dragon_id',v_id))) then
   raise exception 'Invalid tutorial payload' using errcode='22023';end if;
 perform game.require_session(p_uid,p_session,p_epoch);
 select * into s from game.local_tutorial where uid=p_uid;
 if not found then raise exception 'Local fixture denied' using errcode='P0001';end if;
 at_time:=date_trunc('milliseconds',clock_timestamp());
 select * into d from game.local_starter_dragons where uid=p_uid;
 select * into f from game.local_tutorial_farms where uid=p_uid;
 r:=game.farm_rules();
 -- The ordinary owned farm can be harvested again after tutorial completion.
 -- Exact retry precedes current gate and revision; new request needs current read checkpoint.
 admission:=game.admit_sync(p_uid,p_session,p_epoch,p_request,p_endpoint,p_hash,p_config,p_expected,s.config_version,
   s.fixture_region_until>at_time and (step_no<>9 or s.completed in (8,11))
   and (s.completed<7 or (d.dragon_id is not null and game.projection_ready(p_uid,p_config,d.evaluated_at)
     and extract(epoch from at_time-d.born_at)<=(game.founder_rules()->>'local_idle_limit_seconds')::integer)));
 if admission->>'status'='receipt' then return admission->'receipt';end if;
 if admission->>'status'<>'admitted' then return admission;end if;
 if step_no=9 and s.completed=11 then
   if v_id is distinct from f.building_id::text then
     if exists(select 1 from jsonb_array_elements(s.starter_buildings) b where b->>'building_id'=v_id) then
       err:='NOT_PRODUCER';
     else
       err:='NOT_OWNED';
     end if;
     return game.finish_sync(p_uid,p_session,p_epoch,p_request,'rejected',null,err,'{}');
   end if;
   perform game.settle_local_farm_idle(p_uid,at_time);
   select buffer_amount into strict qty from game.local_tutorial_farms where uid=p_uid;
   result_body:=jsonb_build_object('entries','[]'::jsonb,'wallet_delta','[]'::jsonb);
   if qty>0 then
     update game.local_tutorial_farms set buffer_amount=0 where uid=p_uid;
     perform game.wallet_post(p_uid,p_request,'food',qty,'building_collect',v_id);
     result_body:=jsonb_build_object(
       'entries',jsonb_build_array(jsonb_build_object('building_id',v_id,'resource_id','food','collected',qty)),
       'wallet_delta',jsonb_build_array(jsonb_build_object('resource_id','food','amount',qty)));
   end if;
   perform game.local_farm_journal(p_uid,p_config,at_time);
   return game.finish_sync(p_uid,p_session,p_epoch,p_request,'committed',result_body,null,null);
 end if;
 step_id:='TUT_'||lpad(step_no::text,3,'0');
 if s.completed>=step_no then err:='ALREADY_CLAIMED';
 elsif s.completed<>step_no-1 then err:='REQ_MISSING';
 elsif step_no=8 then
   cell:=game.local_farm_cell(p_uid);
   if cell is null then err:='CELL_OCCUPIED';end if;
 elsif step_no=9 and v_id is distinct from f.building_id::text then err:='NOT_OWNED';
 elsif step_no=10 and v_id is distinct from d.dragon_id::text then err:='NOT_OWNED';
 elsif step_no=10 and not exists(select 1 from game.balances where uid=p_uid and resource='food' and amount-reserved>=(r->>'feed_food')::bigint) then err:='INSUFFICIENT_FOOD';
 end if;
 if err is not null then return game.finish_sync(p_uid,p_session,p_epoch,p_request,'rejected',null,err,'{}');end if;
 -- Local successful mutations coalesce idle/production settlement with the command.
 -- No settlement on rejected commands; read adapter refreshes independently.
 perform game.settle_local_farm_idle(p_uid,at_time);
 if not game.claim_once(p_uid,p_request,'tutorial:'||step_id) then raise exception 'Tutorial claim mismatch' using errcode='23514';end if;
 if step_no=8 then
   new_farm:=gen_random_uuid();
   insert into game.local_tutorial_farms(uid,building_id,x,y,created_at,evaluated_at,buffer_amount,grant_request_id)
    values(p_uid,new_farm,(cell->>'x')::integer,(cell->>'y')::integer,at_time,at_time,(r->>'initial_buffer')::bigint,p_request);
   result_body:=jsonb_build_object('step_id',step_id,'building_id',new_farm,'def_id',r->>'def_id','initial_buffer_food',(r->>'initial_buffer')::bigint);
 elsif step_no=9 then
   qty:=(r->>'first_collect')::bigint;
   update game.local_tutorial_farms set buffer_amount=buffer_amount-qty where uid=p_uid and buffer_amount>=qty;
   if not found then raise exception 'Tutorial buffer invariant failed' using errcode='23514';end if;
   perform game.wallet_post(p_uid,p_request,'food',qty,'tutorial_harvest',v_id);
   result_body:=jsonb_build_object('entries',jsonb_build_array(jsonb_build_object('building_id',v_id,'resource_id','food','collected',qty)),
    'wallet_delta',jsonb_build_array(jsonb_build_object('resource_id','food','amount',qty)));
 elsif step_no=10 then
   qty:=(r->>'feed_food')::bigint;
   perform game.wallet_post(p_uid,p_request,'food',-qty,'tutorial_feed',v_id);
   update game.local_starter_dragons set level=(r->>'feed_level')::integer,xp_total=(r->>'feed_total_xp')::bigint,
    fed_at=at_time,satiety_milli=least(100000,satiety_milli+qty*1000)::integer where uid=p_uid;
   result_body:=jsonb_build_object('step_id',step_id,'dragon_id',v_id,'consumed_food',qty,'level',(r->>'feed_level')::integer,'age',(select case when adult_at is not null then 'adult' when juvenile_at is not null then 'juvenile' else 'baby' end from game.local_starter_dragons where uid=p_uid));
 else
   result_body:='{"step_id":"TUT_011","tutorial_done":true}';
 end if;
 update game.local_tutorial set completed=step_no where uid=p_uid;
 perform game.local_farm_journal(p_uid,p_config,at_time);
 return game.finish_sync(p_uid,p_session,p_epoch,p_request,'committed',result_body,null,null);
end;
$$;

-- The shared primitives retain normal stale-config/revision HTTP failures.
-- Only an absent, strictly stale tutorial.feed can receive a durable rejection
-- (the existing slice receipt schema already permits VERSION_MISMATCH).
create or replace function game.admit_sync(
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
    -- Local tutorial.feed only: a catch-up may advance the revision before an
    -- unadmitted, sealed feed is retried. With the UID lock and absent key we
    -- can durably reject a strictly older request, never execute it at a new revision.
    if p_endpoint='tutorial.feed' and p_expected<rev then
      insert into game.request_registry(uid,request_id,endpoint,payload_hash,config_version,state,sync_xid,sync_revision_before)
        values(p_uid,p_request,p_endpoint,p_hash,p_config::text,'pending',pg_current_xact_id(),rev);
      return jsonb_build_object('status','receipt','receipt',game.finish_sync(p_uid,p_session,p_epoch,p_request,'rejected',null,'VERSION_MISMATCH','{}'));
    end if;
    raise exception 'VERSION_MISMATCH' using errcode='P0001';
  end if;
  xid:=pg_current_xact_id();
  insert into game.request_registry(uid,request_id,endpoint,payload_hash,config_version,state,sync_xid,sync_revision_before)
    values(p_uid,p_request,p_endpoint,p_hash,p_config::text,'pending',xid,rev);
  return jsonb_build_object('status','admitted','revision_before',rev);
end;
$$;

create or replace function game.finish_sync(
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
       (p_error_code in ('BUSY','BATTLE_BUSY','SESSION_REPLACED','REQUEST_CONFLICT')
        or (p_error_code='VERSION_MISMATCH' and r.endpoint<>'tutorial.feed'))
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
