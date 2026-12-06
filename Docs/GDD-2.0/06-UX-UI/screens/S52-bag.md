# S52 · `bag` — Túi đồ (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 E4](../UX08-Element-Inventory.md#e4-bag--w38-w39). Hình: [W38](../wireframes/W38.png), [W39](../wireframes/W39.png). Kho: [UX09 §3](../UX09-Storage-Inventory.md#3-túi-đồ). Luật: D19, `items.json`.

## 1. Bố cục
Thanh trên: ← · "Túi đồ" · 🔍 · "Sắp xếp ▾" · ×. Trái: cột 7 tab dọc 56 dp, cuộn được. Giữa: lưới ô 96 dp (6–7 cột). Phải 560 dp: thẻ chi tiết. DP: nút hành động theo loại.

## 2. Ô vật phẩm
Biểu tượng, viền độ hiếm + chữ độ hiếm nhỏ khi chọn, "×12" góc dưới phải, chấm "Mới" (mất khi xem). Số > 999 viết "1,2K"; thẻ chi tiết hiện số đầy đủ.

## 3. Thẻ chi tiết
Tên · độ hiếm · mô tả ≤ 3 dòng · "Đang có {n}" · **Nguồn kiếm** (mỗi dòng: nguồn + "Đi tới") · **Nơi dùng** (cho nguyên liệu) · nút hành động.

| Loại | Nút chính | Đi đâu |
|---|---|---|
| Cuộn/sách kỹ năng | Dùng cho rồng | Bộ chọn rồng → S34 với cuộn chọn sẵn |
| Vật phẩm tiến hóa | Xem nơi dùng | S38 của rồng phù hợp (hoặc danh sách rồng lọc sẵn) |
| Nguyên liệu, ngọc, bản vẽ | Xem nơi dùng | S35 hoặc S23 |
| Tăng tốc | Sử dụng | Hộp W39 |
| Tăng tốc trưởng thành | Sử dụng | Hộp W39 với bộ chọn rồng |
| Trang bị | Mặc cho rồng · ⋯ Phân rã | S35 |
| Mỹ phẩm | Xem | P4 |

## 4. Hộp Sử dụng (W39)
1. Bộ chọn số lượng C-23 (− [n] +, thanh trượt, "Tối đa").
2. Chọn mục tiêu (việc đang chạy: tên + thời gian còn; hoặc rồng).
3. Dòng xem trước: "Việc Nhà chính xong sớm 15 phút · còn 1 giờ 05 phút"; dùng quá số cần: chữ vàng "Dư {x} phút sẽ mất" và nút "Chỉ dùng đủ".
4. **Sử dụng** → `UI_bag_use` (có xác nhận theo `screen_actions`). `PREVIEW_EXPIRED` → tính lại tại chỗ.

## 5. Trạng thái
`empty` (theo tab, UX09 §3.4) · `ready` · `pending` · tìm không thấy: "Không có vật phẩm tên '{q}'".

## 6. Chấp nhận
1. Mọi vật phẩm có ít nhất một dòng nguồn kiếm hoặc nơi dùng.
2. Tăng tốc không bao giờ dùng quá mà không cảnh báo.

S52 đọc bag_presentation trong ux_specs. Lưới mặc định chỉ hiển thị stack có số lượng dương theo phase đang bật, gom cuộn thành một nhóm. Mở nhóm để chọn đúng ID, xem biểu tượng kỹ năng, số lượng và điều kiện dùng.
