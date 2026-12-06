# AN07 — Bảng keyframe clip rồng

**Trạng thái:** đề xuất, là đầu vào trực tiếp cho script `tools/blender/anim/<MÃ>/<clip>.py` (AN05 §2). Mỗi clip gồm: mục đích người chơi phải đọc được, dòng thời gian keyframe dùng chung cho cả 6 họ, rồi bảng giá trị riêng từng họ. Số liệu là điểm xuất phát; chỉnh sau khi xem GIF trên máy thật ở bước A0/A1.

## 0. Quy ước
| Mục | Quy ước |
|---|---|
| Khung hình | 30 fps. `f12` = khung 12 = 0,4 s. Marker luôn ở khung chia hết cho 3 (bội số 0,1 s) |
| Trục xoay (local của xương) | **X = gật** (+ ngẩng lên, − cúi xuống) · **Y = nghiêng** (+ nghiêng phải) · **Z = quay** (+ quay trái) |
| Tịnh tiến | Chỉ các xương trong danh sách "kênh vị trí được phép" của rig được tịnh tiến: `pelvis` (QWL, QWG, HQD, AQD, FBP), `neck_01` (FBP, gật đầu kiểu chim), `spine_01` (SRP). Đơn vị mét ở kích thước tham chiếu của rig. `root` luôn đứng yên (in-place). Mọi xương khác chỉ có kênh xoay ([AN10 §2](AN10-Skeleton-Contract-Appearance.md)) |
| Easing | `lin` tuyến tính · `in` chậm đầu nhanh cuối · `out` nhanh đầu chậm cuối · `inout` chậm hai đầu · `back` vượt quá rồi về (overshoot) · `step` nhảy |
| Đuôi và chuỗi | "Sóng đuôi A°, trễ k khung" = mỗi đốt sau lặp lại đốt trước với trễ k khung và biên độ ×0,85 |
| Tư thế gốc | **P0 Đứng**: tư thế `idle` khung 0. Mọi clip one-shot bắt đầu và kết thúc gần P0 để crossfade không giật |
| Nguyên tắc đọc | Mỗi hành động có 3 nhịp: **chuẩn bị** (ngược hướng, chậm) → **hành động** (nhanh, 2–4 khung) → **lắng** (vượt nhẹ rồi về). Tư thế chính phải đọc được bằng bóng đen ở zoom xa |

Tên xương viết tắt trong bảng: `upper`/`lower`/`foot` = `leg_<fl|fr|hl|hr>_<…>` (với AQD là `fin_<…>_upper/lower`), `thigh`/`shin`/`tarsus`/`toe` = `leg_<l|r>_<…>` của FBP, `wing_upper` = `wing_<l|r>_upper`. Tên đầy đủ theo hợp đồng [AN10 §2.3](AN10-Skeleton-Contract-Appearance.md).

Ký hiệu họ: **QWL** Lâm long · **QWG** Dực long · **HQD** Thạch long · **SRP** Xà long · **FBP** Vũ long · **AQD** Hải long.

---

## 1. `idle` — đứng thở (lặp, 3,0 s = 90 khung)
**Người chơi đọc được:** rồng khỏe, đang sống, bình tĩnh.

| Khung | t (s) | Tư thế | Chuyển động | Easing |
|---:|---:|---|---|---|
| 0 | 0,0 | P0 Đứng | Ngực ở mức thở ra | — |
| 0→45 | 0,0→1,5 | Hít vào | `chest` scale không dùng; thay bằng `spine_02` X +A_thở, `pelvis` Z +nảy | `inout` |
| 30 | 1,0 | Liếc | `head` Z +8° (nhìn sang trái), `neck_02` Z +4° | `inout` |
| 45→90 | 1,5→3,0 | Thở ra | Ngược lại về P0 | `inout` |
| 60 | 2,0 | Liếc về | `head` Z về 0 | `inout` |
| 0→90 | suốt | Đuôi | Sóng đuôi chu kỳ 3,0 s (1 vòng), trễ 3 khung | `lin` (sin) |

Khung 90 = khung 0 (sai lệch < 0,5°).

| Họ | A_thở (`spine_02` X) | Nảy `pelvis` | Đầu khi đứng | Đuôi | Đặc thù |
|---|---:|---:|---|---|---|
| QWL | 3° | +0,010 m | Ngẩng +6° | Sóng 10°, trễ 3 | Lá trên sừng không có xương; rung bằng shader gió |
| QWG | 3° | +0,012 m | Ngẩng +10° | Sóng 8°, trễ 3 | Cánh gập: `wing_upper` X −70°; f45 cánh "thở" mở thêm 5° |
| HQD | 2° | +0,006 m | Hạ −4° (nặng nề) | Sóng 5°, trễ 4 | Không liếc ở f30 mà chỉ chớp mắt (đầu nặng); `jaw` −2° (thở bằng miệng) |
| SRP | 4° trên `spine_08..10` | — | Đầu cao 0,9 m, cổ cong chữ S | Thân sóng ngang 6°, trễ 2, chu kỳ 3,0 s | `crest` Y ±5° theo nhịp thở |
| FBP | 3° | +0,015 m | Ngẩng +12° | Sóng 8°, trễ 3 | Liếc nhanh kiểu chim: `head` Z nhảy +15° ở f30 trong **3 khung** (`out`), giữ, về ở f60 trong 3 khung |
| AQD | 2° | +0,008 m | Ngẩng +4° | Sóng ngang 12°, trễ 3 | Vây trước X ±4° theo nhịp thở; `fin_dorsal` Y ±3° |

---

## 2. `walk` — đi (lặp, 1 chu kỳ)
**Người chơi đọc được:** rồng đang đi đến đâu đó; nhận ra họ chỉ qua dáng đi.

Chu kỳ chuẩn (AN02 §3): QWL 0,8 s · QWG 1,0 s · HQD 1,2 s · SRP 1,2 s · FBP 0,6 s · AQD 1,0 s (số khung chẵn để nửa chu kỳ rơi đúng khung). Clip xuất đúng độ dài chu kỳ của họ; marker `ev_foot_l` ở 0 % chu kỳ, `ev_foot_r` ở 50 %. Marker bước chân không gắn với tick trận nên không cần là bội số 0,1 s.

### 2.1 Bốn chân (QWL, QWG, HQD, AQD)
Thứ tự đặt chân (dáng bước 4 nhịp): sau trái 0 % → trước trái 25 % → sau phải 50 % → trước phải 75 %.

| % chu kỳ | Chân đang đặt | Chân đang nhấc | Thân |
|---:|---|---|---|
| 0 | Sau trái tiếp đất (`ev_foot_l`) | Trước phải ở đỉnh nhấc | `pelvis` thấp nhất, Y nghiêng về trái |
| 25 | Trước trái tiếp đất | Sau phải nhấc | `chest` thấp nhất; `head` gật xuống |
| 50 | Sau phải tiếp đất (`ev_foot_r`) | Trước trái ở đỉnh | `pelvis` thấp nhất, Y nghiêng về phải |
| 75 | Trước phải tiếp đất | Sau trái nhấc | `chest` thấp nhất; `head` gật xuống |

Mỗi chân: `upper` X quét từ +S (đưa tới) tới −S (đẩy sau); khi nhấc, `lower` X gập −G và `foot` X +F để bàn chân không cào đất. Đỉnh nhấc ở 1/4 chu kỳ sau khi rời đất.

| Họ | S quét | G gập | Nảy thân | Gật đầu | Đuôi | Đặc thù |
|---|---:|---:|---:|---:|---|---|
| QWL | 25° | 40° | 0,03 m (`out` lên, `in` xuống) | 3° | Sóng ngang 12°, trễ 3 | Bước ngắn, nảy rõ, vui vẻ |
| QWG | 22° | 35° | 0,02 m | 4° | Sóng 10° | Cánh gập; `wing_upper` Z ±3° lắc nhẹ ngược pha vai |
| HQD | 18° | 30° | 0,01 m lên nhưng **lún 0,04 m** ở mỗi khung tiếp đất (2 khung, `out`) | 2° | Sóng 5°, trễ 4 | Vai lắc Y ±4°; marker bước dùng cue bước nặng |
| AQD | 20° (vây) | 20° | 0,015 m | 2° | Sóng ngang 18°, trễ 2 (đuôi chèo dẫn nhịp) | Thân uốn Z ±6° theo đuôi, như cá sấu |

### 2.2 Xà long (SRP)
Không chân. Sóng uốn ngang (Z) chạy từ đầu về đuôi.

| Thông số | Giá trị |
|---|---|
| Biên độ đốt | `spine_01..04` 8°, `spine_05..10` 14°, `spine_11..14` 18° |
| Lệch pha | Mỗi đốt trễ 1/14 chu kỳ so với đốt trước (đúng 1 bước sóng trên thân) |
| Đầu | Giữ hướng ổn định: `head` Z bù ngược `spine_01` (−100 %) để đầu không lắc |
| Thân | Không nảy; `spine_01` tịnh tiến ngang ±0,03 m theo sóng |
| Marker | `ev_foot_l` / `ev_foot_r` ở 0 % / 50 % dùng cho tiếng trườn |

### 2.3 Vũ long (FBP)
Hai chân luân phiên: trái tiếp đất 0 %, phải 50 %.

| Thông số | Giá trị |
|---|---|
| `thigh` X | ±35° |
| `shin` X khi nhấc | gập −50°; `tarsus` +40°; `toe` cuộn −30° khi nhấc, duỗi khi đặt |
| Gật đầu kiểu chim | `neck_01` tịnh tiến tới 0,04 m khi chân đặt (2 khung, `out`), lùi về trong 6 khung (`in`): đầu "giữ" trong không gian |
| Thân | Nảy 0,02 m, nghiêng Y ±5° về chân trụ |
| Cánh nhỏ | Gập, lắc ±4° |
| Đuôi | Sóng dọc (X) 6°, đối pha thân |

---

## 3. `sleep` — ngủ (lặp, 4,0 s = 120 khung)
**Người chơi đọc được:** rồng đang ngủ, đừng giao việc. Vào/ra bằng crossfade 0,5 s từ `idle` (AN03 §1.3), không có clip nằm xuống riêng.

| Khung | t (s) | Chuyển động | Easing |
|---:|---:|---|---|
| 0→60 | 0→2,0 | Hít vào chậm: `spine_02` X +A, đuôi khẽ quét 3° | `inout` |
| 60→120 | 2,0→4,0 | Thở ra | `inout` |
| 80 | 2,7 | `head` gãi nhẹ: Y +3° rồi về ở f95 (giấc ngủ không cứng đờ) | `inout` |

| Họ | Tư thế ngủ (pose giữ suốt clip) | A thở |
|---|---|---:|
| QWL | Nằm sấp, 4 chân gập dưới bụng (`upper` X −80°, `lower` +120°), `pelvis` hạ 0,25 m, đầu gối lên chân trước, đuôi vòng quanh thân (sóng Z tĩnh 25°/đốt) | 3° |
| QWG | Như QWL, cánh khép phủ lưng (`wing_upper` X −80°, `wing_fore` Z +20°), đầu rúc dưới cánh trái (`neck_01` Z +35°) | 3° |
| HQD | Nằm phịch, chân duỗi sang hai bên, cằm chạm đất (`head` X −10°, `pelvis` hạ 0,45 m) | 2° |
| SRP | Cuộn tròn: `spine_01..14` Z cộng dồn 360° (≈ 26°/đốt), đầu đặt trên vòng ngoài | 4° tại `spine_06..09` |
| FBP | Ngồi xổm trên hai chân gập, đầu quay ra sau rúc vào lưng (`neck_01` Z +150° chia cho `neck_01/02`) | 3° |
| AQD | Nằm sấp như cá sấu, vây xòe ngang, đuôi duỗi thẳng ra sau | 2° |

---

## 4. `eat` — ăn (one-shot lặp được, 0,8 s = 24 khung)
**Người chơi đọc được:** thức ăn đã vào miệng (khớp UX06 ≤ 800 ms). Marker `ev_bite` f9.

| Khung | t (s) | Tư thế | Chuyển động | Easing |
|---:|---:|---|---|---|
| 0 | 0,0 | P0 | | |
| 0→6 | 0→0,2 | Cúi | `neck_01` X −25°, `neck_02` X −15°, `head` X −20°; `jaw` mở −25° | `in` |
| 6→9 | 0,2→0,3 | Đớp | `jaw` đóng 0° trong 3 khung | `out` |
| 9 | 0,3 | **`ev_bite`** | Cue `feed`, hạt vụn ở `sk_mouth` | |
| 9→18 | 0,3→0,6 | Ngẩng nhai | Cổ về −5°; `jaw` nhai 2 lần (−8° ↔ 0°, mỗi lần 4 khung) | `inout` |
| 18→24 | 0,6→0,8 | Về P0 | | `out` |

| Họ | Khác biệt |
|---|---|
| QWL | Như bảng. Tai/lá rung khi nhai (shader) |
| QWG | Cánh mở hé 10° lúc cúi để giữ thăng bằng |
| HQD | Cúi chậm hơn (khung 0→8), đớp mạnh: `jaw` mở −35°; thân lún 0,02 m ở `ev_bite` |
| SRP | Thân trước `spine_01..03` uốn X −20° xuống thay vì cổ; đầu lao tới 0,1 m |
| FBP | Mổ 2 lần nhanh (f3 và f9), `ev_bite` ở lần thứ hai |
| AQD | Hất đầu ngang Z ±15° khi đớp như cá sấu |

---

## 5. `work` — làm việc (lặp, 2,0 s = 60 khung)
**Người chơi đọc được:** rồng đang góp sức. Một clip cho mọi loại việc; prop/VFX phân biệt loại việc (AN02 §5). Marker `ev_work` f18 và f48.

| Khung | t (s) | Tư thế | Chuyển động | Easing |
|---:|---:|---|---|---|
| 0→15 | 0→0,5 | Gồng | Thân lùi: `pelvis` −0,05 m, `chest` X +8°, đầu ngẩng +10° | `in` |
| 15→18 | 0,5→0,6 | Dồn lực | Thân lao tới +0,08 m, đầu/chi trước "đập" xuống | `out` |
| 18 | 0,6 | **`ev_work`** | Bụi + cue gõ/đẩy | |
| 18→30 | 0,6→1,0 | Lắng | Về P0, vượt 10 % | `back` |
| 30→60 | 1,0→2,0 | Lặp nhịp 2 | Như 0→30, `ev_work` ở f48 | |

| Họ | Động tác "đập" |
|---|---|
| QWL | Hai chân trước dậm (upper X +30° → −10°) |
| QWG | Đập cánh một nhịp (`wing_upper` X −70° → −20° → −70°) tạo gió |
| HQD | Húc đầu xuống (`head` X −25°), thân lún 0,03 m |
| SRP | Quất thân trước (`spine_01..05` Z +20° → −10°) |
| FBP | Mổ/cào bằng một chân (`thigh` X +40°) |
| AQD | Quẫy đuôi (`tail_01..fin` Z +25° → −25°) |

---

## 6. `attack` — đòn thường (one-shot, 1,0 s = 30 khung)
**Người chơi đọc được:** ai đánh ai, đòn chạm lúc nào. **`ev_contact` f15 = 0,5 s = windup 0,4 + commit 0,1** (`basic_attacks.json`).

| Khung | t (s) | Nhịp | Chuyển động chung | Easing |
|---:|---:|---|---|---|
| 0→12 | 0→0,4 | **Chuẩn bị (windup)** | Lùi người và nạp lực, ngược hướng đòn | `in` |
| 12→15 | 0,4→0,5 | **Ra đòn (commit)** | Lao tới hết tầm trong 3 khung | `out` |
| 15 | 0,5 | **`ev_contact`** | Giữ tư thế đánh 2 khung (hitstop thị giác; ở 2× còn 1 khung, 4× bỏ; chí mạng 3 khung, AN09 AN-D08) | `step` |
| 17→27 | 0,57→0,9 | Hồi | Kéo về, vượt nhẹ | `back` |
| 27→30 | 0,9→1,0 | Về P0 | Sau đó crossfade 0,2 s sang `idle` | `inout` |

| Họ | Đòn | f0→12 chuẩn bị | f12→15 ra đòn | Ghi chú |
|---|---|---|---|---|
| QWL | Cắn (ATK_001) | `pelvis` −0,08 m, `neck_01` X +15°, `jaw` mở −30° | `pelvis` +0,25 m, cổ duỗi X −10°, `jaw` đóng ở f15 | Chân sau đạp (`upper` X −30°) |
| QWG | Vồ (ATK_002) | Bung cánh (`wing_upper` X 0°, Z +60°), ngồi xuống 0,1 m | Lao +0,35 m, hai chân trước vồ (`upper` X +50°) | Cánh khép lại f17→24 |
| HQD | Húc (ATK_003) | Lùi −0,12 m, đầu cúi X −30°, chân trước cào đất 1 lần (f3→9) | Húc +0,3 m, đầu hất lên X +15° ở f15 | Lắng 6 khung (nặng), lún 0,03 m |
| SRP | Quật đuôi (ATK_004, tầm 2 ô) | Cuộn chữ C: `spine_06..14` Z +25°/đốt, đầu quay về mục tiêu | Duỗi quật: sóng Z −40° chạy từ `spine_06` tới `spine_14` trong 3 khung | Đuôi chạm ở f15 |
| FBP | Mổ (ATK_005) | Rụt cổ: `neck_01` tịnh tiến −0,08 m, mào dựng | Mổ: cổ phóng +0,15 m, `head` X −25° | Nhanh nhất, lắng 3 khung |
| AQD | Quất vây (ATK_006) | Xoay thân Z −35° (quay lưng nửa vòng) | Xoay Z +40° quét vây/đuôi ngang | Đuôi chèo vẽ cung |

---

## 7. `skill` — kỹ năng chủ động (one-shot, 1,0 s = 30 khung)
**Người chơi đọc được:** đây là chiêu đặc biệt, khác đòn thường. **`ev_cast` f0, `ev_release` f18 = 0,6 s = windup 0,5 + commit 0,1** (`skills.json`).

| Khung | t (s) | Nhịp | Chuyển động chung | Easing |
|---:|---:|---|---|---|
| 0 | 0,0 | **`ev_cast`** | VFX tụ lực màu nguyên tố bắt đầu ở `sk_chest`/`sk_mouth` | |
| 0→15 | 0→0,5 | Tụ lực | Tư thế "phồng to" (ngẩng, bung) — khác hẳn đòn thường để đọc được | `inout` |
| 15→18 | 0,5→0,6 | Phóng | Đầu/thân hướng mục tiêu trong 3 khung | `out` |
| 18 | 0,6 | **`ev_release`** | VFX mẫu (AN04 §4.1) bắt đầu | |
| 18→30 | 0,6→1,0 | Hồi | Về P0 | `inout` |

| Họ | Tụ lực (f0→15) | Phóng (f15→18) |
|---|---|---|
| QWL | Ngẩng cao (`neck_01` X +30°), sừng lá sáng (emission 0→1) | Đầu chúc tới X −15°, `jaw` mở −35° |
| QWG | Đứng thẳng nửa người: `pelvis` X +25°, cánh bung tối đa (Z +80°) | Đập cánh một nhịp, đầu phóng tới |
| HQD | Dựng hai chân trước lên 0,3 m (`chest` X +20°) | Dậm xuống ở f18, lún 0,05 m, rung camera nếu là kỹ năng vùng |
| SRP | Dựng thân trước thẳng đứng (`spine_01..05` X +15°/đốt), mào xòe (`crest` X +30°) | Lao đầu xuống về mục tiêu |
| FBP | Xòe cánh nhỏ và mào, nhón chân (`pelvis` +0,05 m) | Rướn cổ tới |
| AQD | Ngẩng đầu, đuôi chèo cong lên (X +30°) | Hất đầu và đuôi cùng lúc |

Kỹ năng tự buff/khiên (`target: self`): dùng cùng clip, nhưng ở f15→18 không chúc về mục tiêu mà ưỡn ngực (`chest` X +10°).

---

## 8. `hit` — trúng đòn (additive, 0,3 s = 9 khung)
**Người chơi đọc được:** con này vừa bị đánh. Cộng lên clip đang chạy, không cắt đòn của chính nó.

| Khung | t (s) | Chuyển động (giá trị cộng thêm) | Easing |
|---:|---:|---|---|
| 0→2 | 0→0,07 | `chest` X −8°, `head` X −12°, `pelvis` lùi −0,04 m theo hướng đòn | `out` |
| 2→9 | 0,07→0,3 | Về 0 | `in` |
| 0→4 | | Mắt nhắm (đổi texture), vật liệu chớp trắng 2 khung (tắt khi giảm chuyển động) | `step` |

Hệ số theo họ: QWL ×1,0 · QWG ×1,0 (cánh giật Z −10°) · HQD ×0,5 (nặng, ít giật) · SRP ×1,2 (thân uốn lan 3 đốt) · FBP ×1,2 (lông xù: mào X +20°) · AQD ×0,8. Chí mạng: ×1,5 và giữ 1 khung thêm.

---

## 9. `defeat` — gục (one-shot giữ khung cuối, 1,2 s = 36 khung)
**Người chơi đọc được:** rồng kiệt sức, ra khỏi trận. **Không chết, không máu** (D06). Marker `ev_down` f24.

| Khung | t (s) | Tư thế | Chuyển động | Easing |
|---:|---:|---|---|---|
| 0→9 | 0→0,3 | Lảo đảo | `pelvis` Y +10° rồi −8°, đầu lắc Z ±12° | `inout` |
| 9→21 | 0,3→0,7 | Khuỵu | Chân sau gập trước, thân trước hạ theo | `in` |
| 21→24 | 0,7→0,8 | Chạm đất | `pelvis` hạ hết; nảy 0,02 m | `out` |
| 24 | 0,8 | **`ev_down`** | Bụi, cue `defeat`, biểu tượng "kiệt sức" ở `sk_head_top` | |
| 24→36 | 0,8→1,2 | Nằm | Đầu đặt xuống, mắt nhắm, thở rất chậm (giữ ở khung cuối) | `out` |

Tư thế nằm dùng lại tư thế `sleep` của họ nhưng nghiêng Y 15° và đuôi duỗi thẳng (khác ngủ để không nhầm).

---

## 10. `hatch` — nở (one-shot, 2,0 s = 60 khung)
**Người chơi đọc được:** rồng con ra đời. Rồng ở scale sơ sinh 0,35 với offset đầu 1,30 (AN01 §4). Vỏ trứng là prop riêng có animation đồng bộ.

| Khung | t (s) | Rồng | Vỏ trứng | Easing |
|---:|---:|---|---|---|
| 0→12 | 0→0,4 | Cuộn tròn trong trứng (tư thế `sleep` co chặt), ẩn | Lắc Z ±8° 3 lần, vết nứt sáng dần | `inout` |
| 12 | 0,4 | | **`ev_break`**: nắp vỏ bật lên 0,15 m, xoay X +60° | `out` |
| 12→30 | 0,4→1,0 | Đầu nhô ra: `neck_01` X 0 → +20°, chớp mắt 2 lần | Nửa trên rơi xuống đất, nảy 1 lần | `out` |
| 30 | 1,0 | **`ev_reveal`**: VFX sáng màu nguyên tố, cue `hatch` | Nửa dưới tách 2 mảnh | |
| 30→45 | 1,0→1,5 | Lắc đầu Z ±20° (rũ vỏ), chân bước ra khỏi vỏ | Mảnh vỏ mờ dần | `inout` |
| 45→60 | 1,5→2,0 | Ngẩng nhìn camera, `jaw` mở "kêu" nhỏ, về P0 sơ sinh | Biến mất | `back` |

Khác biệt họ: QWG rũ đôi cánh nhỏ ở f40; SRP trườn ra (sóng thân) thay vì bước; FBP nhảy ra bằng hai chân ở f38; AQD lắc đầu như rũ nước (VFX giọt nước).

---

## 11. `happy` — vui (one-shot, 1,5 s = 45 khung, clip mở rộng)
| Khung | Chuyển động | Easing |
|---:|---|---|
| 0→6 | Hạ người 0,04 m (lấy đà) | `in` |
| 6→15 | Nảy lên 0,08 m (QWL, FBP: nhảy rời đất 0,12 m), đầu ngẩng +15° | `out` |
| 15→21 | Tiếp đất, lún 0,03 m | `in` |
| 21→39 | Vẫy đuôi nhanh: sóng 25°, chu kỳ 0,3 s, 2 vòng; đầu nghiêng Y ±10° | `lin` |
| 39→45 | Về P0 | `inout` |

QWG vỗ cánh 2 lần thay vì nhảy; HQD không nhảy, chỉ dậm hai chân trước luân phiên; SRP uốn thân thành vòng sóng nhanh; AQD quẫy đuôi tung giọt nước (VFX).

## 12. `tired` — mệt (lặp, 3,0 s = 90 khung, clip mở rộng)
Tư thế giữ: đầu cúi X −15°, `pelvis` hạ 0,05 m, đuôi kéo lê (sóng 3°), mắt lim dim (texture nửa nhắm). Thở dài 1 lần mỗi chu kỳ: f0→30 hít sâu (`spine_02` X +5°), f30→50 thở hắt (về 0 nhanh, `out`), f50→90 nghỉ. Biểu tượng "mệt" hoặc "đói" ở `sk_head_top` theo nguyên nhân (AN03 §1.2).

## 13. `victory` — thắng (one-shot, 1,5 s = 45 khung, clip mở rộng)
f0→12 ngẩng đầu +30° và hít vào; f12→30 gầm: `jaw` mở −40°, cánh/mào/vây bung tối đa, VFX hơi thở nhỏ màu nguyên tố từ `sk_mouth`; f30→45 về P0 kiêu hãnh (đầu giữ +10°). HQD dậm đất ở f12; SRP dựng thân như `skill`.

---

## 14. Kiểm tra từng clip trước khi duyệt
- Bóng đen ở zoom xa phân biệt được tư thế chính (chuẩn bị, ra đòn, gục, ngủ) với P0.
- Không trượt chân ở `walk` khi phát ở tốc độ di chuyển chuẩn.
- Marker trúng khung trong bảng (validator so với `animation_specs.json`).
- Clip lặp không giật ở điểm nối; clip one-shot kết thúc gần P0 (sai lệch < 5° mỗi xương).
- Sơ sinh (scale 0,35, đầu 1,30) chạy cùng clip vẫn không xuyên mesh.
