-- Optional read projection for the disposable manual-care fixture. Keep every
-- earned row (including history) and show the next unfinished lifetime target
-- in each playable chain. A read never calls p1_record_task or p1_claim.
create or replace function game.p1_quests(p_uid uuid,p_at timestamptz)
returns jsonb language sql stable security invoker set search_path=pg_catalog as $$
 with earned as materialized (
   select source_id,period_id,progress,claimed from game.local_reward_rights
   where uid=p_uid and (expires is null or expires>p_at)
 ), island as (
   select starter_buildings from game.local_tutorial where uid=p_uid and completed=11
 ), totals as (
   -- Same events as 014 p1_lifetime_rights, including activity before unlock.
   -- Never count balances, reservations, grants or pending build jobs.
   select case when ref_type in ('tutorial_feed','dragon_feed') then 'feed_food' else 'collect_'||resource end as event_id,
          sum(abs(delta))::bigint as amount
   from game.ledger_entries where uid=p_uid and ref_type in ('tutorial_feed','dragon_feed','tutorial_harvest','building_collect')
   group by 1
   union all
   select 'hq_level',(b->>'level')::bigint from island, lateral jsonb_array_elements(starter_buildings) b
   where b->>'def_id'='BLD_001'
   union all
   select 'build_steps',(select count(*) from game.local_build_events where uid=p_uid)
                       +(select count(*) from game.local_tutorial_farms where uid=p_uid)
 ), visible as (
   select source_id,period_id,progress,claimed,not claimed as claimable from earned
   union all
   select q.key,'lifetime',coalesce(t.amount,0),false,false
   from island cross join jsonb_each(game.farm_rules()->'p1'->'quests') q
   left join totals t on t.event_id=q.value->>'progress_event_id'
   where q.value->>'progress_event_id' in ('hq_level','collect_gold','collect_food','collect_wood','collect_stone','feed_food','build_steps')
     and q.value->'unlock_requirements'='{"tutorial_done":true,"feature":"P1"}'::jsonb
     and (q.value->>'previous_milestone_id' is null or exists (
       select 1 from earned e where e.period_id='lifetime' and e.source_id=q.value->>'previous_milestone_id' and e.claimed))
     and not exists (select 1 from earned e where e.period_id='lifetime' and e.source_id=q.key)
     and coalesce(t.amount,0)<(q.value->>'threshold')::bigint
 )
 select coalesce(jsonb_agg(jsonb_build_object('quest_id',source_id,'period_id',period_id,'progress',progress,
   'claimed',claimed,'claimable',claimable) order by period_id,source_id),'[]'::jsonb) from visible;
$$;
