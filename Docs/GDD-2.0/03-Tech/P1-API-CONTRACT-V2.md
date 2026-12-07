# P1 API CONTRACT V2 — danh mục đề xuất cho 30 endpoint còn lại

2026-12-07. Nối tiếp [CARE_COLLECTION_CONTRACT_V1](P1-CARE-COLLECTION-CONTRACT-V1.md). Phạm vi 34/34 endpoint UI remote P1 (4 ở V1 + 30 ở đây), **draft, không phải contract đã khóa**. Không bao gồm mọi API P0/session/bootstrap/receipt recovery, các endpoint chưa có screen action hoặc P2–P4. Không sửa CURRENT, manifest, flags, pins, DB, Unity, production. Nguồn có quyền ưu tiên: [CURRENT](../../CURRENT.md), GameData/GCD-1.0/screen_actions.json, mutation_contract.json, error_catalog.json và các catalog được nêu. Nếu mâu thuẫn, block endpoint; không tự thay luật.

## 1. Kiểu dùng chung và bảo mật

Áp dụng kiểu ứng viên của V1: InstanceId opaque string, Quantity số nguyên dương an toàn JS, Revision, ResourceAmount, UTC Timestamp. CatalogId là string phải resolve từ catalog đúng loại, version và gate; không suy ra format instance từ tên trường. PreviewId, JobId, EntitlementId opaque server-issued. Level là integer, kiểm đúng next level/cap theo catalog; Coordinate integer theo đảo đang mở, tối đa -32..31 theo D03; Rotation enum chưa khóa (không suy ra độ hay index). PeriodId do server cấp; không tin ngày máy. Slot gear enum attack/defense/support; slot ấp là server slot ID (encoding còn mở). ResourceDelta, ItemDelta là danh sách ID/amount có dấu (kiểu signed integer an toàn), server xác nhận; ledger là nguồn đối soát. Không trả hidden genome, RNG seed, provider proof, private audit, server-only cost rules.

Mutations: authenticated UID + session + feature + config + receipt envelope theo V1/mutation_contract. Preview: authenticated read, không request_id, không giữ chỗ/tiêu tài nguyên/quay RNG, có thể cấp token ngắn hạn ràng buộc UID + action + payload + relevant version + expiry. Revalidate khi commit; token không cấp quyền vượt gate. Response preview đề xuất {preview_id, expires_at, eligible, costs[], requirements[], display_outcome}, chỉ public fields; expiry, token storage, canonical hash, config/revision encoding và error mapping cần khóa. Mutation committed trả typed result + revision + ledger IDs, rejected không thành quả. Battle là ngoại lệ pending theo BATTLE_TX_V1. Không coi client transport error OFFLINE là receipt. Từ chối unknown/duplicate keys; optional fields chỉ khi có quyết định rõ. Mỗi result dưới đây là đề xuất DTO, không phải schema deploy.

## 2. Trứng, lai, tiến hóa, roster (9 endpoints)

Nguồn: egg_storage_rules, breeding/cross_breeding_rules, evolution_rules/evolutions, progression_rules.dragon_roster_policy, D05-Dragon-Roster-Preservation, D07, D08. Flags evolution giữ nguyên off.

| Endpoint | Payload đề xuất | Result đề xuất / điều kiện |
|---|---|---|
| egg.hatch_preview | egg_id:InstanceId | Preview + hatch duration, ownership capacity, slot availability; không tạo job |
| egg.hatch_start | egg_id:InstanceId, slot_id:SlotId, preview_id:PreviewId | Job{job_id,ready_at,config_version}, reserved ownership slot; reserve trước ghi receipt |
| egg.hatch_claim | job_id:JobId | dragon_id, species_id:CatalogId, destination:active/preserved, counts, codex delta; honor reservation |
| breed.preview | parent_a_id:InstanceId, parent_b_id:InstanceId | Preview + public offspring pool/odds nếu allowlisted, costs, duration; không chọn gen |
| breed.start | parent_a_id, parent_b_id:InstanceId, preview_id:PreviewId | Job + egg storage reservation; parent cooldown theo server |
| evolution.preview | dragon_id:InstanceId, evolution_id:CatalogId | Preview + public eligibility/cost/time; feature gate trước preview |
| evolution.start | dragon_id:InstanceId, evolution_id:CatalogId, preview_id:PreviewId | Job + resource reservation/consumption theo pinned rules; freeze theo D08 |
| evolution.claim | job_id:JobId | dragon_id, outcome:success/failure, current evolution/rarity, attempt delta, public stats; reward once |
| dragon.roster_move | dragon_id:InstanceId, destination:active/preserved, swap_dragon_id?:InstanceId; expected_revision bắt buộc envelope | moves:[{dragon_id,mode,move_at}], counts, active scene delta |

Lock UID + parent/dragon/egg/job/reservation/ledger theo thứ tự đã review D23. Hatch start: owned + pending reservations < owned cap; active full không chặn. Claim dùng reserved owned slot kể cả cap giảm, active nếu còn chỗ khi commit, nếu không preserved. Breeding: distinct owned active adult eligible, kinship, cooldown, food, egg storage; outcome được pin một lần server-side, không reroll qua retry. Evolution: check tier + cumulative flags + art approval + prerequisites; ordinary success 100%, attempts on success only theo evolution_rules; EX/refinement không mở. Roster: settle trước vào, freeze sinh học, reset last_evaluated_at khi ra, không catch-up; swap cùng UID atomically, idle, không reservation; cooldown 300s mỗi rồng; giữ đại diện và tối thiểu một active. Không trả giá trị client tự khai.

Blockers: hatch slot representation, breed completion/claim endpoint không nằm trong 34 action này, exact RNG timing/job states/preview probability allowlist, hatch cancellation and reservation recovery, evolution debit/attempt timing theo job, destination swap optional vs nullable, error mapping feature/ownership trên preview. Không tự thêm API hoặc mở E1.

## 3. Xây dựng (3 endpoints)

Nguồn: buildings, release alias building_levels/hq_levels, builder_rules, island_rules, D03/D04.

| Endpoint | Payload | Result |
|---|---|---|
| building.create | def_id:CatalogId, x/y:Coordinate, rotation:Rotation | building_id, job_id, placement, ready_at, wallet/reservation delta |
| building.upgrade | building_id:InstanceId, target_level:Level, target_step:Step | job_id, target level/step, ready_at, cost delta |
| building.cancel_job | job_id:JobId, preview_id:PreviewId | job_id, terminal canceled state, refund delta, released reservations/builder |

Validate HQ, footprint/cells/unlock, worker, queue, next upgrade, cost; flags DIR09 off nên target_step semantics phải giải quyết trước code, không tự bật bước xây. Queue reservation 100%; started refund fraction 0.5, unstarted 1 theo builder_rules; không đổi refund formula hoặc rounding. Chặn cancel đã hoàn tất; preview_id bắt buộc theo action nhưng chưa có endpoint cancel preview trong inventory. Blocker: rotation encoding, step inactive wire value, preview source, refund rounding, placement limits, job completion/cancel race. Lock UID → wallet/cells/building/job/builder theo global ordering đã duyệt.

## 4. Kỹ năng, đồ, vật phẩm, chế tạo (12 endpoints)

Nguồn: skill_learning_rules, combat_rules, skills, equipment_rules, equipment, recipes, items/item_flows, D10/D19.

| Endpoint | Payload | Result |
|---|---|---|
| skill.learn | dragon_id:InstanceId, skill_id:CatalogId, scroll_id:CatalogId ứng viên | learned skill level 1, inventory delta |
| skill.equip | dragon_id:InstanceId, skill_ids:CatalogId[] (unique, max 5) | equipped IDs/order, active template |
| skill.upgrade | dragon_id:InstanceId, skill_id:CatalogId, target_level:Level 2..5 | level, books consumed, inventory delta |
| skill.upgrade_preview | dragon_id:InstanceId, skill_id:CatalogId, target_level:Level 2..5 | Preview + book cost/requirements |
| item.use | item_id:CatalogId, quantity:Quantity, target_id:TargetRef, preview_id:PreviewId | applied effect(s), item delta, updated target |
| gear.equip | dragon_id:InstanceId, gear_id:InstanceId, slot:GearSlot | equipped gear and slot delta |
| gear.unequip | dragon_id:InstanceId, slot:GearSlot | removed gear ID, slot delta |
| gear.enhance_preview | gear_id:InstanceId, target_level:Level 1..10 | Preview + cost/chance/pity public values |
| gear.enhance | gear_id:InstanceId, target_level:Level 1..10, preview_id:PreviewId | success/failure, level, pity and cost delta |
| gear.preset_apply | dragon_id:InstanceId, preset_index:PresetIndex, gear_ids:InstanceId[] | active preset, slot mapping delta |
| craft.preview | recipe_id:CatalogId, quantity:Quantity | Preview + eligible output/cost/time |
| craft.commit | recipe_id:CatalogId, quantity:Quantity, preview_id:PreviewId | output item/gear grants or job ref (depends on recipe), debit delta |

Skills: max 8 learned incl innate, equip slots 2/3/4/5 at lv1/10/25/40, deterministic upgrade book 1/2/3/5 for target 2/3/4/5, no auto equip. Two manual templates combat/work, one active; skill.equip lacks template selector: block contract until target semantics fixed. Scroll ID may refer to stack/item instance; verify inventory before choosing. skill.upgrade_preview is advisory; upgrade revalidates exact catalog price, no invented preview_id requirement.
Gear: slots unlock lv5/15/25, family compatibility, no duplicate equipment across dragons, enhance max10, cost/odds/pity from pinned equipment_rules; retry cannot reroll. Three presets, one active; preset index basis/ordering/null slots and whether gear_ids is full replacement unresolved. Preserved roster disallows gear/progression mutation. Gear enhancement random outcome and ledger atomically commit, no client RNG. Item.use must discriminate by effect/target type, no unknown target, no effect no consume where catalog requires; generic TargetRef is unresolved, not free-form client effect. Craft checks exact recipe/quantity/flags/unlock/inputs; no P2 blueprint or experiment recipes. Block until target union, preview optionality, recipe instant/job semantics, quantity limits, gear/preset layout and stack/instance encoding are agreed.

## 5. PvE (1 endpoint)

battle.resolve: stage_id:CatalogId, lineup:Lineup (candidate ordered 1..5 distinct owned InstanceId + formation data if canonical), tactics:Tactics (closed server-approved target priority/skill order/formation schema), config_version at envelope only per proposal; screen_actions duplicates it as field, normalize before DTO. Payload is not executable commands. Exact lineup positions and tactics enum fields still open; do not infer or invent. Result pending {request_id,status,retry_after_ms} no result/reward; committed {battle_id,outcome,summary,replay_or_summary_ref,reward_delta,revision,ledger_ids}; rejected safe error/abort. Follow BATTLE_TX_V1: prepare immutable snapshot+seed+reservation, commit; simulation 10Hz <=180s, no DB connection; finalize fenced attempt, unique reward, 64 KiB replay cap. One active battle/UID; no reroll; first win vs repeat cap mutually exclusive, UTC finalize day. Stale worker cannot grant. No new format or replay cap changes. Block on typed tactics, lineup positions, canonical hash, DTO/replay codec, reachable PvE and integration evidence.

## 6. Nhiệm vụ, thư, tài khoản (5 endpoints)

Nguồn: quests, reward_tables, story_chapters/story quests theo resolver, D01/D20, error_catalog.

| Endpoint | Payload | Result |
|---|---|---|
| quest.claim | quest_id:CatalogId, period_id:PeriodId | entitlement/claim key, grants[], progress delta |
| story.claim | story_quest_id:CatalogId | claim key, grants[], story progress delta |
| mail.claim | entitlement_id:EntitlementId | claimed ID, grants[], mailbox delta |
| mail.claim_all | entitlement_ids:EntitlementId[] unique | per-entitlement result, aggregate grants, mailbox delta; atomicity policy unresolved |
| account.link | provider:ProviderEnum, proof:ProviderProof | linked provider metadata, unchanged UID, eligible one-time entitlement only if approved |

Claim identity unique UID+server entitlement/period, use server UTC daily and weekly reset; old period policy from entitlement; no duplicate grants through new request ID. Full storage routes eligible earned eggs/rewards via existing entitlement policy, not deletion or duplicate mail. Expiry and claim-all handling across invalid/expired/claimed items, size bound, story gate and source eligibility need review; do not treat gated catalog as enabled. Account linking requires provider verification by auth adapter, no proof logging/receipt/hash plaintext, no account merge or wallet transfer on conflict; UID unchanged. D01 names token while UI names proof; provider allowlist by platform/region, conflict IDENTITY_IN_USE mapping, one-time link reward approval, safe proof hashing/idempotency across external provider and DB need separate transaction/reconciliation contract. No new reward (example 100 diamond not authority). P1 no cross-UID social access.

## 7. Acceptance inventory — specified_not_run

| ID | Scenario | Expected invariant |
|---|---|---|
| H01 | Active full, owned slot free, hatch start then claim | one egg consumed, one owned dragon, preserved if full |
| H02 | Owned full or simultaneous hatch start at final slot | reject new, egg safe; no over-reservation |
| H03 | Cap reduced after reserved hatch; retry claim 100 times | honor slot; single dragon and grant |
| H04 | Cross-UID egg/job/preview | no disclosure or mutation |
| B01 | Same parent, preserved parent or forbidden kinship | reject, no food/egg-slot/cooldown mutation |
| B02 | Two breed requests final egg slot | only one job/reservation |
| B03 | Retry after response lost/config changes | same job/outcome; no reroll |
| E01 | E1 flag off even if P1 true; EX/Primordial flags off | no preview grant/job/debit |
| E02 | Evolution claim retry/failure | attempts only consumed on success, no duplicate bonus |
| R01 | Move active last/representative/busy dragon | reject no state change |
| R02 | Full active swap; cooldown 299s vs 300s | atomic mode change only when eligible; no count drift |
| R03 | Preserve 7d then move out | no biology/XP catchup or heal, absolute cooldown retained |
| C01 | Concurrent build same footprint/worker/wallet | one valid winner or independent nonconflicting jobs |
| C02 | Cancel queued vs started; competing completion | correct pinned refund once; no finished cancellation |
| C03 | DIR09 off, unsupported target_step or rotation | blocked until wire semantics approved; no feature enable |
| S01 | 8 learned incl innate; ninth skill | no consume or extra skill |
| S02 | Lv1/10/25/40 slots 2/3/4/5; duplicate or unknown skill | reject invalid equip; no silent truncation |
| S03 | Upgrade 1→2→3→4→5 | books 1/2/3/5 only, no random failure |
| G01 | Two dragons equip same gear; preserved gear request | no double equip/progression |
| G02 | Enhance retry after failure, stale preview | no reroll/double debit/pity; stale rejected |
| G03 | Invalid preset index/slot/duplicate gear | no partial preset changes |
| I01 | Invalid target/quantity, catalyst no reducible seconds | no effect/consume where catalog specifies |
| F01 | P2 recipe or experiment flagged off | no craft/debit |
| F02 | Insufficient materials, 100 exact retries | no negative materials, one output at most |
| P01 | Duplicate lineup, invalid tactics, ineligible dragon | reject before prepare; no reward |
| P02 | Worker crash after prepare; lease takeover; stale finalize | same seed/snapshot; one terminal result |
| P03 | First win race and repeat UTC cap | unique reward, no double first/repeat grant |
| P04 | Replay overflow/corruption | safe summary, no reward again, cap respected |
| Q01 | Claim same completed quest with two request IDs | one entitlement grant |
| Q02 | UTC midnight/week reset; altered device time | server period only |
| M01 | Full storage, expired or previously claimed mail | no loss or duplicate; batch policy must be decided |
| A01 | Provider proof wrong UID/expired/conflict | reject; unchanged accounts; no proof leakage |
| A02 | Link success response lost; unlink/relink | unchanged UID, no repeat one-time reward |

Global tests per V1: 100 exact retries, changed hash, stale session/revision/config, cross UID, transaction fault, reserved wallet, gate disabled, malformed/duplicate fields, no secret output. Integration tests not run; these are acceptance descriptions only.

## 8. Review gate

34/34 endpoint proposals now documented, **0 newly approved typed runtime contracts**. Field/type ambiguity listed above must be resolved with CURRENT and pinned catalogs; include actual JSON Schema, positive/negative wire fixtures, canonical hashes and cross-language DTO compatibility after review. No change to existing error IDs; missing mappings recorded instead. Need full P0 inventory separately. No implementation, migration, production, price or flag change.
