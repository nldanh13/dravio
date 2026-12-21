# Local Editor Bridge — tutorial and narrow P1 slice

Source-link the slice codec/checkpoint/session/handshake/transport and SessionBarrier; the netstandard2.1 HTTP adapter runs inside the Windows Unity Editor process. No secret in Assets, logs, prefs or commits. Explicit demo selection only. Bootstrap / CommandBus / LocalEditorTransport publish the authoritative GameState to the local 3D island. Demo and local use the same `SharedIslandHud` renderer with separate presentation projections; missing local capabilities stay hidden. This remains disposable local integration, not Stage 1 or Android acceptance.

The local island mounts that shared uGUI HUD for avatar, resource chips, shortcuts, badges, responsive layout and balance animation. Real job rows reuse `BuilderSlotView`. After tutorial, panels open through the avatar (overview), resource chips (wallet and reservations), Build, Dragons, Jobs, Quests or Settings. Back/Home closes a panel; tutorial/recovery notices remain available when needed. Construction/care and confirmation panels keep their snapshot-aware presenters and typed command guards. Boot, session challenge and receipt modals are exclusive Canvas surfaces; IMGUI is reserved for the explicitly opened diagnostics. No fake `IslandState` is materialized. See the [Windows local-UI playtest](../AUTHORITATIVE-LOCAL-PLAYTEST.md) for the separate real-HTTP acceptance steps. The automated `Gameplay` category uses mock transports and is not that HTTP evidence.

After the 11 tutorial steps, the five original operations remain available through `CollectBuilding`, `CreateBuilding`, `UpgradeBuilding`, `ClaimQuest`, `FeedDragon`. They correspond to existing `building.collect`, `building.create`, `building.upgrade`, `quest.claim`, `dragon.feed` shapes in generated vertical-slice-v1. Each selection carries the displayed UID/epoch/config/revision/as_of; the bridge rejects a stale selection and resolves target IDs/next level again from its own validated checkpoint. Creation accepts explicit signed lower-left coordinates, with server-side occupancy, builder, feature/HQ and cost validation. It does not turn the visual scene anchors into an occupancy map. The local cost confirmation uses only checked config-1 release rows; missing prices/version or an unfinished new-building job with no definition in the snapshot blocks a quote.

The original Editor codec and session opt into four extra endpoints. Single-site collection also belongs to the tutorial codec. Default codecs and Android/battle providers remain scoped separately. All supported actions use the same persisted immutable request ID/config/expected revision/payload, single unresolved command, fresh read and explicit takeover rules. Quest grants, collection entries and manual-feeding facts are presentation-only receipts; wallet/state still comes exclusively from a matching ready read. Feedback is bound to UID/config/epoch and is retained while storage or a read prevents a writable frame, then presented once.

## Island harvest

The additional `CollectAll` method requires an explicit `collect_all: true` from a fresh local runner. Rebuild the adapter with `node Client/tools/prepare-editor-bridge.mjs` from the repository root with Unity closed. A descriptor without the property retains single-site collection. Keep it private and unchanged.

Select **Jobs → Collect all** on a synchronized island with stored resources. This sends one `building.collect_all` command with the displayed revision and an empty payload. The server also settles output since the last read. The same pending command survives a lost response and is never replaced with a new ID on retry. A restored bulk command cannot be replayed through a bridge lacking the capability. The result retains source identities while the modal groups identical resources. Balances come from the next verified read.

## Manual dragon care scope

`FeedDragon(uid, epoch, config, revision, asOf, dragonId, foodQuantity)` sends exactly `{dragon_id, food_qty}`. The UI requires an exact positive safe integer, the selected active idle dragon and enough verified food after reservations. Review and confirmation are separate; a changed checkpoint requires reviewing again. A fully fed dragon is not blocked, because manual feeding can still grant XP. The server checks the narrower migration `014_manual_care` history and cap-admission rules: proven DRG_001 active/idle history only, within the existing founder proof and fixture-enrollment windows. Unsupported histories or quantities return `FEATURE_LOCKED`; no broader species, work, preservation, auto-feed or potential value is inferred by the client.

A committed local manual-feed receipt must identify the submitted dragon and report the exact requested consumed food with matching XP, plus valid nondecreasing event satiety. Mismatched results keep the original pending command unresolved. The UI labels consumed food, granted XP and before/after satiety as one event; current satiety and level are read again from the reconciled checkpoint. The snapshot has no total/next-level XP fields, so there is no progress bar or level forecast. Tutorial feeding remains its separate action and reward rule.

## PvE (ENGINE_V1) on the shared gate

Decision 2026-12-15: in the disposable Editor bridge, `battle.resolve` shares the one `SessionBarrier` with tutorial and P1 commands. There is still at most one sealed command of either kind: a pending battle blocks P1 writes until its receipt and a ready read reconcile it, and vice versa. The default codec, Android and the reviewed battle provider are unchanged; the bridge enables battle only when the descriptor carries `"pve_engine": "ENGINE_V1"` (written by `bash Backend/vs1/run-local.sh --serve-pve`).

- `StartBattle(uid, epoch, config, revision, stageId, dragons[], positions[], priorities[])` checks the displayed checkpoint, seals the exact `{stage_id, lineup, tactics}` (empty `skill_order`), then polls the same `request_id` after each verified read until a durable receipt. `pending` and `BATTLE_BUSY` are never terminal; an unknown transport outcome keeps the command sealed. `RetryBattle()` and `RetryPending()` resume a sealed battle with the same identity.
- `LoadReplay()` reads the stored `replay_v1` bytes of the last committed battle from the fixture-only `battle.replay` route, checks size against the receipt, and exports them; a failed replay read never blocks writes.
- The frame's `Battle` block projects phase, battle ID, outcome, reason, ticks, replay size and the receipt's grants (shown once as a reward). Wallet and progress still come only from the ready read.
- For island combat start the server with `bash Backend/vs1/run-local.sh --serve-pve` in place of `--serve`. With Boot open, use **Dravio → Local Tutorial Bridge → Chọn kết nối và chơi** to select the descriptor and enter Play Mode. From the island after step 11, select **PvE**, choose a stage and team, set positions and priorities, then fight. The local bridge currently accepts stages 001–004. The Canvas plays the verified replay on a 3D stage. Reduced motion opens the result first. The diagnostic IMGUI remains a separate manual probe.

Linux evidence: `DRAVIO_PVE_DESCRIPTOR=<descriptor path> dotnet test Client/DotnetTests --filter Category=LocalPveLive` drives this real controller (in-memory pending store, since DPAPI is Windows-only) through the tutorial, two battles, the replay and a P1 feed on the same gate. The `editor-pve` CI job runs it. Unity Play Mode on Windows remains separate evidence.

## Earned eggs in the local Editor

Rebuild the adapter with Unity closed before opening a new descriptor. A fresh 015 stack advertises `supports_hatch: true`. An older DLL rejects that unfamiliar field. The updated adapter also accepts older descriptors and keeps the hatch controls hidden there.

After tutorial step 11, a first-win egg in the accepted read opens the hatchery from the result. Jobs and the Dragon Nest open the same Canvas. `HatchPreview` only reads the current offer. `HatchStart` binds the selected egg, slot and preview to that read. `HatchClaim` requires the job ID and a verified read at or after its deadline. The display clock can trigger a refresh. Only a tap submits a claim. A lost response keeps the original request pending. If the session expires, sign in again and explicitly confirm takeover before resuming the same island.

The live .NET probe additionally starts a real incubation, rejects an early claim and checks a second egg against the occupied nest. The database and HTTP tests use controlled timestamps for later milestones. Windows Play Mode, cross-device storage and production remain separate checks.

## Run on the disposable developer machine

Use the exact reviewed repository and disposable bridge, not a real account. From repo root:

```sh
bash Backend/vs1/run-local.sh --serve-smoke
bash Backend/vs1/run-local.sh --serve
```

Keep the second terminal open. Use its printed descriptor **path**, never its contents. On the Windows Editor host (Node 22 and .NET 8 SDK), close Unity, run:

```sh
node Client/tools/prepare-editor-bridge.mjs
dotnet test Client/DotnetTests/Dravio.ClientCore.Tests.csproj
node Client/tools/check-unity6-compat.mjs
node Client/tools/check-skins.mjs
node GameData/check-all.mjs
```

Set the environment variable `DRAVIO_EDITOR_CONNECTION` to the original absolute descriptor path outside the repository, before launching Unity (and `DRAVIO_EDITOR_MODE=local`, or leave mode unset). Alternatively use **Dravio / Local Tutorial Bridge** in Edit Mode to select the descriptor; close/disconnect the diagnostic before Play (the window also disconnects on exiting Edit Mode). Enter Play Mode: Bootstrap selects the authoritative CommandBus and displays the restricted local tutorial view. Incompatible/missing environment variables block local startup. No implicit demo fallback. If missing/invalid, unavailable assembly, non-Windows DPAPI or failed read, no fake state or new write. Only **Dravio / Explicit Fake Demo** permits the existing fake Play Mode. No local bridge included in a player build. Keep descriptor and privileged fixture isolated; no forwarding ports to external networks.

## Windows checkout: Bash rejects `pipefail`

If `bash Backend/vs1/run-local.sh --serve` stops at line 3 with `set: pipefail` and `invalid option name`, check the working file's line endings in PowerShell:

```powershell
Get-Command bash | Select-Object Source
git ls-files --eol -- Backend/vs1/run-local.sh
```

`i/lf w/crlf` means Git stores LF but the working copy contains CRLF; Bash reads the extra carriage return as part of the option name. The repository pins `*.sh text eol=lf` for all three shell entry points. Pulling that attributes rule alone may leave an existing CRLF file in place. Convert that file once, preserving local script edits and saving a unique backup outside the checkout:

```powershell
# Run from the repository root in Windows PowerShell 5.1 or newer.
& {
    $ErrorActionPreference = 'Stop'
    $dravioFile = (Resolve-Path -LiteralPath '.\Backend\vs1\run-local.sh').ProviderPath
    $dravioBackup = Join-Path ([System.IO.Path]::GetTempPath()) ('dravio-run-local-' + [guid]::NewGuid().ToString('N') + '.bak')
    [System.IO.File]::Copy($dravioFile, $dravioBackup, $false)
    $dravioUtf8 = [System.Text.UTF8Encoding]::new($false, $true)
    $dravioText = [System.IO.File]::ReadAllText($dravioFile, $dravioUtf8)
    [System.IO.File]::WriteAllText($dravioFile, $dravioText.Replace("`r`n", "`n"), $dravioUtf8)
    Write-Host "Backup: $dravioBackup"
}
git ls-files --eol -- Backend/vs1/run-local.sh
bash Backend/vs1/run-local.sh --serve
```

The working file should now report `w/lf`. The repair keeps the current file's contents, writes UTF-8 without a BOM and leaves Git's global settings unchanged; do not replace a locally edited script with `git checkout` or `git reset` to fix line endings.

When `Get-Command bash` reports `C:\Windows\system32\bash.exe`, this command uses WSL. The backend's Node 22, Supabase CLI, `psql` and Docker access must be available in that Linux environment; building the Windows Editor adapter does not install them there. If startup next reports a missing tool, address that prerequisite in the selected environment. A successful `--serve` prints `Read connection descriptor locally: ...`; keep that terminal open and select the generated file in **Dravio / Local Tutorial Bridge**. Line-ending validation alone does not prove backend startup or a Windows/WSL connection.

## Manual Editor evidence protocol (requires Unity and Windows)

- Connect; verify ready and TUT 0/11 for a fresh account. Click next. Wait 3s after TUT001; after TUT005 wait 7s and refresh. Server may settle hatch via read. Never invent missing IDs. Confirm steps through TUT009.
- Refresh (delta) and reconnect (full bootstrap on same token), inspect same monotonic prefix/revision.
- At TUT009 completed, click **Thử mất receipt cho ăn đã commit** in diagnostics once. This sends real HTTP, deliberately withholds the committed tutorial-feed receipt from SessionBarrier, and keeps protected pending. Not a real network disconnect.
- Click **Đăng nhập phiên mới**, confirm challenge is displayed with no new binding, click **Xác nhận takeover** explicitly. Verify epoch increments and full read. Click stale-session check; expect HTTP 409 from old token/epoch.
- Click exact pending retry. Expect same request_id/config/payload/expected_revision and same normalized receipt; inspect food (no double debit), then complete TUT011. Record 11/11, one founder baby Lv2, one farm, initial food +150. Do not infer server ledger solely from UI. Record exact commit, Editor version, logs and backend reconciliation independently.
- At a ready TUT 11/11 checkpoint, the diagnostic Next button reads **Tutorial — đã hoàn tất (11/11)** and is disabled. Calling `Next()` again leaves that checkpoint writable without sending a request or changing protected pending storage. A blocked or unresolved session stays blocked until its existing recovery succeeds. If an older adapter reports `UnknownFailure` immediately after an extra Next at 11/11, use **Reconnect (cùng token, full bootstrap)**; a successful ready bootstrap restores the same session without restarting the fixture. Close the diagnostic window before opening the Boot scene and entering Play Mode.
- After updating the repository, close Unity and run `node Client/tools/prepare-editor-bridge.mjs` to install the matching adapter. Both diagnostic Next and the island's tutorial callback now consult the verified checkpoint before planning any command; at 11/11 neither can send another completion.
- For process restart recovery, stop/reopen Editor after a lost receipt, choose the descriptor, explicitly take over if challenged, read and retry the same sealed command. Seeing 11/11 does not itself prove that receipt; do not use Next to retry and never delete sealed pending. The loopback controller tests model a lost final receipt and reopening with the same pending store; the Windows DPAPI and real Unity steps remain separate checks.
- After TUT011, select an actual producer and collect; claim a claimable quest by exact ID/period; create a structure using the numeric form and confirm its displayed cost; upgrade a selected structure one level. Refresh until server jobs settle. Verify no placement, level, wallet or reward is applied optimistically. For an occupied cell or insufficient resources, verify the localized rejected receipt and unchanged assets. Keep a confirmation open across refresh: its old checkpoint must be rejected until reviewed again.
- After TUT011, select a dragon → enter a small positive amount such as `1` → **Review feeding / Xem lại lượng cho ăn** → confirm. Record the actual receipt and the reconciled food, satiety and level. Invalid amounts and a known insufficient available balance must disable review/confirm without dispatch. Keep a confirmation open across refresh to verify it is retired, and check cancel/Back sends nothing. A server rejection must show its real error and a useful localized next step; do not force a broader history or XP boundary through the fixture.
- To lose a committed manual-feed response, open diagnostics after TUT011 and click **Lost-receipt test: arm the next manual feeding / Thử mất biên nhận: chuẩn bị cho lần cho ăn kế tiếp**. Arming sends no mutation and chooses no dragon or amount. Return to the island and explicitly confirm a feeding. Only the next committed `dragon.feed` or `tutorial.feed` receipt is withheld; a rejected/unrelated receipt does not consume the probe. The diagnostic status shows whether it is armed. Rebinding clears an unconsumed probe. After a committed response is lost, synchronize or restart and explicitly take over as needed, then retry the existing sealed pending command. Verify the original identity/result and one debit/XP event using independent backend evidence. This probe does not simulate a request lost before the server receives it.
- Verify boot, welcome/reward/focus overlays and Back before scene input; Home returns from diagnostics to the island. Automated .NET session/codec tests cover all five commands' identity retention and read reconciliation; `AuthoritativeStartupSmokeTests` and `AuthoritativeCanvasTests` exercise the command bus and actual Canvas controls with contract-shaped mocks. These tests do not prove Editor DPAPI, real HTTP or device execution. Record the actual Unity result separately, including VI/EN and 100–200% text scaling.

## Open integration issues — fail closed per AGENTS

- The starter builder’s hut (BLD_002) has a reviewed 2×2 footprint but no 3D model. The local planning grid includes it. The catalog audit checks the EXP_001 grid and every server footprint, including structures with no mesh.
- The local EXP_001 grid spans signed cells −16…15 within the 64-unit scene. Lower-left anchors translate by +32. The renderer adds half the footprint to position the mesh. Dragging, typing and finding space only change the preview. New builds with private coordinates block new quotes until published. The server still checks reservations, builder access, cost and geometry on confirmation.
- Resting spots are Editor-only visual preferences. Each key is a hash scoped to the account and dragon. Only a packed point is stored. No command is sent. A building or another dragon can displace a saved spot. Production meters use the last verified amount and the matching config-1 base rate and capacity for audited levels 1–12. They never accrue on a local clock.
- `TUT_004`: snapshot contains starter egg ID but no bush coordinates; fake state invents a cell. Need a reviewed presentation anchor without implying server occupancy. `TUT_009` uses server starter farm ID, not fake B_TFARM.
- A committed construction receipt supplies a confirmation time and deadline. The local view retains this interval only for an exact session, job, building and deadline match. The thin bar is elapsed time since confirmation, never an inferred job start or percentage of work done. Unpublished sites stay off the map. On a new session, only the server deadline is available.
- Rebuild the Editor adapter after updating the client. A single matched building.collect entry can fly from its visible producer to the matching chip. All other reward dialogs retain their normal flow. The entry carries a source building ID and does not change balances.
- Snapshot lacks full P1 UI fields (e.g. builder count, leader level/XP, job start times, dragon total/next-level XP, production rate, complete roster/biology). Do not fabricate. The shared local HUD hides absent leader level/XP, idle/locked builder slots and job percentages; HQ is explicitly separate in the overview. Crystal/tutorial resource visibility follows the same configured HUD rules as Demo; the wallet panel exposes all received rows and reservations. Unsupported screens and actions remain Demo-only. Local GameState holds exact signed coordinates, wallet amount/reserved, millistat values, IDs, times and collections. Deltas are materialized through ReadCheckpoint and atomically replace the full state. The next tutorial step and five named post-tutorial operations are separate capabilities; no generic endpoint/payload API is exposed. Skill/gear/craft/mail actions remain outside this Unity bridge.
- Unity Mono package loading, the JsonUtility field boundary, Windows DPAPI, all 11 actual Editor steps and six scenarios must be verified in Play Mode. GameData/DTO/core CI is not Unity compilation or runtime proof.
