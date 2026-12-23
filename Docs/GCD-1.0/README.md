# GCD 1.0 — baseline nội dung Wings to Light

Ngày 2026-12-06. Nguồn GDD commit `7e3bd426f2507032a70ffdb39cd5e7cc8881804e`. GDD và các DIR đã chốt ưu tiên tuyệt đối. Đây là bản đề xuất có số liệu, **không phải cấu hình production hoặc cân bằng đã xác nhận**. Bản GCD ban đầu không sửa GDD; Consistency 1.3 đồng bộ các luật liên quan. Không sửa Unity, schema Supabase. P2–P4 tắt khi phát hành P1; DIR.09–12 là đề xuất cần xác nhận riêng. Mọi ID nội dung ổn định, tên tiếng Việt không dùng làm khóa; JSON có đơn vị trong tên trường, giá số nguyên, server quyết định thưởng.

## Điểm vào lập trình

[CURRENT](../CURRENT.md) · [Manifest](../../GameData/implementation-profile.json). Bảng dưới là mục lục nội dung, gồm cả thử nghiệm và module chưa mở, không phải danh sách import. Dùng release aliases qua resolver.

## 33 nhóm

| ID | Nhóm | Catalog | Số bản ghi |
|---|---|---|---|
| C01 | Họ và loài rồng | [families](../../GameData/GCD-1.0/families.json), [dragons](../../GameData/GCD-1.0/dragons.json) | 6 / 30 |
| C02 | Hình thái giải phẫu | [families](../../GameData/GCD-1.0/families.json), [dragons](../../GameData/GCD-1.0/dragons.json), [art_assets](../../GameData/GCD-1.0/art_assets.json) | 6 / 30 / 312 |
| C03 | Chỉ số rồng | [dragons](../../GameData/GCD-1.0/dragons.json), [progression_rules](../../GameData/GCD-1.0/progression_rules.json) | 30 / config |
| C04 | Genome allele | [genetics](../../GameData/GCD-1.0/genetics.json) | 23 |
| C05 | Lai tạo | [breeding](../../GameData/GCD-1.0/breeding.json) | 90 |
| C06 | Tiến hóa | [evolutions](../../GameData/GCD-1.0/evolutions.json) | 210 |
| C07 | Nguyên tố | [elements](../../GameData/GCD-1.0/elements.json), [statuses](../../GameData/GCD-1.0/statuses.json) | 9 / 9 |
| C08 | Kỹ năng | [skills](../../GameData/GCD-1.0/skills.json) | 60 |
| C09 | Công trình | [buildings](../../GameData/GCD-1.0/buildings.json) | 17 |
| C10 | Từng cấp | [hq_levels_release](../../GameData/GCD-1.0/hq_levels_release.json), [building_levels_release](../../GameData/GCD-1.0/building_levels_release.json) | 25 / 376 |
| C11 | Chuyên môn | [specializations](../../GameData/GCD-1.0/specializations.json) | 16 |
| C12 | Tài nguyên | [resources](../../GameData/GCD-1.0/resources.json) | 6 |
| C13 | Vật phẩm | [items](../../GameData/GCD-1.0/items.json) | 88 |
| C14 | Trang bị | [equipment](../../GameData/GCD-1.0/equipment.json) | 49 |
| C15 | Chế tạo | [recipes](../../GameData/GCD-1.0/recipes.json) | 41 |
| C16 | Nghiên cứu | [research](../../GameData/GCD-1.0/research.json) | 52 |
| C17 | Hiệu ứng chiến đấu | [statuses](../../GameData/GCD-1.0/statuses.json), [combat_rules](../../GameData/GCD-1.0/combat_rules.json) | 9 / config |
| C18 | Kẻ địch | [enemies](../../GameData/GCD-1.0/enemies.json) | 25 |
| C19 | Boss | [enemies](../../GameData/GCD-1.0/enemies.json) | 25 |
| C20 | PvE | [pve_stages](../../GameData/GCD-1.0/pve_stages.json) | 20 |
| C21 | Địa điểm | [world_locations](../../GameData/GCD-1.0/world_locations.json) | 20 |
| C22 | Tân thủ | [tutorial_steps](../../GameData/GCD-1.0/tutorial_steps.json) | 21 |
| C23 | Nhiệm vụ | [quests](../../GameData/GCD-1.0/quests.json), [reward_tables](../../GameData/GCD-1.0/reward_tables.json) | 100 / 18 |
| C24 | Thành tựu | [achievements](../../GameData/GCD-1.0/achievements.json) | 53 |
| C25 | Phần thưởng | [reward_tables](../../GameData/GCD-1.0/reward_tables.json), [pve_stages](../../GameData/GCD-1.0/pve_stages.json) | 18 / 20 |
| C26 | Trang trí | [decorations](../../GameData/GCD-1.0/decorations.json) | 30 |
| C27 | Giao diện | [ui_screens](../../GameData/GCD-1.0/ui_screens.json) | 41 (30 gốc + 11 chat; 40 UX bổ sung ở catalog riêng) |
| C28 | Asset 3D | [art_assets](../../GameData/GCD-1.0/art_assets.json) | 312 |
| C29 | Animation VFX SFX | [audio_vfx](../../GameData/GCD-1.0/audio_vfx.json) | 24 |
| C30 | Cân bằng | [validation](../../GameData/GCD-1.0/validation.json), [progression_rules](../../GameData/GCD-1.0/progression_rules.json) | config / config |
| C31 | Thông số UX/UI | [ux_specs](../../GameData/GCD-1.0/ux_specs.json) | config |
| C32 | Ngân sách hiệu năng | [perf_budgets](../../GameData/GCD-1.0/perf_budgets.json) | config |
| C33 | Phép đo | [measurements](../../GameData/GCD-1.0/measurements.json) | config |

## Đọc trước khi triển khai

- [Nghiên cứu người chơi](RESEARCH.md)
- [Kiểm tra, giới hạn và bước tiếp theo](VALIDATION.md)
- Hai bậc mỗi cấp công trình và giá HQ cuối game giữ theo bảng baseline mới; đây vẫn là đề xuất DIR.09/10. Bảng building_levels lưu giá mỗi bậc; công trình có sẵn và nông trại đầu miễn phí theo tutorial. Không dùng giá nâng #2 nếu chưa áp giảm 30% GDD.
- Trứng là thực thể riêng, không phải tiền tệ hay vật phẩm stack; không tự tạo rồng khi hết chỗ. Nhận trứng từ quest/PvE phải atomic, có kho chờ.
- Thống kê rồng từ D05 vai trò, độ hiếm cá thể độc lập loài; không thêm nguyên tố mới. Kỹ năng không khóa nguyên tố, không đổi khi tiến hóa. Không chết; cấp/tuổi độc lập. Không tạo tài sản 3D thực trong đợt này.
- Dữ liệu kỹ năng dùng nhóm hiệu ứng, không mặc định đây là các skill đã cân bằng. Các khóa nguồn tổng quát phải được chi tiết hóa trước khi import. Không suy diễn dữ liệu thiếu thành giá trị mặc định server.

## Thông số UX/UI và hiệu năng (C31–C33)

- Dạng máy đọc của [D21 chi tiết](../GDD-2.0/03-Tech/D21-Interface-Detail.md) và [D21 đo lường](../GDD-2.0/03-Tech/D21-Interface-Measurement.md); nếu lệch, tài liệu GDD thắng và JSON phải sửa theo.
- Mỗi thông số có `source_type` (platform / research / proposal), `source_url` khi có nguồn ngoài, `gdd_ref` và `measurement_id` trỏ tới phép đo trong measurements.json.
- Kiểm tra chéo: `node GameData/GCD-1.0/validate-ux.mjs` (ID không trùng, mọi phép đo đều được dùng, số hợp lệ, nguồn ngoài có link).
- CI và test tự động đọc trực tiếp các ngưỡng trong `limit`, không chép số vào code.

## Cập nhật vòng 2

- Bổ sung 30 EX (tổng 210 hình thái tiến hóa), 6 ấn cổ (86 vật phẩm), nguồn vật phẩm và reward entitlement, DAG nghiên cứu. Tân thủ giữ nguyên nội dung nguồn, bước Học viện tùy chọn hoãn đến P2; thợ 3 có đường HQ4.
- Catalog đã cụ thể hóa nhưng **chưa đủ điều kiện import production**. Không thay đổi các flag P2–P4 hoặc luật chốt.

## Vòng bổ sung độ đầy đủ 1.1

Xem [COMPLETENESS-1.1.md](COMPLETENESS-1.1.md) và các catalog mới trong GameData. Thông số mới vẫn là baseline, không dùng production.

## Vòng 1.2

[DETAIL-1.2](DETAIL-1.2.md) — thêm hồ sơ rồng, hình thái, item, gear, công trình, XP, effect spec; [GSD](../GSD-1.0/README.md) và [GBD](../GBD-1.0/README.md) là đặc tả/kiểm chứng ứng viên, không cấu hình production.

## Consistency 1.3 — audit và nguồn truy vết

[CONSISTENCY-1.3](CONSISTENCY-1.3.md) thay thế các ghi chú mâu thuẫn cũ của DETAIL-1.2/COMPLETENESS-1.1. 52 công nghệ, 14 màn, 61 thao tác, 50 mã lỗi, 33 ca chấp nhận chưa chạy. Hai profile dữ liệu đã có bảng riêng nhưng đều fail closed đối với production; không import production.

## Content Depth 1.4 — danh mục đọc trực tiếp

- [Danh mục tiếng Việt](Catalog/README.md): rồng, kỹ năng, vật phẩm/gear/công thức, công trình/cấp, PvE, nhiệm vụ/thành tựu.
- [Báo cáo chiều sâu](CONTENT-DEPTH-1.4.md): 20 kiểm tra thiết kế và 9 kiểm tra độc lập trên catalog; không tuyên bố production. Số bảng thưởng hiện tại: 20.

## Kiểm tra tự động

`node GameData/check-all.mjs` kiểm tra mọi file JSON (envelope, ID trùng, tham chiếu loài/vật phẩm/kỹ năng/địch/họ/nguyên tố/trạng thái, trigger theo [D20 chi tiết](../GDD-2.0/01-Gameplay/D20-Progression-Detail.md) §2) rồi chạy các `validate-*.mjs`. CI chạy lệnh này và kiểm tra liên kết Markdown trên mọi PR (`.github/workflows/gamedata.yml`).

## GCD 1.5 — phần còn thiếu

[DEPTH-1.5](DEPTH-1.5.md) · [Catalog hiện hành](Catalog/README.md). Thêm P2/P3/P4 baseline, 25 quest truyện, 30 màn wireframe, phép thử ngân sách và prototype chiến đấu. Không production. Báo cáo cũ là lịch sử.

## GCD 1.6 — mùa giải và nguồn chi

[SEASONS-ECONOMY-1.6](SEASONS-ECONOMY-1.6.md) — 6 mùa giải, trị thương, phí skill, 40 cấp đại công trình, 12 kịch bản ngân sách; module đều tắt.


## GCD 1.7 — chống lạm phát (thử nghiệm)

[D11-ANTI-INFLATION](../GDD-2.0/01-Gameplay/D11-ANTI-INFLATION.md) · [Catalog](../../GameData/GCD-1.0/anti_inflation_rules.json) · [Mô phỏng 730 ngày](../../GameData/GCD-1.0/simulate-anti-inflation.mjs). 25 mốc tham chiếu, 40 giá thử nghiệm, 75 kịch bản × 1000 seed; không đổi rule/flag cũ, không production.


## GCD 1.8 — rà soát giá và Nhà trị thương

[COST-REVIEW-1.8](COST-REVIEW-1.8.md) · [Catalog ứng viên](../../GameData/GCD-1.0/economy_cost_review.json) · [Mô phỏng 365 ngày](../../GameData/GCD-1.0/simulate-cost-review-365.mjs). Profile riêng disabled, 24 giá HQ, 376 công trình, 110 cấp research, 490 cấp gear, 41 recipe, 210 evolution và 25 cấp Nhà trị thương; không đổi bảng gốc, chưa triển khai.


## GCD 1.9 — chế tạo, thức ăn và nghiên cứu

[CRAFT-FOOD-RESEARCH-1.9](CRAFT-FOOD-RESEARCH-1.9.md) · [Catalog](../../GameData/GCD-1.0/craft_food_research_review.json) · [Validator](../../GameData/GCD-1.0/validate-craft-food-research.mjs). 41 recipe, 115 quote nâng rarity, 27 mức duy trì, 64 cấp XP, 25 ngân sách HQ, 15 quote mua food, 110 cấp nghiên cứu. Profile extension tắt, không chồng giá 1.8; giữ D11.45 và era enhancement.


## GCD 1.10 — Shop

[D19-SHOP-DETAIL](../GDD-2.0/01-Gameplay/D19-SHOP-DETAIL.md) · [41 SKU](../../GameData/GCD-1.0/shop_catalog.json) · [Validator](../../GameData/GCD-1.0/validate-shop-catalog.mjs). 7 tab, giá/cap/phase, UX/transaction/food market; toàn bộ tắt, không tiền thật, không NPC mint tài nguyên.


## Lịch sử baseline GCD 1.0 (PR #38)

[Đối chiếu và hòa giải PR #38](PR38-RECONCILIATION.md) — bảo tồn snapshot gốc trong lịch sử, không khôi phục catalog lỗi thời.

## Đối chiếu bốn catalog lõi và phương án thử P1

- **Cửa PvE đầu tiên.** PVE_001 cần tutorial_done, HQ1, ít nhất một rồng juvenile và sức khỏe ≥40. Lv2 là khuyến nghị. DRG_001 có mốc juvenile 5.400 giây theo catalog. Trong lúc chờ, sau lần cho ăn đầu có thể thử cảnh NPC tự chọn theo [đề xuất tân thủ](../GDD-2.0/00-Product/P1-EXPERIENCE-REVIEW.md). Màn chuẩn bị cần hiển thị lý do thiếu tuổi và thời gian dự kiến theo sinh học thực tế của rồng. Nếu thử trận thật sớm hơn, thiết kế ngoại lệ riêng cho PVE_001 và đối chiếu với luật tuổi, tutorial, replay và thưởng một lần.
- **Boss cuối.** PVE_020 có bốn vị trí địch được dùng, đội gợi ý bốn, điều kiện vào tối thiểu một rồng. Đánh giá thưởng lần đầu theo cả gói gồm 1.857 vàng, 2.321 thức ăn, 1.290 XP cho từng rồng tham gia và các vật phẩm, trong đó có ba cuộn kỹ năng. Thử một dấu hoàn thành Hộ Thần trong Codex từ receipt first-clear hiện có. Mô phỏng đội gợi ý năm trên đội địch hiện tại, rồi thử riêng biến thể năm địch để phân biệt tác động mỗi thay đổi; so thời lượng, timeout, HP còn và khả năng đọc màn hình. Góc camera PvE chuẩn 35° theo cả 20 bản ghi và S42.
- **Sưu tầm.** Hai loài Hỏa là DRG_006 và DRG_013. Mộc, Phong, Ám và Băng mỗi hệ bốn loài. Các hệ còn lại mỗi hệ ba loài. Cả 30 nền loài là Common. Thử mục tiêu khám phá một loài Hỏa qua nguồn trứng hoặc cặp lai xác định, có dấu khám phá trong Codex. Đo thời gian gặp loài Hỏa đầu, số cặp lai thực sự dùng và phân bố độ hiếm cá thể. Quyết định đổi nguyên tố/nền rarity cần kiểm tra tương khắc, nguồn trứng, phân bố qua nhiều thế hệ và các cá thể đã tạo.
- **Nhiệm vụ.** Bản hiện hành có 10 chuỗi × 10 mốc. Mẫu thử gồm ba mục tiêu độc lập: tiến hóa thành công lần đầu, học kỹ năng đầu tiên sau kỹ năng bẩm sinh, trang bị một món hợp lệ lần đầu. Dùng evolve_success cho mục đầu; hai mục còn lại cần event sau commit của skill.learn và gear.equip. Dedupe theo event_id và claim một lần theo UID + quest ID. Chỉ giới thiệu khi đủ điều kiện thực hiện. Dùng ID mới khi thử trên dữ liệu đã có tiến độ, không tái sử dụng entitlement của nhiệm vụ cũ. Trước khi thay chuỗi, kiểm tra tổng XP thủ lĩnh, nguồn vật phẩm, khả năng truy hồi lịch sử và thứ tự mở khóa.

### Xuất thử dữ liệu theo mục đích

Từ thư mục gốc, chạy `node GameData/project-species-skills.mjs server`, `appearance` hoặc `vi` (thay đối số cuối). Công cụ đọc dragons và skills qua resolver đã pin. Mỗi gói có schema, stable ID và SHA-256 riêng. Notes phục vụ biên tập. Khi sửa chuỗi Việt và cập nhật pin nguồn, chỉ hash gói vi đổi. Gói server chứa genome và thông số gameplay, chỉ dùng phía máy chủ. Gói appearance cung cấp các tham số dựng hình, gói vi chứa văn bản được biên tập. Đây là công cụ xuất ở bước build cho hai catalog; tích hợp phân phối Unity/server, các locale khác và việc chọn version cho job/receipt cần được kiểm thử riêng.

## Chuẩn dữ liệu V2
[Đặc tả](../GDD-2.0/00-Product/GAMEDATA-SCHEMA-V2.md): canonical_id/legacy_id, branch_key, effects, duration_seconds, primary_element, message_key. Legacy aliases; không parse tên/mô tả; schema-v2.mjs offline; hybrid experiment gated.
