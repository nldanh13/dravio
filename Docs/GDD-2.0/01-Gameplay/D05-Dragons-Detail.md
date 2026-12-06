# D05 — Rồng: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D05-Dragons.md](D05-Dragons.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D05.01–50 (đọc theo D01, D08, D09, D10 như ghi chú đầu D05) thành số liệu độ hiếm, cấp và EXP, chỉ số, năng lực công việc, trần đàn, thả rồng, rồng đại diện, trang bị, dữ liệu và kiểm thử. Số liệu kinh tế dùng [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md). Mọi con số là **baseline thử nghiệm** theo D24, cân chỉnh bằng mô phỏng và playtest.

---

## 1. Nguyên tắc cân bằng

| Nguyên tắc | Cách thể hiện bằng số | Quyết định |
|---|---|---|
| Độ hiếm không quyết định tuyệt đối | Chênh lệch chỉ số giữa Common và Primordial cùng cấp **tối đa 25%**; chênh lệch trần cấp **10 cấp** | D05.04 |
| Rồng phổ biến đầu tư tốt vẫn có giá trị | Common cấp tối đa (52) mạnh hơn Legendary cấp 40 | D05.04 |
| Cấp là trục đầu tư chính | Mỗi cấp +4% chỉ số nền; EXP theo D24.23 | D05.09 |
| Thức ăn là tài nguyên nuôi lớn | 1 thức ăn = 1 EXP | D05.10, D02.16 |

---

## 2. Độ hiếm (D05.03–05)

| Độ hiếm | Màu khung | Hệ số chỉ số | Trần cấp nền | Ô khảm trang bị tối đa | Tỷ lệ nền khi lai hai bố mẹ Common* |
|---|---|---:|---:|---:|---:|
| Common | Xám | 1,00 | 40 | 1 | 70% |
| Uncommon | Xanh lá | 1,04 | 42 | 1 | 22% |
| Rare | Xanh dương | 1,08 | 44 | 2 | 6,5% |
| Epic | Tím | 1,12 | 46 | 2 | 1,3% |
| Legendary | Cam | 1,16 | 48 | 3 | 0,2% |
| Mythic | Đỏ | 1,20 | 50 | 3 | 0% (chỉ qua tiến hóa, D08) |
| Primordial | Cầu vồng | 1,25 | 50 | 3 | 0% (điều kiện đặc biệt, D08.14) |

\* Tỷ lệ thực tế phụ thuộc độ hiếm và gen của bố mẹ, tính ở [D07 chi tiết](D07-Genetics-Detail.md). Nếu một nguồn trả tiền có kết quả ngẫu nhiên, phải công bố xác suất theo khu vực (GEN-REGION-COMPLIANCE).

---

## 3. Cấp và EXP (D05.09–10)

### 3.1 Trần cấp
`trần = trần_nền(độ hiếm) + 2 × số_lần_tiến_hóa_đã_làm + điều_chỉnh_tiềm_năng(−2…+2)`

| Ví dụ | Trần |
|---|---:|
| Common, chưa tiến hóa, tiềm năng trung bình | 40 |
| Common, tiến hóa 6 lần (3 nền + 3 mở rộng, IMP §3), tiềm năng tốt | 54 |
| Epic, tiến hóa 3 lần | 52 |
| Primordial, tiến hóa 6 lần, tiềm năng tốt | 64 |

### 3.2 EXP để lên cấp (D24.23)
`EXP(L → L+1) = floor(100 × L^1,35)`. Bảng đầy đủ ở [bảng số liệu gốc §8](../Appendix/NUMBERS_BASELINE.md).

| Lên cấp | EXP | Tổng từ cấp 1 | Thức ăn tương đương | Giờ sản lượng nông trại cùng giai đoạn |
|---|---:|---:|---:|---|
| 1 → 2 | 100 | 100 | 100 | Lần cho ăn đầu ở tân thủ lên cấp 2 ngay, ngoại lệ một lần (D20.09) |
| 4 → 5 | 649 | 1.443 | 1.443 | ~6 giờ (nông trại cấp 3) |
| 9 → 10 | 1.941 | 8.424 | 8.424 | ~24 giờ (cấp 5) |
| 19 → 20 | 5.324 | 45.734 | 45.734 | ~29 giờ (2 nông trại cấp 10) |
| 29 → 30 | 9.424 | 121.028 | 121.028 | ~33 giờ (2 nông trại cấp 15) |
| 39 → 40 | 14.058 | 240.358 | 240.358 | ~40 giờ (2 nông trại cấp 18) |
| 49 → 50 | 19.132 | 408.510 | 408.510 | ~21 giờ (2 nông trại cấp 25) |

### 3.3 Nguồn EXP
| Nguồn | EXP | Ghi chú |
|---|---|---|
| Cho ăn | 1 EXP mỗi 1 thức ăn | Khi đã no (D06), thức ăn vẫn nhận làm "bồi dưỡng", chỉ cho EXP |
| Chiến đấu thắng | 30 × cấp vùng hoặc đối thủ, mỗi rồng tham gia | Đề xuất, theo D13 |
| Hỗ trợ xây, sản xuất | 10 EXP mỗi giờ làm việc | Theo D04, D11 |
| Khai thác, khám phá | 15 EXP mỗi giờ | D11, D15 |
| Huấn luyện | Không cho EXP trực tiếp; phục vụ học, thức tỉnh kỹ năng (D10) | |
| Giao lưu với thủ lĩnh | 0 | D01.20 |
| EXP dư ở trần cấp | Không tích lũy | Giống D01.25 |

---

## 4. Chỉ số (D05.11–13)

### 4.1 Công thức
```
chỉ_số(L) = nền_vai_trò × (1 + 0,04 × (L − 1)) × hệ_số_độ_hiếm × hệ_số_gen(0,90…1,10) + điểm_phân_bổ
```

### 4.2 Nền theo vai trò chính (cấp 1, Common, gen trung bình)
| Vai trò | Máu | Tấn công | Phòng thủ | Tốc độ |
|---|---:|---:|---:|---:|
| Tấn công | 400 | 60 | 25 | 12 |
| Phòng thủ | 600 | 35 | 45 | 9 |
| Hỗ trợ | 450 | 40 | 30 | 11 |
| Khám phá | 420 | 40 | 28 | 14 |
| Sản xuất | 420 | 35 | 30 | 10 |

Công thức sát thương theo D24.33, khắc chế nguyên tố theo D24.34 ([D09 chi tiết §2](D09-Elements-Detail.md)); D09.40 giới hạn nguyên tố chỉ bổ trợ chiến đấu.

### 4.3 Ví dụ so sánh
| Rồng | Cấp | Tấn công |
|---|---:|---:|
| Common vai trò Tấn công | 40 | 60 × 2,56 × 1,00 = 154 |
| Common, đã tiến hóa 6 lần | 52 | 60 × 3,04 = 182 |
| Legendary | 40 | 60 × 2,56 × 1,16 = 178 |
| Legendary | 48 | 60 × 2,88 × 1,16 = 200 |
| Primordial | 64 | 60 × 3,52 × 1,25 = 264 |

### 4.4 Điểm phân bổ
- Nhận **1 điểm mỗi cấp** từ cấp 2. Mỗi điểm cộng: máu +8, tấn công +1,2, phòng thủ +0,9 hoặc tốc độ +0,25.
- Reset (D05.13): lần đầu miễn phí; các lần sau 100 kim cương, hoặc 1 "Lọ quên lãng" (vật phẩm nhận từ sự kiện, thành tựu). Reset chỉ trả lại điểm đã phân bổ thủ công.

---

## 5. Năng lực công việc (D05.14–17)

Mỗi rồng có 4 năng lực, đánh giá 1–5 sao, do loài, gen và vai trò quyết định. Không phụ thuộc nguyên tố (D09.32–33).

| Sao | Hỗ trợ xây (D04) | Hỗ trợ sản xuất (D11) | Sức tải khai thác | Tốc độ khai thác |
|---:|---:|---:|---:|---:|
| 1 | +10% | +10% | 40 | ×1,0 |
| 2 | +15% | +20% | 60 | ×1,15 |
| 3 | +20% | +30% | 80 | ×1,3 |
| 4 | +25% | +40% | 100 | ×1,45 |
| 5 | +30% | +50% | 120 | ×1,6 |

Hỗ trợ xây có trần +30% (D24.07). Hỗ trợ sản xuất +50% cộng với nghiên cứu (tối đa +30%) và sự kiện, tổng không vượt +100% (D24.15).

- Sức tải là **đơn vị hàng mỗi cấp rồng**: tổng sức tải = giá trị bảng × cấp. Ví dụ rồng 4 sao cấp 20 chở 2.000 đơn vị ([D11 chi tiết §4](D11-Economy-Detail.md)).
- Tiêu năng lượng khi làm việc: xây 6/giờ, sản xuất 5/giờ, khai thác 8/giờ, chiến đấu 12/giờ (khung 5–12 của D24.20; D06 chi tiết).
- Một nhiệm vụ chủ động mỗi lúc (D05.15).

---

## 6. Sức chứa đàn (ROSTER_V1)

| HQ | Hoạt động | Tổng sở hữu | Bảo tồn khi đàn hoạt động đầy |
|---:|---:|---:|---:|
| 1 | 4 | 12 | 8 |
| 3 | 6 | 24 | 18 |
| 5 | 10 | 50 | 40 |
| 8 | 13 | 80 | 67 |
| 10 | 16 | 120 | 104 |
| 13 | 20 | 180 | 160 |
| 15 | 23 | 250 | 227 |
| 18 | 28 | 400 | 372 |
| 20 | 31 | 550 | 519 |
| 23 | 35 | 750 | 715 |
| 25 | 40 | 1000 | 960 |

Active tính cả rồng đi xa; owned gồm active + preserved; trứng riêng, pending hatch reserve owned slot. Không dùng trần 40 làm trần sở hữu. Bảo tồn không tạo food/XP/recovery/production. Chi tiết [ROSTER_V1](D05-Dragon-Roster-Preservation.md).

## 7. Thả rồng về tự nhiên (D05.18 cải tiến)

`nhận = hệ_số_tuổi × cấp × (20 thức ăn + 10 vàng) × hệ_số_thời_đại`

| Giai đoạn tuổi (D06) | Hệ số tuổi |
|---|---:|
| Non | 0,5 |
| Thiếu niên | 0,8 |
| Trưởng thành, già | 1,0 |

Hệ số thời đại: I 1; II 2; III 4,5; IV 17; V 53 (giống chướng ngại, D03 chi tiết). Ví dụ: rồng trưởng thành cấp 20 ở thời đại III nhận 1.800 thức ăn và 900 vàng, thấp hơn nhiều so với chi phí lai trung bình (D07 chi tiết), nên không thành vòng farm.
Thêm 1 vật phẩm nhỏ ngẫu nhiên từ danh sách cố định (ví dụ tăng tốc 5 phút) với rồng từ Rare trở lên. Không hoàn kim cương, Tinh hoa Tiến hóa hay sách kỹ năng đã dùng; trang bị trả về túi. Tối đa **20 lần thả có thưởng mỗi ngày**; sau đó vẫn thả được nhưng không nhận gì (D24.43).

## 8. Rồng đại diện (D05.29–31)
| Thông số | Giá trị |
|---|---|
| Số lượng | 1 |
| Đổi | Thời gian chờ 24 giờ, không điều kiện khác |
| Lợi ích | Hiện trên hồ sơ và khung avatar; được đi cạnh thủ lĩnh khi dạo đảo. Không chỉ số, không EXP thêm |

---

## 9. Trang bị (D05.32–40)

### 9.1 Ô trang bị (D19.07)
| Ô | Mở khi rồng đạt cấp | Chỉ số chính |
|---|---:|---|
| Công (sừng, bọc vuốt) | 5 | Tấn công |
| Thủ (giáp vảy) | 15 | Phòng thủ hoặc máu |
| Hỗ trợ (vòng cổ) | 25 | Tốc độ hoặc một năng lực công việc |

Tối đa 3 ô; từng loài có tương thích riêng. Trang bị không hiện trên mô hình 3D (D05.38). Không có độ bền (D05.36, D19).

### 9.2 Độ hiếm trang bị
| Độ hiếm | Chỉ số chính cấp +0 (ô Công) | Số dòng phụ | Ô khảm |
|---|---:|---:|---:|
| Common | +8 tấn công | 0 | 0 |
| Uncommon | +11 | 1 | 0 |
| Rare | +15 | 1 | 1 |
| Epic | +20 | 2 | 1 |
| Legendary | +26 | 2 | 2 |
| Mythic | +33 | 3 | 2 |
| Primordial | +41 | 3 | 3 |

Số ô khảm thực tế = min(ô của trang bị, ô tối đa theo độ hiếm của rồng §2).

### 9.3 Cường hóa (D05.34–35, D24.31)
| Bậc | Tỷ lệ lần đầu | Thất bại tối đa trước khi chắc chắn | Các lần thử | Chỉ số chính mỗi bậc | Chi phí (vàng × hệ số thời đại; đá cường hóa) |
|---|---:|---:|---|---:|---|
| +1 → +5 | 100% | 0 | 100% | +6% | 200 × bậc; 1 |
| +6 | 90% | 1 | 90 → 100% | +8% | 1.500; 2 |
| +7 | 80% | 1 | 80 → 100% | +8% | 2.000; 3 |
| +8 | 70% | 2 | 70 → 85 → 100% | +8% | 2.500; 4 |
| +9 | 60% | 2 | 60 → 80 → 100% | +10% | 3.000; 5 |
| +10 | 50% | 3 | 50 → 67 → 83 → 100% | +10% | 4.000; 6 |

- Bậc tối đa +10. Mỗi lần thất bại tăng đều tỷ lệ đến 100% ở lần thử cuối; bảo hộ gắn với món trang bị và bậc đích.
- Không bao giờ tụt bậc hay vỡ trang bị (D19.14).
- Số lần thử kỳ vọng từ +5 lên +10: 1,1 + 1,2 + 1,35 + 1,48 + 1,69 ≈ 6,8; tối đa 14.
- Nâng độ hiếm trang bị: dùng 3 trang bị cùng ô và cùng độ hiếm → 1 trang bị độ hiếm cao hơn. Giữ bậc cường hóa cao nhất trong 3 cái.
- Khảm: ngọc +2% đến +8% một chỉ số; tháo ngọc miễn phí.

### 9.4 Chuyển và preset (D05.37–40)
- Chuyển trang bị giữa rồng: miễn phí khi ở đảo; giữ cường hóa và khảm; kiểm tra cấp và ô.
- Preset trang bị: 3 preset mỗi rồng; 1 preset hoạt động; một vật phẩm không dùng cho 2 rồng cùng lúc. Đổi preset khi rồng đang làm nhiệm vụ: cho phép, trừ khi đang trong trận.

---

## 10. Danh hiệu và hồ sơ rồng (D05.48–50)
| Tab hồ sơ | Nội dung |
|---|---|
| Tổng quan | Tên, loài, độ hiếm, cấp/EXP, tuổi, vai trò, trạng thái, nhiệm vụ hiện tại |
| Chỉ số | 4 chỉ số chiến đấu, 4 năng lực công việc, điểm phân bổ |
| Nguyên tố, gen | Theo D07, D09 |
| Trang bị, kỹ năng | Theo §9 và D10 |
| Lịch sử, phả hệ | 3 đời trước và sau; tối đa 20 mốc quan trọng |

Danh hiệu rồng (ví dụ "Cựu binh 100 trận"): một danh hiệu hiển thị; lợi ích nếu có tối đa +2% một năng lực công việc, không cộng chỉ số chiến đấu (D05.48, đề xuất).

## 11. Dữ liệu
| Bảng | Cột chính |
|---|---|
| `dragon` | dragon_id, player_id, species_id, name, rarity, role, level, exp, born_at, evo_count, evo_extra_bought, potential_adj, alloc (json), active_task_id, released_at |
| `dragon_aptitude` | dragon_id, build, produce, carry, mine (1–5) |
| `equipment` | item_id, player_id, slot, rarity, enhance, pity_pct, substats (json), sockets (json), equipped_dragon_id |
| `equip_preset` | dragon_id, preset_idx, items (json), active |
| `representative` | player_id, dragon_id, changed_at |

## 12. Trường hợp biên
1. **Tiến hóa làm tăng trần cấp khi đang đủ EXP dư**: EXP dư không tích lũy (§3.3), nên tiến hóa chỉ mở chỗ cho EXP mới.
2. **Hạ trần do đổi cấu hình**: giữ cấp hiện có, chỉ chặn lên thêm.
3. **Thả rồng đang mặc trang bị**: tự tháo về túi (D05.18 cải tiến).
4. **Cường hóa khi mất mạng**: kết quả quay theo `request_id`; gửi lại nhận cùng kết quả, không quay lại.
5. **Rồng đại diện bị thả**: không cho thả rồng đại diện (D05.18).

## 13. Kiểm thử chấp nhận
- Chênh lệch chỉ số cùng cấp giữa Common và Primordial đúng 25%.
- EXP đúng công thức; ở trần thì EXP không tăng.
- Rồng 3 sao hỗ trợ xây tăng tốc đúng 20%; không rồng nào vượt +30%.
- Cường hóa +8 thất bại hai lần thì lần ba chắc chắn; không bao giờ tụt bậc; không vượt +10.
- Thả rồng trả đúng công thức, không hoàn kim cương.
- Đổi đại diện trước 24 giờ bị từ chối.
