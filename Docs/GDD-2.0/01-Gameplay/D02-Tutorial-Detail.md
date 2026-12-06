# D02 — Tân thủ: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D02-Tutorial.md](D02-Tutorial.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D02.01–18 và cải tiến "Hành trình đầu tiên" thành kịch bản từng bước, số liệu, sổ tài nguyên, cờ máy chủ và kiểm thử. Số liệu kinh tế dùng [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md). Mọi con số là **baseline thử nghiệm** theo D24, cân chỉnh bằng mô phỏng và playtest.

---

## 1. Mục tiêu và chỉ số đo

| Mục tiêu | Chỉ tiêu đề xuất | Căn cứ |
|---|---|---|
| Vào trải nghiệm chính nhanh | Từ lúc mở app đến khi trứng nở: **≤ 90 giây** | Google Play khuyến nghị giữ 10 phút đầu cuốn hút (báo cáo nghiên cứu §1) |
| Hoàn thành phần bắt buộc | Phần bắt buộc dài **4–6 phút**; ≥ 90% người bắt đầu thì hoàn thành | |
| Giờ đầu có hướng | "Hành trình đầu tiên" 10 bước, **35–50 phút**; ≥ 60% người chơi hoàn thành trong ngày đầu | IMP §8 |
| Quay lại ngày 2 | D1 ≥ 30% (top 25% thể loại khoảng 27%) | GameAnalytics 2025 |
| Không kẹt | 0 bước cần chờ quá 5 phút mà không có việc khác để làm | IMP §8 |

---

## 2. Trạng thái đảo lúc bắt đầu

| Hạng mục | Giá trị |
|---|---|
| Kích thước đảo | 32 × 32 ô (thời đại I) |
| Công trình có sẵn | Nhà chính cấp 1 (5 × 5), tổ rồng cấp 1 (3 × 3) |
| Chướng ngại | 14 vật thể chiếm 23 ô: 6 cây đổ, 5 bụi rậm, 3 đá lớn ([D03 chi tiết §2](D03-Island-Detail.md)). Cây đổ: 50 vàng, 30 giây, nhận 100 gỗ |
| Tài nguyên ban đầu | Vàng 1.500; thức ăn 500; gỗ 1.000; đá 600; tinh thể 0; kim cương 50 |
| Ngưỡng bảo vệ | 1.000 mỗi loại cơ bản từ nhà chính cấp 1, chưa có kho (D24) |
| Thợ xây | 2 |
| Trần rồng | 4 |

Vàng và gỗ ban đầu hơi vượt ngưỡng bảo vệ, nhưng tài khoản mới có khiên tân thủ 72 giờ kể từ khi mở PvP (D14.18) nên chưa thể bị cướp.

---

## 3. Phần bắt buộc — từng bước (D02.01–17)

| # | Bước | Thời lượng | Người chơi làm | Phản hồi | Cờ máy chủ |
|---|---|---|---|---|---|
| 0 | Hồ sơ khu vực | 0–60 giây | `vn`: xác thực số điện thoại; dưới 16 tuổi thì phụ huynh xác nhận (D01 chi tiết §3) | | `region_ok` |
| 1 | Cập đảo | 15 giây | Xem cảnh thuyền cập bến; có nút bỏ qua sau 3 giây | Camera lướt qua đảo | `intro_seen` |
| 2 | Chọn mẫu, đặt tên | 20 giây | Chọn nam hoặc nữ, gõ tên hoặc bấm "Tên ngẫu nhiên" | | `leader_created` |
| 3 | Tìm trứng | 20 giây | Chạm vào ánh sáng phát ra từ bụi cây. Chỉ có gợi ý trực quan, không có chữ (D02.02) | Trứng cổ hiện ra | `egg_found` |
| 4 | Mang về tổ | 10 giây | Kéo trứng vào tổ, hoặc chạm vào tổ | | `egg_placed` |
| 5 | Ấp | **7 giây** (D02.05) | Xem tiến độ | Vòng tiến độ, trứng rung ở giây 5 | `egg_hatched` (tạo đúng 1 Rồng Mộc) |
| 6 | Rồng Mộc nở | 10 giây | | Rồng nói câu đầu tiên | `dragon_1_id` |
| 7 | Xây nông trại | 20 giây | Chạm vào ô sáng cố định cạnh nhà chính, xác nhận | Thủ lĩnh và Rồng Mộc cùng xây, **miễn phí, xong ngay** (D02.09–11) | `farm_1_built` |
| 8 | Thu hoạch đầu | 10 giây | Chạm vào bong bóng thức ăn | Nông trại tân thủ có sẵn 200 thức ăn trong đệm; số thức ăn trên HUD tăng | `first_harvest` |
| 9 | Cho ăn | 15 giây | Kéo thức ăn vào Rồng Mộc. Tốn 50 thức ăn | Rồng lên **cấp 2** ngay, ngoại lệ tân thủ một lần (D20.09); tuổi sinh học không đổi (D02.16) | `first_feed` |
| 10 | Tự do | | Thẻ "Hành trình đầu tiên" hiện ở góc trái dưới | | `tutorial_done` |

**Tổng thời lượng** khoảng 2,5 phút nếu bỏ qua cảnh mở đầu và 4 phút nếu xem hết.

### 3.1 Lời thoại mẫu của Rồng Mộc (mỗi câu tối đa 60 ký tự, chạm để qua)
| Bước | Câu |
|---|---|
| 6 | "Chào! Tớ ngủ lâu quá… Đảo này giờ là nhà của chúng ta!" |
| 7 | "Xây nông trại ở đây nhé, tớ phụ một tay!" |
| 8 | "Có thức ăn rồi! Nông trại sẽ tự làm thêm khi cậu đi vắng." |
| 9 | "Ngon quá! Tớ thấy khỏe hơn hẳn!" |
| 10 | "Đảo còn rộng lắm. Đi khám phá thôi!" |

---

## 4. Hành trình đầu tiên — 10 bước với số liệu

Mỗi bước chỉ hiện **một mục tiêu**. Bấm thẻ thì camera di tới đối tượng (IMP §8). Thưởng của mỗi bước đủ để làm bước kế tiếp.

| # | Mục tiêu | Chi phí | Thời gian | Thưởng | Thời điểm dự kiến (phút từ đầu game) |
|---|---|---|---|---|---:|
| 1 | Thu hoạch nông trại lần 2 | | Chờ 5 phút (15 thức ăn) | 200 vàng | 9 |
| 2 | Lát 5 ô đường và dọn 1 cây đổ | 5 × 10 + 50 vàng | 30 giây | 100 gỗ, 150 vàng (thêm 100 gỗ từ cây đổ) | 11 |
| 3 | Xây xưởng gỗ | 150 vàng | 2 phút, dưới ngưỡng miễn phí 5 phút nên xong ngay | 200 đá | 12 |
| 4 | Xây mỏ đá | 180 vàng, 50 gỗ | 2 phút, xong ngay | 300 vàng | 13 |
| 5 | Gán Rồng Mộc hỗ trợ một dự án xây | | | Trứng thứ hai (loài phổ thông, ngẫu nhiên trong 3 loài thời đại I) | 14 |
| 6 | Bắt đầu ấp trứng thứ hai | | 30 phút, chạy song song (D24.26; chỉ trứng đầu có ngoại lệ 7 giây) | 300 thức ăn | 15 |
| 7 | Nâng nhà chính lên cấp 2 | 400 vàng, 320 gỗ | 5 phút, xong ngay | 300 vàng, 200 gỗ | 17 |
| 8 | Xây kho cơ bản | 200 gỗ, 150 đá | 3 phút, xong ngay | 20 kim cương | 19 |
| 9 | Nâng nhà chính lên cấp 3 | 528 vàng, 422 gỗ, 317 đá | 10 phút (5 phút cuối miễn phí) | 400 vàng, 300 gỗ | 25 |
| 10 | Xây Học viện (mở ở nhà chính 3, D12.49) và nghiên cứu "Canh tác" cấp 1 (miễn phí, xong ngay; D12.30) | 400 vàng, 300 gỗ, 200 đá | 5 phút, xong ngay | **Thợ xây thứ 3** | 30–40 |

Giá và thời gian theo [bảng số liệu gốc §2, §4](../Appendix/NUMBERS_BASELINE.md). So với danh sách 10 bước ở IMP §8: gộp "lát đường" và "dọn chướng ngại" thành bước 2, thêm bước 10 Học viện để khớp D12.30 và D12.49. Tổng vẫn 10 bước.

Bước 5 làm trong lúc bước 4 đang xây. Giữa các bước, người chơi có thể tự dọn thêm chướng ngại, trang trí, thu hoạch. Trứng thứ hai nở khoảng phút 45, sau khi chuỗi kết thúc, làm lý do để người chơi quay lại.

### 4.1 Sổ tài nguyên (kiểm tra không kẹt, chưa tính sản xuất)
| Sau bước | Vàng | Gỗ | Đá | Ghi chú |
|---|---:|---:|---:|---|
| Bắt đầu | 1.500 | 1.000 | 600 | |
| 2 | 1.750 | 1.200 | 600 | +200, −50, −50, +150 vàng; +100 +100 gỗ |
| 4 | 1.720 | 1.150 | 800 | −150 −180 +300 vàng; −50 gỗ; +200 đá |
| 7 | 1.620 | 1.030 | 800 | −400 +300 vàng; −320 +200 gỗ |
| 8 | 1.620 | 830 | 650 | −200 gỗ; −150 đá |
| 9 | 1.492 | 708 | 333 | −528 +400 vàng; −422 +300 gỗ; −317 đá |
| 10 | 1.092 | 408 | 133 | −400 vàng; −300 gỗ; −200 đá |

Không bước nào bị âm, kể cả khi người chơi không thu hoạch gì. Sản xuất trong 30 phút (khoảng 60 vàng, 50 gỗ, 40 đá) là phần dư. Nếu người chơi tự tiêu tài nguyên vào việc khác và thiếu, thẻ hiện "Còn thiếu 120 gỗ" kèm gợi ý dọn cây đổ (mỗi cây 100 gỗ), không bán kim cương.

### 4.2 Khi người chơi ẩn chuỗi
Tiến độ vẫn được ghi ngầm. Nhà chính lên cấp 4 thì tự mở thợ 3 (IMP §1), kèm toast nhỏ.

---

## 5. Cờ máy chủ và phục hồi

| Cờ | Ghi khi | Tính idempotent |
|---|---|---|
| `egg_hatched` | Rồng Mộc được tạo | Có `dragon_1_id` thì không tạo nữa |
| `farm_1_built` | Nông trại tân thủ xuất hiện | Không trừ tài nguyên; không tạo nông trại thứ hai |
| `first_feed` | Rồng lên cấp 2 | Chỉ tăng cấp một lần |
| `journey_step_n` | Hoàn thành bước n | Thưởng nhận một lần theo `request_id` |
| `tutorial_done` | Kết thúc phần bắt buộc | Không quay lại phần bắt buộc |

| Mất kết nối ở bước | Khi quay lại |
|---|---|
| 1–4 | Bắt đầu lại từ bước còn thiếu; không mất tài khoản khách |
| 5 (đang ấp) | Nếu đủ 7 giây tính theo giờ máy chủ thì trứng đã nở |
| 7–9 | Đọc cờ; nông trại đã có thì chỉ hiện bước kế |
| Hành trình | Thẻ hiện đúng bước kế tiếp; bước đã tự làm thì trao thưởng ngay |

---

## 6. Liên kết hệ khác
| Hệ | Dùng trong tân thủ | Số liệu |
|---|---|---|
| D03 Đảo | Ô xây cố định của nông trại; sau tân thủ di chuyển được | Ô (14, 18) cạnh nhà chính (đề xuất) |
| D04 Công trình | Từ bước 4: luật xây bình thường | Bảng số liệu gốc §4 |
| D05–D06 | Rồng Mộc cấp 1 → 2 bằng 50 thức ăn | D06 chi tiết |
| D11 Kinh tế | Nông trại cấp 1: 300 thức ăn/giờ, đệm 8 giờ = 2.400 | Bảng số liệu gốc §3 |
| D12 | Học viện xây ở bước 10; nghiên cứu đầu tiên miễn phí, xong ngay (D12.30) | Học viện: 400 vàng, 300 gỗ, 200 đá, 5 phút, mở ở nhà chính 3 (D12.49) |
| D14 | Khiên tân thủ | 72 giờ kể từ mở PvP (D14.18) |

## 7. Kiểm thử chấp nhận
- Trứng nở sau đúng 7 giây (±0,5 giây theo đồng hồ máy chủ); tạo đúng 1 Rồng Mộc.
- Nông trại tân thủ không trừ tài nguyên, xong ngay, có 200 thức ăn sẵn.
- Lần cho ăn đầu tốn 50 thức ăn, tăng 1 cấp, tuổi không đổi.
- Từ mở app đến lúc trứng nở ≤ 90 giây khi bỏ qua cảnh mở đầu.
- Sổ tài nguyên §4.1 không âm với 3 kịch bản: làm đúng thứ tự, bỏ qua thu hoạch, làm bước 9 trước bước 8.
- Bước 10: nghiên cứu "Canh tác" cấp 1 không trừ tài nguyên, xong ngay.
- Ẩn chuỗi rồi lên nhà chính 4 thì có 3 thợ; đã có thợ 3 thì không cộng thêm.
- Ngắt mạng ở từng bước 1–10 rồi vào lại: không mất, không nhân đôi thưởng.

## DRAGON_DISCLOSURE_V1 — hướng dẫn theo ngữ cảnh
TUT_007 chỉ giới thiệu cá thể, TUT_010 giải thích cấp ≠ tuổi; TUT_011 trả quyền điều khiển, không thêm bài học bắt buộc. Các mốc skill/element/rarity/potential/evolution sau đó là tip tùy chọn khi có ngữ cảnh. Giữ reward, timer, optional Journey và P2 defer. [Chi tiết](../06-UX-UI/DRAGON-DISCLOSURE-P1.md).
