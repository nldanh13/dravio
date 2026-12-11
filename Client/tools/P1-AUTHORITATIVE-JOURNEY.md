# P1 authoritative journey — verification / blockers

- The current Editor bridge executes reviewed tutorial HTTP calls. Android configuration/factory are deliberately null; do not introduce demo fallback or claim Android production readiness.
- Boot uses aggregate validated bootstrap checkpoint, 0 → 60 → 100 only when the checkpoint is presented. Separate version/auth milestones are not exposed; no invented 20/40. Retry appears after >10 s or failure; it cannot overlap an in-flight request. Explicit retry before binding uses NewSession; takeover remains explicit. Copy full UID only when verified UID exists; version/UID remains accessible after boot.
- Welcome back: per-UID local last seen, anchored to verified server as_of plus foreground monotonic elapsed time; pause/quit saves it, resume waits for a fresh verified read; strictly >4 hours, ready jobs in interval and hungry active dragons. Full-buffer capacity not included in snapshot; do not infer it or enable collect_all. No full island HUD on authoritative slice.
- reward_popup: Editor bridge projects actual committed building.collect entries only, after verified read revision catches up. No grant inference or wallet mutation. Battle transport can project typed grants from a strictly validated committed response after reconciliation; test-only wire decoder verifies this path. There is no approved Android provider or quest.claim runtime, so no live proof of those grants; no raw receipt or credentials exposed.
- BackPolicy used by UiRoot and restricted view; dialog identity guard prevents stale callbacks closing queued dialogs. Focus parsing and HUD job links preserve opaque IDs; legacy demo resolves IDs/definition fallback and missing target toast. Restricted authoritative view can open building/job/dragon details by exact snapshot ID and clear stale focus. Full authoritative world navigation is unavailable because legacy HUD requires fields not present in read model.
- Editor: run real disposable HTTP bridge, simulate slow bootstrap, retry, explicit takeover; confirm no double operation; test 2-second UID hold when verified UID is available. Reopen after >4 hours with actual ready jobs/hungry dragons; inspect committed collect receipt, dismiss popup, repeat same receipt, compare wallet to server. Check all P1 demo screen deep links and L4/L3/L2/exit order. Android device: record blocked provider as BLOCKED, not PASS; test Back only once approved view is available.

Required checks:
```sh
(cd Client/DotnetTests && dotnet test)
node Client/tools/check-unity6-compat.mjs
node Client/tools/check-skins.mjs
node GameData/check-all.mjs
```
Unity PlayMode and device/real HTTP evidence are separate from CI.
