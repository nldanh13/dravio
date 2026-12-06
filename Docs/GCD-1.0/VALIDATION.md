# Kiểm tra baseline — vòng 2

## Kết quả

- Kiểm tra tĩnh và DAG: PASS (49 kiểm tra bổ sung).
- Có nguồn tham chiếu cụ thể cho 86 item, 210 tiến hóa gồm 30 EX, 49 node nghiên cứu có DAG (9 thay vì 10 ở era II theo bảng nguồn).
- Tổng timer HQ lý tưởng: 180.92 ngày.
- Mô phỏng lịch xây 15 phút, chạy đến 730 ngày tối đa; giả định và giới hạn xem script.

| Phiên/ngày | HQ đạt | Ngày chạy |
|---|---:|---:|
| 2 | 25 | 254 |
| 3 | 25 | 249 |
| 4 | 25 | 248.25 |

Kết quả trên không phải dự báo thực tế. Mô hình chỉ kiểm tra gold/wood/stone/crystal, xây HQ và nhà sản xuất, không quest, buff, miễn phí, rồng hỗ trợ hay hoạt động khác. Không tự sửa giá để ép đạt mốc. Cần mô phỏng toàn vòng kinh tế, nhiều chiến lược và test cân bằng trước khi nhập dữ liệu.

## Hạn chế
- DIR.09/10/12 are proposals in direction doc but used by baseline; kept marked; compare old single-step scenario before adoption.
- P1 species/gear/quest catalog is not evidence of feasibility; PvE tests and material accessibility need verification.
- E3 and high-level progression have potential level-cap/lineage bottlenecks; verify reachable with genotype, XP and resource simulation.
- Food model assumes buildings equal HQ, no bonuses, automatic maintenance at 144 per adult/day; not an implementation or measured retention.
- Research 49 nodes: missing 1 in original era II count, later prerequisites proposed; DAG verified.
- 210 forms including 30 EX; workload exceeds initial 60 estimate, needs production prioritization.
- Sources for 86 items now enumerated; some generic acquisition assumptions remain, e.g. gear recipes, achievement and reward mechanics; verify full drop/sink balance.
- HQ scheduler is a limited 15-minute step approximation of gold/wood/stone/crystal producer construction with 2/3/4 visits; no food, quests, PvE, buffs, research, builder support, free speedup or full job semantics. Actual HQ25 time may differ substantially.
- No actual combat simulation, full economy simulation, Unity playtest or retention test. Static check PASS does not equal production readiness.

[JSON kết quả](../../GameData/GCD-1.0/validation.json) · [Script tái chạy](../../GameData/GCD-1.0/simulate-hq.mjs)
