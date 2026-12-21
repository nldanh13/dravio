# Art bible — định hướng mỹ thuật

**Trạng thái:** đề xuất, cần duyệt bằng concept art thật. Khớp MASTER §5 (3D stylized, gọn, rồng không to lên khi tiến hóa) và ràng buộc kỹ thuật trong `art_assets.json`, D21.

## 1. Tinh thần
**Ấm áp, sáng, dễ đọc trên màn hình nhỏ.** Tỷ lệ hơi thu gọn (chibi nhẹ), hình khối to rõ, ít chi tiết nhỏ. Người chơi phải nhận ra họ rồng chỉ bằng bóng đen (silhouette) ở mức zoom xa nhất.

## 2. Hình khối theo họ
| Họ | Rig | Khối chủ đạo | Đặc điểm nhận dạng | Chiều dài sinh học trưởng thành |
|---|---|---|---|---|
| Lâm long | 4 chân không cánh | Tròn, thấp | Sừng lá, vảy gỗ | Nhỏ, 1,8 m |
| Dực long | 4 chân có cánh | Tam giác nhọn | Cánh màng, sừng ngắn | Vừa, 3,2 m |
| Thạch long | 4 chân nặng | Khối vuông | Giáp đá, chân trụ | Lớn, 5,5 m |
| Xà long | Thân rắn | Đường cong chữ S | Thân dài, mào | Vừa, 4,2 m |
| Vũ long | Lông vũ, 2 chân | Giọt nước đứng | Lông vũ, hai chân | Nhỏ, 2,1 m |
| Hải long | 4 chân dưới nước | Thuôn dài | Vây, đuôi chèo | Vừa, 3,5 m |

Tỷ lệ theo giai đoạn tuổi: 35% / 65% / 100% / 100% (`families.json`). Tiến hóa đổi chi tiết (sừng, giáp, hoa văn, màu) nhưng giữ nguyên khung xương và kích thước (D08.13).

## 3. Màu theo nguyên tố
Hồ sơ giải phẫu, màu, hành vi và âm thanh của từng loài: `GameData/GCD-1.0/dragon_profiles.json` (GCD 1.2). Art bible đặt nguyên tắc chung; hồ sơ loài là chi tiết.

Màu loài base/accent là nguồn chính; không áp quota 60% thân theo nguyên tố. Nguyên tố chủ đạo có icon cạnh thanh HP và vòng chân, nguyên tố phụ hiển thị ở hồ sơ/tooltip và VFX kỹ năng. Không phụ thuộc màu đơn độc. Mỗi màu phải phân biệt được với người mù màu đỏ–lục: kèm biểu tượng hình học riêng cho từng nguyên tố (D21 trợ năng).

| Nguyên tố | Màu chủ (đề xuất) | Màu phụ | Biểu tượng |
|---|---|---|---|
| Hỏa | Cam đỏ #E8572A | Vàng #F5B841 | Ngọn lửa |
| Mộc | Lục lá #5BA84A | Nâu gỗ #8A5A3B | Chiếc lá |
| Thổ | Nâu đất #A0703F | Be #D9C29A | Hình thoi |
| Lôi | Tím điện #8A5CF5 | Vàng chanh #E6F04A | Tia sét |
| Thủy | Xanh biển #2E86DE | Ngọc #4FD1C5 | Giọt nước |
| Băng | Xanh băng #9ED8F0 | Trắng #F4FAFF | Bông tuyết |
| Phong | Lục bạc #7FD3A6 | Trắng xám #DDE7E2 | Xoáy |
| Quang | Vàng kem #FFE08A | Trắng ấm #FFF6DC | Vầng sáng |
| Ám | Tím than #3B2F5C | Hồng tím #B05FA8 | Trăng khuyết |

Mã màu là điểm xuất phát; chốt lại sau khi kiểm tra tương phản trên nền đảo ban ngày và ban đêm. **Màu từng loài** (base, accent) đã có trong `dragon_profiles.json` và thắng bảng này; bảng nguyên tố là nguồn chuẩn cho biểu tượng, vòng chân, VFX và UI. Mỹ phẩm không được che cue nguyên tố; kiểm tra 5v5, zoom xa và mù màu.

## 4. Đảo và môi trường
- Nền cỏ ấm, nước biển trong, đá tròn cạnh. Ánh sáng chu kỳ ngày đêm 120 phút; đêm là xanh lam dịu, không tối đen.
- Công trình: mái to, đường viền rõ, mỗi cấp thêm chi tiết nhỏ chứ không đổi hẳn hình. Footprint đúng lưới (nhà chính 5×5).
- Không thời tiết nặng ngoài ngày đêm và sóng (MASTER §5).

## 5. Giao diện
- Phong cách "gỗ và giấy cổ" nhẹ, góc bo tròn, ít viền trang trí để chữ dễ đọc.
- Chữ: font hỗ trợ đủ dấu tiếng Việt và giấy phép nhúng app (D21-Interface-Detail).
- Biểu tượng tài nguyên: 6 màu và hình khác nhau rõ (vàng, thức ăn, gỗ, đá, tinh thể, kim cương).
- Tương phản theo D21: chữ thường 4,5:1, chữ lớn và biểu tượng 3:1.

## 6. Ràng buộc kỹ thuật (từ GCD)
| Loại asset | Số lượng | Ngân sách |
|---|---|---|
| Rồng gốc | 30 | LOD 4.500 / 1.800 / 450 tam giác, texture tối đa 1024 px, 25 định nghĩa cơ sở + 49 clip keyframe mở rộng; 78 brief dẫn xuất (không cộng như clip độc lập), chỉ clip tương thích rig/phase; xem [AN](../07-Animation/README.md) |
| Biến thể tiến hóa | 210 | Dùng lại rig và animation của loài; chỉ đổi mesh phụ, texture, VFX |
| Công trình | 17 | Theo `art_assets.json` |
| Địch | 25 | Theo `art_assets.json` |
| Trang trí | 30 | Theo `art_assets.json` |

Chia sẻ rig theo họ (6 rig), chia sẻ material, atlas texture để giảm draw call (D21 hiệu năng).

### 6.1 Không gian màu (chốt 21/12/2026)
- Dự án dùng **Linear Color Space** (`Client/ProjectSettings/ProjectSettings.asset`, `m_ActiveColorSpace: 1`). Ánh sáng, sương, lửa và hạt hòa trộn đúng vật lý hơn. `minSdk 26` (Android 8) nên mọi máy mục tiêu có OpenGL ES 3 hoặc Vulkan; không hỗ trợ GLES 2.
- Màu trong JSON, palette skin và màu đỉnh (vertex color) vẫn viết theo **sRGB** như trên Photoshop. Shader tự đổi sang linear một lần (`#ifndef UNITY_COLORSPACE_GAMMA … GammaToLinearSpace`). Không đổi `color.linear` trong C# cho mesh dùng shader Dravio, nếu không sẽ đổi hai lần. Mesh dùng `Sprites/Default` thì phải tự đổi trong C# (xem `CourierTrail.cs`).
- Xuất ảnh từ Photoshop/Blender: hồ sơ **sRGB IEC61966-2.1**, 8 bit mỗi kênh, nhúng profile. Không xuất Display P3 hoặc Adobe RGB; nếu vẽ trên Mac/iPad dải P3 thì bật soft-proof sRGB khi vẽ màu lửa/băng.
- Texture màu (albedo, UI, icon) để `sRGB` bật; mask, normal map, dữ liệu noise để `sRGB` tắt.
- Duyệt màu cuối cùng trên **máy Android thật** (ít nhất một máy LCD tầm thấp và một máy OLED), không duyệt chỉ trên màn hình thiết kế. Khi đổi không gian màu, UI bán trong suốt có thể sáng hơn một chút vì trộn alpha trong linear; kiểm lại overlay, bóng và thanh tiến trình.

### 6.2 Chuẩn nhập asset tự động
`Client/Assets/_Project/Editor/DravioAssetImportRules.cs` ép chuẩn ngay lúc nhập, luật nằm trong `Client/tools/asset-import-rules.json`, CI kiểm lại `.meta` bằng `node Client/tools/check-asset-imports.mjs`.

| Nhóm (theo thư mục) | Trần cỡ | Mipmap | Android | Ghi chú |
|---|---|---|---|---|
| `/UI/` | 2048 | Tắt | ASTC 4x4 | Ép kiểu Sprite |
| `/Dragons/` | 1024 | Bật | ASTC 6x6 | Khớp trần texture rồng ở bảng trên |
| Còn lại | 2048 | Bật | ASTC 6x6 | Sprite/GUI luôn tắt mipmap |
| `Resources/Skins/` | Ảnh gốc ≤ 1024 px | Tắt | Không nén | Do `SkinTextureImporter` quản lý |

- Mọi ảnh tắt **Read/Write**. Ảnh cần đọc pixel lúc chạy phải đặt trong thư mục `ReadWrite/`.
- Ảnh gốc lớn hơn 4096 px bị báo lỗi khi nhập và trong CI.
- Âm thanh: `/Music/` và `/Ambience/` dùng **Streaming** (Vorbis 0,5, nạp nền); còn lại là hiệu ứng, **Compressed In Memory** (Vorbis 0,6).
- Skin UI hiện để không nén (89 ảnh, khoảng 23,5 MB RGBA32 nếu nạp hết). Nên thử ASTC 4x4 cho icon và chân dung khi có thời gian kiểm 9-slice trên máy thật.

## 7. Quy trình duyệt
1. Moodboard và 3 concept phong cách cho Rồng Mộc. Chọn một.
2. Turnaround 6 họ ở giai đoạn trưởng thành, kiểm tra silhouette ở zoom xa.
3. Bảng màu 9 nguyên tố trên một loài mẫu, kiểm tra mù màu.
4. Một cảnh đảo mẫu chạy trên máy hạng thấp (D21) trước khi sản xuất hàng loạt.

## 8. Âm thanh
Định hướng âm thanh nằm trong [D22](D22-Audio.md): âm thanh phục vụ đảo sống động và chiến đấu dễ đọc, tắt tiếng vẫn chơi được. Nhạc nên dùng nhạc cụ mộc, nhẹ, có thể gợi chất liệu Việt (sáo trúc, đàn tranh) ở mức tinh tế.

## 9. Tỷ lệ hiển thị thử nghiệm (FEASIBILITY_V1)
Giữ adult_length_m, stage_scale, size class sinh học; không đổi chi phí, stat hay hitbox server. Chuẩn hóa mesh trưởng thành theo reference visual extent (không nhân tỷ lệ này thêm vào chiều dài sinh học), đảo Lâm/Dực/Thạch/Xà/Vũ/Hải = 1/1,25/1,65/1,40/1,05/1,30; chiến đấu = 1/1,15/1,40/1,25/1,05/1,20. Đo projected extent theo camera, không chỉ transform scale; navigation/selection/bounds độc lập, fit ô và slot. Các tỷ lệ là ứng viên, chưa render/đo máy. Xem [FEASIBILITY_V1](../00-Product/FEASIBILITY-V1.md).

## Âm thanh đồng bộ mỹ thuật
Licensed asset-first theo D22 và [QUALITY_GATE_V2](../00-Product/QUALITY-GATE-V2.md): chất liệu mộc, tự nhiên, ít âm điện tử; cue dễ đọc, tắt tiếng vẫn chơi được. Nghe thử trên loa máy thấp và tai nghe trước duyệt. Không có asset audio mới trong PR này.
