# Dravio — Game Design Document

Kho tài liệu thiết kế Dravio, bản GDD 2.0.

- [Mục lục GDD 2.0](Docs/GDD-2.0/README.md)
- [Thiết kế tổng thể](Docs/GDD-2.0/MASTER_GDD.md)
- [Sổ quyết định](Docs/GDD-2.0/DESIGN_DECISIONS.md)
- [Nhật ký thay đổi](Docs/GDD-2.0/CHANGELOG.md)

Dravio là repository độc lập dành cho tài liệu thiết kế, đặc tả kỹ thuật và dữ liệu trò chơi. GDD 2.0 là tài liệu nền; các catalog và mô phỏng trong GameData là dữ liệu thiết kế có phiên bản, chưa được duyệt triển khai production.

**Người mới: đọc [Đọc nhanh Dravio](Docs/DOC-NHANH.md) trước** (5 phút, lời thường, có giải thích viết tắt và danh sách phần đang tạm dừng).

## Bắt đầu triển khai

**[CURRENT — Luật và cấu hình hiện hành](Docs/CURRENT.md)** · [Manifest profile duy nhất](GameData/implementation-profile.json) · [Hướng dẫn người và AI](AGENTS.md). Dùng resolver, không nhập JSON theo glob. Baseline chỉ cho lập trình/test, chưa production.

## Dữ liệu và đặc tả

- [GCD — Danh mục nội dung, cân bằng và Shop](Docs/GCD-1.0/README.md)
- [GSD — Đặc tả hệ thống](Docs/GSD-1.0/README.md)
- [GBD — Kiểm chứng và mô phỏng](Docs/GBD-1.0/README.md)
- [GameData](GameData/)

Kiểm tra dữ liệu và tài liệu: `node GameData/check-all.mjs`.
