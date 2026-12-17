# S51 · `mail` — Hộp thư (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 E3](../UX08-Element-Inventory.md#e3-mail--w37). Hình: [W37](../wireframes/W37.png). Kho chờ: [UX09 §6](../UX09-Storage-Inventory.md#6-hộp-thư-như-kho-chờ). Luật: [D20-Detail §9](../../01-Gameplay/D20-Progression-Detail.md), D21.33. Mã màn và thao tác theo GSD: `mail`, `UI_mail_claim`, `UI_mail_claim_all`.

## 1. Luật hiển thị
| Mục | Giá trị |
|---|---|
| Nội dung | Thưởng chưa nhận khi hết hạn, bù lỗi, quà sự kiện, thông báo bảo trì, phần thưởng chờ chỗ trống, báo cáo trận (P3) |
| Hạn | `expires_at`, mặc định 30 ngày; nhiệm vụ ngày chuyển sang: 7 ngày |
| Sức chứa | 100 thư; khi vượt, xóa thư **đã nhận** cũ nhất trước |
| Chờ chỗ trống | **Chốt:** không hết hạn khi đang chờ chỗ; hạn 30 ngày đếm từ lúc có chỗ (D20.36: phần thưởng đã đạt không mất) |

## 2. Bố cục
Thanh trên: ← · "Hộp thư" · **Nhận tất cả** (48) · ⋯ (Xóa thư đã nhận) · ×. Tab: Phần thưởng · Báo cáo · Thông báo (huy hiệu số). Trái 40%: danh sách dòng 72 dp. Phải 60%: nội dung thư + phần thưởng C-18 + nút **Nhận** (64).

## 3. Dòng thư
| Trạng thái | Hiện |
|---|---|
| Chưa đọc | Tiêu đề đậm + chấm |
| Đã đọc, chưa nhận | Tiêu đề thường, biểu tượng quà |
| Đã nhận | ✓, mờ |
| Chờ chỗ trống | Nhãn vàng "Chờ chỗ trống" |
| Sắp hết hạn (≤ 3 ngày) | "Còn {n} ngày" màu cảnh báo + biểu tượng đồng hồ |

## 4. Tương tác
| Việc | Kết quả |
|---|---|
| Mở thư | Đánh dấu đã đọc (cục bộ, đồng bộ nhẹ) |
| Nhận | `UI_mail_claim` → thưởng bay vào túi, trứng Sử thi trở lên mới mở C-18 (S62; không hộp xác nhận, xem chốt dưới) |
| Nhận tất cả | `UI_mail_claim_all`: chỉ thư **không cần chọn** và không chờ chỗ; thư có lựa chọn phải mở riêng; tóm tắt "Đã nhận {n} thư · {m} thư cần mở" |
| Nhận thư chờ chỗ | Nút khóa với lý do ("Kho trứng đầy 8/8") + **Tới Tổ rồng** |
| Xóa thư đã nhận | Hộp xác nhận một bước; không xóa thư chưa nhận |
| Báo cáo trận (P3) | Mở S42 |

> **Chốt:** GSD đặt `confirmation_required: true` cho hai thao tác nhận thư. Nhận thư không tốn gì nên UI không hiện hộp xác nhận (D21.39, D-spec đứng trên GameData); C-18 hiện ngay sau biên nhận.

## 5. Câu chữ
`ui.mail.expires` "Còn {n} ngày" · `ui.mail.waiting` "Chờ chỗ trống" · `ui.mail.claim_all_done` "Đã nhận {n} thư · {m} thư cần mở" · `ui.mail.empty` "Hộp thư trống."

## 6. Chấp nhận
1. Không thao tác nào xóa thư còn quà chưa nhận.
2. Phần thưởng không vào được kho luôn tới hộp thư, không mất.
