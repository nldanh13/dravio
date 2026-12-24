# Wings to Light

> Tên cũ của game là **Dravio** (đến 23/12/2026). Repo đã đổi thành `wingstolight`; thư mục, namespace và mã nội bộ vẫn giữ tên cũ.

**[Nhật ký phát triển và việc tiếp theo](NHAT-KY.md)** · [Mở client Godot](Client/README.md) · [Tải mã nguồn mới nhất](https://github.com/nldanh13/wingstolight/archive/refs/heads/main.zip)

Client dùng **Godot 4.8 Standard** (GDScript, không dùng bản .NET), công cụ dùng **Node.js 22**, và **.NET 8 chỉ dành cho `Backend/`**. Để chơi trên máy tính với máy chủ thật:

```sh
dotnet build -c Release Backend/IslandServer
npm ci --prefix Backend/Realtime
node Client/tools/play-local.mjs
```

Hiện chơi được trọn hướng dẫn 11 bước, xây và nâng công trình, thu hoạch, cho rồng ăn và nhận nhiệm vụ. Những màn chưa chuyển từ bản Unity được liệt kê trong [Client/README](Client/README.md). Bản Unity cũ nằm ở nhánh `archive/unity-client`.

- [Mục lục GDD 2.0](Docs/GDD-2.0/README.md)
- [Thiết kế tổng thể](Docs/GDD-2.0/MASTER_GDD.md)
- [Sổ quyết định](Docs/GDD-2.0/DESIGN_DECISIONS.md)
- [Lịch sử tài liệu thiết kế](Docs/GDD-2.0/CHANGELOG.md)

GDD 2.0 là tài liệu nền. Bản chơi đơn hiện dùng máy chủ cục bộ. Bộ tích hợp Auth/HTTP/PostgreSQL 015 vẫn dành cho kiểm thử giao thức. Dữ liệu cá nhân chưa đồng bộ lên Internet.

**Người mới: đọc [Đọc nhanh Wings to Light](Docs/DOC-NHANH.md) trước** (5 phút, lời thường, có giải thích viết tắt và danh sách phần đang tạm dừng).

## Bắt đầu triển khai

**[CURRENT — Luật và cấu hình hiện hành](Docs/CURRENT.md)** · [Manifest profile duy nhất](GameData/implementation-profile.json) · [Hướng dẫn người và AI](AGENTS.md). Trước khi sửa code, đọc [cách Claude và ChatGPT làm chung](PHOI-HOP.md). Dùng resolver, không nhập JSON theo glob. Baseline chỉ cho lập trình/test, chưa production.

- [Mở và chạy client Godot 4 Standard](Client/README.md).
- [Chạy backend disposable](Backend/vs1/README.md).
- [Luật game C# dùng chung của máy chủ](Backend/Shared/README.md) và [bộ kiểm thử C# cho backend disposable](Backend/vs1/Integration/README.md).
- [Quyết định kiến trúc (ADR)](Docs/adr/README.md): đọc trước khi gỡ một chỗ trông phức tạp. [Giấy phép tài nguyên và thư viện](Docs/LICENSING.md).

Các mô tả tiến độ lịch sử trong tài liệu thiết kế không thay thế bằng chứng tại commit đang kiểm tra. Kiểm thử Node, DB hoặc .NET không xác nhận giao diện Godot, APK hay thiết bị Android.

## Dữ liệu và đặc tả

- [GCD — Danh mục nội dung, cân bằng và Shop](Docs/GCD-1.0/README.md)
- [GSD — Đặc tả hệ thống](Docs/GSD-1.0/README.md)
- [GBD — Kiểm chứng và mô phỏng](Docs/GBD-1.0/README.md)
- [GameData](GameData/)

Kiểm tra dữ liệu và tài liệu: `node GameData/check-all.mjs`.
