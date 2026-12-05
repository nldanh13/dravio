# Dravio — GCD 1.0 (baseline nội dung)

Ngày 2026-12-06. Toàn bộ tên, catalog và con số mới do trợ lý chọn theo yêu cầu làm tất cả; là baseline thử nghiệm, không thay luật GDD 2.0 hoặc DIR. Không phải dữ liệu live. Nguồn thiết kế ưu tiên: [DIR](../GDD-2.0/01-Gameplay/DIR-2026-12-06-Direction.md), [MASTER](../GDD-2.0/MASTER_GDD.md), [Numbers](../GDD-2.0/Appendix/NUMBERS_BASELINE.md).

## Catalog đọc và dữ liệu

| Nhóm | Tệp JSON (nguồn dữ liệu nội dung) | Số bản ghi |
|---|---|---:|
| families | [JSON](../../GameData/families.json) | 6 |
| dragons | [JSON](../../GameData/dragons.json) | 30 |
| evolutions | [JSON](../../GameData/evolutions.json) | 180 |
| skills | [JSON](../../GameData/skills.json) | 62 |
| items | [JSON](../../GameData/items.json) | 82 |
| buildings | [JSON](../../GameData/buildings.json) | 15 |
| equipment | [JSON](../../GameData/equipment.json) | 40 |
| recipes | [JSON](../../GameData/recipes.json) | 41 |
| elements | [JSON](../../GameData/elements.json) | 9 |
| statuses | [JSON](../../GameData/statuses.json) | 9 |
| enemies | [JSON](../../GameData/enemies.json) | 20 |
| bosses | [JSON](../../GameData/bosses.json) | 5 |
| pve | [JSON](../../GameData/pve.json) | 20 |
| quests | [JSON](../../GameData/quests.json) | 99 |
| achievements | [JSON](../../GameData/achievements.json) | 50 |
| decorations | [JSON](../../GameData/decorations.json) | 30 |
| island_skins | [JSON](../../GameData/island_skins.json) | 5 |
| resources | [JSON](../../GameData/resources.json) | 6 |

- ID ổn định, không đổi theo bản dịch. Các trường feature P2/P3/P4 tắt trong bản đầu. Core = P0+P1+PvE nhỏ; trang bị (equipment) cần gate riêng và không mặc định mở. Không bán tiền thật.
- Catalog không thay thế công thức D01–D24. File JSON là cấu hình đề xuất, cần adapter và validation trước khi sử dụng trong Unity/DB; không phải migration.
- Các skill trùng vai trò được thiết kế như lựa chọn sidegrade, cần playtest để phân hóa. Mọi asset_id là yêu cầu sản xuất, chưa có model/texture/audio thực tế.
- Đọc [chi tiết triển khai](IMPLEMENTATION.md), [kiểm chứng](VALIDATION.md).
