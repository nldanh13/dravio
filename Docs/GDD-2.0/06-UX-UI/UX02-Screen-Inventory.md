# UX02 — Danh mục màn hình

**Thuộc [khung UX/UI](README.md).** Đây là danh sách đủ mọi màn của bản phát hành đầu và các phase sau. Đặc tả sâu từng màn (kích thước, trạng thái, câu chữ, chấp nhận) ở [screens/](screens/README.md). Cột "Nguồn mã": **GSD** là mã đã có trong `ui_screens.json`; **[Mới]** là mã do bộ 06 thêm, cần đưa vào `ui_screens.json` khi chốt.

Lớp theo [UX01 §2](UX01-Principles-IA.md#2-mô-hình-lớp-hiển-thị): L2 panel, L3 toàn màn, L4 hộp thoại, L5 hệ thống.

---

## 1. Hệ thống, tài khoản, tân thủ (P0–P1)

| # | Mã | Tên | Lớp | Nguồn mã | Mở từ | Đặc tả |
|---|---|---|---|---|---|---|
| S01 | `boot` | Khởi động, tải | L5 | [Mới] | Mở app | [UX03 §1](UX03-Screen-Specs.md#1-boot--khởi-động) |
| S02 | `force_update` | Bắt cập nhật | L5 | [Mới] | `boot` khi giao thức cũ | [UX03 §2](UX03-Screen-Specs.md#2-màn-hệ-thống-l5) |
| S03 | `maintenance` | Bảo trì | L5 | [Mới] | `boot` hoặc giữa phiên | [UX03 §2](UX03-Screen-Specs.md#2-màn-hệ-thống-l5) |
| S04 | `region_gate` | Khu vực, tuổi, điều khoản | L3 | [Mới] | Lần đầu | [UX03 §3](UX03-Screen-Specs.md#3-region_gate--khu-vực-tuổi-và-điều-khoản) |
| S05 | `vn_phone_verify` | Xác thực số điện thoại (`vn`) | L3 | [Mới] | `region_gate` | [UX03 §3](UX03-Screen-Specs.md#3-region_gate--khu-vực-tuổi-và-điều-khoản) |
| S06 | `guardian_consent` | Phụ huynh xác nhận (dưới 16, `vn`) | L3 | [Mới] | `region_gate` | [UX03 §3](UX03-Screen-Specs.md#3-region_gate--khu-vực-tuổi-và-điều-khoản) |
| S07 | `leader_create` | Chọn mẫu, đặt tên thủ lĩnh | L3 | [Mới] | Tân thủ bước 2 | [UX03 §4](UX03-Screen-Specs.md#4-tutorial-và-leader_create) |
| S08 | `tutorial` | Lớp hướng dẫn trên đảo | Phủ L1 | [Mới] | Tân thủ | [UX03 §4](UX03-Screen-Specs.md#4-tutorial-và-leader_create) |
| S09 | `session_replaced` | Phiên bị thay | L5 | [Mới] | Lỗi `SESSION_REPLACED` | [UX03 §2](UX03-Screen-Specs.md#2-màn-hệ-thống-l5) |
| S10 | `offline_banner` | Banner mất mạng | L5 | [Mới] | Mất mạng ≤ 30 giây | [UX06 §3](UX06-States-Feedback-Copy.md#3-mất-mạng-và-phiên) |
| S11 | `offline_full` | Màn mất kết nối | L5 | [Mới] | Mất mạng > 30 giây | [UX06 §3](UX06-States-Feedback-Copy.md#3-mất-mạng-và-phiên) |
| S12 | `playtime_limit` | Hết giờ chơi (dưới 18, `vn`) | L5 | [Mới] | Server báo hết giờ | [UX03 §2](UX03-Screen-Specs.md#2-màn-hệ-thống-l5) |
| S13 | `welcome_back` | Khi bạn vắng mặt | L4 | [Mới] | Vắng > 4 giờ | [UX03 §5](UX03-Screen-Specs.md#5-island--đảo-và-hud) |

## 2. Đảo và quản lý (P1)

| # | Mã | Tên | Lớp | Nguồn mã | Mở từ | Đặc tả |
|---|---|---|---|---|---|---|
| S20 | `island` | Đảo + HUD | L0–L1 | GSD | Sau tải | [UX03 §5](UX03-Screen-Specs.md#5-island--đảo-và-hud) |
| S21 | `todo` | Việc cần làm | L2 | [Mới] | Nút HUD | [UX03 §6](UX03-Screen-Specs.md#6-todo--việc-cần-làm) |
| S22 | `resource_ledger` | Chi tiết tài nguyên | L4 | GSD | Chạm số dư | [UX03 §7](UX03-Screen-Specs.md#7-resource_ledger--chi-tiết-tài-nguyên) |
| S23 | `building` | Panel công trình | L2 | GSD | Chạm công trình | [UX03 §8](UX03-Screen-Specs.md#8-building--panel-công-trình) |
| S24 | `build_catalog` | Danh mục xây | L3 | [Mới] | Nút Xây, thợ rảnh | [UX03 §9](UX03-Screen-Specs.md#9-build_catalog-và-placement) |
| S25 | `placement` | Chế độ đặt / sửa đảo | Thay L1 | [Mới] | `build_catalog`, "Di chuyển" | [UX03 §9](UX03-Screen-Specs.md#9-build_catalog-và-placement) |
| S26 | `leader_profile` | Hồ sơ thủ lĩnh | L3 | [Mới] | Avatar | [UX03 §10](UX03-Screen-Specs.md#10-leader_profile--hồ-sơ-thủ-lĩnh) |
| S27 | `story` | Hành trình đảo (5 chương cốt truyện) | L3 | GSD | Tab Hành trình trong `quest` | [UX03 §28](UX03-Screen-Specs.md#28-story--hành-trình-đảo) |
| S28 | `craft` | Chế tạo | L3 | GSD | Nhà chính, Tổ rồng, Túi đồ | [UX03 §29](UX03-Screen-Specs.md#29-craft--chế-tạo) |

## 3. Rồng (P1)

| # | Mã | Tên | Lớp | Nguồn mã | Mở từ | Đặc tả |
|---|---|---|---|---|---|---|
| S30 | `dragon_list` | Danh sách đàn rồng | L3 | [Mới] | Nút Rồng | [UX03 §11](UX03-Screen-Specs.md#11-dragon_list--đàn-rồng) |
| S31 | `dragon_panel` | Panel rồng trên đảo | L2 | [Mới] | Chạm rồng | [UX03 §12](UX03-Screen-Specs.md#12-dragon_panel-và-dragon_profile) |
| S32 | `dragon_profile` | Hồ sơ rồng (5 tab) | L3 | GSD | Panel, danh sách | [UX03 §12](UX03-Screen-Specs.md#12-dragon_panel-và-dragon_profile) |
| S33 | `genetics_view` | Gen và phả hệ | Tab của S32 | GSD | Hồ sơ | [UX03 §12](UX03-Screen-Specs.md#12-dragon_panel-và-dragon_profile) |
| S34 | `skills` | Kỹ năng | L3 | GSD | Hồ sơ | [UX03 §13](UX03-Screen-Specs.md#13-skills--kỹ-năng) |
| S35 | `gear_view` | Trang bị | L3 | GSD | Hồ sơ | [UX03 §14](UX03-Screen-Specs.md#14-gear_view--trang-bị) |
| S36 | `hatch` | Ấp trứng | L3 | GSD | Tổ rồng, Việc cần làm | [UX03 §15](UX03-Screen-Specs.md#15-hatch--ấp-trứng) |
| S37 | `breed` | Lai tạo | L3 | GSD | Hồ sơ rồng (tab Gen · Nguyên tố) | [UX03 §16](UX03-Screen-Specs.md#16-breed--lai-tạo) |
| S38 | `evolve` | Tiến hóa | L3 | GSD | Hồ sơ | [UX03 §17](UX03-Screen-Specs.md#17-evolve--tiến-hóa) |
| S39 | `hatch_reveal` | Rồng nở / tiến hóa xong | L4 | [Mới] | Claim ấp/tiến hóa | [UX03 §15](UX03-Screen-Specs.md#15-hatch--ấp-trứng) |

## 4. Chiến đấu PvE (P1, 20 màn)

| # | Mã | Tên | Lớp | Nguồn mã | Mở từ | Đặc tả |
|---|---|---|---|---|---|---|
| S40 | `pve` | Bản đồ màn quanh đảo | L3 | GSD | Nút PvE | [UX03 §18](UX03-Screen-Specs.md#18-pve--bản-đồ-màn) |
| S41 | `pve_prep` | Chuẩn bị trận | L3 | [Mới] (thao tác `lineup`, `tactics` của `pve`) | Chọn màn | [UX03 §19](UX03-Screen-Specs.md#19-pve_prep--chuẩn-bị-trận) |
| S42 | `battle_replay` | Phát lại trận | L3 | [Mới] (thao tác `replay`, `skip`) | Sau `battle.resolve` | [UX03 §20](UX03-Screen-Specs.md#20-battle_replay--phát-lại-trận) |
| S43 | `pve_result` | Kết quả trận | L4 | GSD | Hết phát lại / Bỏ qua | [UX03 §21](UX03-Screen-Specs.md#21-pve_result--kết-quả) |

## 5. Tiến trình, kho, hệ thống phụ (P1)

| # | Mã | Tên | Lớp | Nguồn mã | Mở từ | Đặc tả |
|---|---|---|---|---|---|---|
| S50 | `quest` | Nhiệm vụ (Chính, Ngày, Tuần) | L3 | GSD | Menu phụ | [UX03 §22](UX03-Screen-Specs.md#22-quest--nhiệm-vụ) |
| S51 | `mail` | Hộp thư | L3 | GSD | Menu phụ | [UX03 §23](UX03-Screen-Specs.md#23-mail--hộp-thư) |
| S52 | `bag` | Túi đồ | L3 | GSD | Menu phụ | [UX03 §24](UX03-Screen-Specs.md#24-bag--túi-đồ) |
| S53 | `codex` | Codex loài | L3 | GSD | Menu phụ | [UX03 §25](UX03-Screen-Specs.md#25-codex) |
| S54 | `progress` | Tiến trình nhà chính | L3 | [Mới] (D20.41) | Nhiệm vụ, Hồ sơ thủ lĩnh | [UX03 §22](UX03-Screen-Specs.md#22-quest--nhiệm-vụ) |
| S55 | `settings` | Cài đặt | L3 | GSD | Menu phụ | [UX03 §26](UX03-Screen-Specs.md#26-settings-và-tài-khoản) |
| S56 | `account_view` | Tài khoản | L3 | GSD | Cài đặt | [UX03 §26](UX03-Screen-Specs.md#26-settings-và-tài-khoản) |
| S57 | `account_link` | Liên kết tài khoản | L4/L3 | [Mới] | Thẻ nhắc, Tài khoản | [UX03 §26](UX03-Screen-Specs.md#26-settings-và-tài-khoản) |
| S58 | `account_delete` | Xóa tài khoản | L3 | [Mới] | Tài khoản | [UX03 §26](UX03-Screen-Specs.md#26-settings-và-tài-khoản) |
| S59 | `link_reminder` | Thẻ nhắc liên kết | L4 | [Mới] | Tự động (D01-Detail §2.2) | [UX03 §26](UX03-Screen-Specs.md#26-settings-và-tài-khoản) |

## 6. Hộp thoại dùng chung (P1)

| # | Mã | Dùng cho | Đặc tả |
|---|---|---|---|
| S60 | `confirm_cost` | Thao tác có `confirmation_required: true` | [UX05 C-14](UX05-Design-System.md#c-14-hộp-xác-nhận-có-giá) |
| S61 | `confirm_irreversible` | Thả rồng, hủy việc, xóa tài khoản (D21.38) | [UX05 C-15](UX05-Design-System.md#c-15-hộp-xác-nhận-không-hoàn-tác) |
| S62 | `reward_popup` | Nhận nhiều phần thưởng một lần | [UX05 C-18](UX05-Design-System.md#c-18-thẻ-phần-thưởng) |
| S63 | `exit_confirm` | Back ở đảo | [UX01 §3.1](UX01-Principles-IA.md#31-nút-quay-lại) |

## 7. Phase sau và module tùy chọn

Mã và phase lấy theo `ui_screens.json` (GSD 1.5) và `season_economy_actions.json` (GCD 1.6). Tất cả đang tắt ở mọi hồ sơ phát hành; nút của chúng ẩn hẳn khi tắt (D21.31).

| # | Mã | Tên | Phase | Nguồn mã | Đặc tả sâu |
|---|---|---|---|---|---|
| S70 | `research` | Học viện | P2 | GSD | [S70](screens/S70-research.md) |
| S71 | `defense` | Phòng thủ (bố cục, hộ vệ, phạm vi tháp) | P3 | GSD | [S71](screens/S71-defense.md) |
| S72 | `world_map` | Quần đảo | P2 | GSD | [S72](screens/S72-world-map.md), [thiết kế bản đồ](screens/S72-world-map-design.md) |
| S73 | `alliance` | Liên minh | P3 | GSD | [S73](screens/S73-alliance.md) |
| S74 | `market` | Chợ | P3 | GSD | [S74](screens/S74-market.md) |
| S75 | `skin_gallery` | Cảnh quan đảo | P4 | GSD | [S75](screens/S75-skin-gallery.md) |
| S76 | `events` | Sự kiện | P2 (cuối tuần nghiên cứu), P4 (còn lại) | GSD | [S76](screens/S76-events.md) |
| S77 | `shop` | Cửa hàng | Tắt (DIR) | [Mới] | [S77](screens/S77-off-features.md) |
| S78 | `tower` | Tháp thử thách | Thử nghiệm | [Mới] | [S77](screens/S77-off-features.md) |
| S79 | `expedition` | Đoàn viễn chinh | P2 | GSD | [S72](screens/S72-world-map.md) |
| S80 | `raid` | Đột kích | P3 | GSD | [S80](screens/S80-raid.md) |
| S81 | `breed_contract` | Hợp đồng lai | P3 | GSD | [S74](screens/S74-market.md) |
| S82 | `tournament`, `tournament_lineup` | Giải đấu mùa | P3, module tắt | GCD 1.6 | [S82](screens/S82-tournament.md) |
| S83 | `landmark_gallery` | Đại công trình | P4, module tắt | GCD 1.6 | [S75](screens/S75-skin-gallery.md) |
| S84 | `player_card` | Hồ sơ người chơi khác (mọi lối chạm tên/avatar) | P3 | [Mới] | [S84](screens/S84-player-card.md) |
| S85 | `lineup_inspect` | Đội hình người khác (đột kích, báo cáo, giải đấu, boss hội) | P3 | [Mới] | [S85](screens/S85-lineup-inspect.md) |
| S86 | `dragon_inspect` | Rồng của người khác, chỉ đọc | P3 | [Mới] | [S86](screens/S86-dragon-inspect.md) |
| S87 | `island_visit` | Thăm đảo bạn bè/cùng hội | P3 | [Mới] | [S87](screens/S87-island-visit.md) |
| S88 | `map_island_card` | Chạm đảo trên bản đồ | P2 | [Mới] | [S87](screens/S87-island-visit.md#1-s88-map_island_card--chạm-một-đảo-trên-bản-đồ-quần-đảo) |

Module tùy chọn không có màn riêng: **trị thương** (trong S32), **phí luyện kỹ năng** (trong S34), **khắc lưu niệm** (trong S53).

---

## 8. Đối chiếu với GSD

30 màn gốc GSD 1.5 (tập con của `ui_screens.json`) đều có đặc tả: 20 màn P1 (`island`, `dragon_profile`, `hatch`, `breed`, `evolve`, `building`, `skills`, `bag`, `pve`, `quest`, `settings`, `codex`, `gear_view`, `resource_ledger`, `genetics_view`, `account_view`, `pve_result`, `story`, `mail`, `craft`) và 10 màn P2–P4 (`research`, `world_map`, `expedition`, `defense`, `raid`, `alliance`, `market`, `breed_contract`, `skin_gallery`, `events`). 103 thao tác gốc GSD 1.5 trong `screen_actions.json` nằm trong bảng thao tác của màn tương ứng ở UX03.

Tổng bản phát hành đầu: **50 màn và hộp thoại** (S01–S63): 20 mã có trong `ui_screens.json` và 30 mã do bộ 06 thêm. Mã mới và thao tác mới ở dạng máy đọc trong `GameData/GCD-1.0/ux_action_additions.json`.


## 9. Đồng bộ chat và tổng danh mục

70 mã UX (69 hàng, S82 có hai mã), 50 mã P1. Chat bổ sung 11 mã riêng (P3a/b tắt); tổng 81 mã = 41 trong `ui_screens.json` + 40 trong `ux_action_additions.json`, không trùng. 23 khung CW là trạng thái/tab, không phải 23 mã màn. 30 wireframe JSON GSD là tập con lịch sử. Xem [Chat](../08-Chat/README.md).
