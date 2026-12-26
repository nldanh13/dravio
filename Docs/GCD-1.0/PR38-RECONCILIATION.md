# PR #38 — hợp nhất lịch sử GCD 1.0

Ngày 2026-12-06. PR #38 là baseline thiết kế cũ C01–C30, không phải cấu hình triển khai. Người dùng yêu cầu merge toàn bộ PR trong repository Wings to Light. Bản gốc được giữ nguyên tại [commit lịch sử 358b077](https://github.com/nldanh13/wingstolight/tree/358b07780024263f44304c1cc63ef03ed98d2586); commit hòa giải dùng cả head gốc và main làm cha để bảo tồn lịch sử Git, **không đưa lại catalog cũ vào đường dẫn đang hoạt động**.

## Chính sách giải quyết xung đột

- Giữ nguyên toàn bộ cây main tại 98be36ed4dbe309f8778e01f833a7c17b0bbc6a3, kể cả GCD 1.7–1.10, animation và UX/UI; chỉ thêm ghi chú này và liên kết ở mục lục GCD. Không ghi đè 48 đường dẫn PR bằng dữ liệu cũ.
- Catalog cũ có ID DRG001/F01, 216 hình thái, 62 skill, 84 item, 40 gear, 49 research; catalog hiện hành dùng cấu trúc và ID đã kiểm tra lại, 210 hình thái, 60 skill, 88 item, 49 gear, 52 research. Không ghép ID hay chuyển save theo tên. Các giá HQ/XP, tutorial, EX2, phase và tài nguyên trong bản cũ không được áp trở lại.
- Bảng dưới là **điểm tham chiếu chủ đề** của từng file cũ, không tuyên bố tương đương từng dòng, không import hoặc migration. Các ý tưởng/giá trị không còn trong catalog mới vẫn có thể xem từ snapshot gốc. Không kích hoạt tính năng, không đổi giá, không triển khai.

| File PR #38 (lịch sử) | Tham chiếu hiện hành |
|---|---|
| [Docs/GCD-1.0/CATALOGS.md](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/Docs/GCD-1.0/CATALOGS.md) | `Docs/GCD-1.0/Catalog/README.md`, `Docs/GCD-1.0/README.md` |
| [Docs/GCD-1.0/GENETICS.md](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/Docs/GCD-1.0/GENETICS.md) | `GameData/GCD-1.0/genetics.json`, `GameData/GCD-1.0/genetics_rules.json`, `Docs/GCD-1.0/CONSISTENCY-1.3.md` |
| [Docs/GCD-1.0/IMPLEMENTATION.md](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/Docs/GCD-1.0/IMPLEMENTATION.md) | `Docs/GSD-1.0/README.md`, `Docs/GCD-1.0/CONSISTENCY-1.3.md` |
| [Docs/GCD-1.0/PRODUCTION.md](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/Docs/GCD-1.0/PRODUCTION.md) | `Docs/GDD-2.0/06-UX-UI/README.md`, `GameData/GCD-1.0/art_assets.json`, `GameData/GCD-1.0/audio_vfx.json` |
| [Docs/GCD-1.0/README.md](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/Docs/GCD-1.0/README.md) | `Docs/GCD-1.0/README.md` |
| [Docs/GCD-1.0/REVIEW-NOTES.md](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/Docs/GCD-1.0/REVIEW-NOTES.md) | `Docs/GCD-1.0/CONSISTENCY-1.3.md`, `Docs/GCD-1.0/VALIDATION.md` |
| [Docs/GCD-1.0/TUTORIAL.md](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/Docs/GCD-1.0/TUTORIAL.md) | `GameData/GCD-1.0/tutorial_steps.json`, `Docs/GCD-1.0/VALIDATION.md` |
| [Docs/GCD-1.0/VALIDATION.md](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/Docs/GCD-1.0/VALIDATION.md) | `Docs/GCD-1.0/VALIDATION.md` |
| [GameData/achievements.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/achievements.json) | `GameData/GCD-1.0/achievements.json` |
| [GameData/art_assets.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/art_assets.json) | `GameData/GCD-1.0/art_assets.json` |
| [GameData/audio_assets.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/audio_assets.json) | `GameData/GCD-1.0/audio_vfx.json`, `GameData/GCD-1.0/sound_cue_specs.json` |
| [GameData/balance_projection.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/balance_projection.json) | `GameData/GCD-1.0/validation.json`, `GameData/GCD-1.0/simulate-hq.mjs`, `GameData/GCD-1.0/simulate-budget-365.mjs`, `GameData/GCD-1.0/anti_inflation_rules.json`, `GameData/GCD-1.0/simulate-cost-review-365.mjs` |
| [GameData/bosses.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/bosses.json) | `GameData/GCD-1.0/enemies.json`, `GameData/GCD-1.0/boss_profiles.json` |
| [GameData/breeding_pairs.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/breeding_pairs.json) | `GameData/GCD-1.0/breeding.json`, `GameData/GCD-1.0/genetics_rules.json`, `GameData/GCD-1.0/cross_breeding_rules.json` |
| [GameData/building_specializations.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/building_specializations.json) | `GameData/GCD-1.0/specializations.json` |
| [GameData/buildings.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/buildings.json) | `GameData/GCD-1.0/buildings.json` |
| [GameData/combat_rules.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/combat_rules.json) | `GameData/GCD-1.0/combat_rules.json` |
| [GameData/cosmetics.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/cosmetics.json) | `GameData/GCD-1.0/decorations.json`, `GameData/GCD-1.0/island_skins.json`, `GameData/GCD-1.0/title_defs.json` |
| [GameData/decorations.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/decorations.json) | `GameData/GCD-1.0/decorations.json` |
| [GameData/dragons.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/dragons.json) | `GameData/GCD-1.0/dragons.json` |
| [GameData/elements.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/elements.json) | `GameData/GCD-1.0/elements.json` |
| [GameData/enemies.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/enemies.json) | `GameData/GCD-1.0/enemies.json` |
| [GameData/equipment.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/equipment.json) | `GameData/GCD-1.0/equipment.json` |
| [GameData/evolutions.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/evolutions.json) | `GameData/GCD-1.0/evolutions.json` |
| [GameData/families.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/families.json) | `GameData/GCD-1.0/families.json` |
| [GameData/founder_genomes.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/founder_genomes.json) | `GameData/GCD-1.0/dragons.json`, `GameData/GCD-1.0/genetics.json`, `GameData/GCD-1.0/dragon_profiles.json` |
| [GameData/gene_loci.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/gene_loci.json) | `GameData/GCD-1.0/genetics.json`, `GameData/GCD-1.0/species_phenotypes.json` |
| [GameData/genetic_rules.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/genetic_rules.json) | `GameData/GCD-1.0/genetics_rules.json`, `GameData/GCD-1.0/lineage_rules.json`, `GameData/GCD-1.0/mutation_contract.json` |
| [GameData/island_skins.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/island_skins.json) | `GameData/GCD-1.0/island_skins.json` |
| [GameData/items.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/items.json) | `GameData/GCD-1.0/items.json` |
| [GameData/loot_tables.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/loot_tables.json) | `GameData/GCD-1.0/reward_tables.json`, `GameData/GCD-1.0/pve_stages.json`, `GameData/GCD-1.0/item_flows.json` |
| [GameData/pve.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/pve.json) | `GameData/GCD-1.0/pve_stages.json` |
| [GameData/quests.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/quests.json) | `GameData/GCD-1.0/quests.json` |
| [GameData/recipes.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/recipes.json) | `GameData/GCD-1.0/recipes.json` |
| [GameData/regions.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/regions.json) | `GameData/GCD-1.0/world_regions.json`, `GameData/GCD-1.0/local_challenge_regions.json` |
| [GameData/research.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/research.json) | `GameData/GCD-1.0/research.json` |
| [GameData/resources.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/resources.json) | `GameData/GCD-1.0/resources.json` |
| [GameData/skills.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/skills.json) | `GameData/GCD-1.0/skills.json` |
| [GameData/statuses.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/statuses.json) | `GameData/GCD-1.0/statuses.json` |
| [GameData/titles.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/titles.json) | `GameData/GCD-1.0/title_defs.json` |
| [GameData/ui_screens.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/ui_screens.json) | `GameData/GCD-1.0/ui_screens.json` |
| [GameData/upgrade_rules.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/upgrade_rules.json) | `GameData/GCD-1.0/progression_rules.json`, `GameData/GCD-1.0/equipment_rules.json`, `GameData/GCD-1.0/evolution_rules.json` |
| [GameData/validate.py](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/validate.py) | `GameData/check-all.mjs`, `GameData/GCD-1.0/validate-catalog.mjs`, `GameData/GCD-1.0/validate-consistency.mjs` |
| [GameData/weekly_rewards.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/weekly_rewards.json) | `GameData/GCD-1.0/reward_tables.json` |
| [GameData/world_nodes.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/world_nodes.json) | `GameData/GCD-1.0/world_locations.json`, `GameData/GCD-1.0/world_pois.json` |
| [GameData/world_pois.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/world_pois.json) | `GameData/GCD-1.0/world_pois.json` |
| [GameData/world_routes.json](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/GameData/world_routes.json) | `GameData/GCD-1.0/world_routes.json` |
| [README.md](https://github.com/nldanh13/wingstolight/blob/358b07780024263f44304c1cc63ef03ed98d2586/README.md) | `README.md` |

Kiểm tra: đủ 48 đường dẫn PR; mọi tham chiếu hiện hành tồn tại trong cây main đã đọc. Cây hợp nhất giữ mọi blob main không đổi trừ mục lục bổ sung link và tài liệu này. Không phải xác nhận cân bằng hay kiểm thử runtime. CI GitHub kiểm tra tài liệu/GameData trước merge.
