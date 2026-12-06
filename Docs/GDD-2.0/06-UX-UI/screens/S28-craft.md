# S28 · `craft` — Chế tạo (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 E9](../UX08-Element-Inventory.md#e9-craft--chế-tạo). Hình: [W71](../wireframes/W71.png). Luật: GSD `ui_screens.json` (`craft`, P1, quay về `bag`), `recipes.json` (41 công thức: 11 ở P1, 30 ở P2 cần `CRAFT_ADVANCED`), `screen_actions.json` (`UI_craft_preview`, `UI_craft_confirm`).

## 1. Mục đích và đường vào
Biến nguyên liệu thành vật phẩm (ví dụ 10 Mảnh Tinh hoa → 1 Tinh hoa tiến hóa) hoặc trang bị. Chế tạo **tức thời** (`seconds: 0`), xem trước bắt buộc, gộp tối đa 10 lần một lệnh (`batch_max`). Vào từ: S23 Nhà chính hoặc Tổ rồng (nút **Chế tạo** trong tab Thông tin, chỉ hiện ở công trình là `station_id`), S52 thẻ nguyên liệu "Dùng để chế tạo", thẻ thiếu vật phẩm (C-16) khi có công thức ra đúng vật phẩm đó.

## 2. Luật hiển thị lấy từ dữ liệu
| Trường | Hiện thành |
|---|---|
| `station_id` | Tab trạm: **Nhà chính** (trang bị) · **Tổ rồng** (Tinh hoa); trạm chưa xây ẩn tab |
| `input_items`, `cost` | Danh sách nguyên liệu "Vảy mỏng 9 · có 14" và vàng |
| `output` | Ô kết quả: vật phẩm + số lượng, hoặc trang bị với `output_preview` (chỉ số chính, độ hiếm, "Chỉ số phụ ngẫu nhiên") |
| `required_hq`, `required_unlock_id` | Khóa: "Cần Nhà chính {n}" / "Cần nghiên cứu Chế tạo nâng cao" |
| `feature` | Công thức P2 ẩn hẳn khi P2 tắt (không hiện mờ, theo D21.31 "không nút chết") |

## 3. Bố cục (L3)
Thanh trên: ← · "Chế tạo" · tab trạm · ×. Trái (≈ 300 dp): danh sách công thức dòng 72 dp (biểu tượng đầu ra, tên, chấm xanh "Làm được ×{n}" khi đủ nguyên liệu); lọc: Tất cả · Làm được · Trang bị · Vật phẩm. Phải: thẻ công thức — ô đầu ra 96 dp; nguyên liệu (mỗi dòng: biểu tượng, tên, "cần × số lần / có"); bộ chọn số lần C-23 (1 tới `min(batch_max, số làm được)`); dòng xem trước. DP: **Chế tạo** (64).

## 4. Luồng
1. Chọn công thức → bộ chọn mặc định 1 → tự gọi `UI_craft_preview` (khung xương ≤ 300 ms); đổi số lần → gọi lại sau 300 ms ngừng chạm.
2. Thiếu nguyên liệu: dòng thiếu đỏ + ✕ + "thiếu {n}", chạm → C-16 nguồn kiếm; nút chính "Thiếu nguyên liệu" khóa.
3. **Chế tạo** → `confirm_cost` (C-14) liệt kê nguyên liệu trừ và đầu ra → `UI_craft_confirm` với `preview_id`.
4. Kết quả: ô đầu ra lóe 300 ms, C-18 hiện vật phẩm; trang bị mới có nhãn "Mới" và nút phụ **Mặc cho rồng** (→ S35).
5. `PREVIEW_EXPIRED`: tải lại xem trước tại chỗ, giữ số lần.

## 5. Câu chữ
`ui.craft.title` "Chế tạo" · `ui.craft.can_make` "Làm được ×{n}" · `ui.craft.need_have` "{tên} {cần} · có {có}" · `ui.craft.locked_hq` "Cần Nhà chính {n}" · `ui.craft.locked_tech` "Cần nghiên cứu Chế tạo nâng cao" · `ui.craft.random_sub` "Chỉ số phụ ngẫu nhiên".

## 6. Chấp nhận
1. Không có công thức nào bán bằng kim cương hay rút ngẫu nhiên trả phí.
2. Số lần tối đa không vượt `batch_max` hay số nguyên liệu đang có.
3. Trang bị chế tạo hiện rõ phần nào cố định, phần nào ngẫu nhiên trước khi xác nhận.

## CRAFT_JOB_V1 (ứng viên, chưa runtime)
When approved, preview duration/batch/slot, atomic start/debit and pinned job, timestamp completion and idempotent claim; no auto reroll; 11 instant P1 unchanged; P2 timed candidate only. [SYSTEM_REVIEW_V2](../../00-Product/SYSTEM-REVIEW-V2.md).
