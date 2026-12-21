# D11 — Kinh tế và tài nguyên: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D11-Economy.md](D11-Economy.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D11.01–50 và cải tiến D11.25 thành thu nhập mỗi ngày theo giai đoạn, rồng lao động, khai thác thế giới, kim cương, tinh thể, cướp, đặt trước, hộp thư, dữ liệu và kiểm thử. Chi phí, sản lượng, đệm và ngưỡng bảo vệ lấy từ [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md). Mọi con số là **baseline thử nghiệm** theo D14, D15, D24, cân chỉnh bằng mô phỏng và playtest.

---

## 1. Sáu tài nguyên (D11.01–06)

| Tài nguyên | Loại | Sản xuất ở đảo | Nguồn khác | Tiêu chính | Có thể bị cướp |
|---|---|---|---|---|---|
| Vàng | Cơ bản | Mỏ vàng (×2 từ nhà chính 18) | Khai thác, nhiệm vụ, cướp | Nhà chính, công trình, nghiên cứu Rồng/Chiến đấu, lai giống | Phần vượt ngưỡng |
| Thức ăn | Cơ bản | Nông trại (×2 từ nhà chính 10) | Khai thác, nhiệm vụ, cướp | Cho ăn, bồi dưỡng EXP, lai giống, nghiên cứu Rồng/Khám phá | Phần vượt ngưỡng |
| Gỗ | Cơ bản | Xưởng gỗ | Khai thác, dọn chướng ngại | Nhà chính (80%), công trình, nghiên cứu Kinh tế/Khám phá | Phần vượt ngưỡng |
| Đá | Cơ bản | Mỏ đá | Khai thác, dọn chướng ngại | Nhà chính (60%), công trình, nghiên cứu Kinh tế/Chiến đấu | Phần vượt ngưỡng |
| Tinh thể | Nâng cao | Công trình tinh thể (nhà chính 10) | Khai thác mỏ tinh thể, nhiệm vụ, sự kiện, liên minh, gói ngày | Nhà chính từ cấp 10 (2%), nghiên cứu thời đại III+ (5%), tiến hóa | Phần vượt ngưỡng kho tinh thể |
| Kim cương | Cao cấp | Không | Cửa hàng, nhiệm vụ, thành tựu, sự kiện, tiến trình | Tăng tốc, thợ 4–5, sách kỹ năng, lượt tiến hóa thêm | Không bao giờ |

- Lưu trữ: số nguyên 64 bit, không âm. Hiển thị rút gọn từ 10.000 (ví dụ 145K, 1,32M), chi tiết ở D21.
- Kim cương ghi nội bộ hai số dư `paid` và `free`, HUD hiện một tổng. Tiêu `free` trước để người trả tiền giữ lâu phần đã mua (đề xuất; kiểm tra luật hoàn tiền theo từng khu vực ở GEN-REGION-COMPLIANCE).

---

## 2. Thu nhập mỗi ngày theo giai đoạn (D11.07–25, D24.08)

Giả định: mọi công trình kinh tế cùng cấp với nhà chính; người chơi thu hoạch trước khi đệm đầy (đệm 8–17 giờ, §3); chưa tính rồng hỗ trợ, nghiên cứu, khai thác, nhiệm vụ.

| Nhà chính | Vàng/ngày | Thức ăn/ngày | Gỗ/ngày | Đá/ngày | Tinh thể/ngày | Giá vàng nâng nhà chính | Ngày vàng để nâng |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 2.880 | 4.320 | 2.400 | 1.920 | | 400 | 0,14 |
| 3 | 4.010 | 6.000 | 3.340 | 2.660 | | 697 | 0,17 |
| 5 | 5.570 | 8.350 | 4.630 | 3.720 | | 1.210 | 0,22 |
| 8 | 9.170 | 13.800 | 7.630 | 6.100 | | 2.790 | 0,30 |
| 10 | 12.800 | 38.300 (2 nông trại) | 10.600 | 8.500 | 528 | 4.870 | 0,38 |
| 13 | 21.000 | 62.900 | 17.500 | 14.000 | 864 | 34.600 | 1,65 |
| 15 | 29.200 | 87.600 | 24.300 | 19.500 | 1.200 | 96.400 | 3,30 |
| 18 | 96.000 (2 mỏ) | 144.000 | 40.000 | 32.000 | 1.990 | 739.000 | 7,70 |
| 20 | 134.000 | 201.000 | 55.700 | 44.600 | 2.780 | 1.320.000 | 9,87 |
| 22 | 186.000 | 279.000 | 77.600 | 62.000 | 3.860 | 2.250.000 | 12,09 |
| 24 | 259.000 | 389.000 | 108.000 | 86.400 | 5.400 | 4.280.000 | 16,51 |

Giá nhà chính từ cấp 12 theo DIR.10 (gắn với thu nhập cửa sổ), xem [bảng gốc §2, §9](../Appendix/NUMBERS_BASELINE.md). "Ngày vàng để nâng" chỉ tính tiền nâng nhà chính. Người chơi còn nâng 6–9 công trình khác (mỗi cái khoảng nửa giá nhà chính), nghiên cứu và lai giống, nên tổng thời gian thực mỗi cấp nhà chính khoảng **3–4 lần** cột này, **Định hướng DIR.05:** thời gian nâng nhà chính giờ là sàn cứng (5 phút → 30 ngày, tổng khoảng 180 ngày), dài hơn nhiều so với thời gian kiếm tài nguyên; simulator phải kiểm tra sink để tài nguyên dư không vượt ngưỡng bảo vệ quá lớn. D24.16 yêu cầu cân theo một ngày chơi thường: bảng này là đầu vào cho simulator D24.

### 2.1 Phân bổ chi tiêu mục tiêu (người chơi đều đặn, thời đại III)
| Hạng mục | Tỷ lệ thu nhập vàng + gỗ + đá |
|---|---:|
| Nhà chính | 15–20% |
| Công trình kinh tế, kho, Học viện | 30–40% |
| Nghiên cứu | 25–35% |
| Lai giống, tiến hóa, dọn đảo, đường | 10–15% |

Thức ăn: duy trì đàn chỉ 1–17% sản lượng nông trại với D24.21 ([D06 chi tiết §2.2](D06-Biology-Detail.md)); phần còn lại cho bồi dưỡng EXP, lai giống và nghiên cứu nhánh Rồng, Khám phá.

---

## 3. Rồng lao động ở công trình kinh tế (D11.19–24)

| Thông số | Giá trị |
|---|---|
| Rồng mỗi công trình | 1 (D11.19) |
| Hỗ trợ sản xuất | +10/20/30/40/50% theo sao năng lực ([D05 chi tiết §5](D05-Dragons-Detail.md)) |
| Hiệu quả theo sinh học | Bình thường 100%; năng lượng < 40 khi bị đánh thức: 75%; đói (no < 25): 50% (D06 chi tiết §2.3) |
| Tiêu năng lượng | 5/giờ; từ 100 làm 16 giờ đến ngưỡng mệt 20 |
| Khi đệm đầy | Rồng ngừng tiêu năng lượng, đứng nghỉ tại chỗ (D24.09) |
| Tự luân phiên | Năng lượng < 20 thì đổi sang rồng rảnh có năng lượng ≥ 60 |
| Cộng dồn | `sản_lượng = cơ_sở × (1 + hỗ_trợ_rồng + nghiên_cứu + sự_kiện)`, cộng rồi chặn **+100%** (D24.08, D24.15) |
| Đệm nội bộ | Tính theo **sản lượng cơ sở**: 8 giờ ở cấp 1, +0,4 giờ mỗi cấp, nghiên cứu/chuyên môn thêm; trần 24 giờ (D24.09) |

Ví dụ: mỏ vàng cấp 10 (532/giờ, đệm 11,6 giờ = 6.171), rồng 4 sao (+40%), nghiên cứu khai khoáng vàng cấp 3 (+15%): 532 × 1,55 = 824/giờ. Đệm đầy sau 7,5 giờ thay vì 11,6 giờ. Thu 2 lần/ngày (mỗi 12 giờ) chỉ nhận 12.300 vì đệm chặn; thu 4 lần/ngày nhận 19.800. Vì vậy rồng hỗ trợ có ích nhất với người vào nhiều lần, còn chuyên môn "Kho đệm lớn" ([D04 chi tiết §5](D04-Buildings-Detail.md)) dành cho người vào ít.

Trần +100% chia: rồng tối đa +50%, nghiên cứu tối đa +30% mỗi chỉ số (D24.15), sự kiện và vật phẩm phần còn lại.

---

## 4. Khai thác thế giới (D11.26–35, D15, D24.36–37)

### 4.1 Đoàn và đội
| Nhà chính | 3 | 8 | 13 | 18 | 23 |
|---|---:|---:|---:|---:|---:|
| Số đoàn khai thác cùng lúc | 1 | 2 | 3 | 4 | 5 (trần D11.30, D15.17) |

| Nhà chính | 1–9 | 10–25 |
|---|---:|---:|
| Rồng tối đa mỗi đoàn | 2 | 3 (baseline D15.18, D24.36) |

Đoàn khai thác độc lập với đoàn chiến đấu (1 đoàn, tối đa 5 rồng, D13.02); một rồng chỉ một nhiệm vụ.

### 4.2 Sức tải, tốc độ, năng lượng
| Thông số | Công thức |
|---|---|
| Sức tải một rồng | `sao_tải (40/60/80/100/120) × cấp_rồng` đơn vị |
| Tốc độ khai thác một rồng | `10 × cấp_rồng × hệ_số_tốc (1,0–1,6)` đơn vị/giờ |
| Sức tải đoàn | `tổng sức tải × (1 + nghiên cứu, tối đa +30%)` (D24.37) |
| Dừng khai thác | `min(sức tải, trữ lượng, năng lượng, thời gian)` (D24.37) |
| Năng lượng | 8/giờ khi đi, khai thác và về |
| Di chuyển | Theo tuyến bản đồ D15; đề xuất vùng gần 5 phút, vùng giữa 15 phút, vùng xa 30 phút mỗi chiều |
| Chi phí | Không tốn tài nguyên (rồng ăn theo D06 như bình thường) |

Rồng 3 sao tải và tốc độ ×1,3 lấp đầy tải trong `80 / (10 × 1,3) ≈ 6,2 giờ` ở mọi cấp; một vòng ở vùng giữa khoảng **6,7 giờ**, tức khoảng 3 vòng mỗi ngày cho người vào đều. Cấp rồng tăng lượng hàng, còn nhịp chơi giữ ổn định.

### 4.3 Điểm tài nguyên
| Cấp điểm | Nhà chính gợi ý | Trữ lượng (vàng, thức ăn, gỗ, đá) | Mỏ tinh thể | Tái xuất hiện |
|---:|---:|---:|---:|---|
| 1 | 1 | 1.200 | | 30 phút sau khi cạn, ngẫu nhiên trong vùng |
| 2 | 4 | 2.400 | | 30 phút |
| 3 | 7 | 4.800 | | 45 phút |
| 4 | 10 | 8.000 | 400 | 45 phút |
| 5 | 13 | 14.000 | 700 | 1 giờ |
| 6 | 16 | 24.000 | 1.200 | 1 giờ |
| 7 | 19 | 40.000 | 2.000 | 2 giờ |
| 8 | 22 | 64.000 | 3.200 | 2 giờ |

Không có mỏ kim cương (D11.27, D15). Khai thác tinh thể chậm bằng 1/24 tài nguyên cơ bản (cùng tỷ lệ sản lượng 5/120 của D24.08).

### 4.4 Thu nhập khai thác so với sản xuất (rồng 3 sao, 3 vòng mỗi ngày)
| Nhà chính | Đoàn × rồng | Cấp rồng TB | Hàng mỗi vòng | Hàng/ngày | Sản xuất cơ bản/ngày | Tỷ lệ |
|---:|---|---:|---:|---:|---:|---:|
| 5 | 1 × 2 | 10 | 1.600 | 4.800 | 22.300 | 22% |
| 10 | 2 × 3 | 20 | 9.600 | 28.800 | 70.200 | 41% |
| 18 | 4 × 3 | 32 | 30.700 | 92.200 | 312.000 | 30% |
| 25 | 5 × 3 | 45 | 54.000 | 162.000 | 994.000 | 16% |

Khai thác là nguồn bổ sung đáng kể ở giữa game (20–40%), nhất là gỗ và đá vốn chỉ có một công trình, và giảm dần cuối game khi sản xuất tăng nhanh hơn. Người chơi chỉ vào 1–2 lần mỗi ngày nhận khoảng nửa cột "Hàng/ngày".

### 4.5 Quy tắc
- Hàng nhập kho một lần khi về, toàn bộ, kể cả vượt ngưỡng (D11.34, D11.37).
- Cạn nguồn giữa chừng: đoàn về với số đã có. Nguồn thường: ai đến trước giữ quyền, người sau nhận thông báo "Nguồn đã có chủ" và đoàn về (D11.28).
- Không tự mở chuyến mới hay nhảy mỏ; bản đầu chỉ cho gọi về (D15).

---

## 5. Ngưỡng bảo vệ, tràn kho và cướp (D11.10, D11.36–40, D14, D24.38)

### 5.1 Ví dụ ở nhà chính 10, kho 10
Ngưỡng mỗi tài nguyên cơ bản 22.343 = 7.450 từ nhà chính + 14.893 từ kho (bảng gốc §5); tinh thể 2.234.

| | Vàng | Thức ăn | Gỗ | Đá |
|---|---:|---:|---:|---:|
| Số dư | 60.000 | 30.000 | 18.000 | 25.000 |
| An toàn | 22.343 | 22.343 | 18.000 | 22.343 |
| Có rủi ro | 37.657 | 7.657 | 0 | 2.657 |

Ngưỡng D24 bằng khoảng 4,6 lần giá nâng nhà chính, nên người chơi tiêu đều gần như không có phần rủi ro; chỉ người tích trữ lớn mới bị cướp.

### 5.2 Công thức cướp (D14.23, D24.38)
```
lấy_mỗi_loại = floor(min(phần_vượt_lúc_snapshot, phần_vượt_hiện_tại, 10% × phần_vượt_lúc_snapshot, trần_thời_đại, phần_tải_đội))
tổng_lấy ≤ sức_tải_đội_tấn_công       (chia theo tỷ lệ các loại nếu vượt)
```
Ví dụ trên: vàng 3.765, thức ăn 765, đá 265 (tổng 4.795).

| Bảo vệ | Giá trị |
|---|---|
| Khiên tân thủ | 72 giờ kể từ khi mở PvP; chủ động tấn công thì mất khiên sau cảnh báo (D14.18) |
| Khiên sau raid | 12 giờ nếu bị thiệt hại; 24 giờ nếu thua và mất loot; lấy mốc dài nhất, không cộng dồn (D14.19) |
| Raid có loot | Tối đa 3 lần mỗi ngày mỗi người phòng thủ; 24 giờ không gặp lại cùng đối thủ (D24.38) |
| Kim cương, phần trong ngưỡng | Không bao giờ mất; công trình bị phá trong snapshot không làm giảm ngưỡng (D14) |

---

## 6. Đặt trước, thanh toán và hoàn trả (D11.41–44)

| Hành động | Lúc trừ | Hoàn khi hủy |
|---|---|---|
| Xây, nâng cấp | Khi bắt đầu | 50%, làm tròn xuống ([D04 chi tiết §3.4](D04-Buildings-Detail.md)) |
| Hàng chờ xây/tiến hóa | Đặt trước 100% | 100% nếu chưa bắt đầu |
| Nghiên cứu | Khi bắt đầu | 50% |
| Lai giống | Khi bắt đầu | 50% |
| Tiến hóa đang chạy | Khi bắt đầu | 50% |
| Học kỹ năng, mua vật phẩm | Khi xác nhận | Không |
| Nâng kỹ năng | Chỉ sách, khi thử | Không |

Ví dụ thiếu đặt trước: tổng vàng 200.000, đặt trước 120.000, ngưỡng 100.000. Bị cướp 90.000 → còn 110.000, đặt trước thiếu 10.000. Hàng chờ cuối danh sách bị đánh dấu "Thiếu 10.000 vàng", tạm dừng; hàng chờ đầu vẫn chạy. Thứ tự đánh dấu: từ mục được thêm gần nhất (đề xuất cho phần "chưa chốt" D11.44).

### 6.1 Hộp thư và phần thưởng chờ (D11.12, chốt 2026-12-21)
Hộp thư là nơi báo tin và giữ quyền nhận, không phải kho phụ. Tài nguyên trong thư không được ngưỡng bảo vệ che chở lâu dài.

| Loại thư | Hết hạn | Khi hết hạn |
|---|---|---|
| Có tài nguyên (thưởng sự kiện, thành tựu, bồi thường) | 14 ngày | Tự nhập kho, không mất tài sản. Phần trên ngưỡng bảo vệ có thể bị cướp (D11.36). |
| Chỉ có vật phẩm không cướp được (sách, trứng, gear) | 30 ngày | Tự nhận vào túi, không mất tài sản. |
| Chỉ có chữ (thông báo bảo trì, tin hệ thống) | 30 ngày | Xóa. |
| Biên nhận mua kim cương | Không hết hạn | Không áp dụng ở P1 (không IAP). |
| Hoàn trả hệ thống | Nhập thẳng, không qua hộp thư | |

- **Kho không bao giờ đầy.** Sức chứa kho là ngưỡng bảo vệ, không phải trần (D11.36–39). Thưởng tài nguyên luôn nhập thẳng toàn bộ vào kho như D11.34, không bao giờ chuyển vào hộp thư vì "kho đầy"; phần trên ngưỡng không được bảo vệ.
- **Trần 100 thư.** Khi thư mới tới mà đã đủ 100, xóa thư cũ nhất đã nhận trước. Nếu không còn thư đã nhận, thư tài nguyên cũ nhất tự nhập kho rồi xóa. Không bao giờ từ chối hay làm mất thư mới.
- Tự nhập kho dùng cùng `claim_key` với nhận tay, nên không nhận trùng được. Thời điểm hết hạn tính theo `expires_at` trên máy chủ, kể cả khi người chơi offline.
- Ví dụ: người chơi để 3 thư sự kiện, mỗi thư 50.000 gỗ, không nhận. Ngày thứ 14 cả 150.000 gỗ tự vào kho; ngưỡng bảo vệ là 100.000 thì 50.000 gỗ nằm trên ngưỡng và có thể bị cướp khi PvP mở.

---

## 7. Kim cương (D24.42, D19)

### 7.1 Nguồn miễn phí
| Nguồn | Kim cương |
|---|---:|
| Khởi đầu | 50 |
| Hành trình đầu tiên (D02 chi tiết) | 20 |
| Liên kết tài khoản (một lần) | 100 |
| Nhiệm vụ tuần | 20/tuần |
| Mốc một lần: thành tựu, first-clear PvE, khám phá, hoàn thành thời đại | ~600 trong 3 tháng đầu (đề xuất), có trần (D20) |
| **Người chơi miễn phí, 3 tháng đầu** | **~1.000** |

Không có kim cương từ sản xuất (D11.01, D20). Không nạp tiền ở alpha (D24.42).

### 7.2 Các chỗ tiêu
| Mục | Giá | Người chơi miễn phí |
|---|---|---|
| Thợ 4 | 250 | Đủ sau vài tuần nhờ mốc một lần |
| Thợ 5 | 750 | Đủ trong khoảng 3 tháng nếu chỉ dành cho thợ |
| Xong ngay | 1–340 theo [D04 chi tiết §3.2](D04-Buildings-Detail.md) | Hiếm khi |
| Sách kỹ năng | 20/40/60, tối đa 3/ngày | Thực tế không; đi bằng 15 sách/tuần ([D10 chi tiết §3.3](D10-Skills-Detail.md)) |
| Lượt tiến hóa thêm | 300, tối đa +1 mỗi rồng (IMP §3) | Có thể, đổi lấy thợ chậm hơn |
| Gói tinh thể | 30, tối đa 1/ngày; lượng bằng 10% tinh thể kiếm được mỗi ngày ở thời đại đó (D24.16), ví dụ nhà chính 10: 53 | |

Kim cương miễn phí khan hiếm là lựa chọn của D24.42; mọi thứ bán bằng kim cương vẫn có đường kiếm bằng chơi (IMP nguyên tắc 4), trừ tốc độ.

---

## 8. Lịch sử và thông báo (D11.48–49)
| Thông số | Giá trị |
|---|---|
| Lịch sử người chơi xem | 30 ngày; bị cướp, hoàn trả, mua kim cương |
| Log máy chủ | Biên nhận lệnh 30 ngày, log thô 14 ngày; sổ cái và quyền lợi giữ theo yêu cầu kiểm toán (D23.38) |
| Thông báo đẩy kinh tế | Tối đa 1/ngày, không gửi 22:00–8:00 giờ thiết bị |

## 9. Dữ liệu (D11.50)
| Bảng | Cột chính |
|---|---|
| `player_resource_balance` | player_id, res, amount (int64), gems_paid, gems_free |
| `resource_reservation` | id, player_id, job_id, res, amount, short_by |
| `production_state` | building_id, level, rate_base, support_pct, buffer, last_settle_at |
| `world_node` | node_id, zone, level, res, remaining, owner_type, respawn_at |
| `gathering_job` | job_id, player_id, node_id, dragon_ids, load, phase, phase_end_at |
| `transaction_receipt` | id, player_id, kind, deltas (json), ref, idempotency_key, at |
| `mailbox` | id, player_id, payload (json), expires_at, claimed_at |

## 10. Kiểm thử chấp nhận
- Mỏ vàng cấp 10, không rồng: sau 11,6 giờ có 6.171; sau 72 giờ vẫn 6.171.
- Có rồng +40% và nghiên cứu +15%: đầy sau 7,5 giờ; tổng bổ trợ không vượt +100%.
- Số dư vàng 60.000, ngưỡng 22.343: raid lấy tối đa 3.765 (10% phần vượt, làm tròn xuống); raid có loot thứ 4 trong ngày bị từ chối.
- Khiên 12/24 giờ không cộng dồn; tấn công chủ động kết thúc khiên sau cảnh báo.
- Đoàn 3 rồng 3 sao cấp 20 mang tối đa 4.800; cạn nguồn ở 3.000 thì về với 3.000.
- Hai đoàn cùng tới nguồn thường: chỉ đoàn đến trước khai thác; trữ lượng không âm.
- Hủy xây hoàn 50% làm tròn xuống; retry cùng idempotency_key không hoàn hai lần.
- Kim cương `free` bị trừ trước `paid`.
- Gói tinh thể thứ 2 trong ngày bị từ chối.
