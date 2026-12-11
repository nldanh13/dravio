# Local Tutorial Bridge — Editor Play Mode slice, not Stage 1 acceptance

Scope: Client only. Source-link the existing slice codec/checkpoint/session/handshake/transport and SessionBarrier; netstandard2.1 compatibility HTTP adapter runs inside the Windows Unity Editor process. No backend, Integration or GameData modification. No secret in Assets, logs, prefs or commits. Explicit demo selection only. The restricted Play Mode tutorial now runs through Bootstrap / CommandBus / LocalEditorTransport and the authoritative GameState. The full legacy island HUD remains demo-only: it requires fields and scene conventions absent from the slice.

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

## Evidence protocol (not executed here)

- Connect; verify ready and TUT 0/11 for a fresh account. Click next. Wait 3s after TUT001; after TUT005 wait 7s and refresh. Server may settle hatch via read. Never invent missing IDs. Confirm steps through TUT009.
- Refresh (delta) and reconnect (full bootstrap on same token), inspect same monotonic prefix/revision.
- At TUT009 completed, click **TUT_010 — thử mất biên nhận feed** once. This sends real HTTP, deliberately withholds committed receipt from SessionBarrier, keeps protected pending. Not a real network disconnect.
- Click **Đăng nhập phiên mới**, confirm challenge is displayed with no new binding, click **Xác nhận takeover** explicitly. Verify epoch increments and full read. Click stale-session check; expect HTTP 409 from old token/epoch.
- Click exact pending retry. Expect same request_id/config/payload/expected_revision and same normalized receipt; inspect food (no double debit), then complete TUT011. Record 11/11, one founder baby Lv2, one farm, initial food +150. Do not infer server ledger solely from UI. Record exact commit, Editor version, logs and backend reconciliation independently.
- For process restart recovery, stop/reopen Editor after lost feed, choose descriptor, explicitly take over if challenged, read and retry same sealed command. DPAPI current-user protection, file lock, no-overwrite publish and write-through are a Windows-only candidate; not tested for power loss, other OS or Android. Never delete sealed pending to work around a blocked session.

## Open integration issues — fail closed per AGENTS

- `BLD_002`: disposable fixture includes it; current BuildingCatalog P1 scene has no definition. Do not silently substitute model or footprint.
- Wire snapshot signed coordinates (-32..31) vs island scene grid (0..63), farm fixture offset (+6 x per backend note vs +6 x in fake presenter requires coordinate convention review); fixture layout is not approved art layout. Need explicit read-to-scene coordinate convention and placement anchor.
- `TUT_004`: snapshot contains starter egg ID but no bush coordinates; fake state invents a cell. Need a reviewed presentation anchor without implying server occupancy. `TUT_009` uses server starter farm ID, not fake B_TFARM.
- Snapshot lacks full P1 UI fields (e.g. builder count, leader XP, production rate, complete roster/biology). Do not fabricate. The diagnostic only shows validated fields, never routes non-slice gameplay. The full legacy UI remains demo-only; the local Play Mode surface uses the authoritative branch of CommandBus and a separate GameState holding exact signed coordinates, wallet amount/reserved, millistat values, IDs, times and collections. Deltas are materialized through the linked ReadCheckpoint and atomically replace the full state. No receipt arithmetic. Unknown/absent fields are not inferred. The local buttons send only the next allowed tutorial endpoint, and the adapter builds canonical payloads from server IDs.
- Unity Mono package loading, the JsonUtility field boundary, Windows DPAPI, all 11 actual Editor steps and five scenarios must be verified in Play Mode. GameData/DTO/core CI is not Unity compilation or runtime proof.
