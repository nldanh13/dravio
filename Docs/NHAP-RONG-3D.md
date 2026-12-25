# Nhập rồng 3D từ Blender vào game

Mỗi loài có **một** nguồn. Đặt bản vẽ tay như `DRG_001.glb` trong `Client/assets/models/raw/`. Đường nhập thông thường ở `Client/art/dragons/` vẫn dùng được. Khi mở Godot, công cụ kiểm tra tệp rồi ghi `Client/assets/models/dragons/DRG_001.scn`. Nếu có hai nguồn cùng mã hoặc tệp sai quy ước, xem lỗi ở Output. Công cụ giữ nguyên cảnh đang dùng.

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

## 2. Quy ước của tệp .glb

| Mục | Yêu cầu | Sai thì |
|---|---|---|
| Tên tệp | `DRG_001.glb` … `DRG_030.glb`, trong một trong hai thư mục nguồn ở trên | Không thành rồng trong game |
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
- Xem **thời điểm chạm đòn** và **bóng của mắt** trong game. Kiểm thử Rồng Mộc đo tầm vươn của hông ở giây 0,5. Điểm tiếp xúc với đối thủ còn tùy góc máy và vị trí trên sân. Khi bake AO nhớ ẩn mắt và mí để tránh quầng đen lúc ngủ.
- **ORM:** kênh G là độ nhám, khoảng 0,15 cho mắt và tinh thể, 0,75 cho da. AO bake thẳng vào ảnh màu; kênh R và B không dùng.

Xuất từ Blender: File → Export → glTF 2.0, định dạng glTF Binary, bật +Y Up và Animation, tắt Compression. Trước khi xuất chọn Object → Apply → All Transforms.

## 3. Script nhập làm gì

1. Dựng lại bộ xương chuẩn tại đúng khớp của họa sĩ, để một bộ clip chạy được cho cả năm loài.
2. Gộp các phần lưới thành một `Body`, đưa LOD1 và LOD2 vào chính lưới đó; Godot tự đổi mức theo cỡ trên màn hình.
3. Giữ `StandardMaterial3D` trong cảnh cho hình tiến hóa đọc và ngả màu. Với tệp trong `raw/`, `DragonModel` dùng `assets/shaders/dragon_hand_painted.gdshader` trên da gốc. Gen đổi màu vẫn dùng `shaders/dragon_genes_painted.gdshader`.
4. Ghi vùng da, bụng, mắt và chỗ trên thân, để hoa văn gen vẽ được lên model mới.
5. Gắn sáu điểm hiệu ứng: `Skeleton/sk_mouth` bám xương, nút con `sk_mouth/sk_mouth` ở đúng miệng.
6. Đổi ảnh sang nén ASTC 6×6 cho Android.

Viền sáng của da vẽ tay dùng `rim_strength` và `rim_power` trong shader. Vật liệu chuẩn dùng `RIM`, `RIM_TINT`, `MATTE` trong `Client/tools/models/dragon_import.gd`.

## 4. Dựng lại mẫu Rồng Mộc

Nguồn riêng của chủ dự án là `DRG_001_Wood_concept.glb` và bộ shader WingsToLight cho Godot 4.8. Giữ bản gốc ở máy. Chưa xác minh gói tài khoản và quyền phát hành thương mại của nguồn. [Công cụ Blender](../tools/art/prepare_wood.py) kiểm tra SHA-256 vì vùng mắt, khớp, trọng số và tọa độ sáu điểm hiệu ứng dành riêng cho bản điêu khắc này.

Chạy tại gốc repo với Blender 5.3. Thay đường dẫn nguồn trong dấu ngoặc kép bằng đường dẫn thực. Dùng thư mục đầu ra riêng cho mỗi lần thử.

```sh
blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P tools/art/prepare_wood.py -- "DRG_001_Wood_concept.glb" .godot/wood-build
```

1. Xem `.blend` có 21 xương. LOD thấp và mí khép được ẩn trong tệp làm việc. Bản GLB chứa cả ba mức, mắt và mí, có chung một trang UV với albedo sRGB 1024 × 1024 đã trộn AO 40% và độ cong. Giảm lưới bằng Decimate, kiểm tra các khớp khi diễn trước khi duyệt.
2. Chép riêng `DRG_001.glb` từ đầu ra vào `Client/assets/models/raw/`. Trong Godot 4.8 chọn Import → Import Script → Path là `res://tools/import_dragon_glb.gd`, tắt Generate LODs và bấm Reimport. Kiểm tra Output báo đúng 4.360 / 1.780 / 440 tam giác. Khi đã có tệp `.import`, chạy trực tiếp các lệnh dưới đây.
3. GLB này dùng chuyển động có sẵn của họ Lâm long. Lệnh `--clips-only` dựng lại một thư viện, giữ các clip từ GLB còn nguồn và không ghi đè lưới. Bảy clip chính được lấy mẫu ở 30 Hz trước khi tối ưu các khóa trùng nhau.

```sh
godot --headless --path Client --import
godot --headless --path Client -s res://tools/build_models.gd -- --clips-only DRG_001
godot --headless --path Client res://tests/run_tests.tscn
```

## 5. So sánh ánh sáng viền trên sân đấu

Chạy trên máy có GPU sau khi nhập model. Giữ nguyên kích thước cửa sổ trong lúc chụp.

```sh
godot --path Client --windowed --resolution 1280x720 res://tests/dragon_arena.tscn
```

Godot in đường dẫn tới thư mục `Client/.godot/dragon-arena-…` chứa bốn cặp ảnh của Rồng Mộc trưởng thành trên sân PVE_001. Mở từng cặp `idle`, `attack` (0,5 giây), `hit` và `defeat` (khung cuối). Ảnh có đuôi `-off.png` tắt sáng viền. Bài thử dùng đèn của đảo và camera sân đấu với dữ liệu giả trong bộ nhớ.

Ở nửa sân bên trái, `brighter` đếm điểm ảnh sáng thêm ít nhất 2 mức trên một kênh RGB 8 bit. `max` là mức tăng lớn nhất. `noise` đếm điểm khác nhau giữa hai lần tắt viền liên tiếp. Bài thử báo lỗi nếu không thấy sáng thêm hoặc có nhiễu. Vẫn cần xem hình để duyệt độ nổi trên nền cỏ và kiểm tra riêng trên Android.

### Xem chuyển động trong Blender trước khi thay model

Trong dự án đã nhập tài nguyên, có thể thử ngay bằng mẫu Rồng Mộc.

```sh
godot --headless --path Client -s res://tools/preview_dragon.gd -- res://assets/models/raw/DRG_001.glb
```

Để thử bản mới, thay đối số cuối bằng đường dẫn tuyệt đối tới `DRG_XXX.glb` vẽ tay **đã gắn xương**, nằm ngoài `Client/`. Lệnh dùng bộ kiểm tra của trình nhập và thư viện clip của họ, kể cả các clip thay thế hợp lệ trong GLB đại diện. Mỗi lần chạy tạo một thư mục mới trong `Client/.godot/`. Mở đường dẫn in sau chữ `GLB` trong Blender bằng File → Import → glTF 2.0.

Bản `_motion.glb` chỉ hiện LOD0, nhúng ảnh màu, ảnh phát sáng nếu có và bảy chuyển động. Với Rồng Mộc vẽ tay `DRG_001`, công cụ và game cùng căn bàn chân ở 30 Hz cho các clip tạo bằng mã. Khi rồng bước, chân trụ nằm trên đất và chân còn lại nhấc theo góc gối. Lúc ngã hoặc ngủ, hông hạ theo khoảng trống dưới bụng của mẫu. Cả ba độ tuổi trong game dùng chung một bản điều chỉnh trong bộ nhớ. Các loài khác vẫn đọc thư viện gốc. Clip do họa sĩ đưa vào GLB giữ chuyển động gốc, cần kiểm tra lại khi đổi lưới hoặc xương. Không dùng tệp này thay GLB nguồn nhiều LOD. Vẫn cần xem vật liệu vẽ tay, mí mắt, vị trí điểm hiệu ứng và va chạm trong game. Lệnh không ghi cảnh `.scn` hay sửa thư viện dùng chung.

## 6. Đưa vào repo

- Commit `.glb`, các ảnh và tệp `.import` sinh ra cạnh nó trong thư mục nguồn, cùng `DRG_xxx.scn` và `clips_*.res` vừa đổi. `.glb` nằm trong Git LFS và không vào bản cài.
- Ghi nguồn và quyền dùng ảnh theo [LICENSING](LICENSING.md); nhập được model không có nghĩa là model đã được duyệt mỹ thuật.
- `build_models.gd` bỏ qua loài đã có `.glb`, nên không ghi đè model của họa sĩ. Muốn quay về model tự dựng: xóa `.glb` rồi chạy lại `build_models.gd`.
