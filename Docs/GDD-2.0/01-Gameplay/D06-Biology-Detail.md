# D06 — Sinh học: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D06-Biology.md](D06-Biology.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D06.01–50 và cải tiến "sinh học tối giản" (máy chủ chỉ lưu no, năng lượng, sức khỏe) thành thang đo, tốc độ, ngưỡng, vòng đời, ma trận hoạt động theo tuổi, ngày đêm, công thức tính lười và kiểm thử. Số liệu kinh tế dùng [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md). Mọi con số là **baseline thử nghiệm** theo D24, cân chỉnh bằng mô phỏng và playtest.

---

## 1. Ba chỉ số máy chủ lưu

| Chỉ số | Thang | Giảm khi | Hồi khi | Hậu quả |
|---|---|---|---|---|
| No | 0–100 | Theo thời gian, nhanh hơn khi làm việc | Cho ăn | §2 |
| Năng lượng | 0–100 | Làm việc, chiến đấu | Nghỉ, ngủ | §3 |
| Sức khỏe | 0–100 | Chỉ khi đói nặng | Tự hồi khi no ≥ 50 | §4 |

Tâm trạng, tính cách và quan hệ không lưu dưới dạng chỉ số và không có hậu quả gameplay (IMP §9, D06.14–16).

---

## 2. No và cho ăn (D06.05–09)

### 2.1 Tốc độ giảm (D24.19)
| Cỡ loài | Nghỉ, rảnh | Đang làm việc | Mỗi ngày (rảnh / làm cả ngày) |
|---|---:|---:|---:|
| Nhỏ | 1/giờ | 2/giờ | 24 / 48 |
| Vừa | 1/giờ | 3/giờ | 24 / 72 |
| Lớn | 1/giờ | 4/giờ | 24 / 96 |
Rồng đang tiến hóa: đóng băng, không giảm (D08.28–29).

### 2.2 Giá cho ăn (D24.21)
| Tuổi | Thức ăn cho 1 điểm no |
|---|---:|
| Non | 1 |
| Thiếu niên | 2 |
| Trưởng thành | 3 |
Loài có thể chỉnh ±1 theo cấu hình. Mỗi thức ăn cũng cho **1 EXP** ([D05 chi tiết §3.3](D05-Dragons-Detail.md)), kể cả khi đã no (bồi dưỡng).

| Rồng trưởng thành | Thức ăn mỗi ngày (rảnh) | Thức ăn mỗi ngày (làm cả ngày) |
|---|---:|---:|
| Nhỏ | 72 | 144 |
| Vừa | 72 | 216 |
| Lớn | 72 | 288 |

**Ngân sách cả đàn** (đàn cỡ vừa, trưởng thành, nửa thời gian làm việc: 144 thức ăn/rồng/ngày):
| Nhà chính | Trần rồng | Thức ăn duy trì/ngày | Sản lượng nông trại/ngày (cấp bằng nhà chính) | Tỷ lệ |
|---:|---:|---:|---:|---:|
| 1 | 4 | 576 | 4.320 | 13% |
| 5 | 10 | 1.440 | 8.350 | 17% |
| 10 | 16 | 2.300 | 38.300 (2 nông trại) | 6% |
| 18 | 28 | 4.030 | 144.000 | 3% |
| 25 | 40 | 5.760 | 459.000 | 1% |

Với D24.21, duy trì đàn rẻ; gần như toàn bộ thức ăn dành cho bồi dưỡng EXP (D05 chi tiết §3.2), lai giống và nghiên cứu. Rủi ro: thức ăn mất vai trò "eo hẹp" và nông trại #2 ít quan trọng. D24.21 đã ghi "cân với farm trước release": đề xuất mô phỏng lại khi có số liệu bồi dưỡng EXP thực tế, không tự đổi ở đây.

### 2.3 Ngưỡng đói (D06.08, D24.18)
| No | Trạng thái | Hiệu quả công việc | Nhận nhiệm vụ mới | Khác |
|---|---|---:|---|---|
| 25–100 | Bình thường | 100% | Có | Sức khỏe tự hồi khi ≥ 50 |
| 10–24 | Đói | 50% | Không | Biểu tượng trên đầu; tự dừng nhiệm vụ sau khi xong phần đang làm |
| 0–9 | Bảo tồn | 0% | Không | Ngủ; sức khỏe −1/giờ, không dưới 30; **không chết** |

### 2.4 Tự cho ăn (D06.07, D06.40, D24.19)
| Thiết lập | Mặc định |
|---|---|
| Bật/tắt | Bật |
| Cho ăn khi no dưới | 25 |
| Cho ăn đến | 75 |
| Dự trữ không đụng tới | 20% ngưỡng bảo vệ thức ăn |
| Khi thiếu: thứ tự ưu tiên | Bảo tồn → đói → đang làm nhiệm vụ → rồng non → còn lại |
| Không bao giờ đụng | Thức ăn đang giữ chỗ cho hàng chờ (D11) |

Bồi dưỡng EXP (cho ăn khi đã no) **luôn thủ công**, không tự động.

---

## 3. Năng lượng (D06.10–13)

| Hoạt động | Năng lượng |
|---|---:|
| Hỗ trợ sản xuất | −5/giờ |
| Hỗ trợ xây | −6/giờ |
| Khai thác, khám phá | −8/giờ |
| Viễn chinh chiến đấu, phòng thủ đang trong trận | −12/giờ |
| Nghỉ hoặc ngủ | +15/giờ |
Khung 5–12 điểm/giờ khi làm việc và hồi 15/giờ theo D24.20. Ban đêm chỉ đổi hoạt ảnh nghỉ thành ngủ, không đổi tốc độ hồi.

| Năng lượng | Hành vi |
|---|---|
| < 20 | Mệt (D24.18): dừng việc, đi nghỉ; tự luân chuyển rồng khác vào nếu bật (D04, D11) |
| < 40 vào ban đêm | Đi ngủ |
| ≥ 60 | Đủ điều kiện được tự luân chuyển vào việc |
| 100 | Tự thức dậy |

Ví dụ: rồng hỗ trợ xây từ 100 năng lượng làm được 13 giờ 20 phút (xuống 20); sau đó nghỉ 5 giờ 20 phút để lên 100.

Đánh thức thủ công: rồng có năng lượng ≥ 40 làm việc ngay; dưới 40 thì làm với hiệu quả 75% (D06.11).

---

## 4. Sức khỏe (D06.09)

| Thông số | Giá trị |
|---|---|
| Giảm | −1/giờ khi ở trạng thái bảo tồn; dừng ở 30 |
| Hồi | +5/giờ khi no ≥ 50 và đang nghỉ |
| < 40 | Sức khỏe thấp (D24.18): không đi viễn chinh chiến đấu (D13) |
| < 30 | Không thể xảy ra |
| Liên hệ HP chiến đấu | Không có (D06.09). HP chiến đấu hồi theo D13 |

---

## 5. Vòng đời (D06.26–34)

### 5.1 Thời gian các giai đoạn (D24.22)
| Cỡ loài | Trứng (ấp) | Non → thiếu niên | Thiếu niên → trưởng thành | Tổng đến trưởng thành |
|---|---|---|---|---|
| Nhỏ | Theo [D07 chi tiết](D07-Genetics-Detail.md) | 1 giờ 30 phút | 9 giờ | 10 giờ 30 phút |
| Vừa | | 2 giờ | 12 giờ | 14 giờ |
| Lớn | | 3 giờ | 18 giờ | 21 giờ |
Mốc gốc 2 giờ và 12 giờ theo D24.22; cỡ loài và gen chỉnh trong khoảng ×0,75 đến ×1,5. Rồng Mộc tân thủ thuộc cỡ nhỏ.

**Tăng tốc lớn lên** (D06.29): tổng tối đa −50%, cộng dồn: no ≥ 75 suốt giai đoạn −10%; nghiên cứu Rồng −15%; vật phẩm **Xúc tác tăng trưởng** (ITM_087, không phải thức ăn; mỗi lần giảm tối đa 30 phút, tổng xúc tác tối đa 25% thời gian gốc giai đoạn; nhận từ nhiệm vụ). Tổng mọi giảm tối đa 50%; không bỏ qua giai đoạn, không đổi no hay EXP, không tiêu vật phẩm nếu không có hiệu lực.

### 5.2 Hoạt động theo tuổi
| Hoạt động | Non | Thiếu niên | Trưởng thành |
|---|---|---|---|
| Hỗ trợ sản xuất | 50% hiệu quả | 75% | 100% |
| Hỗ trợ xây | Không (trừ nông trại tân thủ, D02.09) | 75% | 100% |
| Khai thác, khám phá | Không | Vùng gần, 75% | 100% |
| Chiến đấu, phòng thủ | Không | 75% chỉ số | 100% |
| Lai tạo | Không | Không | Có (D07.20) |
| Tiến hóa | Theo nhánh (D08.05) | Theo nhánh | Theo nhánh |

Sau trưởng thành, tuổi vẫn tăng để hiển thị, không có giai đoạn già, không suy giảm (D06.27–28).

---

## 6. Ngày đêm (D06.46–50)

| Thông số | Giá trị |
|---|---|
| Chu kỳ | 120 phút thực, đồng bộ toàn cầu theo giờ máy chủ (12 chu kỳ mỗi ngày) |
| Ban ngày | 75 phút (phút 0–75 của chu kỳ) |
| Hoàng hôn | 10 phút |
| Ban đêm | 25 phút |
| Bình minh | 10 phút |
| Ảnh hưởng | Rồng năng lượng < 40 đi ngủ ban đêm; sản xuất, chiến đấu không đổi |

---

## 7. Quan hệ xã hội (D06.21–23)

| Loại | Hình thành | Tối đa mỗi rồng |
|---|---|---:|
| Bố mẹ, con | Khi nở (D07) | Không giới hạn (là phả hệ) |
| Cùng ổ | Nở cùng lần lai | |
| Bạn đời | Đã lai với nhau ≥ 1 lần | 3 |
| Bạn | Cùng làm một công trình hoặc chuyến ≥ 24 giờ tích lũy | 5 |

Chỉ dùng để Unity chọn hành vi (đi cùng, chơi đùa). Không có hiệu ứng chỉ số.

---

## 8. Tính lười trên máy chủ

```
function evaluate(dragon, now):
  t = dragon.last_evaluated_at
  for mỗi đoạn [t, t_next) không đổi hoạt động/ngày đêm:      # đoạn đổi khi: hết năng lượng, đến ngưỡng no, đổi ngày/đêm, có lệnh
     no -= tốc_độ_no × giờ;  năng_lượng ± tốc_độ × giờ;  sức_khỏe theo §4
     nếu chạm ngưỡng (§2.3, §3): chốt thời điểm, đổi hoạt động, bắt đầu đoạn mới
     nếu bật tự cho ăn và no < 25: trừ kho tại thời điểm đó (trong giới hạn dự trữ)
  dragon.last_evaluated_at = now
```
- Chạy khi người chơi mở game, khi có lệnh liên quan, và trước khi tính sản lượng có rồng hỗ trợ.
- Vắng 7 ngày, 40 rồng: khoảng 40 × (số lần chạm ngưỡng) đoạn, thường < 2.000 phép tính. Không cần tác vụ định kỳ.

## 9. Dữ liệu
| Bảng | Cột chính |
|---|---|
| `dragon_bio` | dragon_id, fullness, energy, health, activity, last_evaluated_at, stage, stage_started_at, growth_boost_s |
| `care_policy` | player_id, auto_feed (bool), feed_below, feed_to, reserve_pct |
| `dragon_relation` | dragon_id, other_id, type, formed_at |

## 10. Trường hợp biên
1. **Kho thức ăn về 0 lúc offline**: các rồng lần lượt xuống "bảo tồn", không chết; vào lại thấy thông báo gộp một dòng.
2. **Tự cho ăn và hàng chờ cùng cần thức ăn**: hàng chờ đã giữ chỗ nên không bị đụng.
3. **Rồng đang tiến hóa**: đóng băng no, năng lượng, tuổi; không tính bù (D08.28–29).
4. **Đổi chu kỳ ngày đêm giữa lúc đang ngủ**: rồng ngủ tiếp đến khi năng lượng đạt 100.
5. **Bị cướp mất thức ăn vượt ngưỡng**: tự cho ăn tính lại từ thời điểm trận.

## 11. Kiểm thử chấp nhận
- Vắng 7 ngày với kho 0: không rồng nào chết; sức khỏe dừng ở 30; kho không âm.
- Rồng vừa, rảnh: no giảm đúng 24/ngày; làm cả ngày 72/ngày.
- Năng lượng < 20 khi hỗ trợ xây: rồng dừng, thợ vẫn làm (D04.22).
- Tăng tốc lớn lên không vượt −50%.
- Hai máy ở hai múi giờ thấy cùng pha ngày đêm.
- Tâm trạng hay tính cách khác nhau không đổi bất kỳ chỉ số nào.

### Chăm sóc đàn một chạm (P1 UX)
D06.41 giữ không dự báo cạn kho hoặc gợi ý tự động. Trên đảo/roster hiển thị đếm active cần ăn, nghỉ/đang làm, đang khóa và preserved tách riêng, chỉ snapshot hiện tại. Một nút feed_all hiện có: người chơi đặt mục tiêu no và maximum_food rõ ràng, mặc định mục tiêu 75 theo auto-feed chỉ là UI candidate; dùng expected_revision, cùng request_id cho retry, không thêm endpoint/auto-spend. Không tự động bấm, không bắt thao tác từng rồng, không ép chọn lại từng phiên. Sau receipt hiển thị số thực tiêu, số rồng được ăn/skip, nguyên nhân từ trạng thái được phép; không bịa lý do nếu server chưa trả. Không gửi preserved, locked hoặc mutation khi offline; server settle/priority/reserve/XP theo P1 wire candidate; manual bulk có XP từ food thực tiêu, auto không bonus XP. Nút pending/disabled, giữ read-only khi offline, no optimistic food/XP. Dùng tự luân phiên sản xuất hiện hành: không nhận việc mới dưới 25 no, năng lượng dừng dưới20, đủ điều kiện quay ca từ60; nghỉ/idle -1 no/h, không áp -4 cho mọi rồng lớn. Giữ nguyên mọi ngưỡng, tốc độ, food và cap; thử ngưỡng 15–20 chỉ nếu playtest có bằng chứng và PR riêng, vì giảm ngưỡng thay đổi economy/health. Không coi đánh 180s là trừ 12 energy một lần; rate theo thời gian/luật server.
Test 20/40 active + preserved, 2/3/4 visits/day, food đủ/thiếu, reserved, khóa battle/breed, fractional satiety, XP cap, retry/duplicate/takeover, rotation và job/producer buffer full. Mục tiêu candidate ≥90% hoàn tất thao tác chăm đàn trong ≤30s/≤3 chạm từ island khi đủ điều kiện, không có forced release hoặc duplicate debit; đo số phiên chỉ dành cho care và thời gian chiến lược, không dùng mô hình offline làm retention. Reference bracket trong validate-p1-experience-refinement chỉ minh họa food và số lần gọi, không mô phỏng auto-feed/rotation thật.
