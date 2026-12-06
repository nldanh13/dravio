# S23 · `building` — Panel công trình (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Tổng quát: [UX03 §8](../UX03-Screen-Specs.md#8-building--panel-công-trình). Phần tử: [UX08 B5](../UX08-Element-Inventory.md#b5-building-panel--w03-w20-w21). Hình: [W03](../wireframes/W03.png), [W20](../wireframes/W20.png), [W21](../wireframes/W21.png), [W65](../wireframes/W65.png). Luật: D04 và [D04-Detail](../../01-Gameplay/D04-Buildings-Detail.md), D21.11–12, D21.25, DIR.09.

---

## 1. Mục đích

Một chỗ duy nhất để xem và làm mọi việc với một công trình: thu hoạch, nâng cấp, chia thợ, gán rồng hỗ trợ, tăng tốc, hủy, chọn chuyên môn. Người chơi không phải mở màn khác cho các việc này.

---

## 2. Vào và ra

| Từ | Cách | Tab mở sẵn |
|---|---|---|
| Đảo | Chạm công trình | Thông tin |
| Việc cần làm, dòng "Thợ rảnh" | `island?focus=building:<id>` | Nâng cấp |
| Ô thợ đang chạy | Chạm ô | Thông tin, cuộn tới khối việc |
| Nhiệm vụ "Nâng X lên cấp n" | Đi tới | Nâng cấp |

Ra: ×, chạm nền đảo, Back, hoặc mở màn riêng (Tổ rồng → `hatch`, Học viện → `research`).

---

## 3. Bố cục

Panel L2, toàn rộng, cao 194 dp (45%), bo trên 20 dp.

| Vùng | x | y (từ đỉnh panel) | rộng × cao (dp) | Nội dung |
|---|---:|---:|---|---|
| Đầu panel | 22 | 16 | toàn rộng × 40 | Tên + cấp · 3 tab · × |
| Ảnh | 22 | 64 | 104 × 104 | Hình công trình |
| Khối nội dung | 144 | 64 | 420 × 110 | Theo tab |
| Khối hành động | phải 22 | 64 | 200 × 110 | Nút phụ (48) trên, nút chính (64) dưới |

Khi màn rộng hơn 16:9, khối nội dung giãn, ảnh và khối hành động giữ cỡ.

---

## 4. Tab Thông tin — nội dung theo loại công trình

| Loại | Dòng 1 | Dòng 2 | Dòng 3 |
|---|---|---|---|
| Sản xuất (nông trại, mỏ vàng, xưởng gỗ, mỏ đá, mỏ tinh thể) | Sản lượng/giờ hiện tại → cấp kế | Đệm "180 / 240" (C-10) + "Đầy lúc 14:20" | Rồng đang làm việc ở đây (nếu có) |
| Nhà chính | Cấp, mở gì ở cấp kế (3 dòng) | Mở rộng đảo (§5.2 S20) | — |
| Tổ rồng | Sức chứa đàn "12/20", ô kho trứng "4/8" | Ô ấp đang chạy | Nút "Ấp trứng" → `hatch` |
| Kho cơ bản / Kho tinh thể | Bảng ngưỡng bảo vệ ([UX09 §1.2](../UX09-Storage-Inventory.md#12-panel-kho-cơ-bản-bld_008-và-kho-tinh-thể-bld_011)) | — | — |
| Nhà thợ xây | Số thợ "2/5", thợ kế mở thế nào (D04-Detail §2.1) | — | Nút "Mở thợ 4 · ◇ 250" |
| Học viện (P2) | Ô nghiên cứu đang chạy | — | Nút "Vào Học viện" |

---

## 5. Khối việc đang chạy (khi công trình đang xây/nâng)

Thay dòng 2–3 của tab Thông tin:

~~~text
Nâng cấp lên 5 · bậc 2/2                     xong lúc 15:42 (còn 1g 12p)
███████████░░░░░░░░  58%
Thợ: [🔨][🔨][ + ]  ×1,65          Rồng hỗ trợ: [Lá Xanh +20% ⚡62]  [Đổi]
[Tăng tốc]  [Xong ◇ 28]                                 [ Hủy ] (trong ⋯)
~~~

| Phần tử | Hành vi | Luật |
|---|---|---|
| Thanh tiến độ + "xong lúc" | Giờ địa phương + thời gian còn lại; cập nhật 1 lần/giây | D21.45 |
| Ô thợ | Mỗi thợ đang ở việc này một ô; ô "+" thêm thợ rảnh; chạm thợ để rút | D04-Detail §2.2; hệ số hiển thị "×1,65" |
| Rút hết thợ | Việc **tạm dừng**, giữ tiến độ; khối hiện "Tạm dừng · chưa có thợ" | D04.19 |
| Rồng hỗ trợ | Một rồng; hiện % tăng tốc và năng lượng; "Đổi" mở danh sách rồng rảnh có năng lượng | D04-Detail §2.3 |
| Công tắc "Tự đổi rồng khi mệt" | Trong menu ⋯ | D04-Detail §2.3 |
| **Xong** miễn phí | Hiện khi còn ≤ ngưỡng miễn phí (5–30 phút theo nhà chính); thành nút chính | D04-Detail §3.1 |
| **Tăng tốc** | Mở hộp chọn vật phẩm tăng tốc (1/5/15/60 phút) với số lượng | D04-Detail §3.3 |
| **Xong ◇ n** | Chỉ khi còn ≤ 48 giờ; giá nội suy; luôn qua `confirm_cost` | D04-Detail §3.2, DIR.11 |
| Hủy | Trong ⋯; `confirm_irreversible` "Hoàn 50%, làm tròn xuống" | D04-Detail §3.4 |

Thao tác mới cần thêm vào `screen_actions.json`: `UI_building_assign_builder`, `UI_building_assign_dragon`, `UI_building_speedup_item`, `UI_building_finish_free`, `UI_building_finish_diamond`.

---

## 6. Tab Nâng cấp

| Phần tử | Nội dung |
|---|---|
| Bảng so sánh | 2–4 chỉ số quan trọng, cột "Cấp hiện tại" và "Cấp kế"; tăng tô lục + ▲ |
| Thanh bậc | Từ cấp 2 mỗi cấp có 2 bậc (DIR.09): "■ Bậc 1 xong · □ Bậc 2" |
| Giá bậc kế | Từng tài nguyên; thiếu thì số đỏ + ✕ + "thiếu 120" |
| Thời gian | Thời gian với số thợ sẽ dùng; nếu ≤ ngưỡng miễn phí ghi "Xong ngay" |
| Yêu cầu | "✓ Nhà chính cấp 4" hoặc "✕ Cần Nhà chính cấp 5" (chạm → nhà chính) |
| Hàng chờ | Nếu không có thợ rảnh: nút đổi thành "Xếp hàng" (đặt trước 100%, hủy hoàn 100%) |

Nút chính: "Nâng bậc {k}" · "Xếp hàng" · "Thiếu tài nguyên" (khóa, mở C-16) · "Cần nhà chính {n}" (khóa) · "Cấp tối đa" (ẩn tab).

---

## 7. Tab Chuyên môn

Ẩn tới khi nghiên cứu "Chuyên môn công trình" xong (D04-Detail §5). Hai thẻ A/B cạnh nhau (tên, hiệu ứng cấp 1 và cấp 2); thẻ đang dùng có viền vàng + "✓". Cấp 2 hiện mờ với "Mở ở thời đại IV".

| Bước | Hiện |
|---|---|
| Chọn thẻ khác | Khối giá: **20% giá nâng cấp hiện tại** của công trình (từng tài nguyên, số dư sau), thời gian **2 giờ** (thời đại II–III) hoặc **6 giờ** (IV–V), "Không cần thợ", "Chuyên môn cũ vẫn chạy tới khi đổi xong" |
| **Đổi chuyên môn** (C-01) | `confirm_cost` → [Mới] `UI_building_specialize` |
| Đang đổi | Thẻ mới có vòng tiến độ + đếm ngược; ⋯ **Hủy đổi** (hoàn theo luật hủy chung của D04: 50%) |
| Xong | Thẻ mới nhận "✓", toast "Đã đổi chuyên môn {tên}" |

**Chốt:** lần **chọn đầu tiên** (công trình chưa có chuyên môn) là chọn, không phải đổi, nên miễn phí và có hiệu lực ngay sau một hộp xác nhận một bước "Chọn {tên}? Đổi về sau sẽ tốn 20% giá nâng cấp và {2/6} giờ." Từ lần thứ hai áp luật đổi ở trên (D04.32).

> Sửa so với bản trước: bản trước ghi "đổi miễn phí, bất cứ lúc nào". D04.32 và D04-Detail §5 quy định đổi chuyên môn tốn tài nguyên và thời gian.

---

## 8. Trạng thái

| Trạng thái | Nút chính | Dấu trên cảnh |
|---|---|---|
| `locked` (chưa xây được) | — (panel không mở; trong catalog hiện "Nhà chính n") | — |
| Rảnh, đủ tài nguyên | Nâng cấp | — |
| Rảnh, thiếu | Thiếu tài nguyên (khóa) | — |
| Có hàng ≥ 50% | Thu hoạch {n} (chính); Nâng cấp thành nút phụ | Bong bóng |
| `active` đang nâng | Tăng tốc / Xong miễn phí | Giàn giáo + búa |
| Tạm dừng (không thợ) | Thêm thợ | Giàn giáo, không búa |
| Xong chưa xem | Tự đóng việc; toast "Nông trại lên cấp 5" | ✓ 3 giây |
| Đang chờ server | Nút quay, khóa | — |

Quy tắc chọn nút chính: Thu hoạch (nếu đệm ≥ 50%) > Xong miễn phí > Nâng cấp/Tăng tốc.

---

## 9. Câu chữ

| Khóa | Tiếng Việt |
|---|---|
| `ui.bld.tab.info` / `.upgrade` / `.spec` | Thông tin / Nâng cấp / Chuyên môn |
| `ui.bld.collect` | Thu hoạch {n} |
| `ui.bld.full_at` | Đầy lúc {giờ} |
| `ui.bld.upgrade_step` | Nâng bậc {k} |
| `ui.bld.queue` | Xếp hàng |
| `ui.bld.missing` | Thiếu tài nguyên |
| `ui.bld.need_hq` | Cần Nhà chính cấp {n} |
| `ui.bld.finish_free` | Xong |
| `ui.bld.finish_diamond` | Xong ◇ {n} |
| `ui.bld.paused` | Tạm dừng · chưa có thợ |
| `ui.bld.cancel.title` | Hủy nâng cấp {tên}? |
| `ui.bld.cancel.body` | Hoàn 50% tài nguyên, làm tròn xuống. Không thể hoàn tác. |
| `ui.bld.done_toast` | {tên} lên cấp {n} |

---

## 10. Trường hợp biên

1. Việc xong đúng lúc người chơi bấm "Xong ◇": server trả `JOB_FINISHED`, không trừ kim cương; panel làm mới, toast "Đã xong rồi".
2. Hai người dùng cùng tài khoản (phiên bị thay): xử lý toàn cục `SESSION_REPLACED`.
3. Thêm thợ khi thợ đó vừa bị việc khác lấy: `NO_BUILDER`, ô "+" tự làm mới.
4. Rồng hỗ trợ hết năng lượng giữa chừng: dòng rồng hiện "Đã nghỉ (hết năng lượng)"; tốc độ tự giảm; không thông báo đẩy.
5. Đổi chuyên môn khi đang có hàng trong đệm: hàng giữ nguyên; hiệu ứng mới áp từ lúc việc đổi xong, chuyên môn cũ chạy đủ tới lúc đó (D04.33).
6. Giá đổi do cấu hình mới (`VERSION_MISMATCH`): tự đồng bộ rồi hiện lại giá, không gửi lại tự động.

---

## 11. Tiêu chí chấp nhận

1. **Khi** còn 4 phút và nhà chính cấp 3 (ngưỡng 5 phút), **thì** nút chính là "Xong" và không tốn gì.
2. **Khi** còn 50 giờ, **thì** không có nút "Xong ◇" (DIR.11).
3. **Khi** rút hết thợ, **thì** việc tạm dừng và tiến độ không giảm khi mở lại sau 1 giờ.
4. **Khi** hủy việc giá 821 vàng, **thì** hoàn đúng 410 vàng.
5. **Khi** thiếu tài nguyên và chạm nút chính, **thì** mở thẻ thiếu tài nguyên với số thiếu chính xác, không gửi lệnh nào.
6. Panel có đúng một nút 64 dp ở mọi trạng thái.
