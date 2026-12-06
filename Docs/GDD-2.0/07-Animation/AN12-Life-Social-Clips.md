# AN12 — Clip đời sống và xã hội: sinh sản, tiến hóa, quan hệ, tính cách, nhu cầu, nước, thủ lĩnh, cảnh ngắn

**Trạng thái:** đề xuất, thông số đã chốt theo ủy quyền; chỉnh sau khi xem GIF ở bước A1/A4 (AN05). Bổ sung 29 clip cho 8 nhóm còn thiếu sau [AN11](AN11-Extended-Clips.md). Các luật hành vi đã có ở [AN03](AN03-State-Machines.md) và [AN06](AN06-Characters-Interactions.md) giữ nguyên; tài liệu này thay các chỗ trước đây "mượn tạm" `happy`, `sleep`, `tired` bằng clip riêng có thông số.

**Cách dùng:** định dạng keyframe, easing, công thức bpy và hệ số họ (biên độ xoay, tịnh tiến, nhịp, ánh xạ xương) dùng **y nguyên** [AN11 §0–1](AN11-Extended-Clips.md#0-định-dạng-thông-số). Bản máy đọc nằm chung file [`animation_keyframes.json`](../../../GameData/GCD-1.0/animation_keyframes.json) (nhóm H–O); `validate-keyframes.mjs` kiểm tra cả 49 clip.

Tóm tắt định dạng: khung ở 30 fps; `rot` là độ (X gật + ngẩng, Y nghiêng, Z quay + trái); `pos` là mét ở kích thước tham chiếu; `khung: giá trị (easing)`, không ghi easing nghĩa là `inout`. Tên xương là của Lâm long (QWL). Với Phi long (FBP), xương chân trước đổi thành cánh theo AN11 §1, nên động tác cào/giậm chân trước thành động tác vỗ cánh nhỏ; đó là chủ ý.

**Ngoài phạm vi:** mưa, tuyết, gió và các thời tiết khác. MASTER §5, D06.47 và ART_BIBLE §4 chỉ cho ngày đêm và sóng biển; khi nào duyệt thời tiết mới thì thêm nhóm clip riêng. Nhóm M chỉ phủ nước và sóng.


## 1. Sinh sản và trứng

### `nose_touch` — Hai rồng cụng mũi: chào thân thiết, xác nhận lai (`breed_start`, AN06 §4.3)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 45 khung = 1,5 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_touch` khung 24 |
| Kích hoạt | Bộ điều phối cặp đặt hai rồng đối mặt (AN06 §4.4), hai bên bắt đầu cùng khung; chênh độ cao đầu > 30 % thì dùng `greet_bow` |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Z | 0: 0 · 18: 0,06 (out) · 30: 0,06 · 45: 0 |
| `neck_01` | rot | X | 0: 0 · 18: −12 (out) · 30: −12 · 45: 0 |
| `head` | rot | X | 0: 0 · 18: −15 (out) · 24: −20 (in) · 30: −15 (out) · 45: 0 |
| `head` | rot | Y | 0: 0 · 18: 8 · 30: 8 · 45: 0 |
| `tail_01` | rot | Z | 0: 0 · 24: 12 (out) · 34: −12 · 45: 0 |

### `nest_prep` — Lót tổ: cào đất, dọn ổ trước khi đặt trứng
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Lặp |
| Độ dài (họ tham chiếu) | 40 khung = 1,333 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_scratch_l` khung 8, `ev_scratch_r` khung 28 |
| Kích hoạt | Pha "Có trứng" (`breed_finish`): mẹ (hoặc bên bất kỳ nếu loài không phân giới) lặp 2 vòng (2,7 s) ở tổ rồi `egg_guard` |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: −0,05 (const) · 40: −0,05 (const) |
| `neck_01` | rot | X | 0: −15 (const) · 40: −15 (const) |
| `head` | rot | X | 0: −20 · 10: −28 · 20: −20 · 30: −28 · 40: −20 |
| `leg_fl_upper` | rot | X | 0: 0 · 5: 35 (out) · 10: −15 (in) · 15: 0 · 40: 0 |
| `leg_fl_lower` | rot | X | 0: 0 · 5: −40 (out) · 10: 10 (in) · 15: 0 · 40: 0 |
| `leg_fr_upper` | rot | X | 0: 0 · 20: 0 · 25: 35 (out) · 30: −15 (in) · 35: 0 · 40: 0 |
| `leg_fr_lower` | rot | X | 0: 0 · 20: 0 · 25: −40 (out) · 30: 10 (in) · 35: 0 · 40: 0 |
| `tail_01` | rot | Z | 0: 6 · 20: −6 · 40: 6 |

### `egg_guard` — Nằm cuộn quanh trứng, thỉnh thoảng nhìn quanh
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Lặp |
| Độ dài (họ tham chiếu) | 120 khung = 4 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Sau `nest_prep`, tối đa 20 s, hoặc khi người chơi mở tổ rồng; bố/mẹ đang rảnh và gần tổ |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: −0,15 (const) · 120: −0,15 (const) |
| `spine_02` | rot | Z | 0: 12 (const) · 120: 12 (const) |
| `tail_01` | rot | Z | 0: 30 (const) · 120: 30 (const) |
| `tail_02` | rot | Z | 0: 25 (const) · 120: 25 (const) |
| `tail_03` | rot | Z | 0: 20 (const) · 120: 20 (const) |
| `chest` | rot | X | 0: 0 · 30: 3 · 60: 0 · 90: 3 · 120: 0 |
| `head` | rot | X | 0: −10 · 60: −10 · 75: 5 · 105: 5 · 120: −10 |
| `head` | rot | Z | 0: 20 · 60: 20 · 75: −25 · 105: −25 · 120: 20 |
| `leg_fl_upper` | rot | X | 0: −35 (const) · 120: −35 (const) |
| `leg_fr_upper` | rot | X | 0: −35 (const) · 120: −35 (const) |
| `leg_hl_upper` | rot | X | 0: 40 (const) · 120: 40 (const) |
| `leg_hr_upper` | rot | X | 0: 40 (const) · 120: 40 (const) |

### `egg_nudge` — Đẩy nhẹ trứng bằng mũi
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_touch` khung 15 |
| Kích hoạt | Khi trứng còn ≤ 10 % thời gian ấp và bố/mẹ đứng gần tổ; mỗi 30–60 s một lần. `ev_touch` khởi động clip lắc trứng (AN02 §5) |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `neck_01` | rot | X | 0: 0 · 10: −20 (out) · 20: −20 · 30: 0 |
| `head` | rot | X | 0: 0 · 10: −15 (out) · 15: −25 (in) · 18: −15 (out) · 30: 0 |
| `pelvis` | pos | Z | 0: 0 · 15: 0,04 · 30: 0 |

### `parent_greet` — Bố/mẹ cúi chào con vừa nở
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 48 khung = 1,6 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_touch` khung 30 |
| Kích hoạt | Ngay sau `hatch` nếu bố/mẹ ở gần (≤ 6 ô); song song con phát `happy` |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `neck_01` | rot | X | 0: 0 · 18: −25 (out) · 36: −25 · 48: 0 |
| `head` | rot | X | 0: 0 · 18: −20 (out) · 30: −28 · 36: −20 · 48: 0 |
| `head` | rot | Y | 0: 0 · 24: 12 · 36: 12 · 48: 0 |
| `tail_01` | rot | Z | 0: 0 · 30: 15 · 36: −15 · 42: 10 · 48: 0 |

**Dòng thời gian cảnh lai (thay bảng AN06 §4.3, thời gian tính từ lúc người chơi xác nhận):**

| Thời điểm | Bố | Mẹ | Tổ, VFX |
|---|---|---|---|
| 0 → tới nơi | `walk` tới điểm cách tâm tổ 1,2 m × `stage_scale`, hai bên tổ | Như bố | Tổ sáng viền 0,3 s |
| Tới nơi | Xoay mặt nhau 0,3 s (AN06 §4.4) | Như bố | — |
| +0,3 s | `nose_touch` (hoặc `greet_bow` nếu chênh độ cao đầu > 30 %) | Cùng khung | `ev_touch`: vòng sáng hai màu nguyên tố chủ đạo, bán kính 0 → 1,0 m trong 0,4 s (`out`), giữ 0,6 s, mờ 0,4 s |
| +1,8 s | Về hành vi thường; biểu tượng hồi phục ở `sk_head_top` | Như bố | — |
| `breed_finish` | — | `nest_prep` ×2 vòng (2,7 s) | Trứng hiện ở `ev_scratch_r` vòng 2, scale 0 → 1 trong 0,3 s (`back`) |
| tiếp theo | `happy` nếu ở gần | `egg_guard` tối đa 20 s | Trứng lắc (AN02 §5) |
| Ấp ≤ 10 % còn lại | — | `egg_nudge` mỗi 30–60 s nếu gần | `ev_touch` → lắc trứng |
| Nở | `parent_greet` nếu ≤ 6 ô | `parent_greet` nếu ≤ 6 ô | Con: `hatch` rồi `happy` |

Một bên bận việc hoặc ngoài khung nhìn: bỏ bước đi tới, chỉ hiện vòng sáng ở tổ (AN06 §4.3). Không có cảnh giao phối; chỉ cụng mũi và ánh sáng.


## 2. Khoảnh khắc tiến hóa

### `evolve_enter` — Cuộn mình, kén sáng bao lại
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 60 khung = 2 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_cocoon` khung 48 |
| Kích hoạt | Máy chủ chuyển `TaskState` = tiến hóa (AN03 `Evolving`); `ev_cocoon` bật VFX kén, rồi lặp `evolve_cocoon` |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: 0 · 30: −0,12 (in) · 48: −0,2 (out) · 60: −0,2 |
| `spine_02` | rot | X | 0: 0 · 48: −15 · 60: −15 |
| `neck_01` | rot | X | 0: 0 · 48: −30 · 60: −30 |
| `head` | rot | X | 0: 0 · 12: 20 (out) · 48: −40 · 60: −40 |
| `tail_01` | rot | Z | 0: 0 · 48: 40 · 60: 40 |
| `tail_02` | rot | Z | 0: 0 · 48: 35 · 60: 35 |
| `leg_fl_upper` | rot | X | 0: 0 · 48: −40 · 60: −40 |
| `leg_fr_upper` | rot | X | 0: 0 · 48: −40 · 60: −40 |
| `leg_hl_upper` | rot | X | 0: 0 · 48: 45 · 60: 45 |
| `leg_hr_upper` | rot | X | 0: 0 · 48: 45 · 60: 45 |

### `evolve_cocoon` — Ngủ trong kén: thở chậm, chỉ thấy bóng qua kén
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Lặp |
| Độ dài (họ tham chiếu) | 90 khung = 3 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Suốt thời gian tiến hóa; thay cho `sleep` + VFX trong AN03 |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: −0,2 (const) · 90: −0,2 (const) |
| `spine_02` | rot | X | 0: −15 (const) · 90: −15 (const) |
| `neck_01` | rot | X | 0: −30 (const) · 90: −30 (const) |
| `head` | rot | X | 0: −40 (const) · 90: −40 (const) |
| `tail_01` | rot | Z | 0: 40 (const) · 90: 40 (const) |
| `tail_02` | rot | Z | 0: 35 (const) · 90: 35 (const) |
| `chest` | rot | X | 0: 0 · 45: 4 · 90: 0 |
| `leg_fl_upper` | rot | X | 0: −40 (const) · 90: −40 (const) |
| `leg_fr_upper` | rot | X | 0: −40 (const) · 90: −40 (const) |
| `leg_hl_upper` | rot | X | 0: 45 (const) · 90: 45 (const) |
| `leg_hr_upper` | rot | X | 0: 45 (const) · 90: 45 (const) |

### `evolve_burst` — Kén co lại, phá kén, bật dậy với hình mới
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 54 khung = 1,8 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_swap` khung 15, `ev_burst` khung 18 |
| Kích hoạt | Cue `evolution_success` (AN03 §3.2). `ev_swap` = khung chớp trắng 0,1 s ở mốc 0,5 s: `ApplyForm` đổi mesh/mô-đun (AN10 §7.3); `ev_burst` kén tan, rung camera nhẹ |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: −0,2 · 15: −0,24 (in) · 18: 0,12 (out) · 27: 0,04 (in) · 39: 0 · 54: 0 |
| `spine_02` | rot | X | 0: −15 · 15: −18 (in) · 18: 10 (out) · 39: 0 · 54: 0 |
| `chest` | rot | X | 0: 0 · 15: 0 · 18: 15 (out) · 39: 5 · 54: 0 |
| `neck_01` | rot | X | 0: −30 · 15: −32 (in) · 18: 15 (out) · 54: 5 |
| `head` | rot | X | 0: −40 · 15: −42 (in) · 18: 30 (out) · 33: 25 · 54: 10 |
| `jaw` | rot | X | 0: 0 · 18: 0 · 21: −25 (out) · 33: −25 · 42: 0 (in) · 54: 0 |
| `tail_01` | rot | Z | 0: 40 · 15: 42 · 18: −15 (out) · 33: 10 · 54: 0 |
| `tail_02` | rot | Z | 0: 35 · 15: 36 · 18: −10 (out) · 54: 0 |
| `leg_fl_upper` | rot | X | 0: −40 · 15: −40 · 18: 12 (out) · 33: 0 · 54: 0 |
| `leg_fr_upper` | rot | X | 0: −40 · 15: −40 · 18: 12 (out) · 33: 0 · 54: 0 |
| `leg_hl_upper` | rot | X | 0: 45 · 15: 45 · 18: −13,5 (out) · 33: 0 · 54: 0 |
| `leg_hr_upper` | rot | X | 0: 45 · 15: 45 · 18: −13,5 (out) · 33: 0 · 54: 0 |

### `evolve_pose` — Khoe hình mới cho camera
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 75 khung = 2,5 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_pose` khung 30 |
| Kích hoạt | Sau `evolve_burst`, thay `happy` của AN03 §3.2; camera theo bảng §8.3. Bảng so sánh hình thái mở ở `ev_pose` |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `chest` | rot | X | 0: 10 (const) · 75: 10 (const) |
| `head` | rot | X | 0: 10 · 30: 15 · 75: 10 |
| `head` | rot | Z | 0: 0 · 15: −25 · 45: 25 · 75: 0 |
| `pelvis` | pos | Y | 0: 0 · 30: 0,04 · 75: 0 |
| `tail_01` | rot | Z | 0: 0 · 20: 25 · 40: −25 · 60: 15 · 75: 0 |
| `tail_02` | rot | Z | 0: 0 · 24: 20 · 44: −20 · 64: 12 · 75: 0 |

**Dòng thời gian tiến hóa (thay bảng AN03 §3.2):**

| Pha | Clip | Thời lượng | Code |
|---|---|---:|---|
| Bắt đầu (`evolution_start`) | `evolve_enter` | 2,0 s | Kén bật ở `ev_cocoon` (1,6 s): shader kén alpha 0 → 1 trong 0,4 s |
| Đang tiến hóa | `evolve_cocoon` (lặp) | Theo máy chủ | Kén lặp, tốc độ shimmer 0,5 Hz |
| Thành công (`evolution_success`) | `evolve_burst` | 1,8 s | Bắt đầu tải mesh khi có receipt. `ev_swap` (0,5 s) chớp trắng 0,1 s + `ApplyForm`; chưa tải xong thì dừng clip ở f14 tối đa 2 s (AN10 §7.3). `ev_burst`: kén vỡ thành 24 mảnh sáng, rung camera biên độ 0,05 m, 0,2 s |
| Khoe hình | `evolve_pose` | 2,5 s | Camera theo bảng §8.3 nếu người chơi đang xem rồng này; ngoài ra chỉ phát clip |
| Thất bại (`evolution_fail`) | `recover_done` | 1,2 s | Kén tan 0,5 s, không đổi hình |

Kích thước và khung xương không đổi khi tiến hóa (D08.13), nên `evolve_pose` dùng chung cho mọi hình thái.


## 3. Rồng với rồng

### `greet_bow` — Cúi chào (hai rồng chênh độ cao lớn, hoặc mới gặp)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 36 khung = 1,2 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_bow` khung 15 |
| Kích hoạt | AN06 §4.2 "Chào"; rồng lớn hơn cúi sâu hơn: nhân biên độ `neck_01`/`head` với min(1,5; độ cao đầu mình / độ cao đầu bạn) |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `neck_01` | rot | X | 0: 0 · 15: −18 (out) · 24: −18 · 36: 0 |
| `head` | rot | X | 0: 0 · 15: −15 (out) · 24: −15 · 36: 0 |
| `tail_01` | rot | Z | 0: 0 · 15: 10 · 24: −10 · 36: 0 |

### `play_pounce` — Rình rồi vồ (chơi đuổi bắt)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_land` khung 20 |
| Kích hoạt | AN06 §4.2 "Chơi đuổi": người đuổi phát khi cách bạn ≤ 1,5 m; code đẩy `root` tới 1,0 m × `stage_scale` từ f12 tới f20 (`out`) |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: 0 · 9: −0,1 (in) · 12: −0,1 · 16: 0,15 (out) · 20: 0 (in) · 23: −0,04 (out) · 30: 0 |
| `head` | rot | X | 0: 0 · 9: −10 · 16: 15 · 30: 0 |
| `tail_01` | rot | Z | 0: 0 · 3: 15 · 6: −15 · 9: 15 · 12: 0 · 30: 0 |
| `tail_01` | rot | X | 0: 0 · 9: 15 · 16: −10 · 30: 0 |
| `leg_fl_upper` | rot | X | 0: 0 · 9: 15 · 12: 15 · 16: −35 (out) · 20: 0 · 30: 0 |
| `leg_fr_upper` | rot | X | 0: 0 · 9: 15 · 12: 15 · 16: −35 (out) · 20: 0 · 30: 0 |

### `play_dodge` — Nhảy tránh sang bên (bị đuổi)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 24 khung = 0,8 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_land` khung 14 |
| Kích hoạt | Người bị đuổi phát khi `play_pounce` của bạn ở f12; code dời `root` sang ngang 0,8 m × `stage_scale` f6–f14 |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: 0 · 4: −0,05 (in) · 9: 0,1 (out) · 14: 0 (in) · 24: 0 |
| `spine_02` | rot | Y | 0: 0 · 9: 15 (out) · 18: 0 · 24: 0 |
| `head` | rot | Z | 0: 0 · 9: −30 (out) · 24: −10 |
| `tail_01` | rot | Z | 0: 0 · 9: 25 · 18: −10 · 24: 0 |

### `sleep_lean` — Nằm tựa về phía bạn đời/gia đình khi ngủ cạnh nhau
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Lặp · cộng (additive) |
| Độ dài (họ tham chiếu) | 60 khung = 2 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Cộng lên `sleep` khi AN06 §4.2 "Nằm cạnh"; dấu Y/Z đảo nếu bạn nằm bên phải |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `spine_02` | rot | Z | 0: 10 (const) · 60: 10 (const) |
| `head` | rot | Z | 0: 20 (const) · 60: 20 (const) |
| `tail_01` | rot | Z | 0: 15 (const) · 60: 15 (const) |

### `follow_parent` — Con nhìn ngước theo bố/mẹ khi đi cùng
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Lặp · cộng (additive) |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Cộng lên `walk` của rồng con trong AN06 §4.2 "Đi cùng" |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `head` | rot | X | 0: 12 (const) · 30: 12 (const) |
| `tail_01` | rot | Z | 0: 8 · 15: −8 · 30: 8 |

**Thông số tương tác (bổ sung AN06 §4.2):**

| Tương tác | Clip mỗi bên | Khoảng cách bắt đầu | Thông số khác |
|---|---|---|---|
| Chào | `greet_bow` cả hai | Đi ngang nhau trong 2,5 m × `stage_scale` | Hai bên lệch nhau 0–6 khung cho tự nhiên |
| Cụng mũi | `nose_touch` cả hai | Đặt hai `root` cách nhau tổng bán kính rig + 0,1 m | Chỉ khi chênh độ cao đầu ≤ 30 % |
| Chơi đuổi | Người đuổi: `walk` 1,25× rồi `play_pounce`; người chạy: `walk` 1,25× rồi `play_dodge` | Cách ≤ 1,5 m thì vồ | 2–3 lần vồ trong 6–10 s, kết thúc `happy` cả hai |
| Nằm cạnh | `sleep` + `sleep_lean` (cộng) | Hai `root` cách tổng bán kính rig | Dấu Y/Z của `sleep_lean` đảo cho bên phải |
| Đi cùng | Con: `walk` + `follow_parent` (cộng) | Lệch sau 1,5 m × `stage_scale` | Tốc độ theo rồng nhỏ hơn |


## 4. Tính cách

### `idle_restless` — Đứng rảnh kiểu hiếu động: dồn trọng tâm, vẫy đuôi nhanh
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Lặp |
| Độ dài (họ tham chiếu) | 60 khung = 2 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Biến thể `idle` cho Năng động cao (§4) |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | X | 0: 0,03 · 30: −0,03 · 60: 0,03 |
| `pelvis` | pos | Y | 0: 0 · 15: 0,02 · 30: 0 · 45: 0,02 · 60: 0 |
| `head` | rot | Z | 0: 0 · 10: 20 · 25: 20 · 35: −15 · 50: −15 · 60: 0 |
| `tail_01` | rot | Z | 0: 15 · 10: −15 · 20: 15 · 30: −15 · 40: 15 · 50: −15 · 60: 15 |
| `leg_fl_upper` | rot | X | 0: 0 · 40: 0 · 45: 20 (out) · 50: 0 (in) · 60: 0 |

### `idle_lazy` — Nằm ườn kiểu lười: thở chậm, đuôi đập nhẹ
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Lặp |
| Độ dài (họ tham chiếu) | 120 khung = 4 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Biến thể `idle` cho Năng động thấp (§4) |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: −0,18 (const) · 120: −0,18 (const) |
| `spine_02` | rot | Z | 0: 8 (const) · 120: 8 (const) |
| `head` | rot | X | 0: −15 · 60: −10 · 120: −15 |
| `chest` | rot | X | 0: 0 · 60: 3 · 120: 0 |
| `tail_03` | rot | Z | 0: 0 · 80: 0 · 90: 15 · 100: 0 · 120: 0 |
| `leg_fl_upper` | rot | X | 0: −35 (const) · 120: −35 (const) |
| `leg_fr_upper` | rot | X | 0: −35 (const) · 120: −35 (const) |
| `leg_hl_upper` | rot | X | 0: 40 (const) · 120: 40 (const) |
| `leg_hr_upper` | rot | X | 0: 40 (const) · 120: 40 (const) |

### `shy_turn` — Quay mặt đi, rụt cổ khi có rồng lạ hoặc thủ lĩnh tới gần
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Hòa đồng thấp: một nhân vật lạ vào bán kính cá nhân (§4); dấu Z theo phía bên kia |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `neck_01` | rot | X | 0: 0 · 8: −10 (out) · 24: −10 · 30: −5 |
| `head` | rot | Z | 0: 0 · 8: −35 (out) · 24: −35 · 30: −25 |
| `pelvis` | pos | Y | 0: 0 · 8: −0,04 (out) · 30: −0,02 |
| `tail_01` | rot | Z | 0: 0 · 8: 20 (out) · 30: 15 |

### Bảng tham số tính cách (nhập thẳng vào AI rảnh)
Tính cách có 2 locus trội không hoàn toàn (D07 Detail §1): **Năng động** và **Hòa đồng**, mỗi locus có 3 kiểu `calm_calm`, `calm_active`, `active_active` (`genome_expression_rules.json`). Chỉ đổi hành vi và hình ảnh (D07.18), không đổi chỉ số.

**Năng động** (trọng số hành động rảnh lấy từ `personality.activity`, phần animation như sau):

| Tham số | `calm_calm` (lười) | `calm_active` (vừa) | `active_active` (hiếu động) |
|---|---:|---:|---:|
| Clip đứng rảnh | 70 % `idle_lazy`, 30 % `idle` | 100 % `idle` | 60 % `idle_restless`, 40 % `idle` |
| Tốc độ phát `idle` | 0,85× | 1,0× | 1,15× |
| Tốc độ phát và di chuyển `walk` | 0,9× | 1,0× | 1,1× |
| Khoảng chờ giữa hai hành động rảnh | 12–20 s | 8–14 s | 5–9 s |
| Tần suất lớp nhìn đổi mục tiêu | 8 s | 5 s | 3 s |
| Được rủ chơi đuổi | Không | Có | Có, ưu tiên |

**Hòa đồng** (xác suất thử giao lưu lấy từ `personality.sociability`):

| Tham số | `calm_calm` (nhút nhát) | `calm_active` (vừa) | `active_active` (thân thiện) |
|---|---:|---:|---:|
| Bán kính cá nhân | 3,0 m × `stage_scale` | 2,0 m | 1,2 m |
| Phản ứng khi người lạ vào bán kính | `shy_turn`, rồi đi xa 2 ô nếu ở lại quá 5 s | Lớp nhìn quay về | Lớp nhìn quay về, 30 % đi tới `greet_bow` |
| Giao lưu với thủ lĩnh | `happy` + `pet_receive` | `happy` + `pet_receive` | 30 % `nuzzle_leader`, còn lại `happy` + `pet_receive` |
| Cụng mũi được với | Bạn đời, gia đình | Bạn bè trở lên | Mọi rồng rảnh cùng đảo |

"Người lạ" là rồng không có quan hệ (D06.31) hoặc thủ lĩnh trong 10 phút đầu sau khi rồng về đảo. Ghép hai locus độc lập: ví dụ hiếu động + nhút nhát vẫn đi nhanh, đứng `idle_restless`, nhưng quay mặt khi rồng lạ tới.


## 5. Nhu cầu: đói, kiệt sức, hồi phục

### `beg_food` — Đòi ăn: ngẩng nhìn camera, giậm chân trước
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Lặp |
| Độ dài (họ tham chiếu) | 48 khung = 1,6 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_beg` khung 12 |
| Kích hoạt | Đói 10–24 (giảm hiệu quả) và rảnh; khi người chơi chạm/nhìn gần. Tối đa 2 vòng rồi về `idle` |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `head` | rot | X | 0: 25 · 12: 30 · 24: 25 · 36: 30 · 48: 25 |
| `jaw` | rot | X | 0: 0 · 9: 0 · 12: −15 (out) · 18: 0 · 48: 0 |
| `leg_fl_upper` | rot | X | 0: 0 · 6: 25 (out) · 12: 0 (in) · 48: 0 |
| `leg_fr_upper` | rot | X | 0: 0 · 24: 0 · 30: 25 (out) · 36: 0 (in) · 48: 0 |
| `tail_01` | rot | Z | 0: 10 · 24: −10 · 48: 10 |

### `hungry_sniff` — Đánh hơi mặt đất tìm thức ăn
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 60 khung = 2 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_sniff` khung 30 |
| Kích hoạt | Đói 0–9 (bảo tồn), mỗi 20–40 s khi rảnh; thay một lần `idle` |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `neck_01` | rot | X | 0: 0 · 12: −25 (out) · 48: −25 · 60: 0 |
| `head` | rot | X | 0: 0 · 12: −20 (out) · 15: −20 · 18: −24 · 21: −20 · 24: −24 · 27: −20 · 30: −24 · 33: −20 · 36: −24 · 39: −20 · 42: −24 · 45: −20 · 60: 0 |
| `head` | rot | Z | 0: 0 · 12: 0 · 30: 15 · 48: −15 · 60: 0 |
| `pelvis` | pos | Y | 0: 0 · 12: −0,04 · 48: −0,04 · 60: 0 |

### `exhausted_walk` — Lê bước khi kiệt sức (về sau viễn chinh, năng lượng < 20)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Lặp · cộng (additive) |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Cộng lên `walk`; phát `walk` ở 0,75× tốc độ phát và tốc độ di chuyển |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: −0,04 (const) · 30: −0,04 (const) |
| `spine_02` | rot | X | 0: −8 (const) · 30: −8 (const) |
| `head` | rot | X | 0: −20 · 15: −24 · 30: −20 |
| `tail_01` | rot | X | 0: −10 (const) · 30: −10 (const) |

### `recover_rest` — Nằm nghỉ thở dốc để hồi phục
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Lặp |
| Độ dài (họ tham chiếu) | 90 khung = 3 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | `Exhausted` (AN03) khi đứng yên, thay `tired`; biên độ thở `chest` × (1 − năng lượng/20), tối thiểu 0,3 |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: −0,16 (const) · 90: −0,16 (const) |
| `spine_02` | rot | Z | 0: 6 (const) · 90: 6 (const) |
| `head` | rot | X | 0: −25 (const) · 90: −25 (const) |
| `chest` | rot | X | 0: 0 · 22: 5 (out) · 45: 0 (in) · 67: 5 (out) · 90: 0 (in) |
| `jaw` | rot | X | 0: −5 · 22: −10 · 45: −5 · 67: −10 · 90: −5 |
| `leg_fl_upper` | rot | X | 0: −35 (const) · 90: −35 (const) |
| `leg_fr_upper` | rot | X | 0: −35 (const) · 90: −35 (const) |
| `leg_hl_upper` | rot | X | 0: 40 (const) · 90: 40 (const) |
| `leg_hr_upper` | rot | X | 0: 40 (const) · 90: 40 (const) |

### `recover_done` — Đứng dậy, rũ mình khi hồi phục xong
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 36 khung = 1,2 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_shake` khung 12 |
| Kích hoạt | Năng lượng vượt 20 và hết đói bảo tồn: rời `Exhausted` |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: −0,16 · 12: 0 (out) · 36: 0 |
| `spine_02` | rot | Y | 0: 0 · 12: 0 · 15: 12 · 18: −12 · 21: 9 · 24: −6 · 27: 3 · 30: 0 · 36: 0 |
| `head` | rot | X | 0: −25 · 12: 10 (out) · 36: 0 |

**Ngưỡng kích hoạt (theo `hunger_bands` và năng lượng ở AN03 §1):**

| Trạng thái máy chủ | Đứng yên | Di chuyển | Ghi chú |
|---|---|---|---|
| Đói ≥ 25, năng lượng ≥ 20 | Clip thường | `walk` | — |
| Đói 10–24 | `beg_food` khi được chạm hoặc camera zoom gần, tối đa 1 lần mỗi 60 s | `walk` | Biểu tượng đói ở `sk_head_top` |
| Đói 0–9 | `hungry_sniff` mỗi 20–40 s; còn lại `recover_rest` | `walk` + `exhausted_walk` | — |
| Năng lượng < 20 (`Exhausted`) | `recover_rest` | `walk` + `exhausted_walk`, 0,75× | Về từ viễn chinh: `return` (AN11) rồi `exhausted_walk` về habitat |
| Rời `Exhausted` | `recover_done` một lần | — | — |

`tired` (AN02) giữ làm phương án dự phòng khi họ chưa có `recover_rest`.


## 6. Nước và địa hình

### `wade` — Lội nước nông: nhấc cao chân, nâng đuôi khỏi nước
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Lặp · cộng (additive) |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWL, QWG, HQD, FBP |
| Marker | — |
| Kích hoạt | Cộng lên `walk` khi `root` ở ô nước nông (độ sâu ≤ 0,5 m × `stage_scale`); không áp cho AQD, SRP (dùng `swim_loop`) |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: −0,06 (const) · 30: −0,06 (const) |
| `head` | rot | X | 0: 8 (const) · 30: 8 (const) |
| `tail_01` | rot | X | 0: 12 (const) · 30: 12 (const) |
| `leg_fl_lower` | rot | X | 0: −12 (const) · 30: −12 (const) |
| `leg_fr_lower` | rot | X | 0: −12 (const) · 30: −12 (const) |
| `leg_hl_lower` | rot | X | 0: −12 (const) · 30: −12 (const) |
| `leg_hr_lower` | rot | X | 0: −12 (const) · 30: −12 (const) |

### `shake_dry` — Giũ nước sau khi lên bờ
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 36 khung = 1,2 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_spray` khung 12 |
| Kích hoạt | Rời ô nước sau ≥ 3 s trong nước; `ev_spray` phát VFX giọt nước 0,5 s |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `spine_02` | rot | Y | 0: 0 · 6: 0 · 9: 14,4 · 12: −11,52 · 15: 9,216 · 18: −7,373 · 21: 5,898 · 24: −4,719 · 27: 3,775 · 30: −3,02 · 36: 0 |
| `head` | rot | Y | 0: 0 · 6: 0 · 9: −9,6 · 12: 7,68 · 15: −6,144 · 18: 4,915 · 21: −3,932 · 24: 3,146 · 27: −2,517 · 30: 2,013 · 36: 0 |
| `pelvis` | pos | Y | 0: 0 · 6: −0,03 · 30: −0,03 · 36: 0 |
| `tail_01` | rot | Z | 0: 0 · 9: 20 · 15: −20 · 21: 15 · 27: −10 · 36: 0 |

### `wave_hop` — Nhảy lùi khi sóng đánh vào chân (vui, không gây hại)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_land` khung 18 |
| Kích hoạt | Rảnh ở ô bờ biển và sóng chạm `sk_ground`; mỗi rồng tối đa 1 lần mỗi 60 s. Code lùi `root` 0,5 m × `stage_scale` f6–f18 |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: 0 · 6: −0,04 (in) · 12: 0,12 (out) · 18: 0 (in) · 21: −0,03 (out) · 30: 0 |
| `head` | rot | X | 0: 0 · 6: −15 · 12: 15 · 30: 0 |
| `tail_01` | rot | X | 0: 0 · 12: 20 · 30: 0 |
| `leg_fl_upper` | rot | X | 0: 0 · 10: 0 · 14: −30 (out) · 18: 0 · 30: 0 |
| `leg_fr_upper` | rot | X | 0: 0 · 10: 0 · 14: −30 (out) · 18: 0 · 30: 0 |

| Thông số | Giá trị |
|---|---|
| Ô nước nông | Ô có cờ `shallow_water` trong lưới đảo; độ sâu hình ảnh 0,3 m × `stage_scale` |
| Gợn nước | VFX vòng gợn ở `sk_ground` mỗi `ev_foot_*` của `walk`, bán kính 0,4 m, 0,6 s |
| Sóng chạm chân | Cạnh ô bờ, theo pha sóng của shader biển (sóng biển là ưu tiên đồ họa D06.47) |
| AQD, SRP | Vào nước sâu: `swim_loop` (AN11); không `wade`, không `shake_dry` |


## 7. Thủ lĩnh và rồng

### `pet_receive` — Rồng dụi đầu vào tay thủ lĩnh, nheo nghiêng đầu
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần · cộng (additive) |
| Độ dài (họ tham chiếu) | 45 khung = 1,5 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_touch` khung 15 |
| Kích hoạt | Cộng lên `happy` trong AN06 §4.1; `ev_touch` khớp `ev_touch` của `pet_low/mid/high` (AN08) |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `head` | rot | X | 0: 0 · 15: −12 (out) · 33: −12 · 45: 0 |
| `head` | rot | Y | 0: 0 · 15: 10 · 24: −6 · 33: 10 · 45: 0 |
| `neck_01` | rot | X | 0: 0 · 15: −6 · 33: −6 · 45: 0 |

### `mount_crouch` — Hạ thấp người cho thủ lĩnh trèo lên (cưỡi mỹ phẩm)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P2 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 36 khung = 1,2 s |
| Họ áp dụng | QWG, HQD, SRP, AQD |
| Marker | `ev_mount` khung 18 |
| Kích hoạt | Bắt đầu cưỡi (AN06 §2.2); `ev_mount` gắn thủ lĩnh vào `sk_saddle`. Phát ngược (tốc −1) khi xuống |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: 0 · 12: −0,12 (out) · 24: −0,12 · 36: 0 |
| `head` | rot | Z | 0: 0 · 12: −30 · 24: −30 · 36: 0 |
| `leg_fl_upper` | rot | X | 0: 0 · 12: −15 · 24: −15 · 36: 0 |
| `leg_fr_upper` | rot | X | 0: 0 · 12: −15 · 24: −15 · 36: 0 |
| `leg_hl_upper` | rot | X | 0: 0 · 12: 20 · 24: 20 · 36: 0 |
| `leg_hr_upper` | rot | X | 0: 0 · 12: 20 · 24: 20 · 36: 0 |

### `nuzzle_leader` — Rồng chủ động dụi mõm vào thủ lĩnh
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 40 khung = 1,333 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_touch` khung 16 |
| Kích hoạt | Thay `happy` 30 % số lần giao lưu khi rồng có Hòa đồng cao; thủ lĩnh phát `idle` và bị đẩy lùi 0,1 m ở `ev_touch` |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Z | 0: 0 · 16: 0,05 (out) · 28: 0,05 · 40: 0 |
| `head` | rot | X | 0: 0 · 10: −15 · 16: −5 (out) · 22: −15 · 40: 0 |
| `head` | rot | Y | 0: 0 · 16: 15 · 28: 15 · 40: 0 |
| `tail_01` | rot | Z | 0: 0 · 16: 15 · 24: −15 · 32: 10 · 40: 0 |

| Thông số | Giá trị |
|---|---|
| Đồng bộ chạm | Thủ lĩnh `pet_low/mid/high` (AN08) và rồng `happy` + `pet_receive` bắt đầu cùng khung; `ev_touch` của hai bên cùng là khung 15 |
| Cưỡi | Chỉ rig cưỡi được (`rideable_rigs`: QWG, HQD, SRP, AQD). Thủ lĩnh `walk` tới `sk_saddle` chiếu xuống đất, rồng `mount_crouch`, gắn ở `ev_mount`. Xuống: phát `mount_crouch` tốc −1, tháo ở `ev_mount` |
| Tần suất giao lưu | Giữ AN06 §4.1: tối đa 1 lần mỗi 60 s, chỉ khi zoom gần hoặc vừa |


## 8. Cảnh ngắn (cutscene)

### `reveal_roar` — Ra mắt loài mới: vươn mình, gầm
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 75 khung = 2,5 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_roar` khung 36, `ev_title` khung 54 |
| Kích hoạt | Cảnh mở khóa loài (§8.2) và cuối cảnh tân thủ; `ev_roar` âm thanh + rung camera, `ev_title` hiện tên loài |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: −0,06 · 24: −0,08 (in) · 36: 0,06 (out) · 54: 0,02 · 75: 0 |
| `chest` | rot | X | 0: 0 · 24: −5 · 36: 15 (out) · 60: 10 · 75: 5 |
| `neck_01` | rot | X | 0: −10 · 24: −15 · 36: 20 (out) · 60: 15 · 75: 5 |
| `head` | rot | X | 0: −10 · 24: −15 (in) · 36: 30 (out) · 54: 25 · 75: 10 |
| `jaw` | rot | X | 0: 0 · 30: 0 · 36: −35 (out) · 50: −35 · 58: 0 (in) · 75: 0 |
| `tail_01` | rot | Z | 0: 0 · 36: 25 (out) · 50: −20 · 65: 10 · 75: 0 |

### Camera và thứ tự clip
Ký hiệu: **H** = độ cao `sk_head_top` của rồng so với `sk_ground` (đã nhân `stage_scale`). Vị trí camera ghi theo khoảng cách tới `sk_ground` (bội số H), góc ngẩng (độ, + là nhìn từ trên xuống), góc phương vị (0° là chính diện rồng, + là sang trái rồng). Camera luôn nhìn vào điểm `sk_ground` + 0,6 H. Chuyển giữa hai cảnh quay bằng `inout` trừ khi ghi khác. Mọi cảnh có nút Bỏ qua sau 1 s; bỏ qua thì nhảy tới trạng thái cuối, vẫn phát âm thanh hiện tên.

### 8.1 Cảnh tân thủ: trứng nở (một phần chuỗi A4, ≤ 90 s từ lúc mở app)
| Đoạn | Thời gian | Camera (khoảng cách, ngẩng, phương vị, FOV) | Rồng / trứng | Sự kiện |
|---|---|---|---|---|
| 1. Trứng | 0,0–2,0 s | 3,0 H, 15°, 20°, 40° → 2,2 H, 10°, 10°, 40° | Trứng lắc (AN02 §5) mạnh dần ×1 → ×2 | Nhạc lên |
| 2. Nở | 2,0–4,5 s | 2,2 H, 10°, 10°, 40° (giữ) | `hatch` | `ev_reveal` chớp nhẹ, vỏ vỡ |
| 3. Chào | 4,5–7,0 s | 2,2 H → 1,6 H, 5°, 0°, 40° → 35° | `happy`, lớp nhìn vào camera | — |
| 4. Tên | 7,0–9,5 s | 1,6 H, 5°, 0° → −25°, 35° | `reveal_roar` (bản rồng con: biên độ ×0,6) | `ev_title`: ô đặt tên mở |
| 5. Về đảo | 9,5–11,0 s | Về camera đảo trong 1,5 s | `idle` | Hướng dẫn tiếp theo |

### 8.2 Cảnh mở khóa loài mới
Phát lần đầu một loài nở hoặc được nhận (codex mở mục mới).

| Đoạn | Thời gian | Camera | Rồng | Sự kiện |
|---|---|---|---|---|
| 1. Bóng | 0,0–1,0 s | 4,0 H, 8°, 35°, 40° | Khung 0 `reveal_roar`, vật liệu bóng đen (như codex chưa mở) | Nền tối 60 % |
| 2. Hiện | 1,0–1,5 s | 4,0 H → 3,0 H | Vật liệu thật hiện dần từ chân lên (dissolve dọc 0,5 s) | — |
| 3. Gầm | 1,5–4,0 s | 3,0 H → 2,4 H, 8° → 15°, 35° → 0°, 40° → 36° | `reveal_roar` | `ev_roar`: rung camera 0,04 H, 0,25 s; `ev_title`: tên loài + họ + nguyên tố |
| 4. Kết | 4,0–5,0 s | Giữ | `idle` | Nút "Xem trong bộ sưu tập" |

### 8.3 Camera khi khoe hình sau tiến hóa
Chỉ khi người chơi đang mở hồ sơ rồng đó hoặc camera đang theo nó.

| Đoạn | Thời gian | Camera | Clip |
|---|---|---|---|
| Kén | Theo `evolve_cocoon` | 2,6 H, 10°, 20°, 40° | `evolve_cocoon` |
| Phá kén | 0–1,8 s | Đẩy vào 2,6 H → 2,2 H trong 0,5 s (`in`), giữ | `evolve_burst` |
| Khoe | 1,8–4,3 s | Quay quanh phương vị 20° → −160° (`inout`), 2,2 H, 10°, 40° | `evolve_pose` |
| Kết | 4,3–5,0 s | Về camera trước đó trong 0,7 s | `idle` |

Giảm chuyển động (cài đặt hệ thống): bỏ rung camera, bỏ quay quanh, cảnh 9.1 và 9.2 rút còn cắt cảnh tĩnh 2 s; clip rồng vẫn phát.


## 9. Thay đổi trong state machine (AN03)
| Chỗ cũ | Thay bằng |
|---|---|
| `Evolving`: `sleep` + VFX kén | `evolve_enter` → `evolve_cocoon` → `evolve_burst` → `evolve_pose` (§2) |
| `Exhausted`: `tired` | Đứng: `recover_rest`; đi: `walk` + `exhausted_walk`; ra: `recover_done` (§5) |
| `Idle` một clip | Chọn biến thể theo Năng động (§4) |
| Giao lưu, lai tạo dùng `happy` | `nose_touch`, `greet_bow`, `play_*`, `pet_receive`, `nuzzle_leader`; `happy` vẫn là clip kết thúc |

| Clip | Layer | Ngắt được bởi |
|---|---|---|
| `sleep_lean`, `follow_parent`, `exhausted_walk`, `wade`, `pet_receive` | Layer cộng (cùng layer với `hit`) | Tắt khi điều kiện hết, blend ra 0,2 s |
| `evolve_*` | Trạng thái, ưu tiên `Evolving` | Không (chỉ máy chủ) |
| `nest_prep`, `egg_guard`, `egg_nudge`, `parent_greet` | Trạng thái, một lần hoặc có hạn giờ | Nhiệm vụ máy chủ, người chơi kéo rồng |
| Còn lại | Trạng thái | Mọi trạng thái ưu tiên cao hơn (AN03 §1.2) |

## 10. Ngân sách
29 clip × tối đa 6 họ ≈ 160 clip, trung bình 1,7 s. Ước 3–3,5 MB sau nén; cộng AN11 thì animation rồng khoảng 7 MB, vẫn dưới 8 MB (AN05 §4). Nếu vượt: dùng chung `idle_lazy`/`recover_rest`/`egg_guard` (cùng tư thế nằm, chỉ khác lớp cộng) trước khi cắt clip.
