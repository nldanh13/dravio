
create function dravio_private.founder_genes(p_id uuid) returns jsonb language sql immutable set search_path='' as $$
 select jsonb_object_agg(locus, case
 when (get_byte(decode(md5(p_id::text||locus),'hex'),0)&1)=0 and (get_byte(decode(md5(p_id::text||locus),'hex'),1)&1)=0 then jsonb_build_array(dom,dom)
 when (get_byte(decode(md5(p_id::text||locus),'hex'),0)&1)=1 and (get_byte(decode(md5(p_id::text||locus),'hex'),1)&1)=1 then jsonb_build_array(rec,rec)
 else jsonb_build_array(dom,rec) end)
 from (values ('pigment','R','r'),('pattern','P','p'),('eye','B','b')) x(locus,dom,rec)
$$;
alter table dravio_private.online_dragon add column genotype jsonb,
 add column parent_ids uuid[] not null default '{}',
 add column grandparent_ids uuid[] not null default '{}',
 add column lineage_generation integer not null default 1 check(lineage_generation>=1),
 add column breed_ready_at timestamptz;
update dravio_private.online_dragon set genotype=dravio_private.founder_genes(id) where genotype is null;
alter table dravio_private.online_dragon alter column genotype set not null;
create function dravio_private.dragon_default_genes() returns trigger language plpgsql set search_path='' as $$
begin if new.genotype is null then new.genotype:=dravio_private.founder_genes(new.id); end if; return new; end $$;
create trigger online_dragon_default_genes before insert on dravio_private.online_dragon for each row execute function dravio_private.dragon_default_genes();
create function dravio_private.t_catalog(p_species text) returns table(rank integer,element_mask integer,rate bigint) language sql immutable set search_path='' as $$
 select v.r,v.m,v.g from (values ('emberling',0,1,25000::bigint),('sprout',0,2,27000::bigint),('magma',1,3,75000::bigint),('amberhorn',2,3,200000::bigint)) v(id,r,m,g) where v.id=p_species
$$;
create function dravio_private.t_habitat(p_species text,p_habitat text) returns boolean language sql immutable set search_path='' as $$
 select p_habitat is null or case p_species when 'emberling' then p_habitat in ('origin_meadow','origin_warm_rocks') when 'sprout' then p_habitat in ('origin_meadow','origin_pondbank') when 'magma' then p_habitat='origin_warm_rocks' when 'amberhorn' then p_habitat in ('origin_meadow','origin_warm_rocks') else false end
$$;
create function dravio_private.child_genes(a jsonb,b jsonb) returns jsonb language plpgsql volatile set search_path='' as $$
declare k text; dom text; x text; y text; result jsonb:='{}';
begin
 for k,dom in select * from (values ('pigment','R'),('pattern','P'),('eye','B')) v(k,dom) loop
   x:=a->k->>floor(random()*2)::int; y:=b->k->>floor(random()*2)::int;
   if x is null or y is null then raise exception 'invalid parental genotype'; end if;
   result:=result||jsonb_build_object(k,case when y=dom and x<>dom then jsonb_build_array(y,x) else jsonb_build_array(x,y) end);
 end loop;
 return result;
end $$;
create table dravio_private.online_breed_egg(
 id uuid primary key default gen_random_uuid(),
 user_id uuid not null references auth.users(id) on delete cascade,
 request_id uuid not null,
 wallet_revision bigint not null,
 parent_a uuid not null,
 parent_b uuid not null,
 grandparent_ids uuid[] not null,
 lineage_generation integer not null,
 species_id text not null check(species_id in ('emberling','sprout','magma','amberhorn')),
 genotype jsonb not null,
 started_at timestamptz not null,
 ready_at timestamptz not null,
 claimed_at timestamptz,
 claim_request uuid,
 claim_habitat text,
 unique(user_id,request_id),
 check(parent_a<>parent_b),
 check(ready_at>=started_at),
 check((claimed_at is null)=(claim_request is null))
);
create unique index online_breed_one_pending on dravio_private.online_breed_egg(user_id) where claimed_at is null;
alter table dravio_private.online_breed_egg enable row level security;
revoke all on dravio_private.online_breed_egg from public,anon,authenticated;
create function dravio_private.breed_start(p_generation bigint,p_a uuid,p_b uuid,p_expected bigint,p_request uuid) returns jsonb
language plpgsql security definer set search_path='' as $$
declare uid uuid:=auth.uid(); a dravio_private.online_dragon%rowtype; b dravio_private.online_dragon%rowtype;
 w dravio_private.idle_wallet%rowtype; e dravio_private.online_breed_egg%rowtype; ac record; bc record;
 t timestamptz; fee bigint; candidates text[]; chosen text; chosen_rank integer; mask integer; maxrank integer; common text[]; rare text[]; epic text[]; total integer; roll integer;
begin
 if not dravio_private.cloud_session_guard(p_generation) then return jsonb_build_object('status','session_conflict'); end if;
 if p_a is null or p_b is null or p_a=p_b or p_request is null or p_expected is null or p_expected<0 or p_expected>=9007199254740991 then return jsonb_build_object('status','invalid'); end if;
 select * into e from dravio_private.online_breed_egg where user_id=uid and request_id=p_request;
 if found then return jsonb_build_object('status',case when e.wallet_revision=p_expected and e.parent_a=p_a and e.parent_b=p_b then 'started' else 'conflict' end); end if;
 if exists(select 1 from dravio_private.online_breed_egg where user_id=uid and claimed_at is null) then return jsonb_build_object('status','busy'); end if;
 select * into a from dravio_private.online_dragon where user_id=uid and id=p_a;
 select * into b from dravio_private.online_dragon where user_id=uid and id=p_b;
 if a.id is null or b.id is null then return jsonb_build_object('status','not_found'); end if;
 select * into ac from dravio_private.t_catalog(a.species_id);
 select * into bc from dravio_private.t_catalog(b.species_id);
 if ac.rank is null or bc.rank is null then return jsonb_build_object('status','unsupported'); end if;
 t:=clock_timestamp();
 if a.xp_sec+greatest(0,floor(extract(epoch from t-a.hatched_at)))<dravio_private.growth_limit(a.species_id) or b.xp_sec+greatest(0,floor(extract(epoch from t-b.hatched_at)))<dravio_private.growth_limit(b.species_id) then return jsonb_build_object('status','not_adult'); end if;
 if a.breed_ready_at>t or b.breed_ready_at>t then return jsonb_build_object('status','cooldown'); end if;
 if a.id=any(b.parent_ids||b.grandparent_ids) or b.id=any(a.parent_ids||a.grandparent_ids) or a.parent_ids&&b.parent_ids or a.grandparent_ids&&b.grandparent_ids then return jsonb_build_object('status','related'); end if;
 select * into w from dravio_private.idle_wallet where user_id=uid for update;
 if not found or w.revision<>p_expected or w.last_request=p_request or a.revision>=9007199254740991 or b.revision>=9007199254740991 then return jsonb_build_object('status','conflict'); end if;
 maxrank:=greatest(ac.rank,bc.rank); mask:=ac.element_mask|bc.element_mask;
 fee:=case maxrank when 0 then 80000000 when 1 then 350000000 else 1500000000 end;
 if w.gold_micro<fee then return jsonb_build_object('status','insufficient'); end if;
 common:=array(select s from unnest(array['emberling','sprout']) s cross join lateral dravio_private.t_catalog(s) c where (c.element_mask&mask)=c.element_mask order by s);
 rare:=case when mask=3 then array['magma'] else '{}'::text[] end;
 epic:=case when mask=3 and maxrank>=1 then array['amberhorn'] else '{}'::text[] end;
 total:=case when cardinality(common)>0 then 60 else 0 end+case when cardinality(rare)>0 then 30 else 0 end+case when cardinality(epic)>0 then 9 else 0 end;
 roll:=floor(random()*total)::integer;
 if cardinality(common)>0 and roll<60 then candidates:=common; chosen_rank:=0;
 elsif cardinality(rare)>0 and roll<(case when cardinality(common)>0 then 60 else 0 end)+30 then candidates:=rare; chosen_rank:=1;
 else candidates:=epic; chosen_rank:=2; end if;
 chosen:=candidates[1+floor(random()*cardinality(candidates))::int];
 update dravio_private.idle_wallet set gold_micro=gold_micro-fee,revision=revision+1,last_request=null,last_result=null where user_id=uid;
 update dravio_private.online_dragon set breed_ready_at=t+interval '10 minutes',revision=revision+1,last_request=null,last_care_request=null,last_care_action=null,last_place_request=null where user_id=uid and id in (p_a,p_b);
 insert into dravio_private.online_breed_egg(user_id,request_id,wallet_revision,parent_a,parent_b,grandparent_ids,lineage_generation,species_id,genotype,started_at,ready_at)
 values(uid,p_request,p_expected,p_a,p_b,array(select distinct unnest(a.parent_ids||b.parent_ids)),greatest(a.lineage_generation,b.lineage_generation)+1,chosen,dravio_private.child_genes(a.genotype,b.genotype),t,t+make_interval(secs=>case chosen_rank when 0 then 300 when 1 then 900 else 3600 end));
 return jsonb_build_object('status','started');
end $$;
create function dravio_private.breed_claim(p_generation bigint,p_egg uuid,p_request uuid,p_habitat text) returns jsonb
language plpgsql security definer set search_path='' as $$
declare uid uuid:=auth.uid(); e dravio_private.online_breed_egg%rowtype; o dravio_private.online_origin%rowtype; t timestamptz;
begin
 if not dravio_private.cloud_session_guard(p_generation) then return jsonb_build_object('status','session_conflict'); end if;
 if p_egg is null or p_request is null or (p_habitat is not null and p_habitat not in ('origin_meadow','origin_warm_rocks','origin_pondbank')) then return jsonb_build_object('status','invalid'); end if;
 select * into e from dravio_private.online_breed_egg where user_id=uid and id=p_egg for update;
 if not found then return jsonb_build_object('status','not_found'); end if;
 if e.claimed_at is not null then return jsonb_build_object('status',case when e.claim_request=p_request and e.claim_habitat is not distinct from p_habitat then 'hatched' else 'used' end); end if;
 t:=clock_timestamp(); if t<e.ready_at then return jsonb_build_object('status','early'); end if;
 if not dravio_private.t_habitat(e.species_id,p_habitat) then return jsonb_build_object('status','unsuitable'); end if;
 select * into o from dravio_private.online_origin where user_id=uid;
 if (p_habitat='origin_warm_rocks' and not coalesce(o.warm_unlocked,false)) or (p_habitat='origin_pondbank' and not coalesce(o.pond_unlocked,false)) then return jsonb_build_object('status','locked'); end if;
 if p_habitat is not null and (select count(*) from dravio_private.online_dragon where user_id=uid and habitat_id is not null)>=5 then return jsonb_build_object('status','full'); end if;
 insert into dravio_private.online_dragon(id,user_id,starter,species_id,mutation,hatched_at,habitat_id,producing,genotype,parent_ids,grandparent_ids,lineage_generation)
 values(e.id,uid,false,e.species_id,'normal',t,p_habitat,false,e.genotype,array[e.parent_a,e.parent_b],e.grandparent_ids,e.lineage_generation);
 update dravio_private.online_breed_egg set claimed_at=t,claim_request=p_request,claim_habitat=p_habitat where id=e.id;
 return jsonb_build_object('status','hatched');
end $$;
-- Extend pilot placement and care to all four land breeding species.
do $$
declare def text; prev text;
begin
 def:=pg_get_functiondef('dravio_private.dragon_place(bigint,uuid,bigint,uuid,text,boolean)'::regprocedure); prev:=def;
 def:=replace(def,'d.species_id not in (''emberling'',''sprout'')','d.species_id not in (''emberling'',''sprout'',''magma'',''amberhorn'')'); if def=prev then raise exception 'placement marker'; end if; prev:=def;
 def:=replace(def,'(d.species_id=''emberling'' and p_habitat=''origin_pondbank'') or (d.species_id=''sprout'' and p_habitat=''origin_warm_rocks'')','not dravio_private.t_habitat(d.species_id,p_habitat)'); if def=prev then raise exception 'habitat marker'; end if; prev:=def;
 def:=replace(def,'(case when d.species_id=''emberling'' then 25000 else 27000 end)','(select rate from dravio_private.t_catalog(d.species_id))'); if def=prev then raise exception 'rate marker'; end if; execute def;
 def:=pg_get_functiondef('dravio_private.dragon_care(bigint,uuid,bigint,uuid,text)'::regprocedure); prev:=def;
 def:=replace(def,'d.species_id not in (''emberling'',''sprout'')','d.species_id not in (''emberling'',''sprout'',''magma'',''amberhorn'')'); if def=prev then raise exception 'care marker'; end if; execute def;
end $$;
create function dravio_private.world_open_v5(p_generation bigint) returns jsonb language plpgsql security definer set search_path='' as $$
declare w jsonb; ds jsonb; e dravio_private.online_breed_egg%rowtype; egg jsonb; t timestamptz;
begin
 w:=dravio_private.world_open_v4(p_generation); if w->>'status' is distinct from 'ready' then return w; end if;
 t:=clock_timestamp();
 select coalesce(jsonb_agg(j.value||jsonb_build_object('genotype',d.genotype,'parent_ids',d.parent_ids,'grandparent_ids',d.grandparent_ids,'lineage_generation',d.lineage_generation,'breed_wait_ms',greatest(0,coalesce(ceil(extract(epoch from d.breed_ready_at-t)*1000),0))) order by d.id),'[]'::jsonb)
 into ds from jsonb_array_elements(w->'dragons') j join dravio_private.online_dragon d on d.id=(j.value->>'id')::uuid and d.user_id=auth.uid();
 select * into e from dravio_private.online_breed_egg where user_id=auth.uid() and claimed_at is null;
 if found then egg:=jsonb_build_object('id',e.id,'species_id',e.species_id,'wait_ms',greatest(0,ceil(extract(epoch from e.ready_at-t)*1000))); end if;
 return w||jsonb_build_object('dragons',ds,'breed_egg',egg);
end $$;
revoke all on function dravio_private.founder_genes(uuid),dravio_private.dragon_default_genes(),dravio_private.t_catalog(text),dravio_private.t_habitat(text,text),dravio_private.child_genes(jsonb,jsonb),dravio_private.breed_start(bigint,uuid,uuid,bigint,uuid),dravio_private.breed_claim(bigint,uuid,uuid,text),dravio_private.world_open_v5(bigint) from public,anon,authenticated;
grant execute on function dravio_private.breed_start(bigint,uuid,uuid,bigint,uuid),dravio_private.breed_claim(bigint,uuid,uuid,text),dravio_private.world_open_v5(bigint) to authenticated;
create function public.dravio_breed_start(p_generation bigint,p_a uuid,p_b uuid,p_expected bigint,p_request uuid) returns jsonb language sql set search_path='' as $$select dravio_private.breed_start(p_generation,p_a,p_b,p_expected,p_request)$$;
create function public.dravio_breed_claim(p_generation bigint,p_egg uuid,p_request uuid,p_habitat text) returns jsonb language sql set search_path='' as $$select dravio_private.breed_claim(p_generation,p_egg,p_request,p_habitat)$$;
create function public.dravio_world_open_v5(p_generation bigint) returns jsonb language sql set search_path='' as $$select dravio_private.world_open_v5(p_generation)$$;
revoke all on function public.dravio_breed_start(bigint,uuid,uuid,bigint,uuid),public.dravio_breed_claim(bigint,uuid,uuid,text),public.dravio_world_open_v5(bigint) from public,anon,authenticated;
grant execute on function public.dravio_breed_start(bigint,uuid,uuid,bigint,uuid),public.dravio_breed_claim(bigint,uuid,uuid,text),public.dravio_world_open_v5(bigint) to authenticated;
