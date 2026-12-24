# Codex · Kiểm thử, sửa lỗi và cảnh đảo

[Lộ trình chung](../LO-TRINH.md) · [Các PR đang mở](https://github.com/nldanh13/wingstolight/pulls) · [Bàn giao của Claude](Claude.md)

Codex phụ trách CL-01 đến CL-05 và CX-01 đến CX-05. Ghi kết quả tại PR của từng mốc. Bắt đầu bằng ca tái hiện lỗi, giữ ca đó làm kiểm thử hồi quy sau khi sửa.

## PR theo mốc

Các lệnh dưới đây dùng mã của PR tương ứng. Xem [ADR 0015](../adr/0015-pham-vi-sau-p1.md) khi có tính năng mới để cập nhật những cờ phải tắt trong P1.

| Mốc | Nhánh kiểm thử | Cách kiểm tra |
|---|---|---|
| 1 | [#426 · Tách P1](https://github.com/nldanh13/wingstolight/pull/426) | Chạy `node Client/tools/check-live.mjs --p1` rồi thêm `--ui` để thử thao tác chạm. Kiểm cả `--room-p1` và `--island-p1` trong IslandServer.Tests. |
| 2 | [#432 · Xây và nối lại](https://github.com/nldanh13/wingstolight/pull/432) | Xem ca hủy công trình trong `FeaturePauseTests` và phần xem trước khoản hoàn trong `test_research.gd`. |
| 3 | [#428 · Nhận rồng](https://github.com/nldanh13/wingstolight/pull/428) | Xem ca mở lại đảo trong `OfflineCatchUpTests` và giới hạn sở hữu trong `test_dragon_rules.gd`. |
| 4 | [#430 · PvE](https://github.com/nldanh13/wingstolight/pull/430) | Chạy `node Client/tools/check-p1-battle.mjs` để đánh và xem lại sau khi khởi động lại. |
| 5 | [#431 · Android](https://github.com/nldanh13/wingstolight/pull/431) | Chạy `node --test Client/tools/tests/android-trial.test.mjs`, sau đó thử trên máy thật theo [hướng dẫn](../../Client/tools/ANDROID-TRIAL-LQA.md). |

Hai bộ kiểm thử chung dùng `dotnet run --project Backend/IslandServer.Tests -c Release` và `godot --headless --path Client res://tests/run_tests.tscn`. Chuẩn bị máy chủ và client theo [hướng dẫn Godot](../../Client/README.md).

## Bằng chứng cần ghi trong PR

Ghi điều kiện đầu vào, thao tác, kết quả mong đợi và thực tế, ca thử trước và sau sửa. Với lỗi gửi lại lệnh, đối chiếu ID, số thứ tự, biên nhận, trạng thái đảo và tài sản. Với ca cần thiết bị hay công cụ chưa có, ghi phần còn thiếu và kiểm tra phần độc lập.

## Cảnh đảo

Xem [PR cảnh đảo #392](https://github.com/nldanh13/wingstolight/pull/392) trước khi nhận việc. Kiểm tra độ rõ của lưới khi đặt công trình, mặt đất, biển và cây ở cùng góc máy, mức zoom và kích thước khung hình. Đăng ảnh so sánh trong PR riêng khi có thể chụp. Giữ nguyên vị trí ô xây và vùng chạm.
