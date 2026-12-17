-- Disposable VS2 only. The HTTP lifecycle probe has no settlement entry point.
begin;
create table game.local_stage_rules(checksum text primary key, rules jsonb not null);
alter table game.local_stage_rules enable row level security;

-- ENGINE_V1 replay_v1 bytes, written once with the terminal receipt.
create table game.local_battle_replays(
 uid uuid not null, battle_id uuid not null, codec_version text not null check(codec_version='replay_v1'),
 bytes bytea not null check(octet_length(bytes) between 1 and 65536),
 sha256 text not null check(sha256=encode(sha256(bytes),'hex')),
 primary key(uid,battle_id), foreign key(uid,battle_id) references game.local_battle_jobs(uid,battle_id)
);
alter table game.local_battle_replays enable row level security;
create trigger immutable_battle_replay before update or delete on game.local_battle_replays
 for each row execute function game.deny_asset_history_edit();

-- A fixed record of each starter biology event. Optional 015 hatchlings
-- use their own immutable origin, claim, manual feeds and battle receipts.
create table game.local_founder_events(
 uid uuid not null, dragon_id uuid not null references game.local_starter_dragons(dragon_id),
 event text not null check(event in ('birth','feed','juvenile','adult')),
 effective_at timestamptz not null, request_id uuid not null,
 primary key(uid,event), foreign key(uid,request_id) references game.request_registry(uid,request_id)
);
alter table game.local_founder_events enable row level security;
create trigger immutable_founder_history before update or delete on game.local_founder_events
 for each row execute function game.deny_asset_history_edit();
create function game.record_founder_events() returns trigger language plpgsql set search_path=pg_catalog as $$
declare feed uuid;
begin
 if tg_op='INSERT' then
   insert into game.local_founder_events values(new.uid,new.dragon_id,'birth',new.born_at,new.grant_request_id);
 elsif (new.uid,new.dragon_id,new.born_at,new.species_id,new.grant_request_id,new.hatch_job_id,new.founder_private)
   is distinct from (old.uid,old.dragon_id,old.born_at,old.species_id,old.grant_request_id,old.hatch_job_id,old.founder_private)
   or new.evaluated_at<old.evaluated_at
   or (old.fed_at is not null and new.fed_at is distinct from old.fed_at)
   or (old.juvenile_at is not null and new.juvenile_at is distinct from old.juvenile_at)
   or (old.adult_at is not null and new.adult_at is distinct from old.adult_at) then
   raise exception 'Founder history regression' using errcode='23514';
 end if;
 if new.fed_at is not null and old.fed_at is null then
   select c.request_id into strict feed from game.reward_claims c join game.request_registry r using(uid,request_id)
    where c.uid=new.uid and c.claim_key='tutorial:TUT_010' and r.endpoint='tutorial.feed'
      and r.state='pending' and r.sync_xid=pg_current_xact_id() and new.satiety_milli=100000;
   insert into game.local_founder_events values(new.uid,new.dragon_id,'feed',new.fed_at,feed);
 end if;
 if new.juvenile_at is not null and old.juvenile_at is null then
   insert into game.local_founder_events values(new.uid,new.dragon_id,'juvenile',new.juvenile_at,new.grant_request_id);
 end if;
 if new.adult_at is not null and old.adult_at is null then
   insert into game.local_founder_events values(new.uid,new.dragon_id,'adult',new.adult_at,new.grant_request_id);
 end if;
 return null;
end;
$$;
create trigger founder_events after insert or update on game.local_starter_dragons
 for each row execute function game.record_founder_events();

-- Order by published revision, including when feed and battle share a millisecond.
-- The result and registry guards require the exact committed receipt.
create or replace function game.local_battle_xp_before(p_uid uuid,p_dragon uuid,p_revision bigint)
returns bigint language sql stable security invoker set search_path=pg_catalog as $$
 select coalesce(sum((g->>'requested_xp')::bigint),0)::bigint
 from game.local_battle_results b
 join game.local_battle_jobs j using(uid,battle_id)
 join game.request_registry r using(uid,request_id)
 cross join lateral jsonb_array_elements(b.xp_grants) g
 where b.uid=p_uid and j.state='committed' and r.state='committed' and r.receipt=b.receipt
   and g->>'dragon_id'=p_dragon::text
   and (p_revision is null or (b.receipt->>'revision')::bigint<p_revision)
$$;
create constraint trigger reconcile_result_xp after insert on game.local_battle_results
 deferrable initially deferred for each row execute function game.check_local_manual_care();

create function game.local_stage_read(p_uid uuid,p_session uuid,p_epoch bigint,p_config bigint)
returns jsonb language plpgsql set search_path=pg_catalog as $$
declare d game.local_starter_dragons%rowtype; p game.read_projections%rowtype;
 history jsonb; prior jsonb; hatchlings jsonb:='[]'::jsonb;
 -- Resolve optional 015 functions by exact signature, not dynamic client input.
 active_fn regproc:=to_regprocedure('game.hatched_active(uuid,timestamptz)')::oid;
 has_hatchery boolean:=active_fn is not null and to_regprocedure('game.hatched_battle_state(uuid,uuid,timestamptz)') is not null;
begin
 perform game.require_session(p_uid,p_session,p_epoch);
 perform 1 from game.local_tutorial where uid=p_uid and completed=11 and config_version=p_config;
 if not found then raise exception 'Tutorial not ready';end if;
 select * into strict d from game.local_starter_dragons where uid=p_uid;
 select jsonb_object_agg(e.event,extract(epoch from e.effective_at)*1000) into history
 from game.local_founder_events e join game.request_registry r using(uid,request_id)
 where e.uid=p_uid and e.dragon_id=d.dragon_id and r.state='committed';
 if history->'birth' is distinct from to_jsonb(extract(epoch from d.born_at)*1000)
   or history->'feed' is distinct from to_jsonb(extract(epoch from d.fed_at)*1000)
   or history->'juvenile' is distinct from to_jsonb(extract(epoch from d.juvenile_at)*1000)
   or history->'adult' is distinct from to_jsonb(extract(epoch from d.adult_at)*1000)
 then raise exception 'Incomplete founder event history';end if;
 prior:=jsonb_build_object('as_of_ms',extract(epoch from d.evaluated_at)*1000,'level',d.level,
   'satiety_milli',d.satiety_milli,'energy_milli',d.energy_milli,'health_milli',d.health_milli,
   'age',case when d.adult_at is not null then 'adult' when d.juvenile_at is not null then 'juvenile' else 'baby' end);
 perform game.refresh_early_tutorial(p_uid,p_config);
 select * into strict p from game.read_projections where uid=p_uid and retry_after_ms is null;
 if has_hatchery then
  execute format('select %s($1,$2)',active_fn) into strict hatchlings using p_uid,p.as_of;
  if hatchlings is distinct from (p.snapshot->'active_dragons')-0 then
   raise exception 'Inconsistent active hatchlings' using errcode='23514';
  end if;
 end if;
 return jsonb_build_object('founder_id',d.dragon_id,'hatched_pve',has_hatchery,'hatchlings',hatchlings,
  'events',history,'feeds',coalesce((
  select jsonb_agg(jsonb_build_object('at',extract(epoch from m.fed_at)*1000,'qty',m.food_qty,
   'before',m.hunger_before_units,'after',m.hunger_after_units) order by m.ordinal)
  from game.local_manual_feeds m where m.uid=p_uid and m.dragon_id=d.dragon_id),'[]'::jsonb),'prior',prior,'at_ms',extract(epoch from p.as_of)*1000,
  'snapshot',p.snapshot,'won_stages',coalesce((select jsonb_agg(stage_id) from game.local_battle_results
    where uid=p_uid and reward_kind='first_win'),'[]'::jsonb),
  'active',exists(select 1 from game.local_battle_jobs where uid=p_uid and state in ('prepared','running')));
end;
$$;

-- Acquire the UID lock before reading the job, reservations and reward history.
create function game.local_worker_view(p_uid uuid,p_battle uuid) returns jsonb
language plpgsql set search_path=pg_catalog as $$
declare j game.local_battle_jobs%rowtype; r game.request_registry%rowtype;
 a game.accounts%rowtype; tick timestamptz; reward_day date;
begin
 select * into strict a from game.accounts where uid=p_uid for update;
 select * into strict j from game.local_battle_jobs where uid=p_uid and battle_id=p_battle for update;
 select * into strict r from game.request_registry where uid=p_uid and request_id=j.request_id;
 if r.receipt is not null then return jsonb_build_object('receipt',r.receipt); end if;
 perform game.check_local_battle(p_uid,j.request_id);
 tick:=date_trunc('milliseconds',clock_timestamp());
 reward_day:=(tick at time zone 'UTC')::date;
 return jsonb_build_object('now',extract(epoch from tick)*1000,
  'job',jsonb_build_object('uid',p_uid,'request_id',j.request_id,'battle_id',p_battle,
   'snapshot_hash',j.snapshot_hash,'engine_version',j.engine_version,'payload_hash',r.payload_hash,
   'config_version',r.config_version::bigint,'config_checksum',j.config_checksum,'dragon_ids',j.dragon_ids,
   'created_at_ms',floor(extract(epoch from j.created_at)*1000),
   'deadline_at_ms',floor(extract(epoch from j.deadline_at)*1000),
   'lease_until_ms',case when j.lease_until is not null then least(ceil(extract(epoch from j.lease_until)*1000),floor(extract(epoch from j.deadline_at)*1000)) end,'state',j.state,'attempt',j.attempt),
  'snapshot',j.snapshot,'seed',encode(j.seed_private,'hex'),
  'evidence',jsonb_build_object('active_battle_id',j.battle_id,
   'account_eligible',a.status='active' and exists(select 1 from game.local_tutorial where uid=p_uid and fixture_region_until>tick),
   'emergency_stop',false,'engine_available',true,
   'reservations',(select jsonb_agg(to_jsonb(v)) from game.local_battle_reservations v where v.uid=p_uid and v.battle_id=p_battle)),
  'history',jsonb_build_object('uid',p_uid,'terminal_exists',false,'utc_day',reward_day,
   'first_wins',coalesce((select jsonb_agg(stage_id) from game.local_battle_results where uid=p_uid and reward_kind='first_win'),'[]'::jsonb),
   'repeat_used',(select count(*) from game.local_battle_results where uid=p_uid and reward_kind='repeat_win'
     and (finalized_at at time zone 'UTC')::date=reward_day)));
end;
$$;

-- Private worker only. Check the fence and rederive entitlements under the
-- same account lock even if an earlier worker read returned a valid ticket.
create function game.local_stage_finalize(p_uid uuid,p_battle uuid,p_ticket jsonb,p_result jsonb,p_plan jsonb)
returns jsonb language plpgsql set search_path=pg_catalog as $$
declare
 j game.local_battle_jobs%rowtype; r game.request_registry%rowtype;
 tick timestamptz; reward_day date; stage text; kind text; claim text; repeats int;
 cfg jsonb; catalog jsonb; prize jsonb; entry jsonb; species jsonb; room boolean;
 reward_egg game.local_reward_eggs%rowtype; attachments jsonb:='[]'::jsonb; ledgers jsonb:='[]'::jsonb;
 ledger_id uuid; line int:=0; xp bigint; next_level int; revision_after bigint; body jsonb;
 replay jsonb:='null'::jsonb; replay_bytes bytea;
 founder_id uuid; member uuid; hatch_state jsonb;
 hatch_fn regproc:=to_regprocedure('game.hatched_battle_state(uuid,uuid,timestamptz)')::oid;
begin
 perform game.lock_active_account(p_uid);
 select * into strict j from game.local_battle_jobs where uid=p_uid and battle_id=p_battle for update;
 select * into strict r from game.request_registry where uid=j.uid and request_id=j.request_id;
 if r.receipt is not null then return r.receipt;end if;
 if j.engine_version not in ('local-worker-v1','ENGINE_V1') or game.local_battle_check_fence_fixture(
   p_uid,p_battle,(p_ticket->>'attempt')::int,p_ticket->>'snapshot_hash',p_ticket->>'engine_version',
   (p_ticket->>'config_version')::bigint,p_ticket->>'config_checksum')<>'fence_valid'
   or p_ticket->>'battle_id' is distinct from p_battle::text or p_ticket->>'uid' is distinct from p_uid::text
   or p_result->>'battle_id' is distinct from p_battle::text or p_result->>'snapshot_hash' is distinct from j.snapshot_hash
   or p_result->'team_ids' is distinct from to_jsonb(j.dragon_ids)
   or p_result->>'engine_version' is distinct from j.engine_version
   or p_result->>'config_checksum' is distinct from j.config_checksum
   or p_result->>'config_version' is distinct from r.config_version
   or (p_result->>'outcome' in ('win','loss')) is not true
 then raise exception 'Invalid worker result';end if;
 tick:=date_trunc('milliseconds',clock_timestamp());
 reward_day:=(tick at time zone 'UTC')::date;
 if p_plan->>'utc_day' is distinct from reward_day::text then raise exception 'Retry after UTC rollover';end if;
 select rules into strict cfg from game.local_stage_rules where checksum=j.config_checksum;
 -- local-worker-v1 is scripted (no replay); ENGINE_V1 results were recomputed by the worker adapter.
 if ((case when j.engine_version='ENGINE_V1' then jsonb_typeof(p_result->'replay_bytes')='number'
        and (p_result->>'replay_bytes')::int between 1 and 65536 else p_result->'replay_bytes'='0'::jsonb end)
     and jsonb_typeof(p_result->'ticks')='number'
     and (p_result->>'ticks')::int between 1 and (cfg->>'max_ticks')::int and
     ((p_result->>'outcome'='win' and p_result->>'reason'='objective_complete') or
      (p_result->>'outcome'='loss' and (p_result->>'reason'='team_defeated' or
        (p_result->>'reason'='timeout' and p_result->'ticks'=cfg->'max_ticks'))))) is not true
 then raise exception 'Invalid worker summary';end if;
 select game.farm_rules()->'p1' into strict catalog from game.local_tutorial
   where uid=p_uid and completed=11 and fixture_region_until>tick;
 stage:=j.snapshot->>'stage_id';
 if (cfg->'stages' ? stage) is not true then raise exception 'Unknown stage';end if;
 -- Existing 014 fixtures have only the starter. For 015, a reserved
 -- participant must still match its authenticated, active origin at prepare.
 -- The reservation prevents any feed or competing battle through finalize.
 select dragon_id into strict founder_id from game.local_starter_dragons where uid=p_uid;
 foreach member in array j.dragon_ids loop
  if member=founder_id then continue;end if;
  if j.engine_version<>'ENGINE_V1' or hatch_fn is null then
   raise exception 'Unsupported battle participant' using errcode='23514';
  end if;
  execute format('select %s($1,$2,$3)',hatch_fn) into strict hatch_state using p_uid,member,j.created_at;
  if not exists(select 1 from jsonb_array_elements(j.snapshot->'dragons') v where v->>'dragon_id'=member::text
    and v->>'owner_uid'=p_uid::text and v->'active'='true'::jsonb and v->>'activity'='idle'
    and v->>'age' in ('juvenile','adult') and v->'species_id'=hatch_state->'species_id' and v->'level'=hatch_state->'level') then
    raise exception 'Hatchling snapshot mismatch' using errcode='23514';
  end if;
 end loop;
 kind:='none';
 if p_result->>'outcome'='win' then
   if not exists(select 1 from game.local_battle_results where uid=p_uid and stage_id=stage and reward_kind='first_win') then
     kind:='first_win';claim:='pve:first:'||stage;
   else
     select count(*) into repeats from game.local_battle_results where uid=p_uid and reward_kind='repeat_win'
       and (finalized_at at time zone 'UTC')::date=reward_day;
     if repeats<(cfg->>'repeat_cap')::int then
       kind:='repeat_win';claim:='pve:repeat:'||reward_day::text||':'||(repeats+1);
     end if;
   end if;
 end if;
 if p_plan->>'kind' is distinct from kind or p_plan->>'battle_id' is distinct from p_battle::text
   or p_plan->>'stage_id' is distinct from stage or p_plan->>'uid' is distinct from p_uid::text
 then raise exception 'Reward classification mismatch';end if;
 -- An upgrade can finish while the worker runs. Transfer the starter farm
 -- at its deadline before advancing idle production to the battle tick.
 perform game.settle_builds(p_uid,tick);
 perform game.settle_local_farm_idle(p_uid,tick);
 if kind<>'none' then
   prize:=cfg->'stages'->stage->kind;
   if p_plan->'grants'->'resources' is distinct from prize->'resources'
     or p_plan->'grants'->'items' is distinct from prize->'items'
     or p_plan->'grants'->'egg_species_id' is distinct from prize->'egg_species_id'
   then raise exception 'Grant mismatch';end if;
   insert into game.reward_claims(uid,claim_key,request_id,claimed_at) values(p_uid,claim,j.request_id,tick);
   for entry in select value from jsonb_array_elements(prize->'resources') loop
     line:=line+1;
     update game.balances set amount=amount+(entry->>'amount')::bigint
       where uid=p_uid and resource=entry->>'resource_id';
     if not found then raise exception 'Missing wallet';end if;
     insert into game.ledger_entries(uid,request_id,line_no,resource,delta,ref_type,ref_id,created_at)
      values(p_uid,j.request_id,line,entry->>'resource_id',(entry->>'amount')::bigint,'battle.resolve',p_battle::text,tick)
      returning id into ledger_id;
     ledgers:=ledgers||jsonb_build_array(ledger_id);
   end loop;
   for entry in select value from jsonb_array_elements(prize->'items') loop
     if not (catalog->'items' ? (entry->>'item_id')) then raise exception 'Inactive item';end if;
     insert into game.local_items values(p_uid,entry->>'item_id',(entry->>'quantity')::bigint)
       on conflict(uid,item_id) do update set qty=game.local_items.qty+excluded.qty;
   end loop;
   if prize->>'egg_species_id' is not null then
     species:=catalog->'species'->(prize->>'egg_species_id');
     room:=game.p1_egg_space(p_uid,catalog->'egg_storage');
     insert into game.local_reward_eggs(uid,source_key,species_id,genome,rarity,config,stored,inbox_id,created_at)
       values(p_uid,claim,species->>'id',species->'genome_baseline',species->>'base_rarity',r.config_version::bigint,
         room,case when not room then gen_random_uuid() end,tick) returning * into reward_egg;
     if not room then attachments:=jsonb_build_array(reward_egg.inbox_id);end if;
   end if;
   if p_plan->'grants'->'xp' is distinct from (select jsonb_agg(jsonb_build_object('dragon_id',id,
     'requested_xp',prize->'xp_per_participant') order by ord) from unnest(j.dragon_ids) with ordinality team(id,ord))
   then raise exception 'Participant XP mismatch';end if;
   for entry in select value from jsonb_array_elements(p_plan->'grants'->'xp') loop
     member:=(entry->>'dragon_id')::uuid;
     if member=founder_id then
      select xp_total into strict xp from game.local_starter_dragons where uid=p_uid and dragon_id=member;
     else
      execute format('select %s($1,$2,$3)',hatch_fn) into strict hatch_state using p_uid,member,tick;
      xp:=(hatch_state->>'xp_total')::bigint;
     end if;
     xp:=xp+(entry->>'requested_xp')::bigint;
     select max((v->>'level')::int) into next_level from jsonb_array_elements(cfg->'levels') v
       where (v->>'cumulative_xp')::bigint<=xp;
     if next_level>=(cfg->>'safeLevel')::int then raise exception 'Unresolved founder potential cap';end if;
     if member=founder_id then
      update game.local_starter_dragons set level=next_level,xp_total=xp where uid=p_uid and dragon_id=member;
     end if;
   end loop;
 else
   prize:='{"resources":[],"items":[]}';
   if p_plan->'grants' is distinct from '{"resources":[],"items":[],"egg_species_id":null,"xp":[]}'::jsonb
     then raise exception 'Unexpected grant';end if;
 end if;
 if j.engine_version='ENGINE_V1' then
   replay_bytes:=decode(p_result->>'replay_base64','base64');
   if octet_length(replay_bytes) is distinct from (p_result->>'replay_bytes')::int
     or encode(sha256(convert_to(p_result->>'replay_base64','UTF8')),'hex') is distinct from p_result->>'replay_sha256'
   then raise exception 'Replay mismatch';end if;
   insert into game.local_battle_replays values(p_uid,p_battle,'replay_v1',replay_bytes,encode(sha256(replay_bytes),'hex'));
   replay:=jsonb_build_object('codec_version','replay_v1','bytes',octet_length(replay_bytes),'ref',p_battle::text);
 end if;
 -- Reserve the next revision under the UID lock. Hatchling projections
 -- need the committed battle receipt below to derive XP. Publication still
 -- occurs in this same transaction, and a mismatch rolls everything back.
 select revision+1 into strict revision_after from game.accounts where uid=p_uid;
 body:=jsonb_build_object('status','committed','request_id',j.request_id,'server_time',game.wire_time(tick),
   'revision',revision_after,'ledger_ids',ledgers,'result',jsonb_build_object('battle_id',p_battle,
   'outcome',p_result->'outcome','summary',jsonb_build_object('ticks',p_result->'ticks','reason',p_result->'reason'),
   'replay',replay,'contributions',jsonb_build_object('state','unavailable','reason','engine_not_supported'),
   'grants',jsonb_build_object('resources',prize->'resources','items',prize->'items',
     'gear_instance_ids','[]'::jsonb,'entitlement_ids',attachments)));
 insert into game.local_battle_results values(p_uid,p_battle,stage,tick,kind,body,p_plan->'grants'->'xp');
 update game.local_battle_jobs set state='committed',lease_until=null where uid=p_uid and battle_id=p_battle;
 delete from game.local_battle_reservations where uid=p_uid and battle_id=p_battle;
 update game.request_registry set state='committed',terminal_at=tick,receipt=body
    where uid=p_uid and request_id=j.request_id;
 perform game.local_farm_journal(p_uid,r.config_version::bigint,tick);
 if not exists(select 1 from game.read_projections where uid=p_uid and revision=revision_after) then
  raise exception 'Battle journal revision mismatch' using errcode='23514';
 end if;
 return body;
end;
$$;
revoke all on all tables in schema game from public,anon,authenticated,service_role;
revoke all on all functions in schema game from public,anon,authenticated,service_role;
commit;
