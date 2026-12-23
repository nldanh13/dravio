# UX05 — Hệ thống thiết kế

**Thuộc [khung UX/UI](README.md).** Token và thư viện thành phần dùng chung cho mọi màn. Màu nguyên tố lấy từ [ART_BIBLE §3](../02-World-Art-Audio/ART_BIBLE.md#3-màu-theo-nguyên-tố); con số kích thước và tương phản lấy từ [D21-Interface-Detail](../03-Tech/D21-Interface-Detail.md) và `ux_specs.json`. Mọi mã màu là **[Đề xuất]**; chốt sau khi thử trên nền đảo ngày/đêm (D21.50).

---

## 1. Token

Tên token theo dạng `nhóm.vai_trò.biến_thể`. Khi dựng, token gom về một chỗ (ví dụ một bảng theme); không gõ mã màu trực tiếp vào từng màn.

### 1.1 Màu nền và chữ (giao diện tối trên cảnh đảo)

| Token | Mã | Dùng cho | Tương phản đo được |
|---|---|---|---|
| `color.bg.panel` | `#1E2A33` (alpha 0,92) | Nền panel, màn toàn phần | — |
| `color.bg.raised` | `#2B3A46` | Thẻ, ô danh sách trên panel | — |
| `color.bg.scrim` | `#141C22` (alpha 0,55) | Nền mờ sau hộp thoại, lớp hướng dẫn | — |
| `color.text.primary` | `#F4F1E8` | Chữ chính | 12,96:1 trên panel; 10,35:1 trên thẻ |
| `color.text.secondary` | `#B8C2C9` | Chữ phụ, nhãn | 8,09:1 |
| `color.text.tertiary` | `#8A96A0` | Chú thích, đơn vị (không dùng cho thông tin quyết định) | 4,85:1 trên panel |
| `color.text.disabled` | `#8A96A0` | Chữ trên nút khóa | 3,87:1 trên thẻ (đạt 3:1 cho phần tử khóa) |
| `color.brand.primary` | `#F2C94C` | Nút chính, điểm nhấn | Chữ `#1E2A33` trên nó 9,23:1 |
| `color.state.success` | `#226B44` nền / `#6FD39A` chữ | Hợp lệ, hoàn thành | 6,45:1 / 7,99:1 |
| `color.state.danger` | `#C2412D` nền / `#FF8A73` chữ | Lỗi, thiếu, không hợp lệ | 5,14:1 / 6,37:1 |
| `color.state.warning` | `#FFD166` | Banner mất mạng, sắp hết giờ | Chữ tối trên nó 10,15:1 |
| `color.state.info` | `#5BB8F5` | Thông tin, link | 6,71:1 |

**Panel vào ban đêm:** chu kỳ ngày đêm 120 phút (ART_BIBLE) làm nền đảo và biển chuyển xanh đậm, gần màu `color.bg.panel`. Khi ánh sáng cảnh ở pha chạng vạng hoặc đêm, mọi panel L2, màn L3 và hộp L4 thêm viền ngoài `stroke.panel.night`: 1 dp `#B8C2C9` alpha 0,45. Viền hiện và tắt mờ dần theo cùng thời gian chuyển ánh sáng, không chớp. Ban ngày không có viền. Chế độ tương phản cao vẫn dùng viền 2 dp như dưới đây và thắng luật này. Chấp nhận: trên ảnh chụp cảnh đêm tham chiếu, viền đạt ≥ 3:1 so với nền cảnh ngay ngoài panel; nếu không đạt, tăng alpha, không đổi màu nền panel.

Tương phản tính bằng công thức WCAG (script trong UX07 §4). Chế độ tương phản cao: nền panel alpha 1,0, chữ phụ đổi thành `color.text.primary`, viền 2 dp quanh mọi nút; mục tiêu ≥ 7:1 (D21-Detail §4).

### 1.2 Màu nguyên tố

| Nguyên tố | Màu chip | Hình | Trên panel tối |
|---|---|---|---|
| Hỏa | `#E8572A` | Ngọn lửa | Chip đặc, glyph trắng |
| Mộc | `#5BA84A` | Chiếc lá | Chip đặc |
| Thổ | `#A0703F` | Hình thoi | Chip đặc |
| Lôi | `#8A5CF5` | Tia sét | Chip đặc |
| Thủy | `#2E86DE` | Giọt nước | Chip đặc |
| Băng | `#9ED8F0` | Bông tuyết | Chip đặc, glyph tối |
| Phong | `#7FD3A6` | Xoáy | Chip đặc, glyph tối |
| Quang | `#FFE08A` | Vầng sáng | Chip đặc, glyph tối |
| Ám | `#3B2F5C` | Trăng khuyết | **Viền 2 dp `#B05FA8`** vì nền chip chỉ 1,22:1 với panel |

Nguyên tố **luôn** đi kèm hình (D21.29); chế độ mù màu thêm hoa văn nền chip. Chip tối thiểu 24 dp hiển thị, vùng chạm 48 dp nếu chạm được.

### 1.3 Tài nguyên

Sáu biểu tượng khác hình rõ (ART_BIBLE §4): Vàng (đồng xu tròn), Thức ăn (miếng thịt), Gỗ (khúc gỗ), Đá (khối đá góc cạnh), Tinh thể (lăng trụ), Kim cương (hình thoi cắt mặt). Kích thước HUD 32 dp, trong danh sách 24 dp.

### 1.4 Độ hiếm

| Độ hiếm | Viền thẻ | Nhãn chữ |
|---|---|---|
| Common | Xám `#9AA5AE` | "Phổ thông" |
| Uncommon | Lục `#6FD39A` | "Khá" |
| Rare | Lam `#5BB8F5` | "Hiếm" |
| Epic | Tím `#B48CFF` | "Sử thi" |
| Legendary | Cam `#FFB347` | "Huyền thoại" |
| Mythic | Đỏ hồng `#FF6F91` | "Thần thoại" |
| Primordial | Vàng ánh `#F2C94C` + hiệu ứng viền động (tắt khi giảm chuyển động) | "Nguyên thủy" |

Độ hiếm luôn có nhãn chữ trên thẻ chi tiết; viền màu chỉ là tín hiệu phụ. Ngoại hình theo độ hiếm trên đảo, thẻ và lúc nở (chỉ để nhìn, có hạ cấp cho máy yếu): [EMOTIONAL_REWARD_V1 §5](EMOTIONAL-REWARD-P1.md). Tên hiển thị chốt trong [LOCALIZATION](../04-Business-LiveOps/LOCALIZATION.md).

### 1.5 Chữ

Font sans-serif đủ tiếng Việt (Latin Extended Additional), một font dự phòng (D21.46). Gợi ý thử: Be Vietnam Pro hoặc Nunito (giấy phép OFL) — chốt sau khi thử dấu chồng ở 200%.

| Token | Cỡ | Độ đậm | Giãn dòng | Dùng cho |
|---|---|---|---|---|
| `type.display` | 40 sp | Bold | 1,25 | Thắng/Thua, rồng nở |
| `type.title` | 26 sp | SemiBold | 1,3 | Tiêu đề panel (22–28) |
| `type.heading` | 20 sp | SemiBold | 1,4 | Tiêu đề mục |
| `type.label` | 18 sp | Medium | 1,3 | Nhãn nút, số HUD |
| `type.body` | 16 sp | Regular | 1,5 | Mô tả, danh sách |
| `type.caption` | 12 sp | Regular | 1,4 | Đơn vị, chú thích phụ |
| `type.number` | 18 sp | Medium, số đều (tabular) | 1,2 | Đếm ngược, số dư |

Phóng chữ 100/125/150/200% áp lên mọi token trừ `type.display`. Ô chữ chịu dài hơn 30% (D21-Detail §3).

### 1.6 Khoảng cách, kích thước, bo góc

| Token | Giá trị | Ghi chú |
|---|---|---|
| `space.1…8` | 4, 8, 12, 16, 24, 32, 48, 64 dp | Lưới 4 dp |
| `size.touch.min` | 48 dp | M-01 |
| `size.touch.gap` | 8 dp | M-02 |
| `size.touch.primary` | 64 dp | Nút chính |
| `size.hud.margin` | 16 dp | Từ mép safe area |
| `size.panel.max_height` | 45% chiều cao màn | Panel ngữ cảnh |
| `size.panel.side_width` | 560 dp | Panel bên (Việc cần làm) |
| `radius.s / m / l / pill` | 6 / 12 / 20 / 999 dp | Ô nhỏ / thẻ / panel / chip |
| `stroke.focus` | 2 dp `color.brand.primary` | Viền chọn |
| `stroke.panel.night` | 1 dp `#B8C2C9` alpha 0,45 | Viền ngoài panel, màn, hộp thoại khi cảnh ở pha chạng vạng hoặc đêm (§1.1) |

### 1.7 Chuyển động

| Token | Thời gian | Easing | Dùng cho |
|---|---|---|---|
| `motion.press` | 80 ms | ease-out | Nút lún (scale 0,96) — trong 1 khung sau chạm |
| `motion.panel` | 200 ms | ease-out-cubic | Panel trượt lên (150–250 ms) |
| `motion.screen` | 250 ms | ease-in-out | Màn toàn phần (≤ 300 ms) |
| `motion.number` | 300 ms | linear | Số dư chạy |
| `motion.camera_focus` | 400 ms | ease-in-out | Bay camera, không giật |
| `motion.toast` | 150 ms vào, 2,5 giây hiện, 150 ms ra | — | Toast |

**Giảm chuyển động:** mọi chuyển động > 200 ms thành mờ dần 100 ms; tắt rung màn, chớp sáng, hạt trang trí.

### 1.8 Âm thanh và rung UI

Theo [D22-Audio](../02-World-Art-Audio/D22-Audio.md). Mỗi loại phản hồi có một âm: chạm, xác nhận, nhận thưởng, lỗi nhẹ, mở khóa. Rung 20 ms chỉ cho nhận thưởng và lỗi; tắt được; không bao giờ là tín hiệu duy nhất.

---

## 2. Thư viện thành phần

Mỗi thành phần có: kích thước, biến thể, trạng thái, luật. Trạng thái chuẩn của mọi thứ chạm được: **mặc định · nhấn · khóa · chờ · chọn** (UX06 §1).

### C-01 Nút chính
64 dp cao, rộng ≥ 160 dp, nền `color.brand.primary`, chữ `type.label` tối. Có thể kèm giá (biểu tượng + số) bên dưới nhãn. Một nút chính mỗi màn (N2). Trạng thái chờ: nhãn thay bằng vòng xoay, nút khóa (chống chạm đôi). Khóa: nền `color.bg.raised`, chữ `color.text.disabled`, **vẫn chạm được** để hiện lý do.

### C-01b Nút phụ / nút văn bản
Vùng chạm 48 dp; phần nhìn là viên kem 36 dp viền nâu nhạt 2 dp, không art bóng, chữ 14 sp, hoặc chỉ chữ. Dùng cho lọc, sắp xếp, đổi chế độ, "Xem…", "Đi tới": chỉ nút chính (C-01) mang màu nổi. Nút nguy hiểm: viền và chữ `color.state.danger`, không bao giờ là nút chính mặc định trong hộp xác nhận.

### C-01c Nút tròn HUD
Nút chính HUD 48 dp tròn, biểu tượng 32 dp + nhãn 12 sp đậm viền nâu bên dưới (nhãn nằm ngoài vùng chạm tối thiểu nhưng trong vùng chạm mở rộng).

### C-02 Nút biểu tượng
48 dp, biểu tượng 24–32 dp. Luôn có nhãn trợ năng; nhãn chữ hiện khi chạm giữ.

### C-03 Ô tài nguyên HUD
Biểu tượng 32 dp + số `type.number`. Rút gọn: < 10.000 hiện đủ có dấu chấm nhóm theo locale; ≥ 10.000 → "12,4K"; ≥ 1.000.000 → "1,2M". Không đổi màu hay thêm cảnh báo khi vượt ngưỡng bảo vệ (D11.47).

### C-04 Avatar
64 dp tròn, vòng XP quanh viền, chip cấp ở góc.

### C-05 Panel ngữ cảnh
Trượt từ dưới, cao ≤ 45% màn, bo `radius.l` trên. Đầu panel: tiêu đề `type.title` + nút đóng 48 dp bên phải. Chạm ngoài panel = đóng.

### C-06 Màn toàn phần
Thanh trên 72 dp: ← (48 dp), tiêu đề, số dư liên quan (chỉ tài nguyên màn này dùng), ×. Tab dưới thanh trên hoặc cột trái. Camera 3D phía sau tắt.

### C-07 Tab
Cao 56 dp, nhãn ≥ 18 sp; tab chọn có gạch dưới 4 dp + chữ đậm (không chỉ đổi màu). Tab khóa hiện ổ khóa, chạm nói lý do. Chấm thông báo trên tab khi có việc.

### C-08 Thẻ đối tượng (rồng, công trình, vật phẩm)
Ảnh + tên + 1–2 dòng thông tin + huy hiệu trạng thái. Viền theo độ hiếm. Thẻ khóa: ảnh xám + ổ khóa + điều kiện.

### C-09 Dòng danh sách
72 dp; biểu tượng 48 · nội dung · hành động bên phải. Danh sách dài dùng pool hàng (D21.44).

### C-10 Thanh tiến độ
Cao 12 dp; nhãn số luôn hiện ("180 / 240" hoặc "03:12"). Ba biến thể: tiến độ, chỉ số sinh học (có vạch ngưỡng 25 và 10), HP trận.

### C-11 Chỉ số sinh học
Ba hàng: No · Năng lượng · Sức khỏe; mỗi hàng: biểu tượng, thanh C-10 có vạch ngưỡng, số, chữ trạng thái ("Đói — hiệu quả 50%"). Không dự báo (D21.15).

### C-12 Hàng chờ / ô việc (pattern thống nhất D21.25)
Bốn trạng thái: **Đang chạy** (thanh + giờ xong) · **Chờ** (vị trí trong hàng) · **Bị chặn** (biểu tượng "!" + lý do + nút việc hợp lệ) · **Xong** (nút Nhận). Dùng cho thợ xây, ô ấp, nghiên cứu, tiến hóa.

### C-13 Đếm ngược
Định dạng: ≥ 1 ngày "1n 4g"; ≥ 1 giờ "4g 12p"; < 1 giờ "12:05". Cập nhật 1 lần/giây từ giờ client đã hiệu chỉnh (D21.45). Không tô đỏ khi gần hết (N6).

### C-14 Hộp xác nhận có giá
Dùng khi `confirmation_required: true`. Tiêu đề = hành động ("Tiến hóa Rồng Lửa?"), khối giá (từng tài nguyên, số dư sau khi trừ), thời gian, xác suất nếu có, dòng "Giữ nguyên/Mất đi". Nút: **[Hành động]** (chính, phải) · **Hủy** (phụ, trái). Mang `preview_id`; preview hết hạn → tải lại tại chỗ.

### C-15 Hộp xác nhận không hoàn tác
Như C-14, thêm biểu tượng cảnh báo, chữ "Không thể hoàn tác". Với xóa tài khoản và chọn bản giữ khi liên kết: cần gõ từ khóa hoặc giữ nút 3 giây.

### C-16 Thẻ thiếu tài nguyên
Hiện khi chạm nút khóa vì thiếu: "Thiếu 120 gỗ" + danh sách nguồn kiếm (công trình sản xuất, PvE, nhiệm vụ) có nút "Đi tới". Không có nút mua (DIR: chưa bán tiền thật).

### C-17 Toast
Neo trên giữa, rộng ≤ 640 dp, ≤ 2 dòng; tối đa 2 cùng lúc, toast mới đẩy cũ lên. Loại: thông tin, thành công, lỗi (biểu tượng khác nhau). Toast lỗi có thể có 1 nút việc kế tiếp.

### C-18 Thẻ phần thưởng
Lưới biểu tượng + số; > 8 mục thì cuộn. Một nút **Nhận**. Vật phẩm mới có nhãn "Mới".

### C-19 Banner
Dải mảnh 24 dp sát mép trên vùng an toàn, rộng theo chữ 12 sp, không che tab hay nội dung: mất mạng (vàng), đang đồng bộ (xanh), đã kết nối (xanh lục 2 giây).

### C-20 Bong bóng thu hoạch (trên cảnh)
Biểu tượng tài nguyên 40 dp nổi trên công trình, vùng chạm ≥ 48 dp ở mức zoom xa nhất. Chạm: bay số về HUD.

### C-21 Biểu tượng trên đầu rồng
Chỉ hiện khi có hậu quả: đói, kiệt sức, sức khỏe thấp, xong việc. Tối đa 1 biểu tượng/rồng theo ưu tiên.

### C-22 Chip nguyên tố, chip độ hiếm, huy hiệu
Theo §1.2 và §1.4. Huy hiệu số: tròn 20 dp, `color.state.danger`, chữ trắng ≥ 12 sp; "9+" khi > 9.

### C-23 Bộ chọn số lượng
Thanh trượt + nút − / + 48 dp + ô số; nút "Tối đa". Mặc định = số hợp lý nhất (ví dụ đủ no 100).

### C-24 Lớp hướng dẫn
Nền `color.bg.scrim`, lỗ sáng tròn/bo quanh đích, bàn tay chỉ động (tĩnh khi giảm chuyển động), bong bóng chữ ≤ 60 ký tự.

### C-25 Trạng thái trống
Minh họa nhỏ + 1 câu giải thích + 1 nút việc kế tiếp (nếu có). Không để màn trắng.

### C-26 Khung xương tải (skeleton)
Khối xám nhạt giữ đúng bố cục khi dữ liệu chưa về > 300 ms; không dùng vòng xoay giữa màn.
