# Đặc tả sâu từng màn

**Thuộc [khung UX/UI](../README.md).** Mỗi file một màn (hoặc một nhóm màn liền nhau), cùng một khuôn: mục đích và đường vào · luật hiển thị lấy từ dữ liệu · bố cục có kích thước · trạng thái · tương tác và thao tác server · câu chữ (khóa `ui.*`) · chuyển động · trường hợp biên · tiêu chí chấp nhận.

Thứ tự ưu tiên khi lệch: DIR > Consistency 1.3 > IMP > D-specs > Detail/GameData. File này chỉ mô tả giao diện; số liệu luật lấy nguyên từ D-spec và GameData, chỗ chưa chốt ghi **[Đề xuất]** hoặc "Chưa thống nhất".

## 1. Mục lục

| Nhóm | Màn | File |
|---|---|---|
| Hệ thống | S01 `boot`, S02 `force_update`, S03 `maintenance`, S09 `session_replaced`, S10 `offline_banner`, S11 `offline_full`, S12 `playtime_limit` | [S01-system.md](S01-system.md) |
| Vào game lần đầu | S04 `region_gate`, S05 `vn_phone_verify`, S06 `guardian_consent`, S07 `leader_create`, S08 `tutorial` + Hành trình đầu tiên | [S04-onboarding.md](S04-onboarding.md) |
| | S13 `welcome_back` | [S13-welcome-back.md](S13-welcome-back.md) |
| Đảo | S20 `island` (HUD, camera, chướng ngại, mở rộng đảo), S22 `resource_ledger` | [S20-island.md](S20-island.md) |
| | S21 `todo` | [S21-todo.md](S21-todo.md) |
| | S23 `building` | [S23-building.md](S23-building.md) |
| | S24 `build_catalog`, S25 `placement` (đường, di chuyển công trình) | [S24-build-placement.md](S24-build-placement.md) |
| | S26 `leader_profile` | [S26-leader-profile.md](S26-leader-profile.md) |
| Rồng | S30 `dragon_list` | [S30-dragon-list.md](S30-dragon-list.md) |
| | S31 `dragon_panel`, S32 `dragon_profile`, S33 `genetics_view` | [S32-dragon-profile.md](S32-dragon-profile.md) |
| | S34 `skills` | [S34-skills.md](S34-skills.md) |
| | S35 `gear_view` | [S35-gear.md](S35-gear.md) |
| | S36 `hatch`, S39 `hatch_reveal` | [S36-hatch.md](S36-hatch.md) |
| | S37 `breed` | [S37-breed.md](S37-breed.md) |
| | S38 `evolve` | [S38-evolve.md](S38-evolve.md) |
| Chiến đấu | S40 `pve` | [S40-pve.md](S40-pve.md) |
| | S41 `pve_prep` | [S41-pve-prep.md](S41-pve-prep.md) |
| | S42 `battle_replay` | [S42-battle-replay.md](S42-battle-replay.md) |
| | S43 `pve_result` | [S43-pve-result.md](S43-pve-result.md) |
| Tiến trình và kho | S50 `quest`, S54 `progress` | [S50-quest.md](S50-quest.md) |
| | S51 `mailbox` | [S51-mailbox.md](S51-mailbox.md) |
| | S52 `bag` | [S52-bag.md](S52-bag.md) |
| | S53 `codex` | [S53-codex.md](S53-codex.md) |
| Cài đặt và tài khoản | S55 `settings` | [S55-settings.md](S55-settings.md) |
| | S56 `account_view`, S57 `account_link`, S58 `account_delete`, S59 `link_reminder` | [S56-account.md](S56-account.md) |
| Hộp thoại | S60 `confirm_cost`, S61 `confirm_irreversible`, S62 `reward_popup`, S63 `exit_confirm` | [S60-dialogs.md](S60-dialogs.md) |

Màn phase sau (S70–S78) giữ ở mức khung trong [UX02 §6](../UX02-Screen-Inventory.md) và [UX03 §27](../UX03-Screen-Specs.md#27-research--học-viện-p2-khung); chưa đặc tả sâu vì luật chưa chốt.

## 2. Thao tác mới đề xuất thêm vào `screen_actions.json`

`screen_actions.json` hiện có 61 thao tác `UI_*`. Các đặc tả trên cần thêm 31 thao tác dưới đây. Endpoint là tên đề xuất, chốt khi viết API.

| Thao tác | Màn | Việc | Endpoint đề xuất | Xác nhận |
|---|---|---|---|---|
| `UI_island_clear_obstacle` | S20 | Dọn chướng ngại | `island.clear_obstacle` | Có giá |
| `UI_island_expand` | S20 | Mở rộng đảo | `island.expand` | Có giá |
| `UI_island_place_road` | S24 | Lát đường | `island.place_road` | — |
| `UI_island_remove_road` | S24 | Gỡ đường | `island.remove_road` | — |
| `UI_building_move` | S24 | Di chuyển công trình | `building.move` | — |
| `UI_building_assign_builder` | S23 | Thêm/bớt thợ cho việc | `building.assign_builder` | — |
| `UI_building_assign_dragon` | S23 | Gán rồng hỗ trợ | `building.assign_dragon` | — |
| `UI_building_speedup_item` | S23 | Dùng vật phẩm tăng tốc | `item.use` | Có giá |
| `UI_building_finish_free` | S23 | Hoàn thành miễn phí dưới ngưỡng | `building.finish_free` | — |
| `UI_building_finish_diamond` | S23 | Hoàn thành bằng kim cương (≤ 48 giờ) | `building.finish_diamond` | Có giá |
| `UI_dragon_assign_task` | S32 | Gán việc cho rồng | `dragon.assign_task` | — |
| `UI_dragon_rest` | S32 | Cho rồng nghỉ | `dragon.rest` | — |
| `UI_dragon_wake` | S32 | Đánh thức rồng | `dragon.wake` | Có (hiệu suất 75%) |
| `UI_dragon_autofeed_settings` | S32 | Cài tự cho ăn | `dragon.autofeed_settings` | — |
| `UI_dragon_release` | S32 | Thả rồng | `dragon.release` | Không hoàn tác (giữ 2 giây) |
| `UI_dragon_rename` | S39 | Đặt tên rồng | `dragon.rename` | — |
| `UI_skills_teach` | S34 | Giảng dạy kỹ năng | `skill.teach` | Có giá |
| `UI_gear_salvage` | S35 | Phân rã trang bị | `gear.salvage` | Không hoàn tác |
| `UI_evolve_cancel` | S38 | Hủy tiến hóa | `evolution.cancel` | Không hoàn tác |
| `UI_evolve_change_branch` | S38 | Đổi nhánh | `evolution.change_branch` | Có giá |
| `UI_evolve_revert` | S38 | Hoàn nguyên | `evolution.revert` | Có giá |
| `UI_evolve_add_attempt` | S38 | Thêm lượt | `evolution.add_attempt` | Có giá |
| `UI_mailbox_claim` | S51 | Nhận thư | `mail.claim` | — |
| `UI_mailbox_claim_all` | S51 | Nhận tất cả thư an toàn | `mail.claim_all` | — |
| `UI_codex_claim` | S53 | Nhận mốc codex | `codex.claim` | — |
| `UI_leader_rename` | S26 | Đổi tên thủ lĩnh | `leader.rename` | — |
| `UI_leader_title_equip` | S26 | Đeo danh hiệu | `leader.title_equip` | — |
| `UI_leader_title_claim` | S26 | Nhận quà danh hiệu | `leader.title_claim` | — |
| `UI_settings_report_bug` | S55 | Gửi báo lỗi | `support.report` | — |
| `UI_account_delete_request` | S58 | Lên lịch xóa tài khoản | `account.delete_request` | Không hoàn tác (gõ "XÓA") |
| `UI_account_delete_cancel` | S58 | Hủy xóa | `account.delete_cancel` | — |

## 3. Điểm chưa thống nhất phát hiện khi viết

| Chỗ | Lệch | Đặc tả chọn |
|---|---|---|
| Số ô ấp | D07-Detail §6.2 tối đa 5 (Tổ rồng 15, 25); `egg_storage_rules.json` tối đa 3 | Vẽ đủ 5 ô, ẩn ô không có nguồn mở; chốt ở GameData ([S36](S36-hatch.md)) |
| Nhãn làm mới nhiệm vụ | UX08 E1 ghi "Làm mới lúc 00:00"; D20 làm mới 00:00 UTC (07:00 giờ Việt Nam) | "Làm mới sau {thời gian}" ([S50](S50-quest.md)) |
| Nút `welcome_back` | UX01 §6 ghi "Nhận"; UX03, UX08 ghi "Thu hoạch tất cả" | "Thu hoạch tất cả" ([S13](S13-welcome-back.md)) |
| Hạn thư chờ chỗ trống | D20-Detail §9 hạn 30 ngày cho mọi thư | **[Đề xuất]** không hết hạn khi đang chờ chỗ ([S51](S51-mailbox.md)) |
