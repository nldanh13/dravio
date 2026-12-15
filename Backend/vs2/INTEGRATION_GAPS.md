# P1 integration gaps and bounded proposals

This is an implementation review record against `Docs/CURRENT.md` §§2–4 and the manifest-resolved baseline, not a new rule source or action allowlist. The current local backend already implements tutorial/build/inventory transactions. The remaining gaps below must not be hidden by a longer fixture timer, a synthetic roster or a fabricated win receipt.

## Biology beyond the restricted well-fed founder window

| Action / source | Current behavior and impact | Concrete next implementation |
|---|---|---|
| D06; `vs1/lib/founder-catchup-migration.mjs`, `vs1/schema/013_founder_catchup.sql` | The guarded 013 upgrade evaluates the restricted idle founder history within the conservative birth-based well-fed bound, persists juvenile/adult timestamps and retains the single TUT010 feed. Migration 014 adds manual feeding with immutable debits and a level check. The VS2 runner includes committed PvE grants in that check. Unsupported histories and expired enrollment still block. | General persisted activity/feeding/roster history and long absence recovery still required. Keep unsupported histories blocked. |
| D06 Detail §5.1; `lib/founder-growth.mjs` | The private VS2 adapter cross-checks SQL 013–014 against proven birth, one full TUT010 feed and the ordered manual feed journal, including exact hunger between feeds. It uses the same transaction for the journal and JS checks. | Add event provenance and checkpoints for other activities before extending the supported history. Never accept `proof`, `no_due_auto_feed` or age from a client body. |
| CURRENT §3 health; `lib/natural-health.mjs`, `lib/dragon-needs.mjs` | Pure needs components require complete contiguous rest/work/preserved segments. `idle` in the current wire is not by itself proof of rest, absence of feed or a completed work-stop transition. | Introduce a private event/history writer at each already admitted activity/feed/roster transition before enabling general catch-up. Split at hunger/energy/health boundaries, due auto-feed and job stops; block unknown segments instead of advancing the watermark. |
| D05/D10, resolver `equipment_rules`; `vs1/schema/012_local_inventory.sql` | Attack gear requires Lv5; ordinary tutorial founder is Lv2. The synthetic equip probe proves slot/ownership/wire handling only. | Verify progression to Lv5 on an ordinary account before claiming reachable equip gameplay. Do not relax the normal founder constraint merely to make an equip demo succeed. |

### Implemented restricted slice and the next boundary

PR #242 implemented the restricted local persisted slice: `born_at`, `fed_at`, `evaluated_at`, `juvenile_at` and `adult_at` are private server state. The SQL checks the committed hatch claim, the single tutorial feed when present, full energy/health and the previous satiety/stage checkpoint under the UID lock. A locked read publishes age and absolute state; stage timestamps are the calculated deadlines, not the later read timestamp. No transition grants XP or an item. The supported birth-based interval is at most 25h, while ordinary fixture enrollment remains 2h. Therefore adult threshold arithmetic is not evidence that a normal fixture account has played through adulthood.

The current SQL regression covers the former 900s cutoff, the reported 2148s idle interval, exact juvenile/adult threshold calculations, a persisted juvenile transition, delayed first feed, and a durable rejection of an unadmitted stale feed with no debit. These are controlled fixture-clock cases; see [the tested checkout and raw DB log](../vs1/EVIDENCE.md#pr-242--restricted-founder-catch-up-verified-in-the-disposable-db). They do not establish general activity history, real-time adult play, reachable Lv5 gear, Unity presentation or device behavior.

Before adding general feed/work/preserved writers, review these adapter boundaries:

- **Server-tick boundary:** 013 evaluates on locked server reads and stores exact deadlines for its restricted history. Specify cadence, event identity and effective-time semantics for general history; do not promote the fixture representation into a wire rule implicitly.
- **Fractional checkpoint representation:** the tutorial currently uses subtract-floor milli hunger, while general needs components retain exact private fractions and define a sample convention. Choose one persisted unit and prove partition equivalence at the adapter boundary before mixing evaluators.
- **History ownership:** name every code path allowed to append feed/activity/modifier events and how an unknown event version blocks catch-up. A Boolean from the HTTP request is not provenance.

Further acceptance: partitioned versus one-shot evaluation; duplicate/concurrent transition reads; process termination before/after checkpoint commit; restore of an already-transitioned founder followed by catch-up; preserved/unknown/modifier histories blocked with the old watermark; exact pending retry after catch-up and no repeated XP/item/reward grant. General history needs a server-owned writer and revision check, unique stage events, and atomic checkpoint/journal publication. Enrollment recovery is a separate policy, not permission to lengthen a timer or delete pending. SQL/.NET/device execution and production admission remain separate evidence.

## Battle semantics and persistence

The executed HTTP lifecycle is abort-only: pending/retry, BUSY, lease/fence recovery, takeover and aborted terminal receipts. It reports `engine:false` and `reward_settlement:false`. `basic-battle-harness.mjs` is a synthetic PVE_001 diagnostic duel, not the four-stage gameplay engine or a balance prediction. See [BATTLE_HTTP_EVIDENCE.md](BATTLE_HTTP_EVIDENCE.md).

| Action / source | Exact unresolved boundary | Effect on implementation |
|---|---|---|
| `battle.resolve`, D23 BATTLE_TX_V1 §2/4; [STAGE2_CONTRACT_PROPOSAL.md](STAGE2_CONTRACT_PROPOSAL.md) | Shared hash semantics for optional `expected_revision`; versioned `active_battle` read projection | Current fixture identity can be tested, but must not be promoted as the canonical contract or used to reconstruct a lost gameplay envelope. |
| D13 Detail §§3/8; `lib/straight-movement.mjs` | Speed-to-distance, simultaneous versus ordered occupancy/corner updates, blocked-path policy | Existing speed/10, milli-position truncation and sequential occupancy remain explicit local candidates. Do not enable experimental `combat_spatial_ai` as a substitute. |
| D10/D13; `lib/cast-clock.mjs` | Hard control arriving on the same tick as a cast commit returns `blocked_same_tick_order` | A shared ordered phase contract is needed before composing control and casts. Otherwise CPU outcome depends on call order. |
| D05/D07/D09/D13; `lib/combat-stat-components.mjs`, `lib/element-damage.mjs` | Authoritative skill levels, gear/points/age/health provenance and order; default crit; enemy affinity/resistance; equal secondary affinity | Current base stats and elemental components are useful calculations, but are not a complete combat snapshot. No client-supplied defaults may fill the missing fields. |
| D10/D13; `lib/health-effects.mjs`, `lib/status-components.mjs` | Live shield overlap returns `blocked_overlap`; CC window/immunity/root/freeze overlap and refresh/extension policy remain candidates | Do not suppress a valid effect to make a duel finish; choose and test the common effect pipeline first. |
| D09 Detail versus D13 reaction chain text; `lib/reaction-plans.mjs` | `CHAIN_POLICY`, `MULTIPLE_MATCH_ORDER_UNRESOLVED`, `SPREAD_GEOMETRY_DURATION_UNRESOLVED` | No recursive/multiple-match/spread-burn outcome may be silently invented. The diagnostic harness covers only its stated primary wood/earth cases. |
| D23 transaction B; `lib/pve-reward-plan.mjs`, `schema/battle-fixture.sql` | The private Stage 2 runner settles scripted outcomes under a fence and persists claims, ledger, XP, items, eggs and receipts. HTTP still aborts. | Require a reviewed engine and full snapshot provenance before admitting gameplay results. Keep worker inputs private. |

### Reviewable engine contract checklist

**Resolved 2026-12-15:** the owner approved concrete values for every field below as ENGINE_V1; see [ENGINE_CONTRACT_PROPOSAL.md](ENGINE_CONTRACT_PROPOSAL.md) and D13 Detail §§2–11. The golden traces remain required in the engine PR.

One next contract PR should specify explicit values for these fields, with golden traces for each choice:

| Field | Required decision / source | Required trace |
|---|---|---|
| `tick_phase_order` | D10/D13 control-before-commit or commit-before-control on the same tick, including death/interruption | One actor becomes hard-controlled exactly at commit; reverse input enumeration gives the same result |
| `movement_units`, `occupancy_update_order`, `blocked_path_policy` | D13 §8; retain or replace the existing diagnostic candidate explicitly | Two actors competing for one cell, orthogonal corner, fractional speed and range boundary |
| `shield_overlap_policy`, `shield_rounding` | D10/D13; add/replace/refresh and cap/consumption order need an explicit choice | Two overlapping shields, expiry and damage on one tick, full absorption and overkill |
| `cc_window_anchor`, `cc_overlap_policy`, `reaction_order`, `reaction_chain_policy` | D09/D13 discrepancy; define root/freeze union and competing reactions | Window boundary, refresh/extension, two matching elements, spread recipients and inherited duration |
| `stat_pipeline`, `enemy_affinity_resistance`, `crit_defaults`, `final_rounding` | D05/D07/D09/D13 and pinned equipment/skill rows | Same snapshot through independent exact arithmetic oracle; equal-secondary tie; level/age/gear variations |
| `snapshot_codec_version`, `seed_derivation_version`, `replay_codec_version` | D23 immutable server snapshot/seed, private RNG and bounded replay | Restart/retry runs the same engine/config/seed; no private seed in DTO/log; replay stays within 64 KiB |

After those choices, the next implementation can assemble an immutable authoritative snapshot, integrate the pure components, then connect reviewed results to the private transaction B settlement path. Preserve UTC **finalize** time for first/repeat reward classification and original terminal receipts across later revisions. Required fault cases include stale fence, lease/deadline expiry, B crash before COMMIT, lost committed response, first/repeat/reset races, full egg storage, concurrent independent harvest and restored pending battle. No source/manifest/freeze pin is changed by this document.
