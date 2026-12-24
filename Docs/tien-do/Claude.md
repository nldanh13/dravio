# Claude · Bàn giao tính năng mới

[Lộ trình chung](../LO-TRINH.md) · [Phối hợp](../../PHOI-HOP.md) · [Việc của Codex](Codex.md)

Claude phụ trách tính năng mới và nâng cấp giao diện. Khi một tính năng có tệp sinh tự động, ghi cả đường dẫn tới tệp nguồn và tệp sinh để bên kiểm thử biết phần nào sẽ thay đổi.

## Khi nào Codex có thể thử

Trong mục **Nhắn bên kia** của PR, ghi những gì cần để tái hiện trên đảo thử.

- Điều kiện mở, màn hình bắt đầu và chuỗi thao tác ngắn nhất.
- Trạng thái trước và sau, tên lệnh, kết quả khi lệnh bị từ chối, cách nhận biết tài sản đã thay đổi.
- Phiên bản bản lưu hoặc giao thức nếu có thay đổi, trường hợp cần thử lại khi mở đảo cũ.
- Tệp còn đang sửa, ca đã chạy và ca muốn Codex kiểm tra thêm.

Ví dụ, khi thêm một tính năng có cờ riêng, nêu rõ điều gì phải ẩn ở phiên P1 và cách kiểm tra người chơi giữ nguyên tài sản. Tránh gửi mã mời hoặc bản lưu cá nhân.
