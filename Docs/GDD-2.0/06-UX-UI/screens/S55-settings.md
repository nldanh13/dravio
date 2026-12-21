# S55 · `settings` — Cài đặt (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 E6](../UX08-Element-Inventory.md#e6-settings--w18-w41w43-w49-w51). Hình: [W18](../wireframes/W18.png), [W41](../wireframes/W41.png), [W42](../wireframes/W42.png), [W43](../wireframes/W43.png), [W49](../wireframes/W49.png), [W51](../wireframes/W51.png). Luật: D21.34, D21.43, D11.49, [UX07](../UX07-Accessibility-QA.md).

## 1. Nguyên tắc
Mọi thay đổi có hiệu lực **ngay** và lưu cục bộ (D21.43); không nút "Lưu". Tab trái 8 mục × 56 dp, cuộn được, tab đang chọn luôn trong khung. Nội dung phải: mỗi dòng cài đặt 72 dp (nhãn trái, điều khiển phải, mô tả phụ 12 sp dưới nhãn khi cần).

## 2. Từng tab
| Tab | Dòng | Điều khiển | Mặc định | Ghi chú |
|---|---|---|---|---|
| Âm thanh | Nhạc · Hiệu ứng · Giọng rồng | Thanh trượt 0–100 + nút −/+ 48 dp (bước 10) | 70 · 80 · 80 | Kéo thanh hiệu ứng phát âm mẫu |
| | Tắt hết | Công tắc | Tắt | Bật thì 3 thanh mờ nhưng giữ giá trị |
| Hiển thị | Chất lượng | 4 ô chọn Tự động/Thấp/Trung/Cao trên một hàng (chữ 16 sp) | Theo benchmark lần đầu | Đổi lên Cao trên máy yếu: chữ vàng "Có thể giật" |
| | Khung hình | 30 / 60 FPS | 30 | |
| | Tiết kiệm pin | Công tắc | Tắt | Bật: 30 FPS, giảm hạt, giảm độ sáng hiệu ứng |
| | Tự điều chỉnh hiệu năng | Công tắc | Bật | Khi tụt khung hoặc máy nóng, cảnh đảo hạ dần 100 → 90 → 85 → 75% độ phân giải; chữ và nút luôn 100% (AN09 AN-D09, `WorldResolutionScaler`) |
| Trợ năng | Cỡ chữ | 100 · 125 · 150 · 200% (xem trước một dòng mẫu) | 100% | 200%: các panel chuyển bố cục một cột theo UX07 |
| | Tương phản cao · Giảm chuyển động · Chế độ mù màu · Rung | Công tắc nhãn "Bật ✓ / Tắt" | Tắt · theo hệ thống · Tắt · Bật | Mù màu: thêm hoa văn vào chip nguyên tố và thanh |
| Thông báo | Tổng | Công tắc | Bật | Quyền hệ thống bị tắt: thẻ vàng + **Mở cài đặt hệ thống** |
| | Kinh tế (đệm đầy) · Ấp xong · Tiến hóa xong · Nhiệm vụ · Nghiên cứu · Sự kiện | Công tắc | Bật · Bật · Bật · Bật · **Tắt** · Bật | Dòng cố định "Không gửi 22:00–08:00 giờ máy, trừ cảnh báo khẩn bạn đã bật · tin trong 30 phút gom thành một · tin kinh tế tối đa 1 lần/ngày" (D11.49, [INTERNATIONAL-MARKETS-V1 §4](../../00-Product/INTERNATIONAL-MARKETS-V1.md)) |
| | Cảnh báo khẩn: Đảo bị tấn công · Liên minh tập kết | Công tắc, mô tả "vẫn gửi trong giờ yên tĩnh" | **Tắt** · **Tắt** | Chỉ hai loại này vượt giờ yên tĩnh; cùng loại trong 10 phút gộp một lần. Có nghĩa khi Vương quốc (P3) mở |
| Ngôn ngữ | Tiếng Việt · English | Chọn một | Theo máy | Đổi: tải gói chữ (thanh nhỏ), không khởi động lại |
| Tài khoản | → S56 | Dòng điều hướng | — | `UI_settings_account` |
| Hỗ trợ | Mã người chơi + Sao chép · Gửi báo lỗi · Câu hỏi thường gặp · Cộng đồng | Nút/link | — | Báo lỗi: ô mô tả ≥ 10 ký tự, ô tích "Đính kèm nhật ký" (mặc định tích), gửi → toast mã phiếu |
| Pháp lý | Điều khoản · Chính sách riêng tư · Giấy phép mã nguồn mở | Dòng 72 dp | — | Mở trang trong app, có ← |

Chân trang: phiên bản app + phiên bản dữ liệu; có bản khuyến nghị → chấm + "Có bản mới · Cập nhật".

## 3. Thao tác
`UI_settings_audio`, `UI_settings_language`, `UI_settings_account` (đã có). Thao tác mới: `UI_settings_report_bug` (gửi báo lỗi, ghi server); các tab còn lại chỉ cục bộ.

## 4. Chấp nhận
1. Mọi điều khiển ≥ 48 dp và có nhãn chữ trạng thái.
2. Cỡ chữ 200% không làm tràn chữ ở bất kỳ màn nào trong danh sách UX07.
3. Đổi cài đặt không cần khởi động lại.
