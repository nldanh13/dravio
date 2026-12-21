# 0004. Cổng vào hẹp, giới hạn tốc độ toàn cục, không tin header chuyển tiếp

- Trạng thái: Đang áp dụng
- Ngày: 2026-12-21
- Phạm vi: `Backend/Realm/host.mjs` (`guard`), `worker.mjs`

## Bối cảnh
Mỗi lần ghép phòng tốn một truy vấn DB và có thể sinh một tiến trình C#. Kẻ tấn công đổi mã liên tục sẽ vượt mọi giới hạn theo tài khoản.

## Quyết định
- HTTP chỉ nhận `POST /matchmake/create/island`, thân 1–2048 byte. Mọi thứ khác trả 400 và đóng kết nối.
- Token bucket **toàn cục** (tối đa 50 yêu cầu dồn, nạp lại 25 yêu cầu mỗi giây) chạy trước mọi truy vấn DB. Không đọc `X-Forwarded-For` vì header do client đặt; máy chủ nghe trên loopback sau proxy TLS.
- Khung lệnh tới worker tối đa 24 KiB, phản hồi 34 MiB, kiểm magic mỗi khung.
- Đang bảo trì trả 503 kèm `Retry-After`.

## Phương án đã loại
Giới hạn theo IP từ header: giả mạo được. Giới hạn theo tài khoản: không chặn được mã rác.

## Đừng gỡ nếu chưa
Proxy phía trước đã ký/ghi đè header tin cậy và có bài tải chứng minh DB chịu được.

## Nguồn
`Backend/Realm/host.mjs`, `Backend/Realm/area.mjs` (`bucket`), `Backend/Realm/worker.mjs` (`REQUEST_LIMIT`).
