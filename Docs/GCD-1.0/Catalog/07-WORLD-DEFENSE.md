# Quần đảo, phòng thủ, PvP — baseline 1.5

P2/P3 tắt. Tọa độ mẫu game, không phải vị trí người chơi thật.

## 24 điểm bản đồ

| ID | Tên | Loại | Tọa độ | HQ | Tài nguyên | Stock | Hồi (giây) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| POI_001 | Bãi quả Lộc | resource | 3,4 | 3 | food | 1200 | 1800 |
| POI_002 | Rừng Cành Non | resource | 5,2 | 3 | wood | 1200 | 1800 |
| POI_003 | Mỏ đá Vân | resource | 5,6 | 3 | stone | 1200 | 1800 |
| POI_004 | Bãi vàng Cát | resource | 7,4 | 3 | gold | 1200 | 1800 |
| POI_005 | Rừng Gió Nhẹ | resource | 9,2 | 4 | wood | 2400 | 1800 |
| POI_006 | Bờ đá Nâu | resource | 9,6 | 4 | stone | 2400 | 1800 |
| POI_007 | Vườn quả Mây | resource | 12,2 | 7 | food | 4800 | 2700 |
| POI_008 | Lòng suối Vàng | resource | 12,6 | 7 | gold | 4800 | 2700 |
| POI_009 | Mỏ tinh thể Lam | resource | 15,3 | 10 | crystal | 400 | 2700 |
| POI_010 | Rừng Cổ Vân | resource | 15,7 | 10 | wood | 8000 | 2700 |
| POI_011 | Cánh đồng Mộc | resource | 18,2 | 13 | food | 14000 | 3600 |
| POI_012 | Vách đá Ngọc | resource | 18,6 | 13 | stone | 14000 | 3600 |
| POI_013 | Mỏ vàng Bình Minh | resource | 21,2 | 16 | gold | 24000 | 3600 |
| POI_014 | Mỏ tinh thể Sương | resource | 21,6 | 16 | crystal | 1200 | 3600 |
| POI_015 | Rừng Bóng Núi | resource | 25,3 | 19 | wood | 40000 | 7200 |
| POI_016 | Vách đá Vực | resource | 25,7 | 19 | stone | 40000 | 7200 |
| POI_017 | Vườn quả Cổ | resource | 28,2 | 22 | food | 64000 | 7200 |
| POI_018 | Mỏ tinh thể Vực Sâu | resource | 28,6 | 22 | crystal | 3200 | 7200 |
| POI_019 | Bến Khởi Hành | home_anchor | 1,4 | 3 | — | — | — |
| POI_020 | Đảo Đá Trắng | npc | 8,4 | 3 | — | — | — |
| POI_021 | Di tích Cổng Lam | ruin | 16,4 | 10 | — | — | — |
| POI_022 | Đài Quan Sát Cổ | scout | 24,4 | 18 | — | — | — |
| POI_023 | Bãi Góp Sức | community_resource | 20,4 | 13 | wood | 14000 | 3600 |
| POI_024 | Đảo Hội Ngộ | meeting | 30,4 | 22 | — | — | — |

## 26 tuyến

| ID | Từ | Đến | Khoảng cách (ô) | Địa hình | Phương tiện |
| --- | --- | --- | --- | --- | --- |
| RTE_001 | POI_019 | POI_001 | 2 | sea | fly, swim, npc_transport |
| RTE_002 | POI_019 | POI_002 | 4.472 | sea | fly, swim, npc_transport |
| RTE_003 | POI_019 | POI_003 | 4.472 | sea | fly, swim, npc_transport |
| RTE_004 | POI_019 | POI_004 | 6 | sea | fly, swim, npc_transport |
| RTE_005 | POI_004 | POI_020 | 1 | sea | fly, swim, npc_transport |
| RTE_006 | POI_020 | POI_005 | 2.236 | sea | fly, swim, npc_transport |
| RTE_007 | POI_020 | POI_006 | 2.236 | sea | fly, swim, npc_transport |
| RTE_008 | POI_005 | POI_007 | 3 | land | walk, fly, npc_transport |
| RTE_009 | POI_006 | POI_008 | 3 | land | walk, fly, npc_transport |
| RTE_010 | POI_007 | POI_009 | 3.162 | land | walk, fly, npc_transport |
| RTE_011 | POI_008 | POI_010 | 3.162 | land | walk, fly, npc_transport |
| RTE_012 | POI_009 | POI_021 | 1.414 | sea | fly, swim, npc_transport |
| RTE_013 | POI_010 | POI_021 | 3.162 | sea | fly, swim, npc_transport |
| RTE_014 | POI_021 | POI_011 | 2.828 | sea | fly, swim, npc_transport |
| RTE_015 | POI_021 | POI_012 | 2.828 | sea | fly, swim, npc_transport |
| RTE_016 | POI_011 | POI_013 | 3 | land | walk, fly, npc_transport |
| RTE_017 | POI_012 | POI_014 | 3 | land | walk, fly, npc_transport |
| RTE_018 | POI_013 | POI_023 | 2.236 | land | walk, fly, npc_transport |
| RTE_019 | POI_014 | POI_023 | 2.236 | land | walk, fly, npc_transport |
| RTE_020 | POI_023 | POI_022 | 4 | sea | fly, swim, npc_transport |
| RTE_021 | POI_022 | POI_015 | 1.414 | sea | fly, swim, npc_transport |
| RTE_022 | POI_022 | POI_016 | 3.162 | sea | fly, swim, npc_transport |
| RTE_023 | POI_015 | POI_017 | 3.162 | land | walk, fly, npc_transport |
| RTE_024 | POI_016 | POI_018 | 3.162 | land | walk, fly, npc_transport |
| RTE_025 | POI_017 | POI_024 | 2.828 | sea | fly, swim, npc_transport |
| RTE_026 | POI_018 | POI_024 | 2.828 | sea | fly, swim, npc_transport |

## 75 cấp tháp

| ID | Cấp | HQ tối thiểu | HP snapshot | ATK | Tầm | Chu kỳ (s) | Hiệu ứng |
| --- | --- | --- | --- | --- | --- | --- | --- |
| BLD_012 | 1 | 5 | 450 | 35 | 5 | 2.5 | — |
| BLD_012 | 2 | 5 | 495 | 37 | 5 | 2.5 | — |
| BLD_012 | 3 | 5 | 540 | 39 | 5 | 2.5 | — |
| BLD_012 | 4 | 5 | 585 | 41 | 5 | 2.5 | — |
| BLD_012 | 5 | 5 | 630 | 43 | 5 | 2.5 | — |
| BLD_012 | 6 | 6 | 675 | 46 | 5 | 2.5 | — |
| BLD_012 | 7 | 7 | 720 | 48 | 5 | 2.5 | — |
| BLD_012 | 8 | 8 | 765 | 50 | 5 | 2.5 | — |
| BLD_012 | 9 | 9 | 810 | 52 | 5 | 2.5 | — |
| BLD_012 | 10 | 10 | 855 | 54 | 5 | 2.5 | — |
| BLD_012 | 11 | 11 | 900 | 56 | 5 | 2.5 | — |
| BLD_012 | 12 | 12 | 945 | 58 | 5 | 2.5 | — |
| BLD_012 | 13 | 13 | 990 | 60 | 5 | 2.5 | — |
| BLD_012 | 14 | 14 | 1035 | 62 | 5 | 2.5 | — |
| BLD_012 | 15 | 15 | 1080 | 64 | 5 | 2.5 | — |
| BLD_012 | 16 | 16 | 1125 | 67 | 5 | 2.5 | — |
| BLD_012 | 17 | 17 | 1170 | 69 | 5 | 2.5 | — |
| BLD_012 | 18 | 18 | 1215 | 71 | 5 | 2.5 | — |
| BLD_012 | 19 | 19 | 1260 | 73 | 5 | 2.5 | — |
| BLD_012 | 20 | 20 | 1305 | 75 | 5 | 2.5 | — |
| BLD_012 | 21 | 21 | 1350 | 77 | 5 | 2.5 | — |
| BLD_012 | 22 | 22 | 1395 | 79 | 5 | 2.5 | — |
| BLD_012 | 23 | 23 | 1440 | 81 | 5 | 2.5 | — |
| BLD_012 | 24 | 24 | 1485 | 83 | 5 | 2.5 | — |
| BLD_012 | 25 | 25 | 1530 | 85 | 5 | 2.5 | — |
| BLD_013 | 1 | 10 | 800 | 48 | 4 | 3 | — |
| BLD_013 | 2 | 10 | 880 | 51 | 4 | 3 | — |
| BLD_013 | 3 | 10 | 960 | 54 | 4 | 3 | — |
| BLD_013 | 4 | 10 | 1040 | 57 | 4 | 3 | — |
| BLD_013 | 5 | 10 | 1120 | 60 | 4 | 3 | — |
| BLD_013 | 6 | 10 | 1200 | 62 | 4 | 3 | — |
| BLD_013 | 7 | 10 | 1280 | 65 | 4 | 3 | — |
| BLD_013 | 8 | 10 | 1360 | 68 | 4 | 3 | — |
| BLD_013 | 9 | 10 | 1440 | 71 | 4 | 3 | — |
| BLD_013 | 10 | 10 | 1520 | 74 | 4 | 3 | — |
| BLD_013 | 11 | 11 | 1600 | 77 | 4 | 3 | — |
| BLD_013 | 12 | 12 | 1680 | 80 | 4 | 3 | — |
| BLD_013 | 13 | 13 | 1760 | 83 | 4 | 3 | — |
| BLD_013 | 14 | 14 | 1840 | 85 | 4 | 3 | — |
| BLD_013 | 15 | 15 | 1920 | 88 | 4 | 3 | — |
| BLD_013 | 16 | 16 | 2000 | 91 | 4 | 3 | — |
| BLD_013 | 17 | 17 | 2080 | 94 | 4 | 3 | — |
| BLD_013 | 18 | 18 | 2160 | 97 | 4 | 3 | — |
| BLD_013 | 19 | 19 | 2240 | 100 | 4 | 3 | — |
| BLD_013 | 20 | 20 | 2320 | 103 | 4 | 3 | — |
| BLD_013 | 21 | 21 | 2400 | 106 | 4 | 3 | — |
| BLD_013 | 22 | 22 | 2480 | 108 | 4 | 3 | — |
| BLD_013 | 23 | 23 | 2560 | 111 | 4 | 3 | — |
| BLD_013 | 24 | 24 | 2640 | 114 | 4 | 3 | — |
| BLD_013 | 25 | 25 | 2720 | 117 | 4 | 3 | — |
| BLD_014 | 1 | 18 | 650 | 0 | 4 | 0 | ally_def_pct 5% |
| BLD_014 | 2 | 18 | 715 | 0 | 4 | 0 | ally_def_pct 5.3% |
| BLD_014 | 3 | 18 | 780 | 0 | 4 | 0 | ally_def_pct 5.6% |
| BLD_014 | 4 | 18 | 845 | 0 | 4 | 0 | ally_def_pct 5.9% |
| BLD_014 | 5 | 18 | 910 | 0 | 4 | 0 | ally_def_pct 6.2% |
| BLD_014 | 6 | 18 | 975 | 0 | 4 | 0 | ally_def_pct 6.5% |
| BLD_014 | 7 | 18 | 1040 | 0 | 4 | 0 | ally_def_pct 6.8% |
| BLD_014 | 8 | 18 | 1105 | 0 | 4 | 0 | ally_def_pct 7.1% |
| BLD_014 | 9 | 18 | 1170 | 0 | 4 | 0 | ally_def_pct 7.4% |
| BLD_014 | 10 | 18 | 1235 | 0 | 4 | 0 | ally_def_pct 7.699999999999999% |
| BLD_014 | 11 | 18 | 1300 | 0 | 4 | 0 | ally_def_pct 8% |
| BLD_014 | 12 | 18 | 1365 | 0 | 4 | 0 | ally_def_pct 8.3% |
| BLD_014 | 13 | 18 | 1430 | 0 | 4 | 0 | ally_def_pct 8.6% |
| BLD_014 | 14 | 18 | 1495 | 0 | 4 | 0 | ally_def_pct 8.9% |
| BLD_014 | 15 | 18 | 1560 | 0 | 4 | 0 | ally_def_pct 9.2% |
| BLD_014 | 16 | 18 | 1625 | 0 | 4 | 0 | ally_def_pct 9.5% |
| BLD_014 | 17 | 18 | 1690 | 0 | 4 | 0 | ally_def_pct 9.8% |
| BLD_014 | 18 | 18 | 1755 | 0 | 4 | 0 | ally_def_pct 10.1% |
| BLD_014 | 19 | 19 | 1820 | 0 | 4 | 0 | ally_def_pct 10.399999999999999% |
| BLD_014 | 20 | 20 | 1885 | 0 | 4 | 0 | ally_def_pct 10.7% |
| BLD_014 | 21 | 21 | 1950 | 0 | 4 | 0 | ally_def_pct 11% |
| BLD_014 | 22 | 22 | 2015 | 0 | 4 | 0 | ally_def_pct 11.3% |
| BLD_014 | 23 | 23 | 2080 | 0 | 4 | 0 | ally_def_pct 11.6% |
| BLD_014 | 24 | 24 | 2145 | 0 | 4 | 0 | ally_def_pct 11.899999999999999% |
| BLD_014 | 25 | 25 | 2210 | 0 | 4 | 0 | ally_def_pct 12% |

Quy tắc cướp: min phần vượt snapshot, phần vượt hiện tại, 10% phần vượt snapshot, trần thời đại, tải. Chỉ tài nguyên thường, không kim cương. Khiên 72h tân thủ, 12h sau thiệt hại, 24h thua mất loot. Xem pvp_rules.json và mission_rules.json.
