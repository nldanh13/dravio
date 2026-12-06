# S71 · `defense` — Phòng thủ (P3, đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Luật: D14, D21.30, `pvp_rules.json`, `defense_tower_levels.json`. Thao tác: `UI_defense_assign`, `UI_defense_save`, `UI_defense_activate`.

## 1. Luật hiển thị lấy từ dữ liệu
| Mục | Giá trị |
|---|---|
| Mở | Nhà chính 5, đã liên kết tài khoản, xong hướng dẫn |
| Hộ vệ | Tối đa 5 rồng |
| Bố cục | 5 ô, mở ở NC 1 · 1 · 10 · 18 · 25; đổi bố cục có chờ 24 giờ (D21.09–10) |
| Tháp | Tháp canh BLD_012 (1 ở NC 5, 2 ở NC 15), Tháp hộ vệ BLD_013, Trạm hỗ trợ BLD_014 |
| Khiên | Tân thủ 72 giờ · sau khi bị phá 12 giờ · sau khi mất loot 24 giờ; gộp lấy mốc xa nhất |
| Bị cướp tối đa | 3 lần/ngày; 10% phần vượt ngưỡng bảo vệ, có trần theo thời đại |

## 2. Bố cục
Đảo ở chế độ xem phòng thủ (thay L1): công trình mờ, tháp sáng với **vòng phạm vi** (tô bán trong suốt + viền nét, có hoa văn ở chế độ mù màu). Trên: ← · "Phòng thủ" · tab bố cục 1–5 (ô khóa có "NC {n}") · khiên "Khiên còn {t}" · ×. Trái: 5 ô hộ vệ 96 dp. Dưới: nút **Lưu bố cục** và **Dùng bố cục này**. Phải (thu gọn được): "Giới hạn bị cướp hôm nay {n}/3", "Có thể mất tối đa: {bảng theo tài nguyên}", báo cáo phòng thủ gần nhất (→ hộp thư tab Báo cáo).

## 3. Luồng
| Việc | Kết quả |
|---|---|
| Gán hộ vệ | Chạm ô → chọn rồng → `UI_defense_assign` (gửi cả danh sách) |
| Sửa bố cục | Kéo tháp như S25 (lưới, đỏ khi chồng) → **Lưu bố cục** → `UI_defense_save` với `revision` |
| Đổi bố cục đang dùng | **Dùng bố cục này** → C-14 "Đổi bố cục? Lần đổi kế sau 24 giờ" → `UI_defense_activate`; đang chờ: nút khóa "Đổi được sau {t}" |
| Xem phạm vi | Chạm tháp → vòng phạm vi + số "{n} ô", tấn công, nhịp bắn |

## 4. Không làm
Không dự báo "ai sắp đánh", không hiện người đang tìm mình, không bán khiên bằng kim cương (D21.30).

## 5. Chấp nhận
1. Bố cục đang dùng luôn ghi rõ ở tab.
2. Mọi vòng phạm vi đọc được không cần màu.
