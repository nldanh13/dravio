# AN05 — Pipeline, hiệu năng và kiểm thử

**Trạng thái:** đề xuất. Nguồn: PRODUCTION_PLAN §3 và §5, D21-Detail §7, `perf_budgets.json`.

## 1. Quy ước đặt tên
| Loại | Mẫu | Ví dụ |
|---|---|---|
| Rig (FBX) | `rig_<MÃ>.fbx` | `rig_QWL.fbx` |
| Clip | `<MÃ>@<clip>[_v<n>]` | `QWL@attack`, `SRP@walk_v2` |
| Clip địch riêng boss | `<MÃ>@telegraph_<ENM_id>` | `ARP@telegraph_ENM_021` |
| Marker | `ev_<tên>` | `ev_contact`, `ev_release`, `ev_foot_l` |
| Socket | `sk_<tên>` | `sk_mouth` |
| Controller | `AC_<MÃ>` / override `AOC_<DRG_id>` | `AC_QWL`, `AOC_DRG_005` |
| VFX | `fx_<mẫu>_<nguyên tố>` | `fx_cone_fire` |
| Script sinh | `tools/blender/anim/<MÃ>/<clip>.py` | |

Tên marker khớp tên sự kiện âm thanh/VFX: `ev_contact` → cue `hit`, `ev_foot_*` → bước chân (chỉ ≤ 10 rồng gần), `ev_bite` → `feed`.

## 2. Sinh animation bằng code
```
tools/blender/
  rigs/<MÃ>.py          # dựng xương, socket, bind pose từ bảng AN01
  lib/motion.py         # thư viện chuyển động tham số
  anim/<MÃ>/<clip>.py   # mỗi clip = tổ hợp hàm trong lib + tham số họ (AN02 §3)
  species/<DRG_id>.json # tham số dáng riêng của loài (AN01 §5)
  export.py             # xuất FBX + anim_manifest.json
```

**Thư viện chuyển động (`lib/motion.py`)**
| Hàm | Dùng cho |
|---|---|
| `breathe(bone, amp, period)` | Thở ở `chest`/`spine_02` |
| `sway_chain(bones, amp, period, phase_step)` | Đuôi, cổ, thân Xà long (sóng chạy dọc chuỗi) |
| `gait(legs, phase_offsets, stride, lift, period)` | Bước 4 nhịp / 2 nhịp, có nảy thân |
| `strike(bone, anticipation, contact_t, overshoot, settle)` | Ra đòn: lùi → lao → vượt → lắng |
| `recoil(bones, dir, amp, t)` | `hit` additive |
| `collapse(root, t_down)` | `defeat` |
| `hold_pose(pose, t)` | Ngủ, tired |

Quy tắc: keyframe ở 30 fps; mọi marker làm tròn về bội số 0,1 s; clip lặp phải có khung đầu = khung cuối (sai lệch góc < 0,5°); không curve scale; `root` không có chuyển động tịnh tiến (in-place).

### 2.1 Chống chuyển động cứng (ORGANIC_MOTION_V1)

Chuyển động sinh thuần từ công thức dễ đều đặn như máy. Mọi clip sinh bằng `motion.py` phải qua các luật sau:

**Trễ pha bất đối xứng (follow-through).** Thêm hàm `follow_through(chain, lag_per_bone, decay, overshoot)`: mỗi xương xa gốc hơn (cổ, cánh, đuôi) đi trễ hơn xương trước nó và vượt quá một chút rồi lắng lại. Pha lên và pha xuống không dài bằng nhau (gợi ý 40/60). `sway_chain` và `strike` gọi hàm này cho chuỗi đi kèm, không để cả chuỗi xoay cùng lúc.

**Khác biệt theo họ:**
- Xà long (`SRP`): sóng luôn chạy từ đầu về đuôi, độ trễ tăng dần dọc thân, biên độ lớn nhất ở 1/3 cuối. Đầu giữ tương đối ổn định khi trườn.
- Dực long (`QWG`) khi bay hoặc vỗ cánh: nhịp đập xuống nhanh hơn nhịp nâng lên (khoảng 40/60), đầu cánh trễ sau gốc cánh, thân nhấp ngược pha với cánh.

**Bớt đều đặn:** mỗi loài có seed riêng thêm nhiễu nhỏ (chu kỳ thở ±8%, biên độ ±10%). Nhiễu phải khép vòng để clip lặp vẫn có khung đầu bằng khung cuối.

**Chỉnh tay tối thiểu.** Với **mỗi rig**, 3 clip lõi `idle`, `attack` và `skill` phải được chỉnh tay (polish) sau khi sinh. Phần chỉnh lưu thành lớp riêng (`anim/<MÃ>/<clip>.polish.json`, độ lệch curve) để sinh lại không xóa mất. Gate A1 và A3 (§6) chỉ đạt khi rig có đủ 3 file polish này.

**Biên độ theo góc camera 50°.** Camera đảo nhìn xuống 50° (UX10 §2), nên động tác chỉ nhún theo trục Y rất khó đọc. `strike()` và mọi clip `skill` nhận tham số `plane_bias` (mặc định 0,7): ít nhất 70% quãng dịch chuyển của tư thế chính nằm trên mặt phẳng ngang XZ, như giang cánh, lao đầu tới trước, quất đuôi ngang. Nhún theo Y chỉ là phụ.

`anim_manifest.json` do `export.py` sinh ra liệt kê số xương, độ dài, marker của từng clip để CI so với `animation_specs.json`.

## 3. Import Unity
| Thiết lập | Giá trị |
|---|---|
| Animation Type | Generic (không Humanoid) |
| Optimize Game Objects | Bật cho rồng và quái, chỉ lộ socket `sk_*`; tắt cho `HUM` (AN09 AN-D05) |
| Anim Compression | Optimal; sai số xoay 0,5°, vị trí 0,5%, scale tắt; `walk`/`carry` xoay 0,2° để chống trượt chân (AN09 AN-D07) |
| Root motion | Tắt |
| Skin Weights | 2 xương (máy thấp), 4 (trung/cao) |
| Mesh | 1 Skinned Mesh Renderer, tối đa 2 material mỗi nhân vật (AN09 AN-D11) |
| GPU Skinning | Bật (Vulkan/GLES3) |
| Import preset | Một preset cho mọi file `rig_*`, `*@*` |

## 4. Ngân sách hiệu năng
| Thông số | Máy thấp | Trung | Cao | Nguồn |
|---|---|---|---|---|
| CPU animation mỗi khung | ≤ 5 ms trong 33,3 ms | ≤ 5 ms | ≤ 4 ms ở 60 FPS | D21-Detail §7.2 |
| Rồng animate đầy đủ tần số | ≤ 10 gần camera | ≤ 15 | ≤ 20 | D21-Detail §7.3 (máy thấp) |
| Rồng xa | 15 Hz, xa hơn 10 Hz **chỉ bật nếu đo vượt 5 ms** | 15 Hz | 30 Hz | D21-Detail §7.3, AN09 AN-D04 |
| Ngoài khung nhìn | Dừng hẳn | Dừng | Dừng | D21-Detail §7.3 |
| Xương LOD0 / 1 / 2 | ≤ 40 / 20 / 10 | | | D21-Detail §7.3 |
| Lớp procedural | Tắt (trừ nhìn cho rồng được chọn) | ≤ 10 rồng gần | ≤ 10 rồng gần | AN03 §4 |
| Bộ nhớ clip | Mục tiêu ≤ 8 MB; trần 40 MB | | | D21-Detail §7.5 |
| Cấp phát mỗi khung | 0 byte | | | D21-Detail §7.2 |
| Hạt VFX trên màn | ≤ 300 | ≤ 600 | ≤ 1.000 | Đề xuất |

**Phân tầng theo khoảng cách camera (cảnh 40 rồng):** dùng chung ngưỡng LOD mesh. LOD0 = animate đầy đủ (≤ 10 con gần nhất); LOD1 = 15 Hz, LOD2 = 10 Hz **chỉ khi đã bật giảm tần số** theo AN09 AN-D04, mặc định mọi rồng trong khung nhìn đều animate đầy đủ. Bộ xếp hạng chạy 2 lần/giây, không mỗi khung.

**Hạ chất lượng theo nhiệt (ADPF, D21-Detail §7.2):**
| Headroom | Hành động (thứ tự theo AN09 AN-D09: độ phân giải trước, animation sau cùng) |
|---|---|
| > 0,85 | Hạ độ phân giải render một bậc (−10 %); sau 10 s nếu chưa giảm: tắt VFX phụ và lớp procedural |
| > 0,95 | Hạ thêm độ phân giải (tối thiểu 60 %); sau đó mới giảm tần số rồng xa: LOD1 10 Hz, LOD2 5 Hz, rồng đầy đủ tần số còn 5 |
| Về < 0,75 trong 30 s | Khôi phục từng bước theo thứ tự ngược, mỗi bước cách 10 s, chuyển dần qua vài khung |

Cài đặt có công tắc **Tự điều chỉnh hiệu năng** (mặc định bật); tắt thì chỉ dùng chất lượng người chơi chọn (ADPF best practices).

**Đo:** thêm vào sự kiện `perf_frame_batch` các trường `anim_ms_p95`, `anim_full_rate_count`, `vfx_particles_p95` (khi chốt sẽ cập nhật `perf_budgets.json`). Cảnh đo: tài khoản `acct.heaviest_island` 40 rồng, kịch bản camera 120 s.

## 5. Kiểm thử
### 5.1 Tự động
| Kiểm tra | Ở đâu |
|---|---|
| Rig từng họ khớp `families.json`; mọi clip trong `art_assets.json` có trong bộ clip | `validate-animation.mjs` |
| `ev_contact` = windup + commit của đòn thường từng họ và của địch; `ev_release` = windup + commit kỹ năng chủ động | `validate-animation.mjs` |
| Marker là bội số 0,1 s và nằm trong clip | `validate-animation.mjs` |
| `eat` ≤ 0,8 s (UX06), `hatch` = cue `hatch` (2 s) | `validate-animation.mjs` |
| Xương từng LOD ≤ giới hạn D21; mọi địch có rig | `validate-animation.mjs` |
| `anim_manifest.json` khớp `animation_specs.json` | CI khi có pipeline Blender |
| Phát lại nhật ký mẫu ở 1×/2×/4×: mọi `ev_contact` lệch tick sự kiện ≤ 1 khung | Test Unity PlayMode |
| Mỗi rig có đủ `idle`, `attack`, `skill` `.polish.json` (§2.1) | CI khi có pipeline Blender |
| Tư thế chính của `attack`/`skill`: ≥ 70% quãng dịch chuyển trên mặt phẳng XZ (`plane_bias`) | CI khi có pipeline Blender |

### 5.2 Thủ công (trên máy hạng thấp)
- Mỗi clip: GIF 3 góc + bảng khung (contact sheet) đính trong PR để Duy Anh duyệt cảm giác.
- Silhouette: nhận ra họ ở zoom xa nhất khi đang `walk` và `sleep` (ART_BIBLE §1).
- Đòn và kỹ năng ở góc 50°, zoom vừa: ảnh tư thế chính phải khác rõ hình bóng so với `idle` (mục tiêu thiết kế: diện tích bóng đổi ≥ 15%), chụp từ góc camera thật chứ không chỉ góc ngang.
- So cạnh nhau một Xà long trườn và một Dực long bay: người duyệt phải nói được ngay đâu là con nào chỉ nhờ nhịp chuyển động.
- Đảo 40 rồng 30 phút: khung hình đạt D21, không trượt chân thấy được, không rồng kẹt ở trạng thái sai sau khi đóng/mở app.
- Giảm chuyển động bật: telegraph vẫn đọc được, không chớp sáng.

## 6. Thứ tự sản xuất và gate
| Bước | Phạm vi | Gate để đi tiếp |
|---|---|---|
| A0 | Thư viện `motion.py` (gồm `follow_through`, `plane_bias`, §2.1), rig `QWL`, 10 clip lõi cho Rồng Mộc (tiền sản xuất, PRODUCTION_PLAN §2) | Duy Anh duyệt cảm giác; `idle`/`attack`/`skill` đã chỉnh tay; cảnh mẫu đạt ngân sách trên máy thấp |
| A1 | 5 rig rồng còn lại + 10 clip lõi | Silhouette và tiếp đất đúng cả 6 họ |
| A2 | Clip mở rộng (AN.Q2 đã chốt), state machine đảo, lớp procedural, rig `HUM` + thủ lĩnh + thợ xây, tương tác cặp (AN06) | Đảo 40 rồng 30 phút đạt D21 |
| A3 | 3 rig địch (AN.Q1 đã chốt), clip chiến đấu, telegraph boss, VFX theo mẫu | Phát lại 20 màn PvE đúng tick ở 1×/2×/4× |
| A4 | Chuỗi ấp nở, tiến hóa, lớn lên | Tân thủ: trứng nở trong ≤ 90 s từ lúc mở app (D02-Detail) |

Mỗi bước là một PR nhỏ theo PRODUCTION_PLAN §5.

## ASSET_PIPELINE_V2
Asset metadata by owner/phase and evolution subflag; 13 base dragon clips plus family/phase filtered extended references. Shared rig clips, no duplicated animation per evolution. Offline spec/approved-only manifest, no bundle produced. [SYSTEM_REVIEW_V2](../00-Product/SYSTEM-REVIEW-V2.md).
