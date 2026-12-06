# D21 — Phương pháp đo thông số UX/UI và hiệu suất

**Tài liệu bổ trợ cho [D21-Interface-Detail.md](D21-Interface-Detail.md) | 2026-12-06.** Mỗi thông số trong D21-Interface-Detail có một **mã đo (M-xx)** ở đây, gồm: định nghĩa chính xác, đơn vị, công cụ, quy trình, cỡ mẫu và điều kiện **đạt**. Một thông số không có cách đo thì chưa phải thông số. Bản máy đọc (cho CI và test tự động): [ux_specs.json](../../../GameData/GCD-1.0/ux_specs.json), [perf_budgets.json](../../../GameData/GCD-1.0/perf_budgets.json), [measurements.json](../../../GameData/GCD-1.0/measurements.json).

> **Đọc nhanh**
> - Đo trên **bản release** (không phải development build), máy đã chuẩn bị theo §1. Profiler chỉ dùng để tìm nguyên nhân, không dùng để chấm đạt/không đạt.
> - Mỗi phép đo trong lab lặp **ít nhất 5 lần** (khởi động: 10 lần); chấm theo **trung vị** và **p90/p95** như từng mục ghi.
> - Số liệu sau phát hành lấy từ Google Play vitals và telemetry của game; ngưỡng ghi rõ cửa sổ thời gian và nhóm người dùng.

---

## 1. Chuẩn bị chung cho mọi phép đo trong lab

| Điều kiện | Giá trị |
|---|---|
| Bản build | Release, IL2CPP, đúng cấu hình phát hành; bật lớp telemetry đo (§9), tắt Development Build và Deep Profile |
| API đồ họa | Vulkan khi máy hỗ trợ. Unity cảnh báo FrameTimingManager có thể làm giảm hiệu năng GPU khi ghi trên OpenGL ES ([Unity](https://docs.unity.com/en-us/engine/6000.5/manual/analysis/graphics-performance-profiling/profile-rendering/frame-timing-manager/manager.md)); máy chỉ có GLES thì ghi chú kết quả GPU là ước lượng |
| Máy | Khởi động lại, chờ 2 phút yên lặng; tắt cập nhật tự động; xóa ứng dụng chạy nền |
| Mạng | Chế độ máy bay + Wi-Fi tới mạng lab định hình theo §6.2 |
| Màn hình | Tắt độ sáng tự động, độ sáng 50%, tắt chế độ tiết kiệm pin, tắt chế độ màu tùy chỉnh |
| Pin | 80–100%, **không cắm sạc** (sạc làm máy nóng và sai số đo pin) |
| Nhiệt độ phòng | 25 ± 3 °C; máy đặt trên bàn, không ốp, không quạt |
| Tài khoản | Tài khoản test cố định có trạng thái chuẩn (§1.1) |

### 1.1 Trạng thái chuẩn cho bài đo
- **Đảo nặng nhất:** nhà chính 25, đảo 64 × 64, 40 rồng có mặt, mọi công trình tối đa, bố cục đầy trang trí. Dùng cho đo khung hình, RAM, nhiệt.
- **Đảo đầu game:** sau "Hành trình đầu tiên". Dùng cho đo khởi động lần đầu và luồng tân thủ.
- Hai trạng thái được tạo bằng script seed dữ liệu server, giống hệt nhau giữa các lần đo.

### 1.2 Kịch bản camera chuẩn (dùng cho M-10 đến M-16)
Script tự động 120 giây trên đảo nặng nhất: 30 giây pan ngang qua toàn đảo, 30 giây pinch zoom từ xa nhất tới gần nhất rồi ngược lại, 30 giây focus lần lượt 10 rồng, 30 giây mở/đóng 5 panel. Script phát lại cùng chuỗi input mỗi lần.

---

## 2. Vùng chạm và chữ

### M-01 · Kích thước vùng chạm (D21-Detail §2)
- **Định nghĩa:** với mọi phần tử nhận chạm, kích thước nhỏ hơn trong hai chiều của vùng nhận chạm, đổi ra dp: `dp = px × 160 / Screen.dpi`.
- **Công cụ:** test tự động (Unity Test Framework, chạy trên máy) duyệt mọi `Selectable` và collider chọn trên đảo đang hiển thị ở từng màn; lấy `RectTransform` → góc màn hình bằng `GetWorldCorners` + camera UI.
- **Mẫu:** mọi màn của bản đầu, trên máy có màn **nhỏ nhất theo inch** trong ma trận (§10) và ở cả hai tỷ lệ 16:9 và 21:9.
- **Đạt:** 100% phần tử ≥ 48 dp; 4 nút chính dưới phải và nút "Đánh", "Xây", "Thu hoạch" ≥ 64 dp.

### M-02 · Khoảng cách giữa vùng chạm
- **Định nghĩa:** khoảng cách nhỏ nhất giữa mép hai vùng nhận chạm cạnh nhau, đổi ra dp như M-01.
- **Công cụ, mẫu:** như M-01.
- **Đạt:** 100% cặp ≥ 8 dp.

### M-03 · Cỡ chữ
- **Định nghĩa:** chiều cao em của font hiển thị, đổi ra dp ở mức phóng chữ 100%. Unity không có đơn vị sp; tài liệu này quy ước **1 sp = 1 dp ở mức phóng 100%**.
- **Công cụ:** test tự động duyệt mọi `TMP_Text` đang hiển thị, lấy `fontSize` × hệ số scale của canvas → px → dp.
- **Đạt:** chữ thân ≥ 16 dp; nhãn nút và số HUD ≥ 18 dp; phần tử gắn tag `caption` ≥ 12 dp; không phần tử nào khác dưới 16 dp.

### M-04 · Phóng chữ 200% không mất nội dung
- **Định nghĩa:** ở mức phóng 200%, không có chữ bị cắt, tràn khung hoặc chồng lên phần tử khác.
- **Công cụ:** test tự động: với mọi `TMP_Text`, kiểm tra `isTextOverflowing == false` và `textBounds` nằm trong `RectTransform` cha; chạy với bộ chuỗi giả dài nhất (+30% so với tiếng Việt, gồm "ỗ ặ ữ ẫ").
- **Đạt:** 0 lỗi ở mức 100%, 125%, 150%, 200%.

### M-05 · Tương phản
- **Định nghĩa:** tỷ lệ tương phản WCAG `(L1 + 0,05) / (L2 + 0,05)`, với `L = 0,2126 R + 0,7152 G + 0,0722 B` sau khi tuyến tính hóa từng kênh ([W3C G18](https://www.w3.org/WAI/WCAG22/Techniques/general/G18.html)).
- **Công cụ:** test tự động chụp hai ảnh mỗi màn: có chữ và ẩn chữ. Màu chữ lấy từ pixel cách mép nét chữ 2 pixel; màu nền lấy từ vùng ngay sau chữ trên ảnh ẩn chữ, lấy **pixel kém tương phản nhất** (chữ trên cảnh 3D) ([Xbox XAG 102](https://devdocs.xbox.com/build/game-principles/accessibility/xag-deep-dives/xag-102-contrast.md)).
- **Mẫu:** mọi màn, cả chế độ thường và tương phản cao; cảnh đảo chụp ở 3 thời điểm trong chu kỳ ngày đêm (sáng nhất, hoàng hôn, tối nhất).
- **Đạt:** chữ thường ≥ 4,5:1; chữ ≥ 24 dp hoặc ≥ 19 dp đậm, icon và nút bị khóa ≥ 3:1; chế độ tương phản cao mọi phần tử ≥ 7:1.

---

## 3. Thời gian phản hồi

### M-06 · Phản hồi chạm từ đầu đến cuối (ngón tay → màn hình đổi)
- **Định nghĩa:** thời gian từ khi ngón tay chạm kính đến khung hình đầu tiên màn hình hiện trạng thái nhấn của nút.
- **Công cụ:** quay camera tốc độ cao ≥ 240 khung/giây (mỗi khung ≈ 4,2 ms), đếm khung giữa lúc ngón chạm kính và lúc nút đổi hình. Cách đo này giống phòng lab DXOMARK (robot chạm + camera 1.200 khung/giây, lặp 30 lần, lấy trung bình) ([DXOMARK](https://www.dxomark.com/the-importance-of-touch-to-display-response-time-in-gaming)).
- **Mẫu:** 30 lần chạm mỗi nút, 5 nút (4 nút chính + nút "Thu hoạch"), mỗi hạng máy.
- **Đạt:** trung vị ≤ 100 ms; p90 ≤ 133 ms ở máy hạng thấp (30 FPS), ≤ 100 ms ở máy hạng trung trở lên.
- **Ghi chú:** con số gồm cả độ trễ cảm ứng và màn hình của phần cứng, nên M-07 đo riêng phần của game.

### M-07 · Phần trễ do game (sự kiện chạm → khung hình hiện phản hồi)
- **Định nghĩa:** số khung hình từ khung đầu tiên nhận sự kiện chạm đến khung đầu tiên vẽ trạng thái nhấn.
- **Công cụ:** telemetry: ghi `Time.frameCount` lúc nhận input và lúc component nút đổi trạng thái hiển thị.
- **Đạt:** ≤ 1 khung với 100% lần chạm (phản hồi hình ảnh không chờ server, D21-Detail §5).

### M-08 · Thời gian thao tác ghi tới khi có kết quả
- **Định nghĩa:** thời gian từ lúc client gửi request có `request_id` tới lúc client nhận receipt, đo bằng đồng hồ đơn điệu của client (`Time.realtimeSinceStartupAsDouble`).
- **Công cụ:** telemetry ghi từng request (endpoint, kích thước, thời gian, loại mạng, kết quả).
- **Mẫu lab:** 100 lần mỗi endpoint ghi chính (thu hoạch, cho ăn, xếp bậc, ấp, nhận thư) trên từng hồ sơ mạng §6.2.
- **Đạt:** hồ sơ "4G tốt": p95 ≤ 500 ms. Hồ sơ "3G kém": p95 ≤ 1.500 ms và 100% lần chờ > 1 s có hiện tiến trình trên nút.
- **Sau phát hành:** p95 theo từng quốc gia và loại mạng, cửa sổ 7 ngày, tối thiểu 1.000 request mỗi nhóm mới đưa ra kết luận.

### M-09 · Trận PvE tới khi bắt đầu phát lại
- **Định nghĩa:** từ lúc bấm "Đánh" tới khung hình đầu tiên của phát lại.
- **Công cụ:** telemetry phía client; phía server ghi riêng thời gian CPU của `battle/resolve` (DIR.01).
- **Mẫu:** 50 trận mỗi hồ sơ mạng, gồm 10 trận dài nhất (180 giây thời gian trận, 5 đấu 5).
- **Đạt:** hồ sơ "4G tốt": p95 ≤ 1.500 ms; CPU server p95 ≤ 500 ms; nhật ký trận ≤ 64 KB.

---

## 4. Khung hình và khởi động

### M-10 · Thời gian khung hình
- **Định nghĩa:** thời gian giữa hai lần trình chiếu khung liên tiếp; lấy thêm thời gian CPU và GPU của từng khung.
- **Công cụ:** `FrameTimingManager` của Unity, dữ liệu có độ trễ 4 khung ([Unity](https://docs.unity.com/en-us/engine/6000.5/manual/analysis/graphics-performance-profiling/profile-rendering/frame-timing-manager/manager.md)). Ghi mọi khung vào bộ đệm, xuất file sau bài đo. Đối chiếu với Android Performance Tuner khi bật.
- **Quy trình:** chạy kịch bản camera chuẩn (§1.2) ba lần liên tiếp; **bỏ 60 giây đầu** (Android vitals cũng chỉ theo dõi khung hình sau khi game chạy được 1 phút ([Android vitals](https://developer.android.com/google/play/vitals/slow-session))).
- **Đạt (máy hạng thấp, 30 FPS):** p95 ≤ 33,3 ms; ≤ 5% khung > 34 ms; ≤ 1% khung > 50 ms; không khung nào > 200 ms ngoài lúc chuyển màn.
- **Đạt (hạng cao, 60 FPS):** p95 ≤ 16,7 ms; ≤ 5% khung > 17 ms.

### M-11 · Cấp phát bộ nhớ mỗi khung
- **Định nghĩa:** số byte managed cấp phát trong một khung.
- **Công cụ:** `ProfilerRecorder` đọc bộ đếm "GC Allocated In Frame" (bản development riêng cho bài này).
- **Đạt:** 0 byte ở ≥ 99% khung trong đoạn pan/zoom của kịch bản chuẩn; mở panel được phép cấp phát nhưng không gây khung > 50 ms.

### M-12 · Draw call, SetPass, tam giác
- **Công cụ:** `ProfilerRecorder` các bộ đếm "Draw Calls Count", "SetPass Calls Count", "Triangles Count"; Frame Debugger để tìm nguyên nhân.
- **Quy trình:** kịch bản camera chuẩn; lấy **giá trị lớn nhất** trên toàn kịch bản.
- **Đạt (máy hạng thấp):** draw call ≤ 150; tam giác ≤ 150.000; draw call riêng UI trên HUD đảo ≤ 30.

### M-13 · Khởi động lạnh tới khung hình đầu
- **Định nghĩa:** TTID theo Android: thời gian từ lúc khởi tạo tiến trình tới khung hình đầu tiên.
- **Công cụ:** `adb shell am force-stop <gói>` rồi `adb shell am start-activity -W -n <gói>/<activity>`, đọc `TotalTime` (ms); đối chiếu dòng `Displayed` trong logcat ([hướng dẫn đo](https://dev.to/devapro/how-to-measure-android-app-start-up-time-24ge), [Android](https://developer.android.com/topic/performance/launch-time)).
- **Mẫu:** 10 lần mỗi máy, cách nhau 30 giây.
- **Đạt:** trung vị ≤ 3.000 ms ở máy hạng thấp; không lần nào ≥ 5.000 ms (ngưỡng "quá chậm" của Android vitals ([Android vitals](https://developer.android.com/google/play/vitals/launch-time))).

### M-14 · Vào đảo tương tác được
- **Định nghĩa:** từ lúc tiến trình khởi tạo tới khung đầu tiên người chơi chạm được vào đảo (HUD hiện, dữ liệu bootstrap đã áp dụng, camera nhận input).
- **Công cụ:** telemetry ghi mốc `island_interactive` theo `Time.realtimeSinceStartupAsDouble`; đồng thời gọi `reportFullyDrawn()` của Android để có TTFD trên Play Console ([Android](https://developer.android.com/topic/performance/launch-time)).
- **Mẫu:** 10 lần mỗi máy, hồ sơ mạng "4G tốt"; tách "lần đầu sau đăng nhập" (đã xóa cache) và "lần sau".
- **Đạt (máy hạng thấp):** trung vị lần đầu ≤ 10 s; trung vị lần sau ≤ 6 s.

### M-15 · Khởi động ấm và nóng
- **Công cụ:** như M-13, nhưng không `force-stop` (ấm: thoát bằng back rồi mở lại; nóng: đưa ra nền rồi mở lại).
- **Đạt:** ấm trung vị < 2.000 ms; nóng trung vị < 1.500 ms (dưới ngưỡng Android vitals).

---

## 5. Bộ nhớ, nhiệt và pin

### M-16 · Bộ nhớ tối đa
- **Định nghĩa:** đỉnh của **RSS ẩn danh + swap** của tiến trình game; đây là chỉ số Android dùng cho bộ nhớ game ([Android](https://developer.android.com/games/optimize/memory-monitoring)).
- **Công cụ:** Perfetto với `memory:Memory`, truy vấn đỉnh `mem.rss.anon` và `mem.swap`; đối chiếu `adb shell dumpsys meminfo <gói>`. Trong game, ước lượng bằng `Profiler.GetTotalReservedMemoryLong() + Profiler.GetMonoHeapSizeLong()` để ghi telemetry.
- **Quy trình:** kịch bản camera chuẩn, rồi mở lần lượt mọi màn toàn màn hình, rồi 10 trận PvE.
- **Đạt (máy hạng thấp):** đỉnh ≤ 700 MB; sau khi đóng một màn toàn màn hình, bộ nhớ quay lại trong vòng 10% so với trước khi mở; 0 lần bị hệ thống kết thúc vì thiếu bộ nhớ (`REASON_LOW_MEMORY` trong `ApplicationExitInfo`) trong toàn bộ bài đo.

### M-17 · Nhiệt
- **Định nghĩa:** `getThermalHeadroom(0)`: 0 là không hạ xung, 1,0 là hạ xung nặng (SEVERE) ([Android Thermal API](https://developer.android.com/games/optimize/adpf/thermal)).
- **Công cụ:** game gọi API này **mỗi 10 giây** (gọi dày hơn API trả NaN) và ghi telemetry; ghi thêm `getCurrentThermalStatus()`.
- **Quy trình:** phiên 30 phút: 10 phút pan/zoom đảo nặng nhất, 10 phút PvE liên tục, 10 phút các màn quản lý.
- **Đạt:** không có lần đọc ≥ 1,0 hoặc trạng thái ≥ SEVERE; p95 headroom ≤ 0,85; ở phút 25–30, khung hình vẫn đạt M-10. Máy trả NaN thì ghi "không hỗ trợ" và chỉ chấm M-10 ở phút 25–30.
- **Ứng xử trong game:** headroom > 0,85 → hạ hiệu ứng phụ; > 0,95 → hạ độ phân giải render và tần số animation rồng xa.

### M-18 · Pin
- **Định nghĩa:** phần trăm pin giảm trong phiên 30 phút của M-17.
- **Công cụ:** đọc `BatteryManager.BATTERY_PROPERTY_CAPACITY` đầu và cuối phiên. Trên máy Pixel 6 trở lên dùng thêm Power Profiler của Android Studio để xem năng lượng theo từng khối (CPU, GPU, màn hình, Wi-Fi); lưu ý số liệu là của **cả máy**, không riêng game ([Android](https://developer.android.com/studio/profile/power-profiler)).
- **Mẫu:** 3 phiên mỗi máy, lấy trung vị.
- **Đạt (máy hạng thấp):** trung vị ≤ 10% mỗi 30 phút.

---

## 6. Mạng

### M-19 · Dung lượng dữ liệu
- **Định nghĩa:** số byte sau nén của phản hồi mỗi endpoint.
- **Công cụ:** log server theo endpoint; p95 trên 7 ngày.
- **Đạt:** bootstrap ≤ 200 KB; delta ≤ 10 KB; nhật ký trận ≤ 64 KB; mỗi thao tác người chơi gửi đúng 1 request (đếm trong test tự động M-21).

### M-20 · Mất mạng và kết nối lại
- **Quy trình:** đang ở đảo, tắt Wi-Fi bằng `adb shell svc wifi disable`, chờ 60 giây, bật lại bằng `adb shell svc wifi enable` ([các cách giả lập mạng](https://www.forasoft.com/blog/article/stimulate-slow-internet-connection-android)).
- **Đạt:** banner mất mạng hiện ≤ 2 s sau khi tắt; các lần thử lại cách nhau 1, 2, 4, 8, 16, 30, 30… giây (±10%); sau khi bật lại, đồng bộ xong ≤ 5 s; không mất thao tác, không thao tác bị gửi hai lần.

### 6.2 Hồ sơ mạng trong lab
Định hình bằng `tc netem` trên máy Linux làm điểm phát Wi-Fi (công cụ duy nhất trong các cách phổ biến giả lập đủ trễ, dao động và mất gói) ([nguồn](https://www.forasoft.com/blog/article/stimulate-slow-internet-connection-android)):

| Hồ sơ | Cấu hình netem |
|---|---|
| 4G tốt | `delay 50ms 10ms rate 25mbit` |
| 3G kém | băng thông 780 kbit, `delay 300ms 100ms loss 2%` |
| Rất kém (chỉ để kiểm tra không lỗi) | băng thông 250 kbit, `delay 800ms 200ms loss 5%` |

---

## 7. Số chạm và luồng

### M-21 · Số chạm thao tác lõi (D21-Detail §6)
- **Định nghĩa:** số lần chạm tối thiểu để hoàn thành thao tác, bắt đầu từ màn đảo không có panel mở.
- **Công cụ:** test UI tự động mô phỏng chạm theo đường đi ngắn nhất cho từng thao tác; đếm chạm và đếm request gửi đi.
- **Đạt:** đúng hoặc ít hơn bảng D21-Detail §6; mỗi thao tác đúng 1 request ghi.

### M-22 · Chạm đôi không gửi trùng
- **Quy trình:** test tự động chạm 2 lần cách nhau 30 ms vào mọi nút ghi; lặp với mạng "3G kém".
- **Đạt:** server ghi đúng 1 kết quả cho mỗi cặp chạm (đối chiếu `command_receipts` và sổ cái).

---

## 8. Chỉ số sau phát hành

| Mã | Chỉ số | Nguồn dữ liệu | Định nghĩa | Đạt |
|---|---|---|---|---|
| M-30 | Crash người dùng nhận thấy | Play Console vitals | Theo định nghĩa của Google, cửa sổ 28 ngày | ≤ 0,5% tổng; mọi dòng máy < 8% ([vitals](https://developer.android.com/games/optimize/vitals)) |
| M-31 | ANR người dùng nhận thấy | Play Console vitals | Như trên | ≤ 0,2% tổng; mọi dòng máy < 8% |
| M-32 | Phiên chậm | Play Console vitals | Phiên có > 25% khung chậm hơn 50 ms (và chỉ số 34 ms) | ≤ 5% phiên ở chỉ số 34 ms |
| M-33 | Khởi động quá chậm | Play Console vitals | Tỷ lệ khởi động lạnh ≥ 5 s, ấm ≥ 2 s, nóng ≥ 1,5 s | < 1% mỗi loại |
| M-34 | Hoàn thành "Hành trình đầu tiên" | Telemetry phễu | Người hoàn thành bước 10 trong 24 giờ đầu / người bắt đầu bước 1 | ≥ 60% (D02-Detail) |
| M-35 | Thời gian tới thao tác có ích đầu tiên | Telemetry | Từ `island_interactive` tới receipt ghi đầu tiên của phiên; trung vị | ≤ 10 s |
| M-36 | Độ dài phiên | Telemetry | Từ `island_interactive` tới lúc ra nền > 60 s; trung vị | 5–10 phút (DIR.03) |
| M-37 | Số chạm mỗi phiên | Telemetry | Số input chạm trong phiên; trung vị | ≤ 60, không có màn nào chiếm > 40% số chạm mà không có thao tác ghi |
| M-38 | Chạm vào nút bị khóa | Telemetry | Số lần chạm nút khóa / tổng chạm | < 3%; nút nào > 10% thì xem lại lý do hiển thị |

Cỡ mẫu tối thiểu để kết luận: 1.000 phiên cho M-34 đến M-38; với chỉ số vitals, dùng đúng số Play Console hiển thị sau khi đủ dữ liệu.

---

## 9. Lớp telemetry đo (phải có trước khi đo)

| Sự kiện | Trường bắt buộc |
|---|---|
| `perf_frame_batch` | Mỗi 10 giây: số khung, p50/p95/p99 thời gian khung, số khung > 34 ms và > 50 ms, hạng máy, chất lượng, nhiệt (headroom gần nhất) |
| `startup` | Mốc process start, khung đầu, `island_interactive`; lần đầu hay lần sau |
| `request` | Endpoint, `request_id`, byte gửi/nhận, thời gian, loại mạng, kết quả, số lần thử lại |
| `tap` | Màn, phần tử, bị khóa hay không (gom theo phiên, không gửi từng chạm) |
| `memory_sample` | Mỗi 30 giây: ước lượng bộ nhớ Unity; khi kết thúc phiên: đỉnh |
| `thermal` | Mỗi 10 giây: headroom, status |

Telemetry gửi theo lô (tối đa 1 lần mỗi 60 giây hoặc khi ra nền), không dùng cho gameplay, không chứa dữ liệu cá nhân ngoài UID ẩn danh.

---

## 10. Ma trận thiết bị và lịch đo

- **Ma trận tối thiểu:** 3 máy hạng thấp, 2 hạng trung, 1 hạng cao, 1 tablet; phủ tỷ lệ 16:9, 20:9, 21:9; có ít nhất 1 máy chỉ hỗ trợ OpenGL ES và 1 máy có tai thỏ hoặc đục lỗ. Chọn dòng máy cụ thể theo thị phần thị trường phát hành đầu; ghi model, chip, RAM, phiên bản Android vào báo cáo.
- **Khi nào đo:** M-01 đến M-05, M-07, M-11, M-21, M-22 chạy tự động mỗi lần merge thay đổi UI. M-10 đến M-20 chạy mỗi mốc P0/P1 và trước mỗi đợt phát hành. M-06 chạy khi đổi hệ thống input hoặc trước phát hành. M-30 đến M-38 theo dõi hằng tuần sau phát hành.
- **Báo cáo:** mỗi lần đo một bảng: mã đo, máy, số lần, trung vị, p90/p95, đạt hay không, commit và config_version.
