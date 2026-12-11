# Local Editor Bridge — tutorial and narrow P1 slice

Source-link the slice codec/checkpoint/session/handshake/transport and SessionBarrier; the netstandard2.1 HTTP adapter runs inside the Windows Unity Editor process. No secret in Assets, logs, prefs or commits. Explicit demo selection only. Bootstrap / CommandBus / LocalEditorTransport publish the authoritative GameState to the local 3D island. The full legacy island HUD remains demo-only: it requires fields absent from the slice. This remains disposable local integration, not Stage 1 or Android acceptance.

After the 11 tutorial steps, four named operations are supported: `CollectBuilding`, `CreateBuilding`, `UpgradeBuilding`, `ClaimQuest`. They correspond to existing `building.collect`, `building.create`, `building.upgrade`, `quest.claim` shapes in generated vertical-slice-v1. Each selection carries the displayed UID/epoch/config/revision/as_of; the bridge rejects a stale selection and resolves target IDs/next level again from its own validated checkpoint. Creation accepts explicit signed lower-left coordinates, with server-side occupancy, builder, feature/HQ and cost validation. It does not turn the visual scene anchors into an occupancy map. The local cost confirmation uses only checked config-1 release rows; missing prices/version or an unfinished new-building job with no definition in the snapshot blocks a quote.

The Editor codec and session opt into exactly three extra endpoints; collection was already in the tutorial codec. Default codecs and Android/battle providers remain scoped separately. All four actions use the same persisted immutable request ID/config/expected revision/payload, single unresolved command, fresh read and explicit takeover rules. Quest grants and collection entries are presentation-only receipts; wallet/state still comes exclusively from a matching ready read.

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

## Manual Editor evidence protocol (requires Unity and Windows)

- Connect; verify ready and TUT 0/11 for a fresh account. Click next. Wait 3s after TUT001; after TUT005 wait 7s and refresh. Server may settle hatch via read. Never invent missing IDs. Confirm steps through TUT009.
- Refresh (delta) and reconnect (full bootstrap on same token), inspect same monotonic prefix/revision.
- At TUT009 completed, click **TUT_010 — thử mất biên nhận feed** once. This sends real HTTP, deliberately withholds committed receipt from SessionBarrier, keeps protected pending. Not a real network disconnect.
- Click **Đăng nhập phiên mới**, confirm challenge is displayed with no new binding, click **Xác nhận takeover** explicitly. Verify epoch increments and full read. Click stale-session check; expect HTTP 409 from old token/epoch.
- Click exact pending retry. Expect same request_id/config/payload/expected_revision and same normalized receipt; inspect food (no double debit), then complete TUT011. Record 11/11, one founder baby Lv2, one farm, initial food +150. Do not infer server ledger solely from UI. Record exact commit, Editor version, logs and backend reconciliation independently.
- For process restart recovery, stop/reopen Editor after lost feed, choose descriptor, explicitly take over if challenged, read and retry same sealed command. DPAPI current-user protection, file lock, no-overwrite publish and write-through are a Windows-only candidate; not tested for power loss, other OS or Android. Never delete sealed pending to work around a blocked session.
- After TUT011, select an actual producer and collect; claim a claimable quest by exact ID/period; create a structure using the numeric form and confirm its displayed cost; upgrade a selected structure one level. Refresh until server jobs settle. Verify no placement, level, wallet or reward is applied optimistically. For an occupied cell or insufficient resources, verify the localized rejected receipt and unchanged assets. Keep a confirmation open across refresh: its old checkpoint must be rejected until reviewed again.
- Verify boot, welcome/reward/focus overlays and Back before scene input; Home returns from diagnostics to the island. Test all four post-tutorial operations with lost replies, process reconstruction and explicit takeover. Automated .NET session/codec tests cover identity retention and read reconciliation; they do not prove Editor DPAPI or HTTP/device execution.

## Open integration issues — fail closed per AGENTS

- `BLD_002`: disposable fixture includes it; current BuildingCatalog P1 scene has no definition. Do not silently substitute model or footprint.
- Signed coordinates (-32..31) map by +32 to the scene for presentation. The build form sends unshifted lower-left coordinates per the existing backend fixture. No drag placement, occupancy preview, approved art layout or inferred free cells.
- `TUT_004`: snapshot contains starter egg ID but no bush coordinates; fake state invents a cell. Need a reviewed presentation anchor without implying server occupancy. `TUT_009` uses server starter farm ID, not fake B_TFARM.
- Snapshot lacks full P1 UI fields (e.g. builder count, leader XP, production rate, complete roster/biology). Do not fabricate. The full legacy UI remains demo-only; local GameState holds exact signed coordinates, wallet amount/reserved, millistat values, IDs, times and collections. Deltas are materialized through ReadCheckpoint and atomically replace the full state. The next tutorial step and four named post-tutorial operations are separate capabilities; no generic endpoint/payload API is exposed. Skill/gear/craft/mail actions remain outside this Unity bridge.
- Unity Mono package loading, the JsonUtility field boundary, Windows DPAPI, all 11 actual Editor steps and five scenarios must be verified in Play Mode. GameData/DTO/core CI is not Unity compilation or runtime proof.
