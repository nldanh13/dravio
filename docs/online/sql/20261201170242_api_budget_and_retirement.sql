
-- One fixed-window counter per account/bucket. No history table or per-request log.
create table dravio_private.api_budget (
 user_id uuid not null references auth.users(id) on delete cascade,
 bucket text not null check(bucket in ('read','command','session')),
 window_at timestamptz not null,
 hits integer not null check(hits between 1 and 30),
 primary key(user_id,bucket)
);
alter table dravio_private.api_budget enable row level security;
revoke all on dravio_private.api_budget from public,anon,authenticated;
create function dravio_private.consume_api_budget(p_bucket text) returns void
language plpgsql set search_path='' as $$
declare uid uuid:=auth.uid(); t timestamptz; lim integer; used integer;
begin
 perform dravio_private.verified_play_session();
 lim:=case p_bucket when 'read' then 30 when 'command' then 20 when 'session' then 12 else null end;
 if lim is null then raise exception 'invalid budget'; end if;
 -- Same lock order as gameplay; take the server time after acquiring it.
 perform pg_advisory_xact_lock(hashtextextended('dravio-play:'||uid::text,0));
 t:=clock_timestamp();
 insert into dravio_private.api_budget as b(user_id,bucket,window_at,hits) values(uid,p_bucket,t,1)
 on conflict(user_id,bucket) do update
 set window_at=case when b.window_at<=t-interval '10 seconds' then t else b.window_at end,
 hits=case when b.window_at<=t-interval '10 seconds' then 1 else b.hits+1 end
 where b.window_at<=t-interval '10 seconds' or b.hits<lim
 returning hits into used;
 if not found then raise exception 'rate limited' using errcode='PT429'; end if;
end $$;
revoke all on function dravio_private.consume_api_budget(text) from public,anon,authenticated;
-- Patch the only current private entry points; nested legacy implementation calls are not counted again.
do $$
declare s record; def text; marker text:=chr(10)||'begin'||chr(10);
begin
 for s in select * from (values
 ('dravio_private.world_open_v5(bigint)'::regprocedure,'read'),
 ('dravio_private.play_session_command(text,bigint)'::regprocedure,'session'),
 ('dravio_private.online_collect(bigint,bigint,uuid)'::regprocedure,'command'),
 ('dravio_private.dragon_rename(bigint,uuid,bigint,uuid,text)'::regprocedure,'command'),
 ('dravio_private.dragon_care(bigint,uuid,bigint,uuid,text)'::regprocedure,'command'),
 ('dravio_private.dragon_place(bigint,uuid,bigint,uuid,text,boolean)'::regprocedure,'command'),
 ('dravio_private.origin_action(bigint,text,text)'::regprocedure,'command'),
 ('dravio_private.starter_egg_buy(bigint,bigint,uuid)'::regprocedure,'command'),
 ('dravio_private.starter_egg_claim(bigint,uuid,uuid,text)'::regprocedure,'command'),
 ('dravio_private.breed_start(bigint,uuid,uuid,bigint,uuid)'::regprocedure,'command'),
 ('dravio_private.breed_claim(bigint,uuid,uuid,text)'::regprocedure,'command')
 ) v(sig,bucket) loop
  def:=pg_get_functiondef(s.sig);
  if strpos(def,marker)=0 then raise exception 'unexpected entrypoint body: %',s.sig; end if;
  -- Insert only at the first BEGIN, not nested blocks.
  execute overlay(def placing marker||format(' perform dravio_private.consume_api_budget(%L);',s.bucket)||chr(10) from strpos(def,marker) for length(marker));
 end loop;
end $$;
-- Obsolete pilot and manual-backup API grants are retired, not data deleted.
revoke execute on function public.dravio_cloud_read(bigint), public.dravio_cloud_write(bigint,bigint,uuid,text),public.dravio_write_backup(bigint,uuid,text),public.dravio_idle_read(),public.dravio_idle_collect(bigint,uuid),public.dravio_online_open(bigint),public.dravio_world_open(bigint),public.dravio_world_open_v2(bigint),public.dravio_world_open_v3(bigint),public.dravio_world_open_v4(bigint) from public,anon,authenticated;
revoke execute on function dravio_private.cloud_read(bigint),dravio_private.cloud_write(bigint,bigint,uuid,text),dravio_private.write_backup(bigint,uuid,text),dravio_private.idle_read(),dravio_private.idle_collect(bigint,uuid),dravio_private.online_open(bigint),dravio_private.world_open(bigint),dravio_private.world_open_v2(bigint),dravio_private.world_open_v3(bigint),dravio_private.world_open_v4(bigint) from public,anon,authenticated;
