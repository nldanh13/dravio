# 0014. Client dùng Godot 4 Standard, .NET 8 chỉ ở Backend

- Trạng thái: Đang áp dụng
- Ngày: 2026-12-23
- Phạm vi: `Client/`, `Backend/Shared/`, `toolchain.json`, `.github/workflows/`

## Bối cảnh
Client Unity cần giấy phép mới biên dịch được trong CI, nên giao diện chưa bao giờ được kiểm tự động. Chủ dự án quyết định ngày 23/12/2026 chuyển sang Godot 4 và xóa bản Unity.

## Quyết định
- Client viết bằng GDScript trên Godot 4 **Standard**, renderer Compatibility. Không dùng bản .NET, không có C# trong `Client/`.
- Client không tính luật chơi. Nó gửi lệnh tới `Backend/IslandServer` và vẽ snapshot nhận về ([ADR 0001](0001-may-chu-co-tham-quyen.md)).
- Luật C# mà máy chủ biên dịch chung với client Unity trước đây nằm ở `Backend/Shared/`, test ở `Backend/Shared.Tests/`.
- Phiên bản Godot, Node.js và .NET khóa ở `toolchain.json`; `Client/tools/check-toolchain.mjs` chặn lệch phiên bản, C# trong client và tệp Unity.
- Bản Unity cuối cùng nằm ở nhánh `archive/unity-client`.

**Tài liệu đã khóa.** [TECH_ART_UNITY](../GDD-2.0/02-World-Art-Audio/TECH_ART_UNITY.md), [CLIENT_ARCHITECTURE](../GDD-2.0/03-Tech/CLIENT_ARCHITECTURE.md) và một số trang GDD còn viết theo Unity. Chúng được ghim trong `GameData/p1-freeze.json` nên giữ nguyên từng byte. Ở mọi chỗ nói về engine, API Unity, asset import hay workflow Unity thì ADR này thay thế; ngân sách, luật chơi và yêu cầu trải nghiệm vẫn có hiệu lực.

## Phương án đã loại
- Godot bản .NET: dùng lại được C#, nhưng chủ dự án muốn client một ngôn ngữ và bản xuất gọn.
- Giữ `Client/` Unity song song: hai client phải sửa cùng lúc và cảnh báo giấy phép vẫn còn.

## Hệ quả
- CI nạp project, chạy test và chơi hướng dẫn với máy chủ thật mà không cần secret.
- Màn hình, hiệu ứng và công cụ duyệt art của bản Unity phải làm lại. Danh sách còn thiếu ở [Client/README](../../Client/README.md).
- Hằng số giao thức có hai bản, C# và GDScript. Test mã hóa và lượt chơi thật trong CI giữ hai bên khớp nhau.

## Đừng gỡ nếu chưa
Có client khác chơi được trọn P1 với cùng máy chủ.

## Nguồn
`Client/`, `Backend/Shared/`, `.github/workflows/godot-client.yml`, [LICENSING](../LICENSING.md).
