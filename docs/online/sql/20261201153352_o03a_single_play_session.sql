
create table dravio_private.play_session (
 user_id uuid primary key references auth.users(id) on delete cascade,
 session_id uuid,
 generation bigint not null check (generation between 1 and 9007199254740991),
 changed_at timestamptz not null default clock_timestamp()
);
alter table dravio_private.play_session enable row level security;
revoke all on dravio_private.play_session from public, anon, authenticated;
create function dravio_private.verified_play_session() returns uuid
language plpgsql security definer set search_path='' as $$
declare sid uuid; uid uuid:=auth.uid();
begin
 if uid is null or coalesce(auth.jwt()->>'session_id','') !~* '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' then
   raise exception 'valid session required' using errcode='42501';
 end if;
 sid:=(auth.jwt()->>'session_id')::uuid;
 if not exists(select 1 from auth.sessions s where s.id=sid and s.user_id=uid) then
   raise exception 'session revoked' using errcode='42501';
 end if;
 return sid;
end $$;
create function dravio_private.play_session_command(p_action text,p_expected bigint) returns jsonb
language plpgsql security definer set search_path='' as $$
declare uid uuid:=auth.uid(); sid uuid:=dravio_private.verified_play_session(); r dravio_private.play_session%rowtype; present boolean;
begin
 if p_action is null or p_action not in ('status','claim','release') or (p_action<>'status' and (p_expected is null or p_expected<0 or p_expected>=9007199254740991)) then
   return jsonb_build_object('status','invalid');
 end if;
 perform pg_advisory_xact_lock(hashtextextended('dravio-play:'||uid::text,0));
 select * into r from dravio_private.play_session where user_id=uid;
 present:=found;
 if p_action='status' then
   return jsonb_build_object('status',case when not present or r.session_id is null then 'available' when r.session_id=sid then 'active' else 'occupied' end,'generation',coalesce(r.generation,0));
 end if;
 if p_action='claim' and present and r.session_id=sid then
   return jsonb_build_object('status','active','generation',r.generation);
 end if;
 if p_expected<>coalesce(r.generation,0) then
   return jsonb_build_object('status','conflict','generation',coalesce(r.generation,0));
 end if;
 if p_action='release' then
   if not present or r.session_id is distinct from sid then
     return jsonb_build_object('status','not_owner','generation',coalesce(r.generation,0));
   end if;
   update dravio_private.play_session set session_id=null,generation=generation+1,changed_at=clock_timestamp() where user_id=uid returning * into r;
   return jsonb_build_object('status','released','generation',r.generation);
 end if;
 insert into dravio_private.play_session(user_id,session_id,generation) values(uid,sid,1)
 on conflict(user_id) do update set session_id=excluded.session_id,generation=play_session.generation+1,changed_at=clock_timestamp() returning * into r;
 return jsonb_build_object('status','active','generation',r.generation);
end $$;
-- Existing accounts remain compatible until first claim. Once enrolled, writes
-- require the current session. The same per-account lock serializes takeover and writes.
create function dravio_private.play_write_allowed() returns boolean
language plpgsql security definer set search_path='' as $$
declare uid uuid:=auth.uid(); sid uuid; holder uuid;
begin
 if uid is null then raise exception 'authentication required' using errcode='42501'; end if;
 perform pg_advisory_xact_lock(hashtextextended('dravio-play:'||uid::text,0));
 select session_id into holder from dravio_private.play_session where user_id=uid;
 if not found then return true; end if;
 sid:=dravio_private.verified_play_session();
 return holder is not null and holder=sid;
end $$;
revoke all on function dravio_private.verified_play_session() from public,anon,authenticated;
revoke all on function dravio_private.play_write_allowed() from public,anon,authenticated;
revoke all on function dravio_private.play_session_command(text,bigint) from public,anon,authenticated;
grant execute on function dravio_private.play_session_command(text,bigint) to authenticated;
create function public.dravio_play_status() returns jsonb language sql set search_path='' as $$select dravio_private.play_session_command('status',null)$$;
create function public.dravio_play_claim(p_expected bigint) returns jsonb language sql set search_path='' as $$select dravio_private.play_session_command('claim',p_expected)$$;
create function public.dravio_play_release(p_expected bigint) returns jsonb language sql set search_path='' as $$select dravio_private.play_session_command('release',p_expected)$$;
revoke all on function public.dravio_play_status(),public.dravio_play_claim(bigint),public.dravio_play_release(bigint) from public,anon,authenticated;
grant execute on function public.dravio_play_status(),public.dravio_play_claim(bigint),public.dravio_play_release(bigint) to authenticated;
-- Patch only the two existing write functions, retaining signatures and ACLs.
do $$
declare sig regprocedure; def text; marker text:='  if p_expected is null'; newdef text;
begin
 foreach sig in array array['dravio_private.idle_collect(bigint,uuid)'::regprocedure,'dravio_private.write_backup(bigint,uuid,text)'::regprocedure] loop
   def:=pg_get_functiondef(sig);
   if strpos(def,marker)=0 then raise exception 'unexpected function body: %',sig; end if;
   newdef:=replace(def,marker,'  if not dravio_private.play_write_allowed() then return jsonb_build_object(''status'',''session_conflict''); end if;'||chr(10)||marker);
   execute newdef;
 end loop;
end $$;
