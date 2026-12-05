# Dravio — GCD 1.0 (baseline nội dung)

**2026-12-06.** Catalog chi tiết do trợ lý chọn theo ủy quyền làm toàn bộ, chưa playtest. Không sửa GDD 2.0; khi mâu thuẫn, [DIR 06/12](../GDD-2.0/01-Gameplay/DIR-2026-12-06-Direction.md) và luật GDD thắng. [Bảng số liệu](../GDD-2.0/Appendix/NUMBERS_BASELINE.md) là chuẩn các công thức đã có. Mọi record JSON có ID ổn định, version 1.0.0-baseline; không dùng tên dịch làm khóa. Đây là dữ liệu thiết kế, chưa migration hoặc adapter Unity.

## Đọc theo nhóm
- [Gen, lai, rồng và tiến hóa](GENETICS.md) — C01–C06
- [Catalog gameplay](CATALOGS.md) — C07–C21, C23–C26
- [Tân thủ](TUTORIAL.md) — C22
- [UI, art, audio](PRODUCTION.md) — C27–C29
- [Quy ước tích hợp](IMPLEMENTATION.md), [kiểm tra cấu trúc và cân bằng](VALIDATION.md) — C30

| Catalog | Tệp | Số bản ghi |
|---|---|---:|
| families | [JSON](../../GameData/families.json) | 6 |
| dragons | [JSON](../../GameData/dragons.json) | 30 |
| evolutions | [JSON](../../GameData/evolutions.json) | 210 |
| skills | [JSON](../../GameData/skills.json) | 62 |
| items | [JSON](../../GameData/items.json) | 84 |
| buildings | [JSON](../../GameData/buildings.json) | 15 |
| equipment | [JSON](../../GameData/equipment.json) | 40 |
| recipes | [JSON](../../GameData/recipes.json) | 41 |
| elements | [JSON](../../GameData/elements.json) | 9 |
| statuses | [JSON](../../GameData/statuses.json) | 9 |
| enemies | [JSON](../../GameData/enemies.json) | 20 |
| bosses | [JSON](../../GameData/bosses.json) | 5 |
| pve | [JSON](../../GameData/pve.json) | 20 |
| quests | [JSON](../../GameData/quests.json) | 145 |
| achievements | [JSON](../../GameData/achievements.json) | 50 |
| decorations | [JSON](../../GameData/decorations.json) | 30 |
| island_skins | [JSON](../../GameData/island_skins.json) | 5 |
| resources | [JSON](../../GameData/resources.json) | 6 |
| gene_loci | [JSON](../../GameData/gene_loci.json) | 23 |
| founder_genomes | [JSON](../../GameData/founder_genomes.json) | 30 |
| breeding_pairs | [JSON](../../GameData/breeding_pairs.json) | 90 |
| genetic_rules | [JSON](../../GameData/genetic_rules.json) | 1 |
| upgrade_rules | [JSON](../../GameData/upgrade_rules.json) | 2 |
| loot_tables | [JSON](../../GameData/loot_tables.json) | 40 |
| building_specializations | [JSON](../../GameData/building_specializations.json) | 16 |
| research | [JSON](../../GameData/research.json) | 49 |
| regions | [JSON](../../GameData/regions.json) | 4 |
| world_nodes | [JSON](../../GameData/world_nodes.json) | 37 |
| world_pois | [JSON](../../GameData/world_pois.json) | 4 |
| world_routes | [JSON](../../GameData/world_routes.json) | 41 |
| ui_screens | [JSON](../../GameData/ui_screens.json) | 30 |
| art_assets | [JSON](../../GameData/art_assets.json) | 417 |
| audio_assets | [JSON](../../GameData/audio_assets.json) | 57 |
| titles | [JSON](../../GameData/titles.json) | 50 |
| cosmetics | [JSON](../../GameData/cosmetics.json) | 10 |
| weekly_rewards | [JSON](../../GameData/weekly_rewards.json) | 5 |
| combat_rules | [JSON](../../GameData/combat_rules.json) | 2 |
| balance_projection | [JSON](../../GameData/balance_projection.json) | 25 |

**Phạm vi bản đầu:** core P0+P1+20 màn PvE; các phần P2–P4 tắt mặc định, equipment cần gate riêng. Không bán tiền thật. Catalog mở rộng không phải cam kết sản xuất toàn bộ asset trong alpha. Phải kiểm thử và duyệt ngân sách sản xuất trước khi bật nội dung.
