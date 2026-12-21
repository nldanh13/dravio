# UX07 — Trợ năng và duyệt thiết kế

**Thuộc [khung UX/UI](README.md).** Checklist để duyệt **bản thiết kế** của từng màn trước khi dựng, và tiêu chí đo khi đã dựng. Cách đo từng mã M-xx: [D21-Interface-Measurement](../03-Tech/D21-Interface-Measurement.md).

---

## 1. Checklist duyệt thiết kế một màn

Một màn được coi là "thiết kế xong" khi đánh dấu đủ các dòng dưới đây trong đặc tả [UX03](UX03-Screen-Specs.md) và wireframe.

### 1.1 Cấu trúc
- [ ] Có mã màn trong [UX02](UX02-Screen-Inventory.md), lớp hiển thị, điểm vào và cách thoát.
- [ ] Đúng một nút chính 64 dp, nằm trong vùng ngón cái dưới phải (N2).
- [ ] Về đảo trong ≤ 2 chạm (N1); nút đóng/← luôn thấy (D21.39).
- [ ] Không mở hộp thoại chồng hộp thoại (D21.06).
- [ ] Mọi thao tác trong `screen_actions.json` của màn có chỗ trên bố cục.

### 1.2 Trạng thái
- [ ] Vẽ đủ mọi trạng thái trong `ui_screens.json` của màn (ví dụ `hatch`: empty, active, ready, cap_full).
- [ ] Có trạng thái tải (C-26), trống (C-25), mất mạng (nút ghi "Chờ mạng").
- [ ] Mỗi nút khóa có câu lý do và việc kế tiếp (N5).
- [ ] Mỗi thao tác ghi có trạng thái chờ theo [UX06 §1](UX06-States-Feedback-Copy.md#1-vòng-đời-một-thao-tác-ghi).
- [ ] Mỗi mã lỗi riêng của màn có cách hiện theo [UX06 §2](UX06-States-Feedback-Copy.md#2-bảng-lỗi-đầy-đủ).

### 1.3 Chạm và bố cục
- [ ] Mọi phần tử chạm được ≥ 48 dp, cách nhau ≥ 8 dp (M-01, M-02).
- [ ] Không có nội dung quan trọng ngoài safe area; lề 16 dp.
- [ ] Bố cục đứng vững ở 16:9, 20:9, 21:9 và tablet 4:3 (vẽ ít nhất 16:9 và 21:9).
- [ ] Thao tác giữ/kéo luôn có nút thay thế.

### 1.4 Chữ và màu
- [ ] Chữ thân ≥ 16 sp, nhãn ≥ 18 sp, chú thích 12 sp chỉ cho thông tin không quyết định (M-03).
- [ ] Ở 200% chữ không tràn, không mất dấu (chuỗi thử dài nhất ở §3) (M-04).
- [ ] Mọi cặp chữ/nền dùng token UX05 §1.1; cặp mới phải đo ≥ 4,5:1 (chữ thường) hoặc ≥ 3:1 (chữ lớn, nút khóa) (M-05).
- [ ] Không có thông tin chỉ dựa vào màu: nguyên tố có hình, hợp lệ/không hợp lệ có biểu tượng và chữ, thắng/thua có chữ (D21.29).
- [ ] Mỗi ô màu nguyên tố (chip, chấm, huy hiệu) dùng `Ui.ElementGlyph` hoặc có chữ tên nguyên tố ngay cạnh. Hình nguyên tố luôn hiện, không chờ chế độ mù màu ([INTERNATIONAL-MARKETS-V1 §5](../00-Product/INTERNATIONAL-MARKETS-V1.md)).
- [ ] Lãnh thổ trên bản đồ phân biệt bằng kiểu nét `TerritoryStroke`: của mình và đồng minh nét liền, trung lập chấm, đối địch nét đứt.
- [ ] Không câu nào trong danh sách từ cấm (UX06 §6.4).

### 1.5 Đếm chạm
- [ ] Đếm chạm của luồng chính trong màn khớp ngân sách [UX04](UX04-User-Flows.md) (M-21).

---

## 2. Cài đặt trợ năng (phải có ở bản đầu)

| Cài đặt | Ảnh hưởng thiết kế | Nguồn |
|---|---|---|
| Cỡ chữ 100–200% | Mọi ô chữ co giãn; danh sách tăng chiều cao hàng | D21.43, M-04 |
| Tương phản cao | Nền panel đặc, viền nút 2 dp, ≥ 7:1 | D21-Detail §4 |
| Giảm chuyển động | UX05 §1.7 | D21.43 |
| Chế độ mù màu | Hoa văn trên chip nguyên tố, ký hiệu ✓/✕ to hơn khi đặt công trình | D21.29 |
| Rung | Bật/tắt | D21.43 |
| Âm thanh | 3 thanh riêng | D22 |
| Phụ đề/giọng rồng | Câu thoại rồng luôn có chữ | [Đề xuất] |

---

## 3. Chuỗi thử chữ

Dùng khi vẽ wireframe và khi kiểm thử:
- Dài nhất: "Đường hầm Băng Giá Phương Bắc cấp 25"
- Dấu chồng: "Ỗ ặ ữ ỹ Ậ Ẫ ở ợ"
- Số lớn: "1.234.567.890" và rút gọn "1,2B"
- Tiếng Anh dài hơn 30%: "Northern Frost Tunnel Level 25 (Repeat)"

---

### 3.1 Kiểm thử tràn chữ vi/en trên nút 48 dp (TEXT_FIT_V1)

Mục tiêu: không nút nào bị cắt chữ, mất dấu hay hiện "…" trên màn ngang hẹp, ở cả tiếng Việt và tiếng Anh.

**Ma trận:**
- Ngôn ngữ: `vi`, `en`, cộng một bản giả kéo dài chuỗi 40% (pseudo-locale) để bắt lỗi sớm trước khi có bản dịch thật.
- Khung hình ngang hẹp: 640×360 dp (16:9 nhỏ), 800×360 dp (20:9), 846×360 dp (21:9). Khung tham chiếu 960×540 vẫn kiểm như bình thường.
- Cỡ chữ hệ thống: 100%, 130%, 200%.
- Đối tượng: mọi nút cao 48 dp (C-01b, nút phụ trong hộp thoại, nút thanh trên, nút trong hàng) và nút chính 64 dp.
- Chuỗi: toàn bộ khóa UI trong bộ bản địa hóa hiện hành, cộng các chuỗi thử ở §3.

**Luật khi chữ dài hơn chỗ, theo thứ tự:**
1. Nút giãn ngang tới bề rộng tối đa mà bố cục cho phép.
2. Giảm cỡ chữ, nhưng không dưới 16 sp ở cỡ 100%.
3. Chỉ nút 64 dp được xuống 2 dòng. Nút 48 dp luôn 1 dòng.
4. Vẫn không vừa thì **lỗi kiểm thử**: dùng biến thể ngắn của khóa (`.short`) do LQA duyệt, không cắt chữ, không "…".

**Cách chạy:** test tự động trong Unity (EditMode) nạp từng prefab nút với từng khóa và từng tổ hợp ma trận, đo bề rộng chữ bằng font thật, xuất danh sách khóa lỗi kèm ảnh chụp. Chạy mỗi khi đổi bộ bản địa hóa hoặc prefab nút. Ở cỡ 200%, chấp nhận nút giãn theo luật 1–3 nhưng không chồng lên nút khác (giữ khoảng cách 8 dp).

**Chấp nhận:** 0 khóa lỗi ở `vi` và `en` trên cả ba khung hẹp ở cỡ 100% và 130%. Ở cỡ 200%, mọi lỗi phải có biến thể `.short` đã duyệt.

## 4. Đo tương phản

Tỷ lệ trong UX05 tính theo công thức WCAG 2.x:

~~~python
def lum(h):
    r, g, b = [int(h.lstrip('#')[i:i+2], 16) / 255 for i in (0, 2, 4)]
    f = lambda c: c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4
    return 0.2126 * f(r) + 0.7152 * f(g) + 0.0722 * f(b)

def contrast(a, b):
    hi, lo = sorted([lum(a), lum(b)], reverse=True)
    return (hi + 0.05) / (lo + 0.05)

print(round(contrast('#F4F1E8', '#1E2A33'), 2))  # 12.96
~~~

Chữ trên cảnh 3D: đo với vùng nền kém tương phản nhất; dùng nền mờ 60–80% (D21-Detail §4).

---

## 5. Kiểm thử thiết kế với người thật (trước khi dựng)

Theo [PLAYTEST_PLAN](../05-Production/PLAYTEST_PLAN.md). Ở giai đoạn thiết kế dùng wireframe bấm được (ảnh nối nhau) hoặc mô phỏng HTML:

| Bài | Người thử | Đạt khi |
|---|---|---|
| "Tìm việc cần làm và làm hết" từ màn đảo | 5 người chưa biết game | 4/5 tự hoàn thành, ≤ 20 chạm |
| "Cho rồng này học kỹ năng X" | 5 người | 4/5 tìm được trong ≤ 60 giây |
| "Vì sao không ấp được?" (đàn đầy) | 5 người | 4/5 nói đúng lý do và việc cần làm |
| Đọc chữ 200% trên máy 6 inch | 3 người | Không ai báo chữ cắt hoặc chồng |

---

## 6. Chỉ số sau khi dựng

| Mã | Chỉ số | Ngưỡng | Liên quan bản thiết kế |
|---|---|---|---|
| M-21 | Số chạm thao tác lõi | Theo D21-Detail §6 | UX04 |
| M-34 | Hoàn thành Hành trình đầu tiên | ≥ 60% ngày đầu | F-01 |
| M-35 | Tới thao tác có ích đầu tiên | ≤ 10 giây | F-02, `todo` |
| M-37 | Số chạm mỗi phiên | Trung vị ≤ 20 | F-03 |
| M-38 | Chạm nút bị khóa | Theo dõi; màn nào cao thì sửa câu lý do hoặc bố cục | N5 |
| M-22 | Chạm đôi không gửi trùng | 0 lần trùng | UX06 §1 |
