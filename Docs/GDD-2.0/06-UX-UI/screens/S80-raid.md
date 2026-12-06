# S80 · `raid` — Đột kích (P3, đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Luật: D14, DIR02, `pvp_rules.json`. Thao tác: `UI_raid_search`, `UI_raid_preview`, `UI_raid_resolve`. Phát lại dùng S42, kết quả dùng S43 dạng đột kích.

## 1. Luật hiển thị lấy từ dữ liệu
| Mục | Giá trị |
|---|---|
| Mở | NC 5, đã liên kết, xong hướng dẫn, khu vực cho phép |
| Ứng viên | 5 đảo; làm mới mỗi 60 giây, **không** làm mới bằng tiền |
| Loại trừ | Chính mình, cùng chủ, cùng liên minh, đang có khiên, khách, đang bị đánh, đã đánh trong 24 giờ |
| Lượt có loot | 3/ngày cho người đánh |
| Thắng | Hạ mọi hộ vệ **và** phá Nhà chính trong 180 giây; không lệnh trực tiếp |
| Loot | 10% phần vượt ngưỡng bảo vệ, trần theo thời đại; chở về mới nhận |
| Hạng | Bắt đầu 1.000, K = 24, mùa 28 ngày, hạng không cộng sức mạnh |

## 2. Bố cục
Bước 1 (tìm): lưới 5 thẻ đảo 280 × 200: tên thủ lĩnh, NC, hạng, sức mạnh tương đối ("Gần bằng", "Mạnh hơn"), loot có thể lấy (theo tài nguyên, đã tính trần). Nút **Làm mới** (đếm 60 giây). Bước 2 (chuẩn bị): như S41, thêm bản đồ đảo đối thủ (ảnh chụp bố cục, tháp và phạm vi) và dòng "Lượt có loot còn {n}/3". Nút **Đột kích**.

Chạm tên thủ lĩnh trên thẻ mở [hồ sơ người chơi](S84-player-card.md); chạm khối hộ vệ ở bước 2 mở [đội hình đối thủ](S85-lineup-inspect.md) tại snapshot.

## 3. Luồng
`UI_raid_search` → chọn thẻ → S41 dạng đột kích → `UI_raid_preview` (khóa đội và chiến thuật, ra `preview_id`) → **Đột kích** → C-14 "Đột kích {tên}? Lượt có loot còn {n}" → `UI_raid_resolve` → S42 → S43 (Thắng/Thua, loot đang chở, đổi hạng).

Lỗi `SHIELD_ACTIVE` (đối thủ vừa có khiên): thẻ chuyển xám "Vừa có khiên", gợi ý làm mới. `RAID_CAP`: "Hết lượt có loot hôm nay. Lượt mới sau {t}.". `REGION_LOCKED`: ẩn hẳn tính năng.

## 4. Chấp nhận
1. Không có nút trả tiền để làm mới hay thêm lượt.
2. Loot hiện đúng phần có thể lấy sau ngưỡng bảo vệ và trần.
