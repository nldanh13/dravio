-- Disposable post-tutorial construction. Coordinates are lower-left cell anchors.
begin;
create table game.local_build_jobs(
 uid uuid not null references game.local_tutorial(uid), job_id uuid primary key,
 building_id text not null, def_id text not null, x integer not null, y integer not null,
 rotation integer not null, target_level integer not null, ready_at timestamptz not null,
 cost jsonb not null, unique(uid,building_id)
);
create table game.local_producers(
 uid uuid not null references game.local_tutorial(uid), building_id text not null,
 def_id text not null, level integer not null, origin_at timestamptz not null,
 produced bigint not null default 0, buffer bigint not null default 0 check(buffer>=0),
 primary key(uid,building_id)
);
alter table game.local_build_jobs enable row level security;
alter table game.local_producers enable row level security;
revoke all on game.local_build_jobs,game.local_producers from public,anon,authenticated,service_role;

alter function game.early_tutorial_snapshot(uuid,timestamptz) rename to tutorial_farm_snapshot;
create function game.early_tutorial_snapshot(p_uid uuid,p_at timestamptz) returns jsonb
language plpgsql security invoker set search_path=pg_catalog as $$
declare snap jsonb; jobs jsonb; buildings jsonb; hq int;
begin
 snap:=game.tutorial_farm_snapshot(p_uid,p_at);
 snap:=jsonb_set(snap,'{eggs}',(snap->'eggs')||(select coalesce(jsonb_agg(jsonb_build_object('egg_id',id,'species_id',species_id) order by id),'[]')
  from game.local_reward_eggs where uid=p_uid and stored));
 select coalesce(jsonb_agg(jsonb_build_object('kind','build','state','started','job_id',job_id,
  'target_id',building_id,'end_at',game.wire_time(ready_at)) order by job_id),'[]') into jobs
 from game.local_build_jobs where uid=p_uid;
 select jsonb_agg(case when p.uid is null then b else b||jsonb_build_object('buffer_amount',p.buffer,'level',p.level) end order by ord),
  max((b->>'level')::int) filter(where b->>'def_id'='BLD_001') into buildings,hq
 from jsonb_array_elements(snap->'buildings') with ordinality t(b,ord)
 left join game.local_producers p on p.uid=p_uid and p.building_id=b->>'building_id';
 if jsonb_array_length(snap->'active_dragons')=1 then
   snap:=jsonb_set(snap,'{active_dragons,0,equipped_skill_ids}',(select coalesce(jsonb_agg(skill_id order by equipped_slot),'[]')
    from game.local_skills where dragon_id::text=snap->'active_dragons'->0->>'dragon_id' and equipped_slot is not null));
 end if;
 return snap||jsonb_build_object('buildings',buildings,'hq_level',hq,'jobs',(snap->'jobs')||jobs,'quests',game.p1_quests(p_uid,p_at));
end;
$$;

create function game.settle_producer(p_uid uuid,p_id text,p_at timestamptz,r jsonb) returns boolean
language plpgsql security invoker set search_path=pg_catalog as $$
declare p game.local_producers%rowtype; lv jsonb; total bigint; next_buffer bigint;
begin
 select * into strict p from game.local_producers where uid=p_uid and building_id=p_id;
 lv:=r->'build_levels'->(p.def_id||'_'||p.level);
 total:=floor(extract(epoch from p_at-p.origin_at)*(lv->>'rate_per_hour')::int/3600);
 if total<p.produced then raise exception 'Producer watermark regression'; end if;
 next_buffer:=least((lv->>'capacity')::bigint,p.buffer+total-p.produced);
 update game.local_producers set buffer=next_buffer,produced=total where uid=p_uid and building_id=p_id;
 return next_buffer<>p.buffer;
end;
$$;

create function game.settle_builds(p_uid uuid,p_at timestamptz) returns boolean
language plpgsql security invoker set search_path=pg_catalog as $$
declare j game.local_build_jobs%rowtype; r jsonb:=game.farm_rules(); res text; id text; changed boolean:=false;
begin
 perform game.lock_active_account(p_uid);
 for j in select * from game.local_build_jobs where uid=p_uid and ready_at<=p_at order by ready_at,job_id loop
   res:=r->'build_defs'->j.def_id->>'produces';
   if j.target_level=1 then
     update game.local_tutorial set starter_buildings=starter_buildings||jsonb_build_array(jsonb_build_object(
      'building_id',j.building_id,'def_id',j.def_id,'level',1,'x',j.x,'y',j.y,'rotation',j.rotation,
      'buffer_amount',0,'buffer_resource',res)) where uid=p_uid;
     if res is not null then
       insert into game.local_producers(uid,building_id,def_id,level,origin_at)
       values(p_uid,j.building_id,j.def_id,1,j.ready_at);
     end if;
   else
     if res is not null then
       -- At the first farm upgrade transfer its existing production clock and
       -- uncollected buffer. Later levels use the ordinary producer clock.
       insert into game.local_producers(uid,building_id,def_id,level,origin_at,produced,buffer)
       select f.uid,f.building_id::text,j.def_id,1,f.created_at,f.produced_total,f.buffer_amount
       from game.local_tutorial_farms f where f.uid=p_uid and f.building_id::text=j.building_id
       on conflict(uid,building_id) do nothing;
       perform game.settle_producer(p_uid,j.building_id,j.ready_at,r);
       update game.local_producers set level=j.target_level,origin_at=j.ready_at,produced=0
       where uid=p_uid and building_id=j.building_id;
     end if;
     update game.local_tutorial set starter_buildings=(select jsonb_agg(case when b->>'building_id'=j.building_id
      then b||jsonb_build_object('level',j.target_level) else b end order by ord)
      from jsonb_array_elements(starter_buildings) with ordinality t(b,ord)) where uid=p_uid;
   end if;
   delete from game.local_build_jobs where job_id=j.job_id;
   changed:=true;
 end loop;
 for id in select building_id from game.local_producers where uid=p_uid loop
   -- Every producer must settle even if an earlier job already changed.
   if game.settle_producer(p_uid,id,p_at,r) then changed:=true;end if;
 end loop;
 return changed;
end;
$$;
alter function game.run_local_tutorial(uuid,uuid,bigint,uuid,text,text,bigint,bigint,jsonb) rename to run_tutorial_steps;
create function game.run_local_tutorial(p_uid uuid,p_session uuid,p_epoch bigint,p_request uuid,
 p_endpoint text,p_hash text,p_config bigint,p_expected bigint,p_payload jsonb) returns jsonb
language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype; r jsonb; snap jsonb; b jsonb; def jsonb; lv jsonb; cost jsonb;
 admission jsonb; err text; id text; def_id text; lvl int; hq int; x int; y int; rot int; fp jsonb;
 w int; h int; cap int; sec int; active int; n int; price record; at_time timestamptz; due timestamptz;
 job uuid:=gen_random_uuid(); result jsonb; resource text; qty bigint; starter boolean;
begin
 perform game.require_session(p_uid,p_session,p_epoch);
 select * into strict s from game.local_tutorial where uid=p_uid;
 at_time:=date_trunc('milliseconds',clock_timestamp());
 -- A pickup must admit against the last published revision. Production
 -- accrued since that read belongs in the pickup's own checkpoint.
 if p_endpoint<>'building.collect' and s.completed=11 and s.config_version=p_config and s.fixture_region_until>at_time
 and not exists(select 1 from game.request_registry where uid=p_uid and request_id=p_request) then
   if game.settle_builds(p_uid,at_time) then perform game.local_farm_journal(p_uid,p_config,at_time);end if;
 end if;
 id:=p_payload->>'building_id';
 if p_endpoint='building.collect' and s.completed=11 then
   if jsonb_typeof(p_payload->'building_id') is distinct from 'string'
      or p_payload<>jsonb_build_object('building_id',id) then
     raise exception 'Invalid collection payload' using errcode='22023';
   end if;
 elsif p_endpoint not in ('building.create','building.upgrade') then
   -- TUT_009 retains its fixed first harvest and tutorial grant.
   return game.run_tutorial_steps(p_uid,p_session,p_epoch,p_request,p_endpoint,p_hash,p_config,p_expected,p_payload);
 end if;
 admission:=game.admit_sync(p_uid,p_session,p_epoch,p_request,p_endpoint,p_hash,p_config,p_expected,s.config_version,
   s.completed=11 and s.fixture_region_until>at_time and exists(select 1 from game.local_starter_dragons d
     where d.uid=p_uid and game.projection_ready(p_uid,p_config,d.evaluated_at)
     and extract(epoch from at_time-d.born_at)<=(game.founder_rules()->>'local_idle_limit_seconds')::int));
 if admission->>'status'='receipt' then return admission->'receipt'; end if;
 if admission->>'status'<>'admitted' then return admission; end if;
 r:=game.farm_rules();
 if p_endpoint='building.collect' then
   -- Reject without advancing clocks, even when unrelated jobs are due.
   if not exists(select 1 from game.local_producers p where p.uid=p_uid and p.building_id=id)
      and not exists(select 1 from game.local_tutorial_farms f where f.uid=p_uid and f.building_id::text=id) then
     select j.def_id into def_id from game.local_build_jobs j
      where j.uid=p_uid and j.building_id=id and j.ready_at<=at_time;
     if def_id is null and not exists(select 1 from jsonb_array_elements(s.starter_buildings) v where v->>'building_id'=id) then
       err:='NOT_OWNED';
     elsif r->'build_defs'->def_id->>'produces' is null then
       err:='NOT_PRODUCER';
     end if;
     if err is not null then return game.finish_sync(p_uid,p_session,p_epoch,p_request,'rejected',null,err,'{}');end if;
   end if;
   -- An upgrade can finish between the read and this command. Always
   -- prefer its transferred producer over the retained tutorial identity.
   perform game.settle_builds(p_uid,at_time);
   perform game.settle_local_farm_idle(p_uid,at_time);
   select p.buffer,r->'build_defs'->p.def_id->>'produces' into qty,resource
   from game.local_producers p where p.uid=p_uid and p.building_id=id;
   starter:=not found;
   if starter then
     select f.buffer_amount,'food' into strict qty,resource from game.local_tutorial_farms f
      where f.uid=p_uid and f.building_id::text=id;
   end if;
   result:='{"entries":[],"wallet_delta":[]}';
   if qty>0 then
     if starter then
       update game.local_tutorial_farms set buffer_amount=0 where uid=p_uid and building_id::text=id;
     else
       update game.local_producers set buffer=0 where uid=p_uid and building_id=id;
     end if;
     perform game.wallet_post(p_uid,p_request,resource,qty,'building_collect',id);
     result:=jsonb_build_object('entries',jsonb_build_array(jsonb_build_object('building_id',id,'resource_id',resource,'collected',qty)),
      'wallet_delta',jsonb_build_array(jsonb_build_object('resource_id',resource,'amount',qty)));
   end if;
 else
   snap:=game.early_tutorial_snapshot(p_uid,at_time);
   hq:=(snap->>'hq_level')::int;
   if p_endpoint='building.create' then
     def_id:=p_payload->>'def_id'; def:=r->'build_defs'->def_id;
     id:=gen_random_uuid()::text; lvl:=1;
     x:=(p_payload->>'x')::int;y:=(p_payload->>'y')::int;rot:=(p_payload->>'rotation')::int;
     fp:=def->'footprint';w:=(fp->>0)::int;h:=(fp->>1)::int;
     if rot in (90,270) then w:=(fp->>1)::int;h:=(fp->>0)::int;end if;
     cap:=(r->'island_grid'->>0)::int/2;
     select count(*) into n from (
       select v->>'def_id' k from jsonb_array_elements(snap->'buildings') v
       union all select j.def_id from game.local_build_jobs j where j.uid=p_uid and j.target_level=1
     ) instances where k=def_id;
     if def is null or (def->>'prebuilt')::boolean or n>=(def->>'max_instances')::int then err:='FEATURE_LOCKED';
     elsif hq<(def->>'unlock_hq')::int or (n>0 and hq<(def->'second_instance'->>'hq')::int) then err:='HQ_LOCKED';
     elsif x < -cap or y < -cap or x+w>cap or y+h>cap then err:='CELL_OCCUPIED';
     else
       for b in select v from jsonb_array_elements(snap->'buildings') v union all
         select to_jsonb(j) from game.local_build_jobs j where j.uid=p_uid and j.target_level=1 loop
         fp:=r->'build_defs'->(b->>'def_id')->'footprint';
         if fp is null then raise exception 'Missing occupied footprint'; end if;
         if x<(b->>'x')::int+(fp->>(case when (b->>'rotation')::int in (90,270) then 1 else 0 end))::int
         and y<(b->>'y')::int+(fp->>(case when (b->>'rotation')::int in (90,270) then 0 else 1 end))::int
         and (b->>'x')::int<x+w and (b->>'y')::int<y+h then err:='CELL_OCCUPIED';exit;end if;
       end loop;
     end if;
     cost:=case when n>0 then def->'second_instance'->'cost' when (def->>'first_build_free')::boolean then '{}'::jsonb else def->'base_cost' end;
     sec:=(def->>'base_seconds')::int;
   else
     select v into b from jsonb_array_elements(snap->'buildings') v where v->>'building_id'=id;
     def_id:=b->>'def_id';def:=r->'build_defs'->def_id;
     lvl:=(p_payload->>'target_level')::int;
     x:=(b->>'x')::int;y:=(b->>'y')::int;rot:=(b->>'rotation')::int;
     lv:=r->'build_levels'->(def_id||'_'||lvl);
     if b is null then err:='NOT_OWNED';
     elsif (p_payload->>'target_step')::int<>1 or lvl<>(b->>'level')::int+1 or lvl>(def->>'max_level')::int then err:='LEVEL_INVALID';
     elsif exists(select 1 from game.local_build_jobs j where j.uid=p_uid and j.building_id=id) then err:='NO_BUILDER';
     elsif def_id='BLD_001' then
       lv:=r->'hq_levels'->hq::text->'next_upgrade';cost:=lv->'cost';sec:=(lv->>'seconds')::int;
     elsif hq<lvl or hq<(lv->>'min_hq')::int then err:='HQ_LOCKED';
     else cost:=lv->'cost_each_step';sec:=(lv->>'seconds_each_step')::int;end if;
   end if;
   select count(*) into active from game.local_build_jobs j where j.uid=p_uid;
   select count(*) into cap from jsonb_array_elements(r->'builder_unlock') u where (u->>'hq')::int<=hq;
   if err is null and active>=cap then err:='NO_BUILDER';end if;
   if err is null and (cost is null or sec is null) then raise exception 'Missing release construction terms';end if;
   if err is null and exists(select 1 from jsonb_each_text(cost) c left join game.balances a
     on a.uid=p_uid and a.resource=c.key where coalesce(a.amount-a.reserved,0)<c.value::bigint) then err:='INSUFFICIENT';end if;
   if err is not null then return game.finish_sync(p_uid,p_session,p_epoch,p_request,'rejected',null,err,'{}');end if;
   due:=at_time+sec*interval '1 second';
   for price in select * from jsonb_each_text(cost) where value::bigint>0 order by key loop
     perform game.wallet_post(p_uid,p_request,price.key,-price.value::bigint,'job_cost',job::text);
   end loop;
   insert into game.local_build_jobs values(p_uid,job,id,def_id,x,y,rot,lvl,due,cost);
   result:=jsonb_build_object('building_id',id,'job',jsonb_build_object('job_id',job,'ready_at',game.wire_time(due),'config_version',p_config));
   if p_endpoint='building.upgrade' then result:=result||jsonb_build_object('target_level',lvl,'target_step',1);end if;
   perform game.settle_local_farm_idle(p_uid,at_time);
 end if;
 perform game.local_farm_journal(p_uid,p_config,at_time);
 return game.finish_sync(p_uid,p_session,p_epoch,p_request,'committed',result,null,null);
end;
$$;
revoke all on all functions in schema game from public,anon,authenticated,service_role;
commit;
