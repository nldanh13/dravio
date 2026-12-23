# Dravio Automated Playtester

Công cụ QA. Không sửa code game, `GameData` hay save thật của người chơi.

## Phần 1 · Bot Backend (ngoài Unity, cần .NET 8)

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

Hồ sơ Cày đều dùng đồng hồ ảo nên gọi thẳng lớp phiên của máy chủ trong cùng tiến trình. Tân thủ (phần hướng dẫn) và
Phá game chạy tiến trình máy chủ thật qua stdin/stdout.

## Một nút trong Unity: chạy tất cả

1. Mở dự án `Client` bằng Unity, chờ biên dịch xong.
2. Bấm **Dravio → Kiểm thử → Chạy tất cả kiểm thử** và để cửa sổ Unity ở phía trước tới khi thư mục kết quả tự mở.

Một lượt gồm: bot Backend ở phần 1, `check-all`, `check-ui-lifetime`, `check-culture`, hướng dẫn và mọi màn hình (16:9, 20:9,
tiếng Việt, tiếng Anh, chữ dài +40%), rồi cổng hiệu năng. Cần .NET 8 SDK và Node.js 22 trong PATH.

Kết quả ở `Client/Temp/PlaytestShots/`: `TONG-KET.md` là bảng chung, cạnh đó là ảnh `01_island_16x9_vi.png`… và `performance.csv`.
Unity xóa `Temp/` khi đóng Editor: chép ảnh cần giữ ra chỗ khác trước.

Lượt đo hiệu năng sạch đầu tiên trên máy tự thành mốc, lưu ở `Client/Library/DravioPlaytest/`. Các lượt sau kém mốc quá 10%
thì báo WARN. Muốn đặt mốc mới thì xóa thư mục đó rồi chạy lại.

Mã ở `Client/Assets/_Project/Tests/PlayMode/Playtester/`, menu ở `Client/Assets/_Project/Tests/PlaytestMenu/`.

Ngưỡng (nguồn: `Docs/GDD-2.0/03-Tech/D21-Interface-Measurement.md`, M-10 đến M-12, trừ chỗ ghi QA):

| Số đo | WARN | FAIL |
|---|---|---|
| FPS trung bình | dưới 60 (QA) | dưới 30 |
| 1% low | dưới 30 (QA) | dưới 20 (QA) |
| Thời gian khung | | p95 trên 33,3 ms; quá 5% khung trên 34 ms; quá 1% khung trên 50 ms |
| Draw call cao nhất | trên 150 ở chất lượng medium | trên 150 ở chất lượng low |
| Tam giác cao nhất | trên 150.000 ở medium | trên 150.000 ở low |
| GC mỗi khung | quá 1% khung có cấp phát | trung bình trên 4 KB (QA) |

Số đo trong Editor chỉ để chặn thụt lùi. Kết luận về điện thoại phải đo trên điện thoại.
