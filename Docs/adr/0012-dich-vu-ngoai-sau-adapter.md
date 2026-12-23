# 0012. Dịch vụ ngoài nằm sau adapter có dự phòng

- Trạng thái: Đang áp dụng
- Ngày: 2026-12-21
- Phạm vi: `Backend/Realm/providers/`, `Backend/QA/check-vendor-boundary.mjs`

## Bối cảnh
Đăng nhập, gửi thông báo đẩy, dịch chat là dịch vụ thuê ngoài. Khi game tăng trưởng, nhà cung cấp có thể chạm giới hạn tốc độ, đổi giá hoặc ngừng dịch vụ. Nếu mã nghiệp vụ gọi SDK trực tiếp, đổi nhà cung cấp phải sửa khắp nơi.

Lưu ý: repo không có server Go. Máy chủ vương quốc là Node.js (`Backend/Realm`), mô phỏng đảo là C# (`Backend/IslandServer`). C# không gọi ra ngoài; ranh giới này áp dụng cho Node.

## Quyết định
- `providers/index.mjs` khai báo các cổng: `identity.verify`, `push.send`, `translate.translate`. Mã nghiệp vụ chỉ nhận cổng từ `createProviders()`.
- Mỗi cổng là một chuỗi adapter theo thứ tự, chọn bằng `DRAVIO_PROVIDER_<CỔNG>=chinh,du_phong`. Tên lạ làm máy chủ dừng khi khởi động.
- `providers/resilience.mjs`: mỗi adapter có timeout (identity 10 giây, còn lại 3 giây), ngắt mạch sau 3 lỗi liền trong 30 giây, 429 thì nghỉ đúng `Retry-After`, rồi chuyển adapter kế. Hết adapter thì trả `ERR_PROVIDER_UNAVAILABLE`.
- Kết quả trả về (kể cả `null`) là câu trả lời, không thử adapter khác. Lỗi đánh dấu `definitive` không thử lại. Điều này bắt buộc với `identity`: "mã không hợp lệ" ở nhà cung cấp chính không được rơi sang nhà cung cấp phụ để thử vận may.
- Mặc định hiện nay: `identity=local` (mã do realm cấp, ADR 0003), `push=none`, `translate=none`.
- Ba module gọi ra ngoài có trước ADR này được ghi trong `outbound_modules` của `vendor-boundary.json`: `attestation.mjs` (Google Play Integrity), `alerts.mjs` (Slack, Telegram) và `trace.mjs` (OTLP tới collector tự chạy). Mỗi module tự có timeout (CI bắt buộc `AbortSignal.timeout`), hai module đầu có ngắt mạch `breaker.mjs`. Module gọi ra ngoài mới phải vào `providers/`. Khi thêm nhà cung cấp thứ hai cho một trong ba việc trên, chuyển module đó thành cổng trong `providers/`.
- CI chạy `check-vendor-boundary.mjs`: ngoài `providers/` và các module đã đăng ký chỉ được import hạ tầng tự vận hành (pg, redis, ws, express, Colyseus), không `fetch`, `node:https`, `node:tls`. Gói mới phải khai trong `vendor-boundary.json`.
- Không log nội dung lỗi của nhà cung cấp vì có thể chứa khóa API.

## Thêm nhà cung cấp mới
1. Viết `providers/<ten>.mjs` hiện thực đúng phương thức của cổng. Ném `ProviderRateLimited` khi gặp 429, `definitive(error)` khi nhà cung cấp từ chối rõ ràng.
2. Đăng ký trong `ADAPTERS`, thêm gói npm vào `provider_packages` và kiểm giấy phép (ADR 0011).
3. Viết test với adapter giả và lỗi mạng. Bật bằng biến môi trường, giữ adapter cũ ở vị trí dự phòng trong thời gian chuyển.

## Phương án đã loại
Gọi SDK trực tiếp trong mã nghiệp vụ. Một proxy service riêng: chưa đáng chi phí vận hành ở quy mô hiện tại.

## Đừng gỡ nếu chưa
Không bao giờ gọi vendor trực tiếp từ `worker.mjs`, `social.mjs`, `alliance.mjs` hay `governance.mjs`.

## Nguồn
`Backend/Realm/providers/`, `Backend/Realm/test/providers.test.mjs`, `Backend/QA/check-vendor-boundary.mjs`.
