# Dravio · Nhật ký phát triển

## Đang ở đâu?

**17/12/2026 · Một đảo, một hồ sơ trên máy tính.** Đường vào chung là **Dravio → Chơi Dravio** trong Unity. Từ nay, mở lại dự án ở nhánh [main](https://github.com/nldanh13/dravio/tree/main) và đọc đầu tệp này để tiếp tục.

| Nội dung | Tình trạng hiện tại |
|---|---|
| Chơi tiếp | Máy chủ cục bộ tự mở và đọc lại hồ sơ. Mục **Đảo của tôi** hiện lần lưu, lần chơi trước, việc đang chờ và gợi ý tiếp tục. |
| Đảo và rồng | Tạo thủ lĩnh, hướng dẫn, xây và nâng cấp, thu hoạch, nhiệm vụ, kho đồ, nuôi, ấp, lai, gia phả, bảo tồn, học và đổi kỹ năng, chế tạo và trang bị. |
| Chiến đấu | Đội tối đa 5 rồng, 20 màn PvE, chiến thuật, phát lại 3D, XP và thưởng. Xem lại không nhận thưởng lần hai. |
| Lưu tiến trình | Một hồ sơ theo người dùng hệ điều hành trên máy này. Lưu sau từng lệnh và khi công việc hoàn tất. Đồng hồ của máy chủ tính thời gian vắng mặt. |
| Phần còn mở | Chưa xác nhận trực tiếp trong Unity Editor hoặc trên Windows. Chưa có đồng bộ qua Internet, chuyển thiết bị, bản Android có máy chủ hay PvP. Tiến hóa và các nội dung đang khóa vẫn theo quy định P1. |

**Việc cần làm tiếp theo** là kiểm tra trên Windows với Unity 6000.6.10f1. Chơi từ đảo mới đến sau hướng dẫn, bắt đầu một công việc, thoát rồi mở lại. Đối chiếu tên thủ lĩnh, rồng, tài nguyên và thời gian còn lại. Sau đó xuất bản Windows x64 và thử lại trên máy không cài SDK. Xem [cách mở và kiểm tra](Client/README.md).

## Những lần cập nhật gần nhất

### 17/12/2026 · Tích hợp đảo và lưu tiến trình

- Gộp lối vào Unity. Máy chủ đi kèm dùng một hồ sơ, kiểm tra lệnh và ghi cả kết quả trước khi báo thành công. Dữ liệu thử tạm thời trước đây không có bản lưu để chuyển sang.
- Khi trở lại, **Đảo của tôi** ghi số việc đã xong và số rồng đã lớn thêm từ lần chơi trước. Trong **Thông tin** của nông trại hoặc mỏ đã tích đủ sản lượng, bạn có thể nhờ rồng rảnh đi thu hoạch. Rồng chỉ mang tài nguyên về khi máy chủ xác nhận.
- Giữ các thay đổi giao diện trên [bản cập nhật gần nhất](https://github.com/nldanh13/dravio/commit/bb3f928fa1a54a796cc9586e6dcfd44830bf11aa), gồm ảnh công trình, chân dung rồng, thẻ thông tin gọn hơn và hiệu ứng thưởng bay vào túi.
- Đã thử tạo thủ lĩnh có tên tiếng Việt, dừng tiến trình máy chủ, kết nối lại, gửi lặp, mở hai phiên, lỗi ghi, tệp hỏng và khôi phục sau **48 giờ mô phỏng**. Kiểm tra lại gia đình ba rồng, kỹ năng, tài nguyên và tiến độ xây đảo.
- Đã kiểm tra logic C#, dữ liệu P1, mã giao diện và đóng gói máy chủ. Kiểm tra bằng thư viện tham chiếu và điều khiển giả lập chưa xác nhận hiển thị, âm thanh hoặc cảm ứng trong Unity.
- **Khi cập nhật game**, giữ nguyên thư mục lưu. Không đưa tệp chơi cá nhân vào GitHub.

### 17/12/2026 · Các mốc đã gộp vào bản chung

- [#288](https://github.com/nldanh13/dravio/pull/288) · Nuôi rồng ba giai đoạn, huấn luyện, đội hình gia đình và trận đấu 3D.
- [#287](https://github.com/nldanh13/dravio/pull/287) · Nhà ấp, chọn cặp, di truyền và gia phả.
- [#286](https://github.com/nldanh13/dravio/pull/286) · PvE trên đảo và phát lại trận.
- [#285](https://github.com/nldanh13/dravio/pull/285) · Rồng chuyển tài nguyên.

Các lần sau cập nhật bảng trên cùng và thêm mục mới ngay dưới tiêu đề lịch sử. Ghi ngày, thay đổi người chơi nhìn thấy, phần đã kiểm chứng và việc còn lại.
