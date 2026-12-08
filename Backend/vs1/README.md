# VS1-A/B — local database foundation and session primitives (draft)

Scope: first implementation increment under CURRENT §4 and PRODUCTION_PLAN VS1. No changes to frozen files, catalog values, flags, or approved runtime. Do not merge before review.

## Run on a disposable developer machine

Prerequisites: Supabase CLI and Docker. The CLI version is printed by the script; use a reviewed stable version and record it in evidence. CLI v2.122.1 was identified as an available v2 release, not tested here. Check local ports are free and never run on a machine where a hosted DB URL or credentials are needed.

From repository root:
```sh
bash Backend/vs1/run-local.sh
node GameData/check-all.mjs
```

The script makes a temporary local project, uses `supabase migration new` to create a migration, copies the SQL candidate, starts a loopback-bound Docker network, runs pgTAP and lint, and stops the stack. The source SQL is a reviewable migration candidate, not yet a committed Supabase migration history. No `link`, remote DB push, real account, or hosted data. Do not use it to initialize production. CLI flag compatibility must be verified on a real runner; do not bypass failed checks.

References: [local development](https://supabase.com/docs/guides/local-development), [database testing](https://supabase.com/docs/guides/database/testing), CURRENT §4, D23 and mutation_contract, VS0 wire contract.

## Decisions proposed for review

- Private game schema, RLS enabled and no API-role grants, including service_role; future trusted backend role and verified admission must be reviewed before any grant. No public views or RPCs.
- Single request_registry for pending, terminal receipt, durable tombstone. Unique UID/request key across endpoints. No purge procedure yet. Config version stored as text pending adapter review.
- Auth user UID foreign key; session binding stores verified Auth session UUID, not device ID. No authentication or takeover handler yet. UID row lock helper is invoker-only, not auth.
- Wallet amount/reserved checks, one ledger line per request/index, independent unique reward keys, revision journal. Storage constraints do not implement transactional settlement, six-row initialization, canonical hash, append-only permissions, contiguous revision, or cross-row reconciliation. No new gameplay grant or fixture seed outside tests.
- Separate reservation records, account/legal/region/provider decisions, config binding, receipt replay/conflict/session fencing, revision/outbox, handler wiring, real Auth, and 100-request concurrent/fault/restore tests remain blocked or upcoming. No Alpha or VS1 acceptance claimed.

## Evidence

Draft authoring environment has no Supabase CLI, Docker or PostgreSQL. SQL, pgTAP and lint have not been executed. Existing GameData checks must be rerun by CI or a local checkout. Record exact commit, CLI/PG versions and raw test logs before marking this increment verified. Sequential uniqueness tests are not race evidence.

## VS1-B increment

Private invoker-only `bind_session`, `require_session`, `takeover_session` and Auth row check. UID lock first; bootstrap returns internal `bound` or `takeover_required` (never a fabricated wire snapshot). Explicit confirmation and expected epoch, one shared registry, binding-scoped exact receipt replay, no gameplay revision increment. Takeover hash uses admitted server config (stored on retry), fixed canonical payload; config and deadline policy still need review. No token storage, no API grants. `auth.sessions` ownership/existence and `not_after` checked; real JWT signature, issuer/audience/exp, provider and region verification remain mandatory in a future trusted adapter. Account provisioning and coherent snapshot/delta/catch-up are not implemented. Auth row fixtures test DB logic only. Supabase session documentation: https://supabase.com/docs/guides/auth/sessions. Runner includes both SQL candidates and both pgTAP files in explicit order. SQL/pgTAP not executed in this environment; verify against actual local Auth schema and run concurrent takeover tests before acceptance. VS1 remains blocked.
