# Art Brief cho bản Alpha

Danh sách tối thiểu để thay hình khối dựng bằng code: **6 công trình, 5 Lâm long, 12 âm hiệu ứng**. Có thể gửi nguyên trang này cho họa sĩ 3D hoặc người làm âm thanh.

Số liệu lấy từ GameData, [Art bible](GDD-2.0/02-World-Art-Audio/ART_BIBLE.md) và [Technical Art](GDD-2.0/02-World-Art-Audio/TECH_ART_UNITY.md). Trang này không thay các nguồn đó và chưa phải phê duyệt art.

## 1. Phong cách

- Hoạt hình ấm, sáng, hơi chibi. Khối to, tròn cạnh, ít chi tiết nhỏ. Nhìn bóng đen từ xa vẫn nhận ra.
- Màu pastel ấm trên nền cỏ `#AECB70`. Tránh nhựa bóng, xanh lạnh, viền đen, màu xanh chanh.
- Tách khối bằng độ sáng và bóng mềm, không kẻ đường viền.
- Camera cố định: nghiêng 50°, xoay 45°, FOV 20°. Mái và lưng rồng là phần được nhìn nhiều nhất, dồn chi tiết vào đó.
- Vẽ màu trong sRGB. Unity chạy Linear, nên duyệt màu trong phòng duyệt chứ không duyệt trên Blender hoặc Photoshop.

## 2. Yêu cầu chung của tệp 3D

| Mục | Yêu cầu |
|---|---|
| Tệp | FBX, 1 đơn vị = 1 m, +Y lên, +Z là mặt trước, đã áp transform (scale 1, không xoay) |
| Texture | Tối đa 1024 × 1024, PNG sRGB 8 bit, để rời, không nhúng trong FBX. Unity tự nén ASTC cho Android |
| Vật liệu | Tối đa 2 mỗi model. Nên dùng chung một atlas cho 6 công trình và một atlas cho 5 rồng. Không dùng chung atlas giữa nhà và rồng |
| LOD | Đủ 3 mức, đặt tên mesh `_LOD0`, `_LOD1`, `_LOD2`, mức sau phải nhẹ hơn mức trước |
| Không đặt trong tệp | Collider, Rigidbody, đèn, camera, script |

## 3. Sáu công trình

Mỗi công trình tối đa **3.000 / 1.200 / 300 tam giác** (LOD0 / LOD1 / LOD2). Pivot ở giữa đáy, sát mặt đất. Mỗi bên chừa 0,25 m so với mép ô đất. Không cần animation.

| Tệp | Công trình | Ô đất | Cạnh lớn nhất | Tường | Mái | Nhận dạng |
|---|---|---|---|---|---|---|
| `BLD_001.fbx` | Nhà chính | 5 × 5 | 4,5 m | `#E8D3A8` | `#C0563B` | Nhà hai tầng nền đá, mái ngói to, ống khói, cửa vòm, cột cờ |
| `BLD_003.fbx` | Tổ rồng | 3 × 3 | 2,5 m | `#CFC4E6` | `#7E5BB5` | Vòng đá thấp, ổ rơm, trứng ở giữa |
| `BLD_004.fbx` | Nông trại | 3 × 3 | 2,5 m | `#E9DDB8` | `#9CBF4E` | Kho thóc nhỏ, ba luống cây, hàng rào thấp |
| `BLD_005.fbx` | Xưởng gỗ | 3 × 3 | 2,5 m | `#C99A67` | `#6E4A2A` | Lán mái lệch, đống gỗ tròn, gốc cây có rìu |
| `BLD_006.fbx` | Mỏ đá | 3 × 3 | 2,5 m | `#B9C1C7` | `#6F7A83` | Khối đá xám tròn cạnh, giàn gỗ, đá đã đẽo |
| `BLD_007.fbx` | Mỏ vàng | 3 × 3 | 2,5 m | `#E5D6A6` | `#D9A93A` | Cửa hầm khung gỗ, xe goòng, quặng vàng |

Màu phụ dùng chung: viền `#F4EBD3`, gỗ `#9C6B3F`, đá `#9AA3A8`, rơm `#E3C26B`, lá `#4E8C3A`, cửa sổ `#9ED4E8`.

Alpha chỉ cần một hình cho mỗi công trình. Hình theo cấp làm sau.

## 4. Năm Lâm long

Mỗi con tối đa **4.500 / 1.800 / 450 tam giác**. Bốn chân, không cánh, thân tròn và thấp. Con trưởng thành dài 1,8 m, cao khoảng 0,86 m. Đầu chiếm khoảng 24% chiều dài, đuôi 34%.

| Tệp | Loài | Màu thân | Màu phụ | Sừng | Vảy và đuôi | Dáng | Mắt |
|---|---|---|---|---|---|---|---|
| `DRG_001.fbx` | Rồng Mộc | `#6B9E52` | `#ABC76E` | Lá non | Vảy dạng lá, đuôi chồi | Thân tròn | Hổ phách |
| `DRG_002.fbx` | Rồng Rêu | `#4B7444` | `#B7C990` | Phủ rêu | Vảy sần, đuôi chổi rêu | Lưng thấp | Xanh oliu |
| `DRG_003.fbx` | Rồng Dương Xỉ | `#3C8B65` | `#9ED6AE` | Cuộn xoắn | Vảy phiến dài, đuôi lá kép | Chân thanh | Vàng lục |
| `DRG_004.fbx` | Rồng Nấm | `#856B9E` | `#E3B6CC` | Mào nấm | Vảy đốm tròn, đuôi mập | Đầu rộng | Tím |
| `DRG_005.fbx` | Rồng Cổ Thụ | `#6D6040` | `#7EA65C` | Nhánh gỗ | Vảy vỏ cây, đuôi rễ | Vai rộng | Vàng đồng |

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

WAV mono 48 kHz, 16 bit, không có khoảng lặng ở đầu. Chất liệu gỗ, lá, đá, chuông nhỏ; tránh âm điện tử. Mỗi tệp cần kèm giấy phép sử dụng. Đặt vào `Client/Assets/_Project/Audio/Sfx/`, rồi gán trong `AudioBank` theo đúng tên slot.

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

1. Thả FBX và texture vào `Client/Assets/_Project/Art/Alpha/Buildings/` hoặc `.../Dragons/`, đúng tên ở bảng trên.
2. Trong Unity, mở **Dravio → Kiểm thử → Mở phòng duyệt Art**, kéo model vào bảng Duyệt Art.
3. Xem ở cả ba mức zoom, ban ngày và ban đêm. Đổi sang "Đúng như trong tệp" để kiểm pivot.
4. Bấm **Kiểm tra**. Mục FAIL phải sửa; mục WARN do người duyệt quyết định.
5. Khi PASS, nhập tên người duyệt và bấm **Đánh dấu đưa vào Alpha**. Dấu lưu ở `Client/tools/alpha-art.json`. Sửa model, texture hoặc cài đặt nhập thì dấu hết hiệu lực.

**Đánh dấu chưa làm model hiện trong game.** Để hiện trong game, model còn phải qua quy trình skin ở [SKINS.md](../Client/SKINS.md): chép thành `model.building.BLD_00x.fbx` hoặc `model.dragon.FAM_001.fbx` và thêm dòng `approve`. Dấu này cũng không đổi `approved_assets` trong GameData.

**Giới hạn hiện tại:** game mới có một chỗ cho model của cả họ Lâm long (`model.dragon.FAM_001`), nên chưa hiện được năm hình khác nhau. Cần thêm chỗ theo từng loài trước khi giao đủ năm con.
