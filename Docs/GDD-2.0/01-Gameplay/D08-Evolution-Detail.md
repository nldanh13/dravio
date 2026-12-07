# D08 — Tiến hóa: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D08-Evolution.md](D08-Evolution.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D08.01–50 và cải tiến D08.43–44 thành bậc tiến hóa, điều kiện, chi phí, thời gian, xác suất, bảo hộ, thay đổi chỉ số, độ hiếm, lượt tiến hóa, đổi nhánh, hoàn nguyên, hàng chờ, codex, dữ liệu và kiểm thử. Số liệu kinh tế dùng [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md). Mọi con số là **baseline thử nghiệm** theo D24, cân chỉnh bằng mô phỏng và playtest. Bảng chỉ số minh họa ở §9 của D08 không dùng; thay bằng §4 dưới đây.

---

## 1. Bậc tiến hóa

| Bậc | Tên đề xuất | Loại | Mở theo thời đại | Ghi chú |
|---|---|---|---|---|
| E0 | Nguyên bản | | | Hình thái khi nở |
| E1 | Thức tỉnh | Thường | II | Mỗi loài 2–3 nhánh |
| E2 | Cường hóa | Thường | III | Tiếp nối nhánh E1 |
| E3 | Siêu việt | Thường | IV | Tiếp nối nhánh E2 |
| EX | Đặc biệt | Đặc biệt (có xác suất) | IV–V | Nhánh hiếm, điều kiện riêng; có thể nâng độ hiếm |

Tên E4–E5 trong D08 §2 để dành cho bản cập nhật; bản đầu dùng E0–E3 và EX.

---

## 2. Điều kiện (D08.04–05)

| Bậc | Cấp rồng tối thiểu | Tuổi | Thời đại | Điều kiện khác (chọn theo nhánh, không bắt buộc đủ cả) |
|---|---:|---|---|---|
| E1 | 15 | Thiếu niên trở lên | II | Tiềm năng locus liên quan ≥ 4 |
| E2 | 30 | Trưởng thành | III | Bất kỳ nguyên tố chủ đạo hợp lệ đang sở hữu; ≥ 1 kỹ năng Lv3; giữ nguyên nguyên tố |
| E3 | 42 | Trưởng thành | IV | Locus liên quan ≥6 và LINEAGE_E3 (tổ tiên E2 trong 2 thế hệ hoặc GEN_ANCIENT) |
| EX | 45 | Trưởng thành | IV–V | Điều kiện đặc biệt (thành tựu, vùng D15, sự kiện) |

Tiến hóa là cơ chế lõi nên không bị khóa sau nút nghiên cứu (D12.49); nhánh Rồng chỉ thêm hàng chờ tiến hóa ("Hàng chờ tiến hóa thêm" thời đại III và V). Rồng non chỉ có nhánh ngoại lệ riêng (nếu loài có). Trứng không tiến hóa (D08.05).

---

## 3. Chi phí, thời gian và xác suất (D08.06–09, D08.28–31)

| Bậc | Thức ăn | Vàng | Tinh thể | Vật phẩm | Thời gian | Thành công |
|---|---:|---:|---:|---|---|---:|
| E1 | 1.500 | 1.000 | | | 4 giờ | 100% |
| E2 | 12.000 | 6.000 | 200 | | 12 giờ | 100% |
| E3 | 80.000 | 50.000 | 1.500 | 1 "Vảy cổ" | 24 giờ | 100% |
| EX | 200.000 | 120.000 | 4.000 | 3 "Vảy cổ" + vật phẩm nhánh | 48 giờ | 40% nền |

So với sản lượng D24 (bảng gốc §3): E1 ở nhà chính ~7 cần ~3 giờ vàng; E2 ở nhà chính ~12 cần ~8 giờ vàng và ~5 giờ thức ăn (2 nông trại); E3 ở nhà chính ~20 cần ~9 giờ vàng và ~13 giờ tinh thể; EX ở nhà chính ~23 cần ~13 giờ vàng.

**Luật cố định**
- Tối đa **1 tiến hóa đang chạy mỗi tài khoản** (D08.32).
- **Không tăng tốc** sau khi bắt đầu (D08.30). Không có kim cương thay điều kiện (D08.07).
- Trong lúc tiến hóa: rồng dừng mọi nhiệm vụ, sinh học đóng băng, không tính bù (D08.28–29).
- Hủy: hoàn 50% tài nguyên, 100% vật phẩm (D08.31).

**Bảo hộ của EX** (D08.09):
| Lần thử | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---:|---:|---:|---:|---:|---:|---:|
| Tỷ lệ | 40% | 50% | 60% | 70% | 80% | 90% | 100% |
- Thất bại: giữ nguyên mọi thứ của rồng; hoàn 50% tài nguyên, 100% vật phẩm; **không tốn lượt tiến hóa**.
- Tỷ lệ tích lũy gắn với rồng và nhánh, không mất theo thời gian.
- Nghiên cứu, huyết thống có thể cộng tối đa +10% vào tỷ lệ nền.
- Nếu EX có dùng vật phẩm trả tiền, phải công bố tỷ lệ theo khu vực (GEN-REGION-COMPLIANCE).

---

## 4. Thay đổi sau tiến hóa (D08.12–16)

### 4.1 Chỉ số
Mỗi bậc thường cộng **32 điểm phần trăm** chia cho 4 chỉ số theo nhánh; EX cộng 40.

| Nhánh | Máu | Tấn công | Phòng thủ | Tốc độ | Tổng |
|---|---:|---:|---:|---:|---:|
| Chiến đấu | +6% | +16% | +4% | +6% | 32 |
| Phòng thủ | +14% | +2% | +14% | +2% | 32 |
| Hỗ trợ | +10% | +6% | +8% | +8% | 32 |
| Khám phá | +6% | +6% | +6% | +14% | 32 |
| Sản xuất | +8% | +4% | +8% | +4% | 24, thêm +1 sao một năng lực công việc |

Cộng dồn theo bậc: E3 nhánh Chiến đấu có tấn công +48%. Đổi nhánh hoặc hoàn nguyên thì tính lại từ đầu, không cộng dồn (D08.15).

### 4.2 Khác
| Thuộc tính | Sau tiến hóa |
|---|---|
| Cấp, EXP | Giữ nguyên (D08.16) |
| Trần cấp | +2 mỗi lần tiến hóa đã làm ([D05 chi tiết §3.1](D05-Dragons-Detail.md)) |
| Kích thước | Không đổi (D08.13) |
| Kỹ năng | Giữ nguyên toàn bộ (D08.17) |
| Vai trò chính | Có thể đổi theo nhánh |
| Nguyên tố | Theo nhánh: giữ, thêm hoặc thay (D08.18; D09 chi tiết) |
| Độ hiếm | Bậc thường: không đổi. EX thường chỉ một lần tăng rarity, tối đa Mythic; Mythic có LINEAGE_PRIMORDIAL có thể đạt Primordial qua EX hoặc tinh luyện EX riêng. Không cộng lại bonus hình thái. |

---

## 5. Lượt tiến hóa trọn đời (D08.40–45; IMP §3)

| Thông số | Giá trị |
|---|---|
| Lượt nền mỗi rồng | 3 |
| Mở rộng tối đa | +3 (tổng 6) |
| Trong đó mua bằng kim cương | Tối đa +1 mỗi rồng; giá 300 kim cương |
| Phần còn lại | Tinh hoa Tiến hóa (10 mảnh = 1 Tinh hoa) |

| Hành động | Tốn lượt |
|---|---:|
| Tiến hóa sang bậc mới | 1 |
| Đổi nhánh | 1 |
| Hoàn nguyên | 0 |
| Hủy, EX thất bại | 0 |

Nguồn Tinh hoa của người chơi miễn phí: khoảng 1 Tinh hoa mỗi 2–3 tuần (IMP §3). Con không thừa hưởng lượt đã dùng hay đã mở rộng (D08.45).

**Ví dụ một rồng chủ lực**: E1 → E2 → E3 dùng 3 lượt nền; mở rộng 1 lượt cho EX; còn 2 lượt dự phòng cho đổi nhánh.

---

## 6. Đổi nhánh và hoàn nguyên (D08.10–11)

| Thao tác | Chi phí | Thời gian | Thời gian chờ | Lượt |
|---|---|---|---|---:|
| Đổi sang nhánh cùng bậc | 50% chi phí bậc đó | 12 giờ | 7 ngày | 1 |
| Hoàn nguyên về bậc trước | 25% chi phí bậc hiện tại, 1 "Đá hoàn nguyên" | 6 giờ | 7 ngày | 0 |

- Không làm được khi rồng đang trong đội viễn chinh hay đã đăng ký phòng thủ cho trận sắp diễn ra.
- Hoàn nguyên làm trần cấp thấp hơn cấp hiện tại: **giữ cấp**, EXP mới không tích lũy cho đến khi trần lại cao hơn cấp (đề xuất, chờ duyệt theo D08.16).
- Đá hoàn nguyên: thành tựu, sự kiện; không bán bằng kim cương (đề xuất).

---

## 7. Hàng chờ (D08.33–39)
| Thông số | Giá trị |
|---|---|
| Đang chạy | 1 mỗi tài khoản |
| Hàng chờ cơ bản | 1 |
| Nghiên cứu "Hàng chờ tiến hóa thêm" (Rồng III, V; D12.49) | +1 mỗi nút (tổng 3) |
| Đặt trước | 100% tài nguyên (D11.41) |
| Tự bắt đầu | Khi slot trống, kiểm tra lại điều kiện và số dư |
| Bị chặn (rồng đang nhiệm vụ không thể dừng, thiếu tài nguyên) | Bỏ qua, chạy mục kế; quay lại khi đủ |

## 8. Codex và thưởng (D08.46–49)
| Mốc | Thưởng (một lần mỗi tài khoản) |
|---|---|
| Phát hiện nhánh mới (thấy trong preview) | Ghi vào codex |
| Sở hữu lần đầu một nhánh E1 / E2 / E3 / EX | 2 mảnh Tinh hoa; 1.000 / 3.000 / 8.000 / 20.000 EXP cho rồng đó |
| Thành tựu "Lần đầu đạt E1/E2/E3/EX" | 1 Tinh hoa mỗi mốc |
| Đủ mọi nhánh của một loài | Danh hiệu thủ lĩnh (D01 chi tiết §9) |

## 9. Dữ liệu
| Bảng | Cột chính |
|---|---|
| `evolution_def` | node_id, species_id, tier, branch, parent_node, requirements (json), cost (json), duration_s, base_success, stat_bonus (json), element_change, rarity_change |
| `dragon_evolution` | dragon_id, node_id, evo_used, evo_extra_items, evo_extra_gems, protection (json theo nhánh), last_switch_at |
| `evolution_job` | job_id, player_id, dragon_id, target_node, start_at, end_at, reserved (json), state |
| `evolution_codex` | player_id, node_id, seen_at, owned_at, reward_claimed |

## 10. Kiểm thử chấp nhận
- Chỉ 1 tiến hóa chạy mỗi tài khoản; lệnh thứ hai vào hàng chờ hoặc bị từ chối.
- Không có lệnh tăng tốc tiến hóa.
- EX: thất bại 6 lần liên tiếp thì lần 7 chắc chắn thành công; không tốn lượt khi thất bại.
- Mua kim cương mở rộng lượt lần 2 cho cùng rồng bị từ chối.
- Tiến hóa giữ cấp, EXP, kỹ năng, kích thước; trần cấp +2.
- Đổi nhánh trước 7 ngày bị từ chối; chỉ số tính lại, không cộng dồn.
- Rồng đang tiến hóa: no, năng lượng, tuổi không đổi trong suốt thời gian chạy.

## Đồng bộ Consistency 1.3

- E2 không khóa rồng lai theo nguyên tố chủ đạo nền loài. E3 dùng bằng chứng tổ tiên E2 tại lúc tạo trứng hoặc GEN_ANCIENT, không truyền hình thái đã đạt.
- EX tinh luyện: rồng Mythic ở EX, HQ25, Lv50, có cả tổ tiên E2 trong 2 thế hệ và GEN_ANCIENT; tiêu một lượt khi thành công, cùng hình thái EX, không cộng thêm bonus hình thái; +2 trần cấp theo lượt thành công. Giá và pity theo EX. Một lần thành công duy nhất, tối đa 6 lượt trọn đời. Giữ rarity khi hoàn nguyên; không tái nhận rarity khi làm lại EX. Đây là baseline đề xuất được cụ thể hóa theo yêu cầu giải quyết nhất quán, chưa cân bằng qua playtest.
- Quy tắc cụ thể: [lineage_rules](../../../GameData/GCD-1.0/lineage_rules.json), [evolution_rules](../../../GameData/GCD-1.0/evolution_rules.json).

## EVOLUTION_RELEASE_GATE_V1
P1 gameplay không đồng nghĩa mở từng form. E1/E2/E3/EX/Primordial subflag riêng, tất cả false tới duyệt; gate chuỗi tier + approved asset + server requirements. E1 60 là scope ứng viên, 150 form hoãn. Không tạo job/reward/cost khi khóa. Rà soát cap cấp/quest/PvE/item/lineage trước release E1-only. [Đặc tả](../00-Product/GAMEDATA-SCHEMA-V2.md).

### Primordial — phần thưởng cảm xúc (candidate, chỉ sau gate)
EX_PRIMORDIAL_REFINE giữ same_form=true, additional_stat_bonus_pct=0, +2 level cap và toàn bộ chi phí/điều kiện/odds/attempt/pity. Không tuyên bố +8% chỉ số thực tế: công thức và rarity/current level quyết định, không tự cộng 8%. Sau committed refinement và asset approval, đề xuất halo mảnh/vòng chân, particle thưa và frame/badge nhận diện Primordial từ rarity đã công khai, hiệu ứng reveal một lần có skip/reduced motion. Không mesh mới, hitbox, scale, stat, entitlement hoặc premium-only effect; không thay màu đọc nguyên tố/silhouette, có icon/text không phụ thuộc màu; low tier fallback frame/icon, giữ VFX budget. Không preview kết quả chưa roll như thật, không mua tỷ lệ. Gate evolution_ex và evolution_primordial vẫn false, không tạo asset/job/reward. Cần mẫu Rồng Mộc/E1, LQA, art/low-tier and actual endgame playtest trước duyệt. Đánh giá cảm nhận giá trị so với cost 200k food/120k gold/4k crystal, không tự hạ giá hoặc tăng sức mạnh.
