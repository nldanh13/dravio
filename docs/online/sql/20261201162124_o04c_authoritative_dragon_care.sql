
alter table dravio_private.online_dragon
 add column last_feed_at timestamptz,
 add column last_pet_at timestamptz,
 add column bond_day date,
 add column bond_daily integer not null default 0 check(bond_daily between 0 and 10),
 add column last_care_request uuid,
 add column last_care_action text check(last_care_action in ('feed','pet'));
-- xp_sec is the durable feed bonus in this slice, not elapsed age.
create function dravio_private.growth_limit(p_species text) returns integer language sql immutable set search_path='' as $$
 select case p_species when 'emberling' then 300 when 'droplet' then 360 when 'sprout' then 480 when 'zephyr' then 480 when 'steamdrake' then 1500 when 'magma' then 1800 when 'sparkwing' then 2100 when 'frostfin' then 1800 when 'mossback' then 1500 when 'blossom' then 2100 when 'solaris' then 7200 when 'leviathan' then 9000 when 'amberhorn' then 9000 when 'aurorawing' then 10800 when 'celestia' then 21600 when 'gaia' then 28800 end
$$;
create function dravio_private.world_open_v2(p_generation bigint) returns jsonb language plpgsql security definer set search_path='' as $$
declare w jsonb; ds jsonb; now_at timestamptz:=clock_timestamp();
begin
 w:=dravio_private.world_open(p_generation);
 if w->>'status' is distinct from 'ready' then return w; end if;
 select coalesce(jsonb_agg(jsonb_build_object('id',d.id,'species_id',d.species_id,'nickname',d.nickname,'mutation',d.mutation,
  'xp_sec',least(lim.n,d.xp_sec+greatest(0,floor(extract(epoch from now_at-d.hatched_at)))::bigint),'growth_sec',lim.n,
  'bond',d.bond,'revision',d.revision,
  'feed_wait_ms',greatest(0,coalesce(ceil(extract(epoch from d.last_feed_at+interval '8 seconds'-now_at)*1000),0)),
  'pet_wait_ms',greatest(0,coalesce(ceil(extract(epoch from d.last_pet_at+interval '30 seconds'-now_at)*1000),0)),
  'bond_daily',case when d.bond_day=(now_at at time zone 'UTC')::date then d.bond_daily else 0 end) order by d.id),'[]'::jsonb)
 into ds from dravio_private.online_dragon d cross join lateral (select dravio_private.growth_limit(d.species_id) n) lim where d.user_id=auth.uid();
 return w||jsonb_build_object('dragons',ds);
end $$;
create function dravio_private.dragon_care(p_generation bigint,p_dragon uuid,p_expected bigint,p_request uuid,p_action text) returns jsonb
language plpgsql security definer set search_path='' as $$
declare uid uuid:=auth.uid(); d dravio_private.online_dragon%rowtype; t timestamptz; day_utc date; daily integer; gain integer; max_xp integer;
begin
 if not dravio_private.cloud_session_guard(p_generation) then return jsonb_build_object('status','session_conflict'); end if;
 if p_dragon is null or p_request is null or p_expected is null or p_expected<0 or p_expected>=9007199254740991 or p_action is null or p_action not in ('feed','pet') then return jsonb_build_object('status','invalid'); end if;
 select * into d from dravio_private.online_dragon where user_id=uid and id=p_dragon for update;
 if not found then return jsonb_build_object('status','not_found'); end if;
 if d.last_care_request=p_request and d.revision=p_expected+1 and d.last_care_action=p_action and d.last_request is null then return jsonb_build_object('status','cared','revision',d.revision); end if;
 if d.revision<>p_expected or d.last_request=p_request or d.last_care_request=p_request then return jsonb_build_object('status','conflict','revision',d.revision); end if;
 -- Direct fruit feeding is the starter pilot; future species use validated diet/inventory.
 if d.species_id<>'emberling' then return jsonb_build_object('status','invalid'); end if;
 t:=clock_timestamp(); day_utc:=(t at time zone 'UTC')::date;
 if (p_action='feed' and d.last_feed_at is not null and t<d.last_feed_at+interval '8 seconds') or
 (p_action='pet' and d.last_pet_at is not null and t<d.last_pet_at+interval '30 seconds') then return jsonb_build_object('status','cooldown'); end if;
 daily:=case when d.bond_day=day_utc then d.bond_daily else 0 end;
 gain:=case when daily<10 and d.bond<100 then 1 else 0 end;
 max_xp:=dravio_private.growth_limit(d.species_id);
 update dravio_private.online_dragon set
 xp_sec=case when p_action='feed' then least(max_xp,xp_sec+8) else xp_sec end,
 bond=bond+gain,bond_day=day_utc,bond_daily=daily+gain,
 last_feed_at=case when p_action='feed' then t else last_feed_at end,
 last_pet_at=case when p_action='pet' then t else last_pet_at end,
 revision=revision+1,last_request=null,last_care_request=p_request,last_care_action=p_action
 where id=p_dragon and user_id=uid returning * into d;
 return jsonb_build_object('status','cared','revision',d.revision);
end $$;
revoke all on function dravio_private.growth_limit(text),dravio_private.world_open_v2(bigint),dravio_private.dragon_care(bigint,uuid,bigint,uuid,text) from public,anon,authenticated;
grant execute on function dravio_private.world_open_v2(bigint),dravio_private.dragon_care(bigint,uuid,bigint,uuid,text) to authenticated;
create function public.dravio_world_open_v2(p_generation bigint) returns jsonb language sql set search_path='' as $$select dravio_private.world_open_v2(p_generation)$$;
create function public.dravio_dragon_care(p_generation bigint,p_dragon uuid,p_expected bigint,p_request uuid,p_action text) returns jsonb language sql set search_path='' as $$select dravio_private.dragon_care(p_generation,p_dragon,p_expected,p_request,p_action)$$;
revoke all on function public.dravio_world_open_v2(bigint),public.dravio_dragon_care(bigint,uuid,bigint,uuid,text) from public,anon,authenticated;
grant execute on function public.dravio_world_open_v2(bigint),public.dravio_dragon_care(bigint,uuid,bigint,uuid,text) to authenticated;
