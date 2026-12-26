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

Xà long dựng với khung `pelvis`, `neck_xx`, `tail_07`…`tail_21` thì đổi khung trước: `python3 tools/art/prepare_serpent.py nguon.glb Client/art/dragons/DRG_016.glb`.

Xà long dựng thẳng, chưa có khung (DRG_018, 019, 020) thì phải uốn theo dáng cuộn của DRG_016 trước khi gắn khung. Công cụ `coil_serpent.py` nằm cùng bộ gắn xương trong thư mục dự án, `models-loop/cong-cu/`.

## 2. Quy ước của tệp .glb

| Mục | Yêu cầu | Sai thì |
|---|---|---|
| Tên tệp | `DRG_001.glb` … `DRG_030.glb`, trong một trong hai thư mục nguồn ở trên | Không thành rồng trong game |
| Hướng | Trong Blender mặt quay về −Y, Z lên; xuất với +Y Up. Trong Godot mặt sẽ nhìn +Z | Lỗi |
| Mặt đất | Bàn chân ở độ cao 0 | Lỗi khi lệch quá 8 cm |
| Cỡ | Theo khung mẫu | Tự đổi cỡ cả con để khớp hông cao đúng khung mẫu, có cảnh báo |
| Xương | Đủ tên của khung mẫu, tối đa 25 | Thiếu xương chính: lỗi. Xương thừa: gộp vào xương cha |
| `eyes`, `lids`, `horns`, `tip` | Mắt mở, mí nhắm, sừng, chót đuôi, để chớp mắt và để gen kéo dài sừng, đuôi | Thiếu vẫn nhập được, phần đó không hoạt động |
| Lưới | Tên kết thúc `_LOD0`, `_LOD1`, `_LOD2`; tối đa 4.500 / 1.800 / 450 tam giác | Quá trần: lỗi. Chỉ Rồng Mộc dùng LOD1, LOD2 trong tệp; loài khác Godot tự giảm lưới từ LOD0 để không lệch ảnh màu |
| Ảnh | Một ảnh màu và một ảnh ORM chung cho mọi vật liệu, tối đa 1024 × 1024 | Lỗi |
| Tên vật liệu | Có chữ `Eye` cho mắt; `Hard` cho sừng, móng, tinh thể; còn lại là da | Gen đổi màu nhầm chỗ |
| Clip | `idle`, `walk`, `eat`, `happy`, `attack`, `hit`, `defeat`; 30 khung/giây; `attack` chạm đòn ở giây 0,5 | Thiếu clip nào thì giữ clip đang có |
| Điểm gắn | Empty tên `sk_mouth`, `sk_chest`, `sk_ground`, `sk_head_top`, `sk_hit`, `sk_tail_tip` | Không có thì tự đặt theo lưới |

- **Clip chung cả họ:** chỉ clip trong tệp của sáu đại diện được dùng, và thay cho cả năm loài. Tệp của 24 loài còn lại không cần clip. Các cử chỉ khác (ngủ, làm việc, chào, ngáp...) vẫn dùng clip viết bằng code.
- Xem **thời điểm chạm đòn** và **bóng của mắt** trong game. Kiểm thử Rồng Mộc đo tầm vươn của hông ở giây 0,5. Điểm tiếp xúc với đối thủ còn tùy góc máy và vị trí trên sân. Khi bake AO nhớ ẩn mắt và mí để tránh quầng đen lúc ngủ.
- **Mắt vẽ thẳng lên da:** đo tâm và cỡ hai mắt vào bảng `EYES` của `tools/art/fit_lids.py` rồi chạy `python tools/art/fit_lids.py DRG_xxx`, mí sẽ áp sát da và lấy đúng màu quanh mắt.
- **ORM thông thường** dùng kênh G cho độ nhám, khoảng 0,15 cho mắt và tinh thể, 0,75 cho da. Bake AO vào ảnh màu và để trống kênh R và B.
- **ORM của Rồng Mộc** dùng R cho AO cục bộ ở kẽ lá, G cho độ nhám và B bằng 0. Tròng mắt mở 0,15, mí khép và da 0,94, lá khoảng 0,86, sừng gỗ khoảng 0,98 và móng khoảng 0,81. Ảnh màu có sẵn sắc chàm ở vùng khuất và vàng ở vùng nhận nắng. Tránh nhân thêm bóng đen toàn thân khi nhập.
- **Ánh sáng theo cá thể** lấy bậc của rồng đang mặc da gốc. Common tắt emission kể cả khi GLB có ảnh mask. Từ Uncommon và Rare, nếu có mask thì chỉ vùng do họa sĩ tô được sáng nhẹ. Viền theo bậc từ Epic và các hiệu ứng bậc cao tiếp tục theo `RarityGlow`. Không suy bậc từ mã loài.

Xuất từ Blender: File → Export → glTF 2.0, định dạng glTF Binary, bật +Y Up và Animation, tắt Compression. Trước khi xuất chọn Object → Apply → All Transforms.

## 3. Script nhập làm gì

1. Dựng lại bộ xương chuẩn tại đúng khớp của họa sĩ, để một bộ clip chạy được cho cả năm loài.
2. Gộp các phần lưới thành một `Body`, đưa LOD1 và LOD2 (tự giảm từ LOD0) vào chính lưới đó; Godot tự đổi mức theo cỡ trên màn hình.
3. Giữ `StandardMaterial3D` trong cảnh cho hình tiến hóa đọc và ngả màu. Với tệp trong `raw/` và sáu mẫu đại diện, da gốc dùng `dragon_hand_painted.gdshader`, da đổi màu theo gen dùng `dragon_hand_genes.gdshader`. Cả hai dùng chung ánh sáng, độ nhám và bóng kẽ trong `Client/assets/shaders/dragon_paint.gdshaderinc`. Các hình tiến hóa vẫn dùng vật liệu riêng.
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

### So sánh ba tuổi ở góc đảo

```sh
godot --rendering-driver opengl3 --path Client --resolution 1536x864 res://tests/dragon_lineup.tscn
```

Xem `Client/.godot/dragon-lineup/`. Ảnh `DRG_001_50.png` có hàng trên theo cỡ thật trong game và hàng dưới quy thân về cùng cỡ để so bóng dáng. Ảnh `six_families.png` so sáu mẫu. Nền phòng thử lấy màu cỏ A giảm 25% độ bão hòa HSV. Đây là màu đối chứng, chưa thay cỏ trên bản đồ.

| Bộ phận | Non | Lớn | Trưởng thành |
| --- | ---: | ---: | ---: |
| Sừng và gốc cánh nếu có | 0,42 | 0,78 | 1,15 |
| Chóp đuôi | 0,58 | 0,82 | 1,15 |

Tỉ lệ nhân sau gen. Sáu mẫu dùng chung shader trên da cơ bản. Mỗi loài giữ ảnh màu và ảnh ORM từ cảnh nhập, chỉ dùng màu đỉnh khi lưới không có ảnh màu. Khi đổi gen, kiểm tra cả hai ảnh với vật liệu gốc của cảnh. Mộc có bốn điểm bóng bám chân. Năm mẫu còn lại có bóng thân. Bóng mờ dần khi lùi máy từ 52 đến 66 đơn vị. Để tránh chồng UV ở khuỷu chân và kẽ lá, công cụ Blender dành dải trống bên phải hai ô mắt cho các tam giác bị chồng và kiểm tra lại các tâm texel sau khi xếp.

Ảnh `gaze.png` thử riêng `LookAtModifier3D` ở đầu và `SpringBoneSimulator3D` trên đoạn cuối đuôi. Hàng giữa dừng clip idle ở giây 2,61 để xem mí khép. Hai bộ điều khiển này chỉ chạy trong cảnh thử. Trước khi nhân rộng, cần kiểm tra trên Android thật cả bảy động tác, khung chân dung, độ rõ của sừng, cánh, sống lưng, đuôi và nhịp đòn ở góc chơi. Giữ 24 mẫu còn lại ngoài đợt thử.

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

Bản `_motion.glb` chỉ hiện LOD0, nhúng ảnh màu, ảnh phát sáng nếu có và bảy chuyển động. Bàn chân, dáng nằm và độ cao thân của từng loài được tính sẵn từ chính lưới của loài đó, xem mục dưới. Clip do họa sĩ đưa vào GLB giữ chuyển động gốc, cần kiểm tra lại khi đổi lưới hoặc xương. Không dùng tệp này thay GLB nguồn nhiều LOD. Vẫn cần xem vật liệu vẽ tay, mí mắt, vị trí điểm hiệu ứng và va chạm trong game. Lệnh không ghi cảnh `.scn` hay sửa thư viện dùng chung.

### Chuyển động riêng của từng loài

Mỗi họ có một thư viện chung `clips_*.res` viết trong `tools/models/dragon_clips.gd`. `tools/models/dragon_feet.gd` đọc lưới của từng loài rồi tính phần riêng vào `assets/models/dragons/steps/DRG_xxx.res`: chân trụ đứng yên trên đất khi bước, bụng và cằm chạm đất khi nằm, không phần nào chìm quá sâu. Trong game không tính lại gì.

Chạy lại sau khi đổi clip, lưới, xương hoặc trọng số. Bỏ mã loài thì làm cả 30 loài, khoảng một phút.

```sh
godot --headless --path Client -s res://tools/build_models.gd -- --steps DRG_006 DRG_021
```

Khớp thêm của game nằm ở `tools/models/dragon_joints.gd`, họa sĩ không phải làm: eo (`waist`), đốt cổ thứ hai (`neck_02`), cổ chân (`*_foot`), ngón chân chim (`*_toes`), đuôi sáu đốt (chim bốn đốt). Khung mẫu vẫn tối đa 25 xương, trong game tối đa 39. Trình nhập tự thêm; với model đã nhập thì chạy lệnh dưới (khoảng sáu giây), chỉ thêm xương, trọng số da và khoang miệng, rồi chạy `--steps`.

```sh
godot --headless --path Client -s res://tools/build_models.gd -- --joints
```

- **Có chân:** chân gập theo thú bốn chân, khuỷu và cổ chân sau hướng ra sau, gối hướng ra trước. Chim đi trên ngón nên chỗ gập ra sau là cổ chân.
- **Mặt:** `tools/models/dragon_face.gd` thêm hàm (`jaw`), hai tai hoặc vây má (`ear_*`), mào (`crest`). Bảng `FACES` đo tay cho từng loài: hướng mặt, bản lề hàm, đường môi, chót tai. Model tạc miệng ngậm thì game rạch theo đường môi và đắp khoang miệng, lưỡi (tối đa khoảng 200 tam giác); đỉnh đắp thêm nhận ra bằng UV.x từ 1 trở lên, từ 2 trở lên là lưỡi. Đổi lưới đầu của loài nào thì đo lại dòng của loài đó.
- **Chót cánh** (`wing_*_tip`) để cánh gập ở khuỷu và mềm ở đầu mút.
- **Không chân:** `tools/models/dragon_slither.gd` vẽ đường cong của cả thân rồi đặt từng đốt lên đó. Khi trườn, đốt sau đi đúng vệt của đốt trước. Khi thủ thì cuộn thân và gập cổ chữ S, khi mổ thì duỗi chữ S đó ra. Đi xa hơn năm mét thì bay lượn (`fly`).
- **Dáng nghỉ:** đứng (`idle`), ngồi (`idle_sit`), nằm ườn (`idle_lazy`), nhấp nhổm (`idle_restless`). Tỷ lệ theo tính cách ở `TemperRules.STANCES`.
- **Cánh:** `FOLDED` trong `dragon_clips.gd` ghi mức khép của từng clip. Góc khép tính từ các đỉnh bám `wing_*`, nên loài nào có một cánh chưa gắn xương thì cả hai cánh không khép.
- **Thế thủ** (`guard`) là dáng nghỉ trong trận của cả sáu họ.

Phần sống theo hoàn cảnh nằm ở `scripts/world/dragon_spirit.gd`: đầu nhìn theo vật đáng chú ý, đuôi và cánh đung đưa trễ theo thân, người nghiêng khi rẽ. Phần này chỉ chạy cho mười con gần máy quay nhất (năm con ở chất lượng vừa), và tắt khi chọn chất lượng thấp hoặc giảm chuyển động.

## 6. Đưa vào repo

- Commit `.glb`, các ảnh và tệp `.import` sinh ra cạnh nó trong thư mục nguồn, cùng `DRG_xxx.scn` và `clips_*.res` vừa đổi. `.glb` nằm trong Git LFS và không vào bản cài.
- Ghi nguồn và quyền dùng ảnh theo [LICENSING](LICENSING.md); nhập được model không có nghĩa là model đã được duyệt mỹ thuật.
- `build_models.gd` bỏ qua loài đã có `.glb`, nên không ghi đè model của họa sĩ. Muốn quay về model tự dựng: xóa `.glb` rồi chạy lại `build_models.gd`.
