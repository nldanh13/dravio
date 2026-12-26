# Nhập rồng 3D từ Blender vào game

Thả `DRG_001.glb` vào `Client/art/dragons/` rồi mở (hoặc chuyển về) Godot: tệp được kiểm, đổi thành `Client/assets/models/dragons/DRG_001.scn` và game dùng ngay, không cần sửa code. Có lỗi thì tab Output của Godot ghi rõ và model đang dùng được giữ nguyên.

Màu sắc, dáng từng loài xem [ART-BRIEF-ALPHA](ART-BRIEF-ALPHA.md) và [AI-ART-GUIDE](GDD-2.0/02-World-Art-Audio/AI-ART-GUIDE.md).

## 1. Bắt đầu từ khung mẫu

Sáu khung xương mẫu lấy từ chính model đang chạy trong game: đúng tên xương, đúng chỗ khớp, có thân để so tỷ lệ, đủ clip và sáu điểm gắn.

```
godot --headless --path Client -s res://tools/export_rigs.gd -- <thư mục nhận>
```

| Khung | Đại diện | Dùng cho |
|---|---|---|
| `forest` | `DRG_001` | `DRG_001`–`005` |
| `winged` | `DRG_006` | `DRG_006`–`010` |
| `heavy` | `DRG_011` | `DRG_011`–`015` |
| `serpent` | `DRG_016` | `DRG_016`–`020` |
| `feathered` | `DRG_021` | `DRG_021`–`025` |
| `aquatic` | `DRG_026` | `DRG_026`–`030` |

Trong Blender: File → Import → glTF 2.0. Xóa hoặc ẩn thân mẫu, đặt lưới mới vào cùng chỗ, gắn vào khung xương (Armature Deform). Được xoay hướng xương tùy ý; script nhập chỉ dùng **tên** và **vị trí khớp**.

Xà long dựng với khung `pelvis`, `neck_xx`, `tail_07`…`tail_21` thì đổi khung trước: `python3 tools/art/prepare_serpent.py nguon.glb Client/art/dragons/DRG_016.glb`.

## 2. Quy ước của tệp .glb

| Mục | Yêu cầu | Sai thì |
|---|---|---|
| Tên tệp | `DRG_001.glb` … `DRG_030.glb`, trong `Client/art/dragons/` | Không thành rồng trong game |
| Hướng | Trong Blender mặt quay về −Y, Z lên; xuất với +Y Up. Trong Godot mặt sẽ nhìn +Z | Lỗi |
| Mặt đất | Bàn chân ở độ cao 0 | Lỗi khi lệch quá 8 cm |
| Cỡ | Theo khung mẫu | Tự đổi cỡ cả con để khớp hông cao đúng khung mẫu, có cảnh báo |
| Xương | Đủ tên của khung mẫu, tối đa 25 | Thiếu xương chính: lỗi. Xương thừa: gộp vào xương cha |
| `eyes`, `lids`, `horns`, `tip` | Mắt mở, mí nhắm, sừng, chót đuôi, để chớp mắt và để gen kéo dài sừng, đuôi | Thiếu vẫn nhập được, phần đó không hoạt động |
| Lưới | Tên kết thúc `_LOD0`, `_LOD1`, `_LOD2`; tối đa 4.500 / 1.800 / 450 tam giác | Quá trần: lỗi. Không có LOD1, LOD2: Godot tự giảm lưới |
| Ảnh | Một ảnh màu và một ảnh ORM chung cho mọi vật liệu, tối đa 1024 × 1024 | Lỗi |
| Tên vật liệu | Có chữ `Eye` cho mắt; `Hard` cho sừng, móng, tinh thể; còn lại là da | Gen đổi màu nhầm chỗ |
| Clip | `idle`, `walk`, `eat`, `happy`, `attack`, `hit`, `defeat`; 30 khung/giây; `attack` chạm đòn ở giây 0,5 | Thiếu clip nào thì giữ clip đang có |
| Điểm gắn | Empty tên `sk_mouth`, `sk_chest`, `sk_ground`, `sk_head_top`, `sk_hit`, `sk_tail_tip` | Không có thì tự đặt theo lưới |

- **Clip chung cả họ:** chỉ clip trong tệp của sáu đại diện được dùng, và thay cho cả năm loài. Tệp của 24 loài còn lại không cần clip. Các cử chỉ khác (ngủ, làm việc, chào, ngáp...) vẫn dùng clip viết bằng code.
- **Thời điểm chạm đòn** và **bóng của mắt** không kiểm tự động được, hãy xem bằng mắt. Khi bake AO nhớ ẩn mắt và mí, nếu không quanh mắt sẽ có quầng đen lúc rồng ngủ.
- **Mắt vẽ thẳng lên da:** đo tâm và cỡ hai mắt vào bảng `EYES` của `tools/art/fit_lids.py` rồi chạy `python tools/art/fit_lids.py DRG_xxx`, mí sẽ áp sát da và lấy đúng màu quanh mắt.
- **ORM:** kênh G là độ nhám, khoảng 0,15 cho mắt và tinh thể, 0,75 cho da. AO bake thẳng vào ảnh màu; kênh R và B không dùng.

Xuất từ Blender: File → Export → glTF 2.0, định dạng glTF Binary, bật +Y Up và Animation, tắt Compression. Trước khi xuất chọn Object → Apply → All Transforms.

## 3. Script nhập làm gì

1. Dựng lại bộ xương chuẩn tại đúng khớp của họa sĩ, để một bộ clip chạy được cho cả năm loài.
2. Gộp các phần lưới thành một `Body`, đưa LOD1 và LOD2 vào chính lưới đó; Godot tự đổi mức theo cỡ trên màn hình.
3. Gắn vật liệu toon có viền sáng dịu. Dùng `StandardMaterial3D` có sẵn của Godot vì hình tiến hóa đọc và ngả màu vật liệu này; rồng có gen ngoại hình dùng `shaders/dragon_genes_painted.gdshader` với cùng ánh sáng.
4. Ghi vùng da, bụng, mắt và chỗ trên thân, để hoa văn gen vẽ được lên model mới.
5. Gắn sáu điểm hiệu ứng: `Skeleton/sk_mouth` bám xương, nút con `sk_mouth/sk_mouth` ở đúng miệng.
6. Đổi ảnh sang nén ASTC 6×6 cho Android.

Độ mạnh viền sáng và độ nhám mặc định là các hằng `RIM`, `RIM_TINT`, `MATTE` đầu `Client/tools/models/dragon_import.gd`.

## 4. Đưa vào repo

- Commit `.glb`, các ảnh và tệp `.import` sinh ra cạnh nó trong `Client/art/dragons/`, cùng `DRG_xxx.scn` và `clips_*.res` vừa đổi. `.glb` nằm trong Git LFS và không vào bản cài.
- Ghi nguồn và quyền dùng ảnh theo [LICENSING](LICENSING.md); nhập được model không có nghĩa là model đã được duyệt mỹ thuật.
- `build_models.gd` bỏ qua loài đã có `.glb`, nên không ghi đè model của họa sĩ. Muốn quay về model tự dựng: xóa `.glb` rồi chạy lại `build_models.gd`.
