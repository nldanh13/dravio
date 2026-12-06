# AN08 — Bảng keyframe người, quái và boss

**Trạng thái:** đề xuất. Cùng quy ước với [AN07 §0](AN07-Dragon-Keyframes.md#0-quy-ước); rig người chỉ có `pelvis` được tịnh tiến, rig quái chỉ có `pelvis` (GLM) hoặc `body` (ARP, SPR) (30 fps, trục X gật / Y nghiêng / Z quay, easing, P0 là tư thế đứng). Rig người `HUM` và 3 rig quái ở [AN01](AN01-Rigs.md); danh sách clip ở [AN02 §4](AN02-Clip-Catalog.md) và [AN06](AN06-Characters-Interactions.md).

---

## A. Người (`HUM`): thủ lĩnh, thợ xây, NPC
Tư thế P0: đứng thẳng, hai tay buông lệch ra 10° (`upper_arm` Z ±10°), trọng tâm hơi dồn chân phải (`pelvis` Y +2°). Tỷ lệ chibi nhẹ nên động tác to hơn người thật khoảng 1,3× để đọc được ở zoom xa.

Thủ lĩnh nam và nữ dùng chung clip; khác biệt là mesh và một hệ số dáng: nữ `pelvis` Y ×1,2, bước ngắn hơn 5 %.

### A1. `idle` (lặp, 3,0 s = 90 khung)
| Khung | Chuyển động | Easing |
|---:|---|---|
| 0→45 | Thở: `chest` X +2°, `shoulder_l/r` Z ±2° (vai nâng) | `inout` |
| 30→40 | Đổi trọng tâm sang chân trái (`pelvis` Y +2° → −2°, tịnh tiến 0,02 m) | `inout` |
| 50→60 | Nhìn quanh: `head` Z +20°, giữ đến f70 | `inout` |
| 70→80 | `head` về 0 | `inout` |
| 45→90 | Thở ra, trọng tâm về chân phải | `inout` |

### A2. `walk` (lặp, 1,0 s = 30 khung)
| % chu kỳ | Chân | Tay | Thân |
|---:|---|---|---|
| 0 | Trái tiếp đất (`ev_foot_l`), `thigh` X +25° | Tay phải ra trước X +20° | `pelvis` thấp nhất, Z −4° |
| 25 | Trái đứng thẳng, phải nhấc (`shin` gập −45°) | Tay về giữa | `pelvis` cao nhất +0,03 m |
| 50 | Phải tiếp đất (`ev_foot_r`) | Tay trái ra trước | `pelvis` thấp nhất, Z +4° |
| 75 | Phải đứng thẳng, trái nhấc | Tay về giữa | Cao nhất |

`head` bù ngược `pelvis` Z để mặt luôn nhìn thẳng. Thợ xây dùng cùng clip nhưng chu kỳ 0,8 s (đi vội), thân nghiêng tới X +5°.

### A3. `wave` — chào (one-shot, 1,5 s = 45 khung)
| Khung | Chuyển động | Easing |
|---:|---|---|
| 0→9 | Tay phải giơ lên: `upper_arm` Z −150°, `lower_arm` X −30°; đầu nghiêng Y +8°, cười (texture mặt) | `out` |
| 9→36 | Vẫy 3 lần: `lower_arm` Z ±25°, mỗi lần 9 khung | `inout` |
| 36→45 | Tay hạ về P0 | `in` |

Màn `leader_create`: phát `wave` một lần khi người chơi đổi mẫu nam/nữ.

### A4. `pet_low` / `pet_mid` / `pet_high` — vuốt rồng (one-shot, 2,0 s = 60 khung, `ev_touch` f24)
Chọn biến thể theo độ cao đầu rồng (AN06 §4.1): thấp < 0,8 m, vừa 0,8–1,6 m, cao > 1,6 m.

| Khung | Chuyển động | Easing |
|---:|---|---|
| 0→15 | Tiến nửa bước (`pelvis` +0,1 m), đưa tay phải ra | `inout` |
| 15→24 | Tay chạm đầu rồng | `out` |
| 24 | **`ev_touch`**: rồng bắt đầu `happy` cùng khung | |
| 24→48 | Xoa 2 lần: `upper_arm_r` X ±8° và `lower_arm_r` X ∓10° (bàn tay trượt khoảng ±0,06 m dọc đầu rồng), mỗi lần 12 khung | `inout` |
| 48→60 | Rút tay, lùi về P0 | `inout` |

| Biến thể | Tư thế thân | Tay |
|---|---|---|
| `pet_low` | Ngồi xổm: `thigh` X +90°, `shin` −110°, `pelvis` hạ 0,4 m | Tay ngang thắt lưng |
| `pet_mid` | Đứng, cúi nhẹ `spine_01` X −10° | Tay ngang ngực |
| `pet_high` | Nhón chân (`foot` X +25°, `pelvis` +0,05 m), ngẩng đầu +20° | Tay vươn cao `upper_arm` Z −140° |

### A5. `point` — chỉ tay (one-shot, 1,2 s = 36 khung)
f0→9 quay người về công trình (`spine_01` Z theo hướng, tối đa 60°) và giơ tay phải thẳng X −90° (`out`); f9→27 giữ, đầu gật 1 lần X −10° ở f15; f27→36 về P0 (`inout`).

### A6. `cheer` — mừng (one-shot, 1,5 s = 45 khung)
f0→6 hạ người 0,08 m (lấy đà, `in`); f6→15 bật nhảy 0,15 m, hai tay giơ cao chữ V (`upper_arm` Z ∓160°) (`out`); f15→21 tiếp đất, lún 0,05 m (`in`); f21→39 nắm tay vung 2 lần (`lower_arm` X ±30°); f39→45 về P0.

### A7. `ride` — cưỡi rồng (lặp, 2,0 s = 60 khung)
Gắn `pelvis` vào socket `sk_saddle` của rồng. Tư thế giữ: ngồi (`thigh` X +80°, chân kẹp Z ±25°), tay trái nắm (`hand` gần cổ rồng), tay phải tự do. Chuyển động: thân lắc X ±3° và Y ±2° chu kỳ 2 s; khi rồng `attack` hoặc `skill`, phát lớp additive "ngả người" (`spine_01` X −15°, 6 khung) đồng bộ khung đầu clip của rồng. Không bao giờ che `sk_head_top` của rồng (biểu tượng trạng thái).

### A8. `hammer` — gõ búa (lặp, 1,0 s = 30 khung, thợ xây, `ev_hammer` f12)
| Khung | Chuyển động | Easing |
|---:|---|---|
| 0→9 | Nâng búa: `upper_arm` phải X −140°, `spine_01` X +10° (ngả ra sau) | `in` |
| 9→12 | Bổ xuống: tay về X −20°, `spine_01` X −15° | `out` |
| 12 | **`ev_hammer`**: tia gỗ/đá, cue gõ (chỉ thợ gần camera) | |
| 12→14 | Giữ (lực dội) | `step` |
| 14→30 | Về tư thế nâng chuẩn bị | `inout` |

### A9. `carry` — khiêng (lặp, 1,0 s = 30 khung)
Như `walk` nhưng hai tay giữ prop trước ngực (`upper_arm` X −40°, `lower_arm` X −90°), tay không vung; thân nghiêng ra sau X +6° vì nặng; nảy thân 0,02 m.

### A10. `rest` — nghỉ (lặp, 3,0 s = 90 khung)
Ngồi bệt (`pelvis` hạ 0,45 m, `thigh` X +85°), tay chống ra sau; thở như `idle`; f40→60 lau trán bằng tay phải (`upper_arm` X −120°, `lower_arm` Z quét 30°).

### A11. `talk` — nói (lặp, 2,0 s = 60 khung, NPC)
Đầu gật nhỏ X ±4° chu kỳ 0,5 s; tay ra hiệu xen kẽ: f0→15 tay phải mở lòng bàn tay (`lower_arm` X −60°), f30→45 tay trái. Miệng mở/đóng bằng texture theo nhịp 0,2 s.

---

## B. Quái
Quái dùng lại rig rồng dùng chung clip chiến đấu của rig đó (AN07 §1, §2, §6–9) với hệ số dáng riêng. Bảng dưới chỉ cho 3 rig quái riêng và hệ số của quái trên rig rồng.

### B1. `ARP` — côn trùng nhiều chân (bọ, cua, nhện, bọ điện, Vua Bọ)
| Clip | Dài | Keyframe chính |
|---|---:|---|
| `idle` | 2,0 s | Thân `body` X ±2° chu kỳ 2 s; `mandible_l/r` Z mở/khép ±10° mỗi 0,5 s; râu (shader) rung |
| `walk` | 0,6 s | Dáng ba chân luân phiên: nhóm A (trước trái, giữa phải, sau trái) tiếp đất 0 %, nhóm B 50 %; mỗi chân `upper` Z ±20° (quét ngang), `lower` X −30° khi nhấc; thân không nảy, lắc Y ±3°. Cua dùng cùng clip nhưng xoay `root` 90° (đi ngang) |
| `attack` | 1,0 s | f0→12 nhấc thân trước 0,08 m, hàm mở ±30°; f12→15 lao +0,2 m, hàm kẹp; **`ev_contact` f15** |
| `skill` | 1,0 s | f0→15 thân trước dựng X +30°, `abdomen` X −20° (cong đuôi bọ cạp); f15→18 chúc tới; **`ev_release` f18** |
| `hit` | 0,3 s | `body` X −10°, chân co nhanh 3 khung |
| `defeat` | 1,2 s | Lật ngửa: `root` Y 0 → 180° trong f6→24 (`in`), chân co quắp; **`ev_down` f24**; chân đạp nhẹ 2 lần rồi dừng |

### B2. `GLM` — golem hai tay (golem, hộ vệ đá, Hộ Thần Đảo)
| Clip | Dài | Keyframe chính |
|---|---:|---|
| `idle` | 3,0 s | Đứng hơi khom (`spine` X −8°), tay buông dài; các khối đá trôi nổi quanh vai (shader, không xương) lơ lửng ±0,02 m |
| `walk` | 1,2 s | Bước nặng như HQD: `pelvis` lún 0,05 m ở mỗi `ev_foot`, vai lắc Z ±8° theo chân; tay vung ngược ±15° |
| `attack` | 1,0 s | f0→12 hai tay nâng lên đầu (`upper_arm` X −160°), ngả sau; f12→15 nện xuống đất; **`ev_contact` f15**, bụi + rung nhẹ |
| `skill` | 1,0 s | f0→15 hai tay khoanh trước ngực, ánh sáng lõi ngực (`sk_chest`) tăng; f15→18 dang tay bung; **`ev_release` f18** |
| `hit` | 0,3 s | ×0,4 (rất ít giật); mảnh đá nhỏ văng ở `sk_hit` |
| `defeat` | 1,2 s | Quỳ một gối (f0→12), đổ sụp phía trước (f12→24, `in`), **`ev_down` f24**; khối đá trôi rơi xuống đất |

### B3. `SPR` — linh thể lơ lửng (hồn sương, bóng đêm, linh thú gió)
Gần như toàn bộ chuyển động procedural; clip chỉ có 6 xương.

| Clip | Dài | Keyframe chính |
|---|---:|---|
| `idle` | 2,0 s | `body` lơ lửng ±0,06 m (`inout`); `trail_01..03` sóng Z 15°, trễ 4 khung |
| `walk` (trôi) | 1,4 s | Thân nghiêng tới X −15°, đuôi khói kéo dài (sóng 25°); không có `ev_foot` |
| `attack` | 1,0 s | f0→12 co lại (vật liệu mờ đi 30 %, `body` lùi −0,15 m); f12→15 lao xuyên +0,3 m; **`ev_contact` f15** |
| `skill` | 1,0 s | f0→15 xoay tròn quanh trục dọc `body` Z 360°, phình to (shader), **`ev_release` f18** tỏa vòng |
| `hit` | 0,3 s | Vật liệu nhiễu (dissolve 20 %) 3 khung; `body` giật −0,05 m |
| `defeat` | 1,2 s | Tan dần: dissolve 0 → 100 % từ f6 tới f36; **`ev_down` f24**; không có thân nằm lại |

### B4. Quái trên rig rồng
| Quái | Rig | Hệ số dáng |
|---|---|---|
| Sói rêu, Thằn lằn lửa, Kỳ nhông sét | QWL | Đầu thấp −10°, gồng vai; `walk` bước ngắn hơn 20 %, thân hạ 0,05 m (đi rình) |
| Dơi đá | QWG | Cánh luôn bung hờ Z +30°; `idle` lơ lửng sát đất ±0,05 m |
| Quái thú vực, Bóng Núi | HQD | Như Thạch long nhưng đầu thấp −15°, `idle` thở mạnh ×1,5 |
| Rắn gai | SRP | Thân thấp sát đất; mào thay bằng gai (mesh) |
| Diều gió, Cú băng | FBP | Cánh lớn hơn (mesh), đầu xoay 90° kiểu cú ở `idle` f30 |
| Cá sấu bùn, Hải Vương | AQD | Đầu thấp, `jaw` mở hờ −8° |

---

## C. Boss: `telegraph` (lặp, 0,5 s = 15 khung)
Phát suốt `telegraph_seconds` của pha (1,5–2,0 s, `boss_profiles.json`), bắt đầu đúng tick pha. Tư thế phải **khác hẳn mọi tư thế khác** của boss.

| Khung | Chuyển động | Easing |
|---:|---|---|
| 0→7 | Gồng: thân phình (`chest` X +10° hoặc `body` nâng 0,05 m), rung Y ±2° | `inout` |
| 7→15 | Nén lại, rung tiếp | `inout` |
| suốt | Vật liệu phát sáng theo hành động: khiên = xanh băng, tăng công = đỏ cam, hồi máu = lục | `lin` |

| Boss | Rig | Tư thế telegraph theo hành động pha |
|---|---|---|
| ENM_021 Vua Bọ | ARP | `self_shield`: thu chân, cúp mai (`body` hạ 0,1 m), mai sáng |
| ENM_022 Golem Cổ | GLM | `self_atk_buff`: hai tay nắm đấm giơ ngang ngực, lõi đỏ · `self_shield`: hai tay bắt chéo che mặt |
| ENM_023 Hải Vương | AQD | `self_heal`: ngẩng đầu, vây xòe, nước xoáy quanh thân · `self_atk_buff`: hạ đầu, hàm mở −30° |
| ENM_024 Bóng Núi | HQD | `self_atk_buff`: dựng hai chân trước, đầu ngẩng · `self_shield`: nằm phục, giáp đá phát sáng |
| ENM_025 Hộ Thần Đảo | GLM | Ba pha: khiên (bắt chéo tay), tăng công (nắm đấm), hồi máu (dang tay, ánh sáng lục từ đất lên) |

Khi bật giảm chuyển động: bỏ lặp `telegraph`, giữ tư thế khung 7 tĩnh + decal + chữ `warning_vi` + âm (AN04 §3).
