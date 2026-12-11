-- Disposable cross-language lifecycle ONLY. No actual engine, roster or grants.
-- Installed solely by VS1 --battle-e2e. Never expose through Supabase RPC.
begin;
create function game.local_battle_http_fixture(
 p_uid uuid,p_session uuid,p_epoch bigint,p_request uuid,p_hash text,p_config bigint,
 p_expected bigint,p_team uuid[],p_payload jsonb,p_checksum text
) returns jsonb language plpgsql security invoker set search_path=pg_catalog as $$
declare a game.accounts%rowtype; v bigint; response jsonb;
begin
 perform game.require_session(p_uid,p_session,p_epoch);
 select * into a from game.accounts where uid=p_uid;
 select config_version into v from game.local_tutorial where uid=p_uid and fixture_region_until>clock_timestamp();
 -- The roster is synthetic, never populated by normal Editor provisioning.
 if v is null or not exists(select 1 from game.local_battle_fixture_roster where uid=p_uid)
 then raise exception 'Local fixture denied' using errcode='P0001'; end if;
 -- Explicit candidate only: new admissions require exact supplied revision.
 -- Existing request replay must be checked before revision/config admission.
 if not exists(select 1 from game.request_registry where uid=p_uid and request_id=p_request)
   and p_expected is distinct from a.revision
 then return jsonb_build_object('status','blocked'); end if;
 response:=game.local_battle_prepare_fixture(p_uid,p_session,p_epoch,p_request,p_hash,p_config,v,true,
   p_team,jsonb_build_object('fixture',true,'selection',p_payload),'lifecycle-only-v1',p_checksum);
 if response->>'status' in ('prepared','pending') then
   return jsonb_build_object('request_id',p_request,'status','pending','battle_id',response->'battle_id','retry_after_ms',1000);
 elsif response->>'status'='busy' then
   return jsonb_build_object('request_id',p_request,'status','rejected','error_code','BATTLE_BUSY',
     'error_params','{}'::jsonb,'revision',a.revision,
     'server_time',to_char(clock_timestamp() at time zone 'UTC','YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'));
 elsif response->>'status'='receipt' then
   return response->'receipt';
 end if;
 return jsonb_build_object('status','blocked');
end;
$$;
revoke all on function game.local_battle_http_fixture(uuid,uuid,bigint,uuid,text,bigint,bigint,uuid[],jsonb,text)
 from public,anon,authenticated,service_role;
commit;
