# H05 — Gắn dữ liệu: Chiến đấu và tiến trình

**Thuộc [bàn giao lập trình](README.md).** Mã phần tử theo [UX08 §D, §E](../UX08-Element-Inventory.md#d-chiến-đấu). Trận đấu tính **hoàn toàn trên máy chủ**; client chỉ phát lại log.

## 1. `pve` (K5, bản đồ màn)

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `pve.region_tabs` | Nhóm `C:pve_stages` theo vùng (`battlefield`) | Tab | Vùng chưa mở: khóa + "Nhà chính {n}" |
| `pve.node[i]` | `C:pve_stages[i]`; đã thắng = `S:reward_claims` có `claim_key = pve_first:<stage_id>`; kế tiếp = màn đầu chưa thắng có `previous_stage_id` đã thắng | ✓ / sáng / 🔒 / viền trùm (`enemies[].boss`) | — |
| `pve.card` | `C:pve_stages`: `name_vi`, `enemy_lineup` → `C:enemies` (chip nguyên tố), `recommended_dragon_level`, `recommended_team_size`, `win_condition`, `first_win`, `repeat_win`; lượt còn = cap − đã dùng hôm nay [ĐX] | Thẻ | — |
| `pve.quick` | `L:last_lineup[stage_id]` (và kiểm tra rồng còn khả dụng) | — | Ẩn khi chưa có đội cũ |

## 2. `pve_prep` (K5)

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `prep.pos[0..4]` | Đội đang chọn (state cục bộ của màn) | Thẻ rồng | Lỗi: viền đỏ khi rồng thành không hợp lệ |
| `prep.roster` | `DragonStore`; khả dụng khi không đói nặng (`hunger_bands[0]`), không bận, không tiến hóa, `health ≥ 40` | Mờ + lý do | — |
| `prep.enemy` | Như `pve.card`; khắc chế `C:elements[].matchups` | Chữ + biểu tượng | — |
| `prep.tactics` | `C:combat_rules` mục tiêu cho phép; chọn lưu `L:` | Menu | — |
| `prep.fight` | → `UI_pve_resolve` (`stage_id`, `lineup[]`, `tactics`) | — | Khóa khi đội trống |

## 3. `battle_replay`

| Mã | Nguồn | Ghi chú |
|---|---|---|
| Toàn màn | `R:pve.resolve.result.battle_id` → tải `S:battles[id].log` (≤ 64 KB, nén) | Phát lại theo tick; tốc độ `L:replay_speed` (1×/2×/4×) |
| `replay.timer`, `replay.enemy_hp`, `replay.card[i]`, `replay.float` | Từng sự kiện trong log (`t`, `actor`, `skill_id`, `target`, `damage`, `flags`) | Không tính lại trên client |
| `replay.skip` | → `pve_result` ngay, dùng `report` đã có | — |

Log không tải được: bỏ qua phát lại, mở thẳng `pve_result` với `report`.

## 4. `pve_result` (K6)

| Mã | Nguồn | Hiển thị |
|---|---|---|
| `result.title` | `R:result.outcome` (win/lose) | "Thắng" / "Thua" + biểu tượng (không chỉ dựa màu) |
| `result.rewards` | `R:result.rewards[]` (`item_id`/`resource`, `qty`), `R:result.dragon_xp[]` | `RewardItemVM[]`, XP từng rồng |
| `result.tip` | Quy tắc client: so cấp đội với `recommended_dragon_level`, khắc chế nguyên tố, số rồng | Một câu `K:ui.result.tip.<code>` |
| `result.left` | `R:result.repeat_left` [ĐX] | "Lượt thưởng lặp còn {n}/3" |
| `result.next` | Màn kế trong `C:pve_stages` | Ẩn khi thua hoặc hết màn |

## 5. `quest` (K3)

Tab **Chính · Ngày · Tuần · Hành trình**. Nhiệm vụ ngày/tuần lấy theo `C:reward_tables` (`reset = daily/weekly`); hành trình từ `C:story_quests` (§7).

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `quest.reset` | Mốc reset 00:00 UTC kế tiếp từ `S:server_now` | "Làm mới sau {t}" | — |
| `quest.row` | `C:quests[id]`: `name_vi`, `description_vi`, `threshold`, `reward`; tiến độ `S:quest_progress` [ĐX] | Thanh "{p}/{threshold}"; sắp: nhận được → đang làm → khóa → đã nhận | Tab trống: C-25 |
| `quest.row.claim` | → `UI_quest_claim` (`quest_id`) | — | Không hộp xác nhận (miễn phí) |
| `quest.row.go` | `C:quests.navigation_target` → router (H01 §6) | — | Không có đích: ẩn nút |
| `quest.claim_all` | `count(state = claimable)` ≥ 2 | "Nhận tất cả ({n})" | Ẩn khi < 2 |
| `quest.points` | `C:reward_tables[id].tasks`, mốc rương; điểm `S:quest_progress` | Thanh mốc | — |

## 6. `progress`

| Mã | Nguồn | Hiển thị |
|---|---|---|
| `progress.next_hq` | `C:hq_levels_release[hq+1]` + `C:building_levels_release[BLD_001_<hq+1>].cost_each_step`, `min_*` | Điều kiện ✓/✕ |
| `progress.unlocks` | `C:buildings.unlock_hq = hq+1`, `C:pve_stages.unlock_hq`, `C:island_expansions.unlock_hq` | Danh sách |

## 7. `story` — Hành trình đảo (K3)

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `story.chapters` | `C:story_chapters` (5): `name_vi`, `npc_name_vi`, `recommended_hq` | Tab dọc, ✓ khi mọi `quest_ids` đã nhận | Chương gợi ý NC cao hơn: mờ nhưng mở được |
| `story.npc` | `C:story_chapters.summary_vi`, chân dung theo NPC | — | — |
| `story.row` | `C:story_quests`: `name_vi`, `description_vi`, `threshold`, `reward`, `previous_story_quest_id`; tiến độ `S:quest_progress` [ĐX] | "{a}/{b}"; khóa "Sau: {tên trước}" | — |
| `story.row.go` | `C:story_quests.progress_event_id` → bảng đích ([S27 §4](../screens/S27-story.md)) | — | — |
| `story.row.claim` | → `UI_story_claim` | — | — |
| `story.bubble` | `dialogue_start_vi` khi mở nhiệm vụ, `dialogue_complete_vi` rồi `dialogue_companion_vi` khi nhận | ≤ 60 ký tự/lần, cắt câu theo dấu chấm | — |

## 8. `codex` (K3)

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `codex.progress` | `count(S:codex_entries.state ∈ {owned, owned_before})` / `len(C:dragons)` và tương tự với `C:evolutions` [ĐX] | "Đã mở {a}/30 loài · {b}/210 hình thái" | — |
| `codex.family_header` | `C:families.name_vi` | — | — |
| `codex.cell` | `C:dragons` / `C:evolutions` × `S:codex_entries` | unknown: bóng "???" (không lộ tên); seen; owned_before "đã thả"; owned "×{count}" | — |
| `codex.detail` | `C:dragons`: `name_vi`, `family_id`, `primary_element`, `source`; lore theo khóa `dragon.<id>.lore` | Theo trạng thái: unknown chỉ hiện "Chưa khám phá" | — |
| `codex.milestone` | Mốc codex trong `C:achievements` (trigger codex) | Thanh mốc + "Nhận" | — |

## 9. `craft` (K3)

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `craft.station_tabs` | `C:recipes.station_id` ∩ `S:buildings.type_id` | Tab trạm đã xây | Ẩn trạm chưa xây |
| `craft.row` | `C:recipes`: `name_vi`, `output`, `required_hq`, `required_unlock_id`; "Làm được ×{n}" = `D:craftable` (H02 §4.7) | Đủ / thiếu / khóa | Tab lọc trống: C-25 |
| `craft.output` | `C:recipes.output` → `C:items` hoặc `C:equipment` (chỉ số chính, độ hiếm) | "Chỉ số phụ ngẫu nhiên" với trang bị | — |
| `craft.inputs` | `input_items[]`, `cost` × qty; `S:inventory`, `S:balances` | `CostLineVM[]` | Thiếu → C-16 |
| `craft.qty` | 1 … `min(batch_max, n)` | C-23 | — |
| `craft.confirm` | `UI_craft_preview` → `UI_craft_confirm` với `preview_id`, `qty` | — | Kết quả tức thì (`seconds = 0`), mở `reward.grid` |
