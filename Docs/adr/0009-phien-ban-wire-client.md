# 0009. Phiên bản wire của client, nâng máy chủ trước

- Trạng thái: Đang áp dụng
- Ngày: 2026-12-21
- Phạm vi: `Backend/Realm/version.mjs`, Unity RealmPanel

## Bối cảnh
Người chơi không cập nhật app cùng lúc. Máy chủ mới từ chối client cũ quá sớm là khóa người chơi; chấp nhận dạng dữ liệu lạ là lỗi ngầm.

## Quyết định
- Client gửi `client_version`. Không có trường này nghĩa là bản cũ (1). Máy chủ không bao giờ nhận số lớn hơn `CURRENT`.
- Thứ tự nâng cấp: mọi máy chủ chính và dự phòng trước, client sau. Chỉ khi đó mới đặt `DRAVIO_REALM_MIN_CLIENT=2`, trả 426 hoặc thông báo cập nhật.
- Đây là phiên bản giao thức, không phải kiểm tra bản build trên Store.

## Đừng gỡ nếu chưa
Có cơ chế bắt buộc cập nhật từ Store và số liệu tỷ lệ người chơi trên bản cũ.

## Nguồn
`Backend/Realm/version.mjs`, [OPERATIONS](../../Backend/Realm/OPERATIONS.md) mục nâng cấp 21/12/2026.
