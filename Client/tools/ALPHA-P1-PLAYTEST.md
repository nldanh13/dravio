# Dravio — Alpha P1: phát hành kín, không production

Không dùng tài khoản/hồ sơ thực trong fixture. Cổng release_candidate theo CURRENT §2–4; không bật Lõi Đảo, hành quân, Vương quốc, P3/IAP. Không mở tính năng, sửa catalog hay đổi freeze. Android hiện BLOCKED vì ApprovedConfiguration/ApprovedFactory chưa được duyệt, không thay bằng fixture hoặc fake server.

## 5 bước trên Windows

1. Cập nhật main bằng git pull --ff-only (sao lưu thay đổi cục bộ trước), mở thư mục Client bằng Unity **6000.6.10f1** với Windows Build Support, Android Build Support + SDK/NDK/JDK và .NET SDK 8. Không thay Linear, không dùng Development/DRAVIO_QA, sao lưu hồ sơ nếu đã từng dùng Alpha.
2. Menu **Dravio → Chơi Alpha P1 (hồ sơ riêng)** chạy chính Boot/campaign private child, không Realm/Colyseus. Trong 30 phút thật: tạo thủ lĩnh, đủ 11/11 tutorial, thu hoạch, nâng HQ, cho ăn, quay lại và kiểm tra UID/tiến trình. Rồng con chưa đủ tuổi PvE trong 30 phút (tối thiểu 81 phút nếu small/well-fed); chờ điều kiện tự nhiên, tiếp tục thắng màn 1–4 và mở replay. Kiểm tra bóng dưới chân, nắng ngày/đêm, cỏ/hoa/đường mòn, nhãn chữ trắng ở zoom gần và nhãn ẩn ở zoom xa mà bong bóng đầy/thanh tiến độ vẫn hoạt động khi trong viewport; giãn cửa sổ 16:9, 4:3, zoom/pan.
3. Window → General → Test Runner: chạy EditMode/PlayMode (Gameplay), kiểm riêng IslandLightingPlanTests, IslandZoomTests, UiShellTests. Lưu XML và Editor.log, so sánh đảo khi HQ cao (không dùng tài khoản thử thật), Frame Debugger/Profiler 120 giây camera ở tier Low/Medium/High. Chỉ đánh dấu PASS khi thực thi Editor và nhìn trực tiếp. Thoát game sạch trước khi sao lưu; kiểm file island.sav và island.bak trong persistentDataPath/AlphaP1/Island; mở lại cùng UID, tài sản, việc và replay, không đổi profile cũ.
4. File → Build Profiles → Windows, Switch Platform, Mono x64. **Dravio → Build → Windows x64 (Alpha P1 release)**, đường dẫn mới ngoài Client. Giữ trọn thư mục exe + _Data cùng DravioServer. Mở trên hai máy Windows trước khi gửi ZIP nội bộ 10–20 người; kiểm không có nút BUG, không Realm/P3/IAP, không core/flight, tiến trình riêng từng máy. Không chia sẻ file save, QA endpoint, invite hoặc log thô có bí mật.
5. Build Profiles → Android, Switch Platform; **Dravio → Build → Android trial ARM64 (release)** chỉ xuất APK kiểm tra cấu hình, IL2CPP ARM64, non-development, không QA; cài bằng adb install trên thiết bị nội bộ. Hiện Android chưa có transport P1 được duyệt, phải dừng ở màn kết nối bị chặn; **không gửi APK như Alpha chơi được**. Sau khi có transport được duyệt, chạy lại đầy đủ vòng chơi thực trên Android, bao gồm pause/resume, xoay, RAM/thermal và 30 FPS, rồi mới phân phối.

## Tiêu chí bàn giao

- Lệnh kiểm tra: node GameData/check-all.mjs; node Client/tools/check-toolchain.mjs; node Client/tools/check-asset-imports.mjs; dotnet run --project Backend/IslandServer.Tests/Dravio.IslandServer.Tests.csproj -c Release. CI và headless không thay bằng chứng Unity/thiết bị.
- Ghi riêng FTUE 30 phút thực và timestamp đạt tuổi PvE; không ép kết quả 1–4 vào 30 phút hoặc cấp vật phẩm để qua kiểm tra. Ca QA server dùng đồng hồ ảo và fixture trưởng thành riêng, không có đường gọi từ player.
- Báo lỗi/crash bằng log đã che UID, mã mời, đường dẫn riêng; ghi cấu hình máy, resolution, phiên bản/commit, thời điểm và bước tái hiện. Chưa cam kết 30 FPS, Alpha công khai hay Store.
