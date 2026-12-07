# D07 — Di truyền, lai tạo và trứng: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D07-Genetics.md](D07-Genetics.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D07.01–50 (đọc theo D08, D09, D10 như ghi chú đầu D07) thành cấu trúc bộ gen, ngân sách tiềm năng, công thức kế thừa, xác suất độ hiếm, đột biến, chi phí, thời gian, slot ấp, kho trứng, cận huyết, khám phá gen, dữ liệu và kiểm thử. Số liệu kinh tế dùng [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md). Mọi con số là **baseline thử nghiệm** theo D24, cân chỉnh bằng mô phỏng và playtest.

---

## 1. Bộ gen (D07.01–05)

| Mô-đun | Số locus | Nội dung | Kiểu biểu hiện |
|---|---:|---|---|
| Nền loài | Cố định theo loài | Họ hình thái, body plan, cỡ | Không lai trộn |
| Ngoại hình | 10 | Màu chính, màu phụ, mắt, hoa văn ×2, vảy ×2, sừng, đuôi, hiệu ứng | Trội/lặn, đồng trội (màu) |
| Tiềm năng chỉ số | 4 | Máu, tấn công, phòng thủ, tốc độ | Đa gen (giá trị 0–10) |
| Tiềm năng công việc | 4 | Xây, sản xuất, sức tải, tốc độ khai thác | Đa gen (0–10) |
| Sinh học | 3 | Tốc độ lớn, hiệu quả thức ăn, hồi năng lượng | Đa gen (0–10) |
| Tính cách | 2 | Năng động, hòa đồng | Trội không hoàn toàn |
| Nguyên tố | 1–3 | Chủ đạo và tối đa 2 phụ (D09.05, DIR.06) | Không ẩn (D09.08) |
| Kỹ năng bẩm sinh | 1–2 | Theo loài, huyết thống | D10 |
| Đặc biệt, đột biến | 0–3 | §5 | Theo loại |
| **Tổng** | **~28–35** | | |

Không chốt 64 locus (D07.03). Mỗi locus lưu hai allele.

---

## 2. Ngân sách tiềm năng (D07.12–15)

| Độ hiếm | Ngân sách 8 locus tiềm năng (chỉ số + công việc) | Trung bình mỗi locus |
|---|---:|---:|
| Common | 40 | 5,0 |
| Uncommon | 44 | 5,5 |
| Rare | 48 | 6,0 |
| Epic | 52 | 6,5 |
| Legendary | 56 | 7,0 |
| Mythic | 60 | 7,5 |
| Primordial | 64 | 8,0 |

Tối đa mỗi locus là 10, tức tổng tối đa lý thuyết 80. Không độ hiếm nào đạt được 10 ở mọi locus (D07.14).

**Chuyển sang chỉ số** ([D05 chi tiết](D05-Dragons-Detail.md)):
| Giá trị locus | 0 | 2 | 4 | 5 | 6 | 8 | 10 |
|---|---:|---:|---:|---:|---:|---:|---:|
| Hệ số gen chỉ số (`0,90 + 0,02 × p`) | 0,90 | 0,94 | 0,98 | 1,00 | 1,02 | 1,06 | 1,10 |
| Sao năng lực công việc | 1 | 1 | 2 | 3 | 3 | 4 | 5 |
Bảng sao: 0–2 → 1 sao; 3–4 → 2; 5–6 → 3; 7–8 → 4; 9–10 → 5.

---

## 3. Kế thừa (D07.05, D07.16–19)

### 3.1 Locus hai allele (ngoại hình, tính cách)
Con nhận ngẫu nhiên 1 allele của bố và 1 allele của mẹ (50/50 mỗi bên). Biểu hiện theo quy tắc trội/lặn của locus.

### 3.2 Locus đa gen (tiềm năng, sinh học)
```
giá_trị_con = làm_tròn( (giá_trị_bố + giá_trị_mẹ) / 2 + nhiễu ),   nhiễu ~ chuẩn(0; 1,5), cắt [0; 10]
nếu tổng 8 locus tiềm năng > ngân sách(độ hiếm con): trừ 1 lần lượt ở locus cao nhất cho đến khi vừa
```
Ví dụ: bố tấn công 8, mẹ 6 → trung bình 7; khoảng 68% con có giá trị 6–8, khoảng 5% đạt 10.

### 3.3 Độ hiếm của con (D07.11)
Lấy `t = làm_tròn_xuống((bậc_bố + bậc_mẹ) / 2)`, với bậc Common = 0 … Legendary = 4.

| Kết quả | t − 1 | t | t + 1 | t + 2 | t + 3 | t + 4 |
|---|---:|---:|---:|---:|---:|---:|
| Xác suất | 8% | 62% | 22% | 6,5% | 1,3% | 0,2% |
- Khi t = 0 thì phần t − 1 cộng vào t: hai bố mẹ Common cho Common 70%, Uncommon 22%, Rare 6,5%, Epic 1,3%, Legendary 0,2%.
- Lai **không vượt Legendary**; phần vượt cộng vào Legendary. Mythic và Primordial chỉ qua tiến hóa hoặc điều kiện đặc biệt (D08).
- Trần độ hiếm của loài (D05.05) cũng chặn như vậy.
- Ví dụ hai bố mẹ Epic (t = 3): Rare 8%, Epic 62%, Legendary 30%.

### 3.4 Nguyên tố của con
Chủ đạo của con là chủ đạo của bố hoặc mẹ (50/50). Mỗi nguyên tố phụ của bố mẹ có 35% truyền sang, giữ tối đa 2 phụ; nếu vượt, giữ phụ có affinity cao nhất (DIR.06, D09.05). Chi tiết độ tương thích ở D09 chi tiết.

---

## 4. Lai tạo (D07.20–28)

### 4.1 Điều kiện
| Điều kiện | Giá trị |
|---|---|
| Tuổi | Cả hai trưởng thành |
| Sinh học | No ≥ 50, năng lượng ≥ 40, sức khỏe ≥ 80 ([D06 chi tiết](D06-Biology-Detail.md)) |
| Hồi phục | Đã hết thời gian hồi phục của lần lai trước |
| Cận huyết | §4.4 |
| Tương thích loài | Cùng họ hình thái; khác họ chỉ khi có quy tắc giống lai |
| Trạng thái | Không đang nhiệm vụ, tiến hóa hay viễn chinh |

### 4.2 Chi phí (D07.25)
`chi_phí = (500 thức ăn + 300 vàng) × hệ_số_độ_hiếm(trung bình bố mẹ) × hệ_số_thời_đại`

| Bậc trung bình | Common | Uncommon | Rare | Epic | Legendary | Mythic | Primordial |
|---|---:|---:|---:|---:|---:|---:|---:|
| Hệ số | 1,0 | 1,5 | 2,2 | 3,2 | 4,5 | 6,0 | 8,0 |

Hệ số thời đại: I 1; II 2; III 4,5; IV 17; V 53.

| Ví dụ | Thức ăn | Vàng |
|---|---:|---:|
| 2 Common, thời đại I | 500 | 300 |
| 2 Rare, thời đại III | 4.950 | 2.970 |
| 2 Epic, thời đại IV | 27.200 | 16.300 |
| 2 Legendary, thời đại V | 119.000 | 71.600 |

Không cần kim cương. Nghiên cứu hay sự kiện có thể giảm tối đa 20%.

### 4.3 Thời gian (D07.22, D07.26, D24.26)
| Thông số | Công thức | Ví dụ |
|---|---|---|
| Thời gian lai | 30 phút × hệ_số_độ_hiếm_thời_gian × hệ_số_cỡ, trong khung 30 phút–24 giờ | Common nhỏ hoặc vừa: 30 phút; Epic lớn: 4 giờ 30 phút; Legendary lớn: 6 giờ |
| Hệ số độ hiếm theo thời gian | Common 1; Uncommon 1,5; Rare 2; Epic 3; Legendary 4; Mythic 6; Primordial 8 | |
| Hệ số cỡ | Nhỏ 1; vừa 1; lớn 1,5 | |
| Hồi phục bố mẹ | 6 giờ × hệ_số_cỡ_hồi (nhỏ 1; vừa 1,5; lớn 2) × (1 + 0,25 × bậc độ hiếm), chặn 24 giờ | Common vừa: 9 giờ; Legendary lớn: 24 giờ |
Bậc độ hiếm: Common 0 … Legendary 4. Khung 6–24 giờ theo D24.26. Cả hai bố mẹ bận trong lúc lai (không nhận nhiệm vụ khác). Chưa bắt đầu thì không trừ phí (D24.26).

### 4.4 Cận huyết (D07.28, D24.25)
| Quan hệ | Cho phép |
|---|---|
| Bố mẹ và con | Không |
| Anh chị em ruột hoặc cùng cha/mẹ | Không |
| Chung tổ tiên trong 2 thế hệ gần (ông bà và cháu, anh chị em họ chung ông bà) | Không |
| Họ hàng xa hơn | Cho |
Không mô phỏng bệnh hay dị tật (D24.25).

### 4.5 Kết quả
Mỗi lần lai hợp lệ cho **đúng 1 trứng, thành công 100%** (D07.23–24, D24.25). Bộ gen của con được **khóa khi bắt đầu lai** và lưu trên máy chủ, để mất kết nối hay mở lại không đổi kết quả. Hủy lai: hoàn 50% chi phí, như D04.

---

## 5. Đột biến (D07.34–40)

| Loại | Tỷ lệ nền mỗi lần lai | Trần sau khi cộng nghiên cứu, vật phẩm, huyết thống | Ví dụ |
|---|---:|---:|---|
| Ngoại hình | 2% | 5% | Màu hiếm, hoa văn phát sáng |
| Năng lực | 0,5% | 1,5% | +1 ở một locus tiềm năng, có thể vượt ngân sách 2 điểm |
| Nguyên tố | 0,3% | 1% | Thêm 1 nguyên tố phụ nếu còn chỗ (tối đa 3); đã đủ thì người chơi chọn thay một phụ |
| Kỹ năng | 0,2% | 0,5% | Thêm kỹ năng bẩm sinh hiếm (D10) |

- Nguồn khác: khi trưởng thành (ngoại hình 1%), khi tiến hóa (D08).
- Đột biến di truyền: ngoại hình 50% biểu hiện, 30% ẩn, 20% không truyền; năng lực 30/30/40.
- Không có "quay lại" kết quả (D07.36).

---

## 6. Ấp và kho trứng (D07.46–49)

### 6.1 Thời gian ấp (D24.26)
`ấp = 30 phút × hệ_số_ấp(độ hiếm) × hệ_số_cỡ (nhỏ 1; vừa 1,5; lớn 2) × (1 − giảm)`, chặn trong khung 30 phút–24 giờ; giảm tối đa 50% (chuyên môn tổ rồng, nghiên cứu "Hiệu quả chăm sóc" Rồng III).

| Độ hiếm | Hệ số ấp | Nhỏ | Vừa | Lớn |
|---|---:|---|---|---|
| Common | 1 | 30 phút | 45 phút | 1 giờ |
| Uncommon | 2 | 1 giờ | 1 giờ 30 phút | 2 giờ |
| Rare | 4 | 2 giờ | 3 giờ | 4 giờ |
| Epic | 8 | 4 giờ | 6 giờ | 8 giờ |
| Legendary | 16 | 8 giờ | 12 giờ | 16 giờ |
| Mythic, Primordial (trứng đặc biệt) | 24 / 32 | 12 / 16 giờ | 18 / 24 giờ | 24 / 24 giờ (chặn) |
Trứng tân thủ: 7 giây, ngoại lệ duy nhất (D02.05, D20.09). Giảm thời gian không đưa xuống dưới 30 phút.

### 6.2 Slot ấp (D07.47)
| Nguồn | Slot |
|---|---:|
| Tổ rồng | 1 |
| Nghiên cứu "Slot ấp thứ hai" (Rồng II, D12.49) | +1 (tổng 2) |
| Nghiên cứu "Slot ấp thứ ba" (Rồng IV) | +1 (tổng 3) |
| Tổ rồng cấp 15 và cấp 25 | +1 mỗi mốc (tổng 5) |

### 6.3 Kho trứng (D07.48–49)
| Nguồn | Sức chứa |
|---|---:|
| Cơ bản | 6 |
| Mỗi 2 cấp tổ rồng | +1 (cấp 25: +12) |
| Chuyên môn tổ "Kho trứng" | +4 (cấp 2: +8) |
| **Tối đa** | **26** |
Trứng không hư, không tốn phí giữ (D07.49). Kho đầy thì không bắt đầu lai mới, kèm thông báo. Active roster đầy vẫn ấp nếu owned_count + pending hatch reservations < owned cap; claim vào preserved nếu không có active slot. Owned full chặn hatch mới, không mất trứng; honor reservation đã có nếu cap giảm. [ROSTER_V1](D05-Dragon-Roster-Preservation.md).

---

## 7. Khám phá gen (D07.41)

| Cách | Mở thông tin | Chi phí |
|---|---|---|
| Lúc nở | Loài, độ hiếm, nguyên tố, ngoại hình biểu hiện, khoảng tiềm năng ("Tấn công: 4–8") | |
| Trưởng thành | Giá trị chính xác của 4 locus tiềm năng chỉ số | |
| Phân tích cấp 1 ("Phân tích gen cơ bản", Rồng I) | 1 locus chưa biết mỗi lần | 200 thức ăn × hệ số thời đại; 10 phút |
| Phân tích cấp 2 ("Phân tích phả hệ nâng cao", Rồng II) | Allele lặn của 1 locus ngoại hình mỗi lần | 400 thức ăn × hệ số thời đại; 20 phút |
Phân tích không đổi bộ gen. Dự báo trước khi lai chỉ dùng thông tin đã mở (D07.42).

---

## 8. Huyết thống (D07.29–33)
| Thông số | Giá trị |
|---|---|
| Dòng cổ có sẵn | 6 dòng lúc ra mắt (tên chốt ở cốt truyện) |
| Đặt tên dòng riêng | Cần 3 thế hệ liên tiếp cùng giữ ≥ 3 locus đồng hợp giống nhau; thành tựu "Người sáng lập dòng" |
| Hiệu ứng | Tối đa +2% tỷ lệ đột biến (trong trần §5), +1 điểm ngân sách tiềm năng; không cộng dồn qua thế hệ |

## 9. Lai giữa người chơi (D07.45)
Đây là **mô-đun tắt được theo khu vực** (GEN-REGION-COMPLIANCE), vì phí dịch vụ có thể bị coi là giao dịch giữa người chơi. Đề xuất: người đặt lai trả phí bằng vàng (sàn 50% chi phí lai §4.2, trần 300%), nhận trứng; chủ bố mẹ nhận phí, rồng hồi phục như lai thường. Chi tiết ở D17.

## 10. Dữ liệu
| Bảng | Cột chính |
|---|---|
| `genome` | dragon_id hoặc egg_id, loci (json: locus → [allele1, allele2]), known_mask |
| `breeding_job` | job_id, player_id, parent_a, parent_b, egg_genome_id, start_at, end_at, cost (json) |
| `egg` | egg_id, player_id, genome_id, rarity, species_id, state (kho/hàng chờ/đang ấp), slot, hatch_end_at, locked |
| `lineage` | dragon_id, mother_id, father_id, generation, bloodline_id |

## 11. Kiểm thử chấp nhận
- 100.000 lần lai mô phỏng hai Common: tỷ lệ độ hiếm khớp §3.3 với sai số ±0,3 điểm %.
- Không lần lai nào cho ra Mythic hoặc Primordial.
- Tổng locus tiềm năng không vượt ngân sách (trừ đột biến năng lực, tối đa +2).
- Lai bố mẹ với con, anh chị em, ông bà với cháu, anh chị em họ chung ông bà bị từ chối.
- Thời gian lai và ấp luôn trong 30 phút–24 giờ (trừ trứng tân thủ); hồi phục bố mẹ trong 6–24 giờ.
- Gửi lại lệnh lai cùng `request_id` không tạo trứng thứ hai.
- Kho trứng đầy: chặn lai mới; active đầy: trứng vẫn vào kho và được ấp nếu owned còn chỗ; claim preserved. Owned đầy: giữ trứng, không ép thả.

## Regression đa thế hệ
[GENETICS_SIM_V2](../00-Product/QUALITY-GATE-V2.md): đọc catalog, 49 tổ hợp rarity, 90 cặp hợp lệ và 375 cặp bị cấm, kinship, GEN_ANCIENT, đa thế hệ đến F10, lựa chọn quần thể. Mô hình ứng viên không thay engine, chưa xác định đầy đủ cap theo loài (không có trường cap riêng trong dragons.json), mutation expression, E2 progress, cooldown hay inheritance affinity. Các giả định ghi trong báo cáo. Không thay xác suất.

## BREEDING_SCHEMA_V2 / HYBRID_SPECIES_V1
90 pair chỉ compatibility/weights, shared BREED_STANDARD_V1 trong genetics_rules; timer/cost theo cá thể, BRD canonical aliases, probability_bp. 12 hybrid candidates 2/họ, mặc định thử 10% chỉ experiment; không grant/đổi luật baseline. [Đặc tả](../00-Product/GAMEDATA-SCHEMA-V2.md).

### Trình bày tiềm năng theo vai trò (P1 UX, không đổi di truyền)
Trong breed preview và hồ sơ chi tiết, chia 4 locus chiến đấu hp/atk/def/speed và 4 locus công việc build/production/cargo/gather. Nhóm công việc gồm cả phần P2 chưa mở, ghi rõ khóa, không làm tăng sản xuất P1. Dùng giá trị hoặc khoảng **đã được phép hiển thị** từng cha/mẹ; tổng mỗi nhóm 0–40 chỉ là tóm tắt phân bổ, không phải power score hoặc xác suất con. Locus chưa biết hiển thị ?, nếu không có locus nào biết thì cả nhóm “Chưa khám phá”; nếu biết một phần, khoảng tổng dùng min/max công khai và 0–10 cho phần chưa biết, không trừ từ ngân sách rarity để suy ngược gen ẩn. Không đưa allele/seed/hidden loci vào preview. V4 public_role_ranges optional candidate; odds loài hiện hành giữ nguyên. Chưa có phân phối xác suất chính xác theo vai trò của con; chỉ thêm sau khi duyệt thuật toán conditional distribution, làm tròn và disclosure, không bịa odds từ trung bình cha mẹ.
Reveal lúc nở chỉ dữ liệu commit đã được phép hiện (loài/rarity/biểu hiện/khoảng); khi locus chính xác được khám phá, 9–10 điểm = 5 sao theo bảng hiện hành, dùng viền sao/nhãn “Tiềm năng nổi bật” nếu có ≥2 locus 5 sao đã công khai, có thể nhấn nhóm tương ứng. Chỉ là nhãn hiển thị, không danh hiệu entitlement, chỉ số, mutation odds, buff, nguồn vật phẩm hay hành động mới. Không giấu Common hoặc đề xuất loại bỏ rồng; chưa bật SHOWCASE, không tạo public leaderboard. Art/cue dùng asset đã được duyệt, no extra purchase/flash ép buộc; reduced motion. Giữ budget 40–64, mutation allowance +2, rarity cap thường index4, kinship2, công thức và giá/timer. Đo người chơi hiểu “tiềm năng ≠ chỉ số hiện tại”, nhận ra chuyên môn hóa mà không hiểu nhầm dự báo con chắc chắn.
