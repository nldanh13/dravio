# S56–S59 · Tài khoản: `account_view`, `account_link`, `account_delete`, `link_reminder` (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 E7](../UX08-Element-Inventory.md#e7-account_view-account_link-account_delete-link_reminder--w44w47). Hình: [W44](../wireframes/W44.png)–[W47](../wireframes/W47.png). Luật: [D01-Account-Detail §2](../../01-Gameplay/D01-Account-Detail.md).

## 1. `account_view`
| Dòng | Khách | Đã liên kết |
|---|---|---|
| Trạng thái | Chữ vàng "Chưa liên kết · dữ liệu chỉ ở máy này" | "Google · a•••@gmail.com" hoặc "Email · …" |
| UID | Rút gọn + Sao chép | như trái |
| Khu vực | "Việt Nam" (chỉ đọc; đổi qua hỗ trợ) | như trái |
| Nút | **Liên kết tài khoản** (64) | **Đăng xuất** (48) |
| Cuối | **Xóa tài khoản** (48, kiểu nguy hiểm) | như trái |

Đăng xuất: hộp một bước "Đăng xuất khỏi máy này? Việc đang chạy vẫn tiếp tục." → S01.

## 2. `account_link`
1. Chọn nhà cung cấp: **Google**, **Email** (Android); iOS thêm Apple. Nút 64 dp cao, có logo + chữ.
2. Đăng nhập nhà cung cấp (giao diện hệ thống). Hủy → về bước 1, không lỗi.
   Gửi bằng `UI_account_view_link` (GSD; `provider`, `proof`).
3. Tài khoản đích **chưa có dữ liệu** → gắn vào UID hiện tại → C-18 quà liên kết một lần (ví dụ 100 ◇) → toast "Đã liên kết".
4. Tài khoản đích **đã có dữ liệu** → màn xung đột:
   - Hai thẻ 480 × 360: tên thủ lĩnh, Nhà chính, số rồng, kim cương, lần chơi cuối; nhãn "Máy này" / "Tài khoản {nhà cung cấp}".
   - Chọn thẻ (viền vàng). Bản bị bỏ có kim cương mua → cảnh báo đỏ + biểu tượng: "Bản này có {n} kim cương đã mua. Kim cương không được gộp."
   - Xác nhận: gõ "GIỮ" **hoặc** giữ nút 3 giây (vòng tiến độ trong nút).
   - Màn kết: "Đã giữ bản {X}. Bản kia lưu ẩn 30 ngày; liên hệ hỗ trợ nếu cần đổi lại."

## 3. `account_delete` (3 bước)
| Bước | Nội dung | Nút |
|---|---|---|
| 1 | Danh sách những gì bị xóa (đảo, rồng, vật phẩm, kim cương, tiến trình); "Có 7 ngày để hủy bằng cách đăng nhập lại" | Hủy · **Tiếp tục** |
| 2 | Ô gõ "XÓA" (đúng chữ in hoa có dấu; bàn phím tự bật in hoa) | Hủy · **Xóa tài khoản** (khóa tới khi đúng) |
| 3 | "Đã lên lịch xóa ngày {d}. Đăng nhập lại trước ngày này để hủy." | **Đóng** → S01 |

**Trạng thái client 23/12/2026.** `UI_account_delete_request` chưa có hợp đồng và máy chủ. Bước 3 tạo nội dung yêu cầu để người chơi sao chép và nói rõ là **chưa gửi**; không báo đã lên lịch xóa. Mở từ Cài đặt, tab Tài khoản và Hỗ trợ.

Đăng nhập lại trong 7 ngày: hộp "Tài khoản đang chờ xóa ngày {d}" với **Hủy xóa** (chính) và **Tiếp tục xóa**. Thao tác mới: `UI_account_delete_request`, `UI_account_delete_cancel`.

## 4. `link_reminder`
Thẻ 320 × 120 dp không chặn, góc trái giữa. Hiện khi chơi ≥ 24 giờ **hoặc** Nhà chính 3; **không** hiện trong trận, khi đang xem nở/tiến hóa, trong 60 giây đầu phiên, khi có hộp thoại khác; tối đa 1 lần/ngày. Nút **Liên kết** · **Để sau 7 ngày**. Mở PvP/liên minh/giao thương khi chưa liên kết: hộp yêu cầu liên kết (chặn tính năng, không phải thẻ nhắc).

## 5. Câu chữ
`ui.acc.guest` "Chưa liên kết · dữ liệu chỉ ở máy này" · `ui.link.warn_paid` "Bản này có {n} kim cương đã mua. Kim cương không được gộp." · `ui.link.hold` "Giữ 3 giây để chọn bản này" · `ui.del.scheduled` "Đã lên lịch xóa ngày {d}. Đăng nhập lại trước ngày này để hủy." · `ui.remind.body` "Liên kết để giữ đảo và rồng khi đổi máy".

## 6. Chấp nhận
1. Không có đường nào xóa tài khoản hoặc bỏ một bản dữ liệu chỉ với một chạm.
2. Cảnh báo kim cương mua luôn hiện khi áp dụng.
3. Thẻ nhắc không bao giờ che nút chính hoặc chặn thao tác.
