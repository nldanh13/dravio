# S73 · `alliance` — Liên minh (P3, đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Luật: D16, D21.31, `alliance_rules.json`, `alliance_projects.json` (6 dự án), `alliance_bosses.json`. Thao tác: `UI_alliance_create`, `UI_alliance_join`, `UI_alliance_leave`, `UI_alliance_help`, `UI_alliance_donate`, `UI_alliance_boss`, `UI_alliance_claim`.

Chạm tên thành viên ở mọi tab mở [hồ sơ người chơi](S84-player-card.md) (có nút Xem đảo vì cùng hội).

## 1. Luật hiển thị lấy từ dữ liệu
| Mục | Giá trị |
|---|---|
| Mở | NC 5, đã liên kết tài khoản; công trình Nhà liên minh (BLD_017) |
| Tạo hội | 5.000 vàng; tên 3–24 ký tự, thẻ 2–5 ký tự; chế độ mở/duyệt |
| Thành viên | Tối đa 30; rời hội chờ 24 giờ mới vào hội khác |
| Vai trò | Thủ lĩnh · Phó (tối đa 2) · Điều phối (tối đa 3) · Thành viên |
| Xin/mời | 5 đơn/ngày · 10 lời mời/ngày; lời mời hết hạn 24 giờ |
| Trợ giúp | Công trình và nghiên cứu; mỗi người giúp mỗi việc 1 lần; tối đa 5 lượt mỗi việc, 20 lượt mỗi người mỗi ngày; mỗi lượt `max(30 giây, 1%)`, tổng ≤ 10% thời gian gốc |
| Đóng góp | Vàng, thức ăn, gỗ, đá; trần 1.000 × NC mỗi loại mỗi ngày; không hoàn, không có quỹ chung |
| Cấp hội | 1 → 7 qua 6 dự án tuần tự (30.000 vàng → 200.000 gỗ) |
| Boss (cờ phụ, tắt) | 1 lượt/người/ngày, tính tối đa 10.000 sát thương mỗi lượt; mốc cá nhân và mốc nhóm |
| Trò chuyện (cờ phụ, tắt) | 250 ký tự, 3 tin/10 giây, giữ 30 ngày, có báo cáo/tắt tiếng/chặn |

## 2. Chưa có hội
Hai tab: **Tìm hội** (danh sách 72 dp: tên, thẻ, cấp, "{n}/30", chế độ, NC tối thiểu; nút **Gia nhập** hoặc **Xin vào**) · **Tạo hội** (form tên, thẻ, chế độ, mô tả; giá 5.000 vàng; **Tạo** → C-14). Lời mời nhận được nằm đầu tab Tìm hội.

## 3. Đã có hội — 5 tab
| Tab | Nội dung |
|---|---|
| Tổng quan | Huy hiệu, tên [thẻ], cấp, thông báo của thủ lĩnh, dự án đang chạy (thanh + **Đóng góp**) |
| Thành viên | Dòng 72 dp: tên, vai trò, NC, đóng góp tuần, lần hoạt động; ⋯ theo quyền: Đổi vai trò · Mời ra · Chuyển thủ lĩnh |
| Trợ giúp | Việc của thành viên cần giúp (công trình/nghiên cứu, còn {t}, "{k}/5"); **Giúp tất cả** (một chạm, gửi từng `help_request_id`); việc của mình hiện số lượt đã được giúp |
| Dự án | 6 dự án tuần tự; dự án đang chạy: tài nguyên, "{tổng}/{cần}", đóng góp của mình hôm nay "{n}/{trần}"; hộp đóng góp có C-23 → `UI_alliance_donate` (C-15 vì không hoàn) |
| Boss | Ẩn khi cờ phụ tắt. Khi bật: HP tuần, lượt hôm nay, mốc cá nhân/nhóm + **Nhận**; **Đánh** → S41 dạng boss |

**Rời hội**: ⋯ → C-15 "Rời hội? 24 giờ sau mới vào hội khác. Đóng góp không hoàn." Thủ lĩnh rời phải chuyển quyền trước. Thủ lĩnh vắng 30 ngày: banner bầu chọn (48 giờ, cần 50% tham gia).

## 4. Chấp nhận
1. Mọi thao tác hiện hay ẩn theo quyền vai trò; không có nút bấm rồi mới báo "không có quyền".
2. Trợ giúp tất cả không quá 1 chạm.
3. Khu vực tắt liên minh: nút ở HUD ẩn, không để nút chết.
