-- Disposable VS1 after 014 only. The existing egg, registry, claim, ledger,
-- preview and revision stores remain authoritative. No public grants.
begin;
create table game.local_hatchery_rules(
 singleton boolean primary key check(singleton),rules jsonb not null check(jsonb_typeof(rules)='object')
);
alter table game.local_reward_eggs add unique(uid,id);
-- A pending job IS its ownership reservation. Do not reserve an active slot.
create table game.local_hatch_jobs(
 uid uuid not null,job_id uuid primary key default gen_random_uuid(),egg_id uuid not null unique,
 slot_id text not null check(slot_id='nest-1'),config bigint not null check(config>0),
 started_at timestamptz not null check(isfinite(started_at)),
 ready_at timestamptz not null check(isfinite(ready_at) and ready_at>started_at),
 start_request_id uuid not null,claim_request_id uuid,
 unique(uid,job_id,claim_request_id),unique(uid,start_request_id),unique(uid,claim_request_id),
 foreign key(uid,egg_id) references game.local_reward_eggs(uid,id),
 foreign key(uid,start_request_id) references game.request_registry(uid,request_id),
 foreign key(uid,claim_request_id) references game.request_registry(uid,request_id)
);
create unique index local_hatch_reservation on game.local_hatch_jobs(uid,slot_id) where claim_request_id is null;

-- The starter remains a singleton with its own proven tutorial history.
-- Earned hatchlings instead have an immutable origin and ordered feed log.
create table game.local_hatched_dragons(
 uid uuid not null,dragon_id uuid primary key default gen_random_uuid(),job_id uuid not null unique,
 claim_request_id uuid not null,born_at timestamptz not null check(isfinite(born_at)),
 roster_mode text not null check(roster_mode in ('active','preserved')),
 species_id text not null,genome jsonb not null,rarity text not null,parent_ids uuid[] not null,
 innate_skill_id text not null,unique(uid,dragon_id),
 foreign key(uid,job_id,claim_request_id) references game.local_hatch_jobs(uid,job_id,claim_request_id)
);
create table game.local_hatched_feeds(
 uid uuid not null,dragon_id uuid not null,request_id uuid not null,
 ordinal bigint not null check(ordinal>0),fed_at timestamptz not null check(isfinite(fed_at)),
 food_qty bigint not null check(food_qty>0),xp_total bigint not null check(xp_total>=food_qty),
 hunger_units bigint not null check(hunger_units>=0),
 primary key(uid,request_id),unique(dragon_id,ordinal),
 foreign key(uid,dragon_id) references game.local_hatched_dragons(uid,dragon_id),
 foreign key(uid,request_id) references game.request_registry(uid,request_id)
);
alter table game.local_hatchery_rules enable row level security;
alter table game.local_hatch_jobs enable row level security;
alter table game.local_hatched_dragons enable row level security;
alter table game.local_hatched_feeds enable row level security;
create trigger hatched_origin_immutable before update or delete on game.local_hatched_dragons
 for each row execute function game.deny_asset_history_edit();
create trigger hatched_feeds_immutable before update or delete on game.local_hatched_feeds
 for each row execute function game.deny_asset_history_edit();

create function game.hatchery_rules() returns jsonb language plpgsql stable security invoker set search_path=pg_catalog as $$
declare r jsonb;
begin
 select rules into strict r from game.local_hatchery_rules where singleton;
 return r;
end;
$$;

-- A job cannot be reassigned to a different egg or completed without its
-- matching origin, claim key and sealed receipt in the same transaction.
create function game.check_hatch_job() returns trigger
language plpgsql security invoker set search_path=pg_catalog as $$
declare e game.local_reward_eggs%rowtype;species jsonb;
begin
 if tg_op='UPDATE' and (old.claim_request_id is not null or
    (new.uid,new.job_id,new.egg_id,new.start_request_id,new.config,new.slot_id)
    is distinct from (old.uid,old.job_id,old.egg_id,old.start_request_id,old.config,old.slot_id)) then
  raise exception 'Cannot reassign a hatch job' using errcode='23514';
 end if;
 select * into strict e from game.local_reward_eggs where id=new.egg_id and uid=new.uid;
 species:=game.hatchery_rules()->'species'->e.species_id;
 if e.stored or e.config<>new.config or species is null or
    extract(epoch from new.ready_at-new.started_at)<>(species->>'hatch_seconds')::int
    or (tg_op='INSERT' and not exists(select 1 from game.request_registry q where q.uid=new.uid
      and q.request_id=new.start_request_id and q.endpoint='egg.hatch_start' and q.state='committed'
      and q.receipt->'result'=jsonb_build_object('job',jsonb_build_object('job_id',new.job_id,
       'ready_at',game.wire_time(new.ready_at),'config_version',new.config),'reserved_owned_slot',true))) then
  raise exception 'Unproven hatch reservation' using errcode='23514';
 end if;
 if new.claim_request_id is not null and not exists(
  select 1 from game.local_hatched_dragons d join game.request_registry q
   on q.uid=d.uid and q.request_id=d.claim_request_id
   join game.reward_claims c on c.uid=q.uid and c.request_id=q.request_id
  where d.uid=new.uid and d.job_id=new.job_id and d.claim_request_id=new.claim_request_id
   and d.born_at>=new.ready_at and d.species_id=e.species_id and d.genome=e.genome and d.rarity=e.rarity
   and d.parent_ids=e.parent_ids and d.innate_skill_id=species->>'innate_skill_id'
   and c.claim_key='hatch:'||new.job_id and q.endpoint='egg.hatch_claim' and q.state='committed'
   and q.receipt->'result'->>'dragon_id'=d.dragon_id::text
   and q.receipt->'result'->>'species_id'=d.species_id and q.receipt->'result'->>'destination'=d.roster_mode
 ) then raise exception 'Unproven hatch claim' using errcode='23514';end if;
 return null;
end;
$$;
create constraint trigger hatch_job_committed after insert or update on game.local_hatch_jobs
 deferrable initially deferred for each row execute function game.check_hatch_job();
create trigger hatch_history_no_delete before delete on game.local_hatch_jobs
 for each row execute function game.deny_asset_history_edit();

create function game.hatch_counts(p_uid uuid) returns jsonb
language sql stable security invoker set search_path=pg_catalog as $$
 select game.hatchery_rules()->'caps'->(b->>'level') || jsonb_build_object(
  'active',n.founders+d.active,'owned',n.founders+d.owned,
  'pending_hatch',(select count(*) from game.local_hatch_jobs where uid=p_uid and claim_request_id is null))
 from game.local_tutorial t cross join lateral jsonb_array_elements(t.starter_buildings) b
 cross join (select count(*) as founders from game.local_starter_dragons where uid=p_uid) n
 cross join (select count(*) as owned,count(*) filter(where roster_mode='active') as active
             from game.local_hatched_dragons where uid=p_uid) d
 where t.uid=p_uid and b->>'def_id'='BLD_001'
$$;

-- Active, idle, well fed, neutral biology and the same proven time/XP
-- envelope as 014. Time starts at the explicit claim, not while an egg
-- awaits collection. Reads derive age and hunger without rounding the clock.
create function game.hatched_state(d game.local_hatched_dragons,p_at timestamptz)
returns jsonb language plpgsql stable security invoker set search_path=pg_catalog as $$
declare r jsonb:=game.local_care_rules();species jsonb:=game.hatchery_rules()->'species'->d.species_id;
 f game.local_hatched_feeds%rowtype; elapsed numeric; units bigint; xp bigint; age text; lv integer;
begin
 elapsed:=extract(epoch from p_at-d.born_at);
 select * into f from game.local_hatched_feeds where dragon_id=d.dragon_id order by ordinal desc limit 1;
 if d.roster_mode<>'active' or species is null or elapsed is null or elapsed<0 or p_at<f.fed_at
   or elapsed>(game.founder_rules()->>'local_idle_limit_seconds')::integer then
  raise exception 'Hatchling outside idle history' using errcode='23514';
 end if;
 units:=coalesce(f.hunger_units,(r->>'max_units')::bigint)
    -(extract(epoch from p_at-coalesce(f.fed_at,d.born_at))*1000000)::bigint*(r->>'idle_loss_units_per_microsecond')::bigint;
 -- Feed checkpoints include all grants through that receipt. Derive the
 -- current total from disjoint sources so a later battle cannot be counted
 -- twice. In VS1 the battle helper is the existing zero-valued stub.
 select coalesce(sum(food_qty),0)::bigint+game.local_battle_xp_before(d.uid,d.dragon_id,null)
  into xp from game.local_hatched_feeds where dragon_id=d.dragon_id;
 if units<75000*(r->>'units_per_milli')::bigint or xp>=(r->>'unsupported_at_xp')::bigint then
  raise exception 'Hatchling outside proven care limits' using errcode='23514';
 end if;
 age:=case when elapsed>=(species->>'adult_seconds')::int then 'adult'
           when elapsed>=(species->>'juvenile_seconds')::int then 'juvenile' else 'baby' end;
 select max((v->>'level')::int) into lv from jsonb_array_elements(r->'levels') v where (v->>'cumulative_xp')::bigint<=xp;
 return jsonb_build_object('hunger_units',units,'satiety_milli',ceil(units::numeric/(r->>'units_per_milli')::bigint)::int,
   'age',age,'level',lv,'xp_total',xp,'ordinal',coalesce(f.ordinal,0));
end;
$$;

create function game.hatched_active(p_uid uuid,p_at timestamptz)
returns jsonb language sql stable security invoker set search_path=pg_catalog as $$
 with active as materialized (
  select d.dragon_id,d.species_id,d.born_at,game.hatched_state(d,p_at) s
  from game.local_hatched_dragons d where uid=p_uid and roster_mode='active'
 )
 select coalesce(jsonb_agg(jsonb_build_object('dragon_id',dragon_id,'species_id',species_id,
  'level',s->'level','age',s->'age','satiety_milli',s->'satiety_milli',
  'energy_milli',game.founder_rules()->'initial_energy_milli','health_milli',game.founder_rules()->'initial_health_milli',
  'activity','idle','equipped_skill_ids','[]'::jsonb) order by born_at,dragon_id),'[]')
 from active
$$;

-- VS2 reads only committed active hatchlings. The private origin, claim
-- and matching receipt are required even if an ID exists in the roster.
create function game.hatched_battle_state(p_uid uuid,p_dragon uuid,p_at timestamptz)
returns jsonb language plpgsql stable security invoker set search_path=pg_catalog as $$
declare d game.local_hatched_dragons%rowtype;state jsonb;
begin
 select h.* into strict d from game.local_hatched_dragons h
  join game.local_hatch_jobs j using(uid,job_id,claim_request_id)
  join game.reward_claims c on c.uid=h.uid and c.request_id=h.claim_request_id and c.claim_key='hatch:'||h.job_id
  join game.request_registry q on q.uid=h.uid and q.request_id=h.claim_request_id
 where h.uid=p_uid and h.dragon_id=p_dragon and h.roster_mode='active' and h.born_at>=j.ready_at
   and q.state='committed' and q.endpoint='egg.hatch_claim' and q.receipt->'result'->>'destination'='active'
   and q.receipt->'result'->>'dragon_id'=h.dragon_id::text and q.receipt->'result'->>'species_id'=h.species_id;
 state:=game.hatched_state(d,p_at);
 if state->>'age' not in ('juvenile','adult') then raise exception 'Ineligible hatchling' using errcode='23514';end if;
 return state||jsonb_build_object('species_id',d.species_id);
end;
$$;

create function game.hatch_pending(p_uid uuid,p_at timestamptz)
returns jsonb language sql stable security invoker set search_path=pg_catalog as $$
 select coalesce(jsonb_agg(jsonb_build_object('job_id',job_id,'target_id',egg_id,'kind','hatch',
   'state',case when ready_at<=p_at then 'ready' else 'started' end,'end_at',game.wire_time(ready_at)) order by job_id),'[]')
 from game.local_hatch_jobs where uid=p_uid and claim_request_id is null
$$;

alter function game.early_tutorial_snapshot(uuid,timestamptz) rename to pre_reward_snapshot;
create function game.early_tutorial_snapshot(p_uid uuid,p_at timestamptz) returns jsonb
language plpgsql security invoker set search_path=pg_catalog as $$
declare snap jsonb:=game.pre_reward_snapshot(p_uid,p_at); totals jsonb;
begin
 if not exists(select 1 from game.local_hatch_jobs where uid=p_uid) then return snap;end if;
 totals:=game.hatch_counts(p_uid);
 return snap||jsonb_build_object('owned_count',totals->'owned',
  'preserved_count',(totals->>'owned')::int-(totals->>'active')::int,
  'active_dragons',(snap->'active_dragons')||game.hatched_active(p_uid,p_at),
  'jobs',(snap->'jobs')||game.hatch_pending(p_uid,p_at));
end;
$$;

-- Extend lifetime credit beyond the singleton founder. This is also called
-- when claiming the previous quest after hatching (retroactive progression).
create function game.hatch_lifetime_rights(p_uid uuid) returns void
language plpgsql security invoker set search_path=pg_catalog as $$
declare total int; r jsonb; task jsonb;
begin
 select count(*) into total from game.local_hatched_dragons where uid=p_uid;
 if total=0 then return;end if;
 r:=game.farm_rules()->'p1';
 total:=total+(select count(*) from game.local_starter_dragons where uid=p_uid);
 for task in select value from jsonb_each(r->'quests')
  where value->>'progress_event_id'='hatch_eggs' and value->'unlock_requirements'='{"tutorial_done":true,"feature":"P1"}'::jsonb
 loop
  if total>=(task->>'threshold')::int and (task->>'previous_milestone_id' is null or exists(
    select 1 from game.local_reward_rights where uid=p_uid and period_id='lifetime'
      and source_id=task->>'previous_milestone_id' and claimed)) then
   perform game.p1_record_task(p_uid,'lifetime',null,task,r);
  end if;
 end loop;
end;
$$;

-- Include egg tombstones alongside existing job tombstones. Otherwise
-- reconnecting via delta would resurrect an already incubating egg.
create or replace function game.local_farm_journal(p_uid uuid,p_config bigint,p_at timestamptz) returns void
language plpgsql security invoker set search_path=pg_catalog as $$
declare rev bigint; snap jsonb; change jsonb;
begin
 perform game.lock_active_account(p_uid);
 update game.accounts set revision=revision+1 where uid=p_uid returning revision into rev;
 perform game.p1_lifetime_rights(p_uid);
 perform game.hatch_lifetime_rights(p_uid);
 snap:=game.early_tutorial_snapshot(p_uid,p_at);
 change:=(snap-'buildings'-'active_dragons'-'eggs'-'jobs'-'quests')||jsonb_build_object(
  'buildings_upsert',snap->'buildings','buildings_removed','[]'::jsonb,
  'dragons_upsert',snap->'active_dragons','dragons_removed','[]'::jsonb,
  'eggs_upsert',snap->'eggs','eggs_removed',
  (select coalesce(jsonb_agg(old_egg->'egg_id'),'[]'::jsonb) from game.read_projections p,
   lateral jsonb_array_elements(p.snapshot->'eggs') old_egg where p.uid=p_uid and not exists
   (select 1 from jsonb_array_elements(snap->'eggs') e where e->>'egg_id'=old_egg->>'egg_id')),
  'jobs_upsert',snap->'jobs','jobs_removed',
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

-- Read catch-up journals growth and ready transitions, without auto-claim.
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
 select * into strict p from game.read_projections where uid=p_uid;
 if farm_changed or buildings_changed or game.p1_quests(p_uid,at_time) is distinct from p.snapshot->'quests'
   or (s.completed=11 and (
    game.hatched_active(p_uid,at_time) is distinct from (p.snapshot->'active_dragons')-0
    or game.hatch_pending(p_uid,at_time) is distinct from (select coalesce(jsonb_agg(j),'[]')
      from jsonb_array_elements(p.snapshot->'jobs') j where j->>'kind'='hatch')
   )) then
   perform game.local_farm_journal(p_uid,p_config,at_time);
 else
   perform game.publish_projection(p_uid,p_config,game.early_tutorial_snapshot(p_uid,at_time),null);
 end if;
end;
$$;

-- Execute under the locked account. Preview records only an opaque quote,
-- scoped to one UID, epoch, config, revision, eligible slot and egg.
create function game.hatch_reward(p_uid uuid,p_epoch bigint,p_request uuid,ep text,p_config bigint,
 p_payload jsonb,p_at timestamptz,p_rev bigint) returns jsonb
language plpgsql security invoker set search_path=pg_catalog as $$
declare r jsonb:=game.hatchery_rules(); counts jsonb:=game.hatch_counts(p_uid);
 e game.local_reward_eggs%rowtype; j game.local_hatch_jobs%rowtype; d game.local_hatched_dragons%rowtype;
 ticket game.local_previews%rowtype; species jsonb; requirements jsonb:='[]'::jsonb; slots jsonb:='["nest-1"]'::jsonb;
 destination text; quote_body jsonb;
begin
 if counts is null or not exists(select 1 from game.local_tutorial t,
    lateral jsonb_array_elements(t.starter_buildings) b where t.uid=p_uid and b->>'def_id'=r->>'nest'
      and (b->>'level')::int>0) then
  raise exception 'FEATURE_LOCKED' using errcode='P1001';
 end if;
 if ep='egg.hatch_claim' then
  select * into j from game.local_hatch_jobs where uid=p_uid and job_id::text=p_payload->>'job_id' for update;
  if not found then raise exception 'NOT_OWNED' using errcode='P1001';end if;
  if j.claim_request_id is not null then raise exception 'ALREADY_CLAIMED' using errcode='P1001';end if;
  if j.ready_at>p_at then raise exception 'NOT_READY' using errcode='P1001';end if;
  select * into strict e from game.local_reward_eggs where uid=p_uid and id=j.egg_id and not stored;
 else
  select * into e from game.local_reward_eggs where uid=p_uid and id::text=p_payload->>'egg_id' and stored;
  if not found then raise exception 'NOT_OWNED' using errcode='P1001';end if;
 end if;
 species:=r->'species'->e.species_id;
 if e.config<>p_config or species is null or e.genome<>species->'genome' or e.rarity<>species->>'rarity'
    or cardinality(e.parent_ids)<>0 or e.source_key<>species->>'source_key'
    or not exists(select 1 from game.reward_claims c join game.request_registry q using(uid,request_id)
        where c.uid=p_uid and c.claim_key=e.source_key and q.state='committed' and q.config_version=p_config::text) then
  raise exception 'FEATURE_LOCKED' using errcode='P1001';
 end if;

 if ep='egg.hatch_claim' then
  -- Capacity at collection decides placement, never invalidates a reservation.
  if j.config<>p_config or not exists(select 1 from game.request_registry where uid=p_uid
    and request_id=j.start_request_id and state='committed' and endpoint='egg.hatch_start'
    and receipt->'result'->'job'->>'job_id'=j.job_id::text and receipt->'result'->>'reserved_owned_slot'='true') then
   raise exception 'Invalid hatch reservation' using errcode='23514';
  end if;
  if not game.claim_once(p_uid,p_request,'hatch:'||j.job_id) then
   raise exception 'ALREADY_CLAIMED' using errcode='P1001';
  end if;
  perform game.settle_builds(p_uid,p_at);
  perform game.settle_local_farm_idle(p_uid,p_at);
  counts:=game.hatch_counts(p_uid);
  destination:=case when (counts->>'active')::int<(counts->>'active_cap')::int then 'active' else 'preserved' end;
  update game.local_hatch_jobs set claim_request_id=p_request where uid=p_uid and job_id=j.job_id;
  insert into game.local_hatched_dragons(uid,job_id,claim_request_id,born_at,roster_mode,species_id,genome,rarity,parent_ids,innate_skill_id)
   values(p_uid,j.job_id,p_request,p_at,destination,e.species_id,e.genome,e.rarity,e.parent_ids,species->>'innate_skill_id')
   returning * into d;
  return jsonb_build_object('dragon_id',d.dragon_id,'species_id',d.species_id,
    'destination',destination,'counts',game.hatch_counts(p_uid));
 end if;

 if (counts->>'pending_hatch')::int>0 then
  requirements:=requirements||'["HATCH_SLOT_FULL"]'::jsonb;slots:='[]'::jsonb;
 end if;
 if (counts->>'owned')::int+(counts->>'pending_hatch')::int>=(counts->>'owned_cap')::int then
  requirements:=requirements||'["DRAGON_CAP_FULL"]'::jsonb;
 end if;
 quote_body:=jsonb_build_object('egg_id',e.id,'slot_id',slots->0,'species_id',e.species_id,
   'duration_seconds',species->'hatch_seconds','counts',counts);
 if ep='egg.hatch_preview' then
  delete from game.local_previews where uid=p_uid and (expires<=p_at or revision<>p_rev or session_epoch<>p_epoch);
  insert into game.local_previews(uid,session_epoch,action,payload,revision,config,expires)
   values(p_uid,p_epoch,'egg.hatch_start',quote_body,p_rev,p_config,p_at+interval '120 seconds') returning * into ticket;
  return jsonb_build_object('preview_id',ticket.id,'expires_at',game.wire_time(ticket.expires),
   'eligible',requirements='[]'::jsonb,'cost','{"resources":[],"items":[]}'::jsonb,'requirements',requirements,
   'duration_seconds',species->'hatch_seconds','counts',counts,'slot_ids',slots);
 end if;
 if requirements ? 'HATCH_SLOT_FULL' or (p_payload->>'slot_id') is distinct from slots->>0 then
  raise exception 'HATCH_SLOT_FULL' using errcode='P1001';
 end if;
 if requirements ? 'DRAGON_CAP_FULL' then raise exception 'DRAGON_CAP_FULL' using errcode='P1001';end if;
 delete from game.local_previews t where t.uid=p_uid and t.session_epoch=p_epoch and t.action=ep
  and t.id::text=p_payload->>'preview_id' and t.config=p_config and t.revision=p_rev
  and t.payload=quote_body and t.expires>clock_timestamp();
 if not found then raise exception 'PREVIEW_EXPIRED' using errcode='P1001';end if;
 perform game.settle_builds(p_uid,p_at);
 perform game.settle_local_farm_idle(p_uid,p_at);
 if game.hatch_counts(p_uid) is distinct from counts then raise exception 'PREVIEW_EXPIRED' using errcode='P1001';end if;
 insert into game.local_hatch_jobs(uid,egg_id,slot_id,config,started_at,ready_at,start_request_id)
  values(p_uid,e.id,p_payload->>'slot_id',p_config,p_at,p_at+make_interval(secs=>(species->>'hatch_seconds')::int),p_request)
  returning * into j;
 -- Keep the unique source, private genome and lineage. A consumed overflow
 -- attachment already has a claim key and cannot be moved into storage twice.
 update game.local_reward_eggs set stored=false where uid=p_uid and id=e.id;
 return jsonb_build_object('job',jsonb_build_object('job_id',j.job_id,'ready_at',game.wire_time(j.ready_at),
     'config_version',j.config),'reserved_owned_slot',true);
end;
$$;

-- A feed checkpoint is append-only, backed by the exact debit and receipt.
-- A later feed must never invalidate an earlier receipt.
create function game.check_hatched_feed() returns trigger
language plpgsql security invoker set search_path=pg_catalog as $$
declare r jsonb:=game.local_care_rules();d game.local_hatched_dragons%rowtype;
 prior game.local_hatched_feeds%rowtype; before_units bigint;after_units bigint;cost integer;
 species jsonb;age text;elapsed numeric;result jsonb;feed_revision bigint;earned bigint;
begin
 select * into strict d from game.local_hatched_dragons where uid=new.uid and dragon_id=new.dragon_id and roster_mode='active';
 if new.ordinal>1 then
  select * into strict prior from game.local_hatched_feeds where dragon_id=d.dragon_id and ordinal=new.ordinal-1;
 end if;
 species:=game.hatchery_rules()->'species'->d.species_id;
 elapsed:=extract(epoch from new.fed_at-d.born_at);
 age:=case when elapsed>=(species->>'adult_seconds')::int then 'adult'
   when elapsed>=(species->>'juvenile_seconds')::int then 'juvenile' else 'baby' end;
 cost:=(r->'food_per_hunger_point'->>age)::int;
 before_units:=coalesce(prior.hunger_units,(r->>'max_units')::bigint)
   -(extract(epoch from new.fed_at-coalesce(prior.fed_at,d.born_at))*1000000)::bigint*(r->>'idle_loss_units_per_microsecond')::bigint;
 after_units:=least((r->>'max_units')::numeric,before_units::numeric+new.food_qty::numeric*1000*(r->>'units_per_milli')::bigint/cost)::bigint;
 result:=jsonb_build_object('dragon_id',d.dragon_id,'consumed_food',new.food_qty,'xp_granted',new.food_qty,
  'satiety_before_milli',ceil(before_units::numeric/(r->>'units_per_milli')::bigint)::int,
  'satiety_after_milli',ceil(after_units::numeric/(r->>'units_per_milli')::bigint)::int);
 select q.sync_revision_before+1 into feed_revision from game.request_registry q
  where q.uid=new.uid and q.request_id=new.request_id and q.endpoint='dragon.feed' and q.state='committed'
   and q.receipt->'result'=result and q.receipt->'revision'=to_jsonb(q.sync_revision_before+1);
 -- Only earlier battle revisions contribute, even for events in the same millisecond.
 select coalesce(sum(food_qty),0)::bigint+game.local_battle_xp_before(new.uid,new.dragon_id,feed_revision)
  into earned from game.local_hatched_feeds where dragon_id=new.dragon_id and ordinal<=new.ordinal;
 if feed_revision is null or new.fed_at<coalesce(prior.fed_at,d.born_at)
  or elapsed>(game.founder_rules()->>'local_idle_limit_seconds')::int
  or new.xp_total<>earned or new.xp_total>=(r->>'unsupported_at_xp')::bigint
  or new.hunger_units<>after_units
  or (select count(*) from game.ledger_entries where uid=new.uid and request_id=new.request_id)<>1
  or not exists(select 1 from game.ledger_entries where uid=new.uid and request_id=new.request_id
   and resource='food' and delta=-new.food_qty and ref_type='dragon_feed' and ref_id=d.dragon_id::text) then
  raise exception 'Unproven hatchling feed' using errcode='23514';
 end if;
 return null;
end;
$$;
create constraint trigger hatched_feed_committed after insert on game.local_hatched_feeds
 deferrable initially deferred for each row execute function game.check_hatched_feed();

create function game.feed_hatched(p_uid uuid,p_request uuid,p_payload jsonb,p_at timestamptz)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare d game.local_hatched_dragons%rowtype;r jsonb:=game.local_care_rules();state jsonb;qty bigint;cost integer;
 after_units bigint;xp bigint;busy boolean;reservations regclass:=to_regclass('game.local_battle_reservations');
begin
 select * into strict d from game.local_hatched_dragons where uid=p_uid and dragon_id::text=p_payload->>'dragon_id';
 if d.roster_mode='preserved' then raise exception 'DRAGON_PRESERVED' using errcode='P1001';end if;
 if jsonb_typeof(p_payload->'food_qty') is distinct from 'number' or (p_payload->>'food_qty') !~ '^[1-9][0-9]*$'
   or (p_payload->>'food_qty')::numeric>9007199254740991
   or p_payload<>jsonb_build_object('dragon_id',d.dragon_id,'food_qty',p_payload->'food_qty') then
  raise exception 'INVALID_QUANTITY' using errcode='P1001';
 end if;
 qty:=(p_payload->>'food_qty')::bigint;
 state:=game.hatched_state(d,p_at);
 xp:=(state->>'xp_total')::bigint+qty;
 if xp>=(r->>'unsupported_at_xp')::bigint then raise exception 'FEATURE_LOCKED' using errcode='P1001';end if;
 if not exists(select 1 from game.balances where uid=p_uid and resource='food' and amount-reserved>=qty) then
  raise exception 'INSUFFICIENT_FOOD' using errcode='P1001';
 end if;
 if reservations is not null then
  execute format('select exists(select 1 from %s where uid=$1 and dragon_id=$2)',reservations) into busy using p_uid,d.dragon_id;
  if busy then raise exception 'DRAGON_BUSY' using errcode='P1001';end if;
 end if;
 perform game.settle_builds(p_uid,p_at);
 perform game.settle_local_farm_idle(p_uid,p_at);
 cost:=(r->'food_per_hunger_point'->>(state->>'age'))::int;
 after_units:=least((r->>'max_units')::numeric,
   (state->>'hunger_units')::numeric+qty::numeric*1000*(r->>'units_per_milli')::bigint/cost)::bigint;
 perform game.wallet_post(p_uid,p_request,'food',-qty,'dragon_feed',d.dragon_id::text);
 insert into game.local_hatched_feeds(uid,dragon_id,request_id,ordinal,fed_at,food_qty,xp_total,hunger_units)
  values(p_uid,d.dragon_id,p_request,(state->>'ordinal')::bigint+1,p_at,qty,xp,after_units);
 return jsonb_build_object('dragon_id',d.dragon_id,'consumed_food',qty,'xp_granted',qty,
  'satiety_before_milli',state->'satiety_milli','satiety_after_milli',ceil(after_units::numeric/(r->>'units_per_milli')::bigint)::int);
end;
$$;

alter function game.p1_action(uuid,uuid,bigint,uuid,text,text,bigint,bigint,jsonb) rename to pre_hatchery_action;
create function game.p1_action(p_uid uuid,sess uuid,epoch bigint,req uuid,ep text,hash text,p_config bigint,expected bigint,p jsonb)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype;at_time timestamptz; adm jsonb;rev bigint;ready boolean;result jsonb;err text;
begin
 if ep not in ('egg.hatch_preview','egg.hatch_start','egg.hatch_claim','dragon.feed') then
  return game.pre_hatchery_action(p_uid,sess,epoch,req,ep,hash,p_config,expected,p);
 end if;
 perform game.require_session(p_uid,sess,epoch);
 if ep='dragon.feed' and not exists(select 1 from game.local_hatched_dragons where uid=p_uid and dragon_id::text=p->>'dragon_id') then
  return game.run_local_manual_feed(p_uid,sess,epoch,req,ep,hash,p_config,expected,p);
 end if;
 at_time:=date_trunc('milliseconds',clock_timestamp());
 select * into strict s from game.local_tutorial where uid=p_uid;
 ready:=s.completed=11 and s.fixture_region_until>at_time and exists(select 1 from game.local_starter_dragons d
   where d.uid=p_uid and game.projection_ready(p_uid,p_config,d.evaluated_at) and
   extract(epoch from at_time-d.born_at)<=(game.founder_rules()->>'local_idle_limit_seconds')::int);
 if ep='egg.hatch_preview' then
  if s.config_version<>p_config then raise exception 'VERSION_MISMATCH' using errcode='P0001';end if;
  if not ready then return '{"status":"blocked"}'::jsonb;end if;
  select revision into strict rev from game.accounts where uid=p_uid;
 else
  adm:=game.admit_sync(p_uid,sess,epoch,req,ep,hash,p_config,expected,s.config_version,ready);
  if adm->>'status'='receipt' then return adm->'receipt';end if;
  if adm->>'status'<>'admitted' then return adm;end if;
  rev:=(adm->>'revision_before')::bigint;
 end if;
 begin
  if ep='dragon.feed' then result:=game.feed_hatched(p_uid,req,p,at_time);
  else result:=game.hatch_reward(p_uid,epoch,req,ep,p_config,p,at_time,rev);end if;
 exception when sqlstate 'P1001' then err:=sqlerrm;
 end;
 if ep='egg.hatch_preview' then
  result:=case when err is null then jsonb_build_object('status','ok','result',result)
   else jsonb_build_object('status','rejected','error_code',err,'error_params','{}'::jsonb) end;
  return result||jsonb_build_object('revision',rev,'server_time',game.wire_time(at_time));
 end if;
 if err is not null then return game.finish_sync(p_uid,sess,epoch,req,'rejected',null,err,'{}');end if;
 perform game.local_farm_journal(p_uid,p_config,at_time);
 return game.finish_sync(p_uid,sess,epoch,req,'committed',result,null,null);
end;
$$;
revoke all on all tables in schema game from public,anon,authenticated,service_role;
revoke all on all functions in schema game from public,anon,authenticated,service_role;
commit;
