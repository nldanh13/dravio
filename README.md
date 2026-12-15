# Dravio

Dự án game Dravio: thiết kế GDD 2.0, dữ liệu có phiên bản, client Unity và backend local để kiểm chứng P0–P1.

- [Mục lục GDD 2.0](Docs/GDD-2.0/README.md)
- [Thiết kế tổng thể](Docs/GDD-2.0/MASTER_GDD.md)
- [Sổ quyết định](Docs/GDD-2.0/DESIGN_DECISIONS.md)
- [Nhật ký thay đổi](Docs/GDD-2.0/CHANGELOG.md)

GDD 2.0 là tài liệu nền. Client đã có cầu nối C# tới Auth/HTTP/PostgreSQL local với giao diện Canvas cho tutorial và năm thao tác sau tutorial, cùng chế độ demo dữ liệu giả cho các màn chưa tích hợp; backend có các giao dịch tutorial, xây dựng và inventory trong fixture disposable. Phạm vi đã chạy và commit được kiểm chứng nằm trong [bằng chứng backend](Backend/vs1/EVIDENCE.md). Các catalog và fixture chưa được duyệt triển khai production.

**Người mới: đọc [Đọc nhanh Dravio](Docs/DOC-NHANH.md) trước** (5 phút, lời thường, có giải thích viết tắt và danh sách phần đang tạm dừng).

## Bắt đầu triển khai

**[CURRENT — Luật và cấu hình hiện hành](Docs/CURRENT.md)** · [Manifest profile duy nhất](GameData/implementation-profile.json) · [Hướng dẫn người và AI](AGENTS.md). Dùng resolver, không nhập JSON theo glob. Baseline chỉ cho lập trình/test, chưa production.

- [Mở client Unity và tạo scene khởi động](Client/README.md).
- [Chạy backend disposable](Backend/vs1/README.md).
- [Cầu nối và kiểm thử client C#](Client/Integration/README.md).

Các mô tả tiến độ lịch sử trong tài liệu thiết kế không thay thế bằng chứng tại commit đang kiểm tra. Kiểm thử Node, DB hoặc .NET không xác nhận giao diện Unity, APK hay thiết bị Android.

## Dữ liệu và đặc tả

- [GCD — Danh mục nội dung, cân bằng và Shop](Docs/GCD-1.0/README.md)
- [GSD — Đặc tả hệ thống](Docs/GSD-1.0/README.md)
- [GBD — Kiểm chứng và mô phỏng](Docs/GBD-1.0/README.md)
- [GameData](GameData/)

Kiểm tra dữ liệu và tài liệu: `node GameData/check-all.mjs`.
