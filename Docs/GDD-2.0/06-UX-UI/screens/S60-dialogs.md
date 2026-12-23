# S60–S63 · Hộp thoại dùng chung (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 A7](../UX08-Element-Inventory.md#a7-hộp-thoại-dùng-chung--w17-w66w69). Hình: [W17](../wireframes/W17.png), [W66](../wireframes/W66.png)–[W69](../wireframes/W69.png). Thành phần: [C-14](../UX05-Design-System.md#c-14-hộp-xác-nhận-có-giá), [C-15](../UX05-Design-System.md#c-15-hộp-xác-nhận-không-hoàn-tác), [C-18](../UX05-Design-System.md#c-18-thẻ-phần-thưởng). Luật: D21.38, [UX06 §1](../UX06-States-Feedback-Copy.md#1-vòng-đời-một-thao-tác-ghi).

## 1. Kích thước và lớp
Hộp L4 giữa màn, rộng 520 dp (tối đa 640), cao theo nội dung ≤ 360 dp; nền mờ 55%. Mở: phóng 0,96 → 1 + mờ vào 160 ms. Chạm nền: đóng như **Hủy**, trừ S61 (không đóng bằng chạm nền).

## 2. S60 `confirm_cost`
| Vùng | Nội dung |
|---|---|
| Tiêu đề | Động từ + đối tượng: "Nâng Nông trại lên cấp 5?" |
| Giá | Mỗi dòng: biểu tượng · tên · "−1.200" · "còn 3.400"; thiếu: số đỏ + ✕ + "thiếu 120" và nút khóa |
| Thông tin | Thời gian, xác suất, lượt, thợ dùng |
| Giữ/Mất | "Giữ nguyên: …" hoặc "Mất đi: …" khi có |
| Nút | **Hủy** (48, trái) · **{Động từ}** (64, phải) |

Mang `preview_id`; hết hạn → tải lại khối giá tại chỗ (khung xương), giữ hộp mở; giá đổi → tô vàng dòng đổi 1 giây.

## 3. S61 `confirm_irreversible`
Như S60, thêm biểu tượng cảnh báo + "Không thể hoàn tác" và nút kiểu nguy hiểm. Mức xác nhận:
| Việc | Cách xác nhận |
|---|---|
| Hủy việc xây/tiến hóa, phân rã trang bị | Một chạm vào nút nguy hiểm |
| Thả rồng | Giữ nút 2 giây |
| Xóa tài khoản | Gõ "XÓA" |
| Chọn bản giữ khi liên kết | Gõ "GIỮ" hoặc giữ 3 giây |

## 4. S62 `reward_popup`
Lưới C-18 ô 96 dp (≤ 8 không cuộn), nhãn "Mới" cho vật phẩm lần đầu; giữ ô → tên vật phẩm. **Nhận** → số bay về HUD 400 ms. Hộp **chỉ mở khi có trứng loài Sử thi trở lên**; tài nguyên, XP, vật phẩm và trứng thường không hỏi lại: thẻ "+n tên" bật ra từ nút nhận, đứng khoảng 1 giây rồi bay vào biểu tượng túi, không chặn thao tác (giảm chuyển động: hiện yên rồi tắt). Kho đầy một phần: dòng "{n} món đã gửi vào hộp thư".

## 5. S63 `exit_confirm`
Back ở đảo: "Thoát Wings to Light?" + "Việc đang chạy vẫn tiếp tục." Nút **Ở lại** (64, chính) · **Thoát** (48).

## 6. Trạng thái chung
`ready` · `insufficient` · `pending` (nút chính có vòng xoay, nút Hủy khóa) · `offline` (nút "Chờ mạng") · `error` (dòng lỗi trong hộp theo UX06 §2, hộp không đóng).

## 7. Chấp nhận
1. Nút chính luôn nói đúng hành động, không dùng "OK".
2. Không có hộp nào gửi lệnh khi `preview_id` đã hết hạn.
3. Hộp không hoàn tác không thể đóng nhầm thành xác nhận.
