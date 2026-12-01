
create table dravio_private.online_dragon (
 id uuid primary key default gen_random_uuid(),
 user_id uuid not null references auth.users(id) on delete cascade,
 starter boolean not null default false,
 species_id text not null check (species_id in ('emberling','droplet','sprout','zephyr','steamdrake','magma','sparkwing','frostfin','mossback','blossom','solaris','leviathan','amberhorn','aurorawing','celestia','gaia')),
 nickname text check (nickname is null or char_length(nickname) between 1 and 24),
 mutation text not null default 'normal' check (mutation in ('normal','crystal','golden','prismatic')),
 hatched_at timestamptz not null default clock_timestamp(),
 xp_sec bigint not null default 0 check (xp_sec between 0 and 9007199254740991),
 bond integer not null default 0 check (bond between 0 and 100),
 revision bigint not null default 0 check (revision between 0 and 9007199254740991),
 last_request uuid
);
create unique index online_dragon_one_starter on dravio_private.online_dragon(user_id) where starter;
create index online_dragon_owner on dravio_private.online_dragon(user_id,id);
alter table dravio_private.online_dragon enable row level security;
revoke all on dravio_private.online_dragon from public,anon,authenticated;
create function dravio_private.world_open(p_generation bigint) returns jsonb
language plpgsql security definer set search_path='' as $$
declare uid uuid:=auth.uid(); wallet jsonb; dragons jsonb;
begin
 if not dravio_private.cloud_session_guard(p_generation) then return jsonb_build_object('status','session_conflict'); end if;
 wallet:=dravio_private.online_open(p_generation);
 if wallet->>'status' is distinct from 'ready' then return wallet; end if;
 insert into dravio_private.online_dragon(user_id,starter,species_id) values(uid,true,'emberling')
 on conflict(user_id) where starter do nothing;
 select coalesce(jsonb_agg(jsonb_build_object('id',d.id,'species_id',d.species_id,'nickname',d.nickname,'mutation',d.mutation,'xp_sec',d.xp_sec,'bond',d.bond,'revision',d.revision) order by d.id),'[]'::jsonb)
 into dragons from dravio_private.online_dragon d where d.user_id=uid;
 return wallet||jsonb_build_object('dragons',dragons);
end $$;
create function dravio_private.dragon_rename(p_generation bigint,p_dragon uuid,p_expected bigint,p_request uuid,p_name text) returns jsonb
language plpgsql security definer set search_path='' as $$
declare uid uuid:=auth.uid(); d dravio_private.online_dragon%rowtype; clean text;
begin
 if not dravio_private.cloud_session_guard(p_generation) then return jsonb_build_object('status','session_conflict'); end if;
 if p_dragon is null or p_request is null or p_expected is null or p_expected<0 or p_expected>=9007199254740991 then return jsonb_build_object('status','invalid'); end if;
 if p_name is not null then
   if octet_length(p_name)>256 then return jsonb_build_object('status','invalid'); end if;
   clean:=normalize(btrim(p_name),NFC);
   if char_length(clean) not between 1 and 24 or clean ~ '[[:cntrl:]]' or clean ~ U&'[\202A-\202E\2066-\2069\200E\200F\FFFD]' then return jsonb_build_object('status','invalid'); end if;
 end if;
 select * into d from dravio_private.online_dragon where user_id=uid and id=p_dragon for update;
 if not found then return jsonb_build_object('status','not_found'); end if;
 if d.last_request=p_request and d.revision=p_expected+1 and d.nickname is not distinct from clean then return jsonb_build_object('status','renamed','revision',d.revision); end if;
 if d.revision<>p_expected or d.last_request=p_request then return jsonb_build_object('status','conflict','revision',d.revision); end if;
 update dravio_private.online_dragon set nickname=clean,revision=revision+1,last_request=p_request where user_id=uid and id=p_dragon returning * into d;
 return jsonb_build_object('status','renamed','revision',d.revision);
end $$;
revoke all on function dravio_private.world_open(bigint),dravio_private.dragon_rename(bigint,uuid,bigint,uuid,text) from public,anon,authenticated;
grant execute on function dravio_private.world_open(bigint),dravio_private.dragon_rename(bigint,uuid,bigint,uuid,text) to authenticated;
create function public.dravio_world_open(p_generation bigint) returns jsonb language sql set search_path='' as $$select dravio_private.world_open(p_generation)$$;
create function public.dravio_dragon_rename(p_generation bigint,p_dragon uuid,p_expected bigint,p_request uuid,p_name text) returns jsonb language sql set search_path='' as $$select dravio_private.dragon_rename(p_generation,p_dragon,p_expected,p_request,p_name)$$;
revoke all on function public.dravio_world_open(bigint),public.dravio_dragon_rename(bigint,uuid,bigint,uuid,text) from public,anon,authenticated;
grant execute on function public.dravio_world_open(bigint),public.dravio_dragon_rename(bigint,uuid,bigint,uuid,text) to authenticated;
