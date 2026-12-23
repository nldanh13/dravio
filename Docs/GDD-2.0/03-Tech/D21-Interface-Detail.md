# D21 — Giao diện, trải nghiệm và hiệu suất: thông số chi tiết

**Tài liệu bổ trợ cho [D21-Interface.md](D21-Interface.md) | 2026-12-06.** Cụ thể hóa D21.01–50 và D24.45 thành con số đo được, theo [Định hướng 2026-12-06](../00-Product/DIR-2026-12-06-Direction.md) (phiên 5–10 phút, chiến đấu tính trọn một lần gọi, bản đầu P0 + P1 + PvE). Mỗi thông số ghi nguồn: **[Nền tảng]** là ngưỡng do Google/Apple/Unity/Microsoft công bố; **[Nghiên cứu]** là số từ nghiên cứu đã công bố; **[Đề xuất]** là số do tài liệu này chọn, phải đo lại trên máy thật trước khi khóa.

**Cách đo từng thông số (mã M-xx, công cụ, cỡ mẫu, ngưỡng đạt):** [D21-Interface-Measurement.md](D21-Interface-Measurement.md).

> **Đọc nhanh**
> - Nút chạm tối thiểu 48 dp, cách nhau 8 dp; nút chính 64 dp, đặt gần hai góc dưới.
> - Chữ thân tối thiểu 16 sp, cho phóng tới 200%; tương phản chữ ≥ 4,5:1.
> - Chạm phải có phản hồi hình ảnh trong 100 ms; thao tác chờ server quá 1 giây thì hiện tiến trình.
> - Máy yếu: 30 FPS, không quá 5% khung hình chậm hơn 34 ms; RAM ≤ 700 MB; khởi động lạnh tới khung hình đầu ≤ 3 giây.
> - Crash dưới 1,09% và ANR dưới 0,47% người dùng là **ngưỡng phạt của Google Play**; mục tiêu của Wings to Light chặt hơn: 0,5% và 0,2%.

---

## 1. Màn hình và bố cục (D21.01, D21.04)

| Thông số | Giá trị | Nguồn |
|---|---|---|
| Hướng màn hình | Chỉ landscape | D21.01 |
| Độ phân giải tham chiếu | 1920 × 1080, Canvas Scaler "Scale With Screen Size", match = 1 (theo chiều cao) | [Đề xuất] |
| Tỷ lệ màn hỗ trợ | 16:9, 18:9, 19,5:9, 20:9, 21:9; tablet 16:10 và 4:3 không vỡ bố cục | D21.47, [Đề xuất] |
| Safe area | Mọi HUD nằm trong `Screen.safeArea`; nền và cảnh 3D được tràn ra ngoài | D21.04 |
| Lề HUD | 16 dp tính từ mép safe area | [Đề xuất] |

### 1.1 Bản đồ HUD trên đảo
Màn hình chia theo **vùng ngón cái**. Nghiên cứu trên game landscape cầm hai tay cho thấy vùng thoải mái nhất cho ngón cái cách góc dưới khoảng 14–41 mm ([Nghiên cứu: arXiv 2110.08753](https://arxiv.org/pdf/2110.08753)). Nút dùng thường xuyên đặt ở đó; thông tin chỉ để đọc đặt ở mép trên.

| Vùng | Nội dung | Lý do |
|---|---|---|
| Trên trái | Avatar thủ lĩnh, cấp (D21.03) | Ít chạm |
| Trên giữa–phải | Sáu số dư tài nguyên (D21.02), chạm xem số chính xác (D21.42) | Chỉ đọc |
| Dưới trái | Thanh thợ xây và hàng chờ (D21.25) | Ngón cái trái, chạm thường xuyên |
| Dưới phải | 4 nút chính: **Việc cần làm**, Rồng, PvE, Xây | Ngón cái phải, chạm nhiều nhất |
| Mép phải giữa | Menu phụ: nhiệm vụ, hộp thư, cài đặt (D21.31) | Ít chạm |
| Giữa màn | Trống cho cảnh đảo; panel ngữ cảnh mở từ dưới lên, cao tối đa 45% màn | Không che cảnh |

**Nút "Việc cần làm" (mới, phục vụ DIR.03):** gom mọi việc có thể làm ngay (thu hoạch, rồng đói, hàng chờ trống, trứng nở, PvE còn lượt thưởng). Chạm một dòng thì camera tới đối tượng và mở đúng panel. Mục tiêu: một phiên 5–10 phút đi hết danh sách mà không phải tìm.

---

## 2. Vùng chạm (D21.40)

| Thông số | Giá trị | Nguồn |
|---|---|---|
| Kích thước tối thiểu mọi phần tử chạm được | 48 × 48 dp (khoảng 7,6 mm) | [Nền tảng: Google](https://support.google.com/accessibility/android/answer/7101858?hl=en) |
| Khoảng cách giữa hai vùng chạm | ≥ 8 dp | [Nền tảng: Google](https://support.google.com/accessibility/android/answer/7101858?hl=en) |
| Nút hành động chính (4 nút dưới phải, nút "Đánh", "Xây", "Thu hoạch") | 64 × 64 dp (khoảng 10 mm) | [Nghiên cứu](https://arxiv.org/pdf/2110.08753): đạt 90% chính xác cần nút ≥ 8–9 mm |
| Vùng chạm lớn hơn hình hiển thị | Được phép (icon 32 dp, vùng chạm 48 dp) | [Đề xuất] |
| Chạm vào rồng/công trình trên đảo | Collider chọn tối thiểu tương đương 48 dp ở mức zoom xa nhất; khi chồng nhau, chọn đối tượng gần camera, chạm lại để đổi | [Đề xuất] |
| Thao tác giữ | Chỉ cho thao tác phụ, luôn có nút thay thế | [Đề xuất] |

Cách đo: tính dp từ `Screen.dpi` (1 dp = dpi/160 px). Chạy kiểm tra tự động trên máy có màn nhỏ nhất trong ma trận thiết bị (§9): mọi nút phải ≥ 48 dp.

---

## 3. Chữ và tiếng Việt (D21.41)

| Thông số | Giá trị | Nguồn |
|---|---|---|
| Chữ thân (mô tả, danh sách) | ≥ 16 sp | [Đề xuất] |
| Số trên HUD, nhãn nút | ≥ 18 sp, đậm vừa | [Đề xuất] |
| Tiêu đề panel | 22–28 sp | [Đề xuất] |
| Chữ nhỏ nhất được phép (chú thích, đơn vị) | 12 sp, không dùng cho thông tin quyết định | [Đề xuất] |
| Phóng chữ trong cài đặt | 100% / 125% / 150% / 200%, không mất nội dung | [Nền tảng: Xbox XAG 101](https://devdocs.xbox.com/build/game-principles/accessibility/xag-deep-dives/xag-101-text-display.md) |
| Giãn dòng đoạn văn | ≥ 1,5 lần cỡ chữ (dấu tiếng Việt chồng hai tầng cần chỗ) | [Nền tảng: XAG 101] |
| Độ dài dòng | ≤ 80 ký tự | [Nền tảng: XAG 101] |
| Kiểu chữ | Viết hoa đầu câu, căn trái; không viết hoa toàn bộ trừ nhãn 1–2 từ | [Nền tảng: XAG 101] |
| Font | Sans-serif hỗ trợ đầy đủ tiếng Việt (bảng Latin Extended Additional); TextMeshPro atlas tĩnh gồm đủ ký tự Việt, một font dự phòng duy nhất | D21.46, [Đề xuất] |
| Chỗ cho bản dịch | Mọi ô chữ chịu được chữ dài hơn 30% bản tiếng Việt; không auto-size mỗi frame | [Nền tảng: Unity](https://blog.unity.com/fr/games/mobile-ui-design-best-practices-part-2) |

Kiểm thử chữ: chuỗi giả dài nhất ("Đường hầm Băng Giá Phương Bắc cấp 25") ở 200% không tràn khung; dấu "ỗ, ặ, ữ" không bị cắt đầu.

---

## 4. Màu và tương phản (D21.29, D21.43)

| Thông số | Giá trị | Nguồn |
|---|---|---|
| Chữ và icon cỡ thường | Tương phản ≥ 4,5:1 với nền | [Nền tảng: Xbox XAG 102](https://devdocs.xbox.com/build/game-principles/accessibility/xag-deep-dives/xag-102-contrast.md) |
| Chữ lớn, phần tử lớn, nút bị khóa | ≥ 3:1 | [Nền tảng: XAG 102] |
| Chế độ tương phản cao (cài đặt) | ≥ 7:1 cho mọi phần tử UI | [Nền tảng: XAG 102] |
| Chữ trên nền không đồng nhất (cảnh 3D) | Đo với vùng nền kém tương phản nhất; dùng bảng nền mờ 60–80% | [Nền tảng: XAG 102] |
| Không dùng màu làm tín hiệu duy nhất | Mọi trạng thái có thêm hình hoặc chữ: nguyên tố có icon riêng; đỏ/xanh khi đặt công trình kèm chữ lý do (D21.08) | D21.29 |

---

## 5. Thời gian phản hồi (D21.35)

Ba ngưỡng của Nielsen: **0,1 giây** cảm giác tức thời, **1 giây** không đứt mạch suy nghĩ, **10 giây** giới hạn giữ sự chú ý ([Nghiên cứu: Nielsen Norman Group](https://www.nngroup.com/articles/website-response-times/.)).

| Thông số | Giá trị | Nguồn |
|---|---|---|
| Phản hồi hình ảnh khi chạm (nút lún, đổi màu) | Từ ngón tay tới màn hình: trung vị ≤ 100 ms (M-06); phần của game ≤ 1 khung, không chờ server (M-07) | [Nghiên cứu: NN/g 0,1 s] |
| Mở panel ngữ cảnh | Bắt đầu animation ≤ 100 ms; animation 150–250 ms | [Đề xuất] |
| Chuyển màn toàn màn hình | ≤ 300 ms animation; dữ liệu đã cache hiện ngay | [Đề xuất] |
| Thao tác ghi thường (thu hoạch, cho ăn, xây) p95 tới receipt | ≤ 500 ms qua mạng 4G | [Đề xuất] |
| Thao tác chờ server > 1 giây | Hiện vòng tiến trình trên chính nút, giữ nút khóa (chống chạm đôi) | [Nghiên cứu: NN/g 1 s], D21.35 |
| Trận PvE `battle/resolve` p95 tới khi bắt đầu phát lại | ≤ 1,5 giây (server ≤ 500 ms CPU theo DIR.01) | [Đề xuất] |
| Hết thời gian chờ | 10 giây: hiện "Mạng chậm, thử lại"; retry cùng `request_id` | [Nghiên cứu: NN/g 10 s], D21.35 |
| Mất mạng | Banner trong ≤ 2 giây; thử lại sau 1, 2, 4, 8, 16, tối đa 30 giây | D21.36, [Đề xuất] |
| Đồng hồ đếm ngược | Cập nhật chữ 1 lần/giây từ giờ client đã hiệu chỉnh theo server; không gọi server | D21.45 |

---

## 6. Số chạm cho thao tác lõi (D21.48)

Đếm từ màn đảo, không có panel nào đang mở.

| Thao tác | Tối đa số chạm | Đường đi |
|---|---:|---|
| Thu hoạch tất cả | 1 | Nút thu hoạch trên đối tượng hoặc dòng trong "Việc cần làm" |
| Cho ăn cả đàn | 2 | Việc cần làm → Cho ăn tất cả |
| Xếp bậc nâng công trình kế tiếp | 3 | Chạm công trình → Nâng → Xác nhận giá |
| Bắt đầu ấp trứng | 3 | Việc cần làm → trứng → Ấp |
| Đánh một màn PvE với đội lần trước | 3 | PvE → màn → Đánh |
| Bỏ qua phát lại trận | 1 | Nút "Bỏ qua" |
| Nhận thưởng hộp thư | 2 | Hộp thư → Nhận tất cả |
| Phiên điển hình 5–10 phút (thu hoạch, cho ăn, xếp 2 bậc, ấp, 2 trận PvE) | ≤ 20 | [Đề xuất] cho DIR.03 |

Thao tác không hoàn tác có hộp xác nhận một bước (D21.38); thao tác hoàn tác được không có (D21.39).

---

## 7. Hiệu năng client (D24.45)

### 7.1 Hạng thiết bị
| Hạng | Đặc điểm tham khảo | Mục tiêu khung hình | Chất lượng |
|---|---|---|---|
| Thấp | RAM 3 GB, GPU lớp Adreno 610 / Mali-G52, Android 10 | 30 FPS | Bóng tắt, LOD gần, độ phân giải render 75% |
| Trung | RAM 4–6 GB, GPU lớp Adreno 640 / Mali-G76 | 30 FPS (60 tùy chọn) | Bóng đơn giản |
| Cao | RAM ≥ 8 GB | 60 FPS | Đầy đủ |

Hạng được đặt tự động lần đầu chạy bằng benchmark 10 giây, người chơi đổi được (D21.43). Danh sách máy cụ thể chốt khi lập ma trận thiết bị (§9). [Đề xuất]

### 7.2 Khung hình
| Thông số | Giá trị | Nguồn |
|---|---|---|
| Google Play coi là phiên chậm | > 25% khung hình chậm hơn 50 ms (20 FPS); có thêm chỉ số 34 ms (30 FPS). Play sẽ hướng người dùng tránh game không đạt 20 FPS | [Nền tảng: Android vitals](https://developer.android.com/google/play/vitals/slow-session) |
| Mục tiêu Wings to Light máy thấp | p95 khung ≤ 33,3 ms; ≤ 5% khung > 34 ms; ≤ 1% khung > 50 ms | D24.45, [Đề xuất] |
| Ngân sách 33,3 ms máy thấp | Logic + mô phỏng sống 6 ms, animation 5 ms, render 12 ms, UI 4 ms, dự phòng 6 ms | [Đề xuất] |
| Cấp phát bộ nhớ mỗi khung lúc ổn định | 0 byte (không GC trong lúc pan/zoom) | [Đề xuất] |
| Tần số màn hình | Khớp với FPS mục tiêu bằng frame pacing (Swappy, `optimizedFramePacing` trong Unity); màn 90/120 Hz không chạy cao hơn mục tiêu | [Nền tảng: Android power](https://developer.android.com/games/optimize/power?hl=en) |
| UI toàn màn hình (hồ sơ rồng, Học viện, kho) | Tắt camera 3D phía sau, giới hạn 30 FPS | [Nền tảng: Unity UI tips](https://unity.com/how-to/unity-ui-optimization-tips) |
| Nhiệt | Đọc `getThermalHeadroom` mỗi 10 giây; > 0,85 hạ độ phân giải render một bậc rồi tắt hiệu ứng phụ; > 0,95 hạ thêm độ phân giải rồi mới giảm tần số animation rồng xa (thứ tự theo [AN09 AN-D09](../07-Animation/AN09-Research-Decisions.md)); có công tắc "Tự điều chỉnh hiệu năng" | [Nền tảng: Android ADPF](https://developer.android.com/games/engines/unity/unity-adpf) |
| Pin | Phiên 30 phút chuẩn trên máy thấp tiêu ≤ 10% pin, trung vị 3 lần (M-18) | D24 release gate, [Đề xuất] |
| Nhiệt sau 30 phút | `getThermalHeadroom` không lần nào ≥ 1,0, p95 ≤ 0,85; khung hình phút 25–30 vẫn đạt (M-17) | [Nền tảng: Android Thermal API](https://developer.android.com/games/optimize/adpf/thermal), [Đề xuất] |

### 7.3 Cảnh đảo và 40 rồng (D05.19, D05.20)
| Thông số | Máy thấp | Nguồn |
|---|---|---|
| Tam giác trên màn | ≤ 150.000 | [Đề xuất] |
| Draw call | ≤ 150 (SRP Batcher, GPU instancing cho cây/đá/đường) | [Đề xuất] |
| Rồng LOD0 / LOD1 / LOD2 | ≤ 6.000 / 2.000 / 500 tam giác; xương ≤ 40 / 20 / 10 | [Đề xuất] |
| Rồng animate đầy đủ tần số | ≤ 10 con gần camera; còn lại animate 15 Hz hoặc 10 Hz theo khoảng cách; ngoài khung nhìn dừng animation | [Đề xuất] |
| Mô phỏng hành vi sống | Cập nhật theo nhóm, mỗi rồng tối đa 5 lần/giây; không đọc server mỗi frame | D21.45, [Đề xuất] |

### 7.4 UI Unity (D21.44–46)
Theo [hướng dẫn tối ưu UI của Unity](https://unity.com/how-to/unity-ui-optimization-tips):
- **Tách canvas:** HUD tĩnh, HUD động (số dư, đồng hồ), panel, popup, toast. Một số thay đổi chỉ làm dựng lại canvas nhỏ của nó.
- **Tắt Raycast Target** trên mọi ảnh/chữ không chạm được; bỏ Graphic Raycaster ở canvas chỉ để hiển thị.
- **Không dùng Layout Group** cho phần tử thay đổi lúc chạy; dùng anchor và vị trí tính sẵn.
- **Danh sách dài** (rồng, kho đồ, catalog) dùng pool hàng hiển thị, chỉ tạo đủ hàng thấy trên màn + 2.
- **Ẩn canvas** bằng tắt component Canvas, không tắt GameObject.
- **Không gắn Animator lên UI**; dùng tween chạy khi cần.
- **Mục tiêu:** HUD đảo ≤ 30 draw call UI; mở panel không gây khung > 50 ms.

### 7.5 Bộ nhớ, tải và dung lượng
| Thông số | Giá trị | Nguồn |
|---|---|---|
| RAM tiến trình tối đa máy thấp | Đỉnh RSS ẩn danh + swap ≤ 700 MB (M-16) | D24.45, [Nền tảng: Android](https://developer.android.com/games/optimize/memory-monitoring) |
| Phân bổ gợi ý | Texture 250 MB, mesh 80 MB, animation 40 MB, âm thanh 30 MB, UI + font 60 MB, heap managed 120 MB, còn lại dự phòng | [Đề xuất] |
| Atlas UI | Theo màn, tối đa 2048 × 2048, nén ASTC; ảnh khung dùng 9-slice | [Nền tảng: Unity](https://blog.unity.com/fr/games/mobile-ui-design-best-practices-part-2) |
| Khởi động lạnh, Google coi là quá chậm | ≥ 5 giây tới khung hình đầu (ấm ≥ 2 giây, nóng ≥ 1,5 giây) | [Nền tảng: Android vitals](https://developer.android.com/google/play/vitals/launch-time) |
| Mục tiêu Wings to Light máy thấp | Khung hình đầu ≤ 3 giây; vào đảo tương tác được ≤ 10 giây lần đầu sau đăng nhập, ≤ 6 giây các lần sau | [Đề xuất] |
| Dung lượng APK/AAB tải đầu | ≤ 150 MB; tài sản thời đại sau tải theo nhu cầu | [Đề xuất] |
| Dữ liệu mạng | Bootstrap ≤ 200 KB nén; delta ≤ 10 KB; nhật ký trận ≤ 64 KB (DIR.01); mỗi thao tác người chơi ≤ 1 request | [Đề xuất] |

### 7.6 Ổn định
| Thông số | Ngưỡng phạt Google Play | Mục tiêu Wings to Light | Nguồn |
|---|---|---|---|
| Tỷ lệ crash người dùng nhận thấy | 1,09% (tổng), 8% (từng dòng máy) | ≤ 0,5% | [Nền tảng: Android vitals](https://developer.android.com/games/optimize/vitals) |
| Tỷ lệ ANR người dùng nhận thấy | 0,47% (tổng), 8% (từng dòng máy) | ≤ 0,2% | [Nền tảng: Android vitals] |

---

## 8. Trợ năng và cài đặt (D21.43)
- Phóng chữ 100–200% (§3), chế độ tương phản cao 7:1 (§4).
- **Giảm chuyển động:** tắt rung camera, chớp sáng, hiệu ứng nền; giữ tín hiệu trận (D21.29).
- **Rung:** bật/tắt; không dùng rung làm tín hiệu duy nhất.
- **Không có thao tác cần phản xạ nhanh:** nhờ DIR.01 (trận tính trọn, không lệnh trong trận), mọi nội dung chơi được không cần tốc độ tay. Giữ nguyên tắc này khi thêm tính năng.
- **Lời thoại tân thủ** luôn có chữ, chạm để qua, không tự chạy theo thời gian.
- Không chớp sáng quá 3 lần mỗi giây.

---

## 9. Đo lường và kiểm thử (D21.47, D24.47)

### 9.1 Ma trận thiết bị (tối thiểu)
3 máy hạng thấp, 2 hạng trung, 1 hạng cao, 1 tablet; phủ tỷ lệ 16:9, 20:9, 21:9 và màn có tai thỏ/đục lỗ. Ưu tiên dòng máy phổ biến ở thị trường phát hành đầu.

### 9.2 Kịch bản đo
| Kịch bản | Đạt khi |
|---|---|
| Pan/zoom đảo 2 phút với 40 rồng | Khung hình theo §7.2 |
| Mở/đóng 10 panel liên tiếp | Không khung > 50 ms; không tăng RAM sau khi đóng |
| Phiên 30 phút điển hình | Pin, nhiệt theo §7.2; không crash |
| Mạng 3G mô phỏng (RTT 300 ms, mất gói 2%) | Thời gian phản hồi theo §5; không thao tác trùng |
| Chữ 200% + chuỗi dài nhất | Không tràn, không mất dấu |
| Chạm nhanh 2 lần mọi nút ghi | Server nhận đúng 1 lần |

### 9.3 Chỉ số theo dõi sau phát hành
- Android vitals: crash, ANR, phiên chậm, khởi động (§7).
- UX: tỷ lệ hoàn thành "Hành trình đầu tiên" (≥ 60% trong ngày đầu, D02-Detail), số chạm mỗi phiên, thời gian từ vào đảo tới thao tác có ích đầu tiên (mục tiêu ≤ 10 giây), số lần gặp nút bị khóa.
- Theo dõi nút được chạm và nút bị bỏ qua, nhất là nút gắn chỉ số chính, để sửa bố cục ([Nền tảng: Unity](https://blog.unity.com/fr/games/mobile-ui-design-best-practices-part-2)).
- Công cụ: Unity Profiler và Frame Timing Manager, [Android Performance Tuner](https://developer.android.com/games/sdk/performance-tuner/unity?hl=hr), Play Console.

---

## 10. Truy vết
| Mục | Quyết định | Ghi chú |
|---|---|---|
| §1 | D21.01–05, DIR.03 | Thêm nút "Việc cần làm" |
| §2 | D21.40 | 48 dp + 8 dp; nút chính 64 dp |
| §3 | D21.41, D21.46 | Chữ, font Việt |
| §4 | D21.29, D21.43 | Tương phản, không chỉ dựa màu |
| §5 | D21.35, D21.36, D21.45 | Thời gian phản hồi |
| §6 | D21.48 | Số chạm |
| §7 | D21.44–46, D24.45, D05.19–20 | Hiệu năng |
| §8 | D21.43 | Trợ năng |
| §9 | D21.47, D24.47 | Kiểm thử |

Mọi số **[Đề xuất]** là baseline; chỉnh sau khi đo trên ma trận thiết bị. Ngưỡng **[Nền tảng]** có thể đổi theo thời gian: kiểm tra lại trang nguồn trước mỗi đợt phát hành.

## Tỷ lệ và cue nguyên tố FEASIBILITY_V1
[FEASIBILITY_V1](../00-Product/FEASIBILITY-V1.md): visual extent độc lập với kích thước sinh học; icon chủ đạo cạnh HP và vòng chân có shape/màu, cue không bị cosmetic che. Test 6 họ, 9 nguyên tố, đủ 10 rồng ở 5v5, zoom xa/đêm và mù màu. Không đổi camera/hitbox server/size gameplay; prototype trước chốt.
