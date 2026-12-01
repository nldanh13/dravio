-- O02a: isolated authoritative economy pilot. NOT wired to legacy save/Gold.
-- No self-enrollment, no client-supplied rate, balance, capacity, time or habitat ID.
-- Only trusted server/operator may provision pilot accounts. No production deployment yet.

create table dravio_private.idle_wallet (
  user_id uuid primary key references auth.users(id) on delete cascade,
  gold_micro bigint not null default 0 check(gold_micro between 0 and 9007199254740991),
  revision bigint not null default 0 check(revision between 0 and 9007199254740991),
  last_request uuid,
  last_result jsonb
);
create table dravio_private.idle_habitat (
  user_id uuid not null references dravio_private.idle_wallet(user_id) on delete cascade,
  habitat_id text not null check(length(habitat_id) between 1 and 64),
  rate_micro_per_sec bigint not null check(rate_micro_per_sec between 0 and 1000000000),
  cap_micro bigint not null check(cap_micro between 1 and 9007199254740991),
  stored_micro bigint not null default 0 check(stored_micro between 0 and cap_micro),
  remainder integer not null default 0 check(remainder between 0 and 3999),
  settled_ms bigint not null check(settled_ms>=0),
  primary key(user_id,habitat_id)
);
alter table dravio_private.idle_wallet enable row level security;
alter table dravio_private.idle_habitat enable row level security;
revoke all on dravio_private.idle_wallet,dravio_private.idle_habitat from public,anon,authenticated;

-- Constant server rules, pure deterministic projection with bounded numeric intermediates.
-- 12h per settlement; 75% rate = 3/4. Millisecond time, remainder denominator 4000.
-- The high-water cursor moves to now, not to the end of the capped interval.
create function dravio_private.idle_project(
 p_rate bigint,p_cap bigint,p_stored bigint,p_remainder integer,p_settled bigint,p_now bigint
) returns table(available_micro bigint, next_remainder integer,next_settled_ms bigint)
language sql immutable security invoker set search_path='' as $$
  with raw as (
    select p_rate::numeric * least(43200000::numeric,greatest(0::numeric,p_now::numeric-p_settled))*3+p_remainder as scaled
  ), whole as (
    select floor(scaled/4000) as earned, mod(scaled,4000)::integer as rem from raw
  )
  select least(p_cap::numeric,p_stored::numeric+earned)::bigint,
    case when p_stored::numeric+earned>=p_cap then 0 else rem end,
    greatest(p_settled,p_now)
  from whole;
$$;
revoke all on function dravio_private.idle_project(bigint,bigint,bigint,integer,bigint,bigint) from public,anon,authenticated;

-- Read-only quote: no mutation, no settlement or reward from polling.
create function dravio_private.idle_read() returns jsonb
language plpgsql security definer set search_path='' as $$
declare
  uid uuid:=auth.uid();
  w dravio_private.idle_wallet%rowtype;
  now_ms bigint:=floor(extract(epoch from clock_timestamp())*1000)::bigint;
  habitats jsonb;
begin
  if uid is null then raise exception 'authentication required' using errcode='42501'; end if;
  select * into w from dravio_private.idle_wallet where user_id=uid;
  if not found then return jsonb_build_object('status','not_enrolled'); end if;
  select coalesce(jsonb_agg(jsonb_build_object('id',h.habitat_id,'rate',h.rate_micro_per_sec,
    'capacity',h.cap_micro,'available',p.available_micro) order by h.habitat_id),'[]'::jsonb)
  into habitats from dravio_private.idle_habitat h
  cross join lateral dravio_private.idle_project(h.rate_micro_per_sec,h.cap_micro,h.stored_micro,h.remainder,h.settled_ms,now_ms) p
  where h.user_id=uid;
  return jsonb_build_object('status','ready','revision',w.revision,'gold_micro',w.gold_micro,'server_ms',now_ms,'habitats',habitats);
end;
$$;

-- Atomic collect-all. Per-account row lock serializes calls. CAS + last receipt handles
-- lost responses; old request ids cannot be replayed at the old revision.
-- Wallet and habitat configuration must be changed only under the same wallet lock.
create function dravio_private.idle_collect(p_expected bigint,p_request uuid) returns jsonb
language plpgsql security definer set search_path='' as $$
declare
  uid uuid:=auth.uid();
  w dravio_private.idle_wallet%rowtype;
  h dravio_private.idle_habitat%rowtype;
  p record;
  now_ms bigint;
  total numeric:=0;
  receipt jsonb;
begin
  if uid is null then raise exception 'authentication required' using errcode='42501'; end if;
  if p_expected is null or p_expected<0 or p_expected>=9007199254740991 or p_request is null then
    return jsonb_build_object('status','invalid');
  end if;
  select * into w from dravio_private.idle_wallet where user_id=uid for update;
  if not found then return jsonb_build_object('status','not_enrolled'); end if;
  if w.last_request=p_request and w.revision=p_expected+1 then return w.last_result; end if;
  if w.revision<>p_expected or w.last_request=p_request then
    return jsonb_build_object('status','conflict','revision',w.revision);
  end if;
  now_ms:=floor(extract(epoch from clock_timestamp())*1000)::bigint;
  for h in select * from dravio_private.idle_habitat where user_id=uid order by habitat_id for update
  loop
    select * into p from dravio_private.idle_project(h.rate_micro_per_sec,h.cap_micro,h.stored_micro,h.remainder,h.settled_ms,now_ms);
    total:=total+p.available_micro;
  end loop;
  if total+w.gold_micro>9007199254740991 then return jsonb_build_object('status','wallet_full','revision',w.revision); end if;
  -- A zero claim does not reset the catch-up window or increment revision.
  if total=0 then return jsonb_build_object('status','empty','revision',w.revision,'gold_micro',w.gold_micro); end if;
  for h in select * from dravio_private.idle_habitat where user_id=uid order by habitat_id
  loop
    select * into p from dravio_private.idle_project(h.rate_micro_per_sec,h.cap_micro,h.stored_micro,h.remainder,h.settled_ms,now_ms);
    update dravio_private.idle_habitat set stored_micro=0,remainder=p.next_remainder,settled_ms=p.next_settled_ms
      where user_id=uid and habitat_id=h.habitat_id;
  end loop;
  receipt:=jsonb_build_object('status','collected','revision',w.revision+1,'gold_micro',(w.gold_micro+total)::bigint,
    'collected_micro',total::bigint,'server_ms',now_ms);
  update dravio_private.idle_wallet set gold_micro=(w.gold_micro+total)::bigint,revision=w.revision+1,last_request=p_request,last_result=receipt
    where user_id=uid;
  return receipt;
end;
$$;
revoke all on function dravio_private.idle_read(),dravio_private.idle_collect(bigint,uuid) from public,anon,authenticated;
grant execute on function dravio_private.idle_read(),dravio_private.idle_collect(bigint,uuid) to authenticated;
create function public.dravio_idle_read() returns jsonb language sql security invoker set search_path='' as $$
  select dravio_private.idle_read();
$$;
create function public.dravio_idle_collect(p_expected bigint,p_request uuid) returns jsonb language sql security invoker set search_path='' as $$
  select dravio_private.idle_collect(p_expected,p_request);
$$;
revoke all on function public.dravio_idle_read(),public.dravio_idle_collect(bigint,uuid) from public,anon,authenticated;
grant execute on function public.dravio_idle_read(),public.dravio_idle_collect(bigint,uuid) to authenticated;
