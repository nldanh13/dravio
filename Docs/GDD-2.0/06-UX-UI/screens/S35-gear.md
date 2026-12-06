# S35 · `gear_view` — Trang bị (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 C6](../UX08-Element-Inventory.md#c6-gear_view--w08-w32). Hình: [W08](../wireframes/W08.png), [W32](../wireframes/W32.png). Kho trang bị: [UX09 §4](../UX09-Storage-Inventory.md#4-trang-bị). Luật: D05-Detail §9, D19, D21.22, `equipment_rules.json`.

## 1. Luật hiển thị lấy từ dữ liệu
| Mục | Giá trị |
|---|---|
| Ô | Tấn công (mở cấp 5) · Phòng thủ (15) · Hỗ trợ (25) |
| Độ hiếm | Common → Primordial (7 bậc); chỉ số phụ 0–3; ô khảm 0–3 |
| Cường hóa | +0 → +10; tỷ lệ 100% tới +5, rồi 90/80/70/60/50%; bảo hộ sau 1–3 lần trượt; giá vàng × hệ số thời đại + đá cường hóa |
| Bộ | 3 bộ mỗi rồng, 1 đang dùng; bộ trang bị không đổi bộ kỹ năng |
| Một món một rồng | Món đang mặc ở rồng khác hiện nhãn tên rồng đó |
| Nâng độ hiếm | 3 món cùng ô cùng độ hiếm → 1 món độ hiếm +1; giữ cường hóa cao nhất; ngọc trả về túi |
| Phân rã (đề xuất) | Hoàn 25% nguyên liệu, không hoàn vàng/kim cương |

## 2. Bố cục
Thanh trên: ← · "Trang bị · {rồng}" · tab Bộ 1/2/3 · ×. Trái: 3 ô dọc (200 × 80 dp). Giữa: lưới túi lọc theo ô đang chọn (3 cột, 120 dp) + nút lọc/sắp xếp. Phải: thẻ so sánh 2 cột. Dưới phải: **Cường hóa** (48) · menu ⋯ (Khảm ngọc, Nâng độ hiếm, Phân rã) · nút chính **Mặc/Tháo** (64).

## 3. Thẻ so sánh
Cột "Đang mặc" và "Món chọn": tên + độ hiếm (chữ) + "+n"; chỉ số chính; chỉ số phụ; ô khảm (●○ kèm hiệu ứng ngọc); dòng tổng thay đổi lên rồng: "Tấn công rồng 142 → 150 ▲". Khi ô trống: cột trái ghi "Trống".

## 4. Luồng
| Việc | Chạm | Thao tác |
|---|---|---|
| Mặc | Ô → món → Mặc | `UI_gear_view_equip`; món đang ở rồng khác → hỏi "Tháo từ {rồng} và mặc?" rồi mới gửi |
| Tháo | Ô có món → Tháo | `UI_gear_view_unequip` |
| Đổi bộ | Chạm tab Bộ 2 | `UI_gear_view_preset_apply`; bộ thiếu món (đã phân rã) hiện ô trống, không lỗi |
| Cường hóa | Món → Cường hóa → hộp (W32) → Cường hóa | `UI_gear_view_enhance_preview` khi mở hộp; `UI_gear_view_enhance` khi xác nhận |
| Khảm ngọc | Món → ⋯ Khảm → chọn ô khảm → chọn ngọc | `UI_gear_view_socket` (C-14); tháo: `UI_gear_view_unsocket` |
| Nâng độ hiếm | Món chính → ⋯ Nâng độ hiếm → chọn 2 món phụ → chọn món đầu ra → xem trước → Xác nhận | `UI_gear_view_rarity_preview` / `UI_gear_view_rarity_upgrade` |
| Phân rã | ⋯ Phân rã → `confirm_irreversible` | Thao tác mới `UI_gear_salvage` |

## 5. Hộp cường hóa (W32)
Tiêu đề "Cường hóa {tên} +4 → +5"; chỉ số trước/sau; giá (vàng, đá) với số dư sau; **tỷ lệ** chữ lớn; nếu < 100%: "Đã trượt {k} lần · chắc chắn thành sau {m} lần nữa". Kết quả: thành công → số chạy + ánh sáng 400 ms; trượt → "Chưa thành công" + bảo hộ cập nhật, không mất cấp, không vỡ món.

## 6. Trạng thái
`empty` (rồng chưa có món nào: C-25 "Trang bị kiếm từ PvE" + Tới PvE) · `ready` · `locked` (ô chưa mở cấp) · `preview` · `pending` · `result` · `insufficient` · `offline_reconnect`.

## 7. Câu chữ
`ui.gear.equip` "Mặc" · `ui.gear.unequip` "Tháo" · `ui.gear.move_confirm` "Tháo từ {rồng} và mặc cho {rồng2}?" · `ui.gear.enh_title` "Cường hóa {tên} +{a} → +{b}" · `ui.gear.enh_pity` "Đã trượt {k} lần · chắc chắn thành sau {m} lần nữa" · `ui.gear.slot_locked` "Mở ở cấp {n}".

## 8. Chấp nhận
1. Mỗi lần chọn món, dòng "thay đổi lên rồng" hiện đúng chênh lệch.
2. Cường hóa trượt không làm giảm cấp hay mất món.
3. Không thể phân rã món đang mặc.
