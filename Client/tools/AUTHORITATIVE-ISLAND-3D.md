# Authoritative Island 3D — restricted Editor vertical slice

Base: CURRENT release_candidate, vertical-slice-v1 session.bootstrap/session.delta, H08, existing EditorTutorialPlan and P1ActionRouter. No Backend, Integration, GameData, catalog/freeze or phase changes.

## What is presented
- Existing IslandWorld terrain, camera, skin and known WorldBuilding renderer. Signed wire x/y are translated by +32 into the existing 64-unit view as a **presentation anchor**. Rotation is applied relative to model facing. This does not assert an approved corner/center occupancy convention, unlock grid or build placement. No manual placement.
- BLD_002 has no matching client definition; BLD_010/011 have no existing renderer. Exact ID/level/position still listed, no substitution or generic model. Catalog model metadata only for fixture config 1; unknown versions/IDs remain read-only rows. Footprint is visual size, not authoritative occupancy.
- Existing WorldDragon renderer on a separate static preview stage when selecting an active dragon. No dragon map coordinates, work assignment, leader position, preserved dragon instances or bush position in wire. No fabricated scene actors or coordinates.
- Exact wallet and reserved data, HQ level, actual building/dragon/job/egg rows. HUD uses Fmt.Number; no XP, cap, rate, estimated buffer percentage, quest grant or receipt arithmetic. New copy is client-only VI/EN draft and needs native LQA.
- Explicit current tutorial CTA via AuthoritativeStartup/CommandBus; selected nest/job/dragon/farm must match the verified ID, and the displayed revision/epoch/as_of must still be current. TUT002 and TUT006 depend on fresh server read. TUT003 uses approved fixture name/template; TUT004 and TUT008 no manual coordinates. TUT009 only starter farm; TUT010 only starter dragon. No ordinary post-tutorial collect/feed/build, no new mutation route. Existing diagnostic view is explicitly accessible for session/recovery checks.

## Verification
- On Windows Editor: rebuild bridge if needed, keep disposable server running, stop Play before pulling branch. Play with existing descriptor; if takeover, explicitly confirm. Verify same account balances/IDs and revision; no write while pending/offline/challenge.
- Start fresh disposable fixture for all 11 steps. At TUT002 wait at least 3s then Refresh; at TUT006 wait at least 7s then Refresh until ready. Select correct nest/job/dragon/farm and confirm wrong targets are disabled. Tap existing world building; verify panel ID and read-only values. Select dragon in roster; preview must appear, no invented island position. After step 11 CTA stays disabled; diagnostic still reachable.
- Check same state across refresh/reconnect, remove/stale selected row, 100–200% text scale, safe area, camera pan/zoom, UI taps not falling through, Play stop/restart and no duplicate world/camera. Run AuthoritativeStartupSmokeTests PlayMode (including actual scene synchronization and stale-CTA cases) in Unity Editor; actual device/production Android not supported. This PR does not claim full HUD P1, art approval, physical occupancy or end-to-end Unity verification.

Required checks: dotnet test Client/DotnetTests/Dravio.ClientCore.Tests.csproj; node Client/tools/check-unity6-compat.mjs; node Client/tools/check-skins.mjs; node GameData/check-all.mjs; node GameData/GCD-1.0/validate-p1-freeze.mjs.
