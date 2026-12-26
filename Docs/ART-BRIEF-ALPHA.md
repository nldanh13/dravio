# Art Brief cho bản Alpha

Danh sách tối thiểu để thay model tự dựng bằng code: **6 công trình, 5 Lâm long, 12 âm hiệu ứng**. Có thể gửi nguyên trang này cho họa sĩ 3D hoặc người làm âm thanh. Rồng giao bằng `.glb`, xem thêm [Nhập rồng 3D](NHAP-RONG-3D.md).

Số liệu lấy từ GameData, [Art bible](GDD-2.0/02-World-Art-Audio/ART_BIBLE.md) và [Technical Art](GDD-2.0/02-World-Art-Audio/TECH_ART_UNITY.md). Trang này không thay các nguồn đó và chưa phải phê duyệt art.

## 1. Phong cách

- Hoạt hình ấm, sáng, hơi chibi. Khối to, tròn cạnh, ít chi tiết nhỏ. Nhìn bóng đen từ xa vẫn nhận ra.
- Màu pastel ấm trên nền cỏ `#AECB70`. Tránh nhựa bóng, xanh lạnh, viền đen, màu xanh chanh.
- Tách khối bằng độ sáng và bóng mềm, không kẻ đường viền.
- Camera cố định: nghiêng 50°, xoay 45°, FOV 20°. Mái và lưng rồng là phần được nhìn nhiều nhất, dồn chi tiết vào đó.
- Vẽ màu trong sRGB. Màu trong game còn chịu ánh sáng đảo, nên duyệt màu trong Godot chứ không duyệt trên Blender hoặc Photoshop.

## 2. Yêu cầu chung của tệp 3D

| Mục | Yêu cầu |
|---|---|
| Tệp | Công trình: GLB, một lưới, một ảnh màu 1024 px. Rồng: GLB kèm ảnh ([quy ước riêng](NHAP-RONG-3D.md)). 1 đơn vị = 1 m, +Y lên, +Z là mặt trước, đã áp transform (scale 1, không xoay) |
| Texture | Tối đa 1024 × 1024, PNG sRGB 8 bit, để rời, không nhúng trong FBX. Godot tự nén cho Android khi nhập |
| Vật liệu | Tối đa 2 mỗi model. Nên dùng chung một atlas cho 6 công trình và một atlas cho 5 rồng. Không dùng chung atlas giữa nhà và rồng |
| LOD | Đủ 3 mức, đặt tên mesh `_LOD0`, `_LOD1`, `_LOD2`, mức sau phải nhẹ hơn mức trước |
| Không đặt trong tệp | Collider, Rigidbody, đèn, camera, script |

## 3. Sáu công trình

Mỗi công trình tối đa **3.000 / 1.200 / 300 tam giác** (LOD0 / LOD1 / LOD2). Pivot ở giữa đáy, sát mặt đất. Mỗi bên chừa 0,25 m so với mép ô đất. Không cần animation.

| Tệp | Công trình | Ô đất | Cạnh lớn nhất | Tường | Mái | Nhận dạng |
|---|---|---|---|---|---|---|
| `BLD_001.glb` | Nhà chính | 5 × 5 | 4,5 m | `#E8D3A8` | `#C0563B` | Nhà hai tầng nền đá, mái ngói to, ống khói, cửa vòm, cột cờ |
| `BLD_003.glb` | Tổ rồng | 3 × 3 | 2,5 m | `#CFC4E6` | `#7E5BB5` | Vòng đá thấp, ổ rơm, trứng ở giữa |
| `BLD_004.glb` | Nông trại | 3 × 3 | 2,5 m | `#E9DDB8` | `#9CBF4E` | Kho thóc nhỏ, ba luống cây, hàng rào thấp |
| `BLD_005.glb` | Xưởng gỗ | 3 × 3 | 2,5 m | `#C99A67` | `#6E4A2A` | Lán mái lệch, đống gỗ tròn, gốc cây có rìu |
| `BLD_006.glb` | Mỏ đá | 3 × 3 | 2,5 m | `#B9C1C7` | `#6F7A83` | Khối đá xám tròn cạnh, giàn gỗ, đá đã đẽo |
| `BLD_007.glb` | Mỏ vàng | 3 × 3 | 2,5 m | `#E5D6A6` | `#D9A93A` | Cửa hầm khung gỗ, xe goòng, quặng vàng |

Màu phụ dùng chung: viền `#F4EBD3`, gỗ `#9C6B3F`, đá `#9AA3A8`, rơm `#E3C26B`, lá `#4E8C3A`, cửa sổ `#9ED4E8`.

Hai cột màu là gợi ý ban đầu. Model đang dùng theo ảnh mẫu của chủ dự án: Nhà chính mái ngói xanh ngọc, Tổ rồng là vòng đá tím khắc xoắn.

Alpha chỉ cần một hình cho mỗi công trình. Hình theo cấp làm sau.

## 4. Năm Lâm long

Mỗi con tối đa **4.500 / 1.800 / 450 tam giác**. Bốn chân, không cánh, thân tròn và thấp. Con trưởng thành dài 1,8 m, cao khoảng 0,86 m. Đầu chiếm khoảng 24% chiều dài, đuôi 34%.

| Tệp | Loài | Màu thân | Màu phụ | Sừng | Vảy và đuôi | Dáng | Mắt |
|---|---|---|---|---|---|---|---|
| `DRG_001.glb` | Rồng Mộc | `#6B9E52` | `#ABC76E` | Lá non | Vảy dạng lá, đuôi chồi | Thân tròn | Hổ phách |
| `DRG_002.glb` | Rồng Rêu | `#4B7444` | `#B7C990` | Phủ rêu | Vảy sần, đuôi chổi rêu | Lưng thấp | Xanh oliu |
| `DRG_003.glb` | Rồng Dương Xỉ | `#3C8B65` | `#9ED6AE` | Cuộn xoắn | Vảy phiến dài, đuôi lá kép | Chân thanh | Vàng lục |
| `DRG_004.glb` | Rồng Nấm | `#856B9E` | `#E3B6CC` | Mào nấm | Vảy đốm tròn, đuôi mập | Đầu rộng | Tím |
| `DRG_005.glb` | Rồng Cổ Thụ | `#6D6040` | `#7EA65C` | Nhánh gỗ | Vảy vỏ cây, đuôi rễ | Vai rộng | Vàng đồng |

**Rig dùng chung cho cả năm con** (`QWL`):

- Tối đa 25 / 16 / 9 xương theo LOD. Một skinned mesh mỗi mức LOD. Tên xương theo `animation_specs.json`, rig `QWL`.
- Pivot giữa bốn chân, ngang mặt đất.
- Sáu điểm gắn: `sk_mouth`, `sk_chest`, `sk_ground`, `sk_head_top`, `sk_hit`, `sk_tail_tip`.
- Không root motion.

**Sáu clip bắt buộc**, tên viết thường, dạng `QWL@idle`, 30 khung/giây:

| Clip | Dài | Lặp | Ghi chú |
|---|---|---|---|
| `idle` | 3,0 s | Có | Thở, chớp mắt |
| `walk` | 0,8 s | Có | Đi tại chỗ |
| `eat` | 0,8 s | Không | Cắn ở 0,3 s |
| `happy` | 1,5 s | Không | Nhún, vẫy đuôi |
| `attack` | 1,0 s | Không | Chạm đòn ở 0,5 s |
| `hit` | 0,3 s | Không | Giật nhẹ, về tư thế cũ |

Bảy clip làm sau: `sleep`, `work`, `skill`, `defeat`, `hatch`, `tired`, `victory`. Thiếu thì công cụ chỉ cảnh báo.

**Nên làm Rồng Mộc trước, duyệt xong mới làm bốn con còn lại.** Bốn con sau dùng lại thân, rig và clip, chỉ đổi sừng, vảy, đuôi và texture.

## 5. Mười hai âm hiệu ứng

WAV mono 48 kHz, 16 bit, không có khoảng lặng ở đầu. Chất liệu gỗ, lá, đá, chuông nhỏ; tránh âm điện tử. Mỗi tệp cần kèm giấy phép sử dụng. Đặt vào `Client/assets/audio/sfx/` theo đúng tên slot.

| Slot | Khi nào | Độ dài gợi ý | Chất âm |
|---|---|---|---|
| `Tap` | Chạm nút | ≤ 0,1 s | Gõ gỗ nhẹ |
| `PanelOpen` | Mở bảng | ≤ 0,2 s | Lật giấy da |
| `Denied` | Chưa làm được | ≤ 0,2 s | Gõ trầm, không gắt |
| `Harvest` | Thu hoạch | ≤ 0,4 s | Hái lá, leng keng nhỏ |
| `BuildStart` | Bắt đầu xây | ≤ 0,4 s | Hai nhát búa gỗ |
| `BuildDone` | Xây xong | ≤ 0,8 s | Chuông gỗ đi lên |
| `Feed` | Cho rồng ăn | ≤ 0,4 s | Nhai nhỏ, vui |
| `Hatch` | Trứng nở | ≤ 1,2 s | Vỏ nứt rồi sáng lên |
| `LevelUp` | Lên cấp | ≤ 0,8 s | Ba nốt đi lên |
| `BattleStart` | Vào trận | ≤ 0,8 s | Trống nhỏ |
| `Win` | Thắng | ≤ 1,2 s | Hợp âm sáng |
| `Loss` | Thua | ≤ 1,2 s | Hai nốt xuống, dịu |

Làm sau: `Primary`, `PanelClose`, `EggStart` và nhạc nền.

## 6. Giao tệp và duyệt

1. Rồng: đặt `DRG_00x.glb` vào `Client/art/dragons/`. Mở Godot là tệp tự thành model trong game; các bước và lỗi thường gặp ở [Nhập rồng 3D](NHAP-RONG-3D.md).
   - Tệp mới của họa sĩ nên qua tám bước, mỗi bước một mã loài: `mend_weights.py` (gắn lại sừng, đuôi bám nhầm xương), `free_legs.py` (đùi, vai đi theo chân; mỗi tệp chỉ chạy một lần), `deepen_skin.py` (chiều sâu cho vảy), `clean_stains.py` (chỉ loài có vết màu lạc), `add_lids.py` (chỉ khi thiếu mí mắt), `fit_lids.py`, `paint_eyes.py`, `blend_colors.py` (bảng màu từng loài, luôn chạy cuối, mỗi tệp chỉ một lần), đều trong `tools/art/` và cần `bpy`. Thêm chỗ hai mắt vào `EYES` và màu mắt vào `LOOKS` trước. Luôn chạy từ tệp gốc.
2. Công trình:
   - Bản gốc nhiều triệu tam giác (Meshy): chạy `python tools/art/prepare_building.py BLD_00x nguon.glb Client/art/buildings/BLD_00x.glb [ban-nhe.glb]` (cần `pip install bpy`). Công cụ đưa về đúng cỡ, đúng số tam giác, tô màu và bóng của bản gốc lên một ảnh. Có bản nhẹ làm tay thì đưa vào cuối lệnh để dùng lưới đó.
   - Kho và Kho tinh thể chưa có bản Meshy, dựng bằng `tools/art/build_storage.py`. Có bản Meshy thì thay bằng lệnh trên.
   - Chạy `godot --headless --path Client -s res://tools/import_buildings.gd -- BLD_00x` để đổi GLB thành model trong game, rồi `godot --rendering-driver opengl3 --path Client -s res://tools/shoot_buildings.gd -- BLD_00x` để chụp lại ảnh trong menu.
3. Vật nhỏ (giàn giáo, trứng theo hệ, cây, đá): chạy `python tools/art/prepare_prop.py OakTree nguon.glb Client/art/props/OakTree.glb` rồi chạy `import_buildings.gd -- OakTree` như công trình. Tên tệp quyết định chỗ dùng: `Scaffold_2/3/5` theo cạnh ô đất, `Egg_<hệ>` cho trứng trong tổ, vật hoang theo bảng `PICTURED` trong `obstacle_view.gd`. Cảnh ven đảo theo bảng `PIECES` và `FOREST` trong `shore_life.gd`, hàng chờ thu hoạch theo `GOODS` trong `building_view.gd`, đồ bày cạnh công trình theo `PROPS` trong `import_buildings.gd`. Trang trí đặt tên `DEC_0xx`; vật cảnh sân đấu đặt tên `Arena_<vùng>`, chỗ đứng theo `SIDES` trong `battle_shore.gd`; đồ ngày lễ theo `SHAPES` trong `holiday_prop.gd`. Vật có nhiều mảnh rời (chùm hoa) bị rách khi giảm lưới thì thêm vào `WRAPPED`.
   - Kẻ địch PvE: `python tools/art/prepare_prop.py ENM_007 nguon.glb Client/art/enemies/ENM_007.glb` rồi `import_buildings.gd -- ENM_007`. Chiều cao từng loài ở bảng `FOES`; loài bay lơ lửng ghi thêm ở `HOVER`, cả trong `prepare_prop.py` lẫn `import_buildings.gd`.
   - Người trên đảo (`PER_01` đến `PER_07`, đứng dang tay chữ A): `prepare_prop.py PER_01 nguon.glb /tmp/PER_01.glb`, `rig_person.py PER_01 /tmp/PER_01.glb Client/art/people/PER_01.glb`, rồi `import_people.gd -- PER_01`. Hai thủ lĩnh đổi model thì chạy thêm `dress_person.py` để nhuộm lại trang phục ngày lễ. Đồ cầm tay `PER_P1` đến `P3` chỉ cần `prepare_prop.py` và `import_people.gd`.
4. Xem model trên đảo ở ba mức zoom trước khi duyệt.

**Client Godot chưa có phòng duyệt Art.** Khi chưa có tệp của họa sĩ, đảo dùng model tự dựng (sinh bởi `Client/tools/build_models.gd`, bỏ qua mã đã có GLB). Đặt tệp vào thư mục không đổi `approved_assets` trong GameData.
