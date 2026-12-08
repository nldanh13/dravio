# Wireframe tĩnh

**Thuộc [khung UX/UI](../README.md).** 80 khung độ trung thực thấp, phủ **cả 50 màn và hộp thoại** của bản phát hành đầu (W72–W76 là màn xem người chơi khác, W77–W79 là ba mức zoom của bản đồ thế giới, W80–W81 là hải đồ 2.5D và xem trước hải trình, đều ở P2–P3), **mọi tab** của hồ sơ rồng, công trình, nhiệm vụ và cài đặt, các kho và hộp thoại dùng chung. Vẽ trên lưới 1920 × 1080 (W19 là 21:9) với tỷ lệ **1 dp = 2,5 px**, nên nút 64 dp, chữ 16 sp và panel 45% trong hình có đúng cỡ thật trên máy 1080p ~400 dpi. Màu theo token [UX05](../UX05-Design-System.md). Hình rồng, công trình và biểu tượng chỉ là chỗ giữ; art thật theo [ART_BIBLE](../../02-World-Art-Audio/ART_BIBLE.md). Từng phần tử trong hình có mã và mô tả ở [UX08](../UX08-Element-Inventory.md).

Nguồn: [wireframes.html](wireframes.html) (mở bằng trình duyệt; mỗi màn là một `<section>`). Sửa HTML rồi chụp lại PNG.

**Phát hiện khi vẽ:** 7 tab hồ sơ rồng và 8 tab cài đặt không vừa chiều cao màn ngang (~410 dp). Hồ sơ rồng gom còn 5 tab; Cài đặt và Túi dùng cột tab **cuộn được**, tab đang chọn luôn nằm trong khung.


## Đảo

| Mã | Màn | Hình |
|---|---|---|
| W01 | `island` 16:9 | ![W01](W01.png) |
| W19 | `island` 21:9 có tai thỏ | ![W19](W19.png) |
| W02 | `todo` | ![W02](W02.png) |
| W63 | `welcome_back` | ![W63](W63.png) |
| W64 | `resource_ledger` | ![W64](W64.png) |
| W03 | `building` · Thông tin (thiếu tài nguyên) | ![W03](W03.png) |
| W20 | `building` · Nâng cấp | ![W20](W20.png) |
| W21 | `building` · Chuyên môn | ![W21](W21.png) |

## Kho

| Mã | Màn | Hình |
|---|---|---|
| W65 | Kho cơ bản (P1) | ![W65](W65.png) |

## Đảo

| Mã | Màn | Hình |
|---|---|---|
| W22 | `build_catalog` | ![W22](W22.png) |
| W04 | `placement` | ![W04](W04.png) |
| W23 | `leader_profile` | ![W23](W23.png) |

## Rồng

| Mã | Màn | Hình |
|---|---|---|
| W05 | `dragon_list` | ![W05](W05.png) |
| W24 | `dragon_list` · tấm lọc | ![W24](W24.png) |
| W25 | `dragon_panel` | ![W25](W25.png) |
| W06 | `dragon_profile` · Tổng quan | ![W06](W06.png) |
| W26 | `dragon_profile` · Gen · Nguyên tố | ![W26](W26.png) |
| W27 | `dragon_profile` · Kỹ năng | ![W27](W27.png) |
| W28 | `dragon_profile` · Trang bị | ![W28](W28.png) |
| W29 | `dragon_profile` · Tiến hóa | ![W29](W29.png) |
| W30 | `genetics_view` (phả hệ) | ![W30](W30.png) |
| W07 | `skills` | ![W07](W07.png) |
| W31 | `skills` · hộp học | ![W31](W31.png) |
| W08 | `gear_view` | ![W08](W08.png) |
| W32 | `gear_view` · hộp cường hóa | ![W32](W32.png) |
| W09 | `hatch` (kho trứng, ô ấp) | ![W09](W09.png) |
| W33 | `hatch_reveal` | ![W33](W33.png) |
| W10 | `breed` | ![W10](W10.png) |
| W11 | `evolve` | ![W11](W11.png) |

## Chiến đấu

| Mã | Màn | Hình |
|---|---|---|
| W12 | `pve` | ![W12](W12.png) |
| W13 | `pve_prep` | ![W13](W13.png) |
| W14 | `battle_replay` | ![W14](W14.png) |
| W16 | `pve_result` · thắng | ![W16](W16.png) |
| W34 | `pve_result` · thua | ![W34](W34.png) |

## Tiến trình

| Mã | Màn | Hình |
|---|---|---|
| W15 | `quest` · Chính | ![W15](W15.png) |
| W35 | `quest` · Ngày (thanh điểm, rương mốc) | ![W35](W35.png) |
| W36 | `progress` | ![W36](W36.png) |

## Kho

| Mã | Màn | Hình |
|---|---|---|
| W37 | `mail` | ![W37](W37.png) |
| W38 | `bag` | ![W38](W38.png) |
| W39 | `bag` · hộp sử dụng | ![W39](W39.png) |

## Tiến trình

| Mã | Màn | Hình |
|---|---|---|
| W40 | `codex` | ![W40](W40.png) |

## Cài đặt

| Mã | Màn | Hình |
|---|---|---|
| W41 | `settings` · Âm thanh | ![W41](W41.png) |
| W49 | `settings` · Hiển thị | ![W49](W49.png) |
| W18 | `settings` · Trợ năng | ![W18](W18.png) |
| W42 | `settings` · Thông báo | ![W42](W42.png) |
| W44 | `account_view` (tab Tài khoản) | ![W44](W44.png) |
| W43 | `settings` · Hỗ trợ | ![W43](W43.png) |
| W51 | `settings` · Pháp lý | ![W51](W51.png) |
| W45 | `account_link` · xung đột | ![W45](W45.png) |
| W46 | `account_delete` | ![W46](W46.png) |
| W47 | `link_reminder` | ![W47](W47.png) |

## Hệ thống

| Mã | Màn | Hình |
|---|---|---|
| W52 | `boot` | ![W52](W52.png) |
| W53 | `force_update` | ![W53](W53.png) |
| W54 | `maintenance` | ![W54](W54.png) |
| W55 | `session_replaced` | ![W55](W55.png) |
| W56 | `playtime_limit` | ![W56](W56.png) |
| W57 | `offline_full` | ![W57](W57.png) |
| W58 | `region_gate` | ![W58](W58.png) |
| W59 | `vn_phone_verify` | ![W59](W59.png) |
| W60 | `guardian_consent` | ![W60](W60.png) |
| W61 | `leader_create` | ![W61](W61.png) |
| W62 | `tutorial` | ![W62](W62.png) |

## Hộp thoại

| Mã | Màn | Hình |
|---|---|---|
| W17 | `confirm_cost` + banner mất mạng | ![W17](W17.png) |
| W66 | `confirm_irreversible` | ![W66](W66.png) |
| W67 | `reward_popup` | ![W67](W67.png) |
| W68 | `exit_confirm` | ![W68](W68.png) |
| W69 | Thẻ thiếu tài nguyên (C-16) | ![W69](W69.png) |

## Màn GSD 1.5 bổ sung

| Mã | Màn | Hình |
|---|---|---|
| W70 | `story` — Hành trình đảo | ![W70](W70.png) |
| W71 | `craft` — Chế tạo | ![W71](W71.png) |
| W72 | `player_card` — Hồ sơ người chơi khác (mở từ chat, bạn bè) | ![W72](W72.png) |
| W73 | `lineup_inspect` — Đội hình người khác | ![W73](W73.png) |
| W74 | `dragon_inspect` — Rồng của người khác, chỉ đọc | ![W74](W74.png) |
| W75 | `map_island_card` — Chạm đảo bạn bè trên bản đồ | ![W75](W75.png) |
| W76 | `island_visit` — Thăm đảo người khác | ![W76](W76.png) |
| W77 | `world_map` — Z1 toàn vùng: 24 điểm và 26 tuyến đúng tọa độ, sương mù, biển đảo nhà | ![W77](W77.png) |
| W78 | `world_map` — Z2 mặc định: tên điểm, cấp mỏ, dải đoàn, nút về bến | ![W78](W78.png) |
| W79 | `world_map` — Z3 cận + panel điểm | ![W79](W79.png) |
| W80 | `world_map` — hải đồ 2.5D: đảo trên biển, ba dải độ sâu, luồng có phao, bến cập đảo, la bàn, thước, chú giải | ![W80](W80.png) |
| W81 | `world_map` — xem trước hải trình: bảng chặng, phương thức và hải lưu từng chặng, vòng 15/30 phút | ![W81](W81.png) |

## Phase sau

| Mã | Màn | Hình |
|---|---|---|
| W48 | `research` (P2) | ![W48](W48.png) |
