# Codex · Kiểm thử, sửa lỗi và cảnh đảo

[Lộ trình chung](../LO-TRINH.md) · [Các PR đang mở](https://github.com/nldanh13/wingstolight/pulls) · [Bàn giao của Claude](Claude.md)

Codex phụ trách CL-01 đến CL-05 và CX-01 đến CX-05. Ghi kết quả tại PR của từng mốc. Bắt đầu bằng ca tái hiện lỗi, giữ ca đó làm kiểm thử hồi quy sau khi sửa.

## Mốc 1 · Điểm cần kiểm tra ở `3cf3b757`

- **CL-01** — [play-local.mjs](../../Client/tools/play-local.mjs) truyền `features: []` khi chọn P1. [check-live.mjs](../../Client/tools/check-live.mjs) và [play-android.mjs](../../Client/tools/play-android.mjs) đang dùng [cấu hình mở rộng mặc định](../../Client/tools/local-server.mjs). Cần thử riêng P1 ở lượt đầu và lượt mở lại. Đường chạy Android thuộc mốc 5.
- **CX-01** — [ADR 0015](../adr/0015-pham-vi-sau-p1.md) yêu cầu hai chế độ P1 tắt mọi cờ mở rộng. [RoomWorker](../../Backend/IslandServer/RoomWorker.cs) truyền đủ sáu giá trị tắt. [Program](../../Backend/IslandServer/Program.cs) chỉ truyền ba nên [IslandSession](../../Backend/IslandServer/IslandSession.cs) có thể đọc cờ trang trí, di truyền và cốt truyện từ môi trường cha. Kiểm tra cả hai đường, kể cả sau khi mở lại đảo.

## Bằng chứng cần ghi trong PR

Ghi điều kiện đầu vào, thao tác, kết quả mong đợi và thực tế, ca thử trước và sau sửa. Với lỗi gửi lại lệnh, đối chiếu ID, số thứ tự, biên nhận, trạng thái đảo và tài sản. Với ca cần thiết bị hay công cụ chưa có, ghi phần còn thiếu và kiểm tra phần độc lập.

## Cảnh đảo

Xem [PR cảnh đảo #392](https://github.com/nldanh13/wingstolight/pull/392) trước khi nhận việc. Kiểm tra độ rõ của lưới khi đặt công trình, mặt đất, biển và cây ở cùng góc máy, mức zoom và kích thước khung hình. Đăng ảnh so sánh trong PR riêng khi có thể chụp. Giữ nguyên vị trí ô xây và vùng chạm.
