-- Caller owns the transaction and verifies the disposable Docker project.
do $renew$
declare
 actor uuid;
 deadline timestamptz;
 at_time timestamptz;
begin
 lock table game.local_tutorial in share row exclusive mode;
 select uid into strict actor from game.local_tutorial;
 perform game.lock_active_account(actor);
 at_time:=clock_timestamp();
 if not exists(select from game.local_tutorial where uid=actor and completed=11
    and config_version=1 and fixture_region_until<=at_time)
    or exists(select from game.request_registry where state='pending') then
  raise exception 'Renewal not admitted';
 end if;
 select least(at_time+interval '2 hours',born_at+make_interval(secs=>(game.founder_rules()->>'local_idle_limit_seconds')::integer))
 into strict deadline from game.local_starter_dragons where uid=actor;
 if deadline<=at_time then raise exception 'History expired'; end if;
 -- Use the current history validator without persisting its settlement.
 begin
  perform game.settle_local_founder_idle(actor,at_time);
  raise exception 'Discard probe' using errcode='PZ092';
 exception when sqlstate 'PZ092' then null;
 end;
 update game.local_tutorial set fixture_region_until=deadline where uid=actor;
end;
$renew$;
