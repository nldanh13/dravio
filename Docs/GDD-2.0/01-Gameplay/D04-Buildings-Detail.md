# D04 — Công trình và thợ xây: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D04-Buildings.md](D04-Buildings.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D04.01–50 và cải tiến D04.14 thành danh mục công trình, công thức tốc độ thợ, hỗ trợ của rồng, tăng tốc, ngưỡng miễn phí, hàng chờ, chuyên môn, dữ liệu và kiểm thử. Chi phí và thời gian nhà chính, công trình kinh tế lấy từ [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md). Mọi con số là **baseline thử nghiệm** theo D24, cân chỉnh bằng mô phỏng và playtest.

---

## 1. Danh mục công trình

| Công trình | Nhóm | Ô | Mở ở nhà chính | Số lượng | Cấp tối đa | Xây cấp 1 | Thời gian cấp 1 |
|---|---|---|---:|---:|---|---|---|
| Nhà chính | Quản lý | 5 × 5 | Có sẵn | 1 | 25 | | |
| Nhà thợ xây | Quản lý | 2 × 2 | Có sẵn | 1 | Không cấp (D04.16) | | |
| Tổ rồng | Rồng | 3 × 3 | Có sẵn | 1 | = nhà chính | | |
| Nông trại | Kinh tế | 3 × 3 | 1 (tân thủ) | 1; 2 từ nhà chính 10 | = nhà chính | Miễn phí lần đầu | Xong ngay |
| Xưởng gỗ | Kinh tế | 3 × 3 | 1 | 1 | = nhà chính | 150 vàng | 2 phút |
| Mỏ đá | Kinh tế | 3 × 3 | 1 | 1 | = nhà chính | 180 vàng, 50 gỗ | 2 phút |
| Mỏ vàng | Kinh tế | 3 × 3 | 1 | 1; 2 từ nhà chính 18 | = nhà chính | 100 gỗ, 100 đá | 2 phút |
| Kho cơ bản | Kinh tế | 3 × 3 | 1 | 1 | = nhà chính | 200 gỗ, 150 đá | 3 phút |
| Học viện | Nghiên cứu | 3 × 3 | 3 | 1 | = nhà chính | 400 vàng, 300 gỗ, 200 đá | 5 phút |
| Công trình tinh thể | Kinh tế | 3 × 3 | 10 | 1 | = nhà chính | 1.500 vàng, 1.500 đá | 5 phút |
| Kho tinh thể | Kinh tế | 2 × 2 | 10 | 1 | = nhà chính | 1.000 vàng, 1.000 đá | 5 phút |
| Tháp canh, hộ vệ, trạm hỗ trợ | Phòng thủ | | 5 / 10 + công nghệ III / 18 + công nghệ IV | 1–2 mỗi loại | = nhà chính | Theo D14, D24.39 | |
| Bến viễn chinh, khai thác | Khám phá | | | | | Theo D15 | |
| Chợ, liên minh | Xã hội | | | | | Theo D16, D17 | |

- Công trình thứ hai (nông trại #2, mỏ vàng #2) có giá xây bằng cấp 1 nhân hệ số thời đại (IMP §7): nông trại #2 = 4,5 × 200 = 900 vàng; mỏ vàng #2 = 17 × (100 gỗ, 100 đá) = 1.700 gỗ, 1.700 đá. Nâng #2 lên tới cấp của #1 được giảm 30%.
- Công trình tinh thể mở ở nhà chính 10 nhưng giá cấp 1 thấp, để người chơi nâng nhanh lên cấp 10 mà không cần tinh thể có sẵn (giá cấp 2+ thêm tinh thể 2%).
- Cấp tối đa của mọi công trình không vượt cấp nhà chính (D04.10).

### 1.1 Chi phí nâng cấp (D24.11)
**P1:** một cấp một bậc. Đọc `building_levels` và `hq_levels` qua resolver (release aliases); không tính lại giá từ bảng dưới.

#### DIR09 — bảng thử nghiệm mỗi bậc (không áp dụng P1)
**DIR.09:** từ cấp 2, mỗi cấp gồm **2 bậc**; bậc đầu cho nửa mức tăng của cấp, bậc sau hoàn tất cấp. Mỗi bậc: `giá = 0,55 × giá cấp 1 × 1,32^(L−1)`; `thời gian = max(thời gian cấp 1 × 1,25^(L−1), 8% thời gian nâng nhà chính ở cấp L)`. Bảng dưới là giá và thời gian **mỗi bậc**. Chỉnh tay ở mốc, không áp máy móc cho tân thủ. Tổ rồng cấp 1 có sẵn; giá gốc dùng để nâng: 150 vàng, 150 thức ăn, 2 phút (đề xuất). Công trình tinh thể và kho tinh thể thêm tinh thể bằng 2% giá vàng từ cấp 2.

| Cấp đích | Nông trại: vàng | Học viện: vàng / gỗ / đá | Tổ rồng: vàng / thức ăn | Công trình tinh thể: vàng / đá | Thời gian mỗi bậc (cấp 1 = 2 phút) | (cấp 1 = 5 phút) |
|---:|---:|---|---|---|---|---|
| 2 | 145 | 290 / 218 / 145 | 109 / 109 | 1.090 / 1.090 | 2 phút | 6 phút |
| 5 | 334 | 668 / 501 / 334 | 250 / 250 | 2.500 / 2.500 | 5 phút | 12 phút |
| 10 | 1.340 | 2.680 / 2.010 / 1.340 | 1.000 / 1.000 | 10.000 / 10.000 | 1 giờ 55 phút | 1 giờ 55 phút |
| 15 | 5.360 | 10.700 / 8.040 / 5.360 | 4.020 / 4.020 | 40.200 / 40.200 | 11 giờ 31 phút | 11 giờ 31 phút |
| 20 | 21.500 | 43.000 / 32.200 / 21.500 | 16.100 / 16.100 | 161.000 / 161.000 | 34 giờ 34 phút | 34 giờ 34 phút |
| 25 | 86.100 | 172.000 / 129.000 / 86.100 | 64.600 / 64.600 | 646.000 / 646.000 | 2 ngày 9 giờ | 2 ngày 9 giờ |

Nhà chính dùng bảng riêng (bảng gốc §2), thời gian 5 phút đến 30 ngày, tổng khoảng 180 ngày (D24.12, DIR.05). Thời gian mỗi bậc gắn 8% thời gian nâng nhà chính, nên với 8 công trình × 2 bậc, hai thợ còn lại bận khoảng 70–80% mỗi cửa sổ nhà chính (bảng gốc §9); không còn cảnh thợ rảnh hàng tuần.

---

## 2. Thợ xây (D04.12–19)

### 2.1 Mở thợ
| Thợ | Cách mở | Ghi chú |
|---:|---|---|
| 1–2 | Có sẵn | |
| 3 | Hoàn thành Hành trình đầu tiên, hoặc nhà chính 4 | IMP §1 |
| 4 | 250 kim cương | |
| 5 | 750 kim cương | Sau thợ 4 |

### 2.2 Nhiều thợ cùng một dự án (D04.17–18)
Hiệu suất biên mỗi thợ thêm: 100/65/45/30/20% so với thợ đầu (D24.07).

| Số thợ trên dự án | Hệ số tốc độ | Thời gian còn lại so với 1 thợ |
|---:|---:|---:|
| 1 | 1,00 | 100% |
| 2 | 1,65 | 61% |
| 3 | 2,10 | 48% |
| 4 | 2,40 | 42% |
| 5 | 2,60 | 38% |

- Thêm hoặc rút thợ giữa chừng: máy chủ chốt tiến độ tại thời điểm đổi, rồi tính lại thời điểm xong.
- Rút hết thợ thì tạm dừng, giữ tiến độ (D04.19).
- Ví dụ: nâng nhà chính 17 → 18 mất 24 giờ với 1 thợ, 14 giờ 33 phút với 2 thợ, 11 giờ 26 phút với 3 thợ. Người chơi tự cân nhắc giữa dồn thợ vào một việc và chạy nhiều việc song song.

### 2.3 Rồng hỗ trợ (D04.20–23)
| Thông số | Giá trị |
|---|---|
| Số rồng mỗi dự án | 1 (D04.21) |
| Tăng tốc | +10% đến +30%, theo năng lực xây dựng của rồng; trần +30% (D24.07, D05 chi tiết §5) |
| Tiêu năng lượng | 6 năng lượng mỗi giờ (khung 5–12 của D24.20); năng lượng tối đa 100 (D06 chi tiết) |
| Hết năng lượng | Rồng dừng hỗ trợ, thợ vẫn làm (D04.22) |
| Tự luân chuyển | Khi năng lượng dưới 20 (ngưỡng mệt D24.18), tự đổi sang rồng rảnh có năng lượng ≥ 60, nếu người chơi bật |
| Công thức tốc độ | Hệ số thợ × (1 + hỗ trợ rồng + nghiên cứu), các bổ trợ cộng rồi chặn theo D24.15 |
| Trợ giúp liên minh | Mỗi thành viên 1 lần mỗi dự án: giảm 1% thời gian gốc, ít nhất 30 giây; tổng tối đa 10% (D16.16) |

---

## 3. Tăng tốc và ngưỡng miễn phí (D04.28–29)

### 3.1 Ngưỡng hoàn thành miễn phí
| Nhà chính | 1–4 | 5–9 | 10–17 | 18–24 | 25 |
|---|---:|---:|---:|---:|---:|
| Ngưỡng | 5 phút | 10 phút | 15 phút | 20 phút | 30 phút |

Áp cho xây, nâng cấp và nghiên cứu (D12.05). Khi thời gian còn lại dưới ngưỡng, nút "Xong" miễn phí xuất hiện.

### 3.2 Giá kim cương để xong ngay — thử nghiệm DIR11 (OFF trong P1)
**P1:** builder_rules.diamond_finish_requires_profile_flag=DIR11, hiện false. Không triển khai action xong ngay bằng kim cương, kể cả trong 48h; chỉ dùng free finish/vật phẩm theo gate. Bảng bên dưới chỉ nghiên cứu, không quote hoặc ngoại suy.
| Thời gian còn lại | 1 phút | 15 phút | 1 giờ | 3 giờ | 8 giờ | 24 giờ | 48 giờ |
|---|---:|---:|---:|---:|---:|---:|---:|
| Kim cương | 1 | 8 | 20 | 45 | 90 | 200 | 340 |
**Ứng viên thử nghiệm, chưa chốt nội suy:** giữa các mốc đề xuất nội suy tuyến tính, làm tròn lên. **DIR.11:** chỉ dùng kim cương để xong ngay khi thời gian còn lại ≤ 48 giờ, nên giá tối đa mỗi lần là 340 kim cương; còn dài hơn thì nút hiện "Xong ngay khi còn 48 giờ" và người chơi chờ hoặc dùng vật phẩm tăng tốc. Mỗi lần dùng kim cương có hộp xác nhận nếu giá ≥ 50.

### 3.3 Vật phẩm tăng tốc (dùng chung với nghiên cứu, D12.40)
| Vật phẩm | Giảm | Nguồn chính |
|---|---|---|
| Tăng tốc 1 phút | 1 phút | Nhiệm vụ ngày |
| Tăng tốc 5 phút | 5 phút | Nhiệm vụ ngày, thành tựu |
| Tăng tốc 15 phút | 15 phút | Rương nhiệm vụ ngày, thành tựu |
| Tăng tốc 60 phút | 60 phút | Rương tuần, sự kiện |
Bốn mức theo D19.28; không áp cho tiến hóa (D08.31). Người chơi đều đặn nhận khoảng 1–1,5 giờ tăng tốc mỗi ngày (đề xuất, cân chỉnh theo D20/D24).

### 3.4 Hủy (D04.27, D04.35)
Hoàn 50% mỗi tài nguyên, **làm tròn xuống**. Mục trong hàng chờ chưa bắt đầu thì giải phóng 100%.

---

## 4. Hàng chờ xây (D04.34–39)

| Thông số | Giá trị |
|---|---|
| Sức chứa cơ bản | 2 mục |
| Nghiên cứu "Hàng chờ xây thêm" (Kinh tế II, D12.49) | +1 (tổng 3) |
| Nút hàng chờ bổ sung ở Kinh tế IV và V (thêm vào danh mục theo D12.48) | +1 mỗi nút (tổng 5) |
| Giữ chỗ | 100% tài nguyên khi xếp (D11.41); phần vượt ngưỡng bảo vệ vẫn có thể bị cướp (D11.42) |
| Thứ tự | Người chơi kéo thả để đổi ưu tiên (D04.37) |
| Thợ tự nhận việc | Bật thì thợ rảnh tự lấy mục đầu hàng chờ đủ điều kiện (D04.36) |
| Cấp mục tiêu | Chọn "lên cấp 8" thì hàng chờ thêm từng cấp 5 → 6 → 7 → 8; mỗi cấp chiếm 1 mục (D04.39) |
| Thiếu tài nguyên vì bị cướp | Mục chuyển sang "chờ tài nguyên", các mục sau đủ điều kiện vẫn chạy trước (D11.43) |

---

## 5. Chuyên môn công trình (D04.31–33)

Mở bằng nghiên cứu "Chuyên môn công trình" (Kinh tế II, D12.49); cấp 2 mở ở thời đại IV. Mỗi công trình chọn **1 trong 2** chuyên môn và đổi được bất cứ lúc nào.

| Công trình | Chuyên môn A | Chuyên môn B |
|---|---|---|
| Nông trại, mỏ vàng, xưởng gỗ, mỏ đá | **Thâm canh**: sản lượng +15% (cấp 2: +25%) | **Kho đệm lớn**: đệm nội bộ +4 giờ (cấp 2: +8 giờ), vẫn trong trần 24 giờ (D24.09), sản lượng giữ nguyên |
| Công trình tinh thể | Sản lượng +15% (+25%) | Đệm +4 giờ (+8 giờ), trần 24 giờ |
| Kho cơ bản | **Ưu tiên**: ngưỡng bảo vệ của 1 tài nguyên chọn trước +20% (+35%) | **Cân bằng**: cả 4 tài nguyên +8% (+12%) |
| Tổ rồng | Tốc độ ấp +10% (+20%) | Kho trứng +4 (+8) |
| Học viện | Thời gian nghiên cứu −5% (−10%), tính trong trần 70% của D24.14 | Ngưỡng hoàn thành miễn phí của nghiên cứu +5 phút (cấp 2: +10 phút) |

- Đổi chuyên môn: tốn **20%** giá nâng cấp hiện tại của công trình và **2 giờ** (thời đại II–III) hoặc **6 giờ** (IV–V); không cần thợ. Chuyên môn cũ chạy đầy đủ đến khi đổi xong (D04.33).
- Kho đệm lớn giúp người chơi ít online vẫn không phí sản lượng khi ngủ; Thâm canh dành cho người online thường xuyên. Đây là lựa chọn phong cách chơi, không có lựa chọn nào luôn tốt hơn.
- Nguyên tố chức năng (D04.31) không cộng sản xuất (D09.32–33); chỉ áp cho công trình phòng thủ theo D14.

---

## 6. Dữ liệu và lệnh

| Bảng | Cột chính |
|---|---|
| `building` | building_id, player_id, def_id, level, specialization, spec_job_end_at |
| `build_job` | job_id, building_id, target_level, start_at, progress_s, rate, end_at, state |
| `job_builder` | job_id, builder_idx |
| `job_dragon` | job_id, dragon_id |
| `build_queue` | player_id, position, def_id/building_id, target_level, reserved (json) |

| Lệnh | Kiểm tra | Lỗi |
|---|---|---|
| `build.start(def, pos)` / `build.upgrade(id)` | Nhà chính đủ, chưa vượt số lượng, tài nguyên, ≥ 1 thợ rảnh, ô hợp lệ | `HQ_LOW`, `LIMIT`, `INSUFFICIENT`, `NO_BUILDER`, `INVALID_POS` |
| `build.assign(job, builders[])` | Thợ thuộc người chơi; không đang ở job khác (hoặc rút từ job khác) | `BUILDER_BUSY` |
| `build.support(job, dragon)` | Rồng rảnh, năng lượng > 0, đúng tuổi (D06.31) | `DRAGON_BUSY`, `NO_ENERGY` |
| `build.queue(...)` / `build.reorder(...)` | Hàng chờ còn chỗ | `QUEUE_FULL` |
| `build.cancel(job)` | Có job | Hoàn 50% |
| `build.speedup(job, item/gems)` / `build.finish_free(job)` | Như D12 §6 | |
| `building.specialize(id, spec)` | Đã mở nghiên cứu | `LOCKED` |

Tiến độ tính lười như D12 §7: lưu `progress_s` và `rate` tại mỗi lần thay đổi thợ hay rồng.

## 7. Trường hợp biên
1. **Rồng hỗ trợ hết năng lượng lúc offline**: máy chủ tính thời điểm năng lượng về 0 và đổi `rate` tại đúng thời điểm đó.
2. **Hai job cùng xong một giây**: xử lý theo `end_at`, rồi theo `job_id`.
3. **Nâng kho xong làm ngưỡng bảo vệ tăng trong lúc đang bị tấn công**: trận dùng ngưỡng lúc bắt đầu trận (D14).
4. **Rút thợ khỏi job nhà chính để làm job ngắn**: job nhà chính tạm dừng, giữ tiến độ, không hoàn tiền.
5. **Cấp mục tiêu vượt cấp nhà chính**: chỉ xếp tới cấp bằng nhà chính hiện tại; phần còn lại báo "cần nhà chính X".

## 8. Kiểm thử chấp nhận
- Hệ số 2/3/4/5 thợ là 1,65/2,10/2,40/2,60; hỗ trợ rồng không vượt +30%; trợ giúp liên minh không vượt 10%.
- Rút hết thợ thì job dừng; thêm lại thợ thì tiếp tục đúng tiến độ.
- Ngưỡng miễn phí đúng theo cấp nhà chính.
- Giá kim cương: 1 giờ = 20, 24 giờ = 200; giữa mốc nội suy.
- Hủy hoàn 50% làm tròn xuống; hàng chờ hủy trả 100%.
- Hàng chờ tối đa 5 sau 3 nghiên cứu; không vượt.
- Đổi chuyên môn: chuyên môn cũ chạy tới khi xong.
- Công trình thứ hai không xây được trước nhà chính 10 (nông trại) và 18 (mỏ vàng).
