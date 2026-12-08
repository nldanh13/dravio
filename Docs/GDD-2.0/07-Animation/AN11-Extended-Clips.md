# AN11 — Bộ clip mở rộng: thông số đầy đủ để nhập thẳng

**Trạng thái:** đề xuất, thông số đã chốt theo ủy quyền; chỉnh sau khi xem GIF ở bước A0/A1. Tài liệu này phủ 7 nhóm chưa có trước đây: viễn chinh và bản đồ, phòng thủ, thả về tự nhiên, lên cấp/kỹ năng/trang bị, chạm/gọi/kéo, hồ sơ và bộ sưu tập, phản ứng ngày đêm.

**Cách dùng cho lập trình:** mọi số trong tài liệu này có bản máy đọc ở [`animation_keyframes.json`](../../../GameData/GCD-1.0/animation_keyframes.json). Script Blender chỉ cần đọc file, áp quy tắc họ (§1) và ghi keyframe; không phải tự nghĩ biên độ hay nhịp. `node GameData/GCD-1.0/validate-keyframes.mjs` kiểm tra mọi xương có trong hợp đồng của từng họ ([AN10](AN10-Skeleton-Contract-Appearance.md)), kênh vị trí đúng chỗ được phép, clip lặp khép kín.

## 0. Định dạng thông số
| Trường | Ý nghĩa |
|---|---|
| Khung | 30 fps. Khung 0 là bắt đầu, khung cuối = độ dài clip |
| Kênh `rot` | Góc xoay cục bộ, độ. Trục X = gật (+ ngẩng), Y = nghiêng, Z = quay (+ trái) theo AN07 §0 |
| Kênh `pos` | Tịnh tiến cục bộ, mét, ở kích thước tham chiếu. Chỉ xương được phép theo AN10 |
| Keyframe | `khung: giá trị (easing)`. Easing là kiểu chuyển **vào** key đó: `lin` tuyến tính, `in` chậm đầu, `out` chậm cuối, `inout` chậm hai đầu, `const` giữ nguyên |
| Clip cộng (additive) | Giá trị cộng thêm lên clip đang chạy, không thay thế |
| Xương không có track | Giữ tư thế của clip `idle` khung 0 (P0) |
| Rig tham chiếu | QWL (Lâm long); riêng clip bay dùng QWG |

Công thức đổi sang Blender (bpy), mỗi track:
```python
for frame, value, ease in track["keys"]:
    f = round(frame * fam["tempo"])
    v = value * (fam["rot"] if track["channel"] == "rot" else fam["pos"])
    bone = fam["bone_map"].get(track["bone"], track["bone"])
    # rot: pose_bone.rotation_euler[axis] = radians(v); pos: pose_bone.location[axis] = v
    # keyframe_insert(data_path, index=axis, frame=f); đặt interpolation/easing theo bảng §0.1
```

### 0.1 Easing sang Blender
| Easing | `interpolation` | `easing` |
|---|---|---|
| `lin` | `LINEAR` | — |
| `in` | `SINE` | `EASE_IN` |
| `out` | `SINE` | `EASE_OUT` |
| `inout` | `BEZIER` (tay cầm tự động, phẳng hai đầu) | `AUTO` |
| `const` | `CONSTANT` | — |

## 1. Thông số chuẩn theo họ (biên độ, nhịp, ánh xạ xương)
Áp cho **mọi** clip trong tài liệu này. Clip gắn với tick trận (đòn đánh, kỹ năng, trúng đòn, gục) không đổi nhịp; các clip ở đây đều không gắn tick nên đều được đổi nhịp.

| Họ | Hệ số biên độ xoay | Hệ số biên độ tịnh tiến | Hệ số nhịp (độ dài) | Ý đồ |
|---|---:|---:|---:|---|
| QWL | ×1 | ×1 | ×1 | Tham chiếu: nhẹ, nảy |
| QWG | ×1 | ×1 | ×1 | Như tham chiếu |
| HQD | ×0,7 | ×0,6 | ×1,25 | Nặng: động tác nhỏ, chậm hơn 25 % |
| SRP | ×1,2 | ×0,5 | ×1,1 | Uyển chuyển: biên độ lớn hơn, thân không nảy nhiều |
| FBP | ×1,15 | ×1,2 | ×0,85 | Lanh lợi: nhanh hơn 15 %, biên độ lớn |
| AQD | ×0,9 | ×0,8 | ×1,1 | Mềm, hơi chậm |

**Ánh xạ xương** (tên trong bảng clip là tên của QWL; họ khác đổi theo bảng này, xương trong cột "Bỏ" thì bỏ track):

| Họ | Đổi tên | Bỏ |
|---|---|---|
| QWL | — | — |
| QWG | — | — |
| HQD | — | `tail_04` |
| SRP | `pelvis`→`spine_01`, `chest`→`spine_03`, `spine_02`→`spine_05`, `spine_01`→`spine_07`, `neck_01`→`spine_02`, `neck_02`→`spine_01`, `tail_01`→`spine_10`, `tail_02`→`spine_11`, `tail_03`→`spine_12`, `tail_04`→`spine_13` | `leg_*` |
| FBP | `leg_fl_upper`→`wing_l_upper`, `leg_fl_lower`→`wing_l_lower`, `leg_fr_upper`→`wing_r_upper`, `leg_fr_lower`→`wing_r_lower`, `leg_hl_upper`→`leg_l_thigh`, `leg_hl_lower`→`leg_l_shin`, `leg_hl_foot`→`leg_l_tarsus`, `leg_hr_upper`→`leg_r_thigh`, `leg_hr_lower`→`leg_r_shin`, `leg_hr_foot`→`leg_r_tarsus`, `wing_l_fore`→`wing_l_lower`, `wing_r_fore`→`wing_r_lower` | `leg_fl_foot`, `leg_fr_foot`, `tail_04` |
| AQD | `leg_fl_upper`→`fin_fl_upper`, `leg_fl_lower`→`fin_fl_lower`, `leg_fr_upper`→`fin_fr_upper`, `leg_fr_lower`→`fin_fr_lower`, `leg_hl_upper`→`fin_hl_upper`, `leg_hl_lower`→`fin_hl_lower`, `leg_hr_upper`→`fin_hr_upper`, `leg_hr_lower`→`fin_hr_lower` | `leg_*_foot` |

## 2. Viễn chinh và bản đồ

### `depart` — Rồng rời đảo đi viễn chinh, khai thác hoặc thám sát (D15.16)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P2 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 46 khung = 1,53 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_roar` khung 24 |
| Kích hoạt | Receipt xuất phát; code xoay `root` 180° về lối ra từ f30 đến f46, rồi chuyển `walk`/`fly_takeoff`/`swim_loop` theo hình thái |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: 0 · 9: −0,04 (in) · 18: 0,02 (out) · 46: 0 |
| `head` | rot | X | 0: 0 · 9: −10 (in) · 18: 20 (out) · 36: 20 · 46: 5 |
| `jaw` | rot | X | 0: 0 · 18: 0 · 24: −30 (out) · 33: 0 (in) · 46: 0 |
| `tail_01` | rot | Z | 0: 0 · 18: 15 (out) · 30: −10 · 46: 0 |

### `return` — Đoàn về tới đảo, giao hàng/kết quả
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P2 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 46 khung = 1,53 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_shake` khung 28 |
| Kích hoạt | Sự kiện đoàn về (D15.27); sau clip chuyển hành vi đảo |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: 0 · 6: −0,05 (out) · 15: 0,03 (out) · 24: 0 (in) · 46: 0 |
| `spine_02` | rot | Y | 0: 0 · 24: 0 · 27: 12 (out) · 30: −12 · 33: 8 · 36: −6 · 40: 0 · 46: 0 |
| `head` | rot | X | 0: −10 · 15: 10 (out) · 46: 0 |

### `scout_look` — Rồng thám sát tới điểm, quan sát rồi mở thông tin (D15.19)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P2 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 60 khung = 2 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_spot` khung 36 |
| Kích hoạt | Tới điểm thám sát; `ev_spot` mở thông tin trên bản đồ |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: 0 · 12: 0,05 (out) · 48: 0,05 · 60: 0 |
| `neck_01` | rot | X | 0: 0 · 12: 15 (out) · 48: 15 · 60: 0 |
| `head` | rot | Z | 0: 0 · 12: 0 · 24: 35 · 36: −35 · 48: 0 · 60: 0 |

### `fly_takeoff` — Cất cánh (rồng có cánh, D15.11)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P2 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWG, FBP (rig tham chiếu QWG) |
| Bỏ thêm | FBP: `leg_fl_*`, `leg_fr_*` |
| Marker | `ev_takeoff` khung 15 |
| Kích hoạt | Sau `depart` nếu hình thái bay; code nâng `root` theo đường cong cất cánh |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `wing_l_upper` | rot | Z | 0: 0 · 9: −30 (in) · 15: 80 (out) · 21: −40 (in) · 27: 80 (out) · 30: 60 |
| `wing_r_upper` | rot | Z | 0: 0 · 9: −30 (in) · 15: 80 (out) · 21: −40 (in) · 27: 80 (out) · 30: 60 |
| `pelvis` | pos | Y | 0: 0 · 9: −0,08 (in) · 15: 0,15 (out) · 30: 0,1 |
| `chest` | rot | X | 0: 0 · 9: −10 (in) · 15: 15 (out) · 30: 10 |
| `leg_fl_upper` | rot | X | 0: 0 · 15: 0 · 24: −60 (out) · 30: −60 |
| `leg_fr_upper` | rot | X | 0: 0 · 15: 0 · 24: −60 (out) · 30: −60 |
| `leg_hl_upper` | rot | X | 0: 0 · 15: 0 · 24: −60 (out) · 30: −60 |
| `leg_hr_upper` | rot | X | 0: 0 · 15: 0 · 24: −60 (out) · 30: −60 |

### `fly_loop` — Bay (trên bản đồ, khi thả về tự nhiên)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P2 |
| Lặp / cộng | Lặp |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWG, FBP (rig tham chiếu QWG) |
| Bỏ thêm | FBP: `leg_fl_*`, `leg_fr_*` |
| Marker | `ev_flap` khung 15 |
| Kích hoạt | Đang di chuyển bằng đường bay |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `wing_l_upper` | rot | Z | 0: 80 · 15: −40 · 30: 80 |
| `wing_r_upper` | rot | Z | 0: 80 · 15: −40 · 30: 80 |
| `wing_l_fore` | rot | Z | 0: −20 · 4: −20 · 19: 30 · 30: −20 |
| `wing_r_fore` | rot | Z | 0: −20 · 4: −20 · 19: 30 · 30: −20 |
| `pelvis` | pos | Y | 0: 0 · 15: 0,08 · 30: 0 |
| `tail_01` | rot | X | 0: 5 · 15: −5 · 30: 5 |
| `chest` | rot | X | 0: 10 (const) · 30: 10 (const) |
| `leg_fl_upper` | rot | X | 0: −60 (const) · 30: −60 (const) |
| `leg_fr_upper` | rot | X | 0: −60 (const) · 30: −60 (const) |
| `leg_hl_upper` | rot | X | 0: −60 (const) · 30: −60 (const) |
| `leg_hr_upper` | rot | X | 0: −60 (const) · 30: −60 (const) |

### `fly_land` — Hạ cánh
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P2 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWG, FBP (rig tham chiếu QWG) |
| Bỏ thêm | FBP: `leg_fl_*`, `leg_fr_*` |
| Marker | `ev_land` khung 21 |
| Kích hoạt | Tới đích hoặc về đảo; code hạ `root` tới đất đúng f21 |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `wing_l_upper` | rot | Z | 0: 80 · 12: 90 (out) · 21: 0 · 30: 0 |
| `wing_r_upper` | rot | Z | 0: 80 · 12: 90 (out) · 21: 0 · 30: 0 |
| `pelvis` | pos | Y | 0: 0,1 · 21: 0 (in) · 24: −0,06 (out) · 30: 0 |
| `leg_fl_upper` | rot | X | 0: −60 · 15: −60 · 21: 0 (out) · 30: 0 |
| `leg_fr_upper` | rot | X | 0: −60 · 15: −60 · 21: 0 (out) · 30: 0 |
| `leg_hl_upper` | rot | X | 0: −60 · 15: −60 · 21: 0 (out) · 30: 0 |
| `leg_hr_upper` | rot | X | 0: −60 · 15: −60 · 21: 0 (out) · 30: 0 |

### `swim_loop` — Bơi (Hải long, Xà long, D15.11)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P2 |
| Lặp / cộng | Lặp |
| Độ dài (họ tham chiếu) | 36 khung = 1,2 s |
| Họ áp dụng | AQD, SRP |
| Marker | — |
| Kích hoạt | Đoạn đường nước; `root` ở mặt nước, thân chìm 0,4 m |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: −0,4 (const) · 36: −0,4 (const) |
| `head` | rot | X | 0: 10 (const) · 36: 10 (const) |
| `spine_02` | rot | Z | 0: 6 · 18: −6 · 36: 6 |
| `tail_01` | rot | Z | 0: 20 · 18: −20 · 36: 20 |
| `tail_02` | rot | Z | 0: 17 · 18: −17 · 36: 17 |
| `tail_03` | rot | Z | 0: 14,45 · 18: −14,45 · 36: 14,45 |
| `tail_04` | rot | Z | 0: 12,2825 · 18: −12,2825 · 36: 12,2825 |
| `leg_fl_upper` | rot | X | 0: 25 · 18: −25 · 36: 25 |
| `leg_fr_upper` | rot | X | 0: −25 · 18: 25 · 36: −25 |
| `leg_hl_upper` | rot | X | 0: −25 · 18: 25 · 36: −25 |
| `leg_hr_upper` | rot | X | 0: 25 · 18: −25 · 36: 25 |

### `glide_takeoff`, `glide_loop`, `glide_land` — Lượn bay cho rồng không cánh (D15.11, người dùng duyệt 2026-12-09)

Mọi rồng bay trên bản đồ ([D15-Sea-Travel](../01-Gameplay/D15-Sea-Travel.md)). 20 loài không cánh (họ QWL, HQD, SRP, AQD) bay theo kiểu **rồng phương Đông**: không vỗ cánh, thân uốn sóng chạy từ ngực ra đuôi, chân thu sát bụng, đầu giữ thẳng. Rig tham chiếu SRP (thân dài nhất); họ khác theo ánh xạ §1. Ba clip dưới đây thay `fly_*` cho các họ này; QWG, FBP giữ `fly_*`.

Hiệu ứng đi kèm (đề xuất, chưa có trong `vfx_specs`): vệt mây mỏng dưới thân cho QWL, HQD, SRP; vệt gợn nước sáng cho AQD. Chỉ là hình, không đổi tốc độ. Chưa nhập vào `animation_specs` và `animation_keyframes`; nhập cùng đợt art P2. **Chưa có ba clip này thì chưa mở bản đồ P2.**

#### `glide_takeoff` — Bốc lên
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P2 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWL, HQD, SRP, AQD (rig tham chiếu SRP) |
| Bỏ thêm | SRP: `leg_*` (theo §1) |
| Marker | `ev_lift` khung 18 (bật vệt mây/gợn nước) |
| Kích hoạt | Sau `depart` trên bản đồ; code nâng `root` theo cùng đường cong cất cánh của `fly_takeoff` |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: 0 · 9: −0,06 (in) · 18: 0,15 (out) · 30: 0,1 |
| `chest` | rot | X | 0: 0 · 9: −8 (in) · 18: 12 (out) · 30: 8 |
| `neck_01` | rot | X | 0: 0 · 18: −10 (out) · 30: −6 |
| `tail_01` | rot | X | 0: 0 · 18: −15 (out) · 30: −5 |
| `tail_02` | rot | X | 0: 0 · 21: −12 (out) · 30: −4 |
| `leg_fl_upper` | rot | X | 0: 0 · 12: 0 · 24: −50 (out) · 30: −50 |
| `leg_fr_upper` | rot | X | 0: 0 · 12: 0 · 24: −50 (out) · 30: −50 |
| `leg_hl_upper` | rot | X | 0: 0 · 12: 0 · 24: 50 (out) · 30: 50 |
| `leg_hr_upper` | rot | X | 0: 0 · 12: 0 · 24: 50 (out) · 30: 50 |

#### `glide_loop` — Lượn
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P2 |
| Lặp / cộng | Lặp |
| Độ dài (họ tham chiếu) | 48 khung = 1,6 s |
| Họ áp dụng | QWL, HQD, SRP, AQD (rig tham chiếu SRP) |
| Bỏ thêm | SRP: `leg_*` |
| Marker | — |
| Kích hoạt | Đang bay trên bản đồ |

Sóng thân lệch pha một phần tư chu kỳ (12 khung) mỗi đốt, biên độ tăng dần về đuôi; cổ lắc ngược chiều ngực để đầu gần như đứng yên.

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: 0 · 24: 0,06 · 48: 0 |
| `chest` | rot | Z | 0: 6 · 24: −6 · 48: 6 |
| `spine_02` | rot | Z | 0: 0 · 12: −8 · 36: 8 · 48: 0 |
| `spine_01` | rot | Z | 0: −8 · 24: 8 · 48: −8 |
| `tail_01` | rot | Z | 0: 0 · 12: 12 · 36: −12 · 48: 0 |
| `tail_02` | rot | Z | 0: 14 · 24: −14 · 48: 14 |
| `tail_03` | rot | Z | 0: 0 · 12: −16 · 36: 16 · 48: 0 |
| `tail_04` | rot | Z | 0: −18 · 24: 18 · 48: −18 |
| `neck_01` | rot | Z | 0: −4 · 24: 4 · 48: −4 |
| `head` | rot | X | 0: −5 (const) · 48: −5 (const) |
| `leg_fl_upper` | rot | X | 0: −50 (const) · 48: −50 (const) |
| `leg_fr_upper` | rot | X | 0: −50 (const) · 48: −50 (const) |
| `leg_hl_upper` | rot | X | 0: 50 (const) · 48: 50 (const) |
| `leg_hr_upper` | rot | X | 0: 50 (const) · 48: 50 (const) |

Hệ số §1 vẫn áp: HQD lượn chậm và nhỏ (×1,25 nhịp, ×0,7 biên độ), SRP uốn lớn nhất (×1,2), AQD mềm (vây thu theo ánh xạ AQD).

#### `glide_land` — Hạ xuống
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P2 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 24 khung = 0,8 s |
| Họ áp dụng | QWL, HQD, SRP, AQD (rig tham chiếu SRP) |
| Bỏ thêm | SRP: `leg_*` |
| Marker | `ev_touchdown` khung 16 (tắt vệt mây/gợn nước) |
| Kích hoạt | Tới đảo đích hoặc về bến; code hạ `root` như `fly_land` |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: 0,1 · 16: −0,05 (in) · 24: 0 |
| `chest` | rot | X | 0: 8 · 16: −6 (in) · 24: 0 |
| `tail_01` | rot | X | 0: −5 · 16: 8 (in) · 24: 0 |
| `leg_fl_upper` | rot | X | 0: −50 · 14: 0 (in) · 24: 0 |
| `leg_fr_upper` | rot | X | 0: −50 · 14: 0 (in) · 24: 0 |
| `leg_hl_upper` | rot | X | 0: 50 · 14: 0 (in) · 24: 0 |
| `leg_hr_upper` | rot | X | 0: 50 · 14: 0 (in) · 24: 0 |

**Cách hiện trên bản đồ (P2):** đoàn hiện bằng mô hình LOD2 của rồng dẫn đầu, scale bản đồ 0,25. Theo D15.11 (người dùng 2026-12-09) mọi rồng bay trên bản đồ: có cánh (QWG, FBP) dùng `fly_*`; rig không cánh (QWL, HQD, SRP, AQD) dùng `glide_*` ở trên. `swim_loop` không còn dùng trên bản đồ.

| Thông số chuyển động gốc | Giá trị |
|---|---|
| Độ cao bay trên bản đồ | 1,5 m × scale bản đồ; cất cánh lên tới độ cao này trong 1,0 s (`out`), hạ cánh 0,7 s (`in`) |
| Tốc độ phát `fly_loop`, `glide_loop` | 1,0× khi bay thẳng; 1,3× khi đoàn tăng tốc (tech) |
| Nghiêng khi rẽ | `root` nghiêng Y = −góc rẽ × 0,5, tối đa 25°, đổi trong 0,3 s |


## 3. Phòng thủ

### `guard` — Rồng được gán phòng thủ đứng canh gần tháp canh/tháp hộ vệ (D14.03, D14.07)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P3 |
| Lặp / cộng | Lặp |
| Độ dài (họ tham chiếu) | 90 khung = 3 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Rồng có nhiệm vụ phòng thủ và đang rảnh tại vị trí canh |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: −0,03 (const) · 90: −0,03 (const) |
| `chest` | rot | X | 0: 5 (const) · 90: 5 (const) |
| `head` | rot | Z | 0: −30 · 45: 30 · 90: −30 |
| `tail_01` | rot | Z | 0: 8 · 45: −8 · 90: 8 |
| `spine_02` | rot | X | 0: 0 · 45: 2 · 90: 0 |

### `alert` — Báo hiệu đảo vừa bị tấn công khi người chơi quay lại (báo cáo raid, D14)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P3 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_alert` khung 6 |
| Kích hoạt | Mở game có báo cáo phòng thủ chưa xem: mỗi rồng phòng thủ phát 1 lần, lệch nhau 0–0,5 s |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `head` | rot | X | 0: 0 · 3: 15 (out) · 12: 15 · 30: 5 |
| `jaw` | rot | X | 0: 0 · 3: 0 · 6: −30 (out) · 18: −30 · 24: 0 (in) · 30: 0 |
| `pelvis` | pos | Y | 0: 0 · 3: −0,04 (out) · 9: 0,02 · 30: 0 |

Trận phòng thủ (snapshot) dùng nguyên clip chiến đấu (AN07). Hai clip trên chỉ cho đảo: rồng canh và rồng báo hiệu khi người chơi mở game có báo cáo phòng thủ mới. Rồng gục trong snapshot **không** bị thương ngoài đời (D14.33) nên không có clip bị thương.

| Thông số | Giá trị |
|---|---|
| Vị trí canh | Ô cạnh công trình phòng thủ gần nhất, mặt hướng ra biển |
| Đi tuần | Mỗi 20–40 s (ngẫu nhiên đều) đi `walk` tới ô canh khác trong bán kính 4 ô rồi về `guard` |
| `alert` | Rồng phòng thủ phát lệch nhau 0–0,5 s; tối đa 5 rồng |


## 4. Thả về tự nhiên

### `farewell` — Rồng nhìn lại người chơi, gật đầu, vẫy đuôi trước khi đi (D05.18, không cảm giác bị phạt)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 60 khung = 2 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_nod` khung 30 |
| Kích hoạt | Xác nhận thả; sau clip là đường bay về chân trời (§C) |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `head` | rot | Z | 0: 0 · 15: 60 · 30: 60 · 45: 0 · 60: 0 |
| `head` | rot | X | 0: 0 · 24: 0 · 30: −15 · 36: 0 · 60: 0 |
| `tail_01` | rot | Z | 0: 0 · 30: 0 · 36: 20 · 42: −20 · 48: 20 · 54: 0 · 60: 0 |

**Toàn bộ cảnh thả (tối đa 12 s, có nút Bỏ qua):**

| Pha | Thời lượng | Chuyển động `root` | Clip |
|---|---:|---|---|
| 1. Chào | 2,0 s | Đứng yên, camera bay tới (`motion.camera_focus`) | `farewell` |
| 2. Ra bờ (không bay, không bơi: QWL, HQD) | ≤ 4,0 s | Đi tới mép đảo gần nhất | `walk` |
| 3. Đi về chân trời | 6,0 s | Cung đường: ngang 40 m, cao +12 m (bay) / 0 m (bơi), `inout`; scale 1 → 0,6; mờ dần 1,5 s cuối | QWG, FBP: `fly_takeoff` → `fly_loop`. AQD, SRP: `swim_loop`. QWL, HQD: luồng gió ấm (VFX hạt màu nguyên tố) nâng rồng, rồng giữ khung cuối `farewell`, cung đường cao +12 m |
| 4. Kết | 0,5 s | — | Toast "đã về tự nhiên" (D05.18) |

Giảm chuyển động: bỏ pha 2–3, rồng mờ dần 0,5 s sau `farewell`.


## 5. Lên cấp, kỹ năng, trang bị

### `levelup` — Rồng lên cấp
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 36 khung = 1,2 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_glow` khung 12 |
| Kích hoạt | Receipt lên cấp; nếu rồng đang làm việc thì chỉ phát VFX vòng sáng, không ngắt `work` |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: 0 · 6: −0,05 (in) · 12: 0,1 (out) · 21: 0 (in) · 24: −0,03 (out) · 36: 0 |
| `head` | rot | X | 0: 0 · 6: −5 · 12: 20 (out) · 36: 0 |
| `spine_02` | rot | X | 0: 0 · 6: −5 · 12: 8 · 24: 0 · 36: 0 |

### `nod` — Xác nhận học/nâng kỹ năng, đổi trang bị (trang bị không hiện trên mô hình, D05.38)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần · cộng (additive) |
| Độ dài (họ tham chiếu) | 18 khung = 0,6 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Receipt nâng kỹ năng hoặc đổi trang bị; cộng lên clip đang chạy |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `head` | rot | X | 0: 0 · 6: −12 (out) · 12: 4 · 18: 0 |

Trang bị không hiện trên mô hình (D05.38) nên đổi trang bị chỉ có `nod` và biểu tượng ở `sk_head_top`. Học/nâng kỹ năng: `nod` + VFX biểu tượng kỹ năng 0,6 s; trong hồ sơ rồng phát thêm clip `skill` của họ một lần để người chơi xem.

| Thông số VFX lên cấp | Giá trị |
|---|---|
| Vòng sáng ở `sk_ground` | Bắt đầu ở `ev_glow`, bán kính 0 → 1,2 m × `stage_scale` trong 0,4 s (`out`), mờ 0,3 s |
| Màu | Màu nguyên tố chủ đạo (ART_BIBLE §3) |
| Số cấp | Chữ "Cấp n" bay lên từ `sk_head_top` 0,8 s |


## 6. Chạm, gọi, kéo

### `tap_react` — Người chơi chạm vào rồng
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần · cộng (additive) |
| Độ dài (họ tham chiếu) | 16 khung = 0,53 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Chạm rồng; cùng lúc lớp nhìn quay đầu về camera (AN03 §4) |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `neck_02` | rot | X | 0: 0 · 4: 10 (out) · 16: 0 |
| `spine_02` | rot | Y | 0: 0 · 4: 3 (out) · 16: 0 |

### `picked_up` — Rồng bị nhấc lên khi người chơi kéo đi giao việc
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Lặp |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Giữ và kéo rồng; code nâng `root` 0,6 m × `stage_scale`, rồng đi theo ngón tay có trễ 0,1 s |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `leg_fl_upper` | rot | X | 0: 20 · 15: 30 · 30: 20 |
| `leg_fr_upper` | rot | X | 0: 30 · 15: 20 · 30: 30 |
| `leg_hl_upper` | rot | X | 0: −20 · 15: −30 · 30: −20 |
| `leg_hr_upper` | rot | X | 0: −30 · 15: −20 · 30: −30 |
| `leg_fl_lower` | rot | X | 0: 15 (const) · 30: 15 (const) |
| `leg_fr_lower` | rot | X | 0: 15 (const) · 30: 15 (const) |
| `leg_hl_lower` | rot | X | 0: 15 (const) · 30: 15 (const) |
| `leg_hr_lower` | rot | X | 0: 15 (const) · 30: 15 (const) |
| `tail_01` | rot | X | 0: −20 · 15: −30 · 30: −20 |
| `head` | rot | X | 0: −5 · 15: 0 · 30: −5 |

### `put_down` — Thả rồng xuống vị trí mới
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 16 khung = 0,53 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_land` khung 4 |
| Kích hoạt | Nhả tay; code hạ `root` tới đất trong 4 khung |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `pelvis` | pos | Y | 0: 0,05 · 4: −0,06 (in) · 9: 0,01 (out) · 16: 0 |

### `refuse` — Rồng không nhận việc (đói 0–9, năng lượng < 20, đang bận; D06.06)
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 30 khung = 1 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Server từ chối giao việc; kèm toast lý do |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `head` | rot | Z | 0: 0 · 5: −20 · 12: 20 · 19: −15 · 26: 0 · 30: 0 |
| `pelvis` | pos | Y | 0: 0 · 6: −0,02 · 30: 0 |

| Thông số tương tác | Giá trị |
|---|---|
| Chạm | `tap_react` + lớp nhìn quay đầu về camera trong 0,2 s; mở panel rồng theo UX05 `motion.panel` |
| Giữ để nhấc | Giữ 0,35 s rồi mới nhấc (tránh nhầm với kéo camera) |
| Độ cao khi nhấc | `root` +0,6 m × `stage_scale`, lên trong 0,15 s (`out`) |
| Theo ngón tay | Vị trí `root` tiến tới điểm chạm với hệ số 0,25 mỗi khung (khoảng trễ 0,1 s ở 30 FPS); nghiêng Y theo vận tốc ngang, tối đa 15° |
| Ô hợp lệ / không hợp lệ | Viền vòng `sk_ground` xanh / đỏ; nhả ở ô không hợp lệ: bay về chỗ cũ 0,3 s rồi `refuse` |
| Gọi rồng | Rồng quay mặt về điểm gọi (180°/s), `walk` tới; tới nơi phát `tap_react` |


## 7. Hồ sơ và bộ sưu tập

### `showcase` — Tư thế trưng bày trong màn hồ sơ rồng và codex
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Lặp |
| Độ dài (họ tham chiếu) | 120 khung = 4 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Mở `dragon_profile`/`codex`; xoay xem theo §F |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `chest` | rot | X | 0: 8 (const) · 120: 8 (const) |
| `spine_02` | rot | X | 0: 0 · 60: 3 · 120: 0 |
| `head` | rot | X | 0: 12 (const) · 120: 12 (const) |
| `head` | rot | Z | 0: −10 · 60: 10 · 120: −10 |
| `tail_01` | rot | Z | 0: 10 · 60: −10 · 120: 10 |

| Thông số xoay xem | Giá trị |
|---|---|
| Kéo ngang | Xoay `root` quanh trục đứng 0,4° mỗi điểm ảnh |
| Quán tính | Vận tốc góc × 0,92 mỗi khung sau khi nhả |
| Tự xoay | Sau 3 s không chạm: 20°/s, tăng dần trong 0,5 s |
| Giới hạn | Không cho xoay dọc; zoom bằng hai ngón 0,8×–1,5× |
| Ánh sáng | Một đèn chính 45° + đèn viền; tắt camera đảo (D21) |
| Codex chưa mở | Khung 0 của `showcase`, vật liệu đen đặc (bóng), không xoay |


## 8. Ngày đêm

### `yawn` — Ngáp lúc chiều tối
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 60 khung = 2 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | `ev_yawn` khung 24 |
| Kích hoạt | Pha `dusk` bắt đầu (`day_night_seconds`) |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `neck_01` | rot | X | 0: 0 · 15: 20 (in) · 30: 25 · 45: 0 · 60: 0 |
| `jaw` | rot | X | 0: 0 · 12: 0 · 24: −45 · 36: −45 · 45: 0 · 60: 0 |
| `spine_02` | rot | X | 0: 0 · 15: 4 · 30: 6 · 45: 0 · 60: 0 |

### `stretch` — Vươn vai lúc bình minh
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 76 khung = 2,53 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Pha `dawn` bắt đầu, rồng đang thức dậy |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `leg_fl_upper` | rot | X | 0: 0 · 20: 45 · 50: 45 · 66: 0 · 76: 0 |
| `leg_fr_upper` | rot | X | 0: 0 · 20: 45 · 50: 45 · 66: 0 · 76: 0 |
| `spine_01` | rot | X | 0: 0 · 20: −12 · 50: −12 · 66: 0 · 76: 0 |
| `pelvis` | pos | Y | 0: 0 · 20: 0,03 · 50: 0,03 · 66: 0 · 76: 0 |
| `head` | rot | X | 0: 0 · 20: 15 · 50: 15 · 66: 0 · 76: 0 |
| `tail_01` | rot | X | 0: 0 · 20: 25 · 50: 25 · 66: 0 · 76: 0 |

### `look_sky` — Ngước nhìn trời đêm
| Thuộc tính | Giá trị |
|---|---|
| Giai đoạn | P1 |
| Lặp / cộng | Một lần |
| Độ dài (họ tham chiếu) | 60 khung = 2 s |
| Họ áp dụng | QWL, QWG, HQD, SRP, FBP, AQD |
| Marker | — |
| Kích hoạt | Pha `night`, rồng rảnh, tính cách điềm tĩnh |

| Xương | Kênh | Trục | Keyframe |
|---|---|---|---|
| `neck_01` | rot | X | 0: 0 · 15: 25 · 45: 25 · 60: 0 |
| `head` | rot | X | 0: 0 · 15: 15 · 45: 15 · 60: 0 |

| Quy tắc kích hoạt | Giá trị |
|---|---|
| Thời điểm | Khi bắt đầu pha (`day_night_seconds`: dawn, dusk, night) |
| Ai phát | Rồng rảnh (`Idle`/`Autonomous`, AN03 §1.2), trong khung nhìn |
| Lệch giờ | Mỗi rồng chọn ngẫu nhiên 0–60 s sau đầu pha |
| Tối đa cùng lúc | 5 rồng (máy thấp 3) |
| Mỗi rồng | Tối đa 1 lần mỗi pha |


## 9. Ghi vào state machine (AN03)
| Clip | Layer | Ưu tiên so với AN03 §1.2 | Ngắt được bởi |
|---|---|---|---|
| `depart`, `return`, `fly_*`, `glide_*`, `swim_loop`, `scout_look` | Trạng thái | Ngoài đảo / trên bản đồ, không xung đột | Không |
| `guard` | Trạng thái | Thay `Idle` cho rồng có nhiệm vụ phòng thủ | Mọi trạng thái ưu tiên cao hơn |
| `alert`, `levelup`, `farewell` | Trạng thái, một lần | Chen vào, rồi về trạng thái trước | `Feeding`, kéo rồng |
| `nod`, `tap_react` | Layer cộng (cùng layer với `hit`) | Không đổi trạng thái | — |
| `picked_up`, `put_down`, `refuse` | Trạng thái | Cao nhất trong lúc người chơi kéo | Không |
| `showcase` | Animator riêng của màn hồ sơ | — | — |
| `yawn`, `stretch`, `look_sky` | Trạng thái, một lần | Chỉ khi `Idle`/`Autonomous` | Mọi trạng thái khác |

Clip mới thêm vào `AC_<RIG>` của từng họ áp dụng; không thêm vào rig quái.

## 10. Ngân sách
20 clip mới × 6 họ, trừ clip chỉ dành cho một số họ ≈ 100 clip, cộng 3 clip `glide_*` × 4 họ = 12 clip (2026-12-09), độ dài trung bình 1,6 s. Ước 2,5–3 MB sau nén, tổng animation vẫn dưới mục tiêu 8 MB (AN05 §4). Clip P2–P3 (bản đồ, phòng thủ) đóng gói riêng, tải khi mở tính năng.
