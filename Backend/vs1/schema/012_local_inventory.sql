-- All mutations run under the existing UID lock and immutable request registry.
begin;
create table game.local_items(
 uid uuid references game.accounts, item_id text, qty bigint not null check(qty>=0),
 primary key(uid,item_id)
);
create table game.local_skills(
 dragon_id uuid references game.local_starter_dragons(dragon_id), skill_id text, level int not null check(level between 1 and 5),
 equipped_slot int check(equipped_slot between 1 and 5),primary key(dragon_id,skill_id),unique(dragon_id,equipped_slot)
);
create table game.local_gear(
 uid uuid not null references game.accounts, id uuid primary key default gen_random_uuid(), def_id text not null,
 level int not null default 0 check(level between 0 and 10), failures int not null default 0 check(failures>=0),
 dragon_id uuid references game.local_starter_dragons(dragon_id), slot text,
 check ((dragon_id is null)=(slot is null)), unique(dragon_id,slot)
);
create table game.local_previews(
 id uuid primary key default gen_random_uuid(), uid uuid not null references game.accounts, session_epoch bigint not null,
 action text not null, payload jsonb not null, revision bigint not null, config bigint not null, expires timestamptz not null
);
create table game.local_reward_rights(
 uid uuid references game.accounts, entitlement_id uuid unique not null default gen_random_uuid(),
 source_id text not null, period_id text not null, reward jsonb not null, expires timestamptz,
 progress bigint not null check(progress>0), claimed boolean not null default false, primary key(uid,source_id,period_id)
);
alter table game.local_items enable row level security;
alter table game.local_skills enable row level security;
alter table game.local_gear enable row level security;
alter table game.local_previews enable row level security;
alter table game.local_reward_rights enable row level security;
revoke all on game.local_items,game.local_skills,game.local_gear,game.local_previews,game.local_reward_rights from public,anon,authenticated,service_role;

create function game.p1_founder_skill() returns trigger language plpgsql set search_path=pg_catalog as $$
begin
 insert into game.local_skills(dragon_id,skill_id,level)
 values(new.dragon_id,game.founder_rules()->>'innate_skill_id',1);
 return new;
end;
$$;
create trigger initialize_founder_skill after insert on game.local_starter_dragons for each row execute function game.p1_founder_skill();
insert into game.local_skills(dragon_id,skill_id,level)
 select dragon_id,game.founder_rules()->>'innate_skill_id',1 from game.local_starter_dragons;

create function game.p1_use_item(p_uid uuid,p_id text,p_qty bigint) returns void language plpgsql set search_path=pg_catalog as $$
begin
 if p_qty is null or p_qty<=0 then raise exception 'Invalid server item cost'; end if;
 update game.local_items set qty=qty-p_qty where uid=p_uid and item_id=p_id and qty>=p_qty;
 if not found then raise exception 'ITEM_MISSING' using errcode='P1001';end if;
end;
$$;

create function game.p1_skill(p_uid uuid,ep text,p jsonb,r jsonb) returns jsonb language plpgsql set search_path=pg_catalog as $$
declare d game.local_starter_dragons%rowtype; sid text:=p->>'skill_id'; rule jsonb:=r->'skills'->sid;
 old_level int; target int; cap int; books int; scroll text:=p->>'scroll_id';
begin
 select * into d from game.local_starter_dragons where uid=p_uid and dragon_id::text=p->>'dragon_id';
 if not found then raise exception 'NOT_OWNED' using errcode='P1001';end if;
 select level into old_level from game.local_skills where dragon_id=d.dragon_id and skill_id=sid;
 if ep='skill.equip' then
   select max((v->>1)::int) into cap from jsonb_array_elements(r->'learning'->'slot_unlocks') v where (v->>0)::int<=d.level;
   if jsonb_array_length(p->'skill_ids')>cap then raise exception 'SLOT_CAP' using errcode='P1001';end if;
   if exists(select 1 from jsonb_array_elements_text(p->'skill_ids') t(id) where not exists
      (select 1 from game.local_skills s where s.dragon_id=d.dragon_id and s.skill_id=t.id)) then
     raise exception 'SKILL_NOT_LEARNED' using errcode='P1001';end if;
   update game.local_skills set equipped_slot=null where dragon_id=d.dragon_id;
   update game.local_skills s set equipped_slot=t.ord from jsonb_array_elements_text(p->'skill_ids') with ordinality t(id,ord)
    where s.dragon_id=d.dragon_id and s.skill_id=t.id;
   return p;
 end if;
 if rule is null then raise exception 'FEATURE_LOCKED' using errcode='P1001';end if;
 if ep='skill.learn' then
   if old_level is not null then raise exception 'ALREADY_LEARNED' using errcode='P1001';end if;
   if rule->>'learn_scroll_id' is distinct from scroll or not (r->'items' ? scroll) then raise exception 'INVALID_REQUEST' using errcode='P1001';end if;
   if (select count(*) from game.local_skills where dragon_id=d.dragon_id)>=(r->'learning'->>'learned_max')::int then
     raise exception 'SKILL_CAP' using errcode='P1001';end if;
   perform game.p1_use_item(p_uid,scroll,1);
   insert into game.local_skills(dragon_id,skill_id,level) values(d.dragon_id,sid,1);
   return jsonb_build_object('dragon_id',d.dragon_id,'skill_id',sid,'level',1,'scroll_consumed',1);
 end if;
 if old_level is null then raise exception 'SKILL_NOT_LEARNED' using errcode='P1001';end if;
 target:=(p->>'target_level')::int;
 if target<>old_level+1 or target>(rule->>'max_level')::int then raise exception 'LEVEL_INVALID' using errcode='P1001';end if;
 books:=(r->'book_cost'->>(target-2))::int;
 perform game.p1_use_item(p_uid,r->>'book',books);
 update game.local_skills set level=target where dragon_id=d.dragon_id and skill_id=sid;
 return jsonb_build_object('dragon_id',d.dragon_id,'skill_id',sid,'level',target,'books_consumed',books);
end;
$$;

create function game.p1_equip(p_uid uuid,ep text,p jsonb,r jsonb) returns jsonb language plpgsql set search_path=pg_catalog as $$
declare d game.local_starter_dragons%rowtype; g game.local_gear%rowtype; def jsonb; target text:=p->>'slot'; slots jsonb;
begin
 select * into d from game.local_starter_dragons where uid=p_uid and dragon_id::text=p->>'dragon_id';
 if not found then raise exception 'NOT_OWNED' using errcode='P1001';end if;
 if ep='gear.equip' and d.level<(r->'equipment'->'slot_unlock_level'->>target)::int then raise exception 'LEVEL_INVALID' using errcode='P1001';end if;
 if ep='gear.equip' then
   select * into g from game.local_gear where uid=p_uid and id::text=p->>'gear_id';
   if not found then raise exception 'NOT_OWNED' using errcode='P1001';end if;
   def:=r->'gear'->g.def_id;
   if def is null or def->>'slot'<>target or not (def->'compatible_family_ids' ? (r->'species'->d.species_id->>'family_id')) then
     raise exception 'GEAR_INCOMPATIBLE' using errcode='P1001';end if;
   if d.level<(def->>'min_dragon_level')::int then raise exception 'LEVEL_INVALID' using errcode='P1001';end if;
   if g.dragon_id is not null then raise exception 'GEAR_ALREADY_EQUIPPED' using errcode='P1001';end if;
 end if;
 update game.local_gear set dragon_id=null,slot=null where uid=p_uid and dragon_id=d.dragon_id and slot=target;
 if ep='gear.unequip' and not found then raise exception 'GEAR_NOT_EQUIPPED' using errcode='P1001';end if;
 if ep='gear.equip' then update game.local_gear set dragon_id=d.dragon_id,slot=target where id=g.id;end if;
 select jsonb_agg(v.id order by s.ord) into slots from unnest(array['attack','defense','support']) with ordinality s(slot,ord)
 left join game.local_gear v on v.uid=p_uid and v.dragon_id=d.dragon_id and v.slot=s.slot;
 return jsonb_build_object('dragon_id',d.dragon_id,'gear_ids',slots);
end;
$$;

create function game.p1_quote(p_uid uuid,ep text,p jsonb,r jsonb,snap jsonb) returns jsonb
language plpgsql set search_path=pg_catalog as $$
declare def jsonb; g game.local_gear%rowtype; terms jsonb:=r->'equipment'; part jsonb; entry record;
 hq int:=(snap->>'hq_level')::int; era int; target int; probability int; pity int; count_units int;
 gold bigint; item_cost jsonb:='[]'::jsonb; resource_cost jsonb:='[]'::jsonb; notes jsonb:='[]'::jsonb; details jsonb; output_id text;
begin
 if ep in ('craft.preview','craft.commit') then
   def:=r->'recipes'->(p->>'recipe_id');count_units:=(p->>'quantity')::int;
   output_id:=coalesce(def->'output'->>'item_id',def->'output'->>'gear_id');
   if def is null or count_units not between 1 and (def->>'batch_max')::int or hq<(def->>'required_hq')::int
    or def->>'required_unlock_id' is not null or not exists(select 1 from jsonb_array_elements(snap->'buildings') b where b->>'def_id'=def->>'station_id')
    or not (r->'items' ? output_id or r->'gear' ? output_id)
    or hq<coalesce((r->'gear'->output_id->>'required_unlock_hq')::int,(r->'items'->output_id->>'required_hq')::int,1)
    then raise exception 'FEATURE_LOCKED' using errcode='P1001';end if;
   for part in select * from jsonb_array_elements(def->'input_items') loop
     if not (r->'items' ? (part->>'id')) or hq<coalesce((r->'items'->(part->>'id')->>'required_hq')::int,1) then
       raise exception 'FEATURE_LOCKED' using errcode='P1001';end if;
     item_cost:=item_cost||jsonb_build_array(jsonb_build_object('item_id',part->>'id','quantity',(part->>'qty')::bigint*count_units));
   end loop;
   for entry in select * from jsonb_each_text(def->'cost') order by key loop
     resource_cost:=resource_cost||jsonb_build_array(jsonb_build_object('resource_id',entry.key,'amount',entry.value::bigint*count_units));
   end loop;
   details:=jsonb_build_object('output_definition_id',output_id,'output_quantity',(def->'output'->>'qty')::int*count_units);
 else
   select * into g from game.local_gear where uid=p_uid and id::text=p->>'gear_id';
   if not found then raise exception 'NOT_OWNED' using errcode='P1001';end if;
   target:=(p->>'target_level')::int;
   if target<>g.level+1 or target>(terms->>'max_enhance')::int then raise exception 'LEVEL_INVALID' using errcode='P1001';end if;
   if not (r->'gear' ? g.def_id and r->'items' ? (terms->>'enhance_stone_id')) then raise exception 'FEATURE_LOCKED' using errcode='P1001';end if;
   era:=(game.farm_rules()->'hq_levels'->hq::text->>'era')::int;
   gold:=(terms->'enhance_gold_base'->>(target-1))::numeric*(terms->'era_multiplier'->>(era-1))::numeric;
   resource_cost:=jsonb_build_array(jsonb_build_object('resource_id','gold','amount',gold));
   item_cost:=jsonb_build_array(jsonb_build_object('item_id',terms->>'enhance_stone_id','quantity',(terms->'enhance_stones'->>(target-1))::int));
   probability:=100*(terms->'success_percent'->>(target-1))::int;pity:=(terms->'pity_fail_max'->>(target-1))::int;
   if pity>0 then probability:=least(10000,probability+(10000-probability)*g.failures/pity);end if;
   details:=jsonb_build_object('success_probability_bp',probability,'pity_failures',g.failures);
 end if;
 if exists(select 1 from jsonb_array_elements(resource_cost) c where not exists(select 1 from game.balances b
   where b.uid=p_uid and b.resource=c->>'resource_id' and b.amount-b.reserved>=(c->>'amount')::bigint)) then notes:=notes||'["INSUFFICIENT"]';end if;
 if exists(select 1 from jsonb_array_elements(item_cost) c where not exists(select 1 from game.local_items i
   where i.uid=p_uid and i.item_id=c->>'item_id' and i.qty>=(c->>'quantity')::bigint)) then notes:=notes||'["ITEM_MISSING"]';end if;
 return details||jsonb_build_object('eligible',notes='[]'::jsonb,'requirements',notes,'cost',jsonb_build_object('resources',resource_cost,'items',item_cost));
end;
$$;

create function game.p1_spend(p_uid uuid,epoch bigint,req uuid,ep text,p jsonb,r jsonb,snap jsonb,p_config bigint,rev bigint)
returns jsonb language plpgsql set search_path=pg_catalog as $$
declare q jsonb; part jsonb; ticket game.local_previews%rowtype; units int; created uuid; output_id text; ids jsonb:='[]'::jsonb; items jsonb:='[]'::jsonb; win boolean; g game.local_gear%rowtype;
begin
 if ep in ('craft.preview','gear.enhance_preview') then
   q:=game.p1_quote(p_uid,ep,p,r,snap);
   delete from game.local_previews where uid=p_uid and (expires<=clock_timestamp() or revision<>rev or session_epoch<>epoch);
   insert into game.local_previews(uid,session_epoch,action,payload,revision,config,expires)
    values(p_uid,epoch,case ep when 'craft.preview' then 'craft.commit' else 'gear.enhance' end,p,rev,p_config,clock_timestamp()+interval '120 seconds')
    returning * into ticket;
   return q||jsonb_build_object('preview_id',ticket.id,'expires_at',game.wire_time(ticket.expires));
 end if;
 delete from game.local_previews t where t.uid=p_uid and t.id::text=p->>'preview_id' and t.session_epoch=epoch
   and t.action=ep and t.payload=p-'preview_id' and t.config=p_config and t.revision=rev and t.expires>clock_timestamp()
 returning * into ticket;
 if not found then raise exception 'PREVIEW_EXPIRED' using errcode='P1001';end if;
 q:=game.p1_quote(p_uid,ep,p,r,snap);
 if not (q->>'eligible')::boolean then
   if ep='gear.enhance' and q->'requirements' ? 'ITEM_MISSING' then raise exception 'ITEM_MISSING' using errcode='P1001';end if;
   raise exception 'INSUFFICIENT' using errcode='P1001';end if;
 for part in select * from jsonb_array_elements(q->'cost'->'resources') loop
   perform game.wallet_post(p_uid,req,part->>'resource_id',-(part->>'amount')::bigint,ep,ticket.id::text);
 end loop;
 for part in select * from jsonb_array_elements(q->'cost'->'items') loop
   perform game.p1_use_item(p_uid,part->>'item_id',(part->>'quantity')::bigint);
 end loop;
 if ep='gear.enhance' then
   win:=floor(random()*10000)<(q->>'success_probability_bp')::int;
   update game.local_gear set level=level+win::int,failures=case when win then 0 else failures+1 end
     where uid=p_uid and id::text=p->>'gear_id' returning * into strict g;
   return jsonb_build_object('gear_id',g.id,'outcome',case when win then 'success' else 'failure' end,
    'level',g.level,'pity_failures',g.failures,'cost',q->'cost');
 end if;
 output_id:=q->>'output_definition_id';units:=(q->>'output_quantity')::int;
 if r->'gear' ? output_id then
   for i in 1..units loop
     insert into game.local_gear(uid,def_id) values(p_uid,output_id) returning id into created;
     ids:=ids||jsonb_build_array(created);
   end loop;
 else
   insert into game.local_items values(p_uid,output_id,units) on conflict(uid,item_id) do update set qty=game.local_items.qty+excluded.qty;
   items:=jsonb_build_array(jsonb_build_object('item_id',output_id,'quantity',units));
 end if;
 return jsonb_build_object('recipe_id',p->>'recipe_id','quantity',(p->>'quantity')::int,'grants',
   jsonb_build_object('resources','[]'::jsonb,'items',items,'gear_instance_ids',ids,'entitlement_ids','[]'::jsonb));
end;
$$;

-- The claim key and reward come from a server event. A request can only
-- consume an earned right belonging to its UID. Expired earned daily rights
-- are available to mail.claim using the very same row.
create function game.p1_record_task(p_uid uuid,period_key text,until_at timestamptz,task jsonb,r jsonb)
returns void language plpgsql set search_path=pg_catalog as $$
begin
 if exists(select 1 from jsonb_array_elements(coalesce(task->'reward'->'items','[]')) i
     where not (r->'items' ? (i->>'id'))) then return;end if;
 insert into game.local_reward_rights(uid,source_id,period_id,reward,expires,progress)
 values(p_uid,task->>'id',period_key,task->'reward',until_at,(task->>'threshold')::bigint) on conflict do nothing;
end;
$$;

-- Recompute the daily/weekly rights evidenced by the current fixture's
-- authoritative resource ledger. Exclude provisioning and reward credits.
create function game.p1_collection_rights() returns trigger language plpgsql set search_path=pg_catalog as $$
declare r jsonb; task jsonb; period_start timestamptz; period_end timestamptz; period_key text; done bigint; frequency text;
begin
 if new.ref_type not in ('tutorial_harvest','building_collect','tutorial_feed') then return new;end if;
 r:=game.farm_rules()->'p1';
 foreach frequency in array array['day','week'] loop
   period_start:=date_trunc(frequency,new.created_at at time zone 'UTC') at time zone 'UTC';
   period_end:=period_start+case frequency when 'day' then interval '24 hours' else interval '168 hours' end;
   period_key:=frequency||':'||to_char(period_start at time zone 'UTC','YYYY-MM-DD');
   for task in select value from jsonb_array_elements(case frequency when 'day' then r->'daily'->'tasks' else r->'weekly'->'milestones' end) loop
     if task->>'trigger' not in ('collect_any','collect_food','feed_food') then continue;end if;
     select case task->>'trigger' when 'collect_any' then count(distinct request_id) filter(where delta>0)
        when 'collect_food' then coalesce(sum(delta) filter(where delta>0 and resource='food'),0)
        else coalesce(-sum(delta) filter(where ref_type='tutorial_feed'),0) end into done
     from game.ledger_entries where uid=new.uid and created_at>=period_start and created_at<period_end
       and ref_type in ('tutorial_harvest','building_collect','tutorial_feed');
     if done>=(task->>'threshold')::int then perform game.p1_record_task(new.uid,period_key,period_end,task,r);end if;
   end loop;
 end loop;
 return new;
end;
$$;
create trigger p1_harvest_rights after insert on game.ledger_entries for each row execute function game.p1_collection_rights();

create function game.p1_daily_completion() returns trigger language plpgsql set search_path=pg_catalog as $$
declare r jsonb; monday date; days int; task jsonb; daily jsonb;
begin
 if new.period_id not like 'day:%' then return new;end if;
 r:=game.farm_rules()->'p1';daily:=r->'daily';
 if new.source_id<>daily->>'claim_all_id' then
   if (select count(*) from game.local_reward_rights q where q.uid=new.uid and q.period_id=new.period_id and
     exists(select 1 from jsonb_array_elements(daily->'tasks') t where t->>'id'=q.source_id))>=(daily->>'required_completed')::int then
     perform game.p1_record_task(new.uid,new.period_id,new.expires,jsonb_build_object('id',daily->>'claim_all_id',
       'threshold',daily->'required_completed','reward',daily->'claim_all'),r);
   end if;
 else
   monday:=date_trunc('week',substring(new.period_id from 5)::date::timestamp)::date;
   select count(*) into days from game.local_reward_rights where uid=new.uid and source_id=daily->>'claim_all_id'
     and period_id between 'day:'||monday::text and 'day:'||(monday+6)::text;
   for task in select value from jsonb_array_elements(r->'weekly'->'milestones') where value->>'trigger'='daily_complete' loop
     if days>=(task->>'threshold')::int then perform game.p1_record_task(new.uid,'week:'||monday::text,
       (monday+7)::timestamp at time zone 'UTC',task,r);end if;
   end loop;
 end if;
 return new;
end;
$$;
create trigger p1_completed_day after insert on game.local_reward_rights for each row execute function game.p1_daily_completion();

create table game.local_build_events(uid uuid references game.accounts,job_id uuid primary key,completed_at timestamptz not null);
alter table game.local_build_events enable row level security;
revoke all on game.local_build_events from public,anon,authenticated,service_role;
create function game.p1_completed_build() returns trigger language plpgsql set search_path=pg_catalog as $$
declare r jsonb:=game.farm_rules()->'p1'; start_day date; monday date; total int; task jsonb;
begin
 if old.ready_at>clock_timestamp() then return old;end if;
 insert into game.local_build_events values(old.uid,old.job_id,old.ready_at);
 start_day:=(old.ready_at at time zone 'UTC')::date;
 monday:=date_trunc('week',start_day::timestamp)::date;
 for task in select value from jsonb_array_elements(r->'daily'->'tasks') where value->>'trigger'='build_steps_or_pve_win' loop
   select count(*) into total from game.local_build_events where uid=old.uid and (completed_at at time zone 'UTC')::date=start_day;
   if total>=(task->>'threshold')::int then perform game.p1_record_task(old.uid,'day:'||start_day::text,
     (start_day+1)::timestamp at time zone 'UTC',task,r);end if;
 end loop;
 for task in select value from jsonb_array_elements(r->'weekly'->'milestones') where value->>'trigger'='build_steps_or_pve_win' loop
   select count(*) into total from game.local_build_events where uid=old.uid and (completed_at at time zone 'UTC')::date between monday and monday+6;
   if total>=(task->>'threshold')::int then perform game.p1_record_task(old.uid,'week:'||monday::text,
     (monday+7)::timestamp at time zone 'UTC',task,r);end if;
 end loop;
 return old;
end;
$$;
create trigger p1_build_event after delete on game.local_build_jobs for each row execute function game.p1_completed_build();

alter table game.local_tutorial add column leader_xp bigint not null default 0 check(leader_xp>=0);
create table game.local_reward_eggs(
 uid uuid references game.accounts,id uuid primary key default gen_random_uuid(),source_key text not null,
 species_id text not null, genome jsonb not null, rarity text not null, config bigint not null,
 created_at timestamptz not null default clock_timestamp(), parent_ids uuid[] not null default '{}',
 stored boolean not null, inbox_id uuid unique, unique(uid,source_key)
);
alter table game.local_reward_eggs enable row level security;
revoke all on game.local_reward_eggs from public,anon,authenticated,service_role;
create function game.p1_egg_space(p_uid uuid,r jsonb) returns boolean language sql stable set search_path=pg_catalog as $$
 select (select count(*) from game.local_reward_eggs where uid=p_uid and stored) <
 least((r->>'max_slots')::int,(r->>'base_slots')::int+((b->>'level')::int/(2))*(r->>'slots_per_two_nest_levels')::int)
 from game.local_tutorial t,lateral jsonb_array_elements(t.starter_buildings) b
 where t.uid=p_uid and b->>'def_id'='BLD_003' and t.completed=11
$$;

create function game.p1_lifetime_rights(p_uid uuid) returns void language plpgsql set search_path=pg_catalog as $$
declare r jsonb; task jsonb; progress jsonb; state game.local_tutorial%rowtype; hq int;
begin
 select * into strict state from game.local_tutorial where uid=p_uid;
 if state.completed<>11 then return;end if;
 r:=game.farm_rules()->'p1';
 select (v->>'level')::int into strict hq from jsonb_array_elements(state.starter_buildings) v where v->>'def_id'='BLD_001';
 select coalesce(jsonb_object_agg(k,total),'{}') into progress from (
   select case when ref_type='tutorial_feed' then 'feed_food' else 'collect_'||resource end k,sum(abs(delta)) total
   from game.ledger_entries where uid=p_uid and ref_type in ('tutorial_feed','tutorial_harvest','building_collect') group by 1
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

create function game.p1_quests(p_uid uuid,p_at timestamptz) returns jsonb language sql stable set search_path=pg_catalog as $$
 select coalesce(jsonb_agg(jsonb_build_object('quest_id',source_id,'period_id',period_id,'progress',progress,
 'claimed',claimed,'claimable',not claimed) order by period_id,source_id),'[]') from game.local_reward_rights
 where uid=p_uid and (expires is null or expires>p_at);
$$;

create function game.p1_claim(p_uid uuid,req uuid,ep text,p jsonb,r jsonb,at_time timestamptz)
returns jsonb language plpgsql set search_path=pg_catalog as $$
declare right_row game.local_reward_rights%rowtype; k text; v record; i jsonb; resources jsonb:='[]'::jsonb; items jsonb:='[]'::jsonb;
 egg game.local_reward_eggs%rowtype; species jsonb; room boolean; attachments jsonb:='[]'::jsonb;
begin
 if ep='mail.claim' then
   select * into egg from game.local_reward_eggs where uid=p_uid and inbox_id::text=p->>'entitlement_id';
   if found then
     if egg.stored then raise exception 'ALREADY_CLAIMED' using errcode='P1001';end if;
     if not game.p1_egg_space(p_uid,r->'egg_storage') then raise exception 'FEATURE_LOCKED' using errcode='P1001';end if;
     k:='egg:'||egg.inbox_id;
     if not game.claim_once(p_uid,req,k) then raise exception 'ALREADY_CLAIMED' using errcode='P1001';end if;
     update game.local_reward_eggs set stored=true where id=egg.id;
     return jsonb_build_object('claim_key',k,'grants',jsonb_build_object('resources',resources,'items',items,'gear_instance_ids','[]'::jsonb,'entitlement_ids',attachments));
   end if;
   select * into right_row from game.local_reward_rights where uid=p_uid and entitlement_id::text=p->>'entitlement_id'
    and expires<=at_time and period_id like 'day:%';
   if not found then raise exception 'NOT_OWNED' using errcode='P1001';end if;
 else
   select * into right_row from game.local_reward_rights where uid=p_uid and source_id=p->>'quest_id' and period_id=p->>'period_id';
   if not found then raise exception 'NOT_READY' using errcode='P1001';end if;
 end if;
 if right_row.claimed then raise exception 'ALREADY_CLAIMED' using errcode='P1001';end if;
 if ep='quest.claim' and right_row.expires<=at_time then raise exception 'NOT_READY' using errcode='P1001';end if;
 k:=right_row.period_id||':'||right_row.source_id;
 if not game.claim_once(p_uid,req,k) then raise exception 'ALREADY_CLAIMED' using errcode='P1001';end if;
 if right_row.reward ? 'leader_xp' then
   update game.local_tutorial set leader_xp=leader_xp+(right_row.reward->>'leader_xp')::bigint where uid=p_uid;
 end if;
 if right_row.reward ? 'egg_species_id' then
   species:=r->'species'->(right_row.reward->>'egg_species_id');
   if species is null then raise exception 'FEATURE_LOCKED' using errcode='P1001';end if;
   room:=game.p1_egg_space(p_uid,r->'egg_storage');
   insert into game.local_reward_eggs(uid,source_key,species_id,genome,rarity,config,stored,inbox_id)
    select p_uid,k,species->>'id',species->'genome_baseline',species->>'base_rarity',config_version,room,
      case when not room then gen_random_uuid() end from game.local_tutorial where uid=p_uid returning * into egg;
   if not room then attachments:=jsonb_build_array(egg.inbox_id);end if;
 end if;
 for v in select * from jsonb_each(right_row.reward-'items'-'leader_xp'-'egg_species_id') loop
   if v.key not in ('gold','food','wood','stone','crystal','diamond') then raise exception 'Unsupported grant' ;end if;
   perform game.wallet_post(p_uid,req,v.key,v.value::bigint,ep,k);
   resources:=resources||jsonb_build_array(jsonb_build_object('resource_id',v.key,'amount',v.value));
 end loop;
 for i in select * from jsonb_array_elements(coalesce(right_row.reward->'items','[]')) loop
   if not (r->'items' ? (i->>'id')) then raise exception 'FEATURE_LOCKED' using errcode='P1001';end if;
   insert into game.local_items values(p_uid,i->>'id',(i->>'qty')::bigint)
    on conflict(uid,item_id) do update set qty=game.local_items.qty+excluded.qty;
   items:=items||jsonb_build_array(jsonb_build_object('item_id',i->>'id','quantity',i->'qty'));
 end loop;
 update game.local_reward_rights set claimed=true where entitlement_id=right_row.entitlement_id;
 return jsonb_build_object('claim_key',k,'grants',jsonb_build_object('resources',resources,'items',items,
     'gear_instance_ids','[]'::jsonb,'entitlement_ids',attachments));
end;
$$;

create function game.p1_action(p_uid uuid,sess uuid,epoch bigint,req uuid,ep text,hash text,p_config bigint,expected bigint,p jsonb)
returns jsonb language plpgsql set search_path=pg_catalog as $$
declare adm jsonb; snap jsonb; r jsonb; result jsonb; rev bigint; state game.local_tutorial%rowtype;
 at_time timestamptz; preview boolean:=ep in ('craft.preview','gear.enhance_preview'); err text; ready boolean;
 reserved_dragon text; busy boolean; reservations regclass:=to_regclass('game.local_battle_reservations');
begin
 perform game.require_session(p_uid,sess,epoch);
 at_time:=date_trunc('milliseconds',clock_timestamp());
 select * into strict state from game.local_tutorial where uid=p_uid;
 ready:=state.completed=11 and state.fixture_region_until>at_time and exists(select 1 from game.local_starter_dragons d
   where d.uid=p_uid and game.projection_ready(p_uid,p_config,d.evaluated_at) and
   extract(epoch from at_time-d.born_at)<=(game.founder_rules()->>'local_idle_limit_seconds')::int);
 if preview then
   if state.config_version<>p_config then raise exception 'VERSION_MISMATCH' using errcode='P0001';end if;
   if not ready then return '{"status":"blocked"}'::jsonb;end if;
 else
   adm:=game.admit_sync(p_uid,sess,epoch,req,ep,hash,p_config,expected,state.config_version,ready);
   if adm->>'status'='receipt' then return adm->'receipt';end if;
   if adm->>'status'<>'admitted' then return adm;end if;
 end if;
 r:=game.farm_rules()->'p1';
 snap:=game.early_tutorial_snapshot(p_uid,at_time);rev:=(snap->>'revision')::bigint;
 begin
   if not preview and reservations is not null then
     reserved_dragon:=p->>'dragon_id';
     if ep='gear.enhance' then
       select dragon_id::text into reserved_dragon from game.local_gear where uid=p_uid and id::text=p->>'gear_id';
     end if;
     if reserved_dragon is not null then
       execute format('select exists(select 1 from %s where uid=$1 and dragon_id::text=$2)',reservations) into busy using p_uid,reserved_dragon;
       if busy then raise exception 'BUSY' using errcode='P1001';end if;
     end if;
   end if;
   if ep in ('skill.learn','skill.upgrade','skill.equip') then result:=game.p1_skill(p_uid,ep,p,r);
   elsif ep in ('gear.equip','gear.unequip') then result:=game.p1_equip(p_uid,ep,p,r);
   elsif ep in ('quest.claim','mail.claim') then result:=game.p1_claim(p_uid,req,ep,p,r,at_time);
   elsif ep in ('craft.preview','craft.commit','gear.enhance_preview','gear.enhance') then
     result:=game.p1_spend(p_uid,epoch,req,ep,p,r,snap,p_config,rev);
   else raise exception 'Unsupported inventory command';end if;
 exception when sqlstate 'P1001' then err:=sqlerrm;
 end;
 if preview then
   result:=case when err is null then jsonb_build_object('status','ok','result',result)
     else jsonb_build_object('status','rejected','error_code',err,'error_params','{}'::jsonb) end;
   return result||jsonb_build_object('revision',rev,'server_time',game.wire_time(at_time));
 end if;
 if err is not null then return game.finish_sync(p_uid,sess,epoch,req,'rejected',null,err,'{}');end if;
 perform game.local_farm_journal(p_uid,p_config,at_time);
 return game.finish_sync(p_uid,sess,epoch,req,'committed',result,null,null);
end;
$$;
revoke all on all functions in schema game from public,anon,authenticated,service_role;
commit;
