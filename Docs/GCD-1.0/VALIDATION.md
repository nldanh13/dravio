# Báo cáo kiểm tra tự động (baseline)

- ID, tham chiếu được liệt kê trong `validation.json`, tổng xác suất giống lai, số ô đội hình, số cấp kỹ năng, giá công trình: **PASS**.
- Tổng thời gian xây HQ lý tưởng: 180.92 ngày, không gồm chờ đủ tài nguyên, thời gian rảnh, tăng tốc.
- Kiểm tra nhạy thu hoạch thức ăn theo 2/3/4 phiên/ngày: xem [validation.json](../../GameData/GCD-1.0/validation.json).

## Hạn chế và cổng tiếp theo

- Only static reference checks and idealized food throughput; no complete event-driven simulation, no actual combat or playtest.
- DIR.09/10/12 are proposals in direction doc but used by baseline; kept marked; compare old single-step scenario before adoption.
- D12 source era II table appears to contain 9 instead of declared 10 nodes; no invented official missing node; research prerequisite text is not yet machine DAG.
- 30 species × 6 evolution forms = 180 forms (more than prior 60 estimate); asset workload must be cut into waves before release.
- Gear, scroll sources, exact stage difficulty, all 40 recipes and UX are proposals; generic source labels need per-item drop table audit.
- P1 species/gear/quest catalog is not evidence of feasibility; PvE tests and material accessibility need verification.
- E3 and high-level progression have potential level-cap/lineage bottlenecks; verify reachable with genotype, XP and resource simulation.
- Food model assumes buildings equal HQ, no bonuses, automatic maintenance at 144 per adult/day; not an implementation or measured retention.

Không dùng catalog làm seed production trước khi có JSON Schema, validator CI, DAG điều kiện chính xác, bảng nguồn/sink từng item, simulation kinh tế 180 ngày với job scheduling, breeding Monte Carlo, combat engine và playtest.
