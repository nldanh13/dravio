# ADR — Online-only architecture (approved 2026-12-01)
Status: Accepted by product owner. Supersedes offline-first release intent in GDD 3.1, README and earlier online backup pilot. Preserve historical ADRs and G1 pure engine, art, tests and migration tools for development; they are not the production trust boundary.
- Internet required; on loss of connectivity freeze authoritative actions, display reconnect state, retry with backoff and reload canonical state. No offline companion, no offline economic commands, no player-operated save/restore flow.
- One active play generation per account; a takeover explicitly confirmed by player. Old device may not mutate. A new device automatically reads canonical state, never uploads a device save.
- Server executes validated commands atomically and persists before acknowledgment; revision and request UUID protect retries. Server clock settles passive progress lazily, without per-user background simulation.
- Client holds rendering/cache only, never grants currency, dragons or entitlement. No manual save merge. Auth credentials are held in memory in this pilot; token refresh on active session, login again after reload/invalid refresh. No paid upgrades.
- O04A implementation: existing idle wallet/habitat with generation-fenced bootstrap and collect RPC. Fixed pilot seed 150 G, rate 0.025 G/s, 75% lazy settlement capped at 12h/810 G; not a final balance or actual dragon inventory. Old public collector permission revoked in staging. This is a staging vertical slice; production entry points to pilot screen on this branch; previous offline prototype preserved in source and not mounted.
- Next: server-side authoritative dragon state, starter roster, care/rename/feed, timer and tutorial commands; then renderer integration, breeding, purchases, auth UX, transactional action receipts beyond latest, load/fault/E2E tests. No release until parity and testing.
- PR #18–20 are superseded design exploration, not required dependencies. Keep branches for review/history; do not merge manual backup flow into online-only release.


## Online integration candidate — 02/12/2026 (Vietnam time)
- Branch: `integration/dravio-online`, based on PR #32 head `b812b4135f2837e3cc91716139c134c4a8a8f1dd`, all PRs #21–32 in its ancestry. Prior main `b33ec7a3dc98b4a74857fe92d143475028fc0d96` is preserved. No production merge; #18–20 superseded.
- CI #32 run 46700900604: install/typecheck/lint/Vitest/mock HTTP load/build passed. Integration changes require their own CI.
- Seoul staging schema: 13 applied migrations, archived in `docs/online/sql/` with manifest checks. Archive integrity is not a fresh-instance replay test.
- Features: verified account/one active play generation, server-owned wallet, four land species, care, origin habitats, starter incubator, land breeding, Ancient Fantasy 2.5D and Emberling 3D prototype.
- Unfinished: live Auth and real two-device HTTP/browser tests; full email delivery (OTP feature disabled), real simultaneous load and capacity; fresh schema replay; bounded roster, persistent action receipts, economy/food/genetics/tutorial parity and final art/mobile checks.
- **Not a public release.** No paid service upgrade, no credentials or test player data committed.
