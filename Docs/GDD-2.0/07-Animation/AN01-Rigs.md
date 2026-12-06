# AN01 — Rig và xương

**Trạng thái:** đề xuất. Nguồn ràng buộc: ART_BIBLE §2 và §6, `families.json`, D21-Detail §7.3 (xương LOD0/1/2 ≤ 40/20/10), D08.12–13 (tiến hóa giữ khung xương và kích thước).

## 1. Danh sách rig
| Mã | Rig (`families.json`) | Dùng cho | Xương LOD0 | LOD1 | LOD2 | Dáng đặc trưng cần đọc được |
|---|---|---|---:|---:|---:|---|
| `QWL` | `quadruped_wingless` | Lâm long (5 loài), địch dạng thú 4 chân | 25 | 16 | 9 | Thấp, tròn, bước ngắn nảy nhẹ |
| `QWG` | `quadruped_winged` | Dực long (5 loài), địch có cánh | 33 | 20 | 9 | Cánh gập sát thân khi đi, bung khi tấn công |
| `HQD` | `heavy_quadruped` | Thạch long (5 loài), quái thú nặng | 24 | 16 | 9 | Chân trụ, bước chậm, có độ "nặng" khi đặt chân |
| `SRP` | `serpentine` | Xà long (5 loài), rắn | 18 | 12 | 6 | Thân uốn chữ S, sóng chạy dọc thân |
| `FBP` | `feathered_biped` | Vũ long (5 loài), chim | 25 | 16 | 7 | Đứng hai chân, đầu gật theo bước |
| `AQD` | `aquatic_quadruped` | Hải long (5 loài), cá sấu | 23 | 13 | 9 | Thân thuôn, đuôi chèo, vây làm chân |
| `ARP` | `arthropod` (chốt AN.Q1) | Bọ, cua, nhện, Vua Bọ | 18 | 10 | 3 | Nhiều chân, thân cứng, đi lạch bạch |
| `GLM` | `golem_biped` (chốt AN.Q1) | Golem, hộ vệ đá, Hộ Thần Đảo | 17 | 13 | 8 | Người đá hai tay, nặng |
| `HUM` | `humanoid` | Thủ lĩnh, thợ xây, NPC ([AN06](AN06-Characters-Interactions.md)) | 22 | 13 | 8 | Chibi nhẹ, đầu 1/4 chiều cao |
| `SPR` | `spirit_float` (chốt AN.Q1) | Hồn sương, bóng đêm, linh thú gió | 6 | 4 | 2 | Lơ lửng, chuyển động chủ yếu procedural |

## 2. Cây xương
Tên xương viết thường, gạch dưới, hậu tố `_l`/`_r`. **Tên, thứ tự và cây chính xác (bắt buộc) nằm ở [AN10 §2](AN10-Skeleton-Contract-Appearance.md); bảng dưới là tóm tắt.** Mọi rig có `root` ở mặt đất (không biến dạng, chỉ để đặt vị trí) và `pelvis` là gốc biến dạng.

**Lõi chung rồng (9):** `root` → `pelvis` → `spine_01` → `spine_02` → `chest` → `neck_01` → `neck_02` → `head` → `jaw`.

| Rig | Thêm vào lõi | Tổng |
|---|---|---:|
| QWL | `tail_01..04` (4); mỗi chân `upper/lower/foot` × 4 chân (12) | 25 |
| QWG | như QWL + mỗi cánh `wing_upper/wing_fore/wing_hand/wing_tip` × 2 (8) | 33 |
| HQD | `tail_01..03` (3); 4 chân × 3 (12) | 24 |
| SRP | Không chân, không `pelvis`: `root` → `spine_01..14` → `head` → `jaw`, + `crest` (mào) | 18 |
| FBP | `tail_01..03` (3); 2 chân × `thigh/shin/tarsus/toe` (8); 2 cánh nhỏ × 2 (4); `crest` (1) | 25 |
| AQD | `tail_01..04` + `tail_fin` (5); 4 vây × 2 (8); `fin_dorsal` (1) | 23 |
| ARP | `root`, `body`, `abdomen`, `head`, `mandible_l/r`; 6 chân × 2 | 18 |
| GLM | `root`, `pelvis`, `spine`, `chest`, `head`; 2 tay × 3; 2 chân × 3 | 17 |
| SPR | `root`, `body`, `head`, `trail_01..03` | 6 |

**LOD:** mọi LOD dùng **cùng một bộ xương**; LOD chỉ khác ở chỗ mesh LOD1/LOD2 được skin vào ít xương hơn (trọng số của xương bị bỏ dồn về xương tổ tiên gần nhất còn giữ). Danh sách xương nào còn ở LOD nào (`max_lod`) nằm trong [AN10 §2](AN10-Skeleton-Contract-Appearance.md) và `animation_specs.json`. Clip dùng chung cho mọi LOD, không làm clip riêng.

**Skin weight:** tối đa 2 xương/đỉnh ở máy thấp, 4 ở máy trung/cao (Unity `Skin Weights`). Mesh low-poly làm cạnh khớp đủ dày để 2 xương vẫn gập không gãy.

## 3. Socket (điểm gắn, không biến dạng)
Socket là transform con không có skin weight, giữ lại khi bật `Optimize Game Objects`. Tối đa 7 socket mỗi rig.

| Socket | Gắn vào | Dùng cho |
|---|---|---|
| `sk_mouth` | `jaw` hoặc `head` | Hơi thở, đạn, VFX kỹ năng phóng ra |
| `sk_chest` | `chest` | Hào quang buff, khiên, hồi máu |
| `sk_ground` | `root` | Vòng chọn, bóng giả, decal trạng thái, bụi bước chân |
| `sk_head_top` | `head` | Biểu tượng trạng thái (đói, ngủ, bận), tên |
| `sk_hit` | `spine_02` | Điểm trúng đòn, số sát thương bay |
| `sk_tail_tip` | xương đuôi cuối | Vệt đuôi, mô-đun tiến hóa ở đuôi |
| `sk_saddle` | `chest`/`spine_02` | Chỉ rig cưỡi được (QWG, HQD, SRP, AQD): chỗ ngồi thủ lĩnh khi mang mỹ phẩm cưỡi (AN06 §2.2) |

## 4. Tỷ lệ theo tuổi
`stage_scale` = 0,35 / 0,65 / 1 / 1 (`families.json`) áp đều lên `root`. Để rồng con trông "con" mà không cần rig riêng, dùng BlendShape theo tuổi trên mesh ở mỗi LOD. Các giá trị đầu/chân dưới đây là tỷ lệ hình học mong muốn:

| Giai đoạn | Tỷ lệ đầu | Tỷ lệ chân | Nhịp idle | Ghi chú |
|---|---:|---:|---:|---|
| Sơ sinh | 1,30 | 0,90 | 1,15× | Đầu to, bước ngắn, nhanh nhẹn |
| Thiếu niên | 1,12 | 0,95 | 1,05× | |
| Trưởng thành, đỉnh | 1,00 | 1,00 | 1,00× | |

**Ràng buộc:** không clip nào có curve scale. Giữ scale xương trong chuỗi ở mức đơn vị. Scale đồng đều ở root biểu diễn kích thước toàn thân. Kiểm tra hình dáng, điểm đặt chân và socket ở mọi tuổi.

## 5. Mô-đun loài và tiến hóa
- Sừng, gai, mào, vây, giáp là **mesh rời gắn cứng** vào xương có sẵn (`head`, `chest`, `spine_02`, `tail_xx`) hoặc là một phần mesh skin chung. Không thêm xương mới cho mô-đun (D08.12 `reuse_bone_count`, `not_add_limbs`).
- 210 biến thể tiến hóa đổi mesh phụ, texture, emission, VFX (`evolution_visuals.json`); dùng nguyên clip của rig.
- Mô-đun dài (đuôi gai, mào cao) phải nằm trong thể tích va chạm cũ (`hitbox_multiplier` = 1) để không xuyên khi nằm ngủ.
- Mỗi loài được phép một **bộ tham số dáng** (độ cao đầu khi idle, biên độ vẫy đuôi, độ dài bước) do script sinh clip đọc. Đây là cách các loài cùng họ khác nhau mà vẫn chung rig; nếu một loài cần dáng riêng hẳn, sinh thêm biến thể clip (`_v2`) chứ không thêm rig.

## 6. Kiểm tra rig
- Đếm xương từng LOD ≤ bảng §1, ≤ giới hạn D21.
- Bind pose T-pose chuẩn hướng +Z, đơn vị mét, `root` tại gốc tọa độ.
- Test pose: ngồi, nằm ngủ, vươn cổ tấn công, gục: không xuyên mesh quá 2 cm ở LOD0.
- Mọi loài cùng họ dùng chung thứ tự và tên xương (để clip áp được cho cả họ).
