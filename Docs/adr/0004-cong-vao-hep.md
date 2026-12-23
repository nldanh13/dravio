# 0004. Cổng vào hẹp, giới hạn tốc độ toàn cục, không tin header chuyển tiếp

- Trạng thái: Đang áp dụng
- Ngày: 2026-12-21
- Phạm vi: `Backend/Realm/host.mjs` (`guard`), `worker.mjs`

## Bối cảnh
Mỗi lần ghép phòng tốn một truy vấn DB và có thể sinh một tiến trình C#. Kẻ tấn công đổi mã liên tục sẽ vượt mọi giới hạn theo tài khoản.

## Quyết định
- HTTP chỉ nhận `POST /matchmake/create/island`, thân 1–2048 byte. Mọi thứ khác trả 400 và đóng kết nối.
- Token bucket **toàn cục** (tối đa 50 yêu cầu dồn, nạp lại 25 yêu cầu mỗi giây) chạy trước mọi truy vấn DB, nên mã rác đổi liên tục cũng không vượt được.
- Mặc định không đọc `X-Forwarded-For` vì header do client đặt. Chỉ khi `DRAVIO_REALM_TRUST_PROXY=1`, kết nối đến từ loopback và header có đúng một giá trị (proxy TLS trên cùng máy ghi đè, không nối thêm) thì mới dùng địa chỉ đó (`edge.mjs`).
- WebSocket bị giới hạn số kết nối theo dải mạng (/24 IPv4, /48 IPv6, mặc định 64) và theo tổng, từ chối trước khi tới xác thực hay DB.
- Khung lệnh tới worker tối đa 24 KiB, phản hồi 34 MiB, kiểm magic mỗi khung.
- Đang bảo trì trả 503 kèm `Retry-After`.

## Phương án đã loại
Giới hạn theo IP lấy thẳng từ header: giả mạo được, nên chỉ tin header khi proxy cục bộ ghi đè. Giới hạn theo tài khoản: không chặn được mã rác.

## Đừng gỡ nếu chưa
Proxy phía trước đã ký/ghi đè header tin cậy và có bài tải chứng minh DB chịu được.

## Nguồn
`Backend/Realm/host.mjs`, `Backend/Realm/area.mjs` (`bucket`), `Backend/Realm/worker.mjs` (`REQUEST_LIMIT`), `Backend/Realm/edge.mjs`.
