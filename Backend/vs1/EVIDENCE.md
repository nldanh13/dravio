# VS1 local baseline evidence

Status: verified fixture baseline, NOT VS1 gate acceptance or production readiness.

## PR #249 — combined manual feeding and battle XP, 2026-12-13

Tested [code head](https://github.com/nldanh13/wingstolight/commit/edd430169ec1d25534a90505ab672c882717f91d) `edd430169ec1d25534a90505ab672c882717f91d` on main `fc754f310edb7954aa5dd4e9d808242b90ed77bf`. Actions checked out `ebd24a62c85724ea1e008a31afaaa3a260e55967`. An [earlier VS1 run](https://github.com/nldanh13/wingstolight/actions/runs/49124655213/job/151113567906) detected the wrong diagnostic for a missing receipt result (test 142). The fix validates receipt provenance before revision order and checks the admission revision. The regression assertion remains unchanged.

The [VS2 database job](https://github.com/nldanh13/wingstolight/actions/runs/49124965278/job/151114535157) ran `bash Backend/vs2/run-local-db.sh` with Node v22.23.5, Docker 29.4.2, Supabase CLI 2.122.1, psql 18.7 and PostgreSQL 17.11. All 37 pgTAP checks passed, lint found no schema errors and both crash probes recovered. Raw scenario output follows.

```text
2026-12-13T15:03:17.0548857Z PASS DRG_001 baby -> juvenile, 4860s, immutable events, rollback, concurrent reads and delta
2026-12-13T15:03:22.5829456Z {"status":"PASS","stages":4,"first":4,"repeat":3,"loss":1,"capped":1,"ledger":14,"eggs":4,"xp":703,"manual_feeds":2,"busy_denied":true,"rollback":true,"stale_fenced":true,"concurrent_finalize":true,"worker_results":"synthetic","hq2":"fixture"}
```

One disposable Auth account completed the tutorial and crossed the juvenile boundary. The two manual feeds spent 1 and 2 food. Between them PVE_001 awarded 30 XP, so the second feed recorded 131 XP before its debit. Duplicate requests, including concurrent retries, preserved the receipts. A new feed during reservation was denied. After nine scripted outcomes and a same-session bootstrap, the DB retained 100 tutorial XP + 3 manual XP + 600 battle XP. A direct write omitting manual XP was rejected. Hatch origin, worker outcomes and HQ2 were controlled test inputs. This run covers persistence and replay only, without a real combat engine or a fresh sign-in.

[VS2 preflight](https://github.com/nldanh13/wingstolight/actions/runs/49124965377/job/151114536006) passed 21/21 Node tests and 114 JSON checks. Standalone freeze passed locally with 91 pins, 53 baseline catalogs, 15 contracts and `production_allowed:false`.

All six workflows passed on that code head. The [VS1 DB job](https://github.com/nldanh13/wingstolight/actions/runs/49124965318/job/151114536014) reported `Files=6, Tests=292`, `Result: PASS` and clean lint independently for `--race` and `--serve-smoke`. The [Client integration workflow](https://github.com/nldanh13/wingstolight/actions/runs/49124965280) passed the battle lifecycle, inventory/manual care and tutorial/Editor bridge jobs.

## PR #249 — VS2 local founder and battle settlement, 2026-12-12

Tested [PR #249](https://github.com/nldanh13/wingstolight/pull/249) code head `0949b6ea45c950da87b5223a621884bef7f8ca8d`, Actions checkout `002867a21c6e730c3b7d5c2d50bfd07ff3d01230` against main `9bfe54810282ddb0ec9ad35c426b16822e75aaae`. The first [DB attempt](https://github.com/nldanh13/wingstolight/actions/runs/48990058072/job/150682294294) passed pgTAP and failed lint on one unused variable and two JSONB initializers. The corrected job kept warning-level lint enabled.

- [Node 22 preflight](https://github.com/nldanh13/wingstolight/actions/runs/48990446283/job/150683506131) ran `node --test Backend/vs2/tests/*.test.mjs` with 21 passed, 0 failed and 0 skipped. `node GameData/check-all.mjs` ended with 114 JSON files and OK.
- [Disposable DB log](https://github.com/nldanh13/wingstolight/actions/runs/48990446274/job/150683506153) ran `bash Backend/vs2/run-local-db.sh` with Node v22.23.5, Docker client/server 29.4.2, Supabase CLI 2.122.1, psql 18.7 and PostgreSQL 17.11. The separate synthetic race suite reported 100 same identities, 100 competing identities, 10 worker claims and 100 abort retries. Both killed transactions rolled back and were retried. No grants were written by the abort suite.
- The standalone local Node v22.24.0 run of `node GameData/GCD-1.0/validate-p1-freeze.mjs` returned PASS, 91 source pins, 53 baseline catalogs, 15 contracts and `production_allowed:false`.

Selected lines copied from the completed DB job

```text
2026-12-12T15:18:55.2307826Z Files=1, Tests=37,  0 wallclock secs ( 0.02 usr +  0.01 sys =  0.03 CPU)
2026-12-12T15:18:55.2308654Z Result: PASS
2026-12-12T15:18:56.8710730Z No schema errors found
2026-12-12T15:19:06.7209225Z PostgreSQL server 17.11
2026-12-12T15:19:16.8947460Z PASS DRG_001 baby -> juvenile, 4860s, immutable events, rollback, concurrent reads and delta
2026-12-12T15:19:21.7959722Z {"status":"PASS","stages":4,"first":4,"repeat":3,"loss":1,"capped":1,"ledger":14,"eggs":4,"xp":700,"rollback":true,"stale_fenced":true,"concurrent_finalize":true,"worker_results":"synthetic","hq2":"fixture"}
```

The scenario uses disposable Supabase Auth and real PostgreSQL transactions. It sets the hatch deadline before birth, waits across the actual juvenile boundary and checks one immutable transition, revision rollback and delta. It runs PVE_001–004 with scripted worker outputs and a controlled HQ2 for the last two stages. It checks seven paid claims, terminal replay, concurrent finalization and a shared UTC repeat cap on one day. It does not wait across UTC midnight, simulate combat, demonstrate normal HQ progression or enable a gameplay route. The Editor and separate abort-only HTTP probe retain their existing boundaries.

## PR #250 — manual care, concurrency and nonempty restore

Tested PR [#250](https://github.com/nldanh13/wingstolight/pull/250) head `8521751bef404646e950a7c0bab8e9ec82b33a03`, Actions merge checkout `aedce8b29875d637768894b7cf049be5d310a5e9` over base `9bfe54810282ddb0ec9ad35c426b16822e75aaae`. All seven workflows completed successfully at this checkpoint. The head and tested merge have the same tree `af6761985364c2c5f2abbcd18f447d9f28f704ad`. The completed raw logs below were read; these observations cover the disposable local Auth/HTTP/PostgreSQL/.NET fixture. This evidence update changes only this Markdown file after the verified code/test tree.

### Ordinary-account care through C# and the database

The [P1 inventory and manual-care log](https://github.com/nldanh13/wingstolight/actions/runs/49090589682/job/151005954566) reports a separately provisioned ordinary tutorial account, with no injected food, direct XP/level update or backdated birth. After the existing tutorial, harvest and construction/quest path it had 651 food. The resolver-derived manual feeding consumed 254, leaving **397 food**, and changed the founder from **Lv2 / total XP100 to Lv3 / total XP354**.

The independent SQL reconciliation found **one committed manual receipt, one manual-feed journal row and one food debit of 254**, three rejected manual receipts, the original 11 tutorial claims and one tutorial-feed receipt, and zero wallet/ledger mismatches. The journal retained history version 1, ordinal 1 and XP-before 100. The C# report confirmed all of these fault boundaries:

- An actual feed transport child was terminated after the server committed and before client reconciliation. A verified new login required explicit takeover; the old session was denied.
- Reconstructing the encrypted pending command retained its request ID, config, original revision and payload. Retry returned the exact committed receipt and did not repeat the debit or XP grant.
- Same ID with changed food quantity conflicted. Insufficient food and a non-owned dragon produced terminal rejections without asset changes.
- A separately saved but never sent command became stale after a real read advanced the revision. Its original identity returned durable `VERSION_MISMATCH`, reconciled, and replayed the same rejection.
- The original tutorial-feed receipt remained byte-equivalent after the manual level change.

The parent retained an ephemeral key, ciphertext test store and validated read. This proves the stated process/transport boundary, not whole-app durable storage, Windows DPAPI, Unity or device behavior.

### Separate synthetic-food gear probe and baseline regression

The same job's separate inventory account reached the pinned equip level 5 by an actual manual-feed transaction using **1,343 explicitly injected food**, recorded in its ledger. It reported `equip_reached_by_manual_feed:true`, one manual-feed row, unchanged founder constraints and `ledger_mismatch:0`. The injected-food probe establishes equip/unequip behavior at the required checkpoint; it is not an ordinary player earning that food or reaching Lv5 during the care scenario above.

The [VS1 DB/HTTP/restore/smoke log](https://github.com/nldanh13/wingstolight/actions/runs/49090589669/job/151005954283) reported **six pgTAP files / 292 tests, PASS** in both the `--race` and independently created `--serve-smoke` stacks. The SQL cases include controlled juvenile/adult clocks, split versus grouped food, overfill without a hunger bank, held food, busy/cap/ownership denials, immutable and malformed history, timezone independence, stale pending and microsecond settlement. These controlled-age cases are not an elapsed real-time adult journey. Doctor recognized `current_014` and both migrations as already applied, with no enrollment renewal.

The separate HTTP care actor reported two committed feeds. Four concurrent copies of one request produced one debit/event; two different requests competing for the final food produced one commit and one rejection. Actual PostgreSQL termination before commit and precommit response-validation failure both rolled back the full transaction. Exact earlier receipt replay and `ledger_mismatch:0` passed. This actor inherited the construction/inventory fixture setup and is distinct from the ordinary C# account above.

PostgreSQL **17.11** restored dump SHA-256 `7df876a732b9882cb4aae8c679c98a0ef5050ad93fb1ca20e0b1a74f38c33dc0`. The dump contained **two manual-feed rows**, one care-rules row, one inventory preview and seven reward eggs. Exact table hashes, RLS, ledger reconciliation, original feed request/receipt replay, connection-timezone independence, the microsecond remainder and append-only history all passed. The restore report recorded `manual_feed_rows:2`, `exact_receipts:2`, `timezone_independent:true`, `microsecond_remainder_preserved:true` and `history_immutable:true`. The existing restored-preview and once-only pending-egg delivery checks also passed. This is a logical game-schema restore in the same disposable cluster with minimal Auth dependencies, not full Supabase recovery or a renewed enrollment.

The [client-core job](https://github.com/nldanh13/wingstolight/actions/runs/49090589665/job/151005954164) passed **405/405 .NET tests**, with zero skipped; static Unity compatibility, Core/Domain assembly boundaries, Android fixture isolation, action routes and localization checks passed. The [raw-wire/doctor/restore comparison job](https://github.com/nldanh13/wingstolight/actions/runs/49090589675/job/151005954288) passed **25/25 Node tests**, including exact receipt-field mismatches and strict decoder object representations. These do not execute Unity or a device.

GameData checked 114 JSON files. The standalone freeze check passed with 91 source pins, 53 baseline catalogs, 15 contracts and `production_allowed:false`. The [current-checkout battle lifecycle](https://github.com/nldanh13/wingstolight/actions/runs/49090589682/job/151005954635) and [pinned/current tutorial compatibility](https://github.com/nldanh13/wingstolight/actions/runs/49090589682/job/151005954324) also passed. Draft PR #249 is not part of this checkpoint. Actual Unity PlayMode/IMGUI, Windows DPAPI with HTTP, Android and device acceptance remain unverified for this upgrade.

## PR #242 — restricted founder catch-up verified in the disposable DB

Tested PR [#242](https://github.com/nldanh13/wingstolight/pull/242) head `beec49882760072bb70d139af23f351e71a03547`, Actions merge checkout `910e51802bb55a2c8eeb947f28e81a76f46c3f5c` over base `0a78535af2f6d2f8172dce3aca4f3576c4254ddb`. The completed [raw DB job log](https://github.com/nldanh13/wingstolight/actions/runs/48916380792/job/150444325577) was read to establish these observations; the checkout SHA is printed by the checkout step.

- The `--race` stack and the independently created `--serve-smoke` stack each reported `Files=6, Tests=230`, `Result: PASS`; `early-tutorial.test.sql` passed in both. The added SQL cases use controlled fixture timestamps for 901s/2148s catch-up, the 25h well-fed bound, exact juvenile/adult threshold arithmetic, a persisted juvenile read, a delayed tutorial feed, and exact replay of the stale-feed rejection without a debit. This is not a real-time adult journey or a general activity-history test.
- The actual loopback tutorial completed 11 steps and 11 exact retries, with one founder still `age:"baby"`, `final_level:2`. Inventory fault probes rolled back `craft.commit`, `gear.enhance` and `mail.claim`; the concurrent checks reported one craft instance, one enhance debit and one mail grant. Both local bridge smoke runs reported verified local Auth, bootstrap, mutation retry, delta, explicit takeover and stale-session denial. They did not run Unity.
- PostgreSQL `17.11` restored dump SHA-256 `4c31c56228f627ab74dd8be2818c85135dd5625ad9c734c52f9f0ed707d6fa7b`. It included two starter dragons, one preview and seven reward eggs. Exact table hashes, `ledger_mismatch:0`, unchanged receipt replay and RLS passed. Restored preview binding/once-only consumption and pending-egg identity/delivery checks passed. The log does not establish restore of an already-grown founder or full Supabase recovery.
- The runner recorded Node `v22.23.5` and Supabase CLI `2.122.1`. GameData finished with 114 JSON and `OK`; standalone freeze reported PASS, 91 pins, 53 baseline catalogs, 15 contracts and `production_allowed:false`.

Enrollment still expires after 2h. The 25h mathematical bound does not provide a longer-lived account, general feeding/XP, reachable Lv5 equip, playable PvE, Windows DPAPI/Unity or Android evidence. Those require their own implementation and executed evidence.

## PR #240 — cross-language P1 and nonempty inventory restore verified

Tested PR [#240](https://github.com/nldanh13/wingstolight/pull/240) head `672fa8a80f254d33ee4c689d1f8be61bd9b2ddf5`, Actions merge checkout `6609ec303d50980ff705d08adb72a95670d40b9e` over base `325798e84df8e52d7d67dcfee819b0e6c9d70ffb`. The raw logs below were read after the jobs completed successfully. Scope is the disposable local Auth/HTTP/PostgreSQL/.NET fixtures, not a deployed service, full bag/inbox projection, general leveling, playable PvE, Unity/device or Alpha acceptance.

The runners recorded Node `v22.23.5`, .NET SDK `8.0.428`, Docker client/server `29.4.2`, Supabase CLI `2.122.1`, PostgreSQL server `17.11` and `psql` client `18.7`. Logical dump uses the matching server-container `pg_dump`.

### VS1 database, real HTTP and restore

Both `--race` and the independently created `--serve-smoke` stack reported `Files=6, Tests=210`, `Result: PASS`. Real local Auth verified two sessions, 100 takeover retries, tampered-token denial, old-session denial and logout denial. The HTTP inventory crash probes reported rolled-back `craft.commit`, `gear.enhance` and `mail.claim`, one concurrent craft instance, one enhance debit and one mail grant. [Raw DB/HTTP/restore/smoke log](https://github.com/nldanh13/wingstolight/actions/runs/48900205840/job/150388998734)

The PostgreSQL 17.11 dump SHA-256 was `26ef379a99e2a967a3795002efb23abdf83b49ac8f4faeab8b79c694a41b9fe0`. The dump included **one `local_previews` row and seven `local_reward_eggs` rows**, including the pending overflow egg, plus one active build job, two producers and one held reservation. The log recorded exact restored table hashes, `ledger_mismatch:0`, unchanged receipt replay and RLS. After hash comparison the restored database executed the new mutation cases:

```json
{"nonempty_pending_egg":true,"nonempty_preview":true,"preview_rejections":["epoch","config","revision","expiry","payload"],"restored_preview_commits_once":true,"full_nest_preserves_egg":true,"egg_delivery_once":true,"egg_identity_unchanged":true}
```

Those results include actual preview consumption and same-ID replay, rejection of a new request reusing the preview, full-nest rejection, and delivery of the original pending egg after private fixture setup opens a catalog slot. The repeated request cannot turn the old rejected receipt into a grant or repeat the quest's gold. The dump covers only game schema with minimal Auth dependencies in the same disposable cluster; it is not full Supabase disaster recovery.

### C# P1 inventory

The new `--p1-e2e` job ran the 210-test SQL baseline and completed the real C# tutorial first: 11 steps, 11 exact retries, epoch 2, food 650 and revision 11. The ordinary level-2 inventory phase then reported **6 commits, 5 rejections and 22 exact retries**, epoch 4, revision 19, `seeded_level:false`. It exercised skill learn/upgrade/equip, craft preview/commit, enhance preview/commit and earned mail claim, including stale preview revision/epoch, payload conflict, explicit takeover, stale-session denial and authoritative wallet/skill reads. [Raw P1 inventory log](https://github.com/nldanh13/wingstolight/actions/runs/48900205827/job/150388998570)

The separate synthetic equip-level phase reported **2 commits, 2 rejections and 8 exact retries**, epoch 5, revision 23, `seeded_level:true`. The Node database reconciliation reported eight committed actions, one craft instance, one enhance debit, one mail grant, skill level 2, `equip_requires_synthetic_level:5`, `default_founder_constraint_restored:true` and `ledger_mismatch:0`. The ordinary founder still rejects equip below level 5; this second probe verifies slot/ownership/wire handling on scoped fixture data, not a gameplay path that earns level 5. The log explicitly retained `full_bag_projection:false` and `unity_or_production:false`.

### Regression evidence and local checks

- The cross-language compatibility probe passed against pinned backend `0248e89c962e054d8454487ab996561ae792c191` with 165 pgTAP tests and C# reconciliation of 11 claims, one farm/dragon/feed and food 650. The current checkout Editor bridge then passed 11 steps, 12 exact retries, one extra food collection, construction and `CELL_OCCUPIED` outside the boundary; final epoch 2, food 651, revision 20. [Raw cross-language log](https://github.com/nldanh13/wingstolight/actions/runs/48900205827/job/150388998189)
- The battle HTTP lifecycle passed four stage IDs, four pending retries, four BUSY responses, four aborts, takeover and stale-session denial with unchanged wallet/ledger/claims/revision. It explicitly reported `engine:false` and `reward_settlement:false`. [Raw battle lifecycle log](https://github.com/nldanh13/wingstolight/actions/runs/48900205827/job/150388998470)
- The independent VS2 database job passed 37 pgTAP tests, 100 identical requests, 100 competing identities, ten worker claims, 100 abort retries, actual prepare/abort crash rollback and retry, cross-UID denial and stale-worker fencing; ledger writes and reward claims remained zero. [Raw VS2 database log](https://github.com/nldanh13/wingstolight/actions/runs/48900205758/job/150388997878)
- The VS1 job ended with 114 JSON files and `OK`; standalone freeze reported PASS, 91 source pins, 53 baseline catalogs, 15 contracts and `production_allowed:false`. Local preparation also built TutorialE2E with .NET 8.0.428, passed SliceWire.Tests including the closed gear tuple and opt-in local codec cases, and passed 35 combined VS1/VS2 Node tests. Those pure/local checks are distinct from the runtime observations above.

## P1 inventory and reward claim fixture

Tested PR [#238](https://github.com/nldanh13/wingstolight/pull/238) head `35b0297c826fc7d61d6d8476a009f4ef89882e30` on Actions merge checkout `e2d2b17cf16db9f971723bef82313a23aa460a54`. These observations cover the disposable PostgreSQL, Auth, loopback HTTP and .NET fixtures on the runner. Unity/device, deployed service and Alpha runtime acceptance remain unverified.

- The race run and independent serve-smoke run each reported `Files=6, Tests=210` and `Result: PASS`. The HTTP harness reported `{"p1_inventory":{"crash_rolled_back":["craft.commit","gear.enhance","mail.claim"],"concurrent_craft_instances":1,"enhance_debits":1,"mail_grants":1,"skill_level":2}}`. Each crash terminated an actual PostgreSQL connection after the handler returned a committed result and before transaction commit. [DB and HTTP log](https://github.com/nldanh13/wingstolight/actions/runs/48858054351/job/150241099491)
- PostgreSQL 17.11 restored dump SHA-256 `509bfa900b1eb0057821007a2cfc5229fb45e07622427b7034bfff57b2c3d994`. Restored rows included five item stacks, three skills, one gear instance and eight reward rights. The log recorded `"exact_table_hashes":true,"ledger_mismatch":0,"receipt_replay":"unchanged","rls":true`. The registry replay check exercises persisted hashes at the DB boundary. Full-bag egg delivery ran inside the rolled-back pgTAP transaction, so this dump contained zero reward eggs. [Restore log](https://github.com/nldanh13/wingstolight/actions/runs/48858054351/job/150241099491)
- Raw wire logged `# tests 14`, `# pass 14`, `# fail 0`. The .NET editor-bridge probe read QST_021, claimed it, replayed the original request and checked the claimed flag in the delta. It recorded `"steps":11,"exact_retries":12,"epoch":2,"food":651,"level":2,"age":"baby","revision":20`. The separate pinned compatibility probe finished at revision 11. [Wire log](https://github.com/nldanh13/wingstolight/actions/runs/48858054324/job/150241099078) · [C# E2E log](https://github.com/nldanh13/wingstolight/actions/runs/48858054376/job/150241099543)
- The independent VS2 database and abort-only battle lifecycle regression jobs passed. [VS2 database](https://github.com/nldanh13/wingstolight/actions/runs/48858058472/job/150241113048) · [Battle E2E](https://github.com/nldanh13/wingstolight/actions/runs/48858054376/job/150241099031)
- `node GameData/check-all.mjs` finished with `114 file JSON đã kiểm tra.` and `OK`. The standalone `node GameData/GCD-1.0/validate-p1-freeze.mjs` returned `{"status":"PASS","source_pins":91,"baseline_catalogs":53,"contracts":15,"production_allowed":false,"scope":"freeze integrity, no runtime/Alpha evidence"}`. [Validation logs](https://github.com/nldanh13/wingstolight/actions/runs/48858054351/job/150241099491)

## Post-tutorial island construction

PR [#237](https://github.com/nldanh13/wingstolight/pull/237), tested head `5c784a61d53307ff3d06001208a936cbec461db4`, Actions merge checkout `627acc8a12a68b03d5119a52e4dee498b728e3af`, base `f89c9ff9880f864c623e13c4fb491e273f187b70`. Runtime scope is the disposable Auth/PostgreSQL/loopback HTTP fixture and the .NET client probe.

- The raw wire job logged `# tests 14`, `# pass 14`, `# fail 0`. [Wire log](https://github.com/nldanh13/wingstolight/actions/runs/48849438408/job/150210599074)
- Both the race run and the independent serve-smoke run logged `Files=6, Tests=178`, `Result: PASS`. The PostgreSQL process termination test observed `"build_crash_before_commit":"rolled back"`. The overlap race logged `["rejected","committed"]`, the final-worker race `["committed","rejected"]`. Two producers completed and a harvest collected one stone. The PostgreSQL 17.11 dump restored one active job and two producers with `"exact_table_hashes":true,"ledger_mismatch":0,"receipt_replay":"unchanged"`. [DB, race, restore and smoke log](https://github.com/nldanh13/wingstolight/actions/runs/48849438267/job/150210598355)
- On the current checkout the .NET client finished TUT_011, collected one additional food, placed a sawmill in EXP_001 and received `CELL_OCCUPIED` for a footprint extending past the boundary. The log records job `0672f377-d35d-4d26-b49c-4a048fb55284`, 12 exact retries, epoch 2, food 651 and revision 19. The historical pinned-backend compatibility run in the same job finished at revision 11. [C# E2E log](https://github.com/nldanh13/wingstolight/actions/runs/48849438237/job/150210598362)
- The VS2 database regression and the explicit abort-only battle lifecycle E2E also passed. [VS2 DB](https://github.com/nldanh13/wingstolight/actions/runs/48849438449/job/150210599121) · [Battle E2E](https://github.com/nldanh13/wingstolight/actions/runs/48849438237/job/150210597804)
- Local `node GameData/check-all.mjs` exited 0 with `114 file JSON đã kiểm tra.` and `OK`. The separate `validate-p1-freeze.mjs` run returned `PASS`, 91 source pins, 53 baseline catalogs, 15 contracts and `production_allowed:false`. [GameData check](https://github.com/nldanh13/wingstolight/actions/runs/48849438382/job/150210598583)

## Commit a16c9475b1c2e59f7ed767adc1f5d2632d466b0b

- GitHub Actions PR merge checkout 273d2ed85a3557225b13b6e64c685debef2e7e01, base 04e8cd4934366b7773092c7b8b0c94d66fb263e0.
- Database: https://github.com/nldanh13/wingstolight/actions/runs/48120879373 (job 147670801624), passed.
- Raw wire/schema: https://github.com/nldanh13/wingstolight/actions/runs/48120879286, passed.
- GameData/docs: https://github.com/nldanh13/wingstolight/actions/runs/48120879221, passed.
- CLI 2.122.1, PostgreSQL 17.11.0.006 image as logged by earlier run, Node 22, pinned release_candidate resources git blob 5d0065f5c0dbf3b642ef5fed4147371f58a5ba71. No game engine/replay codec involved.
- pgTAP: 4 files / 72 tests, PASS; db lint: no schema errors.
- Duplicate fixture: n=100, exact same receipt, p50 102.55ms / p95 141.22ms / p99 154.83ms.
- Claim race: n=100, 1 committed/99 rejected; p50 116.32ms / p95 164.52ms / p99 182.82ms.
- 10 concurrent independent psql clients; timings include process startup and network, not transaction-only latency. No benchmark claims.
- Cross-UID denied; backend terminated before commit, then retry succeeds; intentionally discarded response after commit returns same receipt.
- Wallet reconciliation: UID A gold 1528, UID B gold 1507, A revision 4, A synthetic claims 4, ledger_mismatch 0.
- Actual disposable Auth: two sessions, tampered token denied, 100 takeover retries, epoch 2, old session denied, logged-out session denied.
- No real user, external provider, hosted connection, actual game entitlement, production policy, restore, or Unity evidence. No full VS1 acceptance; need review and remaining gates. For raw logs use the linked runs.

Newer commits must be verified independently. Do not use this report as evidence that later migrations passed.

## Commit d9815293cb28557200a6b4ab518893cb5b9bd4b9

- Database https://github.com/nldanh13/wingstolight/actions/runs/48122242508: 5 files, 91 pgTAP tests PASS, no schema errors. Race and real local Auth fixtures passed again; ledger_mismatch 0.
- Raw wire/read model https://github.com/nldanh13/wingstolight/actions/runs/48122242755 passed; GameData/docs https://github.com/nldanh13/wingstolight/actions/runs/48122242656 passed.
- Logical game-schema restore into a fresh DB in the same disposable PostgreSQL 17.11 cluster: PASS; exact table hashes, ledger_mismatch 0, receipt replay unchanged, RLS preserved. Dump SHA256 5d79c343a3925021de07e24a476c635cb30edf69d77ae5af2755b7b44a27f37b.
- Restored rows: accounts 3, sessions 3, registry 108, balances 18, ledger 20, claims 8, revision_log 5, wallet_reservations 0, read_projections 0. The last two tables were empty in this fixture: not evidence for restoring active holds or populated projections. Minimal Auth dependencies only, not full disaster recovery.
- Duplicate p95 231.32ms; claim race p95 254.57ms (10 concurrent psql processes, includes process/network overhead, not transaction benchmark).
- Subsequent tutorial changes require independent CI and review.

## PR #105 merged 7077b5f (head 4a5b3f0)
105/105 pgTAP, lint, race/Auth and populated logical restore passed: https://github.com/nldanh13/wingstolight/actions/runs/48123792575. User-approved source merge only.

## PR #107 baseline 65d6398
119/119 pgTAP, lint, race/Auth and logical restore passed: https://github.com/nldanh13/wingstolight/actions/runs/48124189662. Restore active holds 1, projections 1, local tutorial 1, approved names 0; exact hashes, ledger_mismatch 0. Not evidence for later founder settlement.

## Stage 1 CI evidence — 2026-12-11

For PR #167 head `0472aab5d85876c601fc75a8854056df754f69d6`, GitHub recorded zero steps in the [VS1 database job](https://github.com/nldanh13/wingstolight/actions/runs/48349270738/job/148464945929). Its log endpoint returned HTTP 404 `BlobNotFound`. The [check annotation](https://api.github.com/repos/nldanh13/wingstolight/check-runs/148464945929/annotations) gives the start failure: “The job was not started because your account is locked due to a billing issue.” Check runs 148464946761 and 148464945353 on that head recorded the same message. Later jobs started and produced logs.

- Head `3aaf865c0acade5fa2c68f47271cda552858be5c`: [VS1 race job](https://github.com/nldanh13/wingstolight/actions/runs/48759411825/job/149895178720). Actual log: "All tests successful.", "Result: PASS"; tutorial_http steps 11, exact_retries 11, final_food 650, revision 11; hatch race n=100, dragon_count=1, claim_count=1; restore exact_table_hashes=true, ledger_mismatch=0; editor_bridge real_local_auth=true, mutation_retry=true, takeover=true, stale_session_denied=true, reconnect_revision=1. This is smoke inside --race, not a standalone --serve-smoke invocation.
- Main `3736439b5d7ee44c05e95370b404684238a8ae6f`: [raw wire job](https://github.com/nldanh13/wingstolight/actions/runs/48759999682/job/149897156282), log "# pass 14".
- Main `8089bfe49199b169a6bcb836a7e3d06bf711292a`: [client tests](https://github.com/nldanh13/wingstolight/actions/runs/48795491251/job/150019411971). Log: "PASS session barrier: durable-before-send, exact retry, terminal/read, UID/generation/epoch fences, restart and storage failures"; "PASS 32 shared raw vectors and 6 shared request vectors"; "PASS encrypted pending survives killed .NET process; exact retry and coherent deletion (synthetic read/receipt)".
- Head `8ff52a046ef87f45420891d67aa7f2b8c245cf68`: [pinned tutorial E2E](https://github.com/nldanh13/wingstolight/actions/runs/48794832412/job/150017111505), backend pinned to 0248e89c962e054d8454487ab996561ae792c191. Log: steps=11, exact_retries=11, encrypted_pending_recovered=true, old_session_denied=true, editor_bridge=false; database reconciliation food=650, farms=1, claims=11, dragons=1, feed_receipts=1.
- Main `b55326b2f55c1830d4b668854384d97d143421ac`: [GameData job](https://github.com/nldanh13/wingstolight/actions/runs/48819359638/job/150103673098), check-all step successful; log "PASS validate-p1-freeze.mjs".

The historical entries above identify run heads.

### Current-checkout verification, PR #225

Head `3e476ade0f85c2acf9318194201ad691255406ca`. Both Actions checkout logs print merge SHA `9ecceefc081c0333aa3c798ba4273bf367399b1c`.

| Command | Observed output |
| --- | --- |
| `bash Backend/vs1/run-local.sh --race` | 165 pgTAP tests passed. Hatch race: 100 attempts, 1 dragon, 1 claim. HTTP tutorial: 11 steps, 11 exact retries, final food 650, revision 11. Restore: `"exact_table_hashes":true,"ledger_mismatch":0`. |
| `bash Backend/vs1/run-local.sh --serve-smoke` | Separate invocation at 16:21 UTC. 165 pgTAP tests passed. Bridge reported `"real_local_auth":true,"bootstrap":true,"mutation_retry":true,"delta":true,"takeover":true,"stale_session_denied":true,"reconnect_revision":1`. |
| `TutorialE2E.dll --editor-bridge` | `"steps":11,"exact_retries":11,"epoch":2,"food":650,"level":2,"age":"baby","revision":11`. Password Auth, encrypted pending recovery and old-session denial passed with `"editor_bridge":true`. |
| Pinned cross-language E2E | Backend `0248e89c962e054d8454487ab996561ae792c191`. Database reconciliation logged `"food":650,"farms":1,"claims":11,"dragons":1,"feed_receipts":1`. |

Runtime logs: [race and standalone smoke](https://github.com/nldanh13/wingstolight/actions/runs/48823198042/job/150117328240), [pinned and foreground bridge E2E](https://github.com/nldanh13/wingstolight/actions/runs/48823198045/job/150117327427).

Local Release runs on the PR head with .NET SDK 8.0.419 exited 0. Selected stdout:

```text
PASS session barrier: durable-before-send, exact retry, terminal/read, UID/generation/epoch fences, restart and storage failures
PASS 32 shared raw vectors and 6 shared request vectors
PASS slice codec, strict raw JSON, snapshot/delta atomic guards and loopback HTTP
PASS local Auth configuration guards
PASS encrypted pending survives killed .NET process; exact retry and coherent deletion (synthetic read/receipt)
PASS encrypted pending envelope: exact recovery, AEAD tamper and UID binding, missing key, atomic create/delete contract, terminal read
```

On the same head, Node v24.24.0 ran the conformance oracle (4096 numeric cases, 19 accepted). `node GameData/check-all.mjs` ended with `114 file JSON đã kiểm tra.` and `OK`. `node GameData/GCD-1.0/validate-p1-freeze.mjs` returned `"status":"PASS","source_pins":91,"baseline_catalogs":53,"contracts":15,"production_allowed":false`. Runtime coverage here ends at the disposable local backend and .NET client.

### PR #227 — VS2 and cross-layer verification, 2026-12-11

PR head `77915972d0568daea042988d2a56f3053d06fb62`, Actions merge checkout `d4c47c16c02c97463e7744eff012af0ed5cb480e`. Commands below used the merge checkout except for the separately identified pinned E2E backend. Each database job provisioned its own disposable local stack.

| Command or suite | Selected stdout and observations | Runner log |
| --- | --- | --- |
| VS2 preflight, Node 22.23.5 | `ok 4 - D06 trusted needs intervals and work stop boundaries`, `ok 9 - D06 natural health segment projection and conservation`, `# pass 20`, `# fail 0` | [VS2 preflight](https://github.com/nldanh13/wingstolight/actions/runs/48826501529/job/150129037523) |
| `bash Backend/vs2/run-local-db.sh` | `Files=1, Tests=37`, `Result: PASS`, `No schema errors found`. Race output: 100 same-identity attempts, 100 competing identities, 10 workers, 100 abort retries, `"crash_prepare":"rolled_back_then_retried","crash_abort":"rolled_back_then_retried","cross_uid":"denied","stale_worker":"fenced","ledger_writes":0,"reward_claims":0`. Synthetic roster and Auth rows. | [VS2 database](https://github.com/nldanh13/wingstolight/actions/runs/48826500711/job/150129036164) |
| SessionBarrier.Tests, SliceWire.Tests, PendingStorage.Tests (Release) | `PASS session barrier: durable-before-send, exact retry, terminal/read, UID/generation/epoch fences, restart and storage failures`; `PASS 32 shared raw vectors and 6 shared request vectors`; `PASS encrypted pending survives killed .NET process; exact retry and coherent deletion (synthetic read/receipt)`. | [Client tests](https://github.com/nldanh13/wingstolight/actions/runs/48826500964/job/150129037322) |
| `bash Backend/vs1/run-local.sh --race` | `Files=6, Tests=165`, `Result: PASS`. 100 hatch attempts produced one dragon and one claim. HTTP tutorial logged 11 steps, 11 exact retries, food 650 and revision 11. PostgreSQL 17.11 logical restore reported `"exact_table_hashes":true,"ledger_mismatch":0,"receipt_replay":"unchanged"`. | [VS1 database](https://github.com/nldanh13/wingstolight/actions/runs/48826500999/job/150129036446) |
| `bash Backend/vs1/run-local.sh --serve-smoke` | Independent invocation. 165 pgTAP tests passed again. Bridge logged `"real_local_auth":true,"bootstrap":true,"mutation_retry":true,"delta":true,"takeover":true,"stale_session_denied":true,"reconnect_revision":1`. | [Standalone smoke step](https://github.com/nldanh13/wingstolight/actions/runs/48826500999/job/150129036446) |
| `TutorialE2E.dll --editor-bridge` against foreground VS1 | `"steps":11,"exact_retries":11,"epoch":2,"food":650,"level":2,"age":"baby","revision":11`, `"old_session_denied":true,"csharp_password_auth":true,"editor_bridge":true`. Encrypted pending recovered after takeover. The separate pinned-backend step used `0248e89c962e054d8454487ab996561ae792c191` and reconciled 11 claims, one farm, one dragon and one feed receipt in SQL. | [Tutorial E2E](https://github.com/nldanh13/wingstolight/actions/runs/48826500887/job/150129036692) |

Tool versions printed by the jobs: Node v22.23.5, .NET SDK 8.0.428, Docker client/server 29.4.2, Supabase CLI 2.122.1, psql 18.7. The VS1 database job ran `node GameData/check-all.mjs` (114 JSON files, OK) and separately ran `node GameData/GCD-1.0/validate-p1-freeze.mjs` (PASS, 91 source pins, 53 baseline catalogs, 15 contracts). These runs cover disposable SQL/Auth/HTTP and the .NET client. Unity Editor and device execution remain outside this evidence.

Historical VS2 preflight: job 148464946761 at `0472aab5d85876c601fc75a8854056df754f69d6` had zero steps. Its log download returned HTTP 404 `BlobNotFound`. GitHub's check annotation identifies the cause: “The job was not started because your account is locked due to a billing issue.” The new preflight ran both D06 tests on a hosted runner and returned retrievable logs. [Historical job](https://github.com/nldanh13/wingstolight/actions/runs/48349270976/job/148464946761) · [Check annotation](https://api.github.com/repos/nldanh13/wingstolight/check-runs/148464946761/annotations)
