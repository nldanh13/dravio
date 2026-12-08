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
