-- VS1-A schema candidate. Local disposable database only; no gameplay RPCs.
-- D23.05–.07, .10, .15–.18, .38–.39; BATTLE_TX_V1 shared registry.
begin;
create schema game;
revoke all on schema game from public, anon, authenticated, service_role;
alter default privileges in schema game revoke all on tables from public, anon, authenticated, service_role;
alter default privileges in schema game revoke all on sequences from public, anon, authenticated, service_role;
alter default privileges in schema game revoke execute on functions from public, anon, authenticated, service_role;

create table game.accounts (
  uid uuid primary key references auth.users(id),
  status text not null default 'active' check (status in ('active','locked','deleting','deleted')),
  revision bigint not null default 0 check (revision >= 0),
  created_at timestamptz not null default now()
);

-- Binding is a server-verified Auth session identifier, never a client device ID.
-- Verification, expiry, explicit takeover and epoch increment are NOT implemented here.
create table game.sessions (
  uid uuid primary key references game.accounts(uid),
  verified_session_id uuid not null,
  epoch bigint not null check (epoch > 0),
  expires_at timestamptz not null,
  revoked_at timestamptz,
  updated_at timestamptz not null default now()
);

-- Single durable namespace for all requests (including future battle pending).
-- No automatic expiry/delete; tombstone retains hash and key after receipt pruning.
create table game.request_registry (
  uid uuid not null references game.accounts(uid),
  request_id uuid not null,
  endpoint text not null check (length(endpoint) > 0),
  payload_hash text not null check (payload_hash ~ '^[0-9a-f]{64}$'),
  config_version text not null check (length(config_version) > 0),
  state text not null check (state in ('pending','committed','rejected')),
  receipt jsonb,
  terminal_at timestamptz,
  tombstoned_at timestamptz,
  created_at timestamptz not null default now(),
  primary key (uid, request_id),
  check (
    (state = 'pending' and receipt is null and terminal_at is null and tombstoned_at is null)
    or
    (state in ('committed','rejected') and terminal_at is not null and
      ((receipt is not null and jsonb_typeof(receipt) = 'object' and tombstoned_at is null)
       or (receipt is null and tombstoned_at is not null and tombstoned_at >= terminal_at + interval '30 days')))
  ),
  check (terminal_at is null or terminal_at >= created_at)
);

create table game.balances (
  uid uuid not null references game.accounts(uid),
  resource text not null check (resource in ('gold','food','wood','stone','crystal','diamond')),
  amount bigint not null default 0 check (amount >= 0),
  reserved bigint not null default 0 check (reserved >= 0 and reserved <= amount),
  primary key (uid,resource)
);

-- Ledger values represent actual asset changes, not reservation changes.
create table game.ledger_entries (
  id uuid primary key default gen_random_uuid(),
  uid uuid not null,
  request_id uuid not null,
  line_no integer not null check (line_no > 0),
  resource text not null,
  delta bigint not null check (delta <> 0),
  ref_type text not null check (length(ref_type) > 0),
  ref_id text not null check (length(ref_id) > 0),
  created_at timestamptz not null default now(),
  foreign key (uid,request_id) references game.request_registry(uid,request_id),
  foreign key (uid,resource) references game.balances(uid,resource),
  unique (uid,request_id,line_no)
);
create index ledger_owner_resource on game.ledger_entries(uid,resource);

-- Independent reward identity; a new request ID cannot claim the same entitlement twice.
create table game.reward_claims (
  uid uuid not null,
  claim_key text not null check (length(claim_key) > 0),
  request_id uuid not null,
  claimed_at timestamptz not null default now(),
  primary key (uid,claim_key),
  foreign key (uid,request_id) references game.request_registry(uid,request_id)
);
create index reward_claim_request on game.reward_claims(uid,request_id);

create table game.revision_log (
  uid uuid not null references game.accounts(uid),
  revision bigint not null check (revision > 0),
  config_version text not null check (length(config_version) > 0),
  delta jsonb not null check (jsonb_typeof(delta) = 'object'),
  created_at timestamptz not null default now(),
  primary key (uid,revision)
);

-- All writers must acquire this lock first in the SAME transaction. Invoker only;
-- this is not authorization and must never be exposed as an API/RPC.
create function game.lock_active_account(p_uid uuid) returns void
language plpgsql security invoker set search_path = pg_catalog
as $$
begin
  perform 1 from game.accounts where uid = p_uid and status = 'active' for update;
  if not found then
    raise exception 'Account missing or not active' using errcode = 'P0001';
  end if;
end;
$$;

alter table game.accounts enable row level security;
alter table game.sessions enable row level security;
alter table game.request_registry enable row level security;
alter table game.balances enable row level security;
alter table game.ledger_entries enable row level security;
alter table game.reward_claims enable row level security;
alter table game.revision_log enable row level security;
revoke all on all tables in schema game from public, anon, authenticated, service_role;
revoke all on all sequences in schema game from public, anon, authenticated, service_role;
revoke all on all functions in schema game from public, anon, authenticated, service_role;
commit;
