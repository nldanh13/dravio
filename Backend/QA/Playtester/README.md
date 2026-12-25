# Wings to Light Automated Playtester

Công cụ QA. Không sửa code game, `GameData` hay save thật của người chơi.

## Bot Backend (cần .NET 8)

```
dotnet run --project Backend/QA/Playtester -c Release
```

Chạy cả ba hồ sơ trên `Backend/IslandServer` thật. Thoát mã 0 khi không vi phạm bất biến nào, mã 1 khi có.
Báo cáo nằm ở `Backend/QA/Playtester/out/` (ngoài git): `report.md`, `grinder.csv`.

| Hồ sơ | Chạy riêng |
|---|---|
| Tân thủ | thêm `-- newbie` |
| Cày đều 30 ngày | thêm `-- grinder` |
| Phá game | thêm `-- chaos --seed 7 --commands 500` |

Bot cày đều đánh lại màn đã thắng cho hết lượt có thưởng và bồi dưỡng 5 rồng mạnh nhất bằng thức ăn dư, mỗi phiên một lần.

Hồ sơ Cày đều dùng đồng hồ ảo nên gọi thẳng lớp phiên của máy chủ trong cùng tiến trình. Tân thủ (phần hướng dẫn) và
Phá game chạy tiến trình máy chủ thật qua stdin/stdout.

## Kiểm thử client

Client Godot có bộ kiểm riêng: test GDScript, chơi hướng dẫn qua mạng và chơi bằng cú chạm có chụp ảnh. Xem [Client/README](../../../Client/README.md).

Client Godot chưa có cổng đo FPS, draw call và GC như bản Unity cũ. Ngưỡng nằm ở `Docs/GDD-2.0/03-Tech/D21-Interface-Measurement.md`, mục M-10 đến M-12. Kết luận về hiệu năng điện thoại phải đo trên điện thoại.
