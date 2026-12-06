# Bản địa hóa

**Trạng thái:** đề xuất, cần duyệt. D21.41 đã quy định: text dùng localization key, hỗ trợ chữ dài ra, số nhóm hàng nghìn, thời gian theo locale. D22.45: không lồng tiếng dài.

## 1. Ngôn ngữ
| Giai đoạn | Ngôn ngữ | Ghi chú |
|---|---|---|
| Ra mắt | Tiếng Việt, tiếng Anh | Tiếng Việt là bản gốc; tiếng Anh là bản chính nếu ra mắt quốc tế trước |
| Sau soft launch | Theo nước thử (ví dụ Bồ Đào Nha cho Brazil, Thổ Nhĩ Kỳ) | Chỉ thêm khi chọn nước thử |
| Mở rộng | Tây Ban Nha, Indonesia, Thái | Theo dữ liệu tải về |

## 2. Quy tắc kỹ thuật
- Mọi chuỗi qua key, ví dụ `ui.hud.harvest_all`, `dragon.DRG_002.name`, `quest.Q_014.desc`. Không ghép chuỗi bằng code; dùng tham số có tên (`{count}`, `{dragon_name}`).
- Số nhiều theo quy tắc từng ngôn ngữ (tiếng Việt không đổi, tiếng Anh có số nhiều).
- Cho phép chữ dài thêm 30% so với tiếng Anh; nút không cắt chữ (kiểm tra M-04 phóng chữ 200%).
- Font: đủ dấu tiếng Việt và ký tự các ngôn ngữ sau; có giấy phép nhúng; fallback font cho ngôn ngữ mới.
- Ngày giờ theo múi giờ máy; sự kiện ghi UTC và hiển thị đổi sang giờ máy.
- Bảng chuỗi lưu trong repo (CSV hoặc JSON), không trong Unity scene.

## 3. Quy trình
1. Viết tiếng Việt gốc theo [giọng văn](../02-World-Art-Audio/LORE.md) và [thuật ngữ](../00-Product/GLOSSARY.md).
2. Đóng băng chuỗi trước mỗi bản phát hành 1 tuần.
3. Dịch: người dịch có bảng thuật ngữ và ảnh chụp màn hình ngữ cảnh. Có thể dùng máy dịch làm nháp, người duyệt bắt buộc.
4. Kiểm thử ngôn ngữ (LQA): chạy game ở từng ngôn ngữ, kiểm tra cắt chữ, sai ngữ cảnh, tên rồng.
5. Sửa và khóa.

## 4. Văn hóa
- Tên rồng và nguyên tố mang chất Việt (Mộc, Thổ...) giữ ở bản tiếng Việt; bản tiếng Anh dịch nghĩa (Wood, Earth).
- Tránh màu, số hoặc biểu tượng nhạy cảm theo thị trường (ví dụ số 4 ở Đông Á) trong giá và phần thưởng.
- Nội dung sự kiện lễ hội theo từng vùng chỉ là trang trí; không khóa nội dung sức mạnh theo vùng.

## 5. Cửa hàng
Mỗi ngôn ngữ có tên, mô tả, ảnh có chữ đã dịch, và từ khóa riêng ([phát hành](LAUNCH_PLAN.md)).


## Đặc tả ngôn ngữ đa quốc gia

Xem [L10N 1.0 — Ngôn ngữ đa quốc gia](LOCALIZATION-MULTILINGUAL.md): 18 locale đề xuất, chọn ngôn ngữ, fallback, pack/key, glossary, font/RTL, chat/region, QA và gate. Giữ Việt/Anh ở phạm vi nền, chưa kích hoạt ngôn ngữ khác.
