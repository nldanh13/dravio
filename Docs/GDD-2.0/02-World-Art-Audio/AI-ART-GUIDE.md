# Hướng dẫn sản xuất art AI không bị trùng khuôn

**Trạng thái:** đề xuất, dựa trên hướng dẫn chủ dự án gửi ngày 23/12/2026. Trang này là quy trình viết prompt và duyệt ảnh, không phải nguồn số liệu và không phê duyệt asset nào.

**Phạm vi:** 30 loài rồng gốc, 6 họ rồng, 4 NPC cốt truyện, 17 công trình.

**Khi mâu thuẫn, nguồn này thắng:** [dragon_profiles.json](../../../GameData/GCD-1.0/dragon_profiles.json) cho màu và giải phẫu từng loài, [ART_BIBLE](ART_BIBLE.md) cho nguyên tắc chung, [LORE](LORE.md) cho nhân vật, [ART-BRIEF-ALPHA](../../ART-BRIEF-ALPHA.md) cho số liệu giao tệp 3D.

---

## 0. Đối chiếu với repo

### 0.1 Vì sao cần ngay
Bộ chân dung `Skins/dravio_v2` đang dùng mắc đúng lỗi ở mục 1: cả 30 loài nhìn thẳng, cùng kiểu mắt tròn và gần như cùng khuôn mặt; các loài cùng họ khác nhau chủ yếu ở màu, sừng và chi tiết nhỏ. Rồng Nấm và Rồng Tuyết là hai con tách biệt rõ nhất. Ảnh Tổ rồng trong bộ này là nhà mái vỏ ốc, khác hẳn vòng đá và ổ rơm lộ thiên trong ART-BRIEF và mục 5.2.

### 0.2 Đã sửa so với bản gốc để khớp nguồn

| Mục | Bản gốc | Trang này |
|---|---|---|
| Tên NPC | Cả Thợ, Thầy Ký Lục, Người Gác Tháp | Cả Đẽo, Thầy Lục, Ngàn |
| Màu loài | Nhiều loài dùng mã màu nguyên tố | Thêm cột màu chuẩn từ hồ sơ loài, bỏ mã màu nguyên tố |
| `DRG_004` Rồng Nấm | Thân kem, mũ đỏ gạch | Thân tím nhạt, mũ hồng |
| `DRG_008` Rồng Sét | Tím điện, vàng chanh | Xanh chàm xám, vàng |
| `DRG_010` Rồng Hoàng Hôn | Tím mận và cam cháy; không nêu sừng, đuôi | Tím sẫm và tím hồng; sừng quặp, đuôi chẻ, cánh tam giác |
| `DRG_012` Rồng Quặng | Xanh xám, tinh thể vàng đồng bóng | Nâu xám, tinh thể xanh lục nhạt, bề mặt lì |
| `DRG_014` Rồng Sa Thạch | Đuôi chùy tròn, sắc cam đất nung | Đuôi dẹt, vàng cát và be |
| `DRG_019` Rồng Nguyệt | Cặp sừng lưỡi liềm, đuôi chẻ đôi | Mào bán nguyệt, đuôi lưỡi liềm |
| `DRG_021` Rồng Gió | Đuôi én chữ V | Đuôi lông dài (đuôi chẻ thuộc `DRG_023`) |
| Họ Xà long | Chân rất nhỏ hoặc ẩn | Không chân, thêm `no legs` vào prompt |
| Đuôi Lâm long | 1/2 thân | Khoảng 1/3 chiều dài (`tail_length_ratio` 0,34) |

### 0.3 Chi tiết bản gốc thêm mà hồ sơ loài chưa có
Giữ lại làm ý tưởng concept, chưa phải đặc tả: mào lửa của `DRG_006`, vòng mây của `DRG_007`, họa tiết trăng khuyết của `DRG_010`, mang bạnh của `DRG_020`, hai ngà của `DRG_029`, cần phát sáng của `DRG_030`. Loài nào hồ sơ đã ghi sừng, mào hoặc đuôi thì vẫn phải vẽ đủ các phần đó. Mây, khói và gió xoáy nên làm bằng VFX; trong ảnh concept đừng để chúng che bóng đen.

Bản gốc chưa có thiết kế cho Giọng trong sương (chương 5). Với Bà Mây nên cân nhắc thêm chuông đò, với Thầy Lục thêm sổ gia phả, vì hai món này có trong LORE.

### 0.4 Nơi đặt tệp và cách duyệt

| Loại | Thư mục | Duyệt |
|---|---|---|
| Chân dung UI | `Client/Assets/_Project/Resources/Skins/<skin>/` | Dòng `approve` trong `skin.txt`, xem [SKINS](../../../Client/SKINS.md) |
| Model 3D | `Client/Assets/_Project/Art/Alpha/Dragons/` hoặc `.../Buildings/` | Phòng duyệt Art, xem [ART-BRIEF-ALPHA](../../ART-BRIEF-ALPHA.md) mục 6 |

- Đảo nhìn từ camera nghiêng 50°. Góc 3/4 ở mục 3 dùng cho concept và chân dung; model phải nhận ra được khi nhìn từ trên xuống, nên ưu tiên lưng, sừng, mái.
- Với mỗi ảnh, ghi tên công cụ, gói tài khoản và ngày tạo, vì [LICENSING](../../LICENSING.md) cần quyền dùng thương mại trước khi phát hành.
- `STYLE_MASTER.png` chưa được chọn. Chân dung `DRG_001` hiện có là ảnh nhìn thẳng nên không nên dùng làm ảnh gốc. ART_BIBLE mục 7 yêu cầu chọn từ 3 concept Rồng Mộc.

---
## 1. Tại sao Art tạo bằng AI hay bị "y chang nhau"?

Khi dùng AI tạo hình ảnh game (Midjourney, Flux, GPT Image, Gemini Imagen, Tripo/Meshy cho 3D), có **4 nguyên nhân gốc** khiến 30 con rồng hoặc 17 công trình trông như cùng một khuôn chỉ đổi màu:

1. **Hội chứng "khuôn mặt trung bình" (Mode Collapse / AI Same-Face):** Từ khóa *"cute chibi dragon"* trong dữ liệu huấn luyện luôn kéo về một mẫu duy nhất: đầu tròn to, mắt đen tròn, mõm ngắn, hai sừng nhỏ, ngồi chồm hỗm cười nhìn thẳng. Nếu chỉ đổi *"wood"* thành *"water"* hay *"fire"*, AI giữ nguyên khung xương đó và chỉ tô lại màu da.
2. **Hội chứng "ảnh thẻ" (Mugshot Pose):** Khi không chỉ định góc quay và trạng thái cảm xúc, AI mặc định đặt nhân vật nhìn thẳng trực diện vào camera và mỉm cười. 30 chân dung cùng 1 góc mặt sẽ gây cảm giác nhân bản công nghiệp.
3. **Thiếu "Mỏ neo giải phẫu" (Animal Anchor):** AI hiểu rất rõ sự khác biệt giữa *tê giác*, *chim ưng*, *rái cá* và *chồn sương*, nhưng lại không hiểu rõ khái niệm trừu tượng như *"Thạch long"* hay *"Xà long"*. Không neo vào động vật thật, mọi loài rồng sẽ hội tụ về cùng một dáng thằn lằn chibi.
4. **Lẫn lộn giữa "Khóa phong cách" và "Khóa nội dung":** Nhiều người dùng lại nguyên 1 prompt cũ rồi chỉ sửa 2–3 chữ để giữ cùng style game. Cách này vô tình khóa luôn cả hình khối, tư thế và bố cục của ảnh cũ.

**Nguyên tắc vàng để phá vỡ trùng khuôn:**

> **Phong cách (Style) phải giống nhau 100% trên toàn game — nhưng Hình khối (Silhouette), Tỉ lệ (Proportion) và Tư thế (Pose) phải khác nhau tuyệt đối giữa từng họ và từng loài.**

---

## 2. Kiến trúc Prompt 4 Lớp (Style Lock vs. Identity Unlock)

Mọi prompt tạo concept 2D hoặc chân dung UI trong Dravio phải chia tách rõ thành **4 khối độc lập**. Chỉ giữ cố định **Khối 1** và **Khối 4**; bắt buộc viết mới hoàn toàn **Khối 2** và **Khối 3** cho từng asset.

| Lớp | Vai trò | Quy tắc chỉnh sửa |
| --- | --- | --- |
| **Lớp 1: Style Lock** | Khóa chất liệu, ánh sáng, bảng màu ấm, góc camera game | **Cố định 100%** cho mọi asset trong Dravio |
| **Lớp 2: Family Anatomy** | Khóa khung xương, tỉ lệ đầu–thân–chân, mỏ neo động vật | **Cố định theo họ** (`FAM_001`–`FAM_006`), khác hoàn toàn giữa 6 họ |
| **Lớp 3: Species Identity** | Khóa đặc trưng nhận diện riêng (sừng, bờm, vảy, đuôi, vật thể phụ, màu sắc) + góc mặt & biểu cảm | **Độc bản 100%** cho từng loài (`DRG_001`–`DRG_030`), công trình, NPC |
| **Lớp 4: Technical Cleanliness** | Ép nền sạch, không chữ, không viền thừa, dễ tách nền/đưa sang 3D | **Cố định 100%** |

### Mẫu Khối 1 — Master Style Lock (Dùng chung toàn dự án Dravio)

```text
Stylized 3D storybook game asset for a warm cozy island-building mobile game,
hand-painted matte clay and soft woodcraft texture, chunky readable shapes with low micro-noise,
warm afternoon sunlit key light with soft turquoise sky bounce light, gentle ambient occlusion,
clean silhouette readable at small mobile screen size, appealing non-violent 12+ aesthetic.
```

### Mẫu Khối 4 — Technical Cleanliness & Negative Guardrails

```text
Isolated single subject centered on a clean solid flat cream background (#FBF5E6),
full body visible with clear ground contact shadow, no text, no watermark, no UI frame,
no extra background clutter, no floating magic particles obscuring silhouette.

AVOID: generic chibi lizard face, front-facing mugshot grin, hyper-realistic scales,
photorealistic fur, noisy tiny details, dark gritty horror tone, neon glow, metallic chrome,
multiple characters, cropped limbs.
```

---

## 3. Ma trận Khóa Hình khối cho 6 Họ Rồng (`FAM_001`–`FAM_006`)

Theo `ART_BIBLE.md` §2 và `families.json`, toàn bộ 30 loài rồng dùng chung **6 rig** và phải phân biệt được ngay bằng bóng đen (silhouette) ở mức zoom xa nhất. Dưới đây là bộ **Lớp 2 (Family Anatomy)** bắt buộc phải ghép vào prompt theo đúng họ:

| Họ & Rig | Khối chủ đạo | Mỏ neo động vật thật | Tỉ lệ & Tư thế bắt buộc | Góc quay & Biểu cảm chuẩn |
| --- | --- | --- | --- | --- |
| **FAM_001 — Lâm long** (`quadruped_wingless`) | Tròn, thấp, chắc nịch | **Chó Corgi / Gấu trúc đỏ** | 4 chân ngắn không cánh, bụng tròn, đuôi rậm khoảng 1/3 chiều dài, chiều dài sinh học nhỏ (1,8 m) | Góc 3/4 hướng phải, đầu hơi nghiêng thân thiện, miệng mỉm cười ấm áp |
| **FAM_002 — Dực long** (`quadruped_winged`) | Tam giác nhọn vươn lên | **Chim ưng / Dơi ăn quả** | 4 chân mảnh, vai cao, đôi cánh màng lớn gấp gọn như áo choàng, mõm nhọn, cổ vươn (3,2 m) | Góc 3/4 nhìn chéo lên, một cánh hơi hé mở, mắt xếch lanh lợi tò mò |
| **FAM_003 — Thạch long** (`heavy_quadruped`) | Khối vuông nặng vững chãi | **Tê giác / Rùa núi cổ** | Đầu vuông hàm dưới dày, lưng phẳng rộng như tảng đá, 4 chân trụ to gấp đôi họ khác (5,5 m) | Góc 3/4 thấp nhìn hơi chếch lên (low angle) tạo cảm giác nặng, mắt lim dim điềm tĩnh |
| **FAM_004 — Xà long** (`serpentine`) | Đường cong chữ S uyển chuyển | **Chồn sương / Rắn nước** | Thân dài mảnh không cánh, cổ dài uốn lượn, không chân, mào lưng dài (4,2 m) | Thân cuộn chữ S, đầu quay lại nhìn qua vai, mắt hẹp sâu lắng bí ẩn |
| **FAM_005 — Vũ long** (`feathered_biped`) | Giọt nước đứng thẳng | **Chim sẻ mập / Gà lôi** | Đứng 2 chân thon, ngực tròn đầy, cổ xù lông vũ dày như khăn quàng, cánh ngắn ôm thân, đuôi quạt (2,1 m) | Góc 3/4 hơi ưỡn ngực, một chân nhấc nhẹ, mắt tròn sáng vui vẻ kiêu hãnh |
| **FAM_006 — Hải long** (`aquatic_quadruped`) | Thuôn mượt giọt nước nằm ngang | **Rái cá / Hải cẩu** | 4 chân có màng bơi, thân trơn mượt thuôn dài, tai dạng vây quạt, đuôi dẹt như mái chèo (3,5 m) | Thân hơi cong như đang trườn trên mặt nước, đầu ngẩng nhẹ, nét mặt hiền hậu điềm đạm |

### Đoạn Prompt Lớp 2 sẵn sàng copy-paste cho từng họ

* **FAM_001 (Lâm long):** `Stocky low-slung quadruped wingless dragon with corgi-and-red-panda proportions, short sturdy legs, rounded belly, zero wings, compact 1.8m body, three-quarter view facing right, warm friendly tilted head.`
* **FAM_002 (Dực long):** `Agile triangular-silhouette winged quadruped dragon with falcon-and-fruit-bat proportions, high shoulders, large leathery wings folded like a cloak, pointed snout, alert tilted eyes, dynamic three-quarter pose with one wing slightly raised.`
* **FAM_003 (Thạch long):** `Massive blocky heavy-quadruped dragon with rhinoceros-and-tortoise proportions, broad flat armored back, heavy square lower jaw, thick pillar-like legs, grounded weighty stance, calm half-closed stoic eyes.`
* **FAM_004 (Xà long):** `Slender S-curved serpentine dragon with ferret-and-sea-serpent proportions, long sinuous neck and ribbon-like body, no legs, no wings, flowing dorsal crest, coiled S-curve pose looking gracefully over its shoulder, serene mysterious narrow eyes.`
* **FAM_005 (Vũ long):** `Upright teardrop-silhouette feathered biped dragon with plump songbird-and-pheasant proportions, standing on two nimble bird-like legs, fluffy layered feather collar around neck, fan-shaped tail, proud chest-out three-quarter stance.`
* **FAM_006 (Hải long):** `Sleek horizontal streamlined aquatic quadruped dragon with otter-and-seal proportions, smooth hydrodynamic torso, webbed paws, wide fan-like ear fins, flat paddle-shaped tail, gentle curving swimming-ready stance, calm wise expression.`

---

## 4. Bảng Khóa Bản Sắc Riêng cho 30 Loài Rồng (`DRG_001`–`DRG_030`)

Khác biệt giữa 6 họ giải quyết được 60% vấn đề. 40% còn lại là **5 loài trong cùng 1 họ không được giống nhau chỉ vì khác màu**. Nguyên tắc: mỗi loài trong cùng 1 họ phải có **1 cấu trúc hình khối phụ (Secondary Silhouette)** ở vùng đầu/lưng/đuôi và **1 chất liệu bề mặt** hoàn toàn khác 4 loài anh em.

### Họ 1: Lâm long (`FAM_001` — 4 chân không cánh, dáng tròn thấp)

| ID | Tên loài | Hình khối phụ độc bản (Đầu / Lưng / Đuôi) | Chất liệu & sắc độ | Màu chuẩn (thân / phụ) |
| --- | --- | --- | --- | --- |
| `DRG_001` | **Rồng Mộc** | Cặp sừng nhánh cây chia chạc có 2 lá non; đuôi chóp lá lớn | Da xanh lá non mịn, sừng nâu gỗ ấm | `#6B9E52` / `#ABC76E` |
| `DRG_002` | **Rồng Rêu** | Bờm rêu dày xù phủ kín cổ và lưng như áo len; tai cụp tròn | Vảy mềm phủ rêu xanh đậm điểm chấm hoa trắng li ti | `#4B7444` / `#B7C990` |
| `DRG_003` | **Rồng Dương Xỉ** | Chùm lá dương xỉ cuộn xoắn ốc (fiddlehead) mọc dọc sống lưng và đỉnh đầu | Xanh ngọc lục bảo pha vàng chanh, bề mặt gân lá rõ | `#3C8B65` / `#9ED6AE` |
| `DRG_004` | **Rồng Nấm** | Mũ nấm tròn to đội lệch trên đầu và 3 tán nấm nhỏ trên vai; không có sừng | Thân tím nhạt, mũ nấm hồng chấm bi kem | `#856B9E` / `#E3B6CC` |
| `DRG_005` | **Rồng Cổ Thụ** | Gạc lớn nhiều nhánh như hươu già, râu rễ cây rủ dưới cằm, vỏ cây nứt ở vai | Nâu vỏ sồi đậm, khe nứt ánh xanh lục nhạt | `#6D6040` / `#7EA65C` |

### Họ 2: Dực long (`FAM_002` — 4 chân có cánh, dáng tam giác)

| ID | Tên loài | Hình khối phụ độc bản (Đầu / Cánh / Đuôi) | Chất liệu & sắc độ | Màu chuẩn (thân / phụ) |
| --- | --- | --- | --- | --- |
| `DRG_006` | **Rồng Lửa** | Mào lửa cong vuốt ra sau; viền cánh hình răng cưa nhọn; chóp đuôi bó lửa | Cam đỏ, bụng vàng kem, vảy lì | `#C84E38` / `#F8B060` |
| `DRG_007` | **Rồng Mây** | Cánh bo tròn mềm phồng như đám mây tích; cổ có vòng mây xù bồng bềnh | Trắng ngà pha xanh trời nhạt, bề mặt bông mịn | `#B6CADF` / `#F3F0DF` |
| `DRG_008` | **Rồng Sét** | Sừng gãy khúc hình tia chớp; cánh góc cạnh sắc bén; đuôi hình mũi tên ziczac | Xanh chàm xám viền vàng | `#4F649C` / `#F0D04B` |
| `DRG_009` | **Rồng Bình Minh** | Mào hình vương miện tia nắng tỏa tròn sau đầu; cánh xòe rộng thanh thoát | Vàng hồng đào chuyển sắc sang vàng kem sáng | `#D8A46D` / `#F7D6AD` |
| `DRG_010` | **Rồng Hoàng Hôn** | Sừng quặp, tai dài rủ kiểu dơi lớn; đuôi chẻ; cánh tam giác tối màu có họa tiết vầng trăng khuyết | Tím sẫm pha tím hồng nhạt | `#514668` / `#B58CB5` |

### Họ 3: Thạch long (`FAM_003` — 4 chân nặng, khối vuông)

| ID | Tên loài | Hình khối phụ độc bản (Đầu / Lưng / Đuôi) | Chất liệu & sắc độ | Màu chuẩn (thân / phụ) |
| --- | --- | --- | --- | --- |
| `DRG_011` | **Rồng Đá** | Mai lưng ghép từ các tảng đá cuội tròn lớn; đầu phẳng có 1 sừng mũi ngắn | Xám đá ấm pha nâu đất, khe phủ rêu nhẹ | `#817C73` / `#C8BCA4` |
| `DRG_012` | **Rồng Quặng** | Cụm tinh thể quặng đa giác nhọn nhô bất đối xứng trên vai và dọc lưng | Đá nâu xám găm tinh thể xanh lục nhạt, bề mặt lì | `#74675A` / `#9EBCA0` |
| `DRG_013` | **Rồng Núi Lửa** | Lưng có miệng núi lửa thấp tỏa khói nhẹ; hàm dưới to có rãnh dung nham | Đá bazan than chì, đường nứt phát sáng cam ấm | `#453B3B` / `#E26838` |
| `DRG_014` | **Rồng Sa Thạch** | Giáp lưng xếp tầng ngang như vách đá sa mạc bị gió bào; đuôi dẹt | Vàng cát, be nhạt, vân sọc ngang | `#C8A374` / `#E4CEAA` |
| `DRG_015` | **Rồng Băng Sơn** | Khối băng sắc cạnh dựng thẳng trên vai như đỉnh núi tuyết; cằm góc cạnh | Xanh băng bán trong suốt pha trắng tuyết | `#7EA9C4` / `#E2EFF7` |

### Họ 4: Xà long (`FAM_004` — Thân rắn chữ S, không cánh)

| ID | Tên loài | Hình khối phụ độc bản (Đầu / Mào / Đuôi) | Chất liệu & sắc độ | Màu chuẩn (thân / phụ) |
| --- | --- | --- | --- | --- |
| `DRG_016` | **Rồng Dòng Sông** | Râu dài hai bên mép uốn lượn; vây lưng liền mảnh gợn sóng từ cổ tới đuôi | Xanh lam sông nước, bụng ngọc bích nhạt | `#3B91A2` / `#A6D4CB` |
| `DRG_017` | **Rồng Lốc** | Vòng xoáy khí mỏng bao quanh cổ và đuôi; mào đầu vuốt ngược như dải lụa | Lục bạc pha trắng xám, vảy thuôn dài | `#739C98` / `#C2DEDC` |
| `DRG_018` | **Rồng Tinh Vân** | Hai dải tua dài phát sáng nhẹ rủ từ sau tai; hoa văn đốm sao dọc sống lưng | Xanh chàm đậm điểm bụi sáng vàng kem và tím nhạt | `#524F89` / `#B4A5E2` |
| `DRG_019` | **Rồng Nguyệt** | Mào bán nguyệt ôm đỉnh đầu; đuôi hình lưỡi liềm | Bạc trắng ánh lam dịu, mặt trong mào màu vàng nhạt | `#A4A9C0` / `#F1E8D0` |
| `DRG_020` | **Rồng Hắc Xà** | Cổ có mang bạnh nhẹ như rắn hổ mang (dạng stylized thân thiện); vảy xếp lớp rõ | Tím than viền hồng tím | `#393444` / `#9E688F` |

### Họ 5: Vũ long (`FAM_005` — 2 chân đứng, lông vũ, hình giọt nước)

| ID | Tên loài | Hình khối phụ độc bản (Đầu / Lông cổ / Đuôi) | Chất liệu & sắc độ | Màu chuẩn (thân / phụ) |
| --- | --- | --- | --- | --- |
| `DRG_021` | **Rồng Gió** | Ba chiếc lông mào dài vểnh ngược khí động học; đuôi lông dài thanh thoát | Lục bạc pha trắng kem, lông xếp tầng mượt | `#78AF9B` / `#D8E4C5` |
| `DRG_022` | **Rồng Tuyết** | Thân tròn đầy như chim cú tuyết; lông cổ dày trùm kín cằm; chân có lông bông | Trắng ấm pha xanh băng rất nhạt, đốm xám mềm | `#E3EAF0` / `#91B4D3` |
| `DRG_023` | **Rồng Chớp** | Lông bờm dựng xù nhọn mọi hướng như tích điện; mỏ/mõm ngắn gọn sắc nét | Vàng chanh sáng pha tím điện ở chóp cánh và đuôi | `#D8BE5C` / `#666B99` |
| `DRG_024` | **Rồng Nắng** | Xòe lông đuôi tròn to kiểu công trống; vòng lông vàng rực quanh mặt như mặt trời | Vàng mật ong, cam sáng, trắng kem ấm | `#DBA445` / `#F6DE8D` |
| `DRG_025` | **Rồng Sương** | Lông cánh và đuôi dài rủ thướt tha, mờ dần ở chóp như làn khói; dáng thanh mảnh | Xám ngọc trai, xanh sương mờ, ánh bạc dịu | `#A6AFBD` / `#DCE4EA` |

### Họ 6: Hải long (`FAM_006` — 4 chân bơi, dáng rái cá thuôn)

| ID | Tên loài | Hình khối phụ độc bản (Đầu / Vây / Đuôi) | Chất liệu & sắc độ | Màu chuẩn (thân / phụ) |
| --- | --- | --- | --- | --- |
| `DRG_026` | **Rồng Nước** | Vây tai hình giọt nước tròn mềm; cổ trơn gọn; đuôi mái chèo bo tròn đơn giản | Xanh biển, bụng trắng kem | `#4779A9` / `#89D3E2` |
| `DRG_027` | **Rồng San Hô** | Sừng nhánh san hô rẽ quạt nổi bật trên đầu và vai; chấm họa tiết cá nhiệt đới | Hồng san hô pha xanh ngọc, tương phản tươi | `#CE887D` / `#69B9AB` |
| `DRG_028` | **Rồng Sóng** | Bờm cổ cuộn tròn như đầu ngọn sóng bạc đầu; vây chân dài sắc nét | Xanh đại dương đậm pha viền trắng bọt biển | `#367E9B` / `#D0E9E9` |
| `DRG_029` | **Rồng Hàn Hải** | Dáng mập tròn kiểu hải cẩu Bắc Cực; có 2 ngà ngắn nhỏ dễ thương; lớp mỡ dày | Xanh lam xám lạnh, bụng trắng tuyết, vây băng | `#80AFC7` / `#E3F2F4` |
| `DRG_030` | **Rồng Vực Sâu** | Có 1 cần ăng-ten nhỏ đầu phát sáng vàng ấm rủ trước trán (kiểu cá lồng đèn); vây dài | Xanh đen biển sâu, chấm phát quang ngọc lam dịu | `#37465E` / `#77B5C3` |

---

## 5. Chống "Một khuôn" cho 4 NPC Chính & 17 Công trình (`BLD_001`–`BLD_017`)

### 5.1. Khóa Nhân diện 4 NPC Cốt truyện

Tuyệt đối không dùng từ khóa chung chung như *"friendly fantasy villager"*. Mỗi NPC phải khác nhau rõ ở **nhóm tuổi + dáng người + phụ kiện lớn che ít nhất 20% hình khối**:

| Nhân vật | Nhóm tuổi & Dáng người | Hình khối đặc trưng & Đạo cụ nhận diện | Bảng màu trang phục |
| --- | --- | --- | --- |
| **Bà Mây** (Lái đò) | Lớn tuổi, nhỏ nhắn, hơi gù ấm áp | Khăn choàng biển trùm hờ vai, mũ rơm rộng vành, tay xách **đèn lồng đồng cổ** | Xanh lam bạc, nâu vải thô, ánh đèn vàng ấm |
| **Cả Đẽo** (Trưởng nhóm thợ) | Trung niên, vai vuông rộng gấp đôi người thường, tay to | Râu quai nón rậm, tạp dề da dày, vác **búa gỗ đầu đá cỡ lớn** trên vai | Nâu da thuộc, cam đất, áo vải trắng xắn tay |
| **Thầy Lục** (Giữ sổ gia phả) | Cao gầy khẳng khiu, cổ hơi vươn về trước | Kính tròn trễ mũi, áo choàng dài có túi bút, ôm **chồng cuộn giấy da và ống kính** | Xanh rêu đậm, vàng giấy cổ, nâu gỗ |
| **Ngàn** (Gác đỉnh gió, cháu Bà Mây) | Dáng đứng thẳng đối xứng, điềm đạm | Mũ trùm vai kiểu áo choàng gió, cầm **gậy khắc dấu 6 dòng cổ** | Xám đá, xanh ngọc đậm, viền vàng đồng |

### 5.2. Khóa Hình khối 17 Công trình (Hero Prop Rule)

Lỗi phổ biến nhất khi AI vẽ nhà game là **mọi công trình đều biến thành một ngôi nhà mái ngói gỗ nhỏ na ná nhau**. Giải pháp: khóa **Hình dáng mái + 1 Vật thể nhận diện khổng lồ (Hero Prop)** nhìn thấy ngay cả khi zoom xa trên đảo:

| ID | Công trình | Footprint | Hình khối mái & Vật thể nhận diện khổng lồ (Hero Prop) |
| --- | --- | --- | --- |
| `BLD_001` | **Nhà chính** | 5×5 | Mái ngói đỏ cam 2 tầng rộng nhất đảo + **cờ hiệu vàng + ống khói đá + bậc tam cấp** |
| `BLD_002` | **Nhà thợ xây** | 2×2 | Lều mái gỗ mở 1 bên + **bàn cưa, chồng gỗ và chiếc búa gỗ dựng trước cửa** |
| `BLD_003` | **Tổ rồng** | 3×3 | Không có mái — **vòng đá khắc cổ bao quanh ổ rơm tròn ấm** đặt chính giữa |
| `BLD_004` | **Nông trại** | 3×3 | Nhà kho nhỏ ép góc + **70% diện tích là luống quả mọng đỏ tươi** rào gỗ thấp |
| `BLD_005` | **Xưởng gỗ** | 3×3 | Mái gỗ nghiêng không tường + **cưa vòng/bàn xẻ lớn và đống khúc gỗ xếp tầng** |
| `BLD_006` | **Mỏ đá** | 3×3 | Vòm đá xám nhô cao + **cần trục gỗ ròng rọc lớn và xe goòng chở đá** |
| `BLD_007` | **Mỏ vàng** | 3×3 | Cửa hầm đá tối + **đường ray gỗ + xe goòng đầy ắp thỏi vàng lấp lánh** |
| `BLD_008` | **Kho cơ bản** | 3×3 | Nhà kho vòm thấp cửa đôi to bản + **thùng gỗ, bao tải và mái hiên che hàng** |
| `BLD_009` | **Học viện** | 3×3 | **Mái vòm tròn xanh ngọc + kính thiên văn đồng nhô ra** (phân biệt tuyệt đối với mái tam giác) |
| `BLD_010` | **Mỏ tinh thể** | 3×3 | Khối đá nứt lộ **cụm tinh thể xanh lam phát sáng lớn** + giàn giáo gỗ |
| `BLD_011` | **Kho tinh thể** | 2×2 | Tháp lồng kính lục giác nhỏ chứa **khối tinh thể xanh lam** bên trong |
| `BLD_012` | **Tháp canh** | 2×2 | **Tháp gỗ cao mảnh** có sàn quan sát hình vuông và ngọn đuốc/chuông trên đỉnh |
| `BLD_013` | **Tháp hộ vệ** | 3×3 | **Pháo đài đá tròn chắc chắn** có vành răng cưa và viên đá ấn bảo hộ trên chóp |
| `BLD_014` | **Trạm hỗ trợ** | 3×3 | Mái lều vải trắng có **biểu tượng chiếc lá xanh + chậu thảo mộc và nồi pha thuốc** |
| `BLD_015` | **Bến viễn chinh** | 3×3 | **Cầu tàu gỗ vươn ra mặt nước** + thuyền buồm nhỏ neo sẵn và cột mốc đèn biển |
| `BLD_016` | **Chợ** | 3×3 | **Hai gian lều mái bạt sọc đỏ–kem** xếp góc chữ L + sạp hàng nhiều màu |
| `BLD_017` | **Nhà liên minh** | 3×3 | Đại sảnh mái vòng cung rộng + **hai lá cờ đuôi nheo lớn trước cổng và bàn tròn đá** |

---

## 6. Quy trình Sản xuất Thực chiến: "2 Ảnh Tham Chiếu" (Two-Reference Pipeline)

Nếu chỉ gõ chữ (Text-to-Image), AI vẫn có ~30% xác suất bị trôi phong cách hoặc lặp khuôn mặt sau 10 lần tạo. Để đạt độ ổn định thương mại, áp dụng quy trình **4 bước**:

### Bước 1: Chốt 1 "Ảnh Gốc Phong Cách" duy nhất (Style Master)

* Chọn đúng **1 ảnh Rồng Mộc (`DRG_001`)** đã ưng ý nhất về chất liệu đất sét lì, ánh sáng ấm, độ mịn cạnh và bảng màu.
* Lưu ảnh này làm `STYLE_MASTER.png`. **Mọi công trình, NPC và 29 loài rồng còn lại đều phải tham chiếu vào đúng ảnh này** để khóa phong cách — không lấy ảnh sinh ở bước sau làm mẫu cho bước kế tiếp (tránh hiện tượng "tam sao thất bản" làm trôi style).

### Bước 2: Tạo "Ảnh Khóa Hình Khối" trong 30 giây (Silhouette / Blockout Reference)

Trước khi gọi AI sinh một loài rồng hay công trình mới:

* **Cách nhanh nhất (2D):** Mở Paint / Procreate / Figma, vẽ nguệch ngoạc trong 30 giây đúng khối hình học tổng thể (ví dụ: hình vuông lưng phẳng + chân trụ cho `DRG_011` Rồng Đá; hoặc hình giọt nước đứng 2 chân + đuôi xòe cho `DRG_024` Rồng Nắng). Không cần đẹp, chỉ cần **đúng tỉ lệ và góc quay**.
* **Cách chuẩn nhất cho 3D:** Chụp màn hình chính khối **graybox / rig cơ bản** trong Blender/Unity ở góc 3/4.

### Bước 3: Sinh Concept bằng 2 đầu vào tách vai trò

Đưa đồng thời 2 ảnh vào công cụ tạo ảnh hỗ trợ tham chiếu (Midjourney `--sref` + ảnh phác thảo làm image prompt; cờ tham chiếu nhân vật khác nhau theo phiên bản, xem [tài liệu Midjourney](https://docs.midjourney.com/hc/en-us/articles/36285124473997); Flux ControlNet Depth/Canny + IP-Adapter Style, hoặc GPT/Gemini Image editing):

1. **Ảnh 1 (`blockout.png`):** Chỉ định rõ *"Tuân thủ nghiêm ngặt hình khối tổng thể, tỉ lệ đầu–thân–chân và tư thế của ảnh phác thảo này."*
2. **Ảnh 2 (`STYLE_MASTER.png`):** Chỉ định rõ *"Chỉ áp dụng chất liệu bề mặt lì hand-painted, ánh sáng nắng ấm và phong cách đồ họa của ảnh mẫu này; không sao chép hình dáng hay khuôn mặt của nhân vật trong ảnh mẫu."*
3. **Prompt chữ:** Ghép `Lớp 1 + Lớp 2 (theo họ) + Lớp 3 (theo loài) + Lớp 4`.

### Bước 4: Chuẩn hóa từ Concept 2D sang Model 3D (Giữ đúng ngân sách Dravio)

Khi dùng công cụ Image-to-3D (Meshy, Tripo3D, Rodin) từ ảnh 2D đã duyệt:

* Sinh trước **ảnh Turnaround (mặt trước + mặt ngang + mặt 3/4)** ở tư thế trung tính (A-pose / đứng tự nhiên 4 chân) để AI 3D không bị méo mặt sau.
* Đưa mesh thô vào Blender để **Retopo & Decimate** về đúng ngân sách `ART_BIBLE.md` §6:
  * Rồng gốc: **LOD0 ≤ 4.500** tam giác / **LOD1 ≤ 1.800** / **LOD2 ≤ 450**.
  * Công trình: **≤ 3.000 / 1.200 / 300** tam giác.
  * Texture tối đa **1024×1024 px** cho rồng và công trình (nén `ASTC 6x6` trên Android), **2048×2048 px** cho UI (nén `ASTC 4x4`, tắt Mipmap).
  * Gắn vào **1 trong 6 rig dùng chung theo họ** thay vì tự tạo rig riêng cho từng loài (tiết kiệm hàng trăm giờ animation và giữ bộ clip mở rộng hoạt động đồng bộ).

---

## 7. Quy trình Kiểm duyệt 5 Cổng (Art QA Gate)

Không xin duyệt asset nào nếu chưa vượt qua đủ **5 bài kiểm tra nhanh** dưới đây (mất tổng cộng khoảng 2 phút/asset):

| Cổng | Cách kiểm tra | Tiêu chuẩn ĐẠT | Xử lý khi LOẠI |
| --- | --- | --- | --- |
| **1. Đổ đen 64×64 px (Silhouette Test)** | Tô đen 100% nhân vật/công trình trên nền trắng, thu nhỏ còn **64×64 px** và đặt cạnh các loài cùng họ. Với model 3D, chụp thêm ở góc camera đảo 50° | Nhận ra ngay **họ nào** và **loài nào** trong < 1 giây chỉ nhờ đường viền ngoài | Phóng to chi tiết hình khối phụ (sừng, nấm, mai đá, đuôi, cánh) lên 130–150% rồi sinh lại |
| **2. Kiểm tra sắc độ xám (Grayscale Value)** | Chuyển toàn bộ ảnh sang đen trắng (Desaturate 100%) | Vùng **đầu/mặt** phải sáng hoặc tương phản rõ nhất so với thân; không bị bệt thành một khối xám đều | Điều chỉnh lại độ sáng/tối giữa đầu, lưng và bụng; tăng sáng vùng mặt |
| **3. Kiểm tra mù màu đỏ–lục** | Xem qua bộ lọc Deuteranopia / Protanopia (Photoshop/Figma) | Vẫn phân biệt được loài và nguyên tố nhờ **hình khối + hoa văn + biểu tượng hình học**, không dựa hoàn toàn vào màu xanh/đỏ | Bổ sung hoa văn tương phản sáng–tối hoặc chi tiết vật lý đặc trưng của nguyên tố |
| **4. Kiểm tra "Đứng chung trên đảo"** | Dán thử ảnh mới lên đúng ảnh chụp màn hình hòn đảo hiện tại ở mức zoom xa và zoom gần | Không bị lạc tông (quá tối, quá bóng nhựa, quá sắc nét kiểu 2D anime giữa nền 3D đất sét ấm) | Chỉnh lại màu trong sRGB hoặc chạy lại 1 lượt Style Transfer nhẹ bằng `STYLE_MASTER.png` |
| **5. Kiểm tra kỹ thuật Unity (`ART_BIBLE.md` §6)** | Kiểm tra `.meta` bằng `node Client/tools/check-asset-imports.mjs`; kiểm hồ sơ màu trong phần mềm xuất ảnh; ảnh skin chạy thêm `node Client/tools/check-skins.mjs` | Xuất đúng **sRGB IEC61966-2.1 (8-bit)** (không dùng Display P3); tắt **Read/Write**; đúng thư mục ở mục 0.4 | Xuất lại chuẩn sRGB và chạy lại kiểm tra tự động trước khi commit |

---

## 8. Thứ tự ưu tiên triển khai cho P1 Alpha

Để tối ưu công sức thay vì làm dàn trải cả 30 loài ngay lập tức, nên áp dụng quy trình trên theo **3 đợt cuốn chiếu**:

1. **Đợt 1 — Khóa tiêu chuẩn (Vertical Slice Art):** Chốt `STYLE_MASTER.png` trên **Rồng Mộc (`DRG_001`)** + làm đủ **6 con đại diện cho 6 họ** (`DRG_001` Rồng Mộc, `DRG_006` Rồng Lửa, `DRG_011` Rồng Đá, `DRG_016` Rồng Dòng Sông, `DRG_021` Rồng Gió, `DRG_026` Rồng Nước) + **Nhà chính (`BLD_001`)**. Đặt cả 6 con cạnh nhau chạy Silhouette Test để chắc chắn 6 họ tách biệt tuyệt đối.
2. **Đợt 2 — Bộ lõi Tân thủ & 7 ngày đầu:** Hoàn thiện 4 công trình thấy nhiều nhất (`BLD_003` Tổ rồng, `BLD_004` Nông trại, `BLD_006` Mỏ đá, `BLD_007` Mỏ vàng) + chân dung **4 NPC cốt truyện** (Bà Mây, Cả Đẽo, Thầy Lục, Ngàn).
3. **Đợt 3 — Mở rộng hàng loạt:** Nhân bản quy trình 2 Ảnh Tham chiếu cho 24 loài rồng và 12 công trình còn lại theo đúng bảng ở Mục 4 và Mục 5.
