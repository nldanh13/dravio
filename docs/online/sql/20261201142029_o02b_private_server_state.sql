-- Durable aggregate store for the C# core. Trusted server only, no game-client RPC.
-- Apply only after O01. This remains separate from the O02a unpopulated SQL pilot.

create table dravio_private.server_account_state(
    user_id uuid primary key references auth.users(id) on delete cascade,
    revision bigint not null check(revision between 0 and 9007199254740991),
    record jsonb not null check(jsonb_typeof(record)='object'
        and record ? 'Revision' and record->>'Revision'=revision::text
        and jsonb_typeof(record->'Snapshot')='string'
        and jsonb_typeof(record->'Ledger')='object'
        and octet_length(record::text)<=16777216),
    updated_at timestamptz not null default now()
);
alter table dravio_private.server_account_state enable row level security;
revoke all on dravio_private.server_account_state from public,anon,authenticated,service_role;
grant usage on schema dravio_private to service_role;
grant select,insert,update on dravio_private.server_account_state to service_role;

-- SECURITY INVOKER. Service role has BYPASSRLS; it must never be in Unity.
-- A least-privilege worker role may instead be provisioned with narrowly scoped grants/policy.
create function dravio_private.server_record_read(p_user uuid)
returns text language sql stable security invoker set search_path='' as $$
    select record::text from dravio_private.server_account_state where user_id=p_user;
$$;
create function dravio_private.server_record_create(p_user uuid,p_record jsonb)
returns boolean language plpgsql security invoker set search_path='' as $$
begin
    if p_user is null or p_record is null or p_record->>'Revision' is distinct from '0' then
        raise exception 'invalid initial record' using errcode='22023';
    end if;
    insert into dravio_private.server_account_state(user_id,revision,record)
    values(p_user,0,p_record) on conflict(user_id) do nothing;
    return found;
end;
$$;
create function dravio_private.server_record_cas(p_user uuid,p_expected bigint,p_record jsonb)
returns boolean language plpgsql security invoker set search_path='' as $$
begin
    if p_user is null or p_expected is null or p_expected<0 or p_expected>=9007199254740991
        or p_record is null or p_record->>'Revision' is distinct from (p_expected+1)::text then
        raise exception 'invalid successor record' using errcode='22023';
    end if;
    update dravio_private.server_account_state
        set revision=p_expected+1,record=p_record,updated_at=now()
        where user_id=p_user and revision=p_expected;
    return found;
end;
$$;
revoke all on function dravio_private.server_record_read(uuid),dravio_private.server_record_create(uuid,jsonb),dravio_private.server_record_cas(uuid,bigint,jsonb) from public,anon,authenticated,service_role;
grant execute on function dravio_private.server_record_read(uuid),dravio_private.server_record_create(uuid,jsonb),dravio_private.server_record_cas(uuid,bigint,jsonb) to service_role;
