-- Disposable local fixture only. The request provides no targets, quantities
-- or production clock. Never call the single-building command in a loop.
begin;
create function game.run_local_collect_all(p_uid uuid,p_session uuid,p_epoch bigint,p_request uuid,
 p_endpoint text,p_hash text,p_config bigint,p_expected bigint,p_payload jsonb)
returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare
 s game.local_tutorial%rowtype; d game.local_starter_dragons%rowtype;
 admission jsonb; at_time timestamptz; r jsonb; item record;
 entries jsonb:='[]'::jsonb; wallet_delta jsonb;
begin
 if p_endpoint is distinct from 'building.collect_all' or p_payload is distinct from '{}'::jsonb
    or p_expected is null then
  raise exception 'Invalid collect-all command' using errcode='22023';
 end if;
 -- require_session holds the account lock through COMMIT. Recover an existing
 -- terminal receipt before inspecting new work or advancing any watermarks.
 perform game.require_session(p_uid,p_session,p_epoch);
 select * into strict s from game.local_tutorial where uid=p_uid;
 select * into d from game.local_starter_dragons where uid=p_uid;
 at_time:=date_trunc('milliseconds',clock_timestamp());
 admission:=game.admit_sync(p_uid,p_session,p_epoch,p_request,p_endpoint,p_hash,p_config,p_expected,s.config_version,
    s.fixture_region_until>at_time and (s.completed<>11 or
       (d.dragon_id is not null and game.projection_ready(p_uid,p_config,d.evaluated_at))));
 if admission->>'status'='receipt' then return admission->'receipt'; end if;
 if admission->>'status'<>'admitted' then return admission; end if;
 if s.completed<>11 or extract(epoch from at_time-d.born_at)>(game.founder_rules()->>'local_idle_limit_seconds')::int then
  return game.finish_sync(p_uid,p_session,p_epoch,p_request,'rejected',null,'FEATURE_LOCKED','{}');
 end if;

 -- Complete each job at its deadline before advancing the starter farm. Its
 -- first upgrade transfers the production clock to local_producers. The old
 -- tutorial row remains for identity and must never pay out a second time.
 perform game.settle_builds(p_uid,at_time);
 perform game.settle_local_farm_idle(p_uid,at_time);
 r:=game.farm_rules();
 for item in
  select * from (
   select p.building_id, r->'build_defs'->p.def_id->>'produces' as resource_id,
          p.buffer as qty, false as starter
    from game.local_producers p where p.uid=p_uid and p.buffer>0
   union all
   select f.building_id::text,'food',f.buffer_amount,true
    from game.local_tutorial_farms f where f.uid=p_uid and f.buffer_amount>0
     and not exists(select 1 from game.local_producers p where p.uid=f.uid and p.building_id=f.building_id::text)
  ) sources order by building_id collate "C"
 loop
  if item.starter then
   update game.local_tutorial_farms set buffer_amount=0 where uid=p_uid and building_id::text=item.building_id;
  else
   update game.local_producers set buffer=0 where uid=p_uid and building_id=item.building_id;
  end if;
  -- Keep one ledger line per source. Collection milestones sum by resource,
  -- while daily collection actions count distinct request IDs.
  perform game.wallet_post(p_uid,p_request,item.resource_id,item.qty,'building_collect',item.building_id);
  entries:=entries||jsonb_build_array(jsonb_build_object(
    'building_id',item.building_id,'resource_id',item.resource_id,'collected',item.qty));
 end loop;
 select coalesce(jsonb_agg(jsonb_build_object('resource_id',resource,'amount',amount)
   order by resource collate "C"),'[]'::jsonb) into wallet_delta
 from (select resource,sum(delta) as amount from game.ledger_entries
       where uid=p_uid and request_id=p_request group by resource) totals;
 -- A valid empty harvest has the same shape and checkpoint semantics as
 -- building.collect. Do not reset fractional clocks, mint rewards or replay.
 perform game.local_farm_journal(p_uid,p_config,at_time);
 return game.finish_sync(p_uid,p_session,p_epoch,p_request,'committed',
   jsonb_build_object('entries',entries,'wallet_delta',wallet_delta),null,null);
end;
$$;
revoke all on function game.run_local_collect_all(uuid,uuid,bigint,uuid,text,text,bigint,bigint,jsonb)
 from public,anon,authenticated,service_role;
commit;
