# H04 — Gắn dữ liệu: Rồng

**Thuộc [bàn giao lập trình](README.md).** Mã phần tử theo [UX08 §C](../UX08-Element-Inventory.md#c-rồng). Gen ẩn (`game.genome_private`) **không bao giờ** về client; client chỉ nhận gen đã biết.

## 1. Bản ghi rồng phía client (`DragonVM` gốc)

| Trường | Nguồn | Ghi chú |
|---|---|---|
| `id`, `species_id`, `form_id`, `rarity`, `level`, `exp`, `age_stage`, `element_primary`, `element_secondary[]`, `parent_a`, `parent_b`, `generation`, `released_at` | `S:dragons` | Trang 50 bản ghi, sắp theo `born_at` |
| `nickname`, `size`, `evolution_attempts_used/max`, `evo_pity` | `S:dragons` [ĐX] | |
| `satiety`, `energy`, `health`, `settled_at` | `S:bio_state` | Chiếu tới `now` bằng H02 §4.3 |
| `task` (`kind`, `building_id`, `end_at`) | `S:dragon_tasks` | |
| `skills[]` (`skill_id`, `level`, `pity`, `equipped_slot`) | `S:skill_state` | |
| `gear[]` | `GearStore` lọc `equipped_dragon_id` [ĐX] | |
| `known_genes[]` | Phản hồi `dragon.get` (đã lọc phía máy chủ) | Tải khi mở hồ sơ |
| Tên loài, họ, vai trò, cỡ, mô hình | `C:dragons[species_id]`, `C:families`, `C:evolutions[form_id]`, `C:art_assets` | |
| Chỉ số chiến đấu | Phản hồi `dragon.get.stats` (máy chủ tính) | Client không tự tính để tránh lệch |

**Huy hiệu (`D:badge`)** theo thứ tự ưu tiên, chỉ một:
1. `health < 40` → sức khỏe thấp ([D06-Detail §4](../../01-Gameplay/D06-Biology-Detail.md#4-sức-khỏe-d0609), D24.18)
2. `satiety < 25` (`hunger_bands[0].min`) → đói
3. `energy = 0` → kiệt sức
4. `task.end_at ≤ now` → xong việc
5. Job `evolve` của rồng đang chạy → "Tiến hóa"

## 2. `dragon_list` (K3) và `dragon_panel` (K6)

| Mã | Nguồn | Hiển thị | Cập nhật khi | Rỗng / lỗi |
|---|---|---|---|---|
| `dlist.count` | `S:bootstrap.owned_count/owned_cap; active_count/active_cap; pending_hatch_count` (owned theo progression_rules, active theo release hq_levels.dragon_cap) | Hai count riêng, không gợi ý thả | Receipt hatch/move/release | — |
| `dlist.sort`, `dlist.filter` | `L:dragon_list.sort`, `L:dragon_list.filter` | Lưu giữa các lần mở | — | — |
| `dlist.card` | `DragonCardVM` từ §1 | Chân dung, tên (`nickname` hoặc `C:dragons.name_vi`), "Cấp {n}", chip nguyên tố, viền theo `rarity`, huy hiệu | Delta; trang kế khi cuộn gần cuối (`session.delta` có `cursor`) | Đàn trống: C-25 "Chưa có rồng" + nút **Ấp trứng** |
| `dlist.feed_all` | `D:Σ food cần` cho rồng đói | "Cho ăn tất cả · 🍖 {n}" | Số dư đổi | Ẩn khi 0 rồng cần |
| `dpanel.bio` | §1 bio | 3 thanh 0–100; chữ trạng thái | Mỗi 30 giây | — |
| `dpanel.task` | `task` + `D:remaining` | "{việc} · còn {t}" | Mỗi giây | "Đang nghỉ" |
| `dpanel.assign` | — | — | — | Khóa: "Đang đói" (`new_job = false`), "Đang bận" |
| `dpanel.feed` | Lượng thức ăn = `(100 − satiety) × C:biology_rules.food_per_hunger_point` | "Cho ăn · 🍖 {n}" | Số dư | Khóa: "Đã no", "Thiếu thức ăn" |

## 3. `dragon_profile` (K4)

`dprof.prev/next` đi theo **thứ tự hiện tại của danh sách** (giữ trong `L:` phiên). Mở hồ sơ gọi `dragon.get` một lần; chỉ tab đang xem cần dữ liệu tải thêm.

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `dprof.model` | `C:evolutions[form_id]` → `C:art_assets`; tỷ lệ `C:families.stage_scale[age_stage]` | Mô hình xoay | Asset chưa tải: hình nền mờ + vòng chờ |
| `dprof.ov.identity` | `C:elements[...].name_vi`, `C:dragons.name_vi`, `rarity`, `age_stage` | Chip + chữ | — |
| `dprof.ov.level` | `level`, `exp`, `C:dragon_xp_levels[level].next_xp` | "Cấp {n}" + thanh | Cấp tối đa: "Tối đa" |
| `dprof.ov.bio` | §1 bio | Thanh + lý do ("Đói: hiệu suất 50%" từ `work_efficiency`) | — |
| `dprof.ov.combat` | `dragon.get.stats`: hp, atk, def, spd, crit, res | Lưới 2×3 | Đang tải: C-26 |
| `dprof.gen.known` | `dragon.get.known_genes[]` → `C:genetics[id]` | Chip; gen chưa biết "?" | — |
| `dprof.gen.parents` | `parent_a/b` → `DragonStore` hoặc `dragon.get_brief` | Thẻ nhỏ; "Đã thả" khi `released_at` | `null` → "Hoang dã" |
| `dprof.el.main/sub` | `element_primary`, `element_secondary[]` (≤ 3 tổng) | C-22 lớn | — |
| `dprof.el.stats` | `dragon.get.element_stats` (affinity, thành thạo, kháng) | Bảng | — |
| `dprof.gen.breed` | Khóa nếu `age_stage ≠ adult` hoặc có `task`/job | — | Lý do khóa |
| `dprof.sk.slots` | `skills[]` có `equipped_slot` 1–5 | Biểu tượng `C:skills[id]` + "Cấp {n}" | Trống: ô viền đứt |
| `dprof.sk.known` | `count(skills)` / 8 | "Đã học {n}/8" | — |
| `dprof.gear.slots` | `gear[]` theo `C:equipment[definition_id].slot` | Thẻ | Khóa theo cấp rồng 5/15/25 (`C:equipment_rules`) |
| `dprof.gear.preset` | `preset_mask` [ĐX] | Bộ đang dùng | — |
| `dprof.evo.current` | `C:evolutions[form_id].tier` | "E{tier}" + hình nhỏ | — |
| `dprof.evo.branches` | `C:evolutions` có `from_id = form_id` | Thẻ nhánh; khóa với điều kiện `required_*` chưa đạt | Không còn nhánh: "Đã tiến hóa tối đa" |
| `dprof.evo.attempts` | `evolution_attempts_used/max` [ĐX]; mặc định `C:evolution_rules.base_attempts` | "Lượt tiến hóa còn {a}/{b}" | — |

## 4. `genetics_view`

| Mã | Nguồn | Ghi chú |
|---|---|---|
| `gtree.node` | `dragon.lineage?id=&depth=2` trả nút: `id`, `species_id`, `element_primary`, `released` | Mặc định 2 đời; mỗi lần `gtree.expand` lấy thêm 1 đời (D21.18) |
| `gtree.legend` | `C:elements` | Tĩnh |

## 5. `skills` (K5)

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `skills.books` | `S:inventory` loại sách kỹ năng (`C:items.kind`) | "📕 {n}" | 0 → chữ xám |
| `skills.slot[1..5]`, `skills.known[1..8]` | `skills[]` | Biểu tượng, cấp, ✓ khi đang trang bị | — |
| `skills.learn_slot` | `count(skills) < 8`; sách học trong túi `C:skills.learn_scroll_id` | "📕 Học" | Khóa khi đủ 8 |
| `skills.detail` | `C:skills[id]`: `name_vi`, `kind`, `values_by_level[level]`, `cooldown_seconds_by_level[level]`, cấp kế | Hiện tại → cấp kế | Cấp tối đa (`max_level`) |
| `skills.upgrade_info` | `P:skill.upgrade_preview`: sách cần, tỷ lệ, pity; phí vàng `C:skill_training_fee` **chỉ khi** `enabled = true` | Chữ | Đang tải: C-26 |
| `skills.equip`/`unequip` | → `UI_skills_equip` với **danh sách slot đầy đủ mới** | — | Khóa khi đủ 5 |
| `skills.upgrade` | → `UI_skills_upgrade` với `preview_id` | "Nâng cấp · 📕 {n} · {p}%" | Khóa: cấp tối đa, thiếu sách |

## 6. `gear_view` (K3)

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `gear.slot.atk/def/sup` | `gear[]` theo slot | Thẻ món đang mặc | Trống; khóa "Cấp {n}" |
| `gear.list` | `GearStore` [ĐX] lọc `slot`, sắp theo `L:` | Lưới; nhãn "Đang mặc: {tên rồng}" khi `equipped_dragon_id ≠ rồng này` | "Chưa có trang bị ô này" + nguồn kiếm (`craft`) |
| `gear.compare` | Món đang mặc vs chọn: `C:equipment.stat`, `base_value`, `enhance_step_pct`, `substats[]` | Hai cột, khác biệt tô đậm | — |
| `gear.sockets` | `sockets[]`; số ô `C:equipment.socket_count` | ●○ | Khóa theo độ hiếm |
| `gear.enh.dialog` | `P:gear.enhance_preview`: cấp → cấp kế, giá, tỷ lệ `enhance_success_percent`, `max_failures` − `enhance_pity` | C-14 | — |
| `gear.rar.dialog` | `P:gear.rarity_preview` | 3 đầu vào, 1 đầu ra | Khóa khi < 3 món cùng loại |
| `gear.salvage` | `P:gear.salvage_preview.returns[]` | C-15 | Khóa khi đang mặc |

## 7. `hatch` (K5) và `hatch_reveal`

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `hatch.caps` | `S:owned_count/owned_cap`, `active_count/active_cap`, `pending_hatch_count`, egg slots theo egg_storage_rules | Sở hữu · Hoạt động · Kho trứng | Chỉ owned + reservation đầy khóa start |
| `hatch.slot[1..3]` | Số ô = `base_hatch_slots` + nghiên cứu đã xong trong `research_extra_slots`, tối đa `max_hatch_slots` (3); job `incubate` | `JobSlotVM` | Ô chưa mở: khóa + "Mở bằng nghiên cứu" |
| `hatch.egg[n]` | `S:eggs` (`species_id`, `rarity` [ĐX], `reserved_for_job_id` [ĐX]); hoa văn `C:dragons.egg_pattern` | Thẻ trứng; mờ "Giữ chỗ cho lai" | "Chưa có trứng" + nguồn (nhiệm vụ, lai) |
| `hatch.preview` | Trước gọi: `D:hatch_seconds` (H02 §4.6); sau: `P:egg.hatch_preview` | Họ/loài có thể ra, độ hiếm, thời gian | Đang tải |
| `hatch.start` | → `UI_hatch_start` (`egg_id`, `slot`) | — | Khóa: owned + reservation đầy (`no_hatch_when_owned_cap_full`), không ô ấp trống; active full không khóa |
| `reveal.card` | `R:hatch.claim.result.dragon` + `codex_first` [ĐX] | Tên loài, độ hiếm bằng **chữ**, nguyên tố, "Mới" | — |

## 8. `breed` (K5)

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `breed.parent_a/b` | Rồng đã chọn (§1) | Thẻ lớn | Trống: "Chọn rồng" |
| `breed.candidates` | `DragonStore` + kiểm tra client: trưởng thành, không bận, sức khỏe, huyết thống (`C:lineage_rules`), họ tương thích `C:families.compatible_family_ids` | Mờ + lý do | Máy chủ kiểm lại |
| `breed.outcomes` | `P:breed.preview.outcomes[]` (`species_id`, `percent`) | Thanh + % (H08 §1.3) | Đang tải; lỗi → câu UX06 |
| `breed.genes` | `P:breed.preview.inheritable_known_genes[]` | Chip | — |
| `breed.cost` | `P:breed.preview.cost`, `seconds`, `reserves_egg_slot = true` | Khối giá | Thiếu → đỏ |
| `breed.confirm` | → `UI_breed_confirm` với `preview_id` | — | Khóa: chưa đủ cặp, kho trứng đầy (`no_breed_when_egg_storage_full`) |

## 9. `evolve` (K5)

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `evolve.attempts` | Như `dprof.evo.attempts`; trần mở rộng `C:evolution_rules.extension_max` | "Lượt còn {a}/{b}" | — |
| `evolve.tree` | `C:evolutions` cùng `species_id`, nối `from_id` | Cây nhánh | — |
| `evolve.req` | Nhánh chọn: `required_hq`, `required_level`, `required_age`, `required_gene`, `required_skill_level`, `required_primary_element`, `items` | ✓/✕ từng dòng | ✕ → nguồn kiếm |
| `evolve.meta` | `P:evolution.preview`: `seconds`, `cost`, `success_percent`, pity; "Giữ nguyên" từ `preserve_*` | Chữ | Đang tải |
| `evolve.confirm` | → `UI_evolve_confirm`; job `evolve` chạy → thanh; xong → `UI_evolve_claim` | — | Khóa với lý do đầu tiên chưa đạt |
| `evolve.fail` | `R:result.success = false`, `R:result.pity` (chỉ EX) | "Lần này chưa thành. Bảo hộ {k}/6" | — |


ROSTER_V1: roster page ≤50, chỉ active trong bootstrap, preserved không rig. Claim honor reservation; `dragon.roster_move` server authoritative. Không đọc dragon_cap làm owned cap.

## DRAGON_DISCLOSURE_V1 — view state
Mode simple|advanced và seen_concepts[version] local theo UID; không server mutation, không dùng seen flags làm quyền. Ba nhóm summary dùng chung authoritative view model; tab/deep link lazy query hiện hành, không gen ẩn. Sau tutorial_done cho chọn Chi tiết; tooltip theo trigger, không thêm screen. [Đặc tả](../DRAGON-DISCLOSURE-P1.md).
