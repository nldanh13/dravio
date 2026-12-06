# Nguyên tắc kiếm tiền

**Trạng thái:** đề xuất, cần duyệt. DIR.07 để việc chọn mô hình lại sau và bản đầu không bán bằng tiền thật. Tài liệu này **không chọn mô hình**; nó chốt các luật nền để kinh tế D11/D24 không phải làm lại khi bắt đầu bán.

## 1. Luật nền (đề xuất chốt ngay)
1. **Không bán sức mạnh không thể kiếm bằng chơi.** Mọi thứ bán bằng kim cương phải có đường kiếm F2P (DIR.07, IMP nguyên tắc 4).
2. **Không loot box trả tiền.** Không mua bằng tiền thật một kết quả ngẫu nhiên (D19). Nếu sau này có, phải công bố xác suất và có bảo hộ, và tắt được theo vùng.
3. **Không bán lợi thế PvP trực tiếp:** không bán khiên, không bán giảm thời gian giữa các trận cướp, không bán tăng phần cướp.
4. **Không làm khó để bán:** không tăng thời gian chờ hoặc giảm thưởng chỉ để đẩy người chơi trả tiền. Mọi thay đổi cân bằng làm chậm tiến trình phải qua simulator D24.
5. **Giá như nhau cho mọi người:** không cá nhân hóa giá theo mức chi tiêu (D19.39, D24.44).
6. **Minh bạch:** mỗi lần tiêu kim cương phải xác nhận, hiện giá và số dư sau (D19.38). Không tự động tiêu.
7. **Không bán trong 24 giờ đầu:** không hiện ưu đãi trong phần tân thủ (Research §1).
8. **Bảo vệ trẻ vị thành niên:** tài khoản dưới 18 tuổi (khi biết tuổi) có trần chi tiêu mỗi tháng; tài khoản dưới 16 cần phụ huynh đồng ý.

## 2. Các mô hình có thể chọn sau
| Mô hình | Phù hợp với GDD? | Ghi chú |
|---|---|---|
| Mỹ phẩm (skin đảo D18, trang phục thủ lĩnh, cưỡi rồng D01.36) | Rất hợp: chỉ hình ảnh | Nguồn thu "sạch" nhất; cần nhiều asset |
| Gói tiện lợi (thợ thứ 4–5, slot ấp thêm) | Hợp nếu có đường F2P | Thợ 4–5 đã thiết kế mở bằng kim cương (D04.14) |
| Thẻ tháng (nhận kim cương mỗi ngày trong 30 ngày) | Hợp với phiên 2–4 lần/ngày | Giá trị dễ hiểu, ít gây cảm giác pay-to-win |
| Thẻ mùa (battle pass) gắn mùa 28 ngày (D20.30) | Hợp | Đường miễn phí phải có thưởng thật (D20.31) |
| Tăng tốc bằng kim cương | Đã có, có trần (DIR.11 ≤ 48 giờ) | Không mở rộng thêm |
| Quảng cáo có thưởng | Có thể, tùy thị trường | Giới hạn số lần/ngày; thêm SDK quảng cáo vào Data safety |
| Mua đứt (premium) | Không hợp game online dài hạn | Không đề xuất |

## 3. Kim cương
- Hai loại nội bộ: kim cương trả tiền và miễn phí, hiển thị một số dư (D19.39). Tiêu miễn phí trước hay trả tiền trước: **chốt khi chọn mô hình**; ảnh hưởng hoàn tiền và kế toán.
- Nguồn miễn phí có trần (D20.38). Bảng nguồn/sink kim cương phải có trong simulator trước khi bán.
- Hoàn tiền: theo chính sách cửa hàng; khi Google hoàn tiền, máy chủ thu hồi kim cương tương ứng, nếu đã tiêu thì ghi âm số dư và chặn mua tiếp tới khi bù.

## 4. Việc cần làm trước khi bán
- [ ] Chọn 1–2 mô hình ở mục 2.
- [ ] Bảng giá và gói, kiểm tra theo luật nền.
- [ ] Tích hợp Google Play Billing, xác minh giao dịch phía máy chủ, xử lý hoàn tiền.
- [ ] Cập nhật điều khoản, chính sách hoàn tiền, Data safety.
- [ ] Nếu bán tại Việt Nam: thanh toán qua tổ chức được cấp phép (điều kiện G1) ([pháp lý](LEGAL_COMPLIANCE.md)).
