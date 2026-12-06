# GCD 1.5 — mở rộng đặc tả các phần còn thiếu

Nguồn main trước sửa: `f5725e5c773e626c02a38963b76cc952cb7a5e59`. Tất cả thay đổi là baseline đề xuất; P2–P4 và deployment giữ tắt.

| Nhóm | Bổ sung |
| --- | --- |
| Rồng | 30 bộ chỉ số riêng và bẩm sinh, trong giới hạn sai lệch so với vai trò |
| Tiến hóa | 210 tên và brief, material/shape/VFX và tiêu chí art |
| Thế giới | 1 region, 24 POI, 26 tuyến, 8 tier tài nguyên, mission state |
| PvP | 75 cấp tháp, loot, khiên, matchmaking, rating |
| Liên minh | 4 vai trò, 6 dự án, 1 boss, help/donation |
| Chợ | 4 loại hàng, phí và giá, hợp đồng lai |
| Skin/sự kiện | 5 skin, 4 event, 4 mốc mùa và title |
| Truyện | 5 chương, 25 quest (125 quest tổng cộng tính cả 100 mốc cũ) |
| UI | 30 màn, 103 action, 59 lỗi, 42 ca kiểm thử đặc tả |
| Art/audio | 78 animation brief, 24 cue brief; chưa có asset thực |

## Kiểm tra

- PASS: 24 connected POIs
- PASS: no diamond node
- PASS: resource tiers and crystal unlock
- PASS: 75 defense level records and research references
- PASS: five skins, no gameplay effect
- PASS: all event item rewards reference existing items
- PASS: all later feature gates disabled
- PASS: boss enemy exists
- PASS: role permission and help caps
- PASS: 30 distinct dragon stat tuples
- PASS: bounded species stat deviations
- PASS: all innate skill references enabled P1
- PASS: 210 distinct form names and matching visual refs
- PASS: no change to body bounds
- PASS: 25 story quests with existing progress events
- PASS: story reward entitlements unique
- PASS: 78 animation specifications, no simulation dependence
- PASS: tower counts consistent with buildings
- PASS: Screen action references
- PASS: Localized action errors
- PASS: Wireframe regions fit canvas
- PASS: Story grant source feature defined
- PASS: Sequential alliance projects unlock next level
- PASS: Event skins resolve
- PASS: Season title definitions
- PASS: 10Hz repeated sample deterministic

30.000 phép tính loot/phí/help không vi phạm; đồ thị 24 điểm liên thông. Không phải test đồng thời DB. 42 ca acceptance chưa chạy runtime.

## Ngân sách 365 ngày

| Phiên/ngày | Hành vi | Ngày HQ25 | Vàng cuối năm | Thức ăn cuối năm |
| --- | --- | --- | --- | --- |
| 2 | active | 196 | 65883973 | 4254494 |
| 2 | casual | 197 | 65621803 | 11099528 |
| 3 | active | 190.67 | 67650399 | 4330006 |
| 3 | casual | 190.67 | 67654343 | 11176189 |
| 4 | active | 191 | 67804327 | 4367762 |
| 4 | casual | 190.75 | 67790689 | 11214188 |

Budget stress test, not actual player simulation: 15-minute production/construction; fixed visit schedules, assumed roster growth and PvE success from HQ/day gates; budget debits for care, XP, breeding, evolution, and crafting, not real biological eligibility or job resolution. No quests, weekly rewards, gear enhancement, expansions, research, trade, raid or speedups; no catchup discount. No claimed actual combat or inheritance.

Dư vàng lớn: không khóa balance; cần mô hình nguồn/sink và điều kiện sở hữu thật.

## Prototype chiến đấu 10Hz

180 kịch bản, 136 thắng, 85 trong 30–90s; một mẫu chạy lại trùng kết quả. PVE_004 và PVE_020 0/9; đây là cảnh báo, không phải kết luận tỷ lệ thắng thật. Chưa tự chỉnh số để ép đạt.

10Hz prototype: movement toward nearest enemy, windup, basic attacks, selected active effects, basic passive stats, seeded order, boss phases. Single innate skill per player; no complete elemental statuses/reactions, collision/pathfinding, gear, loadouts, all tactics/AI selectors, reflect, crit, accuracy, full stacking or runtime integration. JSON character length is not compressed replay byte size. No CPU benchmark. Not production battle engine or measured win rate.

## Giới hạn và quyết định mới

- Các số chỉ số loài, bẩm sinh, giá chợ, giá/dự án liên minh, tower, event, story rewards, tên evolution và bố cục do tác giả đề xuất. Không sửa luật lõi GDD hay bật production.
- Chưa sản xuất model/rig/texture/animation/audio; wireframe chỉ bố cục thô; UI chi tiết từng màn cần thiết kế hình ảnh và test thiết bị.
- Chưa có mô phỏng lai nhiều thế hệ có phả hệ; prototype combat chưa đủ all mechanics; ngân sách chưa mô phỏng toàn bộ game. Chưa có Unity/Supabase, race/RLS và playtest. Không đánh dấu hoàn thiện production.

## Đồng bộ cập nhật song song trên main

Main đã có bộ UX/UI 68 wireframe và AN01–AN06 tại commit `b88d5f527632836c6acf12a824eb3a32beeec49b`. Bộ đó là nguồn chính thức về layout, rig, marker và clip; 30 màn GSD là **tập con mô phỏng hợp đồng thao tác**, không phải tổng số màn hay thay thế UX. `animation_clip_specs.json` được dẫn xuất 78 clip rồng (6 rig × 13 clip) từ `animation_specs.json`, không dùng timing độc lập. Hiệu lực animation không điều khiển kết quả server. Bản đồ tên màn alias lưu trong wireframes.json; cần nhập UI contracts vào UX đầy đủ khi triển khai.
