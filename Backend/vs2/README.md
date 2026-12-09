# VS2 — local PvE preflight candidate

Based on main 0ee75ab. Sources: CURRENT §§2–4, D13 Combat/Detail, D23 BATTLE_TX_V1, generated slice wire, resolver. No production, migrations, gates or frozen source changes. Only PVE_001–004 are in the slice wire, not all twenty stages. Six catalog pins verified (mutation_contract role contract). Checks new-candidate session/config/optional revision, policy, existing active battle, tutorial/HQ/previous stage, unique owned active idle juvenile/adult dragons with health >=40, equipped-skill tactics. Selected data copied/frozen; not full authoritative snapshot or admission. Raw request wrapper uses existing schema decoder. Exact-retry lookup, Auth/region/ownership provenance, locking and settlement must occur under transaction A; no route or rewards. Integer primitives implement ONLY D13 base damage (whole HP), ceil tick conversion and max shield cap. No RNG/clock/IO, no final hit or simulation.

## Evidence / unresolved gates

41 pure assertions executed in V8 using the authored functions, with JSON-only fixture clone supplied instead of structuredClone. All six fetched catalog Git blob SHAs matched manifest. Node module import/typed wrapper and GameData workflow not yet verified in this turn. No DB, Unity or runtime performance evidence. CI remains blocked by the known missing-runner-log problem.

- D13-Detail §§2/3/8/15: movement speed/detour, xoshiro/HMAC initialization, default crit and enemy affinity-to-resistance are proposals or unresolved. Do not invent or overlay disabled combat_spatial_ai. Full engine blocked until these and all missing effects/timing are addressed. No win-rate/balance claim.
- D13 §6 and Detail §3: full pipeline rounding/element components need conformance tests. Base primitive is not a decision on remaining rounding points.
- BATTLE_TX_V1 identity lists endpoint/payload/config; slice wire optionally carries expected_revision. Reconcile with shared registry before battle hashing/admission. No reservation/fence/recovery/XP/reward/replay implementation.
- Tutorial founder remains baby; local biology window only 900s. Juvenile fixture is not actual growth or gate bypass. PRs #112/#114 remain independent.

Run `node --test Backend/vs2/tests/pve-preflight.test.mjs` and `node GameData/check-all.mjs` on a proper checkout.

## Restricted founder growth candidate

Pure calculator for DRG_001 only, continuous proven active idle history, full at hatch, one proven full TUT010 feed within existing 900s fixture, tutorial 11 completed, no other care/assignment/growth modifiers. Resolver pins biology_rules/dragons. D06-Detail §5.1: uninterrupted hunger >=75 shortens each stage 10%; 5400s -> 4860s baby, 32400s -> 29160s juvenile. Exact integer timestamps and absolute loss from feed retain the existing tutorial subtract-floor display convention; well-fed gate uses exact rational comparison (not rounded display). Ordered candidate transition timestamps; no level/XP/food/health/energy changes. Block once exact hunger falls below 75, unknown history, preserved/busy state, unsupported modifiers or inconsistent checkpoint; do not guess or advance a partial state. History proof is a trusted fixture contract, not cryptographic proof or a public request. No general auto-feed/health/activity/day-night/roster settlement, gene/environment acceleration beyond the catalog founder, real DB adapter, farm catch-up or grant. 900s cutoff in #112 is unchanged. To integrate, establish provenance from persisted history and immutable per-stage records, handle general catch-up/reservation/food and producer settlement, publish atomic revision/delta and exactly-once age events. No early PvE entry for a baby.

Evidence: 37 boundary assertions + 2000 split invariance assertions (1000 partitions) passed using authored pure functions in V8 and catalog blobs matching manifest. Node wrapper, database and CI not verified. No runtime claim. CI for previous #128 head failed; no new production changes.
