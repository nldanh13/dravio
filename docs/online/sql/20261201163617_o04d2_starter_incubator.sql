
create table dravio_private.online_starter_egg (
 user_id uuid primary key references auth.users(id) on delete cascade,
 id uuid unique not null default gen_random_uuid(),
 bought_at timestamptz not null,
 ready_at timestamptz not null,
 buy_request uuid not null,
 buy_revision bigint not null,
 claimed_at timestamptz,
 claim_request uuid,
 check(ready_at>=bought_at),
 check((claimed_at is null)=(claim_request is null))
);
alter table dravio_private.online_starter_egg enable row level security;
revoke all on dravio_private.online_starter_egg from public,anon,authenticated;
create function dravio_private.starter_egg_buy(p_generation bigint,p_expected bigint,p_request uuid) returns jsonb
language plpgsql security definer set search_path='' as $$
declare uid uuid:=auth.uid(); w dravio_private.idle_wallet%rowtype; e dravio_private.online_starter_egg%rowtype; t timestamptz;
begin
 if not dravio_private.cloud_session_guard(p_generation) then return jsonb_build_object('status','session_conflict'); end if;
 if p_request is null or p_expected is null or p_expected<0 or p_expected>=9007199254740991 then return jsonb_build_object('status','invalid'); end if;
 select * into e from dravio_private.online_starter_egg where user_id=uid;
 if found then
   if e.buy_request=p_request and e.buy_revision=p_expected then return jsonb_build_object('status','bought'); end if;
   return jsonb_build_object('status','used');
 end if;
 select * into w from dravio_private.idle_wallet where user_id=uid for update;
 if not found then return jsonb_build_object('status','invalid'); end if;
 if w.revision<>p_expected or w.last_request=p_request then return jsonb_build_object('status','conflict'); end if;
 if w.gold_micro<100000000 then return jsonb_build_object('status','insufficient'); end if;
 t:=clock_timestamp();
 update dravio_private.idle_wallet set gold_micro=gold_micro-100000000,revision=revision+1,last_request=null,last_result=null where user_id=uid;
 insert into dravio_private.online_starter_egg(user_id,bought_at,ready_at,buy_request,buy_revision) values(uid,t,t+interval '5 minutes',p_request,p_expected);
 return jsonb_build_object('status','bought');
end $$;
create function dravio_private.starter_egg_claim(p_generation bigint,p_egg uuid,p_request uuid,p_habitat text) returns jsonb
language plpgsql security definer set search_path='' as $$
declare uid uuid:=auth.uid(); e dravio_private.online_starter_egg%rowtype; o dravio_private.online_origin%rowtype; t timestamptz;
begin
 if not dravio_private.cloud_session_guard(p_generation) then return jsonb_build_object('status','session_conflict'); end if;
 if p_egg is null or p_request is null or (p_habitat is not null and p_habitat not in ('origin_meadow','origin_pondbank')) then return jsonb_build_object('status','invalid'); end if;
 select * into e from dravio_private.online_starter_egg where user_id=uid and id=p_egg for update;
 if not found then return jsonb_build_object('status','not_found'); end if;
 if e.claimed_at is not null then return jsonb_build_object('status',case when e.claim_request=p_request then 'hatched' else 'used' end); end if;
 t:=clock_timestamp();
 if t<e.ready_at then return jsonb_build_object('status','early'); end if;
 select * into o from dravio_private.online_origin where user_id=uid;
 if p_habitat='origin_pondbank' and not coalesce(o.pond_unlocked,false) then return jsonb_build_object('status','locked'); end if;
 if p_habitat is not null and (select count(*) from dravio_private.online_dragon where user_id=uid and habitat_id is not null)>=5 then return jsonb_build_object('status','full'); end if;
 insert into dravio_private.online_dragon(id,user_id,starter,species_id,mutation,hatched_at,habitat_id,producing)
 values(e.id,uid,false,'sprout','normal',t,p_habitat,false);
 update dravio_private.online_starter_egg set claimed_at=t,claim_request=p_request where user_id=uid;
 return jsonb_build_object('status','hatched');
end $$;
-- Extend the existing placement/care guards to the second pilot species.
do $$
declare def text; orig text;
begin
 def:=pg_get_functiondef('dravio_private.dragon_place(bigint,uuid,bigint,uuid,text,boolean)'::regprocedure); orig:=def;
 def:=replace(def,'if not d.starter or d.species_id<>''emberling'' then','if d.species_id not in (''emberling'',''sprout'') then');
 if def=orig then raise exception 'species guard missing'; end if;
 orig:=def;
 def:=replace(def,'if p_habitat=''origin_pondbank'' then','if (d.species_id=''emberling'' and p_habitat=''origin_pondbank'') or (d.species_id=''sprout'' and p_habitat=''origin_warm_rocks'') then');
 if def=orig then raise exception 'habitat guard missing'; end if;
 orig:=def;
 def:=replace(def,'rate_micro_per_sec=case when p_producing then 25000 else 0 end','rate_micro_per_sec=h.rate_micro_per_sec+(case when p_producing then 1 else -1 end)*(case when d.species_id=''emberling'' then 25000 else 27000 end)');
 if def=orig then raise exception 'rate marker missing'; end if;
 execute def;
 def:=pg_get_functiondef('dravio_private.dragon_care(bigint,uuid,bigint,uuid,text)'::regprocedure); orig:=def;
 def:=replace(def,'if d.species_id<>''emberling'' then','if d.species_id not in (''emberling'',''sprout'') then');
 if def=orig then raise exception 'care species guard missing'; end if;
 execute def;
end $$;
create function dravio_private.world_open_v4(p_generation bigint) returns jsonb
language plpgsql security definer set search_path='' as $$
declare w jsonb; e dravio_private.online_starter_egg%rowtype; egg jsonb;
begin
 w:=dravio_private.world_open_v3(p_generation);
 if w->>'status' is distinct from 'ready' then return w; end if;
 select * into e from dravio_private.online_starter_egg where user_id=auth.uid();
 if not found then egg:=jsonb_build_object('status','available');
 elsif e.claimed_at is not null then egg:=jsonb_build_object('status','hatched','id',e.id);
 else egg:=jsonb_build_object('status','incubating','id',e.id,'wait_ms',greatest(0,ceil(extract(epoch from e.ready_at-clock_timestamp())*1000)));
 end if;
 return w||jsonb_build_object('starter_egg',egg);
end $$;
revoke all on function dravio_private.starter_egg_buy(bigint,bigint,uuid),dravio_private.starter_egg_claim(bigint,uuid,uuid,text),dravio_private.world_open_v4(bigint) from public,anon,authenticated;
grant execute on function dravio_private.starter_egg_buy(bigint,bigint,uuid),dravio_private.starter_egg_claim(bigint,uuid,uuid,text),dravio_private.world_open_v4(bigint) to authenticated;
create function public.dravio_starter_egg_buy(p_generation bigint,p_expected bigint,p_request uuid) returns jsonb language sql set search_path='' as $$select dravio_private.starter_egg_buy(p_generation,p_expected,p_request)$$;
create function public.dravio_starter_egg_claim(p_generation bigint,p_egg uuid,p_request uuid,p_habitat text) returns jsonb language sql set search_path='' as $$select dravio_private.starter_egg_claim(p_generation,p_egg,p_request,p_habitat)$$;
create function public.dravio_world_open_v4(p_generation bigint) returns jsonb language sql set search_path='' as $$select dravio_private.world_open_v4(p_generation)$$;
revoke all on function public.dravio_starter_egg_buy(bigint,bigint,uuid),public.dravio_starter_egg_claim(bigint,uuid,uuid,text),public.dravio_world_open_v4(bigint) from public,anon,authenticated;
grant execute on function public.dravio_starter_egg_buy(bigint,bigint,uuid),public.dravio_starter_egg_claim(bigint,uuid,uuid,text),public.dravio_world_open_v4(bigint) to authenticated;
