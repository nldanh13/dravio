
create function dravio_private.online_open(p_generation bigint) returns jsonb
language plpgsql security definer set search_path='' as $$
declare uid uuid:=auth.uid(); now_ms bigint;
begin
 if not dravio_private.cloud_session_guard(p_generation) then return jsonb_build_object('status','session_conflict'); end if;
 now_ms:=floor(extract(epoch from clock_timestamp())*1000)::bigint;
 -- Fixed pilot values; no input from the browser. Only seed a newly created wallet.
 insert into dravio_private.idle_wallet(user_id,gold_micro,revision) values(uid,150000000,0) on conflict(user_id) do nothing;
 if found then
   insert into dravio_private.idle_habitat(user_id,habitat_id,rate_micro_per_sec,cap_micro,stored_micro,remainder,settled_ms)
   values(uid,'starter-pilot',25000,810000000,0,0,now_ms);
 end if;
 return dravio_private.idle_read();
end $$;
create function dravio_private.online_collect(p_generation bigint,p_expected bigint,p_request uuid) returns jsonb
language plpgsql security definer set search_path='' as $$
begin
 if not dravio_private.cloud_session_guard(p_generation) then return jsonb_build_object('status','session_conflict'); end if;
 return dravio_private.idle_collect(p_expected,p_request);
end $$;
revoke all on function dravio_private.online_open(bigint),dravio_private.online_collect(bigint,bigint,uuid) from public,anon,authenticated;
grant execute on function dravio_private.online_open(bigint),dravio_private.online_collect(bigint,bigint,uuid) to authenticated;
create function public.dravio_online_open(p_generation bigint) returns jsonb language sql set search_path='' as $$select dravio_private.online_open(p_generation)$$;
create function public.dravio_online_collect(p_generation bigint,p_expected bigint,p_request uuid) returns jsonb language sql set search_path='' as $$select dravio_private.online_collect(p_generation,p_expected,p_request)$$;
revoke all on function public.dravio_online_open(bigint),public.dravio_online_collect(bigint,bigint,uuid) from public,anon,authenticated;
grant execute on function public.dravio_online_open(bigint),public.dravio_online_collect(bigint,bigint,uuid) to authenticated;
-- Old un-fenced public collector is no longer an online-game command.
revoke execute on function public.dravio_idle_collect(bigint,uuid) from public,anon,authenticated;
revoke execute on function dravio_private.idle_collect(bigint,uuid) from public,anon,authenticated;
