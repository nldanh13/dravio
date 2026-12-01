
create table dravio_private.online_origin (
 user_id uuid primary key references auth.users(id) on delete cascade,
 ember_profile boolean not null default false,
 thermal_discovered boolean not null default false,
 aquatic_discovered boolean not null default false,
 warm_unlocked boolean not null default false,
 pond_unlocked boolean not null default false,
 check(not warm_unlocked or thermal_discovered),
 check(not pond_unlocked or aquatic_discovered)
);
alter table dravio_private.online_origin enable row level security;
revoke all on dravio_private.online_origin from public,anon,authenticated;
alter table dravio_private.online_dragon
 add column habitat_id text default 'origin_meadow' check(habitat_id in ('origin_meadow','origin_warm_rocks','origin_pondbank')),
 add column producing boolean not null default true,
 add column last_place_request uuid,
 add constraint online_dragon_placed_production check(not producing or habitat_id is not null);
-- Future non-starter acquisition must specify location and production explicitly.
create function dravio_private.origin_action(p_generation bigint,p_action text,p_habitat text) returns jsonb
language plpgsql security definer set search_path='' as $$
declare uid uuid:=auth.uid(); o dravio_private.online_origin%rowtype;
begin
 if not dravio_private.cloud_session_guard(p_generation) then return jsonb_build_object('status','session_conflict'); end if;
 if p_action is null or p_action not in ('profile','survey','unlock') or p_habitat is null or p_habitat not in ('origin_warm_rocks','origin_pondbank') then return jsonb_build_object('status','invalid'); end if;
 insert into dravio_private.online_origin(user_id) values(uid) on conflict do nothing;
 select * into o from dravio_private.online_origin where user_id=uid for update;
 if p_action='profile' then
   if p_habitat<>'origin_warm_rocks' or not exists(select 1 from dravio_private.online_dragon where user_id=uid and species_id='emberling') then return jsonb_build_object('status','requirements'); end if;
   update dravio_private.online_origin set ember_profile=true where user_id=uid and not ember_profile;
 elsif p_action='survey' then
   if p_habitat='origin_warm_rocks' then
     if not o.ember_profile or not exists(select 1 from dravio_private.online_dragon where user_id=uid and species_id='emberling') then return jsonb_build_object('status','requirements'); end if;
     update dravio_private.online_origin set thermal_discovered=true where user_id=uid and not thermal_discovered;
   else
     update dravio_private.online_origin set aquatic_discovered=true where user_id=uid and not aquatic_discovered;
   end if;
 else
   if p_habitat='origin_warm_rocks' then
     if not o.thermal_discovered then return jsonb_build_object('status','requirements'); end if;
     update dravio_private.online_origin set warm_unlocked=true where user_id=uid and not warm_unlocked;
   else
     if not o.aquatic_discovered then return jsonb_build_object('status','requirements'); end if;
     update dravio_private.online_origin set pond_unlocked=true where user_id=uid and not pond_unlocked;
   end if;
 end if;
 return jsonb_build_object('status','ok');
end $$;
create function dravio_private.dragon_place(p_generation bigint,p_dragon uuid,p_expected bigint,p_request uuid,p_habitat text,p_producing boolean) returns jsonb
language plpgsql security definer set search_path='' as $$
declare uid uuid:=auth.uid(); d dravio_private.online_dragon%rowtype; o dravio_private.online_origin%rowtype; h dravio_private.idle_habitat%rowtype; projected record; now_ms bigint;
begin
 if not dravio_private.cloud_session_guard(p_generation) then return jsonb_build_object('status','session_conflict'); end if;
 if p_dragon is null or p_request is null or p_expected is null or p_expected<0 or p_expected>=9007199254740991 or p_producing is null or (p_habitat is null and p_producing) or (p_habitat is not null and p_habitat not in ('origin_meadow','origin_warm_rocks','origin_pondbank')) then return jsonb_build_object('status','invalid'); end if;
 select * into d from dravio_private.online_dragon where user_id=uid and id=p_dragon for update;
 if not found then return jsonb_build_object('status','not_found'); end if;
 if d.last_place_request=p_request and d.revision=p_expected+1 and d.habitat_id is not distinct from p_habitat and d.producing=p_producing then return jsonb_build_object('status','placed','revision',d.revision); end if;
 if d.revision<>p_expected or d.last_place_request=p_request or d.last_request=p_request or d.last_care_request=p_request then return jsonb_build_object('status','conflict'); end if;
 -- Production and placement support the starter only until the full species economy is wired.
 if not d.starter or d.species_id<>'emberling' then return jsonb_build_object('status','invalid'); end if;
 insert into dravio_private.online_origin(user_id) values(uid) on conflict do nothing;
 select * into o from dravio_private.online_origin where user_id=uid;
 if (p_habitat='origin_warm_rocks' and not o.warm_unlocked) or (p_habitat='origin_pondbank' and not o.pond_unlocked) then return jsonb_build_object('status','locked'); end if;
 if p_habitat='origin_pondbank' then return jsonb_build_object('status','unsuitable'); end if;
 if p_habitat is not null and d.habitat_id is null and (select count(*) from dravio_private.online_dragon where user_id=uid and habitat_id is not null)>=5 then return jsonb_build_object('status','full'); end if;
 if p_producing and not d.producing and (select count(*) from dravio_private.online_dragon where user_id=uid and producing)>=5 then return jsonb_build_object('status','budget'); end if;
 if d.habitat_id is not distinct from p_habitat and d.producing=p_producing then return jsonb_build_object('status','placed','revision',d.revision); end if;
 if d.producing<>p_producing then
   select * into h from dravio_private.idle_habitat where user_id=uid and habitat_id='starter-pilot' for update;
   if not found then return jsonb_build_object('status','invalid'); end if;
   now_ms:=floor(extract(epoch from clock_timestamp())*1000)::bigint;
   select * into projected from dravio_private.idle_project(h.rate_micro_per_sec,h.cap_micro,h.stored_micro,h.remainder,h.settled_ms,now_ms);
   update dravio_private.idle_habitat set stored_micro=projected.available_micro,remainder=projected.next_remainder,settled_ms=projected.next_settled_ms,rate_micro_per_sec=case when p_producing then 25000 else 0 end where user_id=uid and habitat_id='starter-pilot';
 end if;
 update dravio_private.online_dragon set habitat_id=p_habitat,producing=p_producing,revision=revision+1,last_place_request=p_request,last_request=null,last_care_request=null,last_care_action=null where user_id=uid and id=p_dragon returning * into d;
 return jsonb_build_object('status','placed','revision',d.revision);
end $$;
create function dravio_private.world_open_v3(p_generation bigint) returns jsonb
language plpgsql security definer set search_path='' as $$
declare w jsonb; ds jsonb; o dravio_private.online_origin%rowtype; occupied bigint; production bigint;
begin
 w:=dravio_private.world_open_v2(p_generation);
 if w->>'status' is distinct from 'ready' then return w; end if;
 insert into dravio_private.online_origin(user_id) values(auth.uid()) on conflict do nothing;
 select * into o from dravio_private.online_origin where user_id=auth.uid();
 select coalesce(jsonb_agg(j.value||jsonb_build_object('habitat_id',d.habitat_id,'producing',d.producing) order by d.id),'[]'::jsonb)
 into ds from jsonb_array_elements(w->'dragons') j join dravio_private.online_dragon d on d.id=(j.value->>'id')::uuid and d.user_id=auth.uid();
 select count(*) filter(where habitat_id is not null),count(*) filter(where producing) into occupied,production from dravio_private.online_dragon where user_id=auth.uid();
 return w||jsonb_build_object('dragons',ds,'origin',jsonb_build_object('ember_profile',o.ember_profile,'thermal_discovered',o.thermal_discovered,'aquatic_discovered',o.aquatic_discovered,'warm_unlocked',o.warm_unlocked,'pond_unlocked',o.pond_unlocked,'occupied',occupied,'capacity',5,'producing',production,'budget',5));
end $$;
-- Block feeding/petting in storage even through the older care wrapper.
do $$
declare def text; marker text:=' if d.species_id<>''emberling'' then';
begin
 def:=pg_get_functiondef('dravio_private.dragon_care(bigint,uuid,bigint,uuid,text)'::regprocedure);
 if strpos(def,marker)=0 then raise exception 'care guard marker missing'; end if;
 execute replace(def,marker,' if d.habitat_id is null then return jsonb_build_object(''status'',''invalid''); end if;'||chr(10)||marker);
end $$;
revoke all on function dravio_private.origin_action(bigint,text,text),dravio_private.dragon_place(bigint,uuid,bigint,uuid,text,boolean),dravio_private.world_open_v3(bigint) from public,anon,authenticated;
grant execute on function dravio_private.origin_action(bigint,text,text),dravio_private.dragon_place(bigint,uuid,bigint,uuid,text,boolean),dravio_private.world_open_v3(bigint) to authenticated;
create function public.dravio_origin_action(p_generation bigint,p_action text,p_habitat text) returns jsonb language sql set search_path='' as $$select dravio_private.origin_action(p_generation,p_action,p_habitat)$$;
create function public.dravio_dragon_place(p_generation bigint,p_dragon uuid,p_expected bigint,p_request uuid,p_habitat text,p_producing boolean) returns jsonb language sql set search_path='' as $$select dravio_private.dragon_place(p_generation,p_dragon,p_expected,p_request,p_habitat,p_producing)$$;
create function public.dravio_world_open_v3(p_generation bigint) returns jsonb language sql set search_path='' as $$select dravio_private.world_open_v3(p_generation)$$;
revoke all on function public.dravio_origin_action(bigint,text,text),public.dravio_dragon_place(bigint,uuid,bigint,uuid,text,boolean),public.dravio_world_open_v3(bigint) from public,anon,authenticated;
grant execute on function public.dravio_origin_action(bigint,text,text),public.dravio_dragon_place(bigint,uuid,bigint,uuid,text,boolean),public.dravio_world_open_v3(bigint) to authenticated;
