# Liên minh, giao thương, skin và sự kiện — baseline 1.5

P3/P4 tắt; không dùng tiền thật. Các giá, giới hạn và ngân sách cần cân bằng.

## Dự án liên minh

| ID | Tên | Cấp hội | Loại | Tổng góp | Buff | Cấp mở sau |
| --- | --- | --- | --- | --- | --- | --- |
| ALP_001 | Dựng cột hội | 1 | gold | 30000 | help_request_display 0% | 2 |
| ALP_002 | Vườn chung | 2 | food | 50000 | production_food_pct 2% | 3 |
| ALP_003 | Kho vật liệu chung | 3 | wood | 75000 | production_wood_pct 2% | 4 |
| ALP_004 | Đường đá liên minh | 4 | stone | 100000 | gather_speed_pct 2% | 5 |
| ALP_005 | Đài trợ giúp | 5 | gold | 150000 | research_speed_pct 2% | 6 |
| ALP_006 | Bến giao lưu | 6 | wood | 200000 | travel_speed_pct 2% | 7 |

## Biên giá và kích thước lô

| Loại | Lô min | Bước | Lô max | Giá min | Giá max | HQ |
| --- | --- | --- | --- | --- | --- | --- |
| wood | 100 | 50 | 10000 | 1 | 4 | 10 |
| stone | 100 | 50 | 10000 | 1 | 5 | 10 |
| food | 100 | 50 | 15000 | 1 | 3 | 10 |
| crystal | 10 | 5 | 500 | 12 | 36 | 15 |

Phí đăng 10 vàng, phí giao dịch 5% làm tròn xuống, 5 listing, 10 giao dịch/ngày, hết hạn 24h. Không giao dịch vật phẩm, rồng hoặc kim cương.

## Skin

| ID | Tên | Giá kim cương | Nguồn | Ngân sách tải MB |
| --- | --- | --- | --- | --- |
| SKIN_001 | Đảo xanh | 0 | default | 0 |
| SKIN_002 | Bờ đá | 0 | ACH_031 | 12 |
| SKIN_003 | Rừng sương | 100 | shop | 12 |
| SKIN_004 | Bãi cát | 150 | shop | 12 |
| SKIN_005 | Tuyết nhẹ | 0 | EVT_WINTER | 12 |

## Sự kiện

| ID | Tên | Lịch | Thời lượng ngày | Mốc thưởng |
| --- | --- | --- | --- | --- |
| EVT_RESEARCH_WEEKEND | Cuối tuần nghiên cứu | first Saturday UTC 00:00 through Monday UTC 00:00 each month | 2 | [] |
| EVT_HARVEST | Mùa thu hoạch | manual 7-day window, at most once per 28 days | 7 | [{"points":20,"reward":{"gold":500}},{"points":60,"reward":{"items":[{"id":"ITM_001","qty":2}]}},{"points":120,"reward":{"diamond":10}}] |
| EVT_CARE | Tuần chăm rồng | manual 7-day window, at most once per 28 days; no overlap with harvest | 7 | [{"points":15,"reward":{"items":[{"id":"ITM_087","qty":1}]}},{"points":50,"reward":{"items":[{"id":"ITM_006","qty":2}]}},{"points":100,"reward":{"diamond":10}}] |
| EVT_WINTER | Đảo tuyết | manual 14-day window; no scheduled live dates | 14 | [{"points":30,"reward":{"gold":1000}},{"points":70,"reward":{"skin_id":"SKIN_005"}}] |

## Xếp hạng

| ID | Điểm min | Thưởng |
| --- | --- | --- |
| SEASON_BRONZE | 0 | {"title_id":"TITLE_BRONZE","gold":500} |
| SEASON_SILVER | 1100 | {"title_id":"TITLE_SILVER","gold":1000} |
| SEASON_GOLD | 1400 | {"title_id":"TITLE_GOLD","gold":2000} |
| SEASON_JADE | 1700 | {"title_id":"TITLE_JADE","gold":4000} |

Chi tiết hợp đồng lai, ACL, trợ giúp, boss, phí và quyền giao dịch ở JSON tương ứng.
