# VS1 — disposable local backend

The current fixture implements verified local Auth/session binding, exact request replay, wallet/ledger transactions, read checkpoints, all eleven tutorial steps, post-tutorial construction/collection, reward egg incubation, bounded manual care and a limited P1 inventory/reward slice. It runs on a fresh local Supabase stack and loopback HTTP. It is not an approved deployed service or Alpha acceptance.

Use [EVIDENCE.md](EVIDENCE.md) for tested commits and raw logs. PR #242's tested merge checkout `910e51802bb55a2c8eeb947f28e81a76f46c3f5c` passed two independent 230-test pgTAP runs after the guarded 013 upgrade, local Auth/HTTP regression and populated inventory restore. Its SQL growth cases use controlled fixture timestamps; this is not a real-time adult progression or Unity run. The separately recorded PR #240 C# P1 probe covers inventory transactions and synthetic equip input. The recorded scope and fixture limitations below remain in force.

## Run a fresh disposable stack

Use Node 22, Docker, Supabase CLI and `psql`; the recorded baseline and workflows pin Supabase CLI 2.122.1. The C# mode also requires .NET 8. Use an isolated developer machine or runner: CLI-managed services can publish ports beyond the intended loopback HTTP listener. No hosted project, real account, production credentials or Supabase project link belongs in this fixture.

```sh
bash Backend/vs1/run-local.sh
bash Backend/vs1/run-local.sh --race
bash Backend/vs1/run-local.sh --serve-smoke
```

Every invocation creates an owner-only temporary project, assembles SQL candidates 001–012 in explicit order, seeds rules through the manifest resolver, applies guarded upgrades 013 (founder catch-up) and 014 (manual care), installs the reward hatchery (015), runs pgTAP and lint, then destroys the project on exit. `--race` additionally exercises independent PostgreSQL processes, local Auth, hatch races, raw HTTP tutorial/build/inventory/care/hatchery mutations, populated logical restore and bridge smoke. Exact duplicate requests, conflicting payloads, stale bindings, actual pre-commit connection termination and lost responses have distinct assertions. Process-startup timings are not database or battle performance benchmarks.

The migration candidates are private: RLS is enabled; game tables and internal functions have no client/API-role grants. The loopback handler uses privileged disposable `psql`, validates the typed response before COMMIT and sends it only after deferred constraints commit. It does not provide a production backend role, connection pool, retention/deletion policy, provider/region/legal admission or hosted deployment history.

## Editor bridge

> The Unity Editor client was retired on 2026-12-23 and lives on the `archive/unity-client` branch. The bridge remains a loopback fixture for the C# harness in [Integration](Integration/README.md). The Godot client uses `Backend/IslandServer`, not this bridge.

```sh
bash Backend/vs1/run-local.sh --serve
```

The runner prints the **path** of an owner-only `editor-connection.json` outside Unity Assets. It contains synthetic account credentials and local Auth/API configuration. Keep it on the same isolated computer; do not commit it, log its contents or send it in chat. The foreground process owns its disposable database and descriptor; Ctrl+C shuts both down. Restarting creates a new fixture, rather than resetting an existing player.

### PvE with ENGINE_V1

```sh
bash Backend/vs1/run-local.sh --pve-e2e    # disposable end-to-end check, then exits
bash Backend/vs1/run-local.sh --serve-pve  # Editor bridge with battle.resolve enabled
```

These modes install the private VS2 battle and Stage 2 schema after the baseline tests, then enable two loopback-only routes: `battle.resolve` (transaction A answers `pending`; an in-process worker claims, runs ENGINE_V1 and finalizes; the same request returns the stored receipt once settled) and the fixture-only `battle.replay` (`{battle_id}` → stored `replay_v1` as base64 for the same UID). `battle.replay` is not part of the slice contract. The founder must be juvenile (4860 s after birth) before PVE_001 admits it. `--serve-pve` therefore uses a controlled birth time, the same fixture technique as `pve-http-local.mjs`: inside the `tutorial.hatch_complete` transaction it backdates the starter hatch by 4900 s, so the tutorial dragon is battle-eligible right away. Its descriptor adds `"pve_engine": "ENGINE_V1"`; only then does the Editor bridge enable battle (see [Editor bridge PvE](https://github.com/nldanh13/wingstolight/blob/archive/unity-client/Client/tools/EditorBridge/README.md#pve-engine_v1-on-the-shared-gate)).

The client performs local Auth password login and verifies UID before game bootstrap. A second session must explicitly take over. New gameplay commands wait for a coherent read; a retry keeps its original request ID, payload, config and optional expected revision. Only transport epoch changes after verified rebinding. The bridge has no plaintext/PlayerPrefs fallback and no Android login or platform keystore implementation.

## Available post-tutorial scope

| Surface | Implemented local behavior | Remaining boundary |
|---|---|---|
| `building.create`, `building.upgrade` | Pinned costs/levels, rotated footprints, occupancy, HQ and instance limits, available builders, paid jobs and completion | EXP_001 fixture only; queue insertion and cancel-preview admission are not implemented |
| `building.collect_all` | Fresh disposable VS1 only, after all 11 steps. One transaction settles due jobs and all producers at one timestamp and publishes one revision. | Requires `expected_revision` and an empty payload. Exact retries preserve the receipt. No new rates or bonuses. |
| `building.collect` | Starter farm and completed producers; atomic buffer-to-wallet transfer, exact retry and absolute delta | No arbitrary client reward amount, no land/obstacle expansion |
| `egg.hatch_preview`, `egg.hatch_start`, `egg.hatch_claim` | Earned stored egg, one nest slot, reserved ownership, server deadline and explicit claim | Fresh 015 only. Breeding and research slots remain unavailable. |
| `dragon.feed` | Feed an active starter or earned hatchling. One transaction debits food and records hunger, XP, level and receipt. | Bounded active idle history. Preserved dragons cannot be fed. |
| Skills | Starter learns, upgrades and equips from pinned scroll/book/slot rules | Templates save/apply remain outside the approved action list |
| Gear/craft | Starter equipment compatibility, equip/unequip, bound enhance/craft preview and atomic commit | Full bag read model is absent; the level-5 attack-slot requirement is unchanged, and the positive equip fixture supplies synthetic food |
| Quest/mail | Earned lifetime/daily/weekly rights supported by existing server events, unique claims, expired daily mail and pending egg delivery | Profile visits, breeding and rewarded PvE have no trusted event producer; `mail.read` and full inbox views remain closed |

All of these still require a completed tutorial, coherent owner projection, current verified session and the fixture region enrollment. Founder catch-up evaluates the proven active idle DRG_001 history, persists the well-fed stage deadlines and publishes absolute snapshots under the UID lock. The birth-based mathematical bound remains 25h with hunger never below 75; the existing fixture enrollment still expires after 2h. Passive age transitions grant no XP. Auto-feed, work, preserved, health-boundary and longer histories remain unsupported. See [integration gaps and concrete next contracts](../vs2/INTEGRATION_GAPS.md) for the remaining history and engine work.

### Reward hatchery (015)

Use a fresh `--serve` or `--serve-pve` stack and rebuild the Editor bridge from the same checkout. The descriptor includes `supports_hatch: true` only after the server checks protected hatchery tables, the dispatcher fingerprint and resolver rules. Legacy stacks keep their original routes. There is no in-place hatchery upgrade. Keep older disposable islands running if their progress matters.

1. Finish the tutorial and upgrade HQ to level 2. Claim QST_001 for DRG_021, or win PVE_001 in the battle fixture for DRG_002.
2. Select a stored egg. Its 120-second preview is bound to the account, session, config, revision, egg and slot. Starting incubation removes the stored egg from the read model and reserves one ownership place.
3. Return after the server deadline. Small eggs take 30 minutes, medium eggs 45 and large eggs 60. The gameplay binding expires after 10 minutes. Reconnect and explicitly confirm takeover if prompted. The original job and its deadline survive that change of session.
4. Claim the ready job once. A free active slot puts the baby on the island. Otherwise the new dragon enters preservation. A ready egg stays pending until claimed. Replays of the original request return the recorded result.

In `--serve-pve`, active juveniles and adults can fight under ENGINE_V1. Eligibility is checked against the settled roster, and only participants receive battle XP. The controlled starter birth affects DRG_001 alone. The shortest well-fed growth interval after a reward claim is 4,860 seconds, so starting a small egg promptly matters within the two-hour enrollment. Larger hatchlings cannot reach juvenile in that window. Keep the local server running while away.

`--race` exercises the HQ2 quest, a failed response before commit, concurrent claims, binding expiry, reconnect and feeding. The logical restore compares all four hatchery tables, including their populated history. `--pve-e2e` also tests a starter solo battle and a two-dragon team after the first win. These tests move selected timestamps on disposable accounts to cover deadlines and growth. The Editor uses the catalog timers.

### Manual care history (014)

The existing core `dragon.feed` wire carries only `dragon_id` and positive `food_qty`. A successful ordinary feed consumes that quantity and grants the same number of XP, including at full hunger, as specified in D05/D06. TUT_010 retains its separate one-time 50-food/100-total-XP reward and its exact original receipt. Level comes from resolver-pinned `dragon_xp_levels`; the read model exposes level and milli-hunger, not a new XP field or progress bar.

`local_manual_feeds` stores version-1 immutable request provenance, order, server time and fixed-point before/after hunger. Reconstruction verifies the committed receipt and its one exact food debit against the hatch/tutorial anchor. It keeps the fractional remainder privately across repeated reads and stage costs; connection timezone does not change the anchor. Debit, history, XP, level, checkpoint, quest progress, revision and receipt settle under the same UID lock and transaction. Deferred guards reject direct XP writes, missing or inconsistent history and malformed terminal receipts. Existing daily/weekly/lifetime `feed_food` progress includes each ordinary debit once.

The founder's individual potential adjustment is not authored as an exact locus-to-cap mapping. Admission therefore rejects a command that reaches the lowest possible Common cap boundary derived from the pinned range, with `FEATURE_LOCKED` before debit. This is a supported-fixture boundary, not a changed gameplay cap, assumed neutral potential or XP bank. It does not prevent the ordinary tutorial/food path to level 3. Unproven history stays blocked. The separately developed VS2 event/XP migration needs a reviewed rebase onto this history; 014 refuses a database with that incompatible event table.

A strictly stale, previously unadmitted `tutorial.feed` or `dragon.feed` now has a durable `VERSION_MISMATCH` rejection, allowing the original sealed request to reconcile without a debit or revision rebasing. Exact previously committed or rejected receipts still win before new enrollment/admission checks. Other stale operations keep their existing transport behavior. New PostgreSQL/C# execution records for this change belong in EVIDENCE.md after the exact source is exercised; the historical #240/#242 records alone do not verify 014.

Inventory HTTP shapes come from the existing `design_candidate_not_runtime` P1 schema, cross-checked with manifest-pinned `screen_actions`; this does not promote the full P1 wire contract or production flags. The ordinary bridge still disables `battle.resolve`.

## Cross-language inventory probe

```sh
dotnet build Backend/vs1/Integration/TutorialE2E/TutorialE2E.csproj --configuration Release
export WINGS_E2E_DLL="$PWD/Backend/vs1/Integration/TutorialE2E/bin/Release/net8.0/TutorialE2E.dll"
bash Backend/vs1/run-local.sh --p1-e2e
```

This mode first completes the actual tutorial with the C# client. A private test parent then supplies only the catalog-derived inventory inputs and expires an already earned daily right. C# exercises skill learn/upgrade/equip, craft preview/commit, enhance preview/commit and mail claim. It checks exact and late receipt replay, payload conflict, preview revision/epoch binding, explicit takeover, stale-session denial and authoritative wallet/skill deltas. Node independently reconciles items, gear identity/level/pity, claims and ledger charges. Inventory probes use an explicit internal candidate-schema codec; they do not open the default tutorial or Unity inventory allowlist. Gear tuple validation follows draft 2020-12 `prefixItems` with a closed tail.

The real level-2 founder must first receive `LEVEL_INVALID` on equip. For the positive equip/unequip probe, the private parent records a clearly labeled synthetic food input in the ledger, then calls the actual manual-feed handler to reach the resolver-derived level/XP required for its test gear. It preserves all founder constraints and immutable feed history; no direct level/XP write, temporary CHECK exception or level reset is used. This validates the positive equip path using synthetic input, not the availability of enough ordinarily earned food for level 5.

After that inventory probe, `--p1-e2e` invokes the separate fresh-account C# care scenario in `Backend/vs1/Integration/TutorialE2E/orchestrate-care.mjs`. To target just that scenario, use the same build and `WINGS_E2E_DLL` setup followed by `bash Backend/vs1/run-local.sh --care-e2e`. This path uses the tutorial, harvest and existing reward flow, the pinned XP gap to level 3, durable pending/replay and independent database reconciliation. It adds no public grant endpoint.

## Logical restore coverage

`restore-local.mjs` dumps only the game schema using the local PostgreSQL container's matching `pg_dump`, restores to a second disposable database in the same cluster and checks exact ordered table hashes, RLS/private grants, ledger/held-reservation reconciliation and immutable receipts. Minimal Auth user/session identities satisfy dependencies; this is not full Supabase Auth/Storage disaster recovery.

The new `restore-inventory-fixture.mjs` setup uses the completed HTTP account. It fills its nest with private test eggs, earns QST_001 at a test HQ2 and invokes the actual overflow claim; the pending egg keeps its server identity/genome. It then issues a real craft preview. Both tables must be nonempty in the dump. After exact restore comparison, isolated rollback cases reject stale preview epoch/config/revision/expiry/payload. A valid restored preview must commit once. A full restored nest must preserve the pending egg; opening the next catalog slot in private fixture setup permits one delivery of that same egg, with no repeated quest gold and no second grant under a new request ID. Original rejected and committed receipts remain immutable.

`restore-care-fixture.mjs` requires at least two committed manual-feed rows before backup. After restoring exact table hashes, it reconstructs a matching canonical raw command for every saved feed and verifies unchanged receipts without another debit or XP grant. A different PostgreSQL connection timezone and a rolled-back microsecond catch-up preserve the same history and fractional remainder; attempts to rewrite restored history fail. These are logical restore checks on a disposable cluster, not an enrollment extension or a reusable player database policy.

## Required checks

```sh
node --test Backend/vs1/tests/*.test.mjs Backend/vs2/tests/*.test.mjs
node GameData/check-all.mjs
node GameData/GCD-1.0/validate-p1-freeze.mjs
dotnet run --project Backend/vs1/Integration/SliceWire.Tests/SliceWire.Tests.csproj --configuration Release
```

Record the tested source/checkout SHA and raw output for new DB/C# runs in EVIDENCE.md. A green workflow status or pure test does not establish device, provider, regional, legal, full engine or production readiness. Keep catalog values, feature flags, manifest and freeze decisions unchanged unless an explicitly reviewed contract change requires otherwise.

## Upgrade an existing disposable local database
`git pull` updates source files only; it does not migrate the PostgreSQL process already running under `--serve`.

From the terminal/environment that owns that disposable backend, the fixture doctor is read-only by default and requires both explicit identities:

```sh
node Backend/vs1/dev/fixture-doctor.mjs --project /absolute/wings-vs1.ID --container supabase_db_PROJECT
```

It reports schema (`current_015`, `current_014`, `current_013`, `legacy_012`, or `incompatible`), founder/manual-care migration readiness, enrollment state/counts, pending counts and the manual-feed row count without credentials, UIDs or SQL. Read-only inspection checks resolver rules, function fingerprints, RLS and exact care-trigger table/event/function bindings. `legacy_012` with `migration: available` can explicitly add `--apply-founder-catchup` for 012→013. An exact `current_013` with `manual_care_migration: available` can explicitly add `--apply-manual-care` for 013→014. Each command performs only its selected upgrade; the flags cannot be combined. An already applied upgrade is a no-op. Remote Docker contexts, mismatched marker/project/container and hosted links are rejected. An expired enrollment or unsupported history is a separate recovery issue; the doctor does not renew it, reset an account or clear pending. A UI `FIXTURE_DENIED` alone cannot determine which enrollment condition failed. Use EVIDENCE.md for the tested revision of the doctor.

The fresh runner emits `founder-catchup-migration.mjs` and then `manual-care-migration.mjs` as separate guarded transactions after the original schema and seed. The operator-facing doctor additionally binds the explicit disposable project and PostgreSQL container, then rechecks source fingerprints in the DDL transaction. 014 accepts only the expected 013 source and original tutorial XP rows; it adds private rules/history and replaces the reviewed functions and guards. It does not rewrite account/wallet/claim/request rows, extend enrollment or clear client pending. Refresh the same account and retry the exact pending ID; after a terminal stale rejection, read ready before a new explicitly chosen feed. Expired enrollment uses the explicit recovery command below.

For `current_014`, `build_settlement: ordered` means a successful manual feed resolves due construction before advancing the farm clock. A starter farm earns at its old rate through the upgrade deadline and at the new rate afterward, even if feeding is the first action after that deadline. The feed and completed jobs share one revision.

`build_settlement: legacy` identifies the original 014 feed function. Keep the original VS1 `--serve` process open. Stopping it destroys the disposable island. Finish pending operations, stop Play, disconnect Editor diagnostics, and append `--apply-build-settlement` to the inspection command above. Check for `build_settlement: ordered`. Repeating it on an ordered fixture is a no-op. The transaction verifies the old functions and replaces only the manual feed function. It cannot repair already inconsistent production history, renew enrollment or patch a running VS2 battle stack. Fresh fixtures and new upgrades from 013 include the fix.

### Lifetime quest progress on an existing island

Fresh VS1 stacks include the read-only projection in `014_quest_progress.sql`. After tutorial completion the read shows the next unfinished milestone in each supported HQ, collection, feeding and construction chain. Totals come from server levels, finished builds and ledger entries. A partial milestone has both claim flags false. Only the existing reward rights can grant a claim. The wire fields, session and earned history stay unchanged.

For an existing `current_014` fixture showing `quest_progress: earned_only`, keep the original server terminal open. Finish any pending operation, exit Play, disconnect diagnostics and run the same inspection command with `--apply-quest-progress`. The transaction verifies the source and replaces only the private quest read function. It works with either recognized 014 feed version. A second invocation on `quest_progress: visible` does nothing. Unknown versions and pending writes block the change. Reconnect and refresh the island. Do not stop the original server to update an existing island.

### Explicit recovery of an expired disposable Editor island

Keep the original serve process open. Stop Play and disconnect the Editor diagnostics window. Inspect first with the command above. For one expired plain VS1 account at TUT 11/11 on `current_014` or `current_015`, append `--renew-expired` to that same command. The operator must opt in each time. The transaction checks active account, pending requests, config and founder history under lock. Only fixture_region_until changes, for up to two hours from database time and never beyond the founder proof window. An active enrollment cannot be extended. No auth token, session, pending command or reward is renewed. Inspect again after any interrupted call.

Reconnect using the same descriptor. If authentication expired, sign in again and explicitly confirm any session transfer. Read a fresh checkpoint before retrying any protected pending request with its original ID. A generic client error alone does not establish expiry.

## Island-wide harvest on a fresh local stack

The runner installs `014_collect_all.sql` after the manual-care and quest projections. The foreground Editor descriptor advertises `collect_all: true` only when the procedure exists. Keep older sessions running if their progress matters. Their descriptor supports single-site collection and does not acquire the new route by changing the JSON. Stopping a disposable runner destroys that island.

The local command follows `UI_island_harvest_all` and the closed vertical-slice request and response schemas. It uses the existing UID lock and request registry. Replaying a recorded request returns its stored receipt. A fresh request at an older revision receives a terminal `VERSION_MISMATCH`. The server settles active production clocks and due upgrades before emptying whole units. It retains fractional progress and never pays both representations of the starter farm. Each positive source has one ledger line. The result lists sites in stable ID order and groups wallet deltas by resource. A valid empty collection has empty arrays and no wallet effect. Daily action counts use distinct request IDs. Quantity milestones use the amounts actually credited.

The pgTAP suite covers task eligibility, repeated resources, upgrade boundaries, rollback and empty results. `bash Backend/vs1/run-local.sh --race` also exercises concurrent HTTP requests, ambiguous results and rollback before commit. These checks are limited to disposable local integration.
