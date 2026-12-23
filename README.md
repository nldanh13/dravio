# Dravio

**[Nhật ký phát triển và việc tiếp theo](NHAT-KY.md)** · [Mở dự án Unity](Client/README.md) · [Tải mã nguồn mới nhất](https://github.com/nldanh13/dravio/archive/refs/heads/main.zip)

Mở `Client` bằng Unity 6000.6.10f1 với .NET SDK 8 và chọn **Dravio → Chơi Dravio**. Máy chủ đi kèm tự mở đảo cá nhân trên máy tính. Vào **Đảo của tôi** để xem lần lưu gần nhất, tiếp tục công việc, nuôi và huấn luyện rồng hoặc xếp đội PvE.

- [Mục lục GDD 2.0](Docs/GDD-2.0/README.md)
- [Thiết kế tổng thể](Docs/GDD-2.0/MASTER_GDD.md)
- [Sổ quyết định](Docs/GDD-2.0/DESIGN_DECISIONS.md)
- [Lịch sử tài liệu thiết kế](Docs/GDD-2.0/CHANGELOG.md)

GDD 2.0 là tài liệu nền. Bản chơi đơn hiện dùng máy chủ cục bộ. Bộ tích hợp Auth/HTTP/PostgreSQL 015 vẫn dành cho kiểm thử giao thức. Dữ liệu cá nhân chưa đồng bộ lên Internet.

**Người mới: đọc [Đọc nhanh Dravio](Docs/DOC-NHANH.md) trước** (5 phút, lời thường, có giải thích viết tắt và danh sách phần đang tạm dừng).

## Bắt đầu triển khai

**[CURRENT — Luật và cấu hình hiện hành](Docs/CURRENT.md)** · [Manifest profile duy nhất](GameData/implementation-profile.json) · [Hướng dẫn người và AI](AGENTS.md). Dùng resolver, không nhập JSON theo glob. Baseline chỉ cho lập trình/test, chưa production.

- [Mở client Unity và tạo scene khởi động](Client/README.md).
- [Chạy backend disposable](Backend/vs1/README.md).
- [Cầu nối và kiểm thử client C#](Client/Integration/README.md).
- [Quyết định kiến trúc (ADR)](Docs/adr/README.md): đọc trước khi gỡ một chỗ trông phức tạp. [Giấy phép tài nguyên và thư viện](Docs/LICENSING.md).

Các mô tả tiến độ lịch sử trong tài liệu thiết kế không thay thế bằng chứng tại commit đang kiểm tra. Kiểm thử Node, DB hoặc .NET không xác nhận giao diện Unity, APK hay thiết bị Android.

## Dữ liệu và đặc tả

- [GCD — Danh mục nội dung, cân bằng và Shop](Docs/GCD-1.0/README.md)
- [GSD — Đặc tả hệ thống](Docs/GSD-1.0/README.md)
- [GBD — Kiểm chứng và mô phỏng](Docs/GBD-1.0/README.md)
- [GameData](GameData/)

Kiểm tra dữ liệu và tài liệu: `node GameData/check-all.mjs`.
