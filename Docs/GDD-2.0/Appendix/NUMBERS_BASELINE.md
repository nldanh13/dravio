# Bảng số liệu gốc — GDD 2.0

**Theo D24 (baseline thử nghiệm, cân chỉnh bằng mô phỏng và playtest).** Sinh tự động bằng [Simulations/Numbers/baseline.py](../Simulations/Numbers/baseline.py); muốn đổi số thì sửa hệ số trong script rồi chạy lại, không sửa tay bảng. Mọi tài liệu `*-Detail.md` dùng chung bảng này. Hệ số nào D24 đã ghi thì lấy đúng D24; hệ số D24 để mở (giá nhà chính, thời gian gốc công trình, đệm theo cấp) là đề xuất của bảng này.

## 1. Hệ số chung
| Hệ số | Giá trị | Nguồn |
|---|---|---|
| Sản lượng | `floor(rate1 × 1,18^(L−1))` mỗi giờ; rate1: vàng 120, thức ăn 180, gỗ 100, đá 80, tinh thể 5 | D24.08 |
| Trần tổng bổ trợ sản xuất | +100% từ mọi nguồn, cộng rồi chặn, không nhân | D24.15 |
| Đệm nội bộ | 8 giờ sản lượng cơ sở ở cấp 1, +0,4 giờ mỗi cấp (17,6 giờ ở cấp 25), nghiên cứu thêm; trần 24 giờ | D24.09 (mức tăng theo cấp là đề xuất) |
| Ngưỡng bảo vệ | `floor(1.000 × 1,25^(H−1))` từ nhà chính + `floor(1.000 × 1,35^(L−1))` từ kho, mỗi tài nguyên cơ bản; tinh thể dùng 100 thay 1.000 | D24.10 bảng D24 |
| Nâng công trình | Từ cấp 2, mỗi cấp gồm **2 bậc**. Mỗi bậc: giá `0,55 × giá Lv1 × 1,32^(cấp đích−1)`; thời gian `max(thời gian Lv1 × 1,25^(cấp đích−1), 8% thời gian nâng nhà chính ở cấp đích)` | D24.11, DIR.09 |
| Nâng nhà chính | Vàng `400 × 1,32^(n−1)`; gỗ 80%, đá 60% (từ cấp 2), tinh thể 2% (từ cấp 10). Từ cấp 11, mỗi tài nguyên lấy giá trị lớn hơn giữa công thức trên và `α(n) × thu nhập cả cửa sổ`, với `α(n) = 0,55 × min(1, (n−10)/4)`. Thời gian 5 phút → 30 ngày, tổng khoảng 180 ngày | D24.12, DIR.05, DIR.10 (giá là đề xuất) |
| Cấp tối đa công trình | Bằng cấp nhà chính | D04.10 |

## 2. Nhà chính
| Cấp | Thời đại | Đảo | Trần rồng | Nâng lên cấp sau: vàng | gỗ | đá | tinh thể | thời gian |
|---:|---|---|---:|---:|---:|---:|---:|---|
| 1 | I | 32×32 | 4 | 400 | 320 | 0 | 0 | 5 phút |
| 2 | I | 32×32 | 4 | 528 | 422 | 317 | 0 | 10 phút |
| 3 | I | 32×32 | 6 | 697 | 558 | 418 | 0 | 15 phút |
| 4 | I | 32×32 | 6 | 920 | 736 | 552 | 0 | 30 phút |
| 5 | II | 40×40 | 10 | 1.210 | 972 | 729 | 0 | 1 giờ |
| 6 | II | 40×40 | 10 | 1.600 | 1.280 | 962 | 0 | 2 giờ |
| 7 | II | 40×40 | 10 | 2.120 | 1.690 | 1.270 | 0 | 4 giờ |
| 8 | II | 40×40 | 13 | 2.790 | 2.230 | 1.680 | 0 | 6 giờ |
| 9 | II | 40×40 | 13 | 3.690 | 2.950 | 2.210 | 0 | 8 giờ |
| 10 | III | 48×48 | 16 | 4.870 | 3.890 | 2.920 | 97 | 24 giờ |
| 11 | III | 48×48 | 16 | 6.420 | 5.140 | 3.850 | 128 | 2 ngày |
| 12 | III | 48×48 | 16 | 14.700 | 12.200 | 9.780 | 293 | 3 ngày |
| 13 | III | 48×48 | 20 | 34.600 | 28.800 | 23.100 | 692 | 4 ngày |
| 14 | III | 48×48 | 20 | 68.000 | 56.700 | 45.300 | 1.360 | 5 ngày |
| 15 | III | 48×48 | 23 | 96.400 | 80.300 | 64.200 | 1.930 | 6 ngày |
| 16 | III | 48×48 | 23 | 133.000 | 111.000 | 88.400 | 2.650 | 7 ngày |
| 17 | III | 48×48 | 23 | 179.000 | 149.000 | 119.000 | 3.580 | 8 ngày |
| 18 | IV | 56×56 | 28 | 739.000 | 308.000 | 246.000 | 14.800 | 14 ngày |
| 19 | IV | 56×56 | 28 | 997.000 | 415.000 | 332.000 | 19.900 | 16 ngày |
| 20 | IV | 56×56 | 31 | 1.320.000 | 551.000 | 441.000 | 26.500 | 18 ngày |
| 21 | IV | 56×56 | 31 | 1.740.000 | 723.000 | 578.000 | 34.700 | 20 ngày |
| 22 | IV | 56×56 | 31 | 2.250.000 | 939.000 | 751.000 | 45.000 | 22 ngày |
| 23 | IV | 56×56 | 35 | 2.900.000 | 1.210.000 | 967.000 | 58.000 | 24 ngày |
| 24 | IV | 56×56 | 35 | 4.280.000 | 1.780.000 | 1.430.000 | 85.500 | 30 ngày |
| 25 | V | 64×64 | 40 | tối đa | | | | |

Tổng thời gian nâng nhà chính 1 → 25 (chưa tăng tốc): **180 ngày 22 giờ** (khoảng 6,0 tháng), đúng mục tiêu 6 tháng trở lên của [Định hướng DIR.05](../01-Gameplay/DIR-2026-12-06-Direction.md). Thời gian là sàn cứng; tài nguyên có thể kéo dài thêm (§3).

## 3. Sản lượng mỗi giờ theo cấp công trình
| Cấp | Vàng | Thức ăn | Gỗ | Đá | Tinh thể | Đệm (giờ) | Đệm vàng |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 120 | 180 | 100 | 80 | 5 | 8,0 | 960 |
| 2 | 141 | 212 | 118 | 94 | 5 | 8,4 | 1.184 |
| 3 | 167 | 250 | 139 | 111 | 6 | 8,8 | 1.469 |
| 4 | 197 | 295 | 164 | 131 | 8 | 9,2 | 1.812 |
| 5 | 232 | 348 | 193 | 155 | 9 | 9,6 | 2.227 |
| 6 | 274 | 411 | 228 | 183 | 11 | 10,0 | 2.740 |
| 8 | 382 | 573 | 318 | 254 | 15 | 10,8 | 4.125 |
| 10 | 532 | 798 | 443 | 354 | 22 | 11,6 | 6.171 |
| 12 | 741 | 1.111 | 617 | 494 | 30 | 12,4 | 9.188 |
| 15 | 1.217 | 1.826 | 1.014 | 811 | 50 | 13,6 | 16.551 |
| 18 | 2.000 | 3.001 | 1.667 | 1.333 | 83 | 14,8 | 29.600 |
| 20 | 2.785 | 4.178 | 2.321 | 1.857 | 116 | 15,6 | 43.446 |
| 22 | 3.878 | 5.818 | 3.232 | 2.585 | 161 | 16,4 | 63.599 |
| 24 | 5.400 | 8.101 | 4.500 | 3.600 | 225 | 17,2 | 92.880 |
| 25 | 6.373 | 9.559 | 5.310 | 4.248 | 265 | 17,6 | 112.164 |

Công trình tinh thể mở ở nhà chính 10. Nông trại #2 mở ở nhà chính 10, mỏ vàng #2 ở cấp 18 (D11.25).

**Giờ sản xuất vàng để trả giá nâng nhà chính** (mọi mỏ vàng cùng cấp nhà chính, chưa tính rồng, nghiên cứu, khai thác, thưởng):
| Nhà chính | Giá vàng | Vàng/giờ | Giờ sản xuất | Thời gian nâng |
|---:|---:|---:|---:|---|
| 1 | 400 | 120 | 3,3 | 5 phút |
| 3 | 697 | 167 | 4,2 | 15 phút |
| 5 | 1.210 | 232 | 5,2 | 1 giờ |
| 8 | 2.790 | 382 | 7,3 | 6 giờ |
| 10 | 4.870 | 532 | 9,2 | 24 giờ |
| 13 | 34.600 | 874 | 39,6 | 4 ngày |
| 15 | 96.400 | 1.217 | 79,2 | 6 ngày |
| 18 | 739.000 | 4.000 | 184,8 | 14 ngày |
| 20 | 1.320.000 | 5.570 | 237,0 | 18 ngày |
| 22 | 2.250.000 | 7.756 | 290,1 | 22 ngày |
| 24 | 4.280.000 | 10.800 | 396,3 | 30 ngày |

## 4. Nâng công trình (D24.11)
| Công trình | Giá Lv1 | Thời gian Lv1 |
|---|---|---|
| Nông trại | 200 vàng | 2 phút |
| Mỏ vàng | 100 gỗ, 100 đá | 2 phút |
| Xưởng gỗ | 150 vàng | 2 phút |
| Mỏ đá | 180 vàng, 50 gỗ | 2 phút |
| Kho cơ bản | 200 gỗ, 150 đá | 3 phút |
| Học viện | 400 vàng, 300 gỗ, 200 đá | 5 phút |
Nông trại đầu tiên miễn phí trong tân thủ (D02). Công trình tinh thể: 1.500 vàng + 1.500 đá; kho tinh thể: 1.000 vàng + 1.000 đá; 5 phút; từ cấp 2 thêm tinh thể bằng 2% giá vàng (đề xuất). Tổ rồng: 150 vàng + 150 thức ăn, 2 phút (đề xuất). Lv1 là giá xây; cấp đích L trả giá Lv1 × 1,32^(L−1).

Giá trong bảng là **mỗi bậc** (mỗi cấp có 2 bậc, DIR.09). Bậc đầu cho nửa mức tăng của cấp (sản lượng, ngưỡng bảo vệ, hiệu ứng tính theo `cấp − 0,5`), bậc sau hoàn tất cấp.

| Cấp đích | Nông trại: vàng | Mỏ vàng: gỗ = đá | Kho: gỗ | đá | Học viện: vàng | Thời gian mỗi bậc (Lv1 2 phút) | (Lv1 5 phút) |
|---:|---:|---:|---:|---:|---:|---|---|
| 2 | 145 | 73 | 145 | 109 | 290 | 2 phút | 6 phút |
| 3 | 192 | 96 | 192 | 144 | 383 | 3 phút | 8 phút |
| 5 | 334 | 167 | 334 | 250 | 668 | 5 phút | 12 phút |
| 8 | 768 | 384 | 768 | 576 | 1.540 | 29 phút | 29 phút |
| 10 | 1.340 | 669 | 1.340 | 1.000 | 2.680 | 1 giờ 55 phút | 1 giờ 55 phút |
| 13 | 3.080 | 1.540 | 3.080 | 2.310 | 6.160 | 7 giờ 41 phút | 7 giờ 41 phút |
| 15 | 5.360 | 2.680 | 5.360 | 4.020 | 10.700 | 11 giờ 31 phút | 11 giờ 31 phút |
| 18 | 12.300 | 6.170 | 12.300 | 9.250 | 24.700 | 26 giờ 53 phút | 26 giờ 53 phút |
| 20 | 21.500 | 10.700 | 21.500 | 16.100 | 43.000 | 34 giờ 34 phút | 34 giờ 34 phút |
| 22 | 37.400 | 18.700 | 37.400 | 28.100 | 74.900 | 42 giờ 14 phút | 42 giờ 14 phút |
| 24 | 65.300 | 32.600 | 65.300 | 48.900 | 131.000 | 2 ngày 9 giờ | 2 ngày 9 giờ |
| 25 | 86.100 | 43.100 | 86.100 | 64.600 | 172.000 | 2 ngày 9 giờ | 2 ngày 9 giờ |

## 5. Ngưỡng bảo vệ mỗi tài nguyên cơ bản
| Nhà chính H = kho L | Từ nhà chính | Từ kho | Tổng | Giá vàng nâng nhà chính | Tỷ lệ |
|---:|---:|---:|---:|---:|---:|
| 1 | 1.000 | 1.000 | 2.000 | 400 | 5,0× |
| 3 | 1.562 | 1.822 | 3.384 | 697 | 4,9× |
| 5 | 2.441 | 3.321 | 5.762 | 1.210 | 4,8× |
| 8 | 4.768 | 8.172 | 12.940 | 2.790 | 4,6× |
| 10 | 7.450 | 14.893 | 22.343 | 4.870 | 4,6× |
| 13 | 14.551 | 36.644 | 51.195 | 34.600 | 1,5× |
| 15 | 22.737 | 66.784 | 89.521 | 96.400 | 0,9× |
| 18 | 44.408 | 164.313 | 208.721 | 739.000 | 0,3× |
| 20 | 69.388 | 299.461 | 368.849 | 1.320.000 | 0,3× |
| 22 | 108.420 | 545.769 | 654.189 | 2.250.000 | 0,3× |
| 24 | 169.406 | 994.664 | 1.164.070 | 4.280.000 | 0,3× |
| 25 | 211.758 | 1.342.797 | 1.554.555 | 4.280.000 | 0,4× |

Tinh thể: một phần mười các số trên. Kim cương không bao giờ bị cướp (D11.39). Ngưỡng D24 rộng: phần lớn người chơi giữ tài nguyên trong ngưỡng, chỉ người tích trữ lớn mới có phần rủi ro.

## 6. Thợ xây (D24.06–07)
| Thợ | Cách mở | Hiệu suất biên | Hệ số tốc độ khi cùng một dự án |
|---:|---|---:|---:|
| 1 | Có sẵn | 100% | 1,00 |
| 2 | Có sẵn | 65% | 1,65 |
| 3 | Hoàn thành Hành trình đầu tiên hoặc nhà chính 4 | 45% | 2,10 |
| 4 | 250 kim cương | 30% | 2,40 |
| 5 | 750 kim cương, sau thợ 4 | 20% | 2,60 |

Rồng hỗ trợ xây: trần +30% (D24.07).

## 7. Nghiên cứu (D24.13–15)
```
tổng_giá(cấp)   = giá_cấp1(thời đại, loại) × 1,5^(cấp−1)          chia 55% tài nguyên chính, 45% tài nguyên phụ của nhánh
tinh_thể        = +5% tổng_giá từ thời đại III
T_gốc(cấp)      = min(trần(thời đại), T_min(thời đại) × 1,6^(cấp−1) × hệ_số_loại)   S 1,0 | U 1,5
giảm            = min(70%, thời_đại_cũ 50% + Học_viện 2%×(cấp−1) tối đa 30% + sự_kiện 20%)
```
| Thời đại | Nhà chính mở | Khung giá cấp 1 (D24) | S cấp 1 | U cấp 1 | S cấp 3 | T_min | Trần thời gian | S cấp 1 / cấp 3 | U |
|---|---:|---|---:|---:|---:|---|---|---|---|
| I | 1 | 200–1.000 | 200 | 500 | 450 | 1 phút | 30 phút | 1 phút / 3 phút | 2 phút |
| II | 5 | 1.000–4.000 | 1.000 | 2.500 | 2.250 | 30 phút | 2 giờ | 30 phút / 1 giờ 17 phút | 45 phút |
| III | 10 | 4.000–15.000 | 4.000 | 10.000 | 9.000 | 2 giờ | 8 giờ | 2 giờ / 5 giờ 7 phút | 3 giờ |
| IV | 18 | 15.000–60.000 | 15.000 | 37.500 | 33.800 | 8 giờ | 24 giờ | 8 giờ / 20 giờ 29 phút | 12 giờ |
| V | 25 | 60.000–200.000 | 60.000 | 150.000 | 135.000 | 16 giờ | 2 ngày | 16 giờ / 40 giờ 58 phút | 24 giờ |

Nhánh và tài nguyên: Kinh tế gỗ + đá; Rồng thức ăn + vàng; Chiến đấu vàng + đá; Khám phá gỗ + thức ăn. Mỗi chỉ số tối đa +30% từ nghiên cứu (D24.15).

## 8. Kinh nghiệm
| Cấp | EXP rồng lên cấp sau `floor(100×L^1,35)` | Cộng dồn | EXP thủ lĩnh `floor(200×L^1,25)` | Cộng dồn |
|---:|---:|---:|---:|---:|
| 1 | 100 | 100 | 200 | 200 |
| 2 | 254 | 354 | 475 | 675 |
| 5 | 878 | 2.321 | 1.495 | 4.090 |
| 10 | 2.238 | 10.662 | 3.556 | 17.608 |
| 15 | 3.870 | 26.656 | 5.903 | 42.335 |
| 20 | 5.706 | 51.440 | 8.458 | 79.444 |
| 25 | 7.712 | 85.927 | 11.180 | 129.840 |
| 30 | 9.865 | 130.893 | 14.042 | 194.273 |
| 35 | 12.147 | 187.015 | 17.026 | 273.387 |
| 40 | 14.547 | 254.905 | 20.118 | 367.752 |
| 45 | 17.054 | 335.119 | 23.310 | 477.881 |
| 49 | 19.132 | 408.510 | 25.928 | 577.648 |

Rồng: trần cấp theo loài và tiềm năng (D24.23). Thủ lĩnh: trần cấp 50, EXP chỉ từ nhiệm vụ và thành tựu (D24.24).

## 9. Kiểm tra nhịp 6 tháng (DIR.09–10)
Mô hình thô cho mỗi cửa sổ nhà chính n (từ lúc đạt cấp n đến khi nâng xong lên n+1): mọi công trình kinh tế ở cấp n, thu hoạch đủ; trong cửa sổ nâng 2 bậc cho 8 công trình (nông trại, mỏ vàng, xưởng gỗ, mỏ đá, kho, Học viện, tổ rồng, tinh thể từ cấp 11), tính cả công trình thứ hai. Chưa tính nghiên cứu, lai giống, khai thác, nhiệm vụ, PvE, PvP. Số dương là tài nguyên dư phải tiêu vào nghiên cứu/lai; số âm là người chơi chờ thêm để đủ tài nguyên.

| Nhà chính n | Cửa sổ | Thu nhập vàng | Tiêu công trình | Giá nhà chính | Dư vàng / ngưỡng | Dư gỗ / ngưỡng | Dư đá / ngưỡng | Thợ bận (2 thợ) |
|---:|---|---:|---:|---:|---:|---:|---:|---:|
| 5 | 1 giờ | 232 | 3.606 | 1.210 | -0,8× | -0,5× | -0,4× | 73% |
| 8 | 6 giờ | 2.292 | 8.295 | 2.790 | -0,7× | -0,4× | -0,3× | 56% |
| 10 | 24 giờ | 12.768 | 17.130 | 4.870 | -0,4× | -0,1× | -0,0× | 64% |
| 11 | 2 ngày | 30.144 | 49.110 | 6.420 | -0,9× | +0,3× | -0,6× | 72% |
| 12 | 3 ngày | 53.352 | 64.826 | 14.700 | -0,7× | +0,4× | -0,5× | 72% |
| 13 | 4 ngày | 83.904 | 85.570 | 34.600 | -0,7× | +0,4× | -0,5× | 72% |
| 15 | 6 ngày | 175.248 | 149.098 | 96.400 | -0,8× | +0,3× | -0,6× | 72% |
| 17 | 8 ngày | 325.440 | 259.788 | 179.000 | -0,7× | +0,4× | -0,5× | 72% |
| 18 | 14 ngày | 1.344.000 | 342.921 | 739.000 | +1,3× | +0,8× | -0,2× | 80% |
| 20 | 18 ngày | 2.406.240 | 597.505 | 1.320.000 | +1,3× | +0,8× | -0,2× | 80% |
| 22 | 22 ngày | 4.095.168 | 1.041.094 | 2.250.000 | +1,2× | +0,7× | -0,2× | 80% |
| 24 | 30 ngày | 7.776.000 | 1.814.002 | 4.280.000 | +1,4× | +0,8× | -0,2× | 80% |

Đọc bảng: cuối game phần dư trước nghiên cứu khoảng 1× ngưỡng bảo vệ, và nghiên cứu thời đại IV–V (15.000–200.000 mỗi nút cấp 1, ×1,5 mỗi cấp) đủ sức hút phần này. Giữa game (11–17) hơi thiếu vàng/đá: người chơi chờ thêm khoảng 1–2 ngày mỗi cấp hoặc bù bằng khai thác, nhiệm vụ, PvE. Thợ bận 70–80% thời gian cửa sổ, nên luôn có việc xếp hàng. Đây là mô hình thô; simulator đầy đủ (D24) vẫn cần chạy trước khi khóa cấu hình.
