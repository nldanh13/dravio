# Đặc tả sâu từng màn

**Thuộc [khung UX/UI](../README.md).** Mỗi file một màn (hoặc một nhóm màn liền nhau), cùng một khuôn: mục đích và đường vào · luật hiển thị lấy từ dữ liệu · bố cục có kích thước · trạng thái · tương tác và thao tác server · câu chữ (khóa `ui.*`) · chuyển động · trường hợp biên · tiêu chí chấp nhận.

Thứ tự ưu tiên khi lệch: DIR > Consistency 1.3 > IMP > D-specs > Detail/GameData. File này chỉ mô tả giao diện; số liệu luật lấy nguyên từ D-spec và GameData, chỗ chưa chốt ghi **[Đề xuất]** hoặc "Chưa thống nhất".

## 1. Mục lục

### 1.1 Bản phát hành đầu (P1) — 50 màn và hộp thoại

| Nhóm | Màn | File |
|---|---|---|
| Hệ thống | S01 `boot`, S02 `force_update`, S03 `maintenance`, S09 `session_replaced`, S10 `offline_banner`, S11 `offline_full`, S12 `playtime_limit` | [S01-system.md](S01-system.md) |
| Vào game lần đầu | S04 `region_gate`, S05 `vn_phone_verify`, S06 `guardian_consent`, S07 `leader_create`, S08 `tutorial` + Hành trình đầu tiên | [S04-onboarding.md](S04-onboarding.md) |
| | S13 `welcome_back` | [S13-welcome-back.md](S13-welcome-back.md) |
| Đảo | S20 `island` (HUD, camera, chướng ngại, mở rộng đảo), S22 `resource_ledger` | [S20-island.md](S20-island.md) |
| | S21 `todo` | [S21-todo.md](S21-todo.md) |
| | S23 `building` (thông tin, việc đang chạy, nâng cấp, chuyên môn) | [S23-building.md](S23-building.md) |
| | S24 `build_catalog`, S25 `placement` (đường, di chuyển công trình) | [S24-build-placement.md](S24-build-placement.md) |
| | S26 `leader_profile` | [S26-leader-profile.md](S26-leader-profile.md) |
| | S27 `story` — Hành trình đảo | [S27-story.md](S27-story.md) |
| | S28 `craft` — Chế tạo | [S28-craft.md](S28-craft.md) |
| Rồng | S30 `dragon_list` | [S30-dragon-list.md](S30-dragon-list.md) |
| | S31 `dragon_panel`, S32 `dragon_profile`, S33 `genetics_view` (+ trị thương, module tắt) | [S32-dragon-profile.md](S32-dragon-profile.md) |
| | S34 `skills` (+ phí luyện, module tắt) | [S34-skills.md](S34-skills.md) |
| | S35 `gear_view` | [S35-gear.md](S35-gear.md) |
| | S36 `hatch`, S39 `hatch_reveal` | [S36-hatch.md](S36-hatch.md) |
| | S37 `breed` | [S37-breed.md](S37-breed.md) |
| | S38 `evolve` | [S38-evolve.md](S38-evolve.md) |
| Chiến đấu | S40 `pve` | [S40-pve.md](S40-pve.md) |
| | S41 `pve_prep` | [S41-pve-prep.md](S41-pve-prep.md) |
| | S42 `battle_replay` | [S42-battle-replay.md](S42-battle-replay.md) |
| | S43 `pve_result` | [S43-pve-result.md](S43-pve-result.md) |
| Tiến trình và kho | S50 `quest` (Chính, Ngày, Tuần, Hành trình), S54 `progress` | [S50-quest.md](S50-quest.md) |
| | S51 `mail` | [S51-mail.md](S51-mail.md) |
| | S52 `bag` | [S52-bag.md](S52-bag.md) |
| | S53 `codex` (+ khắc lưu niệm, P4) | [S53-codex.md](S53-codex.md) |
| Cài đặt và tài khoản | S55 `settings` | [S55-settings.md](S55-settings.md) |
| | S56 `account_view`, S57 `account_link`, S58 `account_delete`, S59 `link_reminder` | [S56-account.md](S56-account.md) |
| Hộp thoại | S60 `confirm_cost`, S61 `confirm_irreversible`, S62 `reward_popup`, S63 `exit_confirm` | [S60-dialogs.md](S60-dialogs.md) |

### 1.2 Phase sau và module tùy chọn (đều đang tắt)

| Phase | Màn | File |
|---|---|---|
| P2 | S70 `research` | [S70-research.md](S70-research.md) |
| P2 | S72 `world_map`, S79 `expedition` | [S72-world-map.md](S72-world-map.md) |
| P2 | Thiết kế bản đồ thế giới: không gian, vùng cảnh, 3 mức zoom, biểu tượng, sương mù, đoàn, hiệu năng | [S72-world-map-design.md](S72-world-map-design.md) |
| P2/P4 | S76 `events` | [S76-events.md](S76-events.md) |
| P3 | S71 `defense` | [S71-defense.md](S71-defense.md) |
| P3 | S80 `raid` | [S80-raid.md](S80-raid.md) |
| P3 | S73 `alliance` | [S73-alliance.md](S73-alliance.md) |
| P3 | S74 `market`, S81 `breed_contract` | [S74-market.md](S74-market.md) |
| P3 (module) | S82 `tournament`, `tournament_lineup` | [S82-tournament.md](S82-tournament.md) |
| P4 | S75 `skin_gallery`, S83 `landmark_gallery` (module) | [S75-skin-gallery.md](S75-skin-gallery.md) |
| Tắt / thử nghiệm | S77 `shop`, S78 `tower` | [S77-off-features.md](S77-off-features.md) |
| P3 | S84 `player_card` — hồ sơ người chơi khác | [S84-player-card.md](S84-player-card.md) |
| P3 | S85 `lineup_inspect` — đội hình người khác | [S85-lineup-inspect.md](S85-lineup-inspect.md) |
| P3 | S86 `dragon_inspect` — rồng của người khác (chỉ đọc) | [S86-dragon-inspect.md](S86-dragon-inspect.md) |
| P2–P3 | S87 `island_visit`, S88 `map_island_card` — thăm đảo, chạm đảo trên bản đồ | [S87-island-visit.md](S87-island-visit.md) |

## 2. Thao tác mới đề xuất

`screen_actions.json` (GSD 1.5) có 103 thao tác `UI_*`. Các đặc tả trên cần thêm **55 thao tác** dưới đây; bản máy đọc kèm 40 mã màn mới ở `GameData/GCD-1.0/ux_action_additions.json` (kiểm bằng `validate-ux-additions.mjs`). Thao tác của module GCD 1.6 dùng đúng endpoint trong `season_economy_actions.json`. Endpoint khác là tên đề xuất, chốt khi viết API. Thao tác `query` chỉ đọc nên không cần `request_id`.

| Thao tác | Màn | Việc | Endpoint đề xuất | Xác nhận | Cờ |
|---|---|---|---|---|---|
| `UI_island_clear_obstacle` | [S20](S20-island.md) | Dọn chướng ngại | `island.clear_obstacle` | — | — |
| `UI_island_expand` | [S20](S20-island.md) | Mở rộng đảo | `island.expand` | Có giá (C-14) | — |
| `UI_island_place_road` | [S24](S24-build-placement.md) | Lát đường | `island.place_road` | — | — |
| `UI_island_remove_road` | [S24](S24-build-placement.md) | Gỡ đường | `island.remove_road` | — | — |
| `UI_building_move` | [S24](S24-build-placement.md) | Di chuyển công trình | `building.move` | — | — |
| `UI_building_assign_builder` | [S23](S23-building.md) | Thêm/bớt thợ cho việc | `building.assign_builder` | — | — |
| `UI_building_assign_dragon` | [S23](S23-building.md) | Gán rồng hỗ trợ | `building.assign_dragon` | — | — |
| `UI_building_speedup_item` | [S23](S23-building.md) | Dùng vật phẩm tăng tốc | `item.use` | Có giá (C-14) | — |
| `UI_building_finish_free` | [S23](S23-building.md) | Hoàn thành miễn phí dưới ngưỡng | `building.finish_free` | — | — |
| `UI_building_finish_diamond` | [S23](S23-building.md) | Hoàn thành bằng kim cương (≤ 48 giờ) | `building.finish_diamond` | Có giá (C-14) | — |
| `UI_building_specialize` | [S23](S23-building.md) | Chọn/đổi chuyên môn | `building.specialize` | Có giá (C-14) | — |
| `UI_dragon_assign_task` | [S32](S32-dragon-profile.md) | Giao việc cho rồng | `dragon.assign_task` | — | — |
| `UI_dragon_rest` | [S32](S32-dragon-profile.md) | Cho rồng nghỉ | `dragon.rest` | — | — |
| `UI_dragon_wake` | [S32](S32-dragon-profile.md) | Đánh thức rồng | `dragon.wake` | Có giá (C-14) | — |
| `UI_dragon_autofeed_settings` | [S32](S32-dragon-profile.md) | Cài tự cho ăn | `dragon.autofeed_settings` | — | — |
| `UI_dragon_release` | [S32](S32-dragon-profile.md) | Thả rồng | `dragon.release` | Không hoàn tác, giữ 2 giây | — |
| `UI_dragon_rename` | [S36](S36-hatch.md) | Đặt tên rồng | `dragon.rename` | — | — |
| `UI_dragon_treat_preview` | [S32](S32-dragon-profile.md) | Xem giá trị thương | `treatment.preview` | — | `paid_treatment` |
| `UI_dragon_treat` | [S32](S32-dragon-profile.md) | Trị thương | `treatment.commit` | Có giá (C-14) | `paid_treatment` |
| `UI_skills_teach` | [S34](S34-skills.md) | Giảng dạy kỹ năng | `skill.teach` | Có giá (C-14) | — |
| `UI_gear_salvage` | [S35](S35-gear.md) | Phân rã trang bị | `gear.salvage` | Không hoàn tác (C-15) | — |
| `UI_evolve_cancel` | [S38](S38-evolve.md) | Hủy tiến hóa | `evolution.cancel` | Không hoàn tác (C-15) | — |
| `UI_evolve_change_branch` | [S38](S38-evolve.md) | Đổi nhánh | `evolution.change_branch` | Có giá (C-14) | — |
| `UI_evolve_revert` | [S38](S38-evolve.md) | Hoàn nguyên | `evolution.revert` | Có giá (C-14) | — |
| `UI_evolve_add_attempt` | [S38](S38-evolve.md) | Thêm lượt tiến hóa | `evolution.add_attempt` | Có giá (C-14) | — |
| `UI_codex_claim` | [S53](S53-codex.md) | Nhận mốc codex | `codex.claim` | — | — |
| `UI_leader_rename` | [S26](S26-leader-profile.md) | Đổi tên thủ lĩnh | `leader.rename` | — | — |
| `UI_leader_title_equip` | [S26](S26-leader-profile.md) | Đeo danh hiệu | `leader.title_equip` | — | — |
| `UI_leader_title_claim` | [S26](S26-leader-profile.md) | Nhận quà danh hiệu | `leader.title_claim` | — | — |
| `UI_settings_report_bug` | [S55](S55-settings.md) | Gửi báo lỗi | `support.report` | — | — |
| `UI_account_delete_request` | [S56](S56-account.md) | Lên lịch xóa tài khoản | `account.delete_request` | Không hoàn tác, gõ "XÓA" | — |
| `UI_account_delete_cancel` | [S56](S56-account.md) | Hủy xóa tài khoản | `account.delete_cancel` | — | — |
| `UI_alliance_manage_member` | [S73](S73-alliance.md) | Duyệt đơn, đổi vai trò, mời ra, chuyển thủ lĩnh | `alliance.manage_member` | Có giá (C-14) | — |
| `UI_tournament_register` | [S82](S82-tournament.md) | Đăng ký giải | `tournament.register` | Có giá (C-14) | `tournaments` |
| `UI_tournament_snapshot` | [S82](S82-tournament.md) | Chụp đội hình | `tournament.snapshot` | Có giá (C-14) | `tournaments` |
| `UI_tournament_challenge` | [S82](S82-tournament.md) | Thách đấu | `tournament.challenge` | Có giá (C-14) | `tournaments` |
| `UI_tournament_withdraw` | [S82](S82-tournament.md) | Rút khỏi giải | `tournament.withdraw` | Không hoàn tác (C-15) | `tournaments` |
| `UI_tournament_claim` | [S82](S82-tournament.md) | Nhận danh hiệu giải | `tournament.claim` | — | `tournaments` |
| `UI_landmark_preview` | [S75](S75-skin-gallery.md) | Xem giá đại công trình | `landmark.preview` | — | `landmark_projects` |
| `UI_landmark_start` | [S75](S75-skin-gallery.md) | Xây bậc đại công trình | `landmark.start` | Có giá (C-14) | `landmark_projects` |
| `UI_landmark_cancel` | [S75](S75-skin-gallery.md) | Hủy đại công trình | `landmark.cancel` | Không hoàn tác (C-15) | `landmark_projects` |
| `UI_archive_preview` | [S53](S53-codex.md) | Xem giá khắc lưu niệm | `archive.preview` | — | `archive_commissions` |
| `UI_archive_commit` | [S53](S53-codex.md) | Khắc lưu niệm | `archive.commit` | Có giá (C-14) | `archive_commissions` |
| `UI_player_card_open` | [S84](S84-player-card.md) | Mở hồ sơ người chơi | `profile.get_public` | — | — |
| `UI_player_card_add_friend` | [S84](S84-player-card.md) | Gửi lời mời kết bạn | `friend.request` | — | — |
| `UI_player_card_invite_alliance` | [S84](S84-player-card.md) | Mời vào liên minh | `alliance.invite` | — | — |
| `UI_player_card_visit` | [S87](S87-island-visit.md) | Thăm đảo | `island.visit_get` | — | — |
| `UI_player_card_block` | [S84](S84-player-card.md) | Chặn người chơi | `chat.block` | Không hoàn tác (C-15) | — |
| `UI_player_card_report` | [S84](S84-player-card.md) | Báo cáo hồ sơ | `chat.report` | — | — |
| `UI_lineup_inspect_open` | [S85](S85-lineup-inspect.md) | Xem đội hình người khác | `lineup.get_public` | — | — |
| `UI_lineup_inspect_dragon` | [S86](S86-dragon-inspect.md) | Xem một rồng trong đội hình | cục bộ | — | — |
| `UI_dragon_inspect_codex` | [S86](S86-dragon-inspect.md) | Mở loài trong Codex | cục bộ | — | — |
| `UI_map_island_select` | [S87](S87-island-visit.md) | Chạm đảo bạn bè/cùng hội trên bản đồ | `map.island_card` | — | — |
| `UI_island_visit_building` | [S87](S87-island-visit.md) | Xem thẻ công trình khi thăm | cục bộ | — | — |
| `UI_island_visit_leave` | [S87](S87-island-visit.md) | Về đảo của mình | cục bộ | — | — |

## 3. Các điểm đã chốt

Theo yêu cầu "tự chốt", các chỗ lệch dưới đây đã quyết theo thứ tự ưu tiên DIR > Consistency > IMP > D-spec > Detail/GameData. Chỗ nào cần sửa tài liệu gameplay thì ghi ở cột cuối; bộ 06 không tự sửa luật gameplay.

| # | Chỗ lệch | Chốt | Áp ở | Còn phải làm ngoài 06 |
|---|---|---|---|---|
| 1 | Số ô ấp tối đa: D07-Detail §6.2 ghi 5 (thêm Tổ rồng 15, 25), `egg_storage_rules.json` ghi 3 | **3 ô** theo GameData; D07.47 không cố định con số | [S36](S36-hatch.md) | Bỏ dòng "Tổ rồng cấp 15 và 25" ở D07-Detail §6.2 |
| 2 | Nhãn làm mới nhiệm vụ: UX08 ghi "00:00", D20 làm mới 00:00 UTC | "Làm mới sau {thời gian}" theo giờ máy | [S50](S50-quest.md), UX08 E1 | — |
| 3 | Nút `welcome_back`: UX01 ghi "Nhận", UX03/UX08 ghi "Thu hoạch tất cả" | "Thu hoạch tất cả" | [S13](S13-welcome-back.md), UX01 §6 | — |
| 4 | Thư chờ chỗ trống có hết hạn không | Không hết hạn khi đang chờ; 30 ngày tính từ lúc có chỗ (D20.36) | [S51](S51-mail.md), UX09 §6 | Ghi vào D20-Detail §9 |
| 5 | Mã màn hộp thư: khung 06 dùng `mailbox`, GSD 1.5 dùng `mail` | Dùng `mail`, `UI_mail_claim`, `UI_mail_claim_all` | Mọi file 06 | — |
| 6 | GSD đặt `confirmation_required: true` cho nhận thư, nhận cốt truyện, nhận mốc sự kiện | Không hiện hộp xác nhận cho thao tác nhận miễn phí (D21.39 đứng trên GameData) | [S27](S27-story.md), [S51](S51-mail.md), [S76](S76-events.md) | Đổi cờ về `false` trong `screen_actions.json` |
| 7 | Chuyên môn công trình: bản 06 trước ghi "đổi miễn phí"; D04.32 quy định tốn tài nguyên và thời gian | Đổi tốn 20% giá nâng cấp + 2/6 giờ, không cần thợ; **lần chọn đầu** miễn phí, tức thời | [S23 §7](S23-building.md#7-tab-chuyên-môn) | Ghi "lần chọn đầu miễn phí" vào D04-Detail §5 |
| 8 | Phase màn sau: UX02 cũ ghi `world_map` P3, `event_hub` P2; GSD ghi `world_map` P2, `events` P4 (sự kiện nghiên cứu P2) | Theo GSD | UX02 §7 | — |
| 9 | Học viện (BLD_009) là P2 trong `buildings.json`, nhưng bước 10 Hành trình đầu tiên (D02-Detail §4) xây Học viện | UI P1 hiện Học viện như công trình **khóa**, bước 10 đổi sang "Nâng Nhà chính lên cấp 4" khi P2 tắt (cùng thưởng thợ thứ 3, khớp IMP §1) | [S04](S04-onboarding.md) | Sửa D02-Detail §4 bước 10 hoặc đưa BLD_009 về P1 |
