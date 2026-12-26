# AN10 — Hợp đồng khung xương và tách ngoại hình khỏi animation

**Trạng thái:** đặc tả kỹ thuật để lập trình viên làm theo ngay. Giải bài toán: rồng lớn lên, tiến hóa (210 hình thái), đổi màu và hoa văn theo gen, nhưng **mọi clip animation của rig vẫn chạy đúng mà không sửa clip nào**. Dữ liệu máy đọc nằm trong `animation_specs.json` (`rig_contract`, `rigs[].bones`, `rigs[].module_slots`, `rigs[].contract_hash`).

## 0. Ý tưởng cốt lõi trong 5 câu
1. Một clip Generic của Unity chỉ là danh sách đường cong gắn với **đường dẫn xương** (ví dụ `Armature/root/pelvis/spine_01`) và **kênh** (xoay, vị trí). Unity ráp clip vào bất kỳ mô hình nào có đúng các đường dẫn đó.
2. Vì vậy, mọi loài và mọi hình thái trong một họ phải dùng **cùng tên, cùng cây, cùng thứ tự xương, cùng hướng trục nghỉ**. Đây là "hợp đồng khung xương" (§2).
3. Clip chỉ chứa **xoay** (trừ vài xương được phép có vị trí). Xoay không phụ thuộc chiều dài xương, nên loài cổ dài hay chân ngắn vẫn dùng chung clip (§3).
4. Ngoại hình chia ba lớp độc lập: **khung xương** (cố định theo họ), **hình khối** (mesh thân + mô-đun gắn vào xương có sẵn), **bề mặt** (màu, hoa văn, phát sáng trong shader). Tiến hóa và gen chỉ đổi lớp 2 và 3 (§1).
5. Lúc chạy, đổi hình thái = **thay mesh và vật liệu trên cùng một bộ xương**; Animator không bị khởi tạo lại, clip đang chạy vẫn tiếp tục (§7).

## 1. Ba lớp ngoại hình
| Lớp | Gồm | Dữ liệu điều khiển | Ai được đổi | Ảnh hưởng tới animation |
|---|---|---|---|---|
| **1. Khung xương** | Tên, cây, thứ tự, hướng trục nghỉ của xương | `rigs[].bones` (hợp đồng) | Không ai lúc chạy; đổi chỉ khi nâng phiên bản hợp đồng (§10.5) | Là thứ clip bám vào |
| **1b. Tỷ lệ xương** | Chiều dài xương theo nhóm (cổ, đuôi, chân, thân, cánh) | Hồ sơ tỷ lệ của loài (§3) | Theo loài, cố định suốt đời con rồng | Không cần sửa clip; có bộ bù độ cao `pelvis` (§3.3) |
| **1c. Độ lệch theo tuổi** | BlendShape đầu/chân theo tỷ lệ đích | `stage_offsets` (AN01 §4) | Khi đổi giai đoạn tuổi | Không có curve scale nên clip không ghi đè |
| **2. Hình khối** | Mesh thân loài + mô-đun (sừng, mào, gai lưng, chóp đuôi, giáp, viền cánh, râu) | Công thức hình thái (§4, §5) | Loài, tiến hóa | Mô-đun skin vào xương có sẵn, không thêm xương |
| **3. Bề mặt** | Màu nền/nhấn, hoa văn, độ phủ, độ nhám vảy, màu mắt, phát sáng | `species_phenotypes.json`, gen, `evolution_visuals.json` | Gen, tiến hóa | Không liên quan |

**Bảng tra nhanh: thay đổi gì thì làm gì**
| Thay đổi | Lớp | Việc phải làm | Sửa clip? |
|---|---|---|---|
| Đổi màu, hoa văn do gen | 3 | Đặt tham số vật liệu (§6) | Không |
| Tiến hóa E1→E4: gai, sừng, mào, giáp lớn dần, hoa văn phủ nhiều hơn | 2 + 3 | Dựng mesh hình thái mới từ mô-đun, đổi mesh lúc chạy (§5, §7) | Không |
| Lớn lên sơ sinh → thiếu niên → trưởng thành | 1c | Tween scale `root` + BlendShape đầu/chân (§7.4) | Không |
| Thêm loài mới cùng họ | 1b + 2 + 3 | Hồ sơ tỷ lệ + mesh thân + công thức (§10.1) | Không |
| Loài cần dáng riêng (ví dụ đi khập khiễng) | — | Sinh biến thể clip `_v2` từ script, gắn qua Override Controller | Thêm clip, không sửa clip cũ |
| Thêm họ rồng mới (rig mới) | 1 | Hợp đồng mới + bộ clip mới | Bộ clip mới cho họ đó |

## 2. Hợp đồng khung xương
### 2.1 Mười luật
| # | Luật | Vì sao |
|---|---|---|
| R1 | Tên xương đúng như bảng §2.3, phân biệt hoa thường, không dấu cách | Clip Generic tìm xương theo đường dẫn chuỗi |
| R2 | Cây cha–con đúng như bảng; đối tượng armature trong Blender tên `Armature` | Đường dẫn = chuỗi tên từ `Armature` xuống |
| R3 | Thứ tự xương khi xuất đúng cột "#" | Thứ tự này phục vụ xuất asset. Khi nhập, ghi đường dẫn theo đúng palette thực tế của từng mesh/LOD (§7.2). |
| R4 | **Hướng trục nghỉ (rest rotation) của mỗi xương giống hệt nhau** ở mọi loài và hình thái trong họ. Chỉ chiều dài (vị trí cục bộ dọc trục +Y của xương cha) được khác | Clip lưu xoay **tuyệt đối** cục bộ; hướng nghỉ khác là tư thế lệch |
| R5 | Trục cục bộ theo Blender: +Y dọc xương về phía con, +X sang trái của con vật khi bind, +Z hướng lên lưng. Xoay X = gật, Y = nghiêng, Z = quay (AN07 §0) | Để số trong AN07/AN08 có nghĩa như nhau ở mọi loài |
| R6 | Clip có curve xoay cho mọi xương trừ `root`; curve vị trí **chỉ** cho xương ở cột "Kênh = xoay + vị trí"; **không** curve scale | Vị trí phụ thuộc chiều dài xương; scale ghi đè offset tuổi |
| R7 | Không thêm xương ngoài bảng, kể cả cho mô-đun tiến hóa | Xương lạ làm lệch thứ tự và hash |
| R8 | Socket `sk_*` là đối tượng con (empty), **không** phải xương, không tham gia skin | Socket đổi vị trí theo hình thái mà không đụng hợp đồng |
| R9 | Bind pose của mọi loài là cùng một tư thế đứng chuẩn (P0 của AN07), mặt hướng +Y thế giới Blender (= +Z Unity) | Chuyển tiếp giữa clip và tư thế nghỉ khớp nhau |
| R10 | File xuất ghi thuộc tính tùy chỉnh `wings_rig` = mã rig và `wings_contract` = hash; script nhập Unity từ chối file sai hash | Bắt lỗi ngay khi nhập thay vì thấy rồng méo lúc chơi |

### 2.2 Hash hợp đồng
`contract_hash` = 12 ký tự đầu SHA-1 của chuỗi `name|parent;name|parent;...` theo đúng thứ tự xương (parent rỗng với `root`). Script Blender và Unity cùng tính lại và so với `animation_specs.json`.

### 2.3 Bảng xương từng rig
"Còn ở LOD" cho biết mesh LOD nào được skin vào xương đó. Mọi LOD dùng **chung bộ xương**; khi tạo LOD1/LOD2, trọng số của xương bị bỏ dồn về **tổ tiên gần nhất còn giữ**. Socket gắn vào xương theo AN01 §3.

#### `QWL` (quadruped_wingless) — 25 xương, hash hợp đồng `ef6a24f03b12`

| # | Xương | Cha | Kênh | Còn ở LOD | Đường dẫn trong Unity |
|---:|---|---|---|---|---|
| 0 | `root` | — | — | 0, 1, 2 | `Armature/root` |
| 1 | `pelvis` | `root` | xoay + vị trí | 0, 1, 2 | `Armature/root/pelvis` |
| 2 | `spine_01` | `pelvis` | xoay | 0, 1 | `Armature/root/pelvis/spine_01` |
| 3 | `spine_02` | `spine_01` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02` |
| 4 | `chest` | `spine_02` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest` |
| 5 | `neck_01` | `chest` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01` |
| 6 | `neck_02` | `neck_01` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02` |
| 7 | `head` | `neck_02` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02/head` |
| 8 | `jaw` | `head` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02/head/jaw` |
| 9 | `tail_01` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/tail_01` |
| 10 | `tail_02` | `tail_01` | xoay | 0, 1 | `Armature/root/pelvis/tail_01/tail_02` |
| 11 | `tail_03` | `tail_02` | xoay | 0 | `Armature/root/pelvis/tail_01/tail_02/tail_03` |
| 12 | `tail_04` | `tail_03` | xoay | 0 | `Armature/root/pelvis/tail_01/tail_02/tail_03/tail_04` |
| 13 | `leg_fl_upper` | `chest` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fl_upper` |
| 14 | `leg_fl_lower` | `leg_fl_upper` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fl_upper/leg_fl_lower` |
| 15 | `leg_fl_foot` | `leg_fl_lower` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fl_upper/leg_fl_lower/leg_fl_foot` |
| 16 | `leg_fr_upper` | `chest` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fr_upper` |
| 17 | `leg_fr_lower` | `leg_fr_upper` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fr_upper/leg_fr_lower` |
| 18 | `leg_fr_foot` | `leg_fr_lower` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fr_upper/leg_fr_lower/leg_fr_foot` |
| 19 | `leg_hl_upper` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/leg_hl_upper` |
| 20 | `leg_hl_lower` | `leg_hl_upper` | xoay | 0, 1 | `Armature/root/pelvis/leg_hl_upper/leg_hl_lower` |
| 21 | `leg_hl_foot` | `leg_hl_lower` | xoay | 0 | `Armature/root/pelvis/leg_hl_upper/leg_hl_lower/leg_hl_foot` |
| 22 | `leg_hr_upper` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/leg_hr_upper` |
| 23 | `leg_hr_lower` | `leg_hr_upper` | xoay | 0, 1 | `Armature/root/pelvis/leg_hr_upper/leg_hr_lower` |
| 24 | `leg_hr_foot` | `leg_hr_lower` | xoay | 0 | `Armature/root/pelvis/leg_hr_upper/leg_hr_lower/leg_hr_foot` |

#### `QWG` (quadruped_winged) — 33 xương, hash hợp đồng `7e46399b34df`

| # | Xương | Cha | Kênh | Còn ở LOD | Đường dẫn trong Unity |
|---:|---|---|---|---|---|
| 0 | `root` | — | — | 0, 1, 2 | `Armature/root` |
| 1 | `pelvis` | `root` | xoay + vị trí | 0, 1, 2 | `Armature/root/pelvis` |
| 2 | `spine_01` | `pelvis` | xoay | 0, 1 | `Armature/root/pelvis/spine_01` |
| 3 | `spine_02` | `spine_01` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02` |
| 4 | `chest` | `spine_02` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest` |
| 5 | `neck_01` | `chest` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01` |
| 6 | `neck_02` | `neck_01` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02` |
| 7 | `head` | `neck_02` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02/head` |
| 8 | `jaw` | `head` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02/head/jaw` |
| 9 | `tail_01` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/tail_01` |
| 10 | `tail_02` | `tail_01` | xoay | 0, 1 | `Armature/root/pelvis/tail_01/tail_02` |
| 11 | `tail_03` | `tail_02` | xoay | 0 | `Armature/root/pelvis/tail_01/tail_02/tail_03` |
| 12 | `tail_04` | `tail_03` | xoay | 0 | `Armature/root/pelvis/tail_01/tail_02/tail_03/tail_04` |
| 13 | `leg_fl_upper` | `chest` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fl_upper` |
| 14 | `leg_fl_lower` | `leg_fl_upper` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fl_upper/leg_fl_lower` |
| 15 | `leg_fl_foot` | `leg_fl_lower` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fl_upper/leg_fl_lower/leg_fl_foot` |
| 16 | `leg_fr_upper` | `chest` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fr_upper` |
| 17 | `leg_fr_lower` | `leg_fr_upper` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fr_upper/leg_fr_lower` |
| 18 | `leg_fr_foot` | `leg_fr_lower` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fr_upper/leg_fr_lower/leg_fr_foot` |
| 19 | `leg_hl_upper` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/leg_hl_upper` |
| 20 | `leg_hl_lower` | `leg_hl_upper` | xoay | 0, 1 | `Armature/root/pelvis/leg_hl_upper/leg_hl_lower` |
| 21 | `leg_hl_foot` | `leg_hl_lower` | xoay | 0 | `Armature/root/pelvis/leg_hl_upper/leg_hl_lower/leg_hl_foot` |
| 22 | `leg_hr_upper` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/leg_hr_upper` |
| 23 | `leg_hr_lower` | `leg_hr_upper` | xoay | 0, 1 | `Armature/root/pelvis/leg_hr_upper/leg_hr_lower` |
| 24 | `leg_hr_foot` | `leg_hr_lower` | xoay | 0 | `Armature/root/pelvis/leg_hr_upper/leg_hr_lower/leg_hr_foot` |
| 25 | `wing_l_upper` | `chest` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/wing_l_upper` |
| 26 | `wing_l_fore` | `wing_l_upper` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/wing_l_upper/wing_l_fore` |
| 27 | `wing_l_hand` | `wing_l_fore` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/wing_l_upper/wing_l_fore/wing_l_hand` |
| 28 | `wing_l_tip` | `wing_l_hand` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/wing_l_upper/wing_l_fore/wing_l_hand/wing_l_tip` |
| 29 | `wing_r_upper` | `chest` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/wing_r_upper` |
| 30 | `wing_r_fore` | `wing_r_upper` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/wing_r_upper/wing_r_fore` |
| 31 | `wing_r_hand` | `wing_r_fore` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/wing_r_upper/wing_r_fore/wing_r_hand` |
| 32 | `wing_r_tip` | `wing_r_hand` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/wing_r_upper/wing_r_fore/wing_r_hand/wing_r_tip` |

#### `HQD` (heavy_quadruped) — 24 xương, hash hợp đồng `8ff06803e884`

| # | Xương | Cha | Kênh | Còn ở LOD | Đường dẫn trong Unity |
|---:|---|---|---|---|---|
| 0 | `root` | — | — | 0, 1, 2 | `Armature/root` |
| 1 | `pelvis` | `root` | xoay + vị trí | 0, 1, 2 | `Armature/root/pelvis` |
| 2 | `spine_01` | `pelvis` | xoay | 0, 1 | `Armature/root/pelvis/spine_01` |
| 3 | `spine_02` | `spine_01` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02` |
| 4 | `chest` | `spine_02` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest` |
| 5 | `neck_01` | `chest` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01` |
| 6 | `neck_02` | `neck_01` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02` |
| 7 | `head` | `neck_02` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02/head` |
| 8 | `jaw` | `head` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02/head/jaw` |
| 9 | `tail_01` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/tail_01` |
| 10 | `tail_02` | `tail_01` | xoay | 0, 1 | `Armature/root/pelvis/tail_01/tail_02` |
| 11 | `tail_03` | `tail_02` | xoay | 0 | `Armature/root/pelvis/tail_01/tail_02/tail_03` |
| 12 | `leg_fl_upper` | `chest` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fl_upper` |
| 13 | `leg_fl_lower` | `leg_fl_upper` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fl_upper/leg_fl_lower` |
| 14 | `leg_fl_foot` | `leg_fl_lower` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fl_upper/leg_fl_lower/leg_fl_foot` |
| 15 | `leg_fr_upper` | `chest` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fr_upper` |
| 16 | `leg_fr_lower` | `leg_fr_upper` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fr_upper/leg_fr_lower` |
| 17 | `leg_fr_foot` | `leg_fr_lower` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/leg_fr_upper/leg_fr_lower/leg_fr_foot` |
| 18 | `leg_hl_upper` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/leg_hl_upper` |
| 19 | `leg_hl_lower` | `leg_hl_upper` | xoay | 0, 1 | `Armature/root/pelvis/leg_hl_upper/leg_hl_lower` |
| 20 | `leg_hl_foot` | `leg_hl_lower` | xoay | 0 | `Armature/root/pelvis/leg_hl_upper/leg_hl_lower/leg_hl_foot` |
| 21 | `leg_hr_upper` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/leg_hr_upper` |
| 22 | `leg_hr_lower` | `leg_hr_upper` | xoay | 0, 1 | `Armature/root/pelvis/leg_hr_upper/leg_hr_lower` |
| 23 | `leg_hr_foot` | `leg_hr_lower` | xoay | 0 | `Armature/root/pelvis/leg_hr_upper/leg_hr_lower/leg_hr_foot` |

#### `SRP` (serpentine) — 18 xương, hash hợp đồng `a5c92947678e`

| # | Xương | Cha | Kênh | Còn ở LOD | Đường dẫn trong Unity |
|---:|---|---|---|---|---|
| 0 | `root` | — | — | 0, 1, 2 | `Armature/root` |
| 1 | `spine_01` | `root` | xoay + vị trí | 0, 1, 2 | `Armature/root/spine_01` |
| 2 | `spine_02` | `spine_01` | xoay | 0, 1 | `Armature/root/spine_01/spine_02` |
| 3 | `spine_03` | `spine_02` | xoay | 0, 1 | `Armature/root/spine_01/spine_02/spine_03` |
| 4 | `spine_04` | `spine_03` | xoay | 0, 1, 2 | `Armature/root/spine_01/spine_02/spine_03/spine_04` |
| 5 | `spine_05` | `spine_04` | xoay | 0, 1 | `Armature/root/spine_01/spine_02/spine_03/spine_04/spine_05` |
| 6 | `spine_06` | `spine_05` | xoay | 0, 1 | `Armature/root/spine_01/spine_02/spine_03/spine_04/spine_05/spine_06` |
| 7 | `spine_07` | `spine_06` | xoay | 0, 1, 2 | `Armature/root/spine_01/spine_02/spine_03/spine_04/spine_05/spine_06/spine_07` |
| 8 | `spine_08` | `spine_07` | xoay | 0, 1 | `Armature/root/spine_01/spine_02/spine_03/spine_04/spine_05/spine_06/spine_07/spine_08` |
| 9 | `spine_09` | `spine_08` | xoay | 0, 1 | `Armature/root/spine_01/spine_02/spine_03/spine_04/spine_05/spine_06/spine_07/spine_08/spine_09` |
| 10 | `spine_10` | `spine_09` | xoay | 0, 1, 2 | `Armature/root/spine_01/spine_02/spine_03/spine_04/spine_05/spine_06/spine_07/spine_08/spine_09/spine_10` |
| 11 | `spine_11` | `spine_10` | xoay | 0 | `Armature/root/spine_01/spine_02/spine_03/spine_04/spine_05/spine_06/spine_07/spine_08/spine_09/spine_10/spine_11` |
| 12 | `spine_12` | `spine_11` | xoay | 0 | `Armature/root/spine_01/spine_02/spine_03/spine_04/spine_05/spine_06/spine_07/spine_08/spine_09/spine_10/spine_11/spine_12` |
| 13 | `spine_13` | `spine_12` | xoay | 0 | `Armature/root/spine_01/spine_02/spine_03/spine_04/spine_05/spine_06/spine_07/spine_08/spine_09/spine_10/spine_11/spine_12/spine_13` |
| 14 | `spine_14` | `spine_13` | xoay | 0 | `Armature/root/spine_01/spine_02/spine_03/spine_04/spine_05/spine_06/spine_07/spine_08/spine_09/spine_10/spine_11/spine_12/spine_13/spine_14` |
| 15 | `head` | `spine_01` | xoay | 0, 1, 2 | `Armature/root/spine_01/head` |
| 16 | `jaw` | `head` | xoay | 0 | `Armature/root/spine_01/head/jaw` |
| 17 | `crest` | `head` | xoay | 0 | `Armature/root/spine_01/head/crest` |

#### `FBP` (feathered_biped) — 25 xương, hash hợp đồng `205d306dd42c`

| # | Xương | Cha | Kênh | Còn ở LOD | Đường dẫn trong Unity |
|---:|---|---|---|---|---|
| 0 | `root` | — | — | 0, 1, 2 | `Armature/root` |
| 1 | `pelvis` | `root` | xoay + vị trí | 0, 1, 2 | `Armature/root/pelvis` |
| 2 | `spine_01` | `pelvis` | xoay | 0, 1 | `Armature/root/pelvis/spine_01` |
| 3 | `spine_02` | `spine_01` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02` |
| 4 | `chest` | `spine_02` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest` |
| 5 | `neck_01` | `chest` | xoay + vị trí | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01` |
| 6 | `neck_02` | `neck_01` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02` |
| 7 | `head` | `neck_02` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02/head` |
| 8 | `jaw` | `head` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02/head/jaw` |
| 9 | `tail_01` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/tail_01` |
| 10 | `tail_02` | `tail_01` | xoay | 0, 1 | `Armature/root/pelvis/tail_01/tail_02` |
| 11 | `tail_03` | `tail_02` | xoay | 0 | `Armature/root/pelvis/tail_01/tail_02/tail_03` |
| 12 | `leg_l_thigh` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/leg_l_thigh` |
| 13 | `leg_l_shin` | `leg_l_thigh` | xoay | 0, 1 | `Armature/root/pelvis/leg_l_thigh/leg_l_shin` |
| 14 | `leg_l_tarsus` | `leg_l_shin` | xoay | 0, 1 | `Armature/root/pelvis/leg_l_thigh/leg_l_shin/leg_l_tarsus` |
| 15 | `leg_l_toe` | `leg_l_tarsus` | xoay | 0 | `Armature/root/pelvis/leg_l_thigh/leg_l_shin/leg_l_tarsus/leg_l_toe` |
| 16 | `leg_r_thigh` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/leg_r_thigh` |
| 17 | `leg_r_shin` | `leg_r_thigh` | xoay | 0, 1 | `Armature/root/pelvis/leg_r_thigh/leg_r_shin` |
| 18 | `leg_r_tarsus` | `leg_r_shin` | xoay | 0, 1 | `Armature/root/pelvis/leg_r_thigh/leg_r_shin/leg_r_tarsus` |
| 19 | `leg_r_toe` | `leg_r_tarsus` | xoay | 0 | `Armature/root/pelvis/leg_r_thigh/leg_r_shin/leg_r_tarsus/leg_r_toe` |
| 20 | `wing_l_upper` | `chest` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/wing_l_upper` |
| 21 | `wing_l_lower` | `wing_l_upper` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/wing_l_upper/wing_l_lower` |
| 22 | `wing_r_upper` | `chest` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/wing_r_upper` |
| 23 | `wing_r_lower` | `wing_r_upper` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/wing_r_upper/wing_r_lower` |
| 24 | `crest` | `head` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02/head/crest` |

#### `AQD` (aquatic_quadruped) — 23 xương, hash hợp đồng `8b1232b378bf`

| # | Xương | Cha | Kênh | Còn ở LOD | Đường dẫn trong Unity |
|---:|---|---|---|---|---|
| 0 | `root` | — | — | 0, 1, 2 | `Armature/root` |
| 1 | `pelvis` | `root` | xoay + vị trí | 0, 1, 2 | `Armature/root/pelvis` |
| 2 | `spine_01` | `pelvis` | xoay | 0, 1 | `Armature/root/pelvis/spine_01` |
| 3 | `spine_02` | `spine_01` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02` |
| 4 | `chest` | `spine_02` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest` |
| 5 | `neck_01` | `chest` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01` |
| 6 | `neck_02` | `neck_01` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02` |
| 7 | `head` | `neck_02` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02/head` |
| 8 | `jaw` | `head` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/neck_01/neck_02/head/jaw` |
| 9 | `tail_01` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/tail_01` |
| 10 | `tail_02` | `tail_01` | xoay | 0, 1 | `Armature/root/pelvis/tail_01/tail_02` |
| 11 | `tail_03` | `tail_02` | xoay | 0, 1 | `Armature/root/pelvis/tail_01/tail_02/tail_03` |
| 12 | `tail_04` | `tail_03` | xoay | 0 | `Armature/root/pelvis/tail_01/tail_02/tail_03/tail_04` |
| 13 | `tail_fin` | `tail_04` | xoay | 0 | `Armature/root/pelvis/tail_01/tail_02/tail_03/tail_04/tail_fin` |
| 14 | `fin_fl_upper` | `chest` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/fin_fl_upper` |
| 15 | `fin_fl_lower` | `fin_fl_upper` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/fin_fl_upper/fin_fl_lower` |
| 16 | `fin_fr_upper` | `chest` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/fin_fr_upper` |
| 17 | `fin_fr_lower` | `fin_fr_upper` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/fin_fr_upper/fin_fr_lower` |
| 18 | `fin_hl_upper` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/fin_hl_upper` |
| 19 | `fin_hl_lower` | `fin_hl_upper` | xoay | 0 | `Armature/root/pelvis/fin_hl_upper/fin_hl_lower` |
| 20 | `fin_hr_upper` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/fin_hr_upper` |
| 21 | `fin_hr_lower` | `fin_hr_upper` | xoay | 0 | `Armature/root/pelvis/fin_hr_upper/fin_hr_lower` |
| 22 | `fin_dorsal` | `spine_02` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/fin_dorsal` |

#### `ARP` (arthropod) — 18 xương, hash hợp đồng `985f50f39946`

| # | Xương | Cha | Kênh | Còn ở LOD | Đường dẫn trong Unity |
|---:|---|---|---|---|---|
| 0 | `root` | — | — | 0, 1, 2 | `Armature/root` |
| 1 | `body` | `root` | xoay + vị trí | 0, 1, 2 | `Armature/root/body` |
| 2 | `abdomen` | `body` | xoay | 0, 1 | `Armature/root/body/abdomen` |
| 3 | `head` | `body` | xoay | 0, 1, 2 | `Armature/root/body/head` |
| 4 | `mandible_l` | `head` | xoay | 0 | `Armature/root/body/head/mandible_l` |
| 5 | `mandible_r` | `head` | xoay | 0 | `Armature/root/body/head/mandible_r` |
| 6 | `leg_1l_upper` | `body` | xoay | 0, 1 | `Armature/root/body/leg_1l_upper` |
| 7 | `leg_1l_lower` | `leg_1l_upper` | xoay | 0 | `Armature/root/body/leg_1l_upper/leg_1l_lower` |
| 8 | `leg_1r_upper` | `body` | xoay | 0, 1 | `Armature/root/body/leg_1r_upper` |
| 9 | `leg_1r_lower` | `leg_1r_upper` | xoay | 0 | `Armature/root/body/leg_1r_upper/leg_1r_lower` |
| 10 | `leg_2l_upper` | `body` | xoay | 0, 1 | `Armature/root/body/leg_2l_upper` |
| 11 | `leg_2l_lower` | `leg_2l_upper` | xoay | 0 | `Armature/root/body/leg_2l_upper/leg_2l_lower` |
| 12 | `leg_2r_upper` | `body` | xoay | 0, 1 | `Armature/root/body/leg_2r_upper` |
| 13 | `leg_2r_lower` | `leg_2r_upper` | xoay | 0 | `Armature/root/body/leg_2r_upper/leg_2r_lower` |
| 14 | `leg_3l_upper` | `body` | xoay | 0, 1 | `Armature/root/body/leg_3l_upper` |
| 15 | `leg_3l_lower` | `leg_3l_upper` | xoay | 0 | `Armature/root/body/leg_3l_upper/leg_3l_lower` |
| 16 | `leg_3r_upper` | `body` | xoay | 0, 1 | `Armature/root/body/leg_3r_upper` |
| 17 | `leg_3r_lower` | `leg_3r_upper` | xoay | 0 | `Armature/root/body/leg_3r_upper/leg_3r_lower` |

#### `GLM` (golem_biped) — 17 xương, hash hợp đồng `d1b8382ee302`

| # | Xương | Cha | Kênh | Còn ở LOD | Đường dẫn trong Unity |
|---:|---|---|---|---|---|
| 0 | `root` | — | — | 0, 1, 2 | `Armature/root` |
| 1 | `pelvis` | `root` | xoay + vị trí | 0, 1, 2 | `Armature/root/pelvis` |
| 2 | `spine` | `pelvis` | xoay | 0, 1 | `Armature/root/pelvis/spine` |
| 3 | `chest` | `spine` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine/chest` |
| 4 | `head` | `chest` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine/chest/head` |
| 5 | `arm_l_upper` | `chest` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine/chest/arm_l_upper` |
| 6 | `arm_l_lower` | `arm_l_upper` | xoay | 0, 1 | `Armature/root/pelvis/spine/chest/arm_l_upper/arm_l_lower` |
| 7 | `arm_l_hand` | `arm_l_lower` | xoay | 0 | `Armature/root/pelvis/spine/chest/arm_l_upper/arm_l_lower/arm_l_hand` |
| 8 | `arm_r_upper` | `chest` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine/chest/arm_r_upper` |
| 9 | `arm_r_lower` | `arm_r_upper` | xoay | 0, 1 | `Armature/root/pelvis/spine/chest/arm_r_upper/arm_r_lower` |
| 10 | `arm_r_hand` | `arm_r_lower` | xoay | 0 | `Armature/root/pelvis/spine/chest/arm_r_upper/arm_r_lower/arm_r_hand` |
| 11 | `leg_l_thigh` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/leg_l_thigh` |
| 12 | `leg_l_shin` | `leg_l_thigh` | xoay | 0, 1 | `Armature/root/pelvis/leg_l_thigh/leg_l_shin` |
| 13 | `leg_l_foot` | `leg_l_shin` | xoay | 0 | `Armature/root/pelvis/leg_l_thigh/leg_l_shin/leg_l_foot` |
| 14 | `leg_r_thigh` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/leg_r_thigh` |
| 15 | `leg_r_shin` | `leg_r_thigh` | xoay | 0, 1 | `Armature/root/pelvis/leg_r_thigh/leg_r_shin` |
| 16 | `leg_r_foot` | `leg_r_shin` | xoay | 0 | `Armature/root/pelvis/leg_r_thigh/leg_r_shin/leg_r_foot` |

#### `SPR` (spirit_float) — 6 xương, hash hợp đồng `0286d6821d91`

| # | Xương | Cha | Kênh | Còn ở LOD | Đường dẫn trong Unity |
|---:|---|---|---|---|---|
| 0 | `root` | — | — | 0, 1, 2 | `Armature/root` |
| 1 | `body` | `root` | xoay + vị trí | 0, 1, 2 | `Armature/root/body` |
| 2 | `head` | `body` | xoay | 0, 1 | `Armature/root/body/head` |
| 3 | `trail_01` | `body` | xoay | 0, 1 | `Armature/root/body/trail_01` |
| 4 | `trail_02` | `trail_01` | xoay | 0 | `Armature/root/body/trail_01/trail_02` |
| 5 | `trail_03` | `trail_02` | xoay | 0 | `Armature/root/body/trail_01/trail_02/trail_03` |

#### `HUM` (humanoid) — 22 xương, hash hợp đồng `ac4928a205b2`

| # | Xương | Cha | Kênh | Còn ở LOD | Đường dẫn trong Unity |
|---:|---|---|---|---|---|
| 0 | `root` | — | — | 0, 1, 2 | `Armature/root` |
| 1 | `pelvis` | `root` | xoay + vị trí | 0, 1, 2 | `Armature/root/pelvis` |
| 2 | `spine_01` | `pelvis` | xoay | 0, 1 | `Armature/root/pelvis/spine_01` |
| 3 | `spine_02` | `spine_01` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02` |
| 4 | `chest` | `spine_02` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest` |
| 5 | `neck` | `chest` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/neck` |
| 6 | `head` | `neck` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/neck/head` |
| 7 | `shoulder_l` | `chest` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/shoulder_l` |
| 8 | `upper_arm_l` | `shoulder_l` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/shoulder_l/upper_arm_l` |
| 9 | `lower_arm_l` | `upper_arm_l` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/shoulder_l/upper_arm_l/lower_arm_l` |
| 10 | `hand_l` | `lower_arm_l` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/shoulder_l/upper_arm_l/lower_arm_l/hand_l` |
| 11 | `shoulder_r` | `chest` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/shoulder_r` |
| 12 | `upper_arm_r` | `shoulder_r` | xoay | 0, 1, 2 | `Armature/root/pelvis/spine_01/spine_02/chest/shoulder_r/upper_arm_r` |
| 13 | `lower_arm_r` | `upper_arm_r` | xoay | 0, 1 | `Armature/root/pelvis/spine_01/spine_02/chest/shoulder_r/upper_arm_r/lower_arm_r` |
| 14 | `hand_r` | `lower_arm_r` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/shoulder_r/upper_arm_r/lower_arm_r/hand_r` |
| 15 | `thigh_l` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/thigh_l` |
| 16 | `shin_l` | `thigh_l` | xoay | 0, 1 | `Armature/root/pelvis/thigh_l/shin_l` |
| 17 | `foot_l` | `shin_l` | xoay | 0 | `Armature/root/pelvis/thigh_l/shin_l/foot_l` |
| 18 | `thigh_r` | `pelvis` | xoay | 0, 1, 2 | `Armature/root/pelvis/thigh_r` |
| 19 | `shin_r` | `thigh_r` | xoay | 0, 1 | `Armature/root/pelvis/thigh_r/shin_r` |
| 20 | `foot_r` | `shin_r` | xoay | 0 | `Armature/root/pelvis/thigh_r/shin_r/foot_r` |
| 21 | `prop_r` | `hand_r` | xoay | 0 | `Armature/root/pelvis/spine_01/spine_02/chest/shoulder_r/upper_arm_r/lower_arm_r/hand_r/prop_r` |

## 3. Tỷ lệ loài: khác dáng mà không sửa clip
### 3.1 Nhóm tỷ lệ
Mỗi loài có một **hồ sơ tỷ lệ**: hệ số nhân chiều dài xương theo nhóm. Chỉ đổi vị trí cục bộ (chiều dài) của xương con đầu tiên sau nhóm, không đổi hướng (R4).

| Nhóm | Xương bị kéo dài/rút ngắn | Giới hạn | Ghi chú |
|---|---|---|---|
| `neck` | `neck_01`, `neck_02`, `head` (vị trí so với cha) | 0,80–1,30 | |
| `tail` | `tail_*`, `tail_fin`; SRP: `spine_08..14` | 0,80–1,40 | |
| `leg` | Mọi xương `leg_*`, `fin_*` | 0,85–1,15 | Kéo theo bù độ cao (§3.3) |
| `spine` | `spine_01`, `spine_02`, `chest`; SRP: `spine_02..07` | 0,90–1,15 | |
| `wing` | `wing_*` | 0,85–1,25 | Chỉ QWG, FBP |

Ngoài giới hạn thì không dùng chung clip được (chân xuyên đất, cổ quặt): phải làm biến thể clip hoặc loài đó sai họ.

Mặc định mọi loài 1,00. Ví dụ chốt ban đầu (chỉnh khi duyệt concept):

| Loài | Họ | neck | tail | leg | spine | wing | Ý đồ |
|---|---|---:|---:|---:|---:|---:|---|
| DRG_001 Rồng Mộc | QWL | 1,00 | 1,00 | 1,00 | 1,00 | — | Loài tham chiếu của rig |
| DRG_005 Rồng Cổ Thụ | QWL | 1,15 | 0,90 | 1,10 | 1,05 | — | Cao, cổ dài như cây |
| DRG_007 Rồng Mây | QWG | 1,10 | 1,20 | 0,95 | 1,00 | 1,20 | Thanh, sải cánh rộng |
| DRG_012 Rồng Quặng | HQD | 0,85 | 0,85 | 0,90 | 1,05 | — | Lùn, chắc |
| DRG_018 Rồng Tinh Vân | SRP | 1,00 | 1,30 | — | 1,10 | — | Thân dài |
| DRG_024 Rồng Nắng | FBP | 1,20 | 1,10 | 1,05 | 1,00 | 1,10 | Cổ cao kiểu hạc |
| DRG_029 Rồng Hàn Hải | AQD | 0,90 | 1,25 | 0,90 | 1,05 | — | Đuôi chèo lớn |

### 3.2 Vì sao clip không phải sửa
Clip chỉ chứa góc xoay. Một cổ dài hơn 15 % gật 20° vẫn là gật 20°, chỉ đầu đi xa hơn một chút. Vì vậy cùng `QWL@attack` chạy được cho Rồng Mộc và Rồng Cổ Thụ.

### 3.3 Bộ bù cho kênh vị trí
Ba kênh vị trí (`pelvis`, `neck_01` của FBP, `spine_01` của SRP) được ghi **giá trị tuyệt đối của rig tham chiếu**. Loài chân dài hơn mà nhận độ cao `pelvis` của loài tham chiếu sẽ bị lún. Component `PositionChannelCompensator` sửa lại sau khi Animator ghi, trong `LateUpdate`:

```
vị_trí_đúng = bind_của_loài + (giá_trị_clip − bind_tham_chiếu) × hệ_số_nhóm × scale_tuổi
```

| Rig | Xương | Hệ số nhóm dùng |
|---|---|---|
| QWL, QWG, HQD, AQD, GLM, HUM | `pelvis` | `leg` |
| FBP | `pelvis` | `leg`; `neck_01` dùng `neck` |
| SRP | `spine_01` | `spine` |
| ARP, SPR | `body` | 1,00 (quái không có hồ sơ tỷ lệ) |

```csharp
// Gắn trên prefab rồng. Chạy sau Animator (thứ tự thực thi +100).
[DefaultExecutionOrder(100)]
public sealed class PositionChannelCompensator : MonoBehaviour
{
    [System.Serializable] public struct Channel {
        public Transform bone;          // pelvis / neck_01 / spine_01
        public Vector3 referenceBind;   // bind của loài tham chiếu (từ animation_specs)
        public Vector3 speciesBind;     // bind của loài này (đọc từ prefab khi build)
        public float groupFactor;       // hệ số nhóm của loài
    }
    public Channel[] channels;
    public float stageLegScale = 1f;    // 0,90 / 0,95 / 1,00 theo tuổi (AN01 §4)

    void LateUpdate() {
        for (int i = 0; i < channels.Length; i++) {
            ref var c = ref channels[i];
            var animated = c.bone.localPosition;               // Animator vừa ghi giá trị tham chiếu
            c.bone.localPosition = c.speciesBind + (animated - c.referenceBind) * (c.groupFactor * stageLegScale);
        }
    }
}
```
Chi phí: tối đa 2 xương mỗi rồng, không cấp phát bộ nhớ. Rồng bị `CullCompletely` thì không chạy (component tự tắt theo `OnBecameInvisible`).

## 4. Mô-đun hình khối
### 4.1 Khe mô-đun theo rig
Mỗi rig có tối đa 6 khe. Mô-đun là mesh rời dựng sẵn, **gắn vào xương có sẵn**.

| Rig | Khe | Xương gắn | Kiểu skin |
|---|---|---|---|
| `QWL` | `horn` | `head` | cứng (100 % vào 1 xương) |
| `QWL` | `crest` | `head` | cứng (100 % vào 1 xương) |
| `QWL` | `back_spikes` | `spine_02` | mềm (chép trọng số từ thân) |
| `QWL` | `tail_tip` | `tail_04` | cứng (100 % vào 1 xương) |
| `QWL` | `armor` | `chest` | mềm (chép trọng số từ thân) |
| `QWL` | `whiskers` | `jaw` | cứng (100 % vào 1 xương) |
| `QWG` | `horn` | `head` | cứng (100 % vào 1 xương) |
| `QWG` | `crest` | `head` | cứng (100 % vào 1 xương) |
| `QWG` | `back_spikes` | `spine_02` | mềm (chép trọng số từ thân) |
| `QWG` | `tail_tip` | `tail_04` | cứng (100 % vào 1 xương) |
| `QWG` | `armor` | `chest` | mềm (chép trọng số từ thân) |
| `QWG` | `wing_edge` | `wing_l_hand|wing_r_hand` | mềm (chép trọng số từ thân) |
| `HQD` | `horn` | `head` | cứng (100 % vào 1 xương) |
| `HQD` | `crest` | `head` | cứng (100 % vào 1 xương) |
| `HQD` | `back_spikes` | `spine_02` | mềm (chép trọng số từ thân) |
| `HQD` | `tail_tip` | `tail_03` | cứng (100 % vào 1 xương) |
| `HQD` | `armor` | `chest` | mềm (chép trọng số từ thân) |
| `HQD` | `whiskers` | `jaw` | cứng (100 % vào 1 xương) |
| `SRP` | `horn` | `head` | cứng (100 % vào 1 xương) |
| `SRP` | `crest` | `crest` | cứng (100 % vào 1 xương) |
| `SRP` | `back_spikes` | `spine_03..spine_12` | mềm (chép trọng số từ thân) |
| `SRP` | `tail_tip` | `spine_14` | cứng (100 % vào 1 xương) |
| `SRP` | `armor` | `spine_02` | mềm (chép trọng số từ thân) |
| `SRP` | `whiskers` | `jaw` | cứng (100 % vào 1 xương) |
| `FBP` | `horn` | `head` | cứng (100 % vào 1 xương) |
| `FBP` | `crest` | `crest` | cứng (100 % vào 1 xương) |
| `FBP` | `back_spikes` | `spine_02` | mềm (chép trọng số từ thân) |
| `FBP` | `tail_tip` | `tail_03` | cứng (100 % vào 1 xương) |
| `FBP` | `armor` | `chest` | mềm (chép trọng số từ thân) |
| `FBP` | `wing_edge` | `wing_l_lower|wing_r_lower` | mềm (chép trọng số từ thân) |
| `AQD` | `horn` | `head` | cứng (100 % vào 1 xương) |
| `AQD` | `crest` | `head` | cứng (100 % vào 1 xương) |
| `AQD` | `back_spikes` | `fin_dorsal` | cứng (100 % vào 1 xương) |
| `AQD` | `tail_tip` | `tail_fin` | mềm (chép trọng số từ thân) |
| `AQD` | `armor` | `chest` | mềm (chép trọng số từ thân) |
| `AQD` | `whiskers` | `jaw` | cứng (100 % vào 1 xương) |

- **Cứng:** mọi đỉnh của mô-đun có trọng số 1,0 vào đúng một xương gắn. Dùng cho sừng, mào, râu, chóp đuôi cứng.
- **Mềm:** mô-đun phủ qua khớp (gai dọc lưng, giáp, viền cánh). Trọng số chép từ thân bằng Blender Data Transfer (đỉnh gần nhất, nội suy mặt), sau đó chuẩn hóa và giới hạn số xương mỗi đỉnh (2 ở máy thấp, 4 ở trung/cao).

### 4.2 Mức mô-đun
Mỗi khe có 4 mức kích thước khớp với "mức 1–4" và "cấp 1–3" trong `evolution_visuals.json`. Tên file: `mod_<RIG>_<khe>_<biến thể>_l<mức>`, ví dụ `mod_QWL_back_spikes_leafridge_l2`.

| Mức | Kích thước so với mức 1 | Tam giác tối đa (LOD0) |
|---:|---:|---:|
| 1 | 1,00 | 120 |
| 2 | 1,20 | 160 |
| 3 | 1,40 | 200 |
| 4 | 1,60 | 240 |

Tổng LOD0 của một hình thái: thân ≤ 3.600 tam giác, thân + mô-đun ≤ 4.500 (ART_BIBLE §6). LOD1 ≤ 1.800, LOD2 ≤ 450: ở LOD2 chỉ giữ mô-đun `horn` và `crest`, đơn giản hóa.

### 4.3 Luật hình học của mô-đun
| # | Luật | Kiểm tra |
|---|---|---|
| M1 | Không thêm xương, không thêm vật liệu mới (dùng chung vật liệu thân qua UV vào atlas) | Script xuất |
| M2 | Nằm trong khối va chạm của loài (`hitbox_multiplier` = 1): không ra ngoài hình hộp bao của thân quá 10 % mỗi chiều | Script xuất |
| M3 | Không xuyên thân trong các tư thế khóa: P0, nằm ngủ, gục, chuẩn bị đòn, tụ lực kỹ năng (AN07) | Script dựng tư thế + đo khoảng xuyên ≤ 2 cm |
| M4 | Chuyển động phụ (lá rung, lông bay) làm bằng shader gió, mặt nạ trong kênh R của màu đỉnh; không xương | Shader |
| M5 | Socket có thể dời theo mô-đun: ví dụ mào cao thì `sk_head_top` cao lên; dời ghi trong công thức hình thái (`socket_offsets`) | Dữ liệu |

### 4.4 Chuyển mô tả tiến hóa thành mô-đun
`evolution_visuals.json` mô tả bằng chữ (3 thay đổi mỗi hình thái). Script dựng công thức đọc từ khóa đầu câu:

| Từ khóa trong `changes` | Lớp | Khe / tham số |
|---|---|---|
| "gờ nhọn", "gai" | 2 | `back_spikes`, mức theo "cấp n" |
| "sừng" | 2 | `horn`, mức tăng theo hình thái (E1 mức 1 … E4 mức 4) |
| "mào" | 2 | `crest`, mức theo "mức n" |
| "giáp" | 2 + 3 | `armor` + mặt nạ hoa văn giáp, độ phủ theo "phủ n %" |
| "vây", "viền cánh" | 2 | `wing_edge` (QWG, FBP) hoặc `back_spikes` (AQD) |
| "đuôi" | 2 | `tail_tip` |
| "râu" | 2 | `whiskers` |
| "lông", "vân", "đốm", "hoa văn", "viền", "họa tiết" | 3 | Mặt nạ hoa văn và độ phủ (§6) |

Câu không khớp từ khóa nào thì script dừng và báo tên hình thái: người duyệt bổ sung từ khóa hoặc sửa câu, không đoán.

## 5. Quy trình dựng trong Blender
Tất cả bằng script trong `tools/blender/` (AN05 §2). Thứ tự chạy:

| Bước | Script | Đầu vào | Đầu ra |
|---|---|---|---|
| 1 | `rigs/build_reference.py <RIG>` | Bảng §2.3 | `ref_<RIG>.blend`: armature tham chiếu, đúng tên/thứ tự/trục |
| 2 | `anim/<RIG>/*.py` | `ref_<RIG>.blend`, AN07/AN08 | `<RIG>@<clip>.fbx`: chỉ animation, xuất một lần cho cả họ |
| 3 | `species/build_skeleton.py <DRG>` | `ref_<RIG>.blend`, hồ sơ tỷ lệ | Armature của loài: chỉ đổi chiều dài xương theo nhóm (edit bone `length`), giữ `roll` và hướng |
| 4 | `species/build_body.py <DRG>` | Armature loài, mesh thân | Thân skin vào armature loài |
| 5 | `forms/build_form.py <FORM>` | Thân + công thức hình thái | Ghép mô-đun, chép trọng số, nối thành một mesh, tạo LOD |
| 6 | `forms/export_form.py <FORM>` | Kết quả bước 5 | `form_<FORM>.fbx`: armature + 3 mesh LOD, không animation |
| 7 | `validate/check_export.py <file>` | FBX | Đạt hoặc danh sách lỗi (§9.1) |

Mã giả bước 5 (bpy):
```python
def build_form(form):                           # form: công thức §5.1
    body = load_species_body(form.species_id)   # mesh thân đã skin, armature loài
    parts = [body]
    for m in form.modules:                       # {"slot": "back_spikes", "variant": "leafridge", "level": 2}
        mod = import_module(f"mod_{form.rig}_{m.slot}_{m.variant}_l{m.level}")
        snap_to_socket(mod, form.rig, m.slot)    # đặt pivot vào xương gắn ở bind pose
        if slot_skin(form.rig, m.slot) == "rigid":
            assign_single_bone(mod, slot_attach(form.rig, m.slot))       # trọng số 1.0
        else:
            transfer_weights(src=body, dst=mod, mapping="POLYINTERP_NEAREST")
        limit_and_normalize(mod, max_influences=4)
        parts.append(mod)
    mesh = join(parts)                           # 1 mesh, 1 Skinned Mesh Renderer (AN09 AN-D11)
    assert_bone_order(mesh, contract(form.rig))  # R3: thứ tự vertex group = thứ tự hợp đồng
    lods = make_lods(mesh, tris=[4500, 1800, 450],
                     collapse=lambda bone: nearest_kept_ancestor(bone, lod))  # §2.3
    set_custom_props(mesh, wings_rig=form.rig, wings_contract=contract_hash(form.rig))
    return lods
```
Lưu ý thứ tự xương (R3): Blender xuất xương theo thứ tự trong armature. Script bước 1 tạo xương đúng thứ tự cột "#", các bước sau không thêm/xóa xương nên thứ tự giữ nguyên.

### 5.1 Công thức hình thái (dữ liệu)
Mỗi hình thái gốc (`DRG_xxx`) và tiến hóa (`EVO_xxx`) có một công thức, sinh tự động từ `evolution_visuals.json` theo §4.4 rồi người duyệt chỉnh:
```json
{
  "form_id": "EVO_001",
  "species_id": "DRG_001",
  "rig": "QWL",
  "contract_hash": "ef6a24f03b12",
  "modules": [
    {"slot": "back_spikes", "variant": "leafridge", "level": 1},
    {"slot": "horn",        "variant": "leafhorn",  "level": 2},
    {"slot": "tail_tip",    "variant": "sprout",    "level": 1}
  ],
  "surface": {"palette_base": "#6B9E52", "palette_accent": "#ABC76E",
              "pattern": "leaf_vein_dorsal", "pattern_coverage": 0.12, "emission": 0.1},
  "socket_offsets": {"sk_head_top": [0, 0.04, 0]}
}
```
Công thức không có trường nào về xương ngoài `rig` và `contract_hash`: đó là chủ ý.

## 6. Bề mặt (shader)
Dùng shader và shared material chung. Trên đường render dùng MaterialPropertyBlock, đặt màu, chỉ số hoa văn và emission theo cá thể. MPB không tương thích SRP Batcher; với SRP, chọn đường truyền dữ liệu phù hợp sau khi đo CPU render thread, draw calls và SetPass trên máy đích. Không gọi renderer.material để nhuộm từng con, không sinh tổ hợp multi_compile theo nguyên tố × hoa văn. Dùng tham số số và atlas/mask để chọn kiểu hiển thị.

| Tham số shader | Nguồn | Ví dụ |
|---|---|---|
| `_BaseColor`, `_AccentColor` | Gen màu (`species_phenotypes.json` locus `base_color`, `secondary_color`) | `#6B9E52`, `#ABC76E` |
| `_PatternIndex` | Hoa văn (`pattern_a/b`) và tiến hóa | Chỉ số trong texture array mặt nạ hoa văn |
| `_PatternCoverage` | `coverage` của gen; tiến hóa ghi đè "phủ n %" | 0,12 → 0,35 |
| `_ScaleRoughness` | Locus `scale_a` | 0,65 |
| `_EyeColor` | Locus `eye_color` | |
| `_Emission` | `evolution_visuals.emission_strength` | 0,1 → 0,35 |
| `_WindMask` | Kênh R màu đỉnh | Lá, lông rung (M4) |

Mặt nạ hoa văn vẽ trên **UV chuẩn của thân loài**; vì mọi hình thái của loài dùng chung UV thân, một mặt nạ dùng được cho cả 7 hình thái của loài.

## 7. Lắp ráp và đổi hình thái lúc chạy (Unity)
### 7.1 Prefab
Mỗi loài một prefab `Dragon_<DRG>`:
```
Dragon_DRG_001
├─ Armature (từ form_DRG_001.fbx, xương đúng hợp đồng)
│  └─ root/pelvis/... + các socket sk_*
├─ Body_LOD0 / Body_LOD1 / Body_LOD2   (SkinnedMeshRenderer, cùng skeleton, palette riêng)
├─ LODGroup
├─ Animator                (controller AC_QWL hoặc AOC_DRG_001; Avatar Generic của rig; Culling = CullCompletely)
├─ PositionChannelCompensator (§3.3)
└─ DragonAppearance        (§7.2)
```
Hình thái tiến hóa **không có prefab riêng**: chỉ là asset mesh (`form_EVO_xxx` gồm 3 mesh LOD) + công thức.

### 7.2 Đổi hình thái
```csharp
public sealed class DragonAppearance : MonoBehaviour
{
    public SkinnedMeshRenderer[] lods;          // LOD0, LOD1, LOD2
    public Transform[] sockets;                 // sk_* theo thứ tự cố định
    public RigBindingCache bindingCache; // hợp đồng helper mô tả dưới đây
    MaterialPropertyBlock _mpb;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor"),
        AccentColor = Shader.PropertyToID("_AccentColor"), PatternIndex = Shader.PropertyToID("_PatternIndex"),
        PatternCoverage = Shader.PropertyToID("_PatternCoverage"), Emission = Shader.PropertyToID("_Emission");

    // form: dữ liệu công thức đã nạp; meshes: 3 mesh LOD của hình thái (Addressables)
    public void ApplyForm(FormRecipe form, Mesh[] meshes)
    {
        if (form.contractHash != RigContracts.Hash(form.rig))
            throw new System.InvalidOperationException($"Sai hợp đồng {form.formId}");
        // ResolveAll trả palette đã kiểm tra cho toàn bộ LOD trước khi đổi renderer.
        var bindings = bindingCache.ResolveAll(form, meshes, lods);
        for (int i = 0; i < lods.Length; i++) {
            lods[i].bones = bindings[i].Bones;
            lods[i].rootBone = bindings[i].Root;
            lods[i].sharedMesh = meshes[i];
        }
        ApplySurface(form.surface);
        ApplySocketOffsets(form.socketOffsets);
        // KHÔNG gọi Animator.Rebind(), KHÔNG đổi controller: clip đang chạy tiếp tục.
    }

    public void ApplySurface(SurfaceRecipe s)
    {
        _mpb ??= new MaterialPropertyBlock();
        foreach (var r in lods) {
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColor, s.baseColor);
            _mpb.SetColor(AccentColor, s.accentColor);
            _mpb.SetFloat(PatternIndex, s.patternIndex);
            _mpb.SetFloat(PatternCoverage, s.patternCoverage);
            _mpb.SetFloat(Emission, s.emission);
            r.SetPropertyBlock(_mpb);
        }
    }
    // ApplySocketOffsets: đặt localPosition của từng sk_* = mặc định của loài + offset công thức.
}
```
Mỗi mesh/LOD giữ thứ tự bindpose riêng sau import. ResolveAll dùng bảng đường dẫn §9.2 và chỉ tái sử dụng palette khi mesh và skeleton instance khớp.

### 7.3 Đồng bộ với chuỗi tiến hóa (AN03 §3.2)
| Thời điểm | Code |
|---|---|
| Nhận receipt tiến hóa thành công | Bắt đầu tải bất đồng bộ 3 mesh của hình thái mới (Addressables); chưa đổi |
| Kén co lại, chuẩn bị chớp trắng (mốc 0,5 s) | Nếu mesh đã tải: `ApplyForm` đúng khung trắng. Nếu chưa: giữ kén lặp tối đa 2 s rồi đổi ngay khi xong |
| Sau chớp | Rồng phát `happy`; Animator không bị gián đoạn |
| Giải phóng | Mesh hình thái cũ trả về Addressables nếu không rồng nào khác dùng |

### 7.4 Lớn lên
Tween scale đồng đều toàn thân ở root và trọng số BlendShape của từng LOD trong 0,6 s. Các trường head_scale/leg_scale là tỷ lệ hình học đích để dựng shape. Giữ localScale của xương đầu và chân giữa chuỗi ở (1,1,1); head có thể có jaw hoặc socket con. Đo bước chân và hiệu chỉnh pelvis theo mesh đã biến dạng.

### 7.5 Bộ nhớ
Chỉ hình thái đang có trên đảo được nạp. 40 rồng thường dùng ≤ 25 hình thái khác nhau; mỗi hình thái 3 mesh ≈ 6.750 tam giác ≈ 0,3–0,4 MB, tổng ≤ 10 MB, trong ngân sách mesh 80 MB của D21.

## 8. Tham số dáng của loài không cần clip riêng
| Tham số | Áp ở đâu | Ví dụ |
|---|---|---|
| `walk_speed_scale` | Tốc độ phát `walk` = vận tốc / (bước chuẩn × `leg` × `stage_scale`) | Chân dài 1,10 thì bước dài hơn, nhịp chậm hơn với cùng vận tốc |
| `idle_rate` | `Animator.speed` riêng cho trạng thái `idle` (tham số `IdleRate` nhân vào speed của state) | Loài lanh lợi 1,10 |
| `look_limit_deg` | Lớp nhìn (AN03 §4) | Cổ dài cho phép 50° thay vì 40° |
| Biến thể clip | `AnimatorOverrideController` `AOC_<DRG>` thay đúng clip cần khác | Ví dụ: nếu Rồng Nấm (DRG_004) cần đi lắc lư thì dùng `QWL@walk_v2` |

## 9. Kiểm tra tự động
### 9.1 Khi xuất từ Blender (`check_export.py`)
| Mã lỗi | Điều kiện | Thông báo |
|---|---|---|
| E-RIG-01 | Thiếu, thừa hoặc sai tên xương | `E-RIG-01 <file>: xương <tên> không có trong hợp đồng <RIG>` |
| E-RIG-02 | Sai cha | `E-RIG-02 <file>: <xương> có cha <x>, hợp đồng là <y>` |
| E-RIG-03 | Sai thứ tự hoặc sai hash | `E-RIG-03 <file>: hash <a> ≠ <b>` |
| E-RIG-04 | Hướng nghỉ khác tham chiếu > 0,5° | `E-RIG-04 <file>: <xương> lệch hướng nghỉ <n>°` |
| E-RIG-05 | Chiều dài nhóm ngoài giới hạn §3.1 | `E-RIG-05 <file>: nhóm <g> = <k> ngoài [<min>, <max>]` |
| E-MOD-01 | Đỉnh có trọng số vào xương ngoài danh sách LOD (§2.3) | `E-MOD-01 <file> LOD<n>: <số> đỉnh dùng <xương>` |
| E-MOD-02 | Quá số xương mỗi đỉnh | |
| E-MOD-03 | Quá tam giác theo LOD | |
| E-MOD-04 | Mô-đun ra ngoài hình hộp bao > 10 % hoặc xuyên > 2 cm ở tư thế khóa | |
| E-ANI-01 | Clip có curve vị trí ở xương không được phép, hoặc có curve scale | `E-ANI-01 <clip>: kênh <kênh> ở <xương> bị cấm` |
| E-ANI-02 | Đường dẫn curve không có trong hợp đồng | |

### 9.2 Khi nhập vào Unity (`AssetPostprocessor` `WingsToLightRigImporter`)
- Đọc `wings_rig`, `wings_contract` từ thuộc tính người dùng của FBX (`OnPostprocessGameObjectWithUserProperties`); sai hash thì `LogError` và không tạo asset.
- Với mỗi FBX/LOD, lưu đường dẫn rig tương đối theo thứ tự bones thực tế sau import, cùng rootBone, bindposes và phiên bản rig. Mỗi chỉ số weight phải trỏ vào palette hợp lệ và số bindposes phải bằng độ dài palette của mesh đó. ResolveAll ánh xạ từng đường dẫn vào Transform của đúng instance lúc khởi tạo/pool. Cache theo instance, mesh/LOD và phiên bản rig; hủy khi skeleton đổi. Kiểm tra ma trận bind trong cùng hệ tọa độ ở tư thế nghỉ với sai số nhập đã duyệt. Sai đường dẫn, trùng đường dẫn hoặc khác bind pose thì giữ toàn bộ form cũ và báo asset cần rebind/re-export theo đúng tỷ lệ loài. Remap chỉ số không sửa được bind pose sai.
- Với clip: `AnimationUtility.GetCurveBindings` chỉ được chứa đường dẫn có trong hợp đồng, kênh `m_LocalRotation` cho mọi xương, `m_LocalPosition` chỉ cho xương được phép, không `m_LocalScale`.
- Áp preset AN05 §3 (Generic, nén Optimal, ngưỡng theo AN09 AN-D07).

### 9.3 Trong CI dữ liệu
`validate-animation.mjs` kiểm: số xương từng LOD khớp `bones_by_lod`, cha có trước con, hash khớp danh sách xương, xương kênh vị trí có trong rig, xương gắn của khe mô-đun có trong rig.

## 10. Checklist làm việc
### 10.1 Thêm một loài mới vào họ có sẵn
1. Chọn rig theo họ; ghi hồ sơ tỷ lệ trong giới hạn §3.1.
2. Chạy `build_skeleton.py <DRG>`; mở GIF thử 3 clip `walk`, `attack`, `sleep` trên armature loài (script `preview_clips.py`).
3. Dựng mesh thân, skin, chạy `build_form.py <DRG>` với công thức hình thái gốc.
4. `export_form.py` → `check_export.py` phải đạt.
5. Unity: tạo prefab `Dragon_<DRG>` từ mẫu của rig (menu `WingsToLight/Create Dragon Prefab`), gán controller `AC_<RIG>`.
6. Thêm dòng loài vào dữ liệu; chạy `node GameData/check-all.mjs`.
**Không** tạo clip mới, không sửa controller.

### 10.2 Thêm một hình thái tiến hóa
1. Viết `changes` trong `evolution_visuals.json` dùng từ khóa §4.4.
2. Chạy `forms/make_recipe.py <EVO>` để sinh công thức; chỉnh `variant`, `socket_offsets` nếu cần.
3. Nếu thiếu mô-đun: làm theo §10.3.
4. `build_form.py` → `export_form.py` → `check_export.py`.
5. Unity: đánh dấu 3 mesh vào nhóm Addressables `forms`; không tạo prefab.

### 10.3 Thêm một mô-đun
1. Dựng ở bind pose của **loài tham chiếu** của rig, pivot tại xương gắn.
2. Làm đủ 4 mức (§4.2), đặt tên theo mẫu.
3. Chạy `check_module.py` (M1–M3 với cả 5 loài của họ ở tỷ lệ của chúng).

### 10.4 Thêm một clip mới cho rig
1. Viết script `anim/<RIG>/<clip>.py` theo AN07 §0.
2. Xuất từ `ref_<RIG>.blend`; `check_export.py` kiểm E-ANI-01/02.
3. Thêm state vào `AC_<RIG>`; mọi loài và hình thái của họ có clip ngay.

### 10.5 Khi buộc phải đổi hợp đồng (hiếm)
1. Nâng `rig_contract.version`, cập nhật bảng xương và hash.
2. Chạy lại toàn bộ bước 1–7 §5 cho rig đó (tất cả là script nên chạy lại được).
3. Đổi phiên bản Addressables; bản cũ không được trộn với bản mới.

## 11. Ví dụ đầy đủ: Rồng Mộc tiến hóa thành Rồng Gai (EVO_001)
| Bước | Dữ liệu | Kết quả |
|---|---|---|
| Dữ liệu | `evolution_visuals` EVO_001: "gờ nhọn cấp 1 trên vảy dạng lá", "tăng nét góc cạnh của sừng lá non", "vân dọc đuôi chồi"; palette `#6B9E52`/`#ABC76E`; emission 0,1 | |
| Công thức | `back_spikes` l1, `horn` l2, `tail_tip` l1; hoa văn `leaf_vein_dorsal` phủ 0,12 | Như ví dụ §5.1 |
| Blender | Thân DRG_001 + 3 mô-đun; gai lưng skin mềm theo `spine_02`/`chest`, sừng cứng vào `head`, chóp đuôi cứng vào `tail_04` | `form_EVO_001.fbx`, hash `ef6a24f03b12`, 25 xương; tam giác phải ≤ 4.500 / 1.800 / 450 theo LOD |
| Unity, lúc chạy | Receipt tiến hóa → tải mesh → `ApplyForm` ở khung chớp trắng | Rồng Gai đang phát `QWL@sleep` trong kén vẫn phát tiếp, sau đó `QWL@happy`; mọi clip `QWL@*` dùng nguyên |

## 12. Những việc làm hỏng tái sử dụng (cấm)
- Xoay lại bind pose cho "đẹp hơn" ở một loài (vi phạm R4): mọi clip của loài đó lệch.
- Thêm xương cho đuôi dài hơn: dùng nhóm tỷ lệ `tail` thay vì thêm xương.
- Animate scale để làm "phồng" khi tụ lực: dùng xoay/vị trí `pelvis` hoặc shader.
- Gắn mô-đun bằng `Transform.SetParent` vào xương lúc chạy: tạo thêm renderer, phá AN09 AN-D11; mô-đun phải được ghép vào mesh lúc build.
- Gọi `Animator.Rebind()` khi đổi hình thái: làm giật tư thế và đặt lại state.
- Đổi tên xương trong Unity sau khi nhập.
