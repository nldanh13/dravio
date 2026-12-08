# Nguyên tắc kiếm tiền

**Trạng thái:** hướng cosmetic-first đã chọn theo DIR.07 cập nhật. Mô hình ứng viên hiện hành: [MONETIZATION_V2](MONETIZATION-V2.md) (2026-12-08). Thiết kế IAP trước P0, alpha/beta F2P; giá/SKU/production chưa duyệt. [BUS 1.0](MONETIZATION-SOCIAL-ROADMAP.md) là phạm vi triển khai; các mô hình khác dưới đây là ứng viên tương lai.

## 1. Luật nền (đề xuất chốt ngay)
1. **Không bán sức mạnh không thể kiếm bằng chơi.** Mọi thứ bán bằng kim cương phải có đường kiếm F2P (DIR.07, IMP nguyên tắc 4).
2. **Không loot box trả tiền.** Không mua bằng tiền thật một kết quả ngẫu nhiên (D19). Nếu sau này có, phải công bố xác suất và có bảo hộ, và tắt được theo vùng.
3. **Không bán lợi thế PvP trực tiếp:** không bán khiên, không bán giảm thời gian giữa các trận cướp, không bán tăng phần cướp.
4. **Không làm khó để bán:** không tăng thời gian chờ hoặc giảm thưởng chỉ để đẩy người chơi trả tiền. Mọi thay đổi cân bằng làm chậm tiến trình phải qua simulator D24.
5. **Giá như nhau cho mọi người:** không cá nhân hóa giá theo mức chi tiêu (D19.39, D24.44).
6. **Minh bạch:** mỗi lần tiêu kim cương phải xác nhận, hiện giá và số dư sau (D19.38). Không tự động tiêu.
7. **Không bán trong tutorial:** IAP starter mỹ phẩm cố định trước 24h chỉ là ứng viên sau tutorial, liên kết tài khoản, đủ tuổi/vùng và người chơi tự mở Shop; cần duyệt riêng. Không popup, không hạn giờ giả, không nhắm theo khó khăn. Alpha/beta F2P; GCD1.10 vẫn giữ 24h.
8. **Bảo vệ trẻ vị thành niên:** tài khoản dưới 18 tuổi (khi biết tuổi) có trần chi tiêu mỗi tháng; tài khoản dưới 16 cần phụ huynh đồng ý.

## 2. Các mô hình ứng viên (không tự kích hoạt)
| Mô hình | Phù hợp với GDD? | Ghi chú |
|---|---|---|
| Mỹ phẩm (skin đảo D18, trang phục thủ lĩnh, cưỡi rồng D01.36) | Rất hợp: chỉ hình ảnh | Nguồn thu "sạch" nhất; cần nhiều asset |
| Gói tiện lợi (thợ thứ 4–5, slot ấp thêm) | Hợp nếu có đường F2P | Thợ 4–5 đã thiết kế mở bằng kim cương (D04.14) |
| Sổ Hành Trình 28 ngày, nhánh trả phí chỉ mỹ phẩm ([V2](MONETIZATION-V2.md) §2) | Hợp; ứng viên nguồn thu lặp lại chính | Nhánh miễn phí trình bày lại thưởng tuần có sẵn, không thêm nguồn; không mua bậc |
| Quản Gia Đảo 30 ngày, không tự gia hạn ([V2](MONETIZATION-V2.md) §3) | Hợp khi chỉ có hình ảnh và ô lưu bố cục | Không bán tự thu hoạch, tự chăm sóc (đã miễn phí) hay ô mẫu kỹ năng |
| Gói Đỡ Đầu 14,99/29,99 theo phiên bản ([V2](MONETIZATION-V2.md) §4) | Hợp; chỉ mỹ phẩm | Phần Skin Đảo, thời tiết, tượng trang trí chờ mở phase D18/P4 |
| Thẻ tháng nhận kim cương mỗi ngày | Không dùng ở V2 | Kim cương trả tiền vẫn tắt; mâu thuẫn thông điệp "0 P2W" |
| Tăng tốc bằng kim cương | DIR.11 ≤ 48 giờ là thử nghiệm tắt; dùng baseline | Không mở rộng thêm |
| Quảng cáo có thưởng | Không dùng ([V2](MONETIZATION-V2.md) §5) | Người dùng chọn thông điệp "0 quảng cáo, 0 bán sức mạnh" |
| Mua đứt (premium) | Không hợp game online dài hạn | Không đề xuất |

## 3. Kim cương
- Hai loại nội bộ: kim cương trả tiền và miễn phí, hiển thị một số dư (D19.39). Đề xuất free-first nếu paid diamond được duyệt sau; hiện bucket paid luôn 0. Không bán kim cương trong đợt IAP đầu.
- Nguồn miễn phí có trần (D20.38). Bảng nguồn/sink kim cương phải có trong simulator trước khi bán.
- Hoàn tiền: theo chính sách cửa hàng; khi Google hoàn tiền, máy chủ thu hồi kim cương tương ứng, nếu đã tiêu thì đối soát debt paid riêng, không làm âm free balance hoặc khóa F2P; chỉ khi paid diamond được duyệt. Cosmetic refund thu hồi đúng entitlement.

## 4. Việc cần làm trước khi bán
- [x] Chọn hướng cosmetic-first; SKU và giá chưa duyệt.
- [ ] Bảng giá và gói, kiểm tra theo luật nền.
- [ ] Tích hợp Google Play Billing, xác minh giao dịch phía máy chủ, xử lý hoàn tiền.
- [ ] Cập nhật điều khoản, chính sách hoàn tiền, Data safety.
- [ ] Nếu bán tại Việt Nam: thanh toán qua tổ chức được cấp phép (điều kiện G1) ([pháp lý](LEGAL_COMPLIANCE.md)).

## 5. Khả năng tự duy trì
[FEASIBILITY_V1](../00-Product/FEASIBILITY-V1.md): gói tân thủ cosmetic 0,99–1,99 USD, tháng/pass, tiện lợi có đường F2P đều là ứng viên, không phải giá/SKU đã duyệt. Đo net LTV theo cohort và chi phí đóng góp; không tăng UA khi chưa đủ chứng cứ. Không bán trực tiếp thợ/slot ấp trước gate mô phỏng; không bán slot sở hữu rồng.
