-- Private disposable upgrade after exact 013. No new wire, timer, XP source,
-- auto-feed, activity, preserved or potential-cap policy.
create table game.local_care_rules(
 singleton boolean primary key check(singleton),rules jsonb not null check(jsonb_typeof(rules)='object')
);
create table game.local_manual_feeds(
 uid uuid not null references game.accounts,request_id uuid not null,
 dragon_id uuid not null references game.local_starter_dragons(dragon_id),
 history_version integer not null check(history_version=1),ordinal bigint not null check(ordinal>0),
 fed_at timestamptz not null check(isfinite(fed_at)),anchor_hash text not null check(anchor_hash ~ '^[0-9a-f]{64}$'),
 payload_hash text not null check(payload_hash ~ '^[0-9a-f]{64}$'),
 food_qty bigint not null check(food_qty>0),xp_before bigint not null check(xp_before>=0),
 hunger_before_units bigint not null check(hunger_before_units>=0),
 hunger_after_units bigint not null check(hunger_after_units>=hunger_before_units),
 primary key(uid,request_id),unique(uid,ordinal),
 foreign key(uid,request_id) references game.request_registry(uid,request_id)
);
alter table game.local_care_rules enable row level security;
alter table game.local_manual_feeds enable row level security;
create trigger manual_feeds_immutable before update or delete on game.local_manual_feeds
 for each row execute function game.deny_asset_history_edit();

alter table game.local_starter_dragons drop constraint local_first_feed_state,
 add constraint local_first_feed_state check(
  (level=1 and xp_total=0 and fed_at is null) or
  (level>=2 and xp_total>0 and fed_at is not null and fed_at>=born_at and fed_at<=evaluated_at));

create function game.local_care_rules() returns jsonb
language plpgsql stable security invoker set search_path=pg_catalog as $$
declare r jsonb;
begin
 select rules into strict r from game.local_care_rules where singleton;
 return r;
end;
$$;

-- VS1 has no combat rewards. The disposable VS2 stack replaces this function
-- with a read of committed results. A null revision includes the whole journal.
create function game.local_battle_xp_before(p_uid uuid,p_dragon uuid,p_revision bigint)
returns bigint language sql stable security invoker set search_path=pg_catalog as $$
 select 0::bigint
$$;

-- Reconstruct from committed hatch/tutorial provenance and the immutable
-- ordered committed feed journal. Clients cannot supply checkpoints, proof or
-- event timestamps. Deferred constraints see the final receipt and asset state.
create function game.local_manual_care_state(p_uid uuid,p_at timestamptz)
returns jsonb language plpgsql stable security invoker set search_path=pg_catalog as $$
declare
 d game.local_starter_dragons%rowtype;s game.local_tutorial%rowtype;
 e game.local_manual_feeds%rowtype;q game.request_registry%rowtype;
 r jsonb:=game.local_care_rules();f jsonb:=game.founder_rules();tutorial_request uuid;
 anchor text;cursor_at timestamptz;units bigint;before_units bigint;after_units bigint;
 xp bigint;feed_revision bigint;previous_revision bigint:=0;ordinal bigint:=0;cost integer;age text;next_level integer;expected_result jsonb;
begin
 select * into strict d from game.local_starter_dragons where uid=p_uid;
 select * into strict s from game.local_tutorial where uid=p_uid;
 if p_at is null or not isfinite(p_at) or p_at<d.fed_at or d.fed_at is null
  or p_at<d.born_at or extract(epoch from p_at-d.born_at)>(f->>'local_idle_limit_seconds')::integer
  or s.completed<10 or d.species_id is distinct from f->>'species_id'
  or d.born_at is distinct from s.hatch_end_at or d.hatch_job_id is distinct from s.starter_hatch_job_id
  or d.founder_private is distinct from f-'local_idle_limit_seconds'-'idle_loss_milli_per_hour'-'well_fed_baby_seconds'-'well_fed_juvenile_seconds'
  or d.energy_milli<>(f->>'initial_energy_milli')::integer or d.health_milli<>(f->>'initial_health_milli')::integer
  or not exists(select 1 from game.reward_claims c join game.request_registry h using(uid,request_id)
    where c.uid=p_uid and c.claim_key='tutorial:TUT_006' and c.request_id=d.grant_request_id
     and h.state='committed') then
   raise exception 'Unproven manual care history' using errcode='23514';
 end if;
 select c.request_id into strict tutorial_request from game.reward_claims c join game.request_registry t using(uid,request_id)
  where c.uid=p_uid and c.claim_key='tutorial:TUT_010' and t.endpoint='tutorial.feed' and t.state='committed'
   and t.receipt->'result'->>'dragon_id'=d.dragon_id::text
   and (t.receipt->'result'->>'consumed_food')::bigint=(game.farm_rules()->>'feed_food')::bigint;
 anchor:=encode(sha256(convert_to(jsonb_build_object('uid',d.uid,'dragon_id',d.dragon_id,
  'hatch_job_id',d.hatch_job_id,'born_at_us',(extract(epoch from d.born_at)*1000000)::bigint,
  'fed_at_us',(extract(epoch from d.fed_at)*1000000)::bigint,'species_id',d.species_id,
  'founder_private',d.founder_private,'hatch_request',d.grant_request_id,'tutorial_request',tutorial_request)::text,'UTF8')),'hex');
 cursor_at:=d.fed_at;units:=(r->>'max_units')::bigint;xp:=(game.farm_rules()->>'feed_total_xp')::bigint;
 for e in select j.* from game.local_manual_feeds j where j.uid=p_uid order by j.ordinal loop
  select * into strict q from game.request_registry where uid=p_uid and request_id=e.request_id;
  if jsonb_typeof(q.receipt->'result') is distinct from 'object'
   or jsonb_typeof(q.receipt->'revision') is distinct from 'number'
   or (q.receipt->>'revision') !~ '^[1-9][0-9]{0,15}$' then
   raise exception 'Manual care request provenance mismatch' using errcode='23514';
  end if;
  feed_revision:=(q.receipt->>'revision')::bigint;
  if feed_revision<=previous_revision or feed_revision is distinct from q.sync_revision_before+1 then
   raise exception 'Invalid manual feed revision' using errcode='23514';
  end if;
  previous_revision:=feed_revision;
  -- xp accumulates only feed XP. Compare against the battle prefix at this
  -- receipt, so later battles never invalidate an earlier feed checkpoint.
  ordinal:=ordinal+1;
  if e.ordinal<>ordinal or e.dragon_id<>d.dragon_id or e.history_version<>(r->>'history_version')::int
   or e.anchor_hash<>anchor or e.fed_at<cursor_at or e.fed_at>p_at or e.xp_before<>xp+game.local_battle_xp_before(p_uid,d.dragon_id,feed_revision)
   or e.xp_before::numeric+e.food_qty>=(r->>'unsupported_at_xp')::bigint or s.completed<>11 then
   raise exception 'Manual care journal mismatch' using errcode='23514';
  end if;
  before_units:=units-(extract(epoch from e.fed_at-cursor_at)*1000000)::bigint*(r->>'idle_loss_units_per_microsecond')::bigint;
  age:=case when game.local_founder_transition(d.born_at,e.fed_at,'adult') is not null then 'adult'
    when game.local_founder_transition(d.born_at,e.fed_at,'juvenile') is not null then 'juvenile' else 'baby' end;
  cost:=(r->'food_per_hunger_point'->>age)::integer;
  after_units:=least((r->>'max_units')::numeric,before_units::numeric+e.food_qty::numeric*1000*(r->>'units_per_milli')::bigint/cost)::bigint;
  if before_units<0 or e.hunger_before_units<>before_units or e.hunger_after_units<>after_units then
   raise exception 'Manual care hunger divergence' using errcode='23514';
  end if;
  expected_result:=jsonb_build_object('dragon_id',d.dragon_id,'consumed_food',e.food_qty,
   'satiety_before_milli',ceil(before_units::numeric/(r->>'units_per_milli')::bigint)::integer,
   'satiety_after_milli',ceil(after_units::numeric/(r->>'units_per_milli')::bigint)::integer,'xp_granted',e.food_qty);
  if q.endpoint<>'dragon.feed' or q.payload_hash<>e.payload_hash or q.config_version<>s.config_version::text
   or (q.state='committed' and q.receipt->>'status'='committed'
    and q.receipt->>'request_id'=e.request_id::text and q.receipt->'result'=expected_result) is not true
   or (select count(*) from game.ledger_entries where uid=p_uid and request_id=e.request_id)<>1
   or not exists(select 1 from game.ledger_entries where uid=p_uid and request_id=e.request_id
    and resource='food' and delta=-e.food_qty and ref_type='dragon_feed' and ref_id=d.dragon_id::text) then
   raise exception 'Manual care request provenance mismatch' using errcode='23514';
  end if;
  xp:=xp+e.food_qty;units:=after_units;cursor_at:=e.fed_at;
 end loop;
 units:=units-(extract(epoch from p_at-cursor_at)*1000000)::bigint*(r->>'idle_loss_units_per_microsecond')::bigint;
 if units<75000*(r->>'units_per_milli')::bigint then
  raise exception 'Manual care outside well-fed proof' using errcode='23514';
 end if;
 xp:=xp+game.local_battle_xp_before(p_uid,d.dragon_id,null);
 if xp>=(r->>'unsupported_at_xp')::bigint then
  raise exception 'Unsupported combined XP' using errcode='23514';
 end if;
 select max((v->>'level')::integer) into next_level from jsonb_array_elements(r->'levels') v
  where (v->>'cumulative_xp')::bigint<=xp;
 return jsonb_build_object('hunger_units',units,'satiety_milli',ceil(units::numeric/(r->>'units_per_milli')::bigint)::integer,
  'xp_total',xp,'level',next_level,'ordinal',ordinal,'anchor_hash',anchor);
end;
$$;

alter function game.settle_local_founder_idle(uuid,timestamptz) rename to settle_local_founder_idle_013;
create function game.settle_local_founder_idle(p_uid uuid,p_at timestamptz) returns boolean
language plpgsql security invoker set search_path=pg_catalog as $$
declare d game.local_starter_dragons%rowtype;prior jsonb;next_state jsonb;j timestamptz;a timestamptz;changed boolean;
begin
 perform game.lock_active_account(p_uid);
 if not exists(select 1 from game.local_manual_feeds where uid=p_uid) then
  return game.settle_local_founder_idle_013(p_uid,p_at);
 end if;
 select * into strict d from game.local_starter_dragons where uid=p_uid;
 prior:=game.local_manual_care_state(p_uid,d.evaluated_at);
 if p_at<d.evaluated_at or d.satiety_milli<>(prior->>'satiety_milli')::int
  or d.xp_total<>(prior->>'xp_total')::bigint or d.level<>(prior->>'level')::int
  or d.juvenile_at is distinct from game.local_founder_transition(d.born_at,d.evaluated_at,'juvenile')
  or d.adult_at is distinct from game.local_founder_transition(d.born_at,d.evaluated_at,'adult') then
  raise exception 'Manual care checkpoint mismatch' using errcode='23514';
 end if;
 next_state:=game.local_manual_care_state(p_uid,p_at);
 j:=game.local_founder_transition(d.born_at,p_at,'juvenile');a:=game.local_founder_transition(d.born_at,p_at,'adult');
 changed:=d.satiety_milli<>(next_state->>'satiety_milli')::int or j is distinct from d.juvenile_at or a is distinct from d.adult_at;
 update game.local_starter_dragons set evaluated_at=p_at,satiety_milli=(next_state->>'satiety_milli')::int,
  juvenile_at=j,adult_at=a where uid=p_uid;
 return changed;
end;
$$;

-- Deferred checks reject direct XP writes, missing/deleted history and a
-- matching-looking feed without its committed receipt and exact ledger debit.
create function game.check_local_manual_care() returns trigger
language plpgsql security invoker set search_path=pg_catalog as $$
declare d game.local_starter_dragons%rowtype;state jsonb;xp bigint;
begin
 select * into strict d from game.local_starter_dragons where uid=new.uid;
 if not exists(select 1 from game.local_manual_feeds where uid=new.uid)
  and game.local_battle_xp_before(new.uid,d.dragon_id,null)=0 then
  xp:=case when d.fed_at is null then 0 else (game.farm_rules()->>'feed_total_xp')::bigint end;
  if d.xp_total<>xp or d.level<>(case when d.fed_at is null then 1 else (game.farm_rules()->>'feed_level')::int end) then
   raise exception 'Unreconciled founder XP' using errcode='23514';
  end if;
 else
  state:=game.local_manual_care_state(new.uid,d.evaluated_at);
  if d.xp_total<>(state->>'xp_total')::bigint or d.level<>(state->>'level')::int
   or d.satiety_milli<>(state->>'satiety_milli')::int
   or d.juvenile_at is distinct from game.local_founder_transition(d.born_at,d.evaluated_at,'juvenile')
   or d.adult_at is distinct from game.local_founder_transition(d.born_at,d.evaluated_at,'adult') then
   raise exception 'Unreconciled manual care checkpoint' using errcode='23514';
  end if;
 end if;
 return null;
end;
$$;
create constraint trigger manual_care_checkpoint after insert or update on game.local_starter_dragons
 deferrable initially deferred for each row execute function game.check_local_manual_care();
create constraint trigger manual_care_committed after insert on game.local_manual_feeds
 deferrable initially deferred for each row execute function game.check_local_manual_care();

create function game.run_local_manual_feed(p_uid uuid,p_session uuid,p_epoch bigint,p_request uuid,
 p_endpoint text,p_hash text,p_config bigint,p_expected bigint,p_payload jsonb)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare s game.local_tutorial%rowtype;d game.local_starter_dragons%rowtype;r jsonb:=game.local_care_rules();
 admission jsonb;at_time timestamptz;state jsonb;before_units bigint;after_units bigint;qty bigint;xp bigint;
 next_level integer;age text;cost integer;result_body jsonb;err text;busy boolean;
 reservations regclass:=to_regclass('game.local_battle_reservations');
begin
 if p_endpoint is distinct from 'dragon.feed' or jsonb_typeof(p_payload) is distinct from 'object'
  or jsonb_typeof(p_payload->'dragon_id') is distinct from 'string'
  or jsonb_typeof(p_payload->'food_qty') is distinct from 'number'
  or (p_payload->>'food_qty') !~ '^[1-9][0-9]*$'
  or (p_payload->>'food_qty')::numeric>9007199254740991
  or p_payload<>jsonb_build_object('dragon_id',p_payload->'dragon_id','food_qty',p_payload->'food_qty') then
  raise exception 'Invalid manual feed payload' using errcode='22023';
 end if;
 perform game.require_session(p_uid,p_session,p_epoch);
 select * into strict s from game.local_tutorial where uid=p_uid;
 select * into d from game.local_starter_dragons where uid=p_uid;
 at_time:=date_trunc('milliseconds',clock_timestamp());
 admission:=game.admit_sync(p_uid,p_session,p_epoch,p_request,p_endpoint,p_hash,p_config,p_expected,s.config_version,
  s.fixture_region_until>at_time and s.completed=11 and d.dragon_id is not null
  and game.projection_ready(p_uid,p_config,d.evaluated_at));
 if admission->>'status'='receipt' then return admission->'receipt';end if;
 if admission->>'status'<>'admitted' then return admission;end if;
 qty:=(p_payload->>'food_qty')::bigint;
 if p_payload->>'dragon_id' is distinct from d.dragon_id::text then err:='NOT_OWNED';
 elsif extract(epoch from at_time-d.born_at)>(game.founder_rules()->>'local_idle_limit_seconds')::int
  or d.xp_total::numeric+qty>=(r->>'unsupported_at_xp')::bigint then err:='FEATURE_LOCKED';
 elsif not exists(select 1 from game.balances where uid=p_uid and resource='food' and amount-reserved>=qty) then err:='INSUFFICIENT_FOOD';
 end if;
 if err is null and reservations is not null then
  execute format('select exists(select 1 from %s where uid=$1 and dragon_id=$2)',reservations) into busy using p_uid,d.dragon_id;
  if busy then err:='DRAGON_BUSY';end if;
 end if;
 if err is not null then return game.finish_sync(p_uid,p_session,p_epoch,p_request,'rejected',null,err,'{}');end if;
 -- Transfer a due starter farm at ready_at before advancing its old clock past that boundary.
 perform game.settle_builds(p_uid,at_time);
 perform game.settle_local_farm_idle(p_uid,at_time);
 state:=game.local_manual_care_state(p_uid,at_time);
 if d.xp_total<>(state->>'xp_total')::bigint or d.level<>(state->>'level')::int then
  raise exception 'Manual care XP checkpoint mismatch' using errcode='23514';
 end if;
 before_units:=(state->>'hunger_units')::bigint;xp:=(state->>'xp_total')::bigint+qty;
 age:=case when game.local_founder_transition(d.born_at,at_time,'adult') is not null then 'adult'
  when game.local_founder_transition(d.born_at,at_time,'juvenile') is not null then 'juvenile' else 'baby' end;
 cost:=(r->'food_per_hunger_point'->>age)::int;
 after_units:=least((r->>'max_units')::numeric,before_units::numeric+qty::numeric*1000*(r->>'units_per_milli')::bigint/cost)::bigint;
 select max((v->>'level')::int) into next_level from jsonb_array_elements(r->'levels') v where (v->>'cumulative_xp')::bigint<=xp;
 perform game.wallet_post(p_uid,p_request,'food',-qty,'dragon_feed',d.dragon_id::text);
 insert into game.local_manual_feeds values(p_uid,p_request,d.dragon_id,(r->>'history_version')::int,
  (state->>'ordinal')::bigint+1,at_time,state->>'anchor_hash',p_hash,qty,(state->>'xp_total')::bigint,before_units,after_units);
 update game.local_starter_dragons set satiety_milli=ceil(after_units::numeric/(r->>'units_per_milli')::bigint)::int,
  xp_total=xp,level=next_level where uid=p_uid;
 result_body:=jsonb_build_object('dragon_id',d.dragon_id,'consumed_food',qty,
  'satiety_before_milli',(state->>'satiety_milli')::int,
  'satiety_after_milli',ceil(after_units::numeric/(r->>'units_per_milli')::bigint)::int,'xp_granted',qty);
 perform game.local_farm_journal(p_uid,p_config,at_time);
 return game.finish_sync(p_uid,p_session,p_epoch,p_request,'committed',result_body,null,null);
end;
$$;

-- Feed progress uses the existing catalog tasks; exact debit identity deduplicates progress.
create or replace function game.p1_collection_rights() returns trigger language plpgsql set search_path=pg_catalog as $$
declare r jsonb; task jsonb; period_start timestamptz; period_end timestamptz; period_key text; done bigint; frequency text;
begin
 if new.ref_type not in ('tutorial_harvest','building_collect','tutorial_feed','dragon_feed') then return new;end if;
 r:=game.farm_rules()->'p1';
 foreach frequency in array array['day','week'] loop
   period_start:=date_trunc(frequency,new.created_at at time zone 'UTC') at time zone 'UTC';
   period_end:=period_start+case frequency when 'day' then interval '24 hours' else interval '168 hours' end;
   period_key:=frequency||':'||to_char(period_start at time zone 'UTC','YYYY-MM-DD');
   for task in select value from jsonb_array_elements(case frequency when 'day' then r->'daily'->'tasks' else r->'weekly'->'milestones' end) loop
     if task->>'trigger' not in ('collect_any','collect_food','feed_food') then continue;end if;
     select case task->>'trigger' when 'collect_any' then count(distinct request_id) filter(where delta>0)
        when 'collect_food' then coalesce(sum(delta) filter(where delta>0 and resource='food'),0)
        else coalesce(-sum(delta) filter(where ref_type in ('tutorial_feed','dragon_feed')),0) end into done
     from game.ledger_entries where uid=new.uid and created_at>=period_start and created_at<period_end
       and ref_type in ('tutorial_harvest','building_collect','tutorial_feed','dragon_feed');
     if done>=(task->>'threshold')::int then perform game.p1_record_task(new.uid,period_key,period_end,task,r);end if;
   end loop;
 end loop;
 return new;
end;
$$;

create or replace function game.p1_lifetime_rights(p_uid uuid) returns void language plpgsql set search_path=pg_catalog as $$
declare r jsonb; task jsonb; progress jsonb; state game.local_tutorial%rowtype; hq int;
begin
 select * into strict state from game.local_tutorial where uid=p_uid;
 if state.completed<>11 then return;end if;
 r:=game.farm_rules()->'p1';
 select (v->>'level')::int into strict hq from jsonb_array_elements(state.starter_buildings) v where v->>'def_id'='BLD_001';
 select coalesce(jsonb_object_agg(k,total),'{}') into progress from (
   select case when ref_type in ('tutorial_feed','dragon_feed') then 'feed_food' else 'collect_'||resource end k,sum(abs(delta)) total
   from game.ledger_entries where uid=p_uid and ref_type in ('tutorial_feed','dragon_feed','tutorial_harvest','building_collect') group by 1
 ) amounts;
 progress:=progress||jsonb_build_object('hq_level',hq,'hatch_eggs',(select count(*) from game.local_starter_dragons where uid=p_uid),
 'build_steps',(select count(*) from game.local_build_events where uid=p_uid)+(select count(*) from game.local_tutorial_farms where uid=p_uid));
 for task in select value from jsonb_each(r->'quests') loop
   if (progress->>(task->>'progress_event_id'))::bigint>=(task->>'threshold')::int
    and (task->>'previous_milestone_id' is null or exists(select 1 from game.local_reward_rights where
      uid=p_uid and source_id=task->>'previous_milestone_id' and period_id='lifetime' and claimed)) then
     perform game.p1_record_task(p_uid,'lifetime',null,task,r);
   end if;
 end loop;
end;
$$;

-- Preserve sealed-feed recovery: receipt lookup still wins before all new gates.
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
    -- Local tutorial/manual feed: a catch-up may advance the revision before an
    -- unadmitted, sealed feed is retried. With the UID lock and absent key we
    -- can durably reject a strictly older request, never execute it at a new revision.
    if p_endpoint in ('tutorial.feed','dragon.feed') and p_expected<rev then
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
        or (p_error_code='VERSION_MISMATCH' and r.endpoint not in ('tutorial.feed','dragon.feed')))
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

revoke all on all tables in schema game from public,anon,authenticated,service_role;
revoke all on all functions in schema game from public,anon,authenticated,service_role;
