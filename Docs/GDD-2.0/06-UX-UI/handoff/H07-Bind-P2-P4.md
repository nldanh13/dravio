# H07 — Gắn dữ liệu: màn P2–P4 và mô-đun tùy chọn

**Thuộc [bàn giao lập trình](README.md).** Các màn này **không dựng ở P1**. Bản P1 chỉ cần: router biết tên màn, cờ tính năng tắt thì **ẩn** lối vào (D21.31), và cây node theo [H01](H01-Frames.md) để sau này cắm vào. Phần tử chi tiết ở từng file trong [screens/](../screens/README.md#12-phase-sau-và-module-tùy-chọn-đều-đang-tắt).

## 1. Cổng hiển thị

| Màn | Phase | Cờ phải bật | Lối vào (ẩn khi tắt) | Đặc tả |
|---|---|---|---|---|
| `research` | P2 | `feature_flags.P2` | Panel Học viện | [S70](../screens/S70-research.md) |
| `defense` | P3 | `P3` | Panel tháp, `island?focus` | [S71](../screens/S71-defense.md) |
| `world_map`, `expedition` | P2 | `P2` | Nút HUD Bản đồ | [S72](../screens/S72-world-map.md) |
| `alliance` | P3 | `P3` | Nút HUD Liên minh | [S73](../screens/S73-alliance.md) |
| `market`, `breed_contract` | P3 | `P3` | Panel Chợ | [S74](../screens/S74-market.md) |
| `skin_gallery`, `landmark_gallery` | P4 | `P4`; `landmark_gallery` thêm `optional_design_modules.landmark_projects` | Hồ sơ thủ lĩnh | [S75](../screens/S75-skin-gallery.md) |
| `events` | P4 | `P4` và có sự kiện `enabled` | Nút HUD Sự kiện | [S76](../screens/S76-events.md) |
| `raid` | P3 | `P3` | Bản đồ | [S80](../screens/S80-raid.md) |
| `tournament`, `tournament_lineup` | P3 | `P3` và `optional_design_modules.tournaments` | Màn PvE (tab) | [S82](../screens/S82-tournament.md) |
| `map_island_card` | P2 | `P2`; chỉ đảo bạn bè/cùng hội | Chạm đảo trên `world_map` | [S87](../screens/S87-island-visit.md) |
| `player_card`, `lineup_inspect`, `dragon_inspect`, `island_visit` | P3 | `P3` và tính năng xã hội (`chat.enabled` hoặc `alliance`) | Tên/avatar người khác, báo cáo trận, giải đấu | [S84](../screens/S84-player-card.md)–[S87](../screens/S87-island-visit.md) |
| `shop` | tắt | — | Không có | [S77](../screens/S77-off-features.md) |
| `tower` | thử nghiệm | Cờ thử nghiệm riêng | Không có ở bản phát hành | [S77](../screens/S77-off-features.md) |

Nguồn cờ: `S:flags` từ `ops.feature_flags` (bootstrap), mặc định theo `C:release_profiles.profiles[release_candidate]` (P1 bật, P2–P4 tắt, mọi mô-đun tùy chọn tắt).

## 2. Nguồn dữ liệu chính từng màn

| Màn | Catalog (C) | Trạng thái máy chủ (S) cần thêm | Lệnh |
|---|---|---|---|
| `research` | `research.json` (52 công nghệ: `branch`, `era`, `levels`, `prerequisites`) | `research_state` [ĐX]: `tech_id`, `level`; job `kind = research` | `UI_research_*` |
| `defense` | `defense_tower_levels.json`, `buildings` | Đội phòng thủ [ĐX] | Theo S71 |
| `world_map` | `world_regions`, `world_pois`, `world_routes` | `map.region_state` [ĐX]: điểm đã khám phá, `stock`, `next_at`, cờ đang có đoàn | Theo S72; gắn dữ liệu chi tiết ở [thiết kế bản đồ §11](../screens/S72-world-map-design.md#11-dữ-liệu) |
| `expedition` | `mission_rules.json`, `world_pois` | job `kind = mission` | Theo S72 |
| `raid` | `pvp_rules.json` | `battles` (loại raid), khiên bảo vệ [ĐX] | Theo S80 |
| `alliance` | `alliance_rules`, `alliance_projects`, `alliance_bosses` | Bảng liên minh, thành viên, đóng góp [ĐX] | Theo S73 |
| `market`, `breed_contract` | `market_rules.json` | Lệnh rao bán, hợp đồng lai [ĐX] | Theo S74; giá luôn từ máy chủ |
| `skin_gallery` | `island_skins.json` | Skin đã sở hữu [ĐX] | Theo S75 |
| `landmark_gallery` | `landmark_projects`, `landmark_levels`, `optional_expense_rules` | Tiến độ dự án [ĐX] | `L16_01–05` trong `season_economy_actions` |
| `events` | `event_catalog.json` (`schedule`, `duration_seconds`, `reward_milestones`, `claim_grace_seconds`) | Tiến độ mốc sự kiện [ĐX] | Theo S76 |
| `player_card` | — | Không lưu; `profile.get_public` trả hồ sơ công khai đã lọc quyền (đệm 60 giây) | `UI_player_card_*`; kết bạn, chặn, báo cáo dùng endpoint của 08-Chat |
| `lineup_inspect`, `dragon_inspect` | `dragons`, `evolutions`, `skills`, `equipment` (tên, mô hình) | `lineup.get_public` theo `battle_id`/`snapshot_id` | `UI_lineup_inspect_*` |
| `island_visit`, `map_island_card` | `buildings`, `decorations`, `island_skins` | `island.visit_get`, `map.island_card`, `map.islands_in_view` | `UI_player_card_visit`, `UI_map_island_select` |
| `tournament` | `tournament_rules`, `tournament_seasons` (TOUR_001–006), `season_rewards` | Đăng ký, bảng xếp hạng [ĐX] | `T16_01–05` |

## 3. Mô-đun tùy chọn trong màn P1 (mặc định tắt)

Các phần tử này nằm **trong màn P1** nhưng chỉ hiện khi cờ mô-đun bật. Khi tắt: không có node, không chừa chỗ trống.

| Mô-đun (`optional_design_modules`) | Màn | Phần tử | Nguồn |
|---|---|---|---|
| `paid_treatment` | `dragon_profile` tab Tổng quan | Nút "Chữa trị" + giá | `treatment_rules.json`, ví dụ giá `treatment_price_examples.json`; [S32 §3a](../screens/S32-dragon-profile.md) |
| `skill_training_fee` | `skills` | Dòng phí vàng trong `skills.upgrade_info` | `skill_training_fee.json` (`gold_formula`) |
| `archive_commissions` | `codex` | Mục ủy thác lưu trữ | `optional_expense_rules.json`; `C16_01–03`; [S53 §4a](../screens/S53-codex.md) |
| `landmark_projects` | `leader_profile` / `skin_gallery` | Lối vào `landmark_gallery` | Như §2 |
| `tournaments` | `pve` | Tab Giải đấu | Như §2 |
