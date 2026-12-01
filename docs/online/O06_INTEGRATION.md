# O06 — Online integration acceptance checklist
## Online integration candidate — 02/12/2026 (Vietnam time)
- Branch: `integration/dravio-online`, based on PR #32 head `b812b4135f2837e3cc91716139c134c4a8a8f1dd`, all PRs #21–32 in its ancestry. Prior main `b33ec7a3dc98b4a74857fe92d143475028fc0d96` is preserved. No production merge; #18–20 superseded.
- CI #32 run 46700900604: install/typecheck/lint/Vitest/mock HTTP load/build passed. Integration changes require their own CI.
- Seoul staging schema: 13 applied migrations, archived in `docs/online/sql/` with manifest checks. Archive integrity is not a fresh-instance replay test.
- Features: verified account/one active play generation, server-owned wallet, four land species, care, origin habitats, starter incubator, land breeding, Ancient Fantasy 2.5D and Emberling 3D prototype.
- Unfinished: live Auth and real two-device HTTP/browser tests; full email delivery (OTP feature disabled), real simultaneous load and capacity; fresh schema replay; bounded roster, persistent action receipts, economy/food/genetics/tutorial parity and final art/mobile checks.
- **Not a public release.** No paid service upgrade, no credentials or test player data committed.

## Run locally against authorized staging
1. Node 22, `npm ci`; copy `.env.example` to `.env.local`. Use only the Seoul project's publishable key and URL; never put a secret/service-role key in a VITE variable. Keep OTP flag false pending approved email configuration. No shared test credentials in source.
2. Run `npm run typecheck`, `npm run lint`, `npm test`, `npm run test:load`, `npm run test:sql-archive`, `npm run build`.
3. Run `npm run dev` for manual testing with a confirmed dedicated account. Test login, startup roster, care, discovery, production, purchase, hatch, breed, renderer, 3D fallback, reconnect, takeover, global logout and no offline mutation; repeat on desktop Chromium and mobile. Check actual database state after each mutation.
4. Use `docs/online/O05_LOAD_VALIDATION.md` for bounded HTTP tests. Record p95/5xx/429 and actual overlap; not player capacity based on the sequential SQL smoke.
5. Replay all archived migrations in order on an isolated local Supabase instance before releasing. Do not rerun on staging. Verify permissions and SQL smoke after replay.
6. Only merge to main after review and explicit readiness decision. Preserve the older prototype source; do not enable its local saves in online entrypoint. No deployment configured by this integration PR. Rollback of client alone is not safe because obsolete RPCs have been revoked; coordinate server compatibility and version checks before release.

## O07A — Reconnect regression pass
PR #33 baseline CI run 46702092959 passed, including migration archive checks. Fix initial availability-only claim recovery (no new login when Auth session exists), sticky lease loss until explicit takeover, guard commands/replay after disconnect during async status/token refresh, and clear acknowledged pending action before refresh. Eight regression cases added; no database or deployment changes. These are mock transport/client state-machine tests, not live Auth, real browser or two-device testing. Staging currently requires a confirmed dedicated account; email delivery and concurrent load remain blocked until provisioned. No paid upgrade.

## O07B — Starter guide and browser smoke
O07A CI run 46702543158 passed. Added a five-step derived guide (bond, warm rocks, pond bank, starter purchase and hatch), no saved tutorial state or rewards. Added offline login/takeover feedback and mobile width containment. Browser CI uses a pinned isolated Playwright Core driver with runner Chrome, builds a **separate mock-only** production bundle, intercepts all requests (only localhost app + fake Supabase API allowed); exercises desktop 1366×768 and mobile 390×844 emulation, care, collect, unlocks, accelerated mock hatch, lazy inspector, offline/online events, takeover between two contexts and logout. Screenshots are synthetic fixture results, not live gameplay or actual physical device testing. No real credentials or database calls. Browser CI pending; hosted Auth, true network/device tests, actual concurrent HTTP load and database replay still required. No release deployment or paid service change.
