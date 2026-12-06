# AN06 — Thủ lĩnh, thợ xây và tương tác giữa các nhân vật

**Trạng thái:** đề xuất. Nguồn: D01 §1–2 (thủ lĩnh chỉ là hình ảnh, tự đi dạo và giao lưu với rồng, không nhu cầu, không là mục tiêu, không chắn đường, cưỡi rồng là mỹ phẩm), D01.18–20, D04 (tối đa 5 thợ, rồng hỗ trợ), `builder_rules.json`, D06 §3–5 (quan hệ xã hội chỉ đổi hành vi), D07 (lai tạo, trứng), LORE (NPC), UX06 (bắt đầu xây ≤ 500 ms).

## 1. Rig người `HUM`
Một rig dùng chung cho thủ lĩnh (2 mẫu nam/nữ), thợ xây và NPC cốt truyện; chỉ khác mesh, màu, prop.

| | LOD0 | LOD1 | LOD2 |
|---|---:|---:|---:|
| Xương | 22 | 12 | 6 |

**Cây xương (22):** `root` → `pelvis` → `spine_01` → `chest` → `neck` → `head`; mỗi tay `shoulder/upper_arm/lower_arm/hand` (8); mỗi chân `thigh/shin/foot` (6); `prop_r` (xương cầm đồ ở tay phải). Hai chân, tỷ lệ chibi nhẹ như rồng (ART_BIBLE §1): đầu bằng khoảng 1/4 chiều cao.

**Socket:** `sk_ground`, `sk_head_top` (tên, biểu tượng), `sk_prop` (búa, rổ, sổ ghi chép).

## 2. Thủ lĩnh
Thủ lĩnh không ăn, ngủ, không có năng lượng hay HP, không vào trận (D01.16, D01.31). Animation chỉ để đảo có hơi người.

| Clip | Lặp | Dài (s) | Marker | Khi nào |
|---|---|---:|---|---|
| `idle` | Có | 3,0 | — | Đứng nhìn quanh |
| `walk` | Có | 1,0 | `ev_foot_l`, `ev_foot_r` | Đi dạo giữa các công trình và rồng |
| `wave` | Không | 1,5 | — | Màn tạo thủ lĩnh (`leader_create`), chào khi người chơi mở game |
| `pet_low` / `pet_mid` / `pet_high` | Không | 2,0 | `ev_touch` 0,8 | Giao lưu với rồng, chọn biến thể theo độ cao đầu rồng (§4.1) |
| `point` | Không | 1,2 | — | Đứng gần công trình vừa bắt đầu xây, chỉ tay (chỉ hình ảnh) |
| `cheer` | Không | 1,5 | — | Rồng nở, tiến hóa thành công, công trình xong ở gần |
| `ride` | Có | 2,0 | — | Ngồi trên rồng khi mang mỹ phẩm cưỡi (§2.2) |

### 2.1 Hành vi tự chủ
- Đi dạo theo các điểm thú vị (nhà chính, công trình đang xây, rồng đang rảnh), dừng 4–10 s mỗi điểm.
- Không va chạm: rồng và thợ đi xuyên qua mà không né (D01: không chắn đường).
- Chỉ animate khi trong khung nhìn; ngoài khung nhìn chỉ cập nhật vị trí 1 lần/giây.
- Chạm vào thủ lĩnh mở `leader_profile` (UX03 §10); thủ lĩnh quay mặt về camera và `wave`.

### 2.2 Cưỡi rồng (mỹ phẩm)
- Chỉ hiện khi **mang** trang bị cưỡi và rồng hợp lệ về hình thái, kích thước, tuổi (D01 §2). Cưỡi không thêm đơn vị chiến đấu.
- Rig rồng cưỡi được có thêm socket `sk_saddle` ở `chest`/`spine_02`: Dực long, Thạch long, Xà long, Hải long trưởng thành. Lâm long (1,8 m) và Vũ long (2,1 m) không cưỡi được ở bản đầu.
- Thủ lĩnh gắn cứng vào `sk_saddle`, phát `ride`; clip rồng giữ nguyên. Trong phát lại trận, thủ lĩnh chỉ là hình ảnh trên lưng, không che telegraph, không có thanh HP; máy thấp ẩn thủ lĩnh khi có trên 6 hiệu ứng cùng lúc (D01 §2 "giảm hiệu ứng trên thiết bị yếu").

## 3. Thợ xây
Mỗi thợ đang làm việc có một mô hình trên đảo (tối đa 5, `builder_rules.json`). Thợ rảnh đứng ở nhà thợ.

| Clip | Lặp | Dài (s) | Marker | Khi nào |
|---|---|---:|---|---|
| `idle` | Có | 3,0 | — | Rảnh ở nhà thợ |
| `walk` | Có | 0,8 | `ev_foot_l`, `ev_foot_r` | Đi tới hoặc về công trình |
| `hammer` | Có | 1,0 | `ev_hammer` 0,4 | Làm việc tại công trình; cue gõ chỉ cho thợ gần camera |
| `carry` | Có | 1,0 | `ev_foot_l`, `ev_foot_r` | Đi kèm prop gỗ/đá khi bắt đầu dự án |
| `cheer` | Không | 1,5 | — | Công trình xong (`build_finish`) |
| `rest` | Có | 3,0 | — | Dự án tạm dừng, ngồi nghỉ cạnh giàn giáo một lúc rồi về |

**Quy tắc**
- Bắt đầu xây (UX06 ≤ 500 ms): giàn giáo hiện 300 ms; thợ xuất hiện ở cửa nhà thợ và `carry` tới công trình. Nếu đường đi dài hơn 3 s, thợ mờ dần ở giữa đường rồi hiện ở công trình (tránh người chơi chờ).
- Nhiều thợ trên một dự án đứng ở các ô quanh footprint (tối đa 4 vị trí mỗi cạnh), lệch pha `hammer` 0,25 s để không gõ cùng lúc.
- Rồng hỗ trợ đứng cạnh thợ, phát `work` (AN02); khi rồng hết năng lượng thì rồng rời đi, thợ vẫn `hammer` (D04 §2).
- Rút hết thợ: thợ `rest` 2 s rồi về; giàn giáo giữ nguyên (tiến độ giữ nguyên).
- Thợ bị cắt khỏi khung nhìn: dừng animation, chỉ giữ vị trí.

## 4. Tương tác giữa các nhân vật
### 4.1 Thủ lĩnh và rồng (D01.18–20)
> Keyframe phía rồng (`pet_receive`, `nuzzle_leader`, `mount_crouch`): [AN12 §7](AN12-Life-Social-Clips.md#7-thủ-lĩnh-và-rồng).

Thuần hình ảnh: không nút, không bond, không EXP, không tâm trạng (D01.19).

| Bước | Thủ lĩnh | Rồng |
|---|---|---|
| Chọn cặp | Rồng đang ở trạng thái `Autonomous` hoặc `Idle` (AN03 §1.2), trong khung nhìn | |
| Tiếp cận | `walk` tới điểm cách đầu rồng 0,6 m × `stage_scale` | Quay đầu nhìn thủ lĩnh (lớp nhìn) |
| Giao lưu | `pet_low` (đầu rồng < 0,8 m), `pet_mid` (0,8–1,6 m), `pet_high` (> 1,6 m) | `happy` bắt đầu cùng lúc; `ev_touch` khớp lúc đầu rồng hạ xuống |
| Kết thúc | `idle` rồi đi tiếp | Trở về hành vi trước |

Tần suất: tối đa 1 lần mỗi 60 s, chỉ khi camera ở mức zoom gần hoặc vừa. Nếu rồng nhận nhiệm vụ từ máy chủ giữa chừng, rồng rời đi ngay, thủ lĩnh `idle`.

### 4.2 Rồng với rồng (D06 §3)
> Clip riêng và khoảng cách: [AN12 §3](AN12-Life-Social-Clips.md#3-rồng-với-rồng); tham số theo tính cách: [AN12 §4](AN12-Life-Social-Clips.md#4-tính-cách).

Chỉ đổi hành vi, không ảnh hưởng chỉ số. Cả hai rồng phải đang rảnh.

| Tương tác | Điều kiện | Chuyển động | Dài |
|---|---|---|---:|
| Chào | Hai rồng đi ngang nhau | Quay mặt, `happy` cả hai | 1,5 s |
| Đi cùng | Bạn bè, gia đình, hoặc con đi theo bố/mẹ | Con đi sau lệch 1,5 m, cùng `walk`, đi chậm theo con nhỏ hơn | Tối đa 20 s |
| Chơi đuổi | Tính cách hiếu động, cùng giai đoạn tuổi | Một con chạy trước (`walk` 1,25×), con kia đuổi; kết thúc bằng `happy` cả hai | 6–10 s |
| Nằm cạnh | Ban đêm, bạn đời hoặc gia đình | Hai `sleep` cách nhau theo bán kính rig | Theo giấc ngủ |
| Cụng mũi | Chênh độ cao đầu ≤ 30% | Hai đầu lại gần, `happy` | 1,5 s |

Rồng chênh kích thước lớn (sơ sinh với Thạch long trưởng thành) không cụng mũi mà chỉ chào. Đi cùng tạo hiệu ứng hai rồng có quan hệ, nhưng quan hệ do máy chủ lưu (D06.31); Unity không tự tạo quan hệ.

### 4.3 Lai tạo (D07)
> Dòng thời gian chi tiết và clip (`nose_touch`, `nest_prep`, `egg_guard`, `egg_nudge`, `parent_greet`): [AN12 §1](AN12-Life-Social-Clips.md#1-sinh-sản-và-trứng).

| Pha | Hình ảnh | Thời lượng |
|---|---|---|
| Xác nhận lai (`breed_start`) | Hai rồng bố mẹ đi tới cạnh tổ ấp, quay mặt vào nhau, cụng mũi hoặc chào (theo chênh độ cao), vòng sáng hai màu nguyên tố chủ đạo của bố và mẹ | 1 s + đường đi |
| Đang chờ | Bố mẹ quay lại hành vi bình thường; biểu tượng hồi phục ở `sk_head_top` | Theo luật D07 |
| Có trứng (`breed_finish`) | Trứng hiện ở tổ với animation vỏ trứng lắc nhẹ (AN02 §5); nếu bố mẹ đang gần thì `happy` | 1 s |

Không có cảnh giao phối; chỉ cụng mũi và ánh sáng, phù hợp mọi lứa tuổi. Nếu một bên bố mẹ đang bận việc hoặc ở ngoài khung nhìn, bỏ đoạn đi tới tổ và chỉ hiện ánh sáng ở tổ.

### 4.4 Điều phối cặp (Unity)
- Một bộ điều phối giữ danh sách tương tác đang chạy. Máy thấp tối đa 2 tương tác cùng lúc trên màn hình, máy trung 4, máy cao 6.
- Đặt hai bên vào hai điểm cách nhau bằng tổng bán kính rig, xoay mặt nhau trong 0,3 s, rồi bắt đầu hai clip cùng khung.
- Huỷ ngay khi máy chủ giao việc cho một bên, khi người chơi chạm vào một bên, hoặc khi một bên ra khỏi khung nhìn quá 2 s.
- Không lưu, không gửi máy chủ (D06 §1: hai máy có thể thấy hành vi khác nhau).

## 5. NPC cốt truyện
NPC trong LORE (Cả Thợ, Thầy Ký Lục…) dùng rig `HUM`. Hội thoại hiển thị bằng chân dung 2D trong UI; mô hình 3D chỉ cần `idle`, `walk`, `talk` (lặp 2,0 s, tay ra hiệu) và `wave`. Thêm NPC mới không thêm clip.

## 6. Số lượng và ngân sách
| Hạng mục | Clip |
|---|---:|
| Thủ lĩnh | 9 (`idle`, `walk`, `wave`, 3 `pet_*`, `point`, `cheer`, `ride`) |
| Thợ xây | 6 |
| NPC | 1 thêm (`talk`), dùng lại `idle`, `walk`, `wave` |
| **Cộng** | **16** |

Thêm khoảng 0,6 MB. Người trên màn tối đa 6 (thủ lĩnh + 5 thợ) cộng NPC trong cảnh hội thoại; đều tính vào hạn mức "animate đầy đủ" của AN05 §4 khi gần camera.
