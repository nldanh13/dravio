# Backend/UI handoff — status, not a new contract

> Since 2026-12-23 the game client is Godot 4 ([ADR 0014](../../Docs/adr/0014-client-godot-4-standard.md)). References to Unity below describe the retired client on `archive/unity-client`.

## Inventory, skills and reward claims on the disposable bridge

After TUT_011 the authenticated loopback bridge accepts the following `screen_actions` for fixture integration. The additional DTOs come from `p1-wire-v4.schema.json` under the local test authorization. Production admission and the Unity allowlist still require client and backend contract approval.

| Action | Payload fields | Client behavior |
|---|---|---|
| `skill.learn` | `dragon_id, skill_id, scroll_id` | Consume the matching scroll. A learned skill starts at level 1. The eight-skill limit includes the innate skill. |
| `skill.upgrade` | `dragon_id, skill_id, target_level` | Advance one level. Levels 2 through 5 cost 1, 2, 3 and 5 books. Learning and upgrading succeed deterministically when eligible. |
| `skill.equip` | `dragon_id, skill_ids` | Send the ordered loadout explicitly. Levels 1, 10, 25 and 40 unlock 2, 3, 4 and 5 slots. |
| `gear.equip` / `gear.unequip` | `dragon_id, gear_id, slot` / `dragon_id, slot` | Use an owned gear instance and apply the returned slot tuple. |
| `gear.enhance_preview` / `gear.enhance` | `gear_id, target_level`, then add `preview_id` | Display the quoted era-adjusted gold, stones, probability and pity. Apply the committed outcome on a paid attempt. |
| `craft.preview` / `craft.commit` | `recipe_id, quantity`, then add `preview_id` | Display server eligibility and costs. The DTO recognizes 11 P1 recipe IDs. REC_001 involves locked evolution material and returns `FEATURE_LOCKED`. |
| `quest.claim` | `quest_id, period_id` | Use the earned right from the server snapshot. The same UTC period and source can grant once. |
| `mail.claim` | `entitlement_id` | Collect a server-issued attachment. If egg storage is full, the same egg remains pending until space is available. |

Send previews with `session_epoch, config_version, payload`. Add a fresh `request_id` to each mutation and reuse the original envelope for a transport retry. The preview belongs to the account, epoch, revision, configuration, action and payload. Obtain a new preview after expiry or a state change. Apply authoritative deltas after a commit.

The slice exposes equipped skills, quest rights and stored eggs. The fixture can exercise gear and item mutations using trusted test provisioning. The full bag and inbox views, `mail.read`, and save/apply skill templates remain blocked. Quest progress requires a trusted event producer. Profile visits, breeding and rewarded PvE wins have no producer in this fixture.

## Post-tutorial island construction (disposable loopback)

After TUT_011 the existing single-target `building.collect` DTO accepts the starter farm again. A committed receipt transfers the settled buffer, returns the actual wallet delta and replays for the same request identity. A zero buffer returns empty arrays. Apply the subsequent authoritative delta before sending another command.

The fixture accepts `building.create {def_id,x,y,rotation}` and `building.upgrade {building_id,target_level,target_step:1}` using the existing vertical-slice envelopes. Position is the lower-left cell. At EXP_001 the full rotated footprint must fit cells −16 through 15 on both axes and avoid completed and in-progress buildings. Starting a job consumes its release cost and one available worker under the account lock. Read bootstrap/delta to observe the started job and its timestamp. On settlement the server removes the job, publishes the building or new level and credits elapsed production to its buffer. Collect moves that buffer into the wallet. The .NET construction probe is in TutorialE2E. The Unity command allowlist still needs client-owner integration.

| Action | Source and integration decision |
|---|---|
| Queue placement | D04.34–36 and CURRENT §3 specify two P1 waiting slots with reservations. The pinned `screen_actions` preconditions for create/upgrade require an available builder. The slice has no queue insertion command. At capacity the adapter returns `NO_BUILDER`. Keep queue UI disabled pending a contract decision. |
| Cancellation | `UI_building_cancel` maps to `building.cancel_job(job_id,preview_id)`. `building.cancel_preview` remains a companion proposal in `vertical-slice-wire-v1.json`. Keep cancellation UI disabled until a preview issuer and admission are approved. The release rule specifies floor(50%) for a started job and release of the full reservation for a queued job. |
| Fixture scope | Disposable post-tutorial account on EXP_001, default workers unlocked by HQ, no purchases, no additional land or obstacles. The founder catch-up window is still restricted to the local integration interval. General dragon feeding is outside this construction handoff. |

Claude continues Unity UI, art, camera, presenters and fake demo. Backend PRs stay under Backend/ (and CI); #114 integration candidate remains separate. Source of truth: Docs/CURRENT.md, manifest and generated vertical-slice-v1 schema/DTOs. No new endpoints/flags or optimistic grants.

- #112 at 0248e89: disposable DB 165/165, local Auth and Node HTTP tutorial 11/11 passed; merged 36b3b1f, not deployed. #114 at a920fa1: base session barrier passed; later C# codec/E2E/encrypted pending unverified. #128 merged 74ddfb3: pure PvE eligibility/math/restricted growth, not runtime. #131: private fixture and pure lifecycle/reward intents only; no real battle endpoint/engine/settlement. Preserve clearly fake demo; do not enable live battle.
- Session ready/syncing/takeover_required/rejected per DTO. Only coherent ready checkpoint allows writes. Explicit takeover. Reject stale UID/generation/epoch, delta gap/regression. Apply absolute snapshot/delta, not receipt balance arithmetic. One unresolved mutation; same ID/config/payload/expected revision, new epoch only after verified takeover. Timeout unknown, not rejection. Durable encrypted storage needed; no PlayerPrefs; offline read-only.
- battle.resolve in slice covers PVE_001–004. Team 1–5, unique owned active idle juvenile/adult with health >=40, tutorial/HQ/previous stage. Server decides. Tutorial founder remains baby; actual growth not integrated. Pending carries request_id/status/battle_id/retry_after_ms only. BATTLE_BUSY transient; BATTLE_ABORTED distinct from loss. No new request until terminal reconciled. D23 active battle resume summary absent from current snapshot DTO; don't invent a field or endpoint. No seed/snapshot/fence exposure.
- Rewards server only: lifetime first win vs shared daily repeat cap, UTC finalize day; no client-generated item/egg/XP or deferred P2 grant. Real reward settlement absent.

Next gates: recover CI; run #114 E2E and secure storage/platform integration; real biology/roster/combat snapshot; resolve battle hash/expected_revision and pending resume DTO; SQL concurrency/crash/restore; approved engine/replay and atomic settlement. Then connect authorized backend to Unity and test Android. No production activation.

## Immediate integration priority (2026-12-09)

Stop expanding isolated combat modules and P2–P4 until the first live Unity tutorial slice is demonstrated. Candidate Editor bridge: `bash Backend/vs1/run-local.sh --serve` (see VS1 README). It uses disposable real local Auth and existing HTTP handlers, not FakeServer, but is not a production service. Connection descriptor is a local secret file, not a Unity asset. Claude owns scene/UI/transport hookup; no change to Client code in this PR. #114 remains draft at 304dce2, CI failing; do not assume C# conformance or durable storage is approved. Run the smoke test and full 11-step tutorial against the same local stack, then connect Unity Editor without silent FakeServer fallback; demonstrate refresh, reconnect, explicit takeover, stale-session denial and exact retry. Record commit, actual logs and device evidence separately. Android requires an explicit safe transport design and device test; never expose the privileged fixture publicly. No catalog value/feature gate/Alpha readiness changes.
