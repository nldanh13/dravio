# S27 · `story` — Hành trình đảo (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 E8](../UX08-Element-Inventory.md#e8-story--hành-trình-đảo). Hình: [W70](../wireframes/W70.png). Luật: GSD `ui_screens.json` (`story`, P1, quay về `quest`), `story_chapters.json` (5 chương), `story_quests.json` (25 nhiệm vụ `STQ_001–025`), [Catalog 09](../../../GCD-1.0/Catalog/09-STORY.md).

## 1. Mục đích và đường vào
Kể câu chuyện của đảo qua 5 chương, mỗi chương 5 nhiệm vụ và một NPC. Cốt truyện **không bắt buộc** để nâng Nhà chính (`mandatory_for_hq: false`), tính cả việc đã làm trước (`retroactive: true`). Vào từ: tab **Hành trình** trong S50 (tab thứ tư, sau Tuần), dòng Việc cần làm "Hành trình có thưởng", toast khi xong một nhiệm vụ.

## 2. Luật hiển thị lấy từ dữ liệu
| Trường | Hiện thành |
|---|---|
| Chương `name_vi`, `npc_name_vi`, `summary_vi`, `recommended_hq` | Thẻ chương: tên, chân dung NPC, một câu tóm tắt, "Gợi ý Nhà chính {n}" |
| Nhiệm vụ `name_vi`, `description_vi` | Tiêu đề và một câu mục tiêu |
| `progress_event_id` + `threshold` | Thanh "1.240/2.000"; đơn vị theo sự kiện (thức ăn, cấp công trình, màn thắng lần đầu, trứng nở…) |
| `previous_story_quest_id` | Nhiệm vụ sau khóa tới khi nhận nhiệm vụ trước; hiện "Sau: {tên nhiệm vụ trước}" |
| `dialogue_start_vi` / `dialogue_complete_vi` | Bong bóng thoại khi mở / khi nhận |
| `dialogue_companion_vi` | Lời Rồng Mộc, nối ngay sau thoại hoàn thành, người nói là "Rồng Mộc" |
| `reward` | Vàng, EXP thủ lĩnh, vật phẩm |
| `claim_once`, `entitlement_key` | Nhận một lần; đã nhận hiện ✓ |

## 3. Bố cục (L3 toàn màn)
Thanh trên: ← · "Hành trình đảo" · "Chương {n}/5" · ×. Trái (≈ 240 dp): 5 thẻ chương dọc 88 dp (đã xong ✓, đang mở, khóa mờ với "Gợi ý Nhà chính {n}" — **không khóa cứng**, chỉ gợi ý). Phải: đầu chương (chân dung NPC 96 dp + tên + tóm tắt), dưới là 5 dòng nhiệm vụ 72 dp. Dưới cùng: bong bóng thoại của nhiệm vụ đang chọn.

## 4. Dòng nhiệm vụ
| Trạng thái | Phải dòng |
|---|---|
| Khóa (chưa xong nhiệm vụ trước) | 🔒 + "Sau: {tên}" |
| Đang làm | Thanh tiến độ + **Đi tới** (48) |
| Nhận được | **Nhận** (C-01, 64) + chấm |
| Đã nhận | ✓ mờ |

**Đi tới** theo `progress_event_id`: `collect_*` → đảo, camera tới công trình sản xuất tương ứng; `build_steps`, `hq_level` → S23 Nhà chính; `pve_first_wins` → S40 màn kế tiếp; `hatch_eggs` → S36; `feed_food` → S30.

## 5. Nhận thưởng
`UI_story_claim` → bong bóng NPC đọc `dialogue_complete_vi`, rồi Rồng Mộc nói `dialogue_companion_vi` (chạm để qua, ≤ 60 ký tự mỗi bong bóng) → C-18 thưởng. Nhiệm vụ cuối chương: thẻ "Hết chương {n}" 1,5 giây; đọc hết thoại mới sang chương kế, để không mất câu chốt chương.

> **Chốt:** GSD đặt `confirmation_required: true` cho `UI_story_claim`. Nhận thưởng không tốn gì và không hoàn tác được theo hướng có hại, nên UI **không** hiện hộp xác nhận (D21.39 đứng trên GameData). Xem [mục lục §3](README.md#3-các-điểm-đã-chốt).

## 6. Câu chữ
`ui.story.title` "Hành trình đảo" · `ui.story.chapter` "Chương {n}/5" · `ui.story.suggest_hq` "Gợi ý Nhà chính {n}" · `ui.story.after` "Sau: {tên}" · `ui.story.chapter_done` "Hết chương {n}".

## 7. Trường hợp biên
1. Người chơi đã đạt mốc trước khi mở nhiệm vụ: nhiệm vụ mở ra ở trạng thái nhận được ngay.
2. Kho đầy khi nhận: phần vượt vào hộp thư S51, dòng vẫn chuyển ✓.
3. Chương chưa tới Nhà chính gợi ý vẫn đọc và làm được.

## 8. Chấp nhận
1. Không có câu nào nói cốt truyện là điều kiện nâng Nhà chính.
2. Mọi nhiệm vụ đang làm có **Đi tới** đúng đích.
3. Thoại NPC luôn bỏ qua được bằng một chạm.
