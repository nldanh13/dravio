# Dravio · Nhật ký phát triển

## Đang ở đâu?

**21/12/2026 · Đã tích hợp Colyseus và LOD vào cùng đảo với lịch sử PvE.** Trong Unity, chọn **Dravio → Colyseus → Bật hoặc cập nhật** một lần rồi **Dravio → Chơi Dravio**. Xem [cách cài đặt và kiểm tra](Client/README.md). Để xem lại trận, vào **Đảo của tôi → Lịch sử đấu**.

| Nội dung | Tình trạng hiện tại |
|---|---|
| Chơi tiếp | Máy chủ cục bộ tự mở và đọc lại hồ sơ. Mục **Đảo của tôi** hiện lần lưu, lần chơi trước, việc đang chờ và gợi ý tiếp tục. |
| Kết nối | Có thể bật phòng Colyseus riêng để nhận cập nhật qua WebSocket. Máy chủ C# vẫn xác thực lệnh và ghi hồ sơ. |
| Zoom | Khi nhìn toàn đảo, rồng, thủ lĩnh, thợ xây và cây chuyển thành biểu tượng. Zoom gần để xem lại mô hình chi tiết. |
| Đảo và rồng | Tạo thủ lĩnh, hướng dẫn, xây và nâng cấp, thu hoạch, nhiệm vụ, kho đồ, nuôi, ấp, lai, gia phả, bảo tồn, học và đổi kỹ năng, chế tạo và trang bị. |
| Chiến đấu | Đội tối đa 5 rồng, 20 màn PvE, chiến thuật, XP và thưởng. Đảo lưu 10 trận gần nhất để xem lại 3D hoặc dùng lại đội hình. |
| Lưu tiến trình | Một hồ sơ theo người dùng hệ điều hành trên máy này. Lưu sau từng lệnh và khi công việc hoàn tất. Đồng hồ của máy chủ tính thời gian vắng mặt. |
| Phần còn mở | Chưa xác nhận trực tiếp trong Unity Editor hoặc trên Windows. Chưa có đồng bộ qua Internet, chuyển thiết bị, bản Android có máy chủ hay PvP. Tiến hóa và các nội dung đang khóa vẫn theo quy định P1. |

**Việc cần thử tiếp trên Windows** với Unity 6000.6.10f1

1. Bật Colyseus. Mở lại đảo, đặt trứng vào ổ và kiểm tra thông báo khi đến hạn. Dùng Unity Profiler và Frame Debugger để so số tam giác, lần vẽ và thời gian GPU ở hai mức zoom. Thử thu phóng khi rồng đang mang tài nguyên.
2. Đánh hai trận với hai đội hình khác nhau, cho một rồng đi làm rồi thoát sau khi hiện **Đã lưu**.
3. Mở lại hồ sơ. Xem trận đầu, thử tạm dừng và tua, kiểm tra âm thanh, thanh HP và số vàng khi trở về. Chọn **Dùng lại đội hình** và kiểm tra ô của rồng đang bận.
4. Xuất bản Windows x64 và thử trên máy không cài SDK hoặc Node.js.

## Những lần cập nhật gần nhất

### 21/12/2026 · Phòng Colyseus và zoom toàn đảo

- Dùng chung hồ sơ cho đường kết nối cũ và phòng Colyseus cục bộ. Khi có thay đổi, máy chủ chủ động đẩy trạng thái. Nếu mất mạng, game giữ mã lệnh cũ và đồng bộ lại trước khi gửi tiếp. Chưa triển khai dịch vụ Internet hay mở PvP.
- Zoom xa hơn 190 ô để xem biểu tượng phẳng. Zoom gần hơn 170 ô để khôi phục mô hình. Cây dùng chung một lưới tĩnh, nhân vật dùng một lưới cập nhật theo vị trí. Ẩn bóng và chi tiết nhỏ ở tầm xa. Rồng vẫn di chuyển và thợ vẫn làm việc.
- Đã thử kết nối bằng SDK Colyseus và mã C# dùng trong Unity trên Linux. Máy chủ gửi trạng thái trứng đến hạn khi client đứng chờ. Gửi lặp lệnh nhận rồng rồi mở lại hồ sơ bằng đường kết nối cũ vẫn chỉ có một rồng.
- Đã thêm ba kiểm thử PlayMode cho LOD. Chưa chạy Unity Editor, đo GPU hoặc chạy game trên Windows. Chưa có số liệu FPS thực tế.

### 17/12/2026 · Lịch sử đấu, tua trận và dùng lại đội hình

- Sau hướng dẫn, mở **Lịch sử đấu** từ **Đảo của tôi** hoặc bản đồ **PvE**. Chọn một trận để xem thời điểm đấu, kết quả, chiến thuật, vị trí, HP cuối trận, XP và thưởng. Nếu cùng màn đã có lần thắng trước trong danh sách, bạn có thể so thời gian thắng.
- **Xem lại 3D** hỗ trợ tạm dừng, tua tiến hoặc lùi 5 giây và phát từ đầu. Xem xong sẽ trở lại trận đã chọn. Không dùng lượt thưởng hay cộng XP lần nữa. Bản ghi vượt 64 KiB giữ tóm tắt và đội hình, bỏ phần phát lại.
- **Dùng lại đội hình** mở màn chuẩn bị và giữ các vị trí còn hợp lệ. Ô thiếu rồng báo số ô và tên rồng. Có thể đổi rồng, chỉnh chiến thuật rồi mới bấm đấu. Máy chủ vẫn kiểm tra đội và giới hạn thưởng như trước.
- Giữ nguyên thư mục lưu khi nâng cấp. Hồ sơ cũ mở được và bắt đầu ghi lịch sử từ trận mới đầu tiên. Đã thử mở hồ sơ do máy chủ bản trước tạo, gửi lại lệnh, giữ đúng 10 trong 12 trận và xem lại sau 48 giờ mô phỏng.
- Đã kiểm tra lưu, mở và tua trận ở cả 20 màn với đội 5 rồng. 749 bài kiểm tra .NET và 107 bài Node.js đạt. Một bài tích hợp Editor Bridge bị bỏ qua vì thiếu cấu hình máy chủ thử riêng. Kiểm tra dữ liệu P1 đạt.
- Đã thử máy chủ đóng gói trên Linux và tạo gói máy chủ Windows x64. Mã giao diện đã biên dịch với thư viện tham chiếu Unity. Chưa chạy Unity Editor, PlayMode và bản game Windows thực tế.

### 17/12/2026 · Tích hợp đảo và lưu tiến trình

- Gộp lối vào Unity. Máy chủ đi kèm dùng một hồ sơ, kiểm tra lệnh và ghi cả kết quả trước khi báo thành công. Dữ liệu thử tạm thời trước đây không có bản lưu để chuyển sang.
- Khi trở lại, **Đảo của tôi** ghi số việc đã xong và số rồng đã lớn thêm từ lần chơi trước. Trong **Thông tin** của nông trại hoặc mỏ đã tích đủ sản lượng, bạn có thể nhờ rồng rảnh đi thu hoạch. Rồng chỉ mang tài nguyên về khi máy chủ xác nhận.
- Giữ các thay đổi giao diện trên [bản cập nhật gần nhất](https://github.com/nldanh13/dravio/commit/bb3f928fa1a54a796cc9586e6dcfd44830bf11aa), gồm ảnh công trình, chân dung rồng, thẻ thông tin gọn hơn và hiệu ứng thưởng bay vào túi.
- Đã thử tạo thủ lĩnh có tên tiếng Việt, dừng tiến trình máy chủ, kết nối lại, gửi lặp, mở hai phiên, lỗi ghi, tệp hỏng và khôi phục sau **48 giờ mô phỏng**. Kiểm tra lại gia đình ba rồng, kỹ năng, tài nguyên và tiến độ xây đảo.
- Đã kiểm tra logic C#, dữ liệu P1, mã giao diện và đóng gói máy chủ. Kiểm tra bằng thư viện tham chiếu và điều khiển giả lập chưa xác nhận hiển thị, âm thanh hoặc cảm ứng trong Unity.
- **Khi cập nhật game**, giữ nguyên thư mục lưu. Không đưa tệp chơi cá nhân vào GitHub.

### 17/12/2026 · Các mốc đã gộp vào bản chung

- [#289](https://github.com/nldanh13/dravio/pull/289) · Đảo chung, máy chủ cục bộ, hồ sơ chơi tiếp và nhật ký này.
- [#288](https://github.com/nldanh13/dravio/pull/288) · Nuôi rồng ba giai đoạn, huấn luyện, đội hình gia đình và trận đấu 3D.
- [#287](https://github.com/nldanh13/dravio/pull/287) · Nhà ấp, chọn cặp, di truyền và gia phả.
- [#286](https://github.com/nldanh13/dravio/pull/286) · PvE trên đảo và phát lại trận.
- [#285](https://github.com/nldanh13/dravio/pull/285) · Rồng chuyển tài nguyên.

Các lần sau cập nhật bảng trên cùng và thêm mục mới ngay dưới tiêu đề lịch sử. Ghi ngày, thay đổi người chơi nhìn thấy, phần đã kiểm chứng và việc còn lại.
