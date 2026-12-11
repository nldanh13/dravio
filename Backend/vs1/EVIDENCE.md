# VS1 local baseline evidence

Status: verified fixture baseline, NOT VS1 gate acceptance or production readiness.

## Current local P1 verification additions — DB execution pending

The completion branch adds an explicit `--p1-e2e` C# inventory probe and nonempty pending-egg/preview logical restore scenarios. These additions are **not covered by the PR #238 database logs below**. Record the new tested SHA and raw DB/.NET job output before marking their runtime assertions verified.

Executed locally while preparing this change: .NET SDK 8.0.428 built TutorialE2E successfully; SliceWire.Tests passed the new candidate-schema, gear tuple and explicit post-tutorial codec-scope checks together with existing raw/read/HTTP/Auth checks. The combined VS1/VS2 Node suite passed 35 tests with zero failures. `check-all.mjs` ended with 114 JSON files and `OK`; standalone freeze returned PASS, 91 source pins, 53 baseline catalogs, 15 contracts and `production_allowed:false`. New Node files pass syntax checks and the runner passes `bash -n`.

The new DB assertions must observe nonzero `local_reward_eggs` and `local_previews` in the actual dump. After identical restored table hashes, the probe validates preview epoch/config/revision/expiry/payload rejection, one successful craft with the restored preview, full-storage egg retention, one delivery of the same egg and no repeated quest currency. The new C# runner covers skills/craft/enhance/mail on the ordinary level-2 founder; positive gear equip/unequip uses a separately marked, single-UID synthetic equip-level fixture and restores the default constraint. Neither case proves general leveling, full bag/inbox projection or Unity/device acceptance.

## P1 inventory and reward claim fixture

Tested PR [#238](https://github.com/nldanh13/dravio/pull/238) head `35b0297c826fc7d61d6d8476a009f4ef89882e30` on Actions merge checkout `e2d2b17cf16db9f971723bef82313a23aa460a54`. These observations cover the disposable PostgreSQL, Auth, loopback HTTP and .NET fixtures on the runner. Unity/device, deployed service and Alpha runtime acceptance remain unverified.

- The race run and independent serve-smoke run each reported `Files=6, Tests=210` and `Result: PASS`. The HTTP harness reported `{"p1_inventory":{"crash_rolled_back":["craft.commit","gear.enhance","mail.claim"],"concurrent_craft_instances":1,"enhance_debits":1,"mail_grants":1,"skill_level":2}}`. Each crash terminated an actual PostgreSQL connection after the handler returned a committed result and before transaction commit. [DB and HTTP log](https://github.com/nldanh13/dravio/actions/runs/48858054351/job/150241099491)
- PostgreSQL 17.11 restored dump SHA-256 `509bfa900b1eb0057821007a2cfc5229fb45e07622427b7034bfff57b2c3d994`. Restored rows included five item stacks, three skills, one gear instance and eight reward rights. The log recorded `"exact_table_hashes":true,"ledger_mismatch":0,"receipt_replay":"unchanged","rls":true`. The registry replay check exercises persisted hashes at the DB boundary. Full-bag egg delivery ran inside the rolled-back pgTAP transaction, so this dump contained zero reward eggs. [Restore log](https://github.com/nldanh13/dravio/actions/runs/48858054351/job/150241099491)
- Raw wire logged `# tests 14`, `# pass 14`, `# fail 0`. The .NET editor-bridge probe read QST_021, claimed it, replayed the original request and checked the claimed flag in the delta. It recorded `"steps":11,"exact_retries":12,"epoch":2,"food":651,"level":2,"age":"baby","revision":20`. The separate pinned compatibility probe finished at revision 11. [Wire log](https://github.com/nldanh13/dravio/actions/runs/48858054324/job/150241099078) · [C# E2E log](https://github.com/nldanh13/dravio/actions/runs/48858054376/job/150241099543)
- The independent VS2 database and abort-only battle lifecycle regression jobs passed. [VS2 database](https://github.com/nldanh13/dravio/actions/runs/48858058472/job/150241113048) · [Battle E2E](https://github.com/nldanh13/dravio/actions/runs/48858054376/job/150241099031)
- `node GameData/check-all.mjs` finished with `114 file JSON đã kiểm tra.` and `OK`. The standalone `node GameData/GCD-1.0/validate-p1-freeze.mjs` returned `{"status":"PASS","source_pins":91,"baseline_catalogs":53,"contracts":15,"production_allowed":false,"scope":"freeze integrity, no runtime/Alpha evidence"}`. [Validation logs](https://github.com/nldanh13/dravio/actions/runs/48858054351/job/150241099491)

## Post-tutorial island construction

PR [#237](https://github.com/nldanh13/dravio/pull/237), tested head `5c784a61d53307ff3d06001208a936cbec461db4`, Actions merge checkout `627acc8a12a68b03d5119a52e4dee498b728e3af`, base `f89c9ff9880f864c623e13c4fb491e273f187b70`. Runtime scope is the disposable Auth/PostgreSQL/loopback HTTP fixture and the .NET client probe.

- The raw wire job logged `# tests 14`, `# pass 14`, `# fail 0`. [Wire log](https://github.com/nldanh13/dravio/actions/runs/48849438408/job/150210599074)
- Both the race run and the independent serve-smoke run logged `Files=6, Tests=178`, `Result: PASS`. The PostgreSQL process termination test observed `"build_crash_before_commit":"rolled back"`. The overlap race logged `["rejected","committed"]`, the final-worker race `["committed","rejected"]`. Two producers completed and a harvest collected one stone. The PostgreSQL 17.11 dump restored one active job and two producers with `"exact_table_hashes":true,"ledger_mismatch":0,"receipt_replay":"unchanged"`. [DB, race, restore and smoke log](https://github.com/nldanh13/dravio/actions/runs/48849438267/job/150210598355)
- On the current checkout the .NET client finished TUT_011, collected one additional food, placed a sawmill in EXP_001 and received `CELL_OCCUPIED` for a footprint extending past the boundary. The log records job `0672f377-d35d-4d26-b49c-4a048fb55284`, 12 exact retries, epoch 2, food 651 and revision 19. The historical pinned-backend compatibility run in the same job finished at revision 11. [C# E2E log](https://github.com/nldanh13/dravio/actions/runs/48849438237/job/150210598362)
- The VS2 database regression and the explicit abort-only battle lifecycle E2E also passed. [VS2 DB](https://github.com/nldanh13/dravio/actions/runs/48849438449/job/150210599121) · [Battle E2E](https://github.com/nldanh13/dravio/actions/runs/48849438237/job/150210597804)
- Local `node GameData/check-all.mjs` exited 0 with `114 file JSON đã kiểm tra.` and `OK`. The separate `validate-p1-freeze.mjs` run returned `PASS`, 91 source pins, 53 baseline catalogs, 15 contracts and `production_allowed:false`. [GameData check](https://github.com/nldanh13/dravio/actions/runs/48849438382/job/150210598583)

## Commit a16c9475b1c2e59f7ed767adc1f5d2632d466b0b

- GitHub Actions PR merge checkout 273d2ed85a3557225b13b6e64c685debef2e7e01, base 04e8cd4934366b7773092c7b8b0c94d66fb263e0.
- Database: https://github.com/nldanh13/dravio/actions/runs/48120879373 (job 147670801624), passed.
- Raw wire/schema: https://github.com/nldanh13/dravio/actions/runs/48120879286, passed.
- GameData/docs: https://github.com/nldanh13/dravio/actions/runs/48120879221, passed.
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

- Database https://github.com/nldanh13/dravio/actions/runs/48122242508: 5 files, 91 pgTAP tests PASS, no schema errors. Race and real local Auth fixtures passed again; ledger_mismatch 0.
- Raw wire/read model https://github.com/nldanh13/dravio/actions/runs/48122242755 passed; GameData/docs https://github.com/nldanh13/dravio/actions/runs/48122242656 passed.
- Logical game-schema restore into a fresh DB in the same disposable PostgreSQL 17.11 cluster: PASS; exact table hashes, ledger_mismatch 0, receipt replay unchanged, RLS preserved. Dump SHA256 5d79c343a3925021de07e24a476c635cb30edf69d77ae5af2755b7b44a27f37b.
- Restored rows: accounts 3, sessions 3, registry 108, balances 18, ledger 20, claims 8, revision_log 5, wallet_reservations 0, read_projections 0. The last two tables were empty in this fixture: not evidence for restoring active holds or populated projections. Minimal Auth dependencies only, not full disaster recovery.
- Duplicate p95 231.32ms; claim race p95 254.57ms (10 concurrent psql processes, includes process/network overhead, not transaction benchmark).
- Subsequent tutorial changes require independent CI and review.

## PR #105 merged 7077b5f (head 4a5b3f0)
105/105 pgTAP, lint, race/Auth and populated logical restore passed: https://github.com/nldanh13/dravio/actions/runs/48123792575. User-approved source merge only.

## PR #107 baseline 65d6398
119/119 pgTAP, lint, race/Auth and logical restore passed: https://github.com/nldanh13/dravio/actions/runs/48124189662. Restore active holds 1, projections 1, local tutorial 1, approved names 0; exact hashes, ledger_mismatch 0. Not evidence for later founder settlement.

## Stage 1 CI evidence — 2026-12-11

For PR #167 head `0472aab5d85876c601fc75a8854056df754f69d6`, GitHub recorded zero steps in the [VS1 database job](https://github.com/nldanh13/dravio/actions/runs/48349270738/job/148464945929). Its log endpoint returned HTTP 404 `BlobNotFound`. The [check annotation](https://api.github.com/repos/nldanh13/dravio/check-runs/148464945929/annotations) gives the start failure: “The job was not started because your account is locked due to a billing issue.” Check runs 148464946761 and 148464945353 on that head recorded the same message. Later jobs started and produced logs.

- Head `3aaf865c0acade5fa2c68f47271cda552858be5c`: [VS1 race job](https://github.com/nldanh13/dravio/actions/runs/48759411825/job/149895178720). Actual log: "All tests successful.", "Result: PASS"; tutorial_http steps 11, exact_retries 11, final_food 650, revision 11; hatch race n=100, dragon_count=1, claim_count=1; restore exact_table_hashes=true, ledger_mismatch=0; editor_bridge real_local_auth=true, mutation_retry=true, takeover=true, stale_session_denied=true, reconnect_revision=1. This is smoke inside --race, not a standalone --serve-smoke invocation.
- Main `3736439b5d7ee44c05e95370b404684238a8ae6f`: [raw wire job](https://github.com/nldanh13/dravio/actions/runs/48759999682/job/149897156282), log "# pass 14".
- Main `8089bfe49199b169a6bcb836a7e3d06bf711292a`: [client tests](https://github.com/nldanh13/dravio/actions/runs/48795491251/job/150019411971). Log: "PASS session barrier: durable-before-send, exact retry, terminal/read, UID/generation/epoch fences, restart and storage failures"; "PASS 32 shared raw vectors and 6 shared request vectors"; "PASS encrypted pending survives killed .NET process; exact retry and coherent deletion (synthetic read/receipt)".
- Head `8ff52a046ef87f45420891d67aa7f2b8c245cf68`: [pinned tutorial E2E](https://github.com/nldanh13/dravio/actions/runs/48794832412/job/150017111505), backend pinned to 0248e89c962e054d8454487ab996561ae792c191. Log: steps=11, exact_retries=11, encrypted_pending_recovered=true, old_session_denied=true, editor_bridge=false; database reconciliation food=650, farms=1, claims=11, dragons=1, feed_receipts=1.
- Main `b55326b2f55c1830d4b668854384d97d143421ac`: [GameData job](https://github.com/nldanh13/dravio/actions/runs/48819359638/job/150103673098), check-all step successful; log "PASS validate-p1-freeze.mjs".

The historical entries above identify run heads.

### Current-checkout verification, PR #225

Head `3e476ade0f85c2acf9318194201ad691255406ca`. Both Actions checkout logs print merge SHA `9ecceefc081c0333aa3c798ba4273bf367399b1c`.

| Command | Observed output |
| --- | --- |
| `bash Backend/vs1/run-local.sh --race` | 165 pgTAP tests passed. Hatch race: 100 attempts, 1 dragon, 1 claim. HTTP tutorial: 11 steps, 11 exact retries, final food 650, revision 11. Restore: `"exact_table_hashes":true,"ledger_mismatch":0`. |
| `bash Backend/vs1/run-local.sh --serve-smoke` | Separate invocation at 16:21 UTC. 165 pgTAP tests passed. Bridge reported `"real_local_auth":true,"bootstrap":true,"mutation_retry":true,"delta":true,"takeover":true,"stale_session_denied":true,"reconnect_revision":1`. |
| `TutorialE2E.dll --editor-bridge` | `"steps":11,"exact_retries":11,"epoch":2,"food":650,"level":2,"age":"baby","revision":11`. Password Auth, encrypted pending recovery and old-session denial passed with `"editor_bridge":true`. |
| Pinned cross-language E2E | Backend `0248e89c962e054d8454487ab996561ae792c191`. Database reconciliation logged `"food":650,"farms":1,"claims":11,"dragons":1,"feed_receipts":1`. |

Runtime logs: [race and standalone smoke](https://github.com/nldanh13/dravio/actions/runs/48823198042/job/150117328240), [pinned and foreground bridge E2E](https://github.com/nldanh13/dravio/actions/runs/48823198045/job/150117327427).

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
| VS2 preflight, Node 22.23.5 | `ok 4 - D06 trusted needs intervals and work stop boundaries`, `ok 9 - D06 natural health segment projection and conservation`, `# pass 20`, `# fail 0` | [VS2 preflight](https://github.com/nldanh13/dravio/actions/runs/48826501529/job/150129037523) |
| `bash Backend/vs2/run-local-db.sh` | `Files=1, Tests=37`, `Result: PASS`, `No schema errors found`. Race output: 100 same-identity attempts, 100 competing identities, 10 workers, 100 abort retries, `"crash_prepare":"rolled_back_then_retried","crash_abort":"rolled_back_then_retried","cross_uid":"denied","stale_worker":"fenced","ledger_writes":0,"reward_claims":0`. Synthetic roster and Auth rows. | [VS2 database](https://github.com/nldanh13/dravio/actions/runs/48826500711/job/150129036164) |
| SessionBarrier.Tests, SliceWire.Tests, PendingStorage.Tests (Release) | `PASS session barrier: durable-before-send, exact retry, terminal/read, UID/generation/epoch fences, restart and storage failures`; `PASS 32 shared raw vectors and 6 shared request vectors`; `PASS encrypted pending survives killed .NET process; exact retry and coherent deletion (synthetic read/receipt)`. | [Client tests](https://github.com/nldanh13/dravio/actions/runs/48826500964/job/150129037322) |
| `bash Backend/vs1/run-local.sh --race` | `Files=6, Tests=165`, `Result: PASS`. 100 hatch attempts produced one dragon and one claim. HTTP tutorial logged 11 steps, 11 exact retries, food 650 and revision 11. PostgreSQL 17.11 logical restore reported `"exact_table_hashes":true,"ledger_mismatch":0,"receipt_replay":"unchanged"`. | [VS1 database](https://github.com/nldanh13/dravio/actions/runs/48826500999/job/150129036446) |
| `bash Backend/vs1/run-local.sh --serve-smoke` | Independent invocation. 165 pgTAP tests passed again. Bridge logged `"real_local_auth":true,"bootstrap":true,"mutation_retry":true,"delta":true,"takeover":true,"stale_session_denied":true,"reconnect_revision":1`. | [Standalone smoke step](https://github.com/nldanh13/dravio/actions/runs/48826500999/job/150129036446) |
| `TutorialE2E.dll --editor-bridge` against foreground VS1 | `"steps":11,"exact_retries":11,"epoch":2,"food":650,"level":2,"age":"baby","revision":11`, `"old_session_denied":true,"csharp_password_auth":true,"editor_bridge":true`. Encrypted pending recovered after takeover. The separate pinned-backend step used `0248e89c962e054d8454487ab996561ae792c191` and reconciled 11 claims, one farm, one dragon and one feed receipt in SQL. | [Tutorial E2E](https://github.com/nldanh13/dravio/actions/runs/48826500887/job/150129036692) |

Tool versions printed by the jobs: Node v22.23.5, .NET SDK 8.0.428, Docker client/server 29.4.2, Supabase CLI 2.122.1, psql 18.7. The VS1 database job ran `node GameData/check-all.mjs` (114 JSON files, OK) and separately ran `node GameData/GCD-1.0/validate-p1-freeze.mjs` (PASS, 91 source pins, 53 baseline catalogs, 15 contracts). These runs cover disposable SQL/Auth/HTTP and the .NET client. Unity Editor and device execution remain outside this evidence.

Historical VS2 preflight: job 148464946761 at `0472aab5d85876c601fc75a8854056df754f69d6` had zero steps. Its log download returned HTTP 404 `BlobNotFound`. GitHub's check annotation identifies the cause: “The job was not started because your account is locked due to a billing issue.” The new preflight ran both D06 tests on a hosted runner and returned retrievable logs. [Historical job](https://github.com/nldanh13/dravio/actions/runs/48349270976/job/148464946761) · [Check annotation](https://api.github.com/repos/nldanh13/dravio/check-runs/148464946761/annotations)
