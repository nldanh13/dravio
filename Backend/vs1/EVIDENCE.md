# VS1 local baseline evidence

Status: verified fixture baseline, NOT VS1 gate acceptance or production readiness.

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

Historical blank-log failure root cause remains unknown; current jobs have retrievable logs. No claim that a code change repaired the runner.

- Head `3aaf865c0acade5fa2c68f47271cda552858be5c`: [VS1 race job](https://github.com/nldanh13/dravio/actions/runs/48759411825/job/149895178720). Actual log: "All tests successful.", "Result: PASS"; tutorial_http steps 11, exact_retries 11, final_food 650, revision 11; hatch race n=100, dragon_count=1, claim_count=1; restore exact_table_hashes=true, ledger_mismatch=0; editor_bridge real_local_auth=true, mutation_retry=true, takeover=true, stale_session_denied=true, reconnect_revision=1. This is smoke inside --race, not a standalone --serve-smoke invocation.
- Main `3736439b5d7ee44c05e95370b404684238a8ae6f`: [raw wire job](https://github.com/nldanh13/dravio/actions/runs/48759999682/job/149897156282), log "# pass 14".
- Main `8089bfe49199b169a6bcb836a7e3d06bf711292a`: [client tests](https://github.com/nldanh13/dravio/actions/runs/48795491251/job/150019411971). Log: "PASS session barrier: durable-before-send, exact retry, terminal/read, UID/generation/epoch fences, restart and storage failures"; "PASS 32 shared raw vectors and 6 shared request vectors"; "PASS encrypted pending survives killed .NET process; exact retry and coherent deletion (synthetic read/receipt)".
- Head `8ff52a046ef87f45420891d67aa7f2b8c245cf68`: [pinned tutorial E2E](https://github.com/nldanh13/dravio/actions/runs/48794832412/job/150017111505), backend pinned to 0248e89c962e054d8454487ab996561ae792c191. Log: steps=11, exact_retries=11, encrypted_pending_recovered=true, old_session_denied=true, editor_bridge=false; database reconciliation food=650, farms=1, claims=11, dragons=1, feed_receipts=1.
- Main `b55326b2f55c1830d4b668854384d97d143421ac`: [GameData job](https://github.com/nldanh13/dravio/actions/runs/48819359638/job/150103673098), check-all step successful; log "PASS validate-p1-freeze.mjs".

These are run head SHAs, not assertions about PR merge checkout SHAs. Separate standalone smoke and C# --editor-bridge on one current checkout remain unverified. No Unity/device/production acceptance.
