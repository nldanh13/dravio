# LiveOps — vận hành nội dung sau ra mắt

**Trạng thái:** đề xuất, cần duyệt. Dựa trên D20 (mùa PvP 28 ngày, sự kiện theo thời hạn, sự kiện cuối tuần đầu tháng giảm 20% thời gian), DIR.12 (Tháp Thử thách) và cờ tính năng D23. Lên nhà chính 25 mất khoảng 180 ngày (DIR.05), nên phải có nội dung mới đều đặn để người chơi giữa game không thấy trống.

## 1. Nhịp
| Nhịp | Nội dung | Công sức |
|---|---|---|
| Hằng ngày | Nhiệm vụ ngày (5 chọn 3), lượt Tháp Thử thách (khi bật; DIR.12 đang ở profile thử nghiệm `experiment_round2`) | Tự động |
| Hằng tuần | Mốc tuần (5 mốc), xoay vòng một quy tắc nhỏ ở Tháp (ví dụ tăng sát thương một nguyên tố) | Cấu hình |
| Mỗi 2 tuần | Một sự kiện nhỏ 3–5 ngày | Cấu hình + vài asset |
| Mỗi 4 tuần | Mùa mới (khi bật PvP), sự kiện lớn 7–10 ngày | Asset + cân bằng |
| Mỗi 6–8 tuần | Bản cập nhật nội dung: loài mới, nhánh tiến hóa, màn PvE, trang trí | Phát triển + APK |

## 2. Loại sự kiện
| Loại | Cơ chế | Hệ thống dùng | Lưu ý công bằng |
|---|---|---|---|
| Mùa ấp | Trứng của một họ ấp nhanh hơn 20% | D07 | Không đổi xác suất độ hiếm |
| Lễ hội xây dựng | Giảm 20% thời gian xây (đã có D20.35) | D04 | Không chồng với tăng tốc khác quá trần |
| Thử thách nguyên tố | Màn PvE giới hạn, địch một nguyên tố | D13, DIR.01 | Thưởng cố định, có lựa chọn |
| Sưu tầm codex | Thưởng khi lai ra hình thái mới trong thời hạn | D20 codex | Không cần vật phẩm ngẫu nhiên |
| Dự án cộng đồng | Cả server góp tài nguyên mở trang trí chung | D20 (khi bật P3: D16) | Mọi người góp đều nhận |
| Đăng nhập kỷ niệm | Nhận quà theo số ngày đăng nhập, không mất nếu bỏ ngày | D20.20 | Không streak phạt |

## 3. Lịch 6 tháng đầu (mẫu)
| Tháng | Sự kiện chính | Cập nhật |
|---|---|---|
| 1 | Lễ hội xây dựng (cuối tuần đầu), Mùa ấp Lâm long | Sửa lỗi, cân bằng từ dữ liệu soft launch |
| 2 | Thử thách nguyên tố Hỏa/Thủy, Sưu tầm codex Dực long | Thêm 5 màn PvE, 1 tầng quy tắc Tháp |
| 3 | Dự án cộng đồng đầu tiên | Bản P2: nghiên cứu, bản đồ (theo gate D24) |
| 4 | Mùa ấp Hải long, Thử thách nguyên tố Lôi/Phong | Loài mới mỗi họ 1 (6 loài) |
| 5 | Sự kiện kỷ niệm 150 ngày | Nhánh tiến hóa mới |
| 6 | Sự kiện nửa năm | P3 xã hội/PvP nếu đạt gate |

## 4. Công cụ cần có
- **Cấu hình sự kiện có phiên bản** trên máy chủ: thời gian bắt đầu/kết thúc theo UTC, điều kiện, thưởng, cờ bật. Không cần APK mới cho sự kiện chỉ dùng hệ thống có sẵn.
- **Môi trường thử** (staging) để chạy sự kiện với đồng hồ tua nhanh trước khi bật.
- **Hộp thư** để gửi thưởng bù và thông báo (D01.41 hộp thư).
- **Bảng điều khiển** xem tham gia và hoàn thành sự kiện ([KPI](../03-Tech/KPI_ANALYTICS.md)).

## 5. Quy trình cho mỗi sự kiện
1. Đề xuất: mục tiêu (giữ chân, sink tài nguyên, thử nội dung), KPI, rủi ro kinh tế.
2. Mô phỏng thưởng trong simulator D24: không làm lệch tiến trình quá 5%.
3. Cấu hình, thử trên staging, kiểm tra hết hạn (D20.36: không mất tài sản đã nhận).
4. Thông báo trước 3 ngày trong game và cộng đồng.
5. Chạy, theo dõi hằng ngày, có nút tắt khẩn cấp.
6. Sau 7 ngày: báo cáo ngắn, ghi bài học.
