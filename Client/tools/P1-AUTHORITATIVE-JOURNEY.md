# P1 authoritative journey — verification / blockers

- The Editor bridge executes tutorial HTTP calls plus named local collect/create/upgrade/quest after step 11. Android configuration/factory remain null; no demo fallback or Android readiness claim.
- Boot uses aggregate validated bootstrap checkpoint, 0 → 60 → 100 only when the checkpoint is presented. Separate version/auth milestones are not exposed; no invented 20/40. Retry appears after >10 s or failure; it cannot overlap an in-flight request. Explicit retry before binding uses NewSession; takeover remains explicit. Copy full UID only when verified UID exists; version/UID remains accessible after boot.
- Welcome back: per-UID local last seen, anchored to verified server as_of plus foreground monotonic elapsed time; pause/quit saves it, resume waits for a fresh verified read; strictly >4 hours, ready jobs in interval and hungry active dragons. Full-buffer capacity not included in snapshot; do not infer it or enable collect_all. No full island HUD on authoritative slice.
- reward_popup: the Editor bridge projects actual committed building.collect entries and quest.claim grants only after a matching ready read. Pending/syncing frames cannot queue rewards. No grant inference or wallet mutation. Battle transport projects typed grants after reconciliation; its review decoder remains test-only. No approved Android provider exists. The local extension has automated session/codec evidence; actual Unity/DPAPI/HTTP presentation still requires the manual protocol.
- BackPolicy and a shared authoritative surface order preserve session challenge, boot, modal and exact focus before the 3D island. Scene input is blocked under exclusive surfaces; session confirmation Back never consumes a queued receipt. Home clears diagnostic/focus navigation and returns to the island. Focus parsing preserves opaque IDs and handles removed targets. The full legacy HUD still needs fields absent from this read model.
- Editor: run real disposable HTTP bridge, simulate slow bootstrap, retry, explicit takeover; confirm no double operation; test 2-second UID hold when verified UID is available. Reopen after >4 hours with actual ready jobs/hungry dragons; inspect committed collect receipt, dismiss popup, repeat same receipt, compare wallet to server. Check all P1 demo screen deep links and L4/L3/L2/exit order. Android device: record blocked provider as BLOCKED, not PASS; test Back only once approved view is available.

Required checks:
```sh
(cd Client/DotnetTests && dotnet test)
node Client/tools/check-unity6-compat.mjs
node Client/tools/check-skins.mjs
node GameData/check-all.mjs
```
Unity PlayMode and device/real HTTP evidence are separate from CI.
