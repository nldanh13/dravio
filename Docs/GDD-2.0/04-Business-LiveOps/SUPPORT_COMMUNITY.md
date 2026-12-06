# Hỗ trợ người chơi và cộng đồng

**Trạng thái:** đề xuất, cần duyệt. Bổ sung cho D16 (chat có lọc, report, mute, block), D23 (audit admin, xóa tài khoản) và [chống gian lận](../03-Tech/ANTI_CHEAT.md).

## 1. Kênh hỗ trợ
| Kênh | Dùng cho | Cam kết phản hồi (đề xuất) |
|---|---|---|
| Form hỗ trợ trong game (Cài đặt → Hỗ trợ) | Lỗi, mất tài khoản, khiếu nại xử phạt | 48 giờ làm việc |
| Email hỗ trợ | Người không vào được game, yêu cầu dữ liệu cá nhân | 72 giờ; yêu cầu dữ liệu theo luật |
| Trang FAQ | Câu hỏi thường gặp | Cập nhật mỗi bản phát hành |
| Discord kênh báo lỗi | Lỗi không cần dữ liệu riêng | Theo dõi hằng ngày |

Form trong game tự đính kèm: UID, phiên bản app, `config_version`, hạng thiết bị, 20 receipt gần nhất. Không yêu cầu người chơi gửi mật khẩu.

## 2. Các tình huống chuẩn
| Tình huống | Xử lý |
|---|---|
| Mất tài khoản khách (chưa liên kết) | Hỏi UID (hiện trong Cài đặt) hoặc thông tin đối chiếu: tên thủ lĩnh, ngày bắt đầu, loài rồng đầu tiên, lần mua gần nhất. Chỉ khôi phục khi khớp đủ. |
| Chọn nhầm bản dữ liệu khi liên kết | Khôi phục trong 30 ngày (D01.02) |
| Mất tài nguyên do lỗi | Kiểm tra ledger; nếu đúng lỗi, hoàn qua hộp thư có audit |
| Bị cướp, cho là bất công | Giải thích luật phần vượt; xem báo cáo trận |
| Khiếu nại xử phạt | Người khác với người phạt xem lại trong 7 ngày |
| Yêu cầu xóa tài khoản | Theo D23.37 và luật dữ liệu; xác nhận danh tính trước |

## 3. Quy tắc ứng xử
1. Tôn trọng người khác; không quấy rối, phân biệt, đe dọa.
2. Không nội dung tình dục, bạo lực, chính trị gây kích động, vi phạm pháp luật.
3. Không lừa đảo, mua bán tài khoản, quảng cáo.
4. Không gian lận, dùng bot, khai thác lỗi; báo lỗi để được thưởng thay vì lợi dụng.
5. Tên thủ lĩnh, tên liên minh, tên rồng phải tuân theo quy tắc này.

## 4. Kiểm duyệt
- **Tự động:** lọc từ cấm tiếng Việt và tiếng Anh cho tên và chat; rate limit chat (D16.14).
- **Báo cáo:** người chơi báo cáo tên hoặc tin nhắn; gom theo người bị báo cáo.
- **Xử lý:** đọc báo cáo trong 24 giờ khi đã bật chat. Mức: cảnh báo → cấm chat 1/7/30 ngày → đổi tên bắt buộc → khóa tài khoản.
- **Bảo vệ trẻ em:** hồ sơ khu vực có thể tắt chat cho người dưới 16 (D16.14).
- Nhật ký xử lý lưu theo D23.38.

## 5. Cộng đồng
- Discord: thông báo, bản tin cập nhật, góp ý, báo lỗi, khoe rồng, kênh tiếng Việt và tiếng Anh.
- Đọc và tóm tắt góp ý mỗi tuần thành danh sách việc.
- Ghi chú phát hành (patch notes) cho mọi bản cập nhật, cả thay đổi cân bằng.
- Trả lời đánh giá trên Google Play trong 72 giờ, nhất là đánh giá 1–2 sao.

## 6. Thông báo sự cố và bảo trì
- Bảo trì có kế hoạch: báo trước 24 giờ trong game và Discord; mục tiêu dưới 30 phút; giờ thấp điểm.
- Sự cố: thông báo trong 30 phút; khi xong, ghi nguyên nhân ngắn gọn và quà bù nếu kéo dài hơn 2 giờ.
- Sự cố dữ liệu cá nhân: báo cơ quan chức năng trong 72 giờ (Luật 91/2025) và thông báo người bị ảnh hưởng.
