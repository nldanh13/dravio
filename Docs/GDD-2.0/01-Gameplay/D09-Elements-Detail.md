# D09 — Nguyên tố: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D09-Elements.md](D09-Elements.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D09.01–50 và cải tiến "ký ức nguyên tố" thành ma trận khắc chế, cách chia sát thương theo thành phần, affinity, ngân sách, thành thạo, kháng, trạng thái, phản ứng, giới hạn, dữ liệu và kiểm thử. Nguyên tố **chỉ** tác động trong chiến đấu (D09.31–35, D09.40). Mọi con số là **baseline thử nghiệm** theo D09, D13 và D24, cân chỉnh bằng mô phỏng và playtest.

---

## 1. Ma trận khắc chế (D09.22–23)

Bảy nguyên tố tự nhiên xếp thành vòng: **Hỏa → Mộc → Thổ → Lôi → Thủy → Băng → Phong → (về Hỏa)**. Mỗi nguyên tố khắc nguyên tố **đứng sau 1 bước và 3 bước**, và bị hai nguyên tố đứng trước 1 bước và 3 bước khắc. Quang và Ám khắc lẫn nhau, trung lập với 7 nguyên tố còn lại.

| Tấn công \ Phòng thủ | Hỏa | Mộc | Thổ | Lôi | Thủy | Băng | Phong | Quang | Ám |
|---|---|---|---|---|---|---|---|---|---|
| **Hỏa** | · | ▲ | · | ▲ | ▼ | · | ▼ | · | · |
| **Mộc** | ▼ | · | ▲ | · | ▲ | ▼ | · | · | · |
| **Thổ** | · | ▼ | · | ▲ | · | ▲ | ▼ | · | · |
| **Lôi** | ▼ | · | ▼ | · | ▲ | · | ▲ | · | · |
| **Thủy** | ▲ | ▼ | · | ▼ | · | ▲ | · | · | · |
| **Băng** | · | ▲ | ▼ | · | ▼ | · | ▲ | · | · |
| **Phong** | ▲ | · | ▲ | ▼ | · | ▼ | · | · | · |
| **Quang** | · | · | · | · | · | · | · | · | ▲ |
| **Ám** | · | · | · | · | · | · | · | ▲ | · |

▲ khắc: ×1,20 · ▼ bị khắc: ×0,80 · trung lập: ×1,00 (khung 0,8–1,2 của D24.34). Mỗi nguyên tố tự nhiên khắc 2, bị khắc bởi 2, trung lập với 4, nên không nguyên tố nào vượt trội. Quang và Ám không mạnh hơn mặc định (D09.02).

Ví dụ lý do hình ảnh: Hỏa đốt Mộc; Mộc hút Thủy và xuyên Thổ; Thổ cách điện Lôi; Lôi dẫn qua Thủy; Thủy làm tan Băng; Băng làm Mộc chết cóng; Phong phong hóa Thổ và thổi tắt Hỏa.

---

## 2. Chia sát thương theo thành phần (D09.22, D09.41–44)

```
sát_thương_nền = max(1, round(ATK × hệ_số_kỹ_năng × 100 / (100 + DEF)))   trước chí mạng (D24.33)
sát_thương = phần_trung_tính (60%) + phần_nguyên_tố (40%)
phần_nguyên_tố chia cho tối đa 2 nguyên tố kích hoạt trong đòn:
   chủ đạo: tỷ trọng = affinity_chủ_đạo / (affinity_chủ_đạo + affinity_phụ_kích_hoạt), tối thiểu 50%
   1 nguyên tố phụ: phụ có affinity cao nhất trong các phụ đủ điều kiện kích hoạt của kỹ năng/đòn
mỗi thành phần × hệ số khắc chế (§1) × (1 − kháng_hiệu_dụng) × (1 + thưởng_thành_thạo)
```

**Ví dụ**: rồng Hỏa (affinity 80) với phụ Phong (40) đánh rồng Mộc chủ đạo. Sát thương nền 1.000.
| Thành phần | Tỷ trọng | Nền | Khắc chế | Kết quả |
|---|---:|---:|---:|---:|
| Trung tính | 60% | 600 | ×1,00 | 600 |
| Hỏa | 40% × 2/3 | 267 | ×1,20 | 320 |
| Phong | 40% × 1/3 | 133 | ×1,00 | 133 |
| **Tổng** | | | | **1.053** (+5,3%) |

Khắc chế toàn phần tối đa chỉ tạo +8% tổng sát thương (40% × 20%), nên đội hình và cấp vẫn quan trọng hơn chọn đúng nguyên tố.

---

## 3. Affinity và ngân sách (D09.11–21)

| Thông số | Giá trị |
|---|---|
| Affinity mỗi nguyên tố | 0–100 |
| Chủ đạo | 60–100, luôn cao nhất lúc nở; sau đó vẫn là chủ đạo dù phụ có tăng (D09.07) |
| Phụ | 10–80 |
| Số nguyên tố | 1 chủ đạo + tối đa 2 phụ (D09.05, DIR.06) |

**Ngân sách affinity tổng** theo độ hiếm:
| Common | Uncommon | Rare | Epic | Legendary | Mythic | Primordial |
|---:|---:|---:|---:|---:|---:|---:|
| 120 | 140 | 160 | 180 | 200 | 220 | 240 |
Ví dụ: Common chủ đạo Mộc 80 + phụ Thổ 40 = 120. Rồng nhiều nguyên tố thì mỗi nguyên tố có affinity thấp hơn; rồng ít nguyên tố thì chuyên sâu hơn.

---

## 4. Thành thạo (D09.13–17)

| Bậc | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| EXP nguyên tố để lên bậc này | | 100 | 400 | 900 | 1.600 | 2.500 | 3.600 | 4.900 | 6.400 | 8.100 | 10.000 |
| Thưởng thành thạo cho thành phần nguyên tố | 0% | +2% | +4% | +6% | +8% | +10% | +12% | +14% | +16% | +18% | +20% |

- EXP nguyên tố chỉ cho nguyên tố **thực sự tham gia** đòn trong trận: 10 EXP mỗi trận thắng, 4 EXP mỗi trận thua; huấn luyện D13 có thể cho thêm.
- Trần cá thể: bậc 6 + 1 mỗi lần tiến hóa (tối đa 10).
- Không thừa hưởng từ bố mẹ, không tích lũy dư ở trần.
- **Ký ức nguyên tố** khi mất: `ký_ức = max(ký_ức_cũ, làm_tròn_xuống(EXP_lúc_mất × 0,5))`; nhận lại thì bắt đầu từ ký ức (IMP §10).

---

## 5. Kháng và xuyên (D09.24–25)

| Thông số | Giá trị |
|---|---|
| Kháng nền với cả 9 nguyên tố | 0% |
| Sở hữu nguyên tố X | +10% kháng X (chủ đạo +15%) |
| Trang bị, ngọc khảm, kỹ năng | Cộng thêm theo cấu hình |
| Kháng hiệu lực mỗi nguyên tố | 0–60% (D24.34); không có miễn nhiễm mặc định |
| Xuyên kháng | Trừ thẳng vào kháng của thành phần đó; trần 20% và không làm kháng xuống dưới 0 (xuyên không vượt kháng, D24.34) |

---

## 6. Trạng thái và phản ứng (D09.26–30)

| Nguyên tố | Trạng thái | Hiệu ứng | Thời gian | Tỷ lệ gây trên đòn có thành phần nguyên tố |
|---|---|---|---|---:|
| Hỏa | Bỏng | Mất 2% máu tối đa mỗi giây | 3 giây | 15% |
| Thủy | Ướt | Tốc độ −10% | 4 giây | 20% |
| Mộc | Trói | Không di chuyển, vẫn đánh được | 1 giây | 10% |
| Thổ | Nặng nề | Tốc độ −20% | 2 giây | 12% |
| Phong | Đẩy lùi | Lùi 1 ô | Tức thời | 12% |
| Lôi | Tê | Ngắt kỹ năng đang vận | Tức thời | 10% |
| Băng | Lạnh | Tốc độ đánh −25% | 3 giây | 15% |
| Quang | Chói | Tỷ lệ trượt +15% | 3 giây | 12% |
| Ám | Suy yếu | Tấn công −10% | 4 giây | 12% |

- Cùng trạng thái trên một mục tiêu: **làm mới thời gian**, không cộng cường độ.
- Mỗi rồng gây tối đa 1 trạng thái mỗi 3 giây (thời gian chờ nội bộ).

| Phản ứng | Điều kiện | Hiệu quả |
|---|---|---|
| Điện giật | Lôi đánh mục tiêu đang Ướt | Thành phần Lôi ×1,30 |
| Đóng băng | Băng đánh mục tiêu đang Ướt | Không hành động 1 giây; xóa Ướt |
| Bùng cháy | Phong đánh mục tiêu đang Bỏng | Bỏng lan sang 1 mục tiêu gần |
| Bùn lầy | Thủy đánh mục tiêu đang Nặng nề | Thời gian Nặng nề +2 giây |
| Hư không | Quang đánh mục tiêu đang Suy yếu (hoặc Ám đánh mục tiêu đang Chói) | Xóa trạng thái, thành phần đó ×1,20 |

Mỗi mục tiêu chịu tối đa 1 phản ứng mỗi 2 giây; không chuỗi phản ứng (D09.29). Khống chế cứng (Đóng băng, Trói) trên một mục tiêu cộng lại tối đa 3 giây trong mỗi cửa sổ 10 giây (D24.35).

**Thanh tẩy** (D09.30): xóa 1 trạng thái có hại; không hồi máu, không miễn nhiễm sau đó.

---

## 7. Hiệp đồng đội (D09.28)
| Số rồng trong đội cùng chủ đạo | Thưởng |
|---:|---|
| 2 | +3% thành phần nguyên tố đó cho các rồng này |
| 3 | +5% |
| 4–5 | +6% (trần) |
Không tạo nguyên tố mới, không cộng cho rồng khác chủ đạo.

---

## 8. Dữ liệu
| Bảng | Cột chính |
|---|---|
| `element_def` | element_id (9 giá trị), counters (json), status_id |
| `dragon_element` | dragon_id, element_id, is_primary, affinity, mastery_exp, mastery_cap, memory_exp |
| `status_def`, `reaction_def` | id, tham số |
Cache chỉ số chiến đấu tổng hợp của từng rồng, chỉ tính lại khi nguyên tố, cấp, trang bị hay tiến hóa thay đổi.

## 9. Kiểm thử chấp nhận
- Ma trận: mỗi nguyên tố tự nhiên khắc đúng 2, bị khắc đúng 2; Quang–Ám khắc lẫn nhau.
- Khắc chế toàn phần không làm tổng sát thương tăng quá 10%.
- Mỗi đòn tối đa 2 thành phần nguyên tố.
- Kháng không vượt 60%; xuyên không vượt 20% và không làm kháng âm.
- Khống chế cứng không quá 3 giây trong cửa sổ 10 giây.
- Mất rồi nhận lại nguyên tố nhiều lần: thành thạo không vượt quá mức trước khi mất (ký ức chỉ lấy max).
- Nguyên tố không đổi bất kỳ chỉ số sản xuất, xây dựng, sinh học hay khai thác nào.

### Gợi ý phản ứng ở S41
Đối chiếu elements.status_id và element_rules.reactions với danh sách đòn có thành phần nguyên tố hợp lệ của đội đã chọn. Gợi ý khả năng (không bảo đảm): Thủy gây Ướt → Lôi/Băng, Hỏa gây Bỏng → Phong, Thổ gây Nặng nề → Thủy, Ám gây Suy yếu → Quang, Quang gây Chói → Ám. Không đoán thứ tự chắc chắn, không dùng raw rarity/gen hoặc thêm manual skill. Giữ 60/40, proc/status duration, 1 phản ứng/target/2s, 1 status/dragon/3s, no chains và CC cap; nếu prototype chưa thực hiện reaction, đánh dấu chưa hỗ trợ. Chi tiết hiển thị điều kiện và skill/đòn được phép, không giả xác suất kích hoạt. Đo theo S41/S43 trong Game Feel, không tự đổi combat logic.
