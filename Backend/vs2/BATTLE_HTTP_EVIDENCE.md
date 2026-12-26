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
export WINGS_E2E_DLL="$PWD/Client/Integration/TutorialE2E/bin/Release/net8.0/TutorialE2E.dll"
bash Backend/vs1/run-local.sh --battle-e2e
bash Backend/vs1/run-local.sh --race
bash Backend/vs2/run-local-db.sh
node GameData/check-all.mjs
node GameData/GCD-1.0/validate-p1-freeze.mjs
```

Real local Auth verified UID, C# HTTP schema validation, four stage IDs with synthetic fixture team, initial prepare/pending, exact pending retry, competing ID busy, payload/revision conflict, private worker claim/fence/abort, explicit takeover, stale denial, exact terminal receipt, ready snapshot and empty delta. Node independently checks all four job/receipt rows aborted, no leftover reservations and unchanged balances, ledger, claims, revision and journal. Busy creates no request row. CPU engine and committed rewards deliberately not executed. Private worker test uses fixture emergency abort; no public control or private metadata in response. No test credentials or SQL printed. Existing VS1 DB/race/restore and VS2 race/crash suites remain independent.

## Execution record

First run, branch commit 8fd5efd61863ed32e48994bef29c004d43bba827:
- VS1 raw wire: success (https://github.com/nldanh13/wingstolight/actions/runs/48840310192).
- Client session barrier: success (https://github.com/nldanh13/wingstolight/actions/runs/48840310057).
- GameData check-all and VS2 preflight: failed cross-platform pin for mutation-wire.mjs; validate-p1-freeze.mjs itself passed. Logs: https://github.com/nldanh13/wingstolight/actions/runs/48840310352 and https://github.com/nldanh13/wingstolight/actions/runs/48840310206. Fixed by restoring the pinned file unchanged and moving candidate battle identity into the isolated adapter. No lock or GameData modification.
- DB/race/restore/E2E runs had not completed when this entry was written.

Subsequent observed results:
- VS2 database and race on branch 8fd5efd61863ed32e48994bef29c004d43bba827 (checkout merge 80ebd51e8a5db14c7e624234f6750e37d5ac010d), Docker client/server 29.4.2, Supabase CLI 2.122.1: pgTAP Files=1, Tests=37, Result: PASS. Race output: same_identity=100, competing_identities=100, worker_burst=10, abort_retries=100, crash_prepare and crash_abort rolled_back_then_retried, cross_uid denied, stale_worker fenced, ledger_writes=0, reward_claims=0. https://github.com/nldanh13/wingstolight/actions/runs/48840310003
- Corrected branch 97eda1fd937c45bfe697e1f77dc72d367bb1896d (checkout merge 9d26ea9db477913564b5e91e8466ad1135fc6fca): GameData check-all (114 JSON, cross-platform pins PASS and P1 freeze PASS), client core 268/268, DTO success. https://github.com/nldanh13/wingstolight/actions/runs/48840766251
- VS2 local preflight on same corrected checkout: 20/20 tests, check-all and P1 freeze PASS. https://github.com/nldanh13/wingstolight/actions/runs/48840766757
- Initial cross-language run stopped at VS1 foundation pgTAP in the extra battle stack: 18 tables vs required 15 (164/165 passed). No C# battle HTTP call executed. https://github.com/nldanh13/wingstolight/actions/runs/48840310195. Fix: install extra fixture migration after the untouched 165-test foundation suite and run lint again; retest required.

No Unity or device evidence. No engine or settlement evidence. Do not infer success from CI setup.

- Corrected branch 97eda1fd937c45bfe697e1f77dc72d367bb1896d, checkout 9d26ea9db477913564b5e91e8466ad1135fc6fca: VS1 database/race/restore **success** (https://github.com/nldanh13/wingstolight/actions/runs/48840766416). Docker 29.4.2; two baseline pgTAP invocations 165/165 each. Auth takeover retries=100; hatch race n=100; Node Tutorial HTTP steps=11/exact_retries=11, revision=11; real loopback bridge smoke PASS. PostgreSQL 17.11 restore: exact_table_hashes=true, ledger_mismatch=0, receipt_replay=unchanged, rls=true, dump_sha256=5bd4c89d7061907b5a08a555049464b0703a109c98c1a2c3b5721b6fcb38e8d1. Separate freeze invocation PASS, source_pins=91, baseline_catalogs=53, contracts=15, production_allowed=false.
- Same corrected checkout VS2 disposable DB/race **success**, 37/37, same_identity=100, competing_identities=100, worker_burst=10, abort_retries=100, prepare/abort crash rollback and retry, cross UID denial, stale worker fence, no ledger or reward claims (https://github.com/nldanh13/wingstolight/actions/runs/48840766355).
- Branch 5ac001b344c0763da8e34a8adb290859bab7fb6c, checkout 4ce9ba7555e38633e9e99eb8f05e433eeed5a57e: GameData check-all PASS, cross-platform pin and freeze PASS, 268/268 Client Core, DTO PASS (https://github.com/nldanh13/wingstolight/actions/runs/48841470040); VS2 preflight 20/20, check-all PASS (https://github.com/nldanh13/wingstolight/actions/runs/48841470181); VS2 database job completed successfully (https://github.com/nldanh13/wingstolight/actions/runs/48841470016).
- Battle E2E runs in its own CI job. The later PR #238 head `35b0297c826fc7d61d6d8476a009f4ef89882e30`, Actions merge checkout `e2d2b17cf16db9f971723bef82313a23aa460a54`, executed this corrected path: `status=PASS`, `scope=disposable_lifecycle_only`, `stages=4`, `pending_exact_retry=4`, `busy_transient=4`, `aborted=4`, `takeover=true`, `stale_denied=true`, `wallet_ledger_claim_revision_unchanged=true`, `engine=false`, `reward_settlement=false`. [Raw job](https://github.com/nldanh13/wingstolight/actions/runs/48858054376/job/150241099031). This closes the earlier “not yet verified” lifecycle entry, not the engine/reward/Unity/device gates. See [the current integration gaps](INTEGRATION_GAPS.md).
