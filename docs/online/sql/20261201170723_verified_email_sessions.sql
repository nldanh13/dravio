
create or replace function dravio_private.verified_play_session() returns uuid
language plpgsql security definer set search_path='' as $$
declare sid uuid; uid uuid:=auth.uid(); t timestamptz:=clock_timestamp();
begin
 if uid is null or coalesce(auth.jwt()->>'session_id','') !~* '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' then
   raise exception 'valid session required' using errcode='42501';
 end if;
 sid:=(auth.jwt()->>'session_id')::uuid;
 if not exists(select 1 from auth.sessions s join auth.users u on u.id=s.user_id
 where s.id=sid and s.user_id=uid and (s.not_after is null or s.not_after>t)
 and u.email_confirmed_at is not null and not coalesce(u.is_anonymous,false)
 and (u.banned_until is null or u.banned_until<=t)) then
   raise exception 'verified account session required' using errcode='42501';
 end if;
 return sid;
end $$;
-- A revoked/expired previous device is no longer an occupied play slot.
do $$
declare def text; prev text;
begin
 def:=pg_get_functiondef('dravio_private.play_session_command(text,bigint)'::regprocedure); prev:=def;
 def:=replace(def,'not present or r.session_id is null then ''available''','not present or r.session_id is null or not exists(select 1 from auth.sessions s where s.id=r.session_id and s.user_id=uid and (s.not_after is null or s.not_after>clock_timestamp())) then ''available''');
 if def=prev then raise exception 'status marker missing'; end if;
 execute def;
end $$;
revoke all on function dravio_private.verified_play_session() from public,anon,authenticated;
