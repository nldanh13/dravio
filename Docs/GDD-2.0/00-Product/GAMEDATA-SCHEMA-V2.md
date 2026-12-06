# GAMEDATA_SCHEMA_V2 — chuẩn hóa dữ liệu, tương thích và release gate

2026-12-07. User duyệt triển khai/merge, không cấp quyền production. Giữ luật hiện hành và phase P1 true/P2–P4 false; không mở Academy, hybrid hay evolution runtime. Migration additive và dedup an toàn, không phải cutover DB.

## Research
52 TEC_001–052 gán bất biến theo thứ tự hiện tại. Legacy id giữ làm khóa vật lý của research.json và mọi tham chiếu cũ (prereq, tutorial, UI, builder, hatch, cost evidence); canonical_id là khóa mới. branch_key economy/dragon/combat/exploration, name_key/description_key, levels.duration_seconds bằng seconds. Adapter trả canonical id/branch/prereq; không đổi giá, thời lượng, P2. Ánh xạ hai chiều duy nhất; không merge hai ID thành hai grant. Migration tương lai transaction, backup, map UID+legacy id → UID+TEC id, dedup/verify level+job+receipt, đổi reference toàn bộ cùng cutover; rollback giữ alias.
Effects typed operation, cumulative (chọn đúng current level), stacking group, cap khi luật xác định. 47 mapped design-only, 5 blocked_ambiguous: Hộ vệ, Vận chuyển nâng cao/cao cấp, Kháng hiệu ứng, Boss nâng cao. Block cả node, không parse effect_vi. Scope/cap domain D09/D11/D12/D15/D24, unlock target registry, server snapshot, apply atomic cần kiểm riêng; chưa production evaluator. ACADEMY_CORE_P1 là quyết định scope khác, không bật ở đây.

## Breeding
90 pair records: legacy ID + BRD canonical_id, parent_species_ids, rule_id BREED_STANDARD_V1, weights p + integer probability_bp, feature. Bỏ 11 trường lặp đã đối chiếu genetics_rules. Common rules one source adult/50 hunger/40 energy/80 health, two-gen kinship, cost, duration, cooldown, primary/secondary, one egg. Timer theo rarity/size D07, không cố định mỗi cặp. Legacy p retained; canonical chỉ probability_bp. Baseline odds không đổi.
hybrid_species_candidates experiment: 12 HYB candidate keys, 2/họ, mặc định 45/45/10; scenario 5/10/15/20%; no DRG IDs granted, art, stat/rarity boost or cross-family. Need full species records, offspring compatibility, evolution, rig/asset, codex and F1–F10 tests before promotion. Not released roster 42.

## Naming / errors
snake_case ASCII enum; duration_seconds job/effect, timeout_seconds battle cutoff, cooldown_seconds cooldown; no blanket rename. enemies.primary_element canonical, element alias equal; research/evolutions duration_seconds alias. Adapter strips aliases. 112 stable error codes, message_key error.CODE, vi/en draft, same parameter set. CHAT_RECRUIT_COOLDOWN hours legacy alias giờ, reject conflict. Server returns code/params, render safe text, do not leak PII. K:err.* UX alias maps error.CODE. Native LQA needed. JSON Schema shapes in GameData/schemas; executable semantic validator, not full 110-catalog migration.

## Evolution
P1 gameplay separate from content flags; E1/E2/E3/EX/primordial/hybrid all false. E1 60 +30 base =90 initial candidates, 150 deferred. 312 art_assets spec_only not ready. Necessary gate cumulative tier flags + approved asset in authoritative catalog; primordial same EX form, current EX asset approved. Unknown deny. Full server must also verify region/client version/HQ/dragon requirements, never trust client flags. Offline helper not runtime. Existing job/ownership not revoked, pinned valid job finish, preserve prior form/fallback; no new unavailable quest/preview/debit. Before E1-only release audit level caps, PvE, quests/achievements, EX/lineage/GEN_ANCIENT, shop/items. No production approval.

## Test
node GameData/GCD-1.0/validate-gamedata-schema-v2.mjs; node GameData/check-all.mjs. Pinned canonical views in schema-v2.mjs; gated research explicit design purpose only. No production import. No price/progression change, Unity or Supabase runtime.
