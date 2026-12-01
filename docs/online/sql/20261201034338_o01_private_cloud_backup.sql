-- O01 private, UNTRUSTED personal backup only. Apply once in a dedicated Dravio staging project.
-- No direct writes from API clients. No use for currency, rewards, public profile or PvP.

create schema dravio_private;
revoke all on schema dravio_private from public, anon, authenticated;
grant usage on schema dravio_private to authenticated;

create table public.dravio_cloud_backups (
  user_id uuid primary key references auth.users(id) on delete cascade,
  revision bigint not null check (revision between 1 and 9007199254740991),
  payload text not null check (octet_length(payload) between 1 and 5242880),
  last_request uuid not null,
  updated_at timestamptz not null default now()
);
alter table public.dravio_cloud_backups enable row level security;
revoke all on public.dravio_cloud_backups from public, anon, authenticated;
grant select (user_id, revision, payload, updated_at) on public.dravio_cloud_backups to authenticated;
create policy dravio_read_own on public.dravio_cloud_backups for select to authenticated
  using ((select auth.uid()) = user_id);

-- Deliberate privilege boundary: private function owns the atomic write; no direct table write grants.
-- Never expose dravio_private in Data API schemas. All callers are scoped by trusted JWT identity.
create function dravio_private.write_backup(p_expected bigint, p_request uuid, p_payload text)
returns jsonb language plpgsql security definer set search_path = '' as $$
declare
  uid uuid := auth.uid();
  current_row public.dravio_cloud_backups%rowtype;
  envelope jsonb;
begin
  if uid is null then raise exception 'authentication required' using errcode = '42501'; end if;
  if p_expected is null or p_expected < 0 or p_expected >= 9007199254740991
     or p_request is null or p_payload is null or octet_length(p_payload) not between 1 and 5242880 then
    return jsonb_build_object('status','invalid','revision',0);
  end if;
  begin
    envelope := p_payload::jsonb;
  exception when invalid_text_representation or numeric_value_out_of_range then
    return jsonb_build_object('status','invalid','revision',0);
  end;
  -- Lightweight envelope check, NOT a validation of economic state or a signature.
  if jsonb_typeof(envelope) is distinct from 'object'
    or envelope->>'format' is distinct from 'dravio-save'
    or jsonb_typeof(envelope->'state') is distinct from 'object'
    or jsonb_typeof(envelope->'schemaVersion') is distinct from 'number'
    or coalesce(envelope->>'checksum','') !~ '^[0-9a-f]{64}$' then
    return jsonb_build_object('status','invalid','revision',0);
  end if;
  if p_expected = 0 then
    insert into public.dravio_cloud_backups(user_id,revision,payload,last_request)
    values(uid,1,p_payload,p_request) on conflict(user_id) do nothing;
    if found then return jsonb_build_object('status','saved','revision',1); end if;
  end if;
  select * into current_row from public.dravio_cloud_backups where user_id=uid for update;
  if not found then return jsonb_build_object('status','conflict','revision',0); end if;
  if current_row.last_request=p_request then
    if current_row.payload=p_payload and current_row.revision=p_expected+1 then
      return jsonb_build_object('status','saved','revision',current_row.revision);
    end if;
    return jsonb_build_object('status','conflict','revision',current_row.revision);
  end if;
  if current_row.revision<>p_expected then
    return jsonb_build_object('status','conflict','revision',current_row.revision);
  end if;
  update public.dravio_cloud_backups set revision=revision+1,payload=p_payload,last_request=p_request,updated_at=now()
    where user_id=uid;
  return jsonb_build_object('status','saved','revision',p_expected+1);
end;
$$;
revoke all on function dravio_private.write_backup(bigint,uuid,text) from public, anon, authenticated;
grant execute on function dravio_private.write_backup(bigint,uuid,text) to authenticated;
create function public.dravio_write_backup(p_expected bigint,p_request uuid,p_payload text)
returns jsonb language sql security invoker set search_path = '' as $$
  select dravio_private.write_backup(p_expected,p_request,p_payload);
$$;
revoke all on function public.dravio_write_backup(bigint,uuid,text) from public, anon, authenticated;
grant execute on function public.dravio_write_backup(bigint,uuid,text) to authenticated;
