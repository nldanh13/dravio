
create function dravio_private.cloud_session_guard(p_generation bigint) returns boolean
language plpgsql security definer set search_path='' as $$
declare uid uuid:=auth.uid(); sid uuid:=dravio_private.verified_play_session();
begin
 perform pg_advisory_xact_lock(hashtextextended('dravio-play:'||uid::text,0));
 return exists(select 1 from dravio_private.play_session where user_id=uid and session_id=sid and generation=p_generation);
end $$;
create function dravio_private.cloud_read(p_generation bigint) returns jsonb
language plpgsql security definer set search_path='' as $$
declare b public.dravio_cloud_backups%rowtype;
begin
 if not dravio_private.cloud_session_guard(p_generation) then return jsonb_build_object('status','session_conflict'); end if;
 select * into b from public.dravio_cloud_backups where user_id=auth.uid();
 if not found then return jsonb_build_object('status','empty','revision',0); end if;
 return jsonb_build_object('status','ready','revision',b.revision,'payload',b.payload);
end $$;
create function dravio_private.cloud_write(p_generation bigint,p_expected bigint,p_request uuid,p_payload text) returns jsonb
language plpgsql security definer set search_path='' as $$
begin
 if not dravio_private.cloud_session_guard(p_generation) then return jsonb_build_object('status','session_conflict'); end if;
 return dravio_private.write_backup(p_expected,p_request,p_payload);
end $$;
revoke all on function dravio_private.cloud_session_guard(bigint),dravio_private.cloud_read(bigint),dravio_private.cloud_write(bigint,bigint,uuid,text) from public,anon,authenticated;
grant execute on function dravio_private.cloud_read(bigint),dravio_private.cloud_write(bigint,bigint,uuid,text) to authenticated;
create function public.dravio_cloud_read(p_generation bigint) returns jsonb language sql set search_path='' as $$select dravio_private.cloud_read(p_generation)$$;
create function public.dravio_cloud_write(p_generation bigint,p_expected bigint,p_request uuid,p_payload text) returns jsonb language sql set search_path='' as $$select dravio_private.cloud_write(p_generation,p_expected,p_request,p_payload)$$;
revoke all on function public.dravio_cloud_read(bigint),public.dravio_cloud_write(bigint,bigint,uuid,text) from public,anon,authenticated;
grant execute on function public.dravio_cloud_read(bigint),public.dravio_cloud_write(bigint,bigint,uuid,text) to authenticated;
