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
