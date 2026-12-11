# Stage 3 — disposable battle HTTP lifecycle candidate

Scope: Backend, Client/Integration and CI only. Not a deployment, playable PvE, engine, settlement or production approval. The ordinary VS1 Editor bridge still disables battle.resolve. Explicit --battle-e2e installs the existing private VS2 fixture and a separate local wrapper on a fresh disposable VS1 stack. The synthetic roster is not populated by Editor provisioning; no actual dragon admission or tutorial growth is implied.

## Contract and remaining gates

CURRENT §3 / BATTLE_TX_V1 / CLIENT_HANDOFF.md require 10 Hz, 180 s, 5 dragons, private snapshot/seed/fence, replay <=64 KiB, UTC finalize-day rewards. Existing battle-fixture.sql only permits aborted terminal rows. basic-battle-harness.mjs explicitly handles a synthetic PVE_001 duel, not the PVE_001–004 engine. VS2 README documents unresolved movement, same-tick control/commit, stat/gear/affinity provenance, shield overlap, status/CC/reaction ordering and rounding. pve-reward-plan.mjs is an intent planner, not settlement; XP/egg overflow, entitlement, claim/progression and actual roster/biology persistence remain unresolved. These must be decided against approved sources before replacing the fixture's abort-only guard. No invented defaults or committed receipt, grants, loss, replay, seed disclosure, snapshot resume field, P2–P4 activation.

The local-only identity probe reuses raw duplicate-key/number validation and canonical SHA-256 over endpoint/config/payload/optional expected_revision (excludes epoch/request_id). The existing synchronous allowlist is unchanged. First fixture admission requires supplied revision equal to current account revision; replay checks admitted identity before revision. This is a test candidate, not resolution of the outstanding runtime hash/revision policy. Separate C# internal codec path validates against the generated battle schema without enabling it in the default codec.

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

Pending actual GitHub Actions results. Do not infer success from this document or CI setup. Append run URLs, tested commit, actual summaries and any failure after execution. No Unity or device evidence.
