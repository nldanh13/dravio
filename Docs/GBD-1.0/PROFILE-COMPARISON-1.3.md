# So sánh hai profile thiết kế (không production)

Tạo lại hai bảng HQ và công trình từ công thức D24/baseline.py: giá làm tròn 3 chữ số có nghĩa, timer làm tròn giây. Profile release bỏ DIR09/10; experiment giữ hai bậc và giá cửa sổ. Hai profile cùng timer HQ, không bật real-money, P2–P4 tắt. Chỉ là baseline.

| Profile | Phiên/ngày | Ngày đạt HQ25 | Vàng còn | Đá còn |
|---|---:|---:|---:|---:|
| release_candidate | 2 | 189.5 | 20,938,005 | 4,634,620 |
| release_candidate | 3 | 186.33 | 21,114,619 | 4,639,564 |
| release_candidate | 4 | 185.75 | 21,202,063 | 4,645,326 |
| experiment_round2 | 2 | 254 | 14,088,403 | 2,567,054 |
| experiment_round2 | 3 | 249.33 | 14,397,589 | 2,565,751 |
| experiment_round2 | 4 | 248.5 | 14,504,897 | 2,581,161 |

Mô hình giới hạn: 15 phút/bước, 2–4 lượt thu/ngày, chỉ xây HQ và nhà sản xuất vàng/gỗ/đá/tinh thể, không thực hiện nhiệm vụ, cho ăn, lai, tiến hóa, kho, boost, nghiên cứu, chiến đấu, thợ hỗ trợ, hoàn thành miễn phí. Số dư lớn không phải dự báo kinh tế thật; cần full economy. Đây là kết quả mới thay thế báo cáo scheduler cũ, không ép 180 ngày.

## Phân phối rarity qua thế hệ
Mô hình xác suất ghép ngẫu nhiên, thế hệ mới thay thế bố mẹ; không mô phỏng quan hệ huyết thống, chọn lọc, thời gian, chi phí. Legendary thế hệ 1: 0.200%; thế hệ 5: 1.759%; thế hệ 10: 3.87%. Dùng làm cảnh báo drift, chưa đổi tỷ lệ lai vì thiếu dữ liệu cohort và hệ thống đầy đủ.

[Script HQ](../../GameData/GCD-1.0/simulate-hq.mjs) · [Script rarity](../../GameData/GCD-1.0/simulate-rarity-drift.mjs) · [Kết quả JSON](../../GameData/GCD-1.0/validation.json).
