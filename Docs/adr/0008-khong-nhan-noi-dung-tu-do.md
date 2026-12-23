# 0008. Hỗ trợ và chat mặc định không nhận nội dung tự do

- Trạng thái: Đang áp dụng
- Ngày: 2026-12-21
- Phạm vi: `Backend/Realm/support.mjs`, `Backend/Realm/alliance.mjs`

## Bối cảnh
Văn bản tự do và ảnh do người chơi gửi cần kiểm duyệt, lưu trữ dữ liệu cá nhân và là lý do Store gỡ app. Đội chưa có hệ thống kiểm duyệt.

## Quyết định
- Phiếu hỗ trợ chỉ có danh mục cố định (`account`, `progress`, `connection`, `other`). Không nhận văn bản, email, mã máy, biên nhận thanh toán hay log thô. Hết hạn sau 30 ngày.
- Chat liên minh mặc định chỉ có câu dựng sẵn, tối đa 3 lần trong 10 giây. `DRAVIO_REALM_CHAT=private` mở văn bản 200 ký tự với bộ lọc cơ bản, chỉ cho nhóm kín đã thống nhất cách quản lý.
- Không có tải ảnh đại diện hay cờ do người chơi tạo.

## Đừng gỡ nếu chưa
Có kiểm duyệt (người hoặc máy), báo cáo/khóa người dùng, chính sách lưu trữ và đánh giá Store. Dịch tự động, nếu thêm, đi qua cổng `translate` (ADR 0012).

## Nguồn
`Backend/Realm/support.mjs`, `Backend/Realm/alliance.mjs` (`presets`), [OPERATIONS](../../Backend/Realm/OPERATIONS.md), [PRIVACY_POLICY_DRAFT](../GDD-2.0/04-Business-LiveOps/PRIVACY_POLICY_DRAFT.md).
