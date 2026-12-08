# VS1-A/B/C/D/E — local foundation, sessions, commands, wallet and race harness (draft)

Scope: first implementation increment under CURRENT §4 and PRODUCTION_PLAN VS1. No changes to frozen files, catalog values, flags, or approved runtime. Do not merge before review.

## Run on a disposable developer machine

Prerequisites: Supabase CLI and Docker. The CLI version is printed by the script; use a reviewed stable version and record it in evidence. CLI v2.122.1 was identified as an available v2 release, not tested here. Check local ports are free. Use an isolated developer machine/runner, because CLI-managed services may explicitly publish ports on 0.0.0.0 despite the Docker network default. Never run on a machine where a hosted DB URL or credentials are needed.

From repository root:
```sh
bash Backend/vs1/run-local.sh
node GameData/check-all.mjs
```

The script makes a temporary local project, uses `supabase migration new` to create a migration, copies the SQL candidate, starts a project-scoped Docker network with loopback default host binding, runs pgTAP and lint, and stops the stack. The source SQL is a reviewable migration candidate, not yet a committed Supabase migration history. No `link`, remote DB push, real account, or hosted data. Do not use it to initialize production. CLI flag compatibility must be verified on a real runner; do not bypass failed checks.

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

## VS1-C increment

`node --test Backend/vs1/tests/mutation-wire.test.mjs` tests the dependency-free raw UTF-8 decoder, exact safe-integer parsing, duplicate/unknown envelope fields, sorted UTF-16 canonical identity and hash. Candidate transport limits: 1 MiB, depth 64, no U+0000/unpaired surrogates, no BOM. Payload-specific validation still needs an adapter. The 19 local synchronous mutation shapes are allowed only in this internal helper (not runtime authorization); excludes previews, battle, takeover, companion actions. `admit_sync` locks UID, validates live binding/epoch, checks shared registry before current config/gate/revision checks; `finish_sync` must execute in same transaction with domain writes. Deferred trigger blocks committing unfinished synchronous commands, registry guard blocks rewriting/deleting marked terminal rows. No purge implementation for these rows. State-changing committed path requires one journal revision; no-op rules remain blocked. Trusted config and new-admission policy arguments are placeholders for server-owned resolver/catch-up/region/feature checks, NOT client fields. Receipt is internal until validated against full endpoint schema and error enum. No ledger settlement, rewards, real API, new game rules, or battle pending path implemented. Test fixtures intentionally do not grant assets; no concurrency evidence. SQL and pgTAP not executed here. Runner now includes third SQL and test explicitly. Review retention, config binding, transport limits and failure mapping before promotion.

## VS1-D increment

Private wallet initialization, debit/credit, held/spent/released reservation rows, unique entitlement claim and deferred reconciliation. Opening values are read from the manifest-pinned `resources` catalog by `node Backend/vs1/lib/opening-wallet.mjs`; test amounts are synthetic. No public grant endpoint or actual account provisioner; trusted domain handlers still need approved entitlement/price checks. Initialization is one-time before session; ledger and claim history are append-only, subject to future reviewed account-deletion/retention procedure. Internal write helpers only for admitted synchronous transactions; no battle finalizer yet. Deferred checks scan UID/resource ledger and holds; this is a correctness-first candidate, not a measured scaling design. Added pgTAP and separate disposable Supabase CI pinned to CLI v2.122.1, no hosted credentials. SQL runtime, concurrency, real Auth, config, and production gates still need evidence.

## VS1-E increment

`bash Backend/vs1/run-local.sh --race` uses independent `psql` processes (10 concurrent clients, 100 duplicate requests, 100 distinct IDs racing one claim). Fixtures exist only in the disposable database; opening amounts come from the resolver. Includes actual pre-commit backend termination, retry after intentionally discarded committed response, changed payload conflict, foreign Auth binding denial, second UID independence, ledger/hold reconciliation. Requires `psql`, Node 22, CLI and Docker. This does NOT test real JWTs, concurrent takeover, restore, scheduler races, device or full gameplay. Timings include process startup and are not battle benchmarks. No successful DB execution is claimed until CI logs confirm it; VS1 still blocked. Never run this against a hosted database.

## Real local Auth integration fixture

The race runner also signs up a random disposable email/password account (test method only, not a new game login option), signs in again and uses the actual local Auth `/user` endpoint to verify the exact JWT before extracting UID and session_id. It exercises 100 duplicate takeover calls, stale session rejection, token tampering and local logout. Requires default local email confirmations disabled. No secrets are logged or committed. URL is restricted to loopback. This adapter is deliberately local-only; no external provider, privacy/region/legal, real device, config/catch-up or production admission is implemented. Verify actual Auth issuer and logout semantics in CI; no pass claimed until logs confirm.

Database CI first run (63dd2e3) applied the migration on PostgreSQL 17.11 but pg_prove could not find the CLI-expected network. Runner now derives the network name from the generated project_id and suppresses the startup credential table. This is a runner fix, not evidence of passing pgTAP.

## Typed local contract guard

`lib/slice-contract.mjs` validates exact request and response shapes using the generated VS0 schema; unsupported keywords fail closed. `decodeSyncCommand` combines the raw parser, canonical identity and endpoint payload validation. `decodeSliceRequest/Response` do not authorize or activate any endpoint. CI checks DTO drift, malformed payloads, explicit takeover confirmation, typed receipts and error enums. Domain semantics (catalog ownership, unique wallet resources, contiguous revisions, current state, feature/region/legal policy) remain separate gates. Internal SQL fixture receipts intentionally use synthetic results and are not public wire responses.

## VS1-F: owner-scoped read projection and reconnect

Derived `game.read_projections` cache, not domain authority. `publish_projection` locks UID, verifies account revision, watermark and six authoritative wallet rows. `bootstrap_projection` binds+reads atomically; takeover challenge never contains snapshot. `read_projection` rejects stale cache/config/future cursor, returns syncing or ready, or ordered contiguous delta (max 1000 revisions and candidate 1,000,000-byte budget with headroom under the 1 MiB raw decoder). `projection_ready` checks watermark/revision/config and not syncing, to be used by the trusted admission adapter; existing low-level `admit_sync` still requires its server-owned policy argument. No actual lazy catch-up engine/domain projection builder or HTTP endpoint. `lib/read-model.mjs` validates generated wire shape plus six unique resources, reserved<=amount, roster count, entity keys, ordered tutorial prefix, delta disjointness/revisions/watermark; applies absolute delta atomically to a matching baseline. Adapter must keep UID/binding/config with the baseline and invoke the guard before returning/committing responses; no direct grant to client roles. SQL tests exercise internal journal candidates, Node tests exercise fully typed responses. See EVIDENCE.md for the previously verified baseline; new increment requires its own CI.

## Logical restore harness

After race and local Auth, `restore-local.mjs` dumps `game` with the actual local PostgreSQL container's matching pg_dump and restores into a newly created disposable database in the same cluster. Minimal `auth.users`/`auth.sessions` identity rows supply FK/function dependencies without copying credentials. Compares exact ordered table hashes, balance/hold reconciliation, RLS, private schema grants and original receipt replay; drops restored DB and temporary dump in finally. This is partial logical restore evidence, not a full Supabase Auth/Storage disaster recovery exercise. The harness never accepts a remote DB URL and requires the generated project/container. No success claim before CI completes.

## VS1-G: first two tutorial handlers (local fixture only)

`game.local_tutorial` records the first two ordered steps and server intro time. Explicit private enrollment with synthetic region expiry and starter layout supplied by the fixture, never a real legal proof or client field. The early snapshot builder reads actual local state and wallet. `run_early_tutorial` admits only region.profile_confirm and intro.complete_or_skip; exact receipt replay, one claim key per step, server 3s skip / 15s complete, revision journal and projection in one transaction. Timer not-ready attempts are terminal per candidate error mapping; use a new ID after timer, not modified retry. Blocked admission remains internal nonterminal. No real provider/region/legal/name moderation, production layout, general catch-up, leader/egg/farm/dragon actions or exposed RPC. Starter coordinates are fixture inputs, not approved art or island layout. pgTAP exercises real server elapsed time for skip; new CI must pass. No gameplay flag changed.

Restore coverage expanded after the first passing run: fixture now includes a populated read projection, local tutorial row and an active 60-gold hold. A synthetic internal building.create receipt drives the hold only to test restore; it is not a gameplay building handler or valid public result. All table hashes and reservation sums are checked after restore.

## TUT_003–005 candidate

Local fixture allowlist for names, server-generated starter egg and hatch-job IDs, nest ownership, ordered one-time progression and 7-second server deadline. TUT_004 creates the fixed starter DRG_001 egg identity; TUT_005 moves the egg into one hatch job, stores the owner-bound job and publishes syncing because no TUT_006 settlement exists yet. Exact receipt replay still works while syncing. No general genetics, production name moderation, hatch slot allocator, scheduler/claim, biology, public API or art. Local 1-egg/1-job state is intentionally narrow, not a full egg storage system. Rules follow D02.03–05, D01 name length/forbidden-word requirement (real filter blocked), and pinned tutorial_steps semantics. Tests include order, name deny, duplicate IDs, ownership, 7-second timestamp difference, snapshot and replay. Latest CI must verify independently.

## TUT_006–007: founder settlement and short idle read model

Private local founder config seeded from manifest resolver at disposable migration assembly (DRG_001, biology, innate skill, tutorial reward). One owner-bound newborn row and unique TUT_006 claim, shared settlement between explicit request and trusted lazy reconnect worker; birth timestamp is the original 7s deadline, not claim time. Founder private config never enters wire snapshot; innate skill recorded as private founder data, no auto equip, no generic genome/skill ownership engine. TUT_007 validates actual owned founder. Short idle catch-up uses absolute floor of milli-satiety loss from birth; 900 seconds is a local implementation limit, NOT a game timer or changed biology rule. Longer gaps remain syncing at the coherent watermark, no auto-feed/age transition skipped. `refresh_early_tutorial` must be invoked by trusted read adapter before read; still no HTTP adapter or deployed scheduler. No general hatch slots, genetics, farm, production catch-up, or art. CI tests explicit hatch, early/foreign rejection, replay, reconnect after claim, short idle and TUT007; automatic settlement race needs independent evidence. Do not declare VS1 or release gate passed.

The race runner now adds 50 explicit identical hatch attempts racing 50 lazy worker calls on 10 independent psql processes. It checks one durable claim, one committed hatch registry entry, one dragon, exact client receipt or stale cursor rejection, and birth timestamp equal to deadline. Internal worker requests now use the same deferred terminal/immutable receipt guard. Restore harness requires populated founder/name rows. These are new tests, not passing evidence until CI reports success.

## Local TUT008–011 candidate

Resolver-derived starter farm, no build fee or wait, initial buffer 200; first collect transfers exactly 200 from buffer to wallet and leaves extra production; first feed debits 50 and sets Lv2 with pinned cumulative XP while preserving baby age; one claim key per step and atomic ledger/receipt/projection. Local farm placement relative to HQ (+6 y) and conservative rectangle guard are fixture decisions, not approved real terrain. Local idle and producer checkpoint limited to the existing 900-second-from-birth test window; absolute floors retain fractional production. Successful mutation coalesces catch-up with command; rejected commands do not settle, trusted read refresh remains separate (not final D23 catch-up admission policy). Tutorial completion records TUT011 only; no Journey rewards, unrestricted gameplay, generic collect/feed/build, long biology catch-up, HTTP or Unity adapter. General building.collect is blocked on this narrow route outside TUT009. New tests require fresh CI. No spec/flags/catalog change.
