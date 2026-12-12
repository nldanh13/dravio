# Organic Island Visual V1 (Unity 6 / built-in)

Presentation only: no Backend, Integration, GameData, catalog, coordinate, footprint, placement validation or action changes. The 64x64 square collider and plane y=0 remain. The existing camera and ghost placement paths stay intact. No new movement endpoint. Local placement uses its existing 32x32 extent; authoritative snapshots have no unlocked-area/occupancy contract, so use a neutral grass blend, no demo forest or grid. Offshore rocks never participate in physics.

- Seeded Perlin-style gradient noise, 128 boundary samples, 32x32 terrain tessellation, outward-only shore loops. One opaque vertex-color surface includes offshore rocks and shallow water. One UV foam mesh, phase-only animation, reduced motion + night attenuation. Grid is a single clipped overlay with a 6–10 cell radial fade, only while the ghost is active in placement mode.
- Existing nature mesh uses a separate cache key and bounded low decorative fringe; no new physics. Existing material/texture cache unchanged. Owned terrain/grid/foam meshes and materials destroyed with their owners. Shaders loaded from Resources for player inclusion.
- Expected terrain/shore mesh under 10k triangles; one opaque surface draw, one foam draw, optional one grid draw, plus preexisting nature/building/dragon draws. No per-frame mesh rebuild, no new lights, no realtime shadows. These are structural budgets, not measured Android performance.

## Verification

Run `dotnet test Client/DotnetTests/Dravio.ClientCore.Tests.csproj`, `node Client/tools/check-unity6-compat.mjs`, `node Client/tools/check-skins.mjs`, `node GameData/check-all.mjs` and freeze validation. EditMode geometry tests are included in dotnet. Unity PlayMode tests require actual Editor; GitHub's current workflows do not run Unity.

Manual in Unity 6000.6: inspect coastline from near/far zoom, flat buildings and no gaps at all four corners; verify foam loop, day/night and Reduced Motion; placement preview drag/rotate invalid and valid, Back/cancel/fullscreen/reopen (grid hidden outside placement), exact original server anchors and no invented authoritative forest/grid. Reopen scene repeatedly, inspect destroyed owned meshes/materials. Build Android and use Frame Debugger/Profiler for draw calls, GPU/frame time, memory and shader inclusion. Visual approval and FPS not established by CI.
