# Alpha P1 — 7 ngày chơi thử kín (Windows)

Chỉ chạy P1, không nạp, không quảng cáo, không upload hoặc mở gate. Các tệp báo cáo tách khỏi Island save. Không chỉnh Audio, Tutorial UI, Settings UI, catalog hay freeze. Android transport chưa được duyệt (CURRENT), nên **không dùng APK kết nối bị chặn như bằng chứng chơi thử**.

## Chạy và lấy báo cáo

1. Dùng Unity 6000.6.10f1 và Dravio → Chơi Alpha P1 (hồ sơ riêng) để kiểm nhanh; sau đó Windows x64 (Alpha P1 release), Mono, non-development; chỉ menu Alpha thêm define DRAVIO_ALPHA_PLAYTEST. Không lưu define vào Player Settings. Build Windows thường không tạo/thu thập báo cáo. Không mở nhiều instance cùng profile.
2. Mở bản Windows Alpha; báo người chơi rằng các số liệu ẩn danh được giữ cục bộ, chỉ gửi khi họ chọn. 10–20 người, dùng thư mục profile riêng; bắt đầu với profile Alpha mới nếu tự nguyện, không xóa save cũ. Ghi nhận ngày bắt đầu/kết thúc ở bảng thử nghiệm riêng, không thu thông tin nhận dạng trong JSON.
3. Chơi theo vòng P1 3–7 ngày. Bấm F8 khi đang focus game để xuất JSON hoặc thoát game bình thường (tự tổng hợp khi đóng). Chờ tệp cập nhật; kiểm tại `%USERPROFILE%\AppData\LocalLow\Dravio\Dravio\AlphaP1\Playtest\alpha-playtest-report.json` (Editor và Windows chung đường dẫn nhưng phân biệt platformCode). Không gửi toàn bộ profile, save, ảnh chụp, Unity log hay crash dump. Chỉ gửi report nếu đồng ý. Mỗi phiên checkpoint 30 giây, pause/focus/quit; ghi nền và thay thế tệp; kill/crash có thể mất phần chưa checkpoint. Export tối đa 256 phiên mới nhất, file session không bị xóa tự động.
4. Tổng hợp offline (mỗi tester gửi **một** report cuối; không đếm report trùng): `node Client/tools/summarize-alpha-playtest.mjs report1.json report2.json`. Không gửi file lên GitHub. Script bỏ phiên Editor, không suy ra danh tính hoặc retention ngày 1/7 từ thời gian tuyệt đối.
5. Chạy `node Client/tools/check-alpha-pre-release.mjs --dotnet`. Đây là script tổng hợp mới vì không thấy tên script Pre-release Alpha Đợt 2 trong main đọc được; nối lại các guard hiện hành, GameData, readiness baseline, LQA, test server. `--require-alpha` vẫn là cổng evidence độc lập, không tự mở.

## Ý nghĩa số liệu

- `tutorialAtStart` và `tutorialCompleted` là bitmask 11 bit TUT_001–011. `tutorialSeconds[0..10]` là giây foreground từ lần đọc hồ sơ hợp lệ, gán cho bước chưa hoàn tất đầu tiên. TUT_001 region_ok đã có sẵn nên thường 0 giây, không giả lập thời gian. Cộng các phiên, không coi đã hoàn tất trước lúc đo là mới hoàn thành.
- `harvests/builds/upgrades/feeds`: số lệnh đã nhận receipt thành công có thay đổi tương ứng, không phải số lần chạm nút, số vật phẩm hoặc số rồng. Recovery trước khi bind không được đếm lại. TUT_001 là baseline; 10 thao tác tutorial còn lại đo theo cờ thật.
- `pveWins/pveLosses` (20 ô PVE_001–020) chỉ theo receipt; `pveUnconfirmed` là đóng app khi còn yêu cầu chưa có receipt, không phải thua/bỏ trận server; `pendingStage` 1–20 tại checkpoint crash nếu chưa clear; `replaySkipped` là người chơi bỏ qua replay trận mới (không tính replay lịch sử). Không có quyền hủy trận mới trong P1.
- FPS trung bình = frame count / elapsed active; thấp nhất = 1 / frame lâu nhất trong foreground (không phải 1% low). Loại pause/focus và frame đầu sau resume; không bỏ hitch foreground. RAM lấy mẫu 5 giây, Unity reserved và Windows working set của process game, **không phải tổng RAM máy chủ**, không cam kết đỉnh tuyệt đối. Editor RAM không đại diện bản build. `installedRamGiB` làm tròn xuống và platformCode 1 Windows player/3 Editor; 2 dành Android khi có luồng duyệt.
- DRS thực tế theo ScalableBufferManager width factor (số giây theo bốn khoảng 100/90/85/75%, không phải benchmark GPU), số lần đổi, min; GC collection gen0 và số lần Loc không resolve. 6 nhóm đếm exception theo thứ tự NRE, argument, invalid operation, OOM, exception khác, error/assert. Không lưu message, stack, timestamp, UID, hash thiết bị, tên rồng, request hoặc token; file chỉ chứa số/boolean/mảng. `ioFailures` là số lỗi ghi lần trước, có thể thiếu nếu ổ đĩa không ghi được.

## Chạy trên thiết bị thật (chưa có evidence)

- Windows máy tầm trung: 30 FPS mặc định, đo 120 giây ở đảo HQ thấp rồi HQ cao (fixture riêng), 20 lần zoom gần/xa nhanh, 10 lần đảo ↔ PvE/replay; so GC Alloc, Main Thread/GPU ms, Working Set, số RenderTexture trước/sau với Profiler/Frame Debugger. Kiểm pause/resume và 2–3 lần đóng mở đúng save, thử F8 và không có report ở build thường. Tách profiler run khỏi số liệu release non-development.
- Android RAM 3–4 GB: sau khi transport P1 được duyệt, kiểm Vulkan và GLES riêng, 30/60 FPS, cảnh mưa/zoom, thermal 10–15 phút, Memory Profiler/adb dumpsys meminfo, actual dynamic scale, resume. Không tạo bằng chứng bằng fake/fixture transport. Không có GPU Windows hoặc Android thực tế trong CI.

## Checklist quyết định sau 7 ngày (ngưỡng đề xuất, không thay freeze)

- [ ] Đủ 10–20 báo cáo cuối không trùng, đủ các phiên/giờ chơi, không trộn Editor; ghi số người không gửi.
- [ ] Tỉ lệ hoàn thành 11 bước; ưu tiên bước nghẽn và trung vị thời gian từng bước (mục tiêu đề xuất ≥80% hoàn thành trong nhóm mới).
- [ ] Thời lượng/phiên và tổng phiên; xem các phiên 5–10 phút theo lịch P1, không suy ra D1/D7 thật.
- [ ] Tần suất thu hoạch, xây, nâng cấp, cho ăn; kiểm người đã qua tutorial có tiếp tục vòng lặp.
- [ ] PVE_001–020: tỷ lệ thắng/thua theo mẫu, số chưa xác nhận, bỏ replay; không ép rồng chưa trưởng thành PvE.
- [ ] FPS trung bình và frame lâu nhất, kèm profile 30 FPS; đề xuất trung bình ≥28 FPS trên máy mục tiêu, điều tra hitch chứ không chỉ nhìn FPS.
- [ ] Peak RAM/GC, DRS actual transitions và thời gian ở 75%, so 10 vòng cảnh/zoom để phát hiện tăng RAM, tụt FPS hoặc rung tỷ lệ.
- [ ] Exception/OOM, phiên không đóng, lỗi IO, lưu bị kẹt: không mở rộng nếu còn lỗi mất tiến trình, crash tái lập hoặc OOM.
- [ ] Missing localization = 0 trong phiên; kiểm tay VI/EN toàn P1, không raw key, tràn chữ hoặc trộn ngôn ngữ.
- [ ] Mọi cổng thiết bị/transport/evidence còn chặn ghi rõ; chỉ nâng phase khi người phụ trách duyệt, không auto mở.
