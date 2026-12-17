-- Local-only last four mandatory tutorial steps, not general build/feed/collect.
begin;
create table game.local_farm_rules(singleton boolean primary key check(singleton),rules jsonb not null check(jsonb_typeof(rules)='object'));
create table game.local_tutorial_farms(
 uid uuid primary key references game.local_tutorial(uid), building_id uuid not null unique,
 x integer not null check(x between -32 and 31), y integer not null check(y between -32 and 31),
 created_at timestamptz not null, evaluated_at timestamptz not null check(evaluated_at>=created_at),
 buffer_amount bigint not null check(buffer_amount>=0), produced_total bigint not null default 0 check(produced_total>=0),
 grant_request_id uuid not null, foreign key(uid,grant_request_id) references game.request_registry(uid,request_id)
);
alter table game.local_farm_rules enable row level security;
alter table game.local_tutorial_farms enable row level security;
revoke all on game.local_farm_rules,game.local_tutorial_farms from public,anon,authenticated,service_role;
alter table game.local_tutorial drop constraint local_tutorial_completed_check,
 add constraint local_tutorial_completed_check check(completed between 0 and 11);
alter table game.local_starter_dragons drop constraint local_starter_dragons_level_check,
 add column xp_total bigint not null default 0,
 add column fed_at timestamptz,
 add constraint local_first_feed_state check(
  (level=1 and xp_total=0 and fed_at is null) or
  (level=2 and xp_total>0 and fed_at is not null and fed_at>=born_at and fed_at<=evaluated_at));

create function game.farm_rules() returns jsonb language plpgsql stable security invoker set search_path=pg_catalog as $$
declare r jsonb;
begin
 select rules into r from game.local_farm_rules where singleton;
 if not found then raise exception 'Local farm config unavailable' using errcode='P0001'; end if;
 return r;
end;
$$;

-- Local fixture location relative to HQ, with conservative rectangle clearance.
-- This is not a production terrain/obstacle/expansion validator.
create function game.local_farm_cell(p_uid uuid) returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype; r jsonb:=game.farm_rules(); hq jsonb; b jsonb;
 fx integer; fy integer; fw integer; fh integer; bw integer; bh integer;
begin
 select * into s from game.local_tutorial where uid=p_uid;
 select v into hq from jsonb_array_elements(s.starter_buildings) v where v->>'def_id'='BLD_001';
 if hq is null then return null; end if;
 fx:=(hq->>'x')::integer;fy:=(hq->>'y')::integer+6;
 fw:=(r->'footprints'->'BLD_004'->>0)::integer;fh:=(r->'footprints'->'BLD_004'->>1)::integer;
 if fx< -32 or fy< -32 or fx+fw>32 or fy+fh>32 then return null; end if;
 for b in select v from jsonb_array_elements(s.starter_buildings) v loop
   bw:=(r->'footprints'->(b->>'def_id')->>0)::integer;bh:=(r->'footprints'->(b->>'def_id')->>1)::integer;
   if (b->>'rotation')::integer in (90,270) then
     bw:=(r->'footprints'->(b->>'def_id')->>1)::integer;bh:=(r->'footprints'->(b->>'def_id')->>0)::integer;
   end if;
   if bw is null or bh is null or (abs(fx-(b->>'x')::integer)<greatest(fw,bw)
       and abs(fy-(b->>'y')::integer)<greatest(fh,bh)) then return null; end if;
 end loop;
 return jsonb_build_object('x',fx,'y',fy);
end;
$$;

alter function game.early_tutorial_snapshot(uuid,timestamptz) rename to founder_snapshot;
create function game.early_tutorial_snapshot(p_uid uuid,p_as_of timestamptz) returns jsonb
language plpgsql security invoker set search_path=pg_catalog as $$
declare snap jsonb; f game.local_tutorial_farms%rowtype;
begin
 snap:=game.founder_snapshot(p_uid,p_as_of);
 select * into f from game.local_tutorial_farms where uid=p_uid;
 if found then
   snap:=jsonb_set(snap,'{buildings}',(snap->'buildings')||jsonb_build_array(jsonb_build_object(
    'building_id',f.building_id,'def_id','BLD_004','level',1,'x',f.x,'y',f.y,'rotation',0,
    'buffer_amount',f.buffer_amount,'buffer_resource','food')));
   snap:=jsonb_set(snap,'{tutorial_state,starter_farm_id}',to_jsonb(f.building_id));
 end if;
 return snap;
end;
$$;

-- Complete local idle and producer checkpoint within the supported 900s window.
-- Absolute floors preserve fractional production across multiple refreshes.
-- The tutorial has no worker assignment and no general auto-feed or age changes.
create function game.settle_local_farm_idle(p_uid uuid,p_at timestamptz) returns boolean
language plpgsql security invoker set search_path=pg_catalog as $$
declare d game.local_starter_dragons%rowtype; f game.local_tutorial_farms%rowtype; r jsonb:=game.farm_rules();
 sat integer; produced bigint; buf bigint; changed boolean;
begin
 perform game.lock_active_account(p_uid);
 select * into d from game.local_starter_dragons where uid=p_uid;
 if not found or extract(epoch from p_at-d.born_at)>(game.founder_rules()->>'local_idle_limit_seconds')::integer
   or p_at<d.evaluated_at then raise exception 'Local idle checkpoint outside supported interval' using errcode='P0001'; end if;
 sat:=game.local_idle_satiety(coalesce(d.fed_at,d.born_at),p_at);
 changed:=sat<>d.satiety_milli;
 update game.local_starter_dragons set satiety_milli=sat,evaluated_at=p_at where uid=p_uid;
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

create function game.local_farm_journal(p_uid uuid,p_config bigint,p_at timestamptz) returns void
language plpgsql security invoker set search_path=pg_catalog as $$
declare rev bigint; snap jsonb; change jsonb;
begin
 perform game.lock_active_account(p_uid);
 update game.accounts set revision=revision+1 where uid=p_uid returning revision into rev;
 perform game.p1_lifetime_rights(p_uid);
 snap:=game.early_tutorial_snapshot(p_uid,p_at);
 change:=(snap-'buildings'-'active_dragons'-'eggs'-'jobs'-'quests')||jsonb_build_object(
  'buildings_upsert',snap->'buildings','buildings_removed','[]'::jsonb,
  'dragons_upsert',snap->'active_dragons','dragons_removed','[]'::jsonb,
  'eggs_upsert',snap->'eggs','eggs_removed','[]'::jsonb,'jobs_upsert',snap->'jobs','jobs_removed',
  (select coalesce(jsonb_agg(old_job->'job_id'),'[]'::jsonb) from game.read_projections p,
   lateral jsonb_array_elements(p.snapshot->'jobs') old_job where p.uid=p_uid and not exists
   (select 1 from jsonb_array_elements(snap->'jobs') j where j->>'job_id'=old_job->>'job_id')),
  'quests_upsert',snap->'quests','quests_removed',(select coalesce(jsonb_agg(jsonb_build_object('quest_id',q->'quest_id','period_id',q->'period_id')),'[]')
   from game.read_projections p,lateral jsonb_array_elements(p.snapshot->'quests') q where p.uid=p_uid and not exists(
   select 1 from jsonb_array_elements(snap->'quests') n where n->>'quest_id'=q->>'quest_id' and n->>'period_id'=q->>'period_id')));
 insert into game.revision_log(uid,revision,config_version,delta) values(p_uid,rev,p_config::text,change);
 perform game.publish_projection(p_uid,p_config,snap,null);
end;
$$;

-- Dispatch read catch-up: no old founder-only evaluation once farm/feed exists.
create or replace function game.refresh_early_tutorial(p_uid uuid,p_config bigint) returns void
language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype; d game.local_starter_dragons%rowtype; p game.read_projections%rowtype; at_time timestamptz;
 buildings_changed boolean; farm_changed boolean;
begin
 perform game.lock_active_account(p_uid);
 select * into s from game.local_tutorial where uid=p_uid;
 if not found or s.config_version is distinct from p_config or s.fixture_region_until<=clock_timestamp() then
  raise exception 'Local fixture denied' using errcode='P0001';
 end if;
 if s.completed<8 then perform game.catch_up_local_founder(p_uid,p_config);return;end if;
 select * into d from game.local_starter_dragons where uid=p_uid;
 at_time:=date_trunc('milliseconds',clock_timestamp());
 if not found then raise exception 'Missing local founder' using errcode='23514';end if;
 if extract(epoch from at_time-d.born_at)>(game.founder_rules()->>'local_idle_limit_seconds')::integer then
   select * into p from game.read_projections where uid=p_uid;
   perform game.publish_projection(p_uid,p_config,p.snapshot,1000);
   return;
 end if;
 -- Both calls write watermarks. A true buildings_changed can short-circuit
 -- an OR expression and skip the starter farm and founder on the same read.
 buildings_changed:=game.settle_builds(p_uid,at_time);
 farm_changed:=game.settle_local_farm_idle(p_uid,at_time);
 if farm_changed or buildings_changed or game.p1_quests(p_uid,at_time) is distinct from
    (select snapshot->'quests' from game.read_projections where uid=p_uid) then
   perform game.local_farm_journal(p_uid,p_config,at_time);
 else
   perform game.publish_projection(p_uid,p_config,game.early_tutorial_snapshot(p_uid,at_time),null);
 end if;
end;
$$;

alter function game.run_local_tutorial(uuid,uuid,bigint,uuid,text,text,bigint,bigint,jsonb) rename to run_local_tutorial_1_7;
create function game.run_local_tutorial(p_uid uuid,p_session uuid,p_epoch bigint,p_request uuid,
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
   result_body:=jsonb_build_object('step_id',step_id,'dragon_id',v_id,'consumed_food',qty,'level',(r->>'feed_level')::integer,'age','baby');
 else
   result_body:='{"step_id":"TUT_011","tutorial_done":true}';
 end if;
 update game.local_tutorial set completed=step_no where uid=p_uid;
 perform game.local_farm_journal(p_uid,p_config,at_time);
 return game.finish_sync(p_uid,p_session,p_epoch,p_request,'committed',result_body,null,null);
end;
$$;
create or replace function game.catch_up_local_founder(p_uid uuid,p_config bigint) returns void
language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype; d game.local_starter_dragons%rowtype; p game.read_projections%rowtype;
 at_time timestamptz; req uuid; result_body jsonb; satiety integer; rev bigint;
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

revoke all on all functions in schema game from public,anon,authenticated,service_role;
commit;
