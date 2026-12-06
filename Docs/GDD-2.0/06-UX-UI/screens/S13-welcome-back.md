# S13 · `welcome_back` — Khi bạn vắng mặt (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 B2](../UX08-Element-Inventory.md#b2-welcome_back--w63). Hình: [W63](../wireframes/W63.png). Luật: UX01 §6, D11.47.

## 1. Khi nào hiện
Chỉ khi vắng > 4 giờ, sau khi đảo dựng xong, trước thẻ nhắc liên kết. Không hiện nếu không có dòng nào đáng nói.

## 2. Nội dung (hộp L4, 520 dp rộng)
Tiêu đề "Khi bạn vắng mặt". Tối đa 3 dòng 72 dp, chọn theo ưu tiên:
1. "{n} công trình đầy hàng" (biểu tượng tài nguyên + số đang chờ thu).
2. "{việc} đã xong" (xây, ấp, tiến hóa; gộp: "3 việc đã xong").
3. "{n} rồng đói".

Không có số dự báo, không có "bạn đã bỏ lỡ…". Nút chính **Thu hoạch tất cả** (`UI_island_harvest_all`) khi dòng 1 có mặt; nếu không có thì **Về đảo**. Đóng: × hoặc chạm nền.

> Thống nhất nhãn: UX01 §6 ghi nút "Nhận"; đặc tả này chốt "Thu hoạch tất cả" như UX03 và UX08, vì hành động thực là thu hoạch.

## 3. Chấp nhận
1. Mở lại sau 5 giờ: thu hoạch xong ≤ 1 chạm sau khi đảo hiện.
2. Không hiện quá 1 lần mỗi lần mở app.
