# Stage 3 — disposable battle HTTP lifecycle candidate

Scope: Backend, Client/Integration and CI only. Not a deployment, playable PvE, engine, settlement or production approval. The ordinary VS1 Editor bridge still disables battle.resolve. Explicit --battle-e2e installs the existing private VS2 fixture and a separate local wrapper on a fresh disposable VS1 stack. The synthetic roster is not populated by Editor provisioning; no actual dragon admission or tutorial growth is implied.

## Contract and remaining gates

CURRENT §3 / BATTLE_TX_V1 / CLIENT_HANDOFF.md require 10 Hz, 180 s, 5 dragons, private snapshot/seed/fence, replay <=64 KiB, UTC finalize-day rewards. Existing battle-fixture.sql only permits aborted terminal rows. basic-battle-harness.mjs explicitly handles a synthetic PVE_001 duel, not the PVE_001–004 engine. VS2 README documents unresolved movement, same-tick control/commit, stat/gear/affinity provenance, shield overlap, status/CC/reaction ordering and rounding. pve-reward-plan.mjs is an intent planner, not settlement; XP/egg overflow, entitlement, claim/progression and actual roster/biology persistence remain unresolved. These must be decided against approved sources before replacing the fixture's abort-only guard. No invented defaults or committed receipt, grants, loss, replay, seed disclosure, snapshot resume field, P2–P4 activation.

The local-only identity probe reuses the pinned raw duplicate-key/number validator without modifying mutation-wire.mjs, then independently computes canonical SHA-256 for schema-validated battle input over endpoint/config/payload/optional expected_revision (excludes epoch/request_id). The existing synchronous allowlist is unchanged. First fixture admission requires supplied revision equal to current account revision; replay checks admitted identity before revision. This is a test candidate, not resolution of the outstanding runtime hash/revision policy. Separate C# internal codec path validates against the generated battle schema without enabling it in the default codec.

## Evidence procedure

```sh
node --version # 22
dotnet --version # 8
docker version
supabase --version
dotnet build Client/Integration/TutorialE2E/TutorialE2E.csproj -c Release
export DRAVIO_E2E_DLL="$PWD/Client/Integration/TutorialE2E/bin/Release/net8.0/TutorialE2E.dll"
bash Backend/vs1/run-local.sh --battle-e2e
bash Backend/vs1/run-local.sh --race
bash Backend/vs2/run-local-db.sh
node GameData/check-all.mjs
node GameData/GCD-1.0/validate-p1-freeze.mjs
```

Real local Auth verified UID, C# HTTP schema validation, four stage IDs with synthetic fixture team, initial prepare/pending, exact pending retry, competing ID busy, payload/revision conflict, private worker claim/fence/abort, explicit takeover, stale denial, exact terminal receipt, ready snapshot and empty delta. Node independently checks all four job/receipt rows aborted, no leftover reservations and unchanged balances, ledger, claims, revision and journal. Busy creates no request row. CPU engine and committed rewards deliberately not executed. Private worker test uses fixture emergency abort; no public control or private metadata in response. No test credentials or SQL printed. Existing VS1 DB/race/restore and VS2 race/crash suites remain independent.

## Execution record

First run, branch commit 8fd5efd61863ed32e48994bef29c004d43bba827:
- VS1 raw wire: success (https://github.com/nldanh13/dravio/actions/runs/48840310192).
- Client session barrier: success (https://github.com/nldanh13/dravio/actions/runs/48840310057).
- GameData check-all and VS2 preflight: failed cross-platform pin for mutation-wire.mjs; validate-p1-freeze.mjs itself passed. Logs: https://github.com/nldanh13/dravio/actions/runs/48840310352 and https://github.com/nldanh13/dravio/actions/runs/48840310206. Fixed by restoring the pinned file unchanged and moving candidate battle identity into the isolated adapter. No lock or GameData modification.
- DB/race/restore/E2E runs had not completed when this entry was written.

Subsequent observed results:
- VS2 database and race on branch 8fd5efd61863ed32e48994bef29c004d43bba827 (checkout merge 80ebd51e8a5db14c7e624234f6750e37d5ac010d), Docker client/server 29.4.2, Supabase CLI 2.122.1: pgTAP Files=1, Tests=37, Result: PASS. Race output: same_identity=100, competing_identities=100, worker_burst=10, abort_retries=100, crash_prepare and crash_abort rolled_back_then_retried, cross_uid denied, stale_worker fenced, ledger_writes=0, reward_claims=0. https://github.com/nldanh13/dravio/actions/runs/48840310003
- Corrected branch 97eda1fd937c45bfe697e1f77dc72d367bb1896d (checkout merge 9d26ea9db477913564b5e91e8466ad1135fc6fca): GameData check-all (114 JSON, cross-platform pins PASS and P1 freeze PASS), client core 268/268, DTO success. https://github.com/nldanh13/dravio/actions/runs/48840766251
- VS2 local preflight on same corrected checkout: 20/20 tests, check-all and P1 freeze PASS. https://github.com/nldanh13/dravio/actions/runs/48840766757
- Initial cross-language run stopped at VS1 foundation pgTAP in the extra battle stack: 18 tables vs required 15 (164/165 passed). No C# battle HTTP call executed. https://github.com/nldanh13/dravio/actions/runs/48840310195. Fix: install extra fixture migration after the untouched 165-test foundation suite and run lint again; retest required.

No Unity or device evidence. No engine or settlement evidence. Do not infer success from CI setup.
