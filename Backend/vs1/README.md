# VS1 — disposable local backend

The current fixture implements verified local Auth/session binding, exact request replay, wallet/ledger transactions, read checkpoints, all eleven tutorial steps, post-tutorial construction/collection, and a limited P1 inventory/reward slice. It runs on a fresh local Supabase stack and loopback HTTP. It is not an approved deployed service or Alpha acceptance.

Use [EVIDENCE.md](EVIDENCE.md) for tested commits and raw logs. PR #242's tested merge checkout `910e51802bb55a2c8eeb947f28e81a76f46c3f5c` passed two independent 230-test pgTAP runs after the guarded 013 upgrade, local Auth/HTTP regression and populated inventory restore. Its SQL growth cases use controlled fixture timestamps; this is not a real-time adult progression or Unity run. The separately recorded PR #240 C# P1 probe covers inventory transactions and synthetic equip input. The recorded scope and fixture limitations below remain in force.

## Run a fresh disposable stack

Use Node 22, Docker, Supabase CLI and `psql`; the recorded baseline and workflows pin Supabase CLI 2.122.1. The C# mode also requires .NET 8. Use an isolated developer machine or runner: CLI-managed services can publish ports beyond the intended loopback HTTP listener. No hosted project, real account, production credentials or Supabase project link belongs in this fixture.

```sh
bash Backend/vs1/run-local.sh
bash Backend/vs1/run-local.sh --race
bash Backend/vs1/run-local.sh --serve-smoke
```

Every invocation creates an owner-only temporary project, assembles SQL candidates 001–012 in explicit order, seeds rules through the manifest resolver, applies the guarded 013 founder upgrade, runs pgTAP and lint, then destroys the project on exit. `--race` additionally exercises independent PostgreSQL processes, local Auth, hatch races, raw HTTP tutorial/build/inventory mutations, logical restore and bridge smoke. Exact duplicate requests, conflicting payloads, stale bindings, actual pre-commit connection termination and lost responses have distinct assertions. Process-startup timings are not database or battle performance benchmarks.

The migration candidates are private: RLS is enabled; game tables and internal functions have no client/API-role grants. The loopback handler uses privileged disposable `psql`, validates the typed response before COMMIT and sends it only after deferred constraints commit. It does not provide a production backend role, connection pool, retention/deletion policy, provider/region/legal admission or hosted deployment history.

## Editor bridge

```sh
bash Backend/vs1/run-local.sh --serve
```

The runner prints the **path** of an owner-only `editor-connection.json` outside Unity Assets. It contains synthetic account credentials and local Auth/API configuration. Keep it on the same isolated computer; do not commit it, log its contents or send it in chat. The foreground process owns its disposable database and descriptor; Ctrl+C shuts both down. Restarting creates a new fixture, rather than resetting an existing player.

The client performs local Auth password login and verifies UID before game bootstrap. A second session must explicitly take over. New gameplay commands wait for a coherent read; a retry keeps its original request ID, payload, config and optional expected revision. Only transport epoch changes after verified rebinding. The bridge has no plaintext/PlayerPrefs fallback and no Android login or platform keystore implementation.

## Available post-tutorial scope

| Surface | Implemented local behavior | Remaining boundary |
|---|---|---|
| `building.create`, `building.upgrade` | Pinned costs/levels, rotated footprints, occupancy, HQ and instance limits, available builders, paid jobs and completion | EXP_001 fixture only; queue insertion and cancel-preview admission are not implemented |
| `building.collect` | Starter farm and completed producers; atomic buffer-to-wallet transfer, exact retry and absolute delta | No arbitrary client reward amount, no land/obstacle expansion |
| Skills | Learn, upgrade and equip from pinned scroll/book/slot rules | Templates save/apply remain outside the approved action list |
| Gear/craft | Ownership/compatibility checks, equip/unequip, bound enhance/craft preview and atomic commit | Full bag read model is absent; the normal founder stays level 2, below the level-5 attack-slot requirement |
| Quest/mail | Earned lifetime/daily/weekly rights supported by existing server events, unique claims, expired daily mail and pending egg delivery | Profile visits, breeding and rewarded PvE have no trusted event producer; `mail.read` and full inbox views remain closed |

All of these still require a completed tutorial, coherent owner projection, current verified session and the fixture region enrollment. Founder catch-up evaluates the proven active idle DRG_001 history, persists the well-fed stage deadlines and publishes absolute snapshots under the UID lock. The birth-based mathematical bound is 25h with hunger never below 75, not a new gameplay timer; the existing fixture enrollment still expires after 2h. A biological age transition does not raise the normal founder above level 2. General feeding/XP, auto-feed, work, preserved, health-boundary or longer histories remain unsupported. A strictly stale unadmitted local tutorial.feed returns a durable VERSION_MISMATCH rejection so the sealed request can reconcile without a debit; exact previously committed receipts always win. Other stale requests retain their existing transport behavior. [Integration gaps and concrete next contracts](../vs2/INTEGRATION_GAPS.md) distinguish the implemented 013 scope from the remaining history and engine work.

Inventory HTTP shapes come from the existing `design_candidate_not_runtime` P1 schema, cross-checked with manifest-pinned `screen_actions`; this does not promote the full P1 wire contract or production flags. The ordinary bridge still disables `battle.resolve`.

## Cross-language inventory probe

```sh
dotnet build Client/Integration/TutorialE2E/TutorialE2E.csproj --configuration Release
export DRAVIO_E2E_DLL="$PWD/Client/Integration/TutorialE2E/bin/Release/net8.0/TutorialE2E.dll"
bash Backend/vs1/run-local.sh --p1-e2e
```

This mode first completes the actual tutorial with the C# client. A private test parent then supplies only the catalog-derived inventory inputs and expires an already earned daily right. C# exercises skill learn/upgrade/equip, craft preview/commit, enhance preview/commit and mail claim. It checks exact and late receipt replay, payload conflict, preview revision/epoch binding, explicit takeover, stale-session denial and authoritative wallet/skill deltas. Node independently reconciles items, gear identity/level/pity, claims and ledger charges. Inventory probes use an explicit internal candidate-schema codec; they do not open the default tutorial or Unity inventory allowlist. Gear tuple validation follows draft 2020-12 `prefixItems` with a closed tail.

The real level-2 founder must receive `LEVEL_INVALID` on equip. A second, clearly separate probe tests the positive equip/unequip path: it temporarily admits exactly that synthetic UID at the resolver-derived level/XP required for its test gear. All other rows retain the original constraint. It then restores the ordinary level-2 fixture and the exact original constraint. This proves wire/ownership/slot behavior on synthetic input, not gameplay earning level 5. It adds no general leveling route or default migration exception.

## Logical restore coverage

`restore-local.mjs` dumps only the game schema using the local PostgreSQL container's matching `pg_dump`, restores to a second disposable database in the same cluster and checks exact ordered table hashes, RLS/private grants, ledger/held-reservation reconciliation and immutable receipts. Minimal Auth user/session identities satisfy dependencies; this is not full Supabase Auth/Storage disaster recovery.

The new `restore-inventory-fixture.mjs` setup uses the completed HTTP account. It fills its nest with private test eggs, earns QST_001 at a test HQ2 and invokes the actual overflow claim; the pending egg keeps its server identity/genome. It then issues a real craft preview. Both tables must be nonempty in the dump. After exact restore comparison, isolated rollback cases reject stale preview epoch/config/revision/expiry/payload. A valid restored preview must commit once. A full restored nest must preserve the pending egg; opening the next catalog slot in private fixture setup permits one delivery of that same egg, with no repeated quest gold and no second grant under a new request ID. Original rejected and committed receipts remain immutable.

## Required checks

```sh
node --test Backend/vs1/tests/*.test.mjs Backend/vs2/tests/*.test.mjs
node GameData/check-all.mjs
node GameData/GCD-1.0/validate-p1-freeze.mjs
dotnet run --project Client/Integration/SliceWire.Tests/SliceWire.Tests.csproj --configuration Release
```

Record the tested source/checkout SHA and raw output for new DB/C# runs in EVIDENCE.md. A green workflow status or pure test does not establish device, provider, regional, legal, full engine or production readiness. Keep catalog values, feature flags, manifest and freeze decisions unchanged unless an explicitly reviewed contract change requires otherwise.

## Upgrade an existing disposable local database
`git pull` updates source files only; it does not migrate the PostgreSQL process already running under `--serve`.

From the terminal/environment that owns that disposable backend, the fixture doctor is read-only by default and requires both explicit identities:

```sh
node Backend/vs1/dev/fixture-doctor.mjs --project /absolute/dravio-vs1.ID --container supabase_db_PROJECT
```

It reports schema (`current_013`, `legacy_012`, or `incompatible`), migration readiness, enrollment state/counts and pending counts without credentials, UIDs or SQL. `current_013` needs no apply; `legacy_012` with migration `available` can use the same command plus `--apply-founder-catchup` after confirming this is the intended disposable stack. Current schema is a no-op on repeat. Remote Docker contexts, mismatched marker/project/container and hosted links are rejected. An expired enrollment or unsupported history is a separate recovery issue; the doctor does not renew it, reset an account or clear pending. A UI `FIXTURE_DENIED` alone cannot determine which enrollment condition failed. The earlier #242 evidence covers the original migration/run path, not execution of this new doctor.

The fresh runner emits `node Backend/vs1/lib/founder-catchup-migration.mjs` as a transaction after the original schema and seed. For a still-running older disposable fixture only, the same SQL can be reviewed and applied to its exact PostgreSQL container with `psql -X -v ON_ERROR_STOP=1`. It checks the exact legacy resolver-derived rules and original checkpoint bound before applying, adds private transition timestamps, replaces functions and updates only the fixture rule seed. Do not run against a hosted or production database. It does not extend enrollment, alter account/wallet/claim/request rows, or clear client pending. Take a backup and verify the container project ID before applying. Refresh the same account and retry the exact pending ID; if a feed is rejected as stale, read ready then submit a new explicitly chosen feed. Expired enrollment still requires separate recovery policy.
