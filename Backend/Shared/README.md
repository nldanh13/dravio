# Luật game C# dùng chung

Mã .NET 8 không phụ thuộc engine, được `Backend/IslandServer` và các bộ test biên dịch thẳng từ nguồn.

- `Core/`: giao thức, cấu hình, chuỗi và tiện ích.
- `Domain/`: luật đảo, rồng, chiến đấu và phép chiếu dữ liệu GameData.
- `tools/`: kiểm dữ liệu nhúng khớp `GameData/` và tạo lại dữ liệu mẫu.

```sh
dotnet test Backend/Shared.Tests
node --test Backend/Shared/tools/tests/*.test.mjs
```

Client Godot không dùng mã này. Khi đổi dạng dữ liệu trên dây, sửa cả `Client/scripts/core/island_codec.gd` rồi chạy `node Client/tools/check-live.mjs`.
