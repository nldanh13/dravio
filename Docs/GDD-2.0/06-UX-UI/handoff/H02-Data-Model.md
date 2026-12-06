# H02 — Mô hình dữ liệu phía client

**Thuộc [bàn giao lập trình](README.md).** Dữ liệu của mọi khung đến từ đúng **6 nguồn**, đi qua **kho dữ liệu client** (store), rồi thành **view-model** cho từng thành phần. Schema máy chủ theo [D23-Server-Detail §2](../../03-Tech/D23-Server-Detail.md#2-schema); hợp đồng lệnh theo `mutation_contract.json`.

## 1. Sáu nguồn và ký hiệu dùng trong bảng gắn dữ liệu

| Ký hiệu | Nguồn | Lấy bằng | Ai được ghi | Ví dụ đường dẫn |
|---|---|---|---|---|
| **S** | Trạng thái máy chủ của tài khoản | `session.bootstrap`, `session.delta`, view `public.*` | Chỉ máy chủ | `S:balances.gold.amount` |
| **C** | Danh mục GameData (catalog) theo `config_version` | Tải gói cấu hình khi `config_version` đổi | Không ai (chỉ đọc) | `C:buildings[BLD_004].name_vi` |
| **P** | Kết quả xem trước (`*.preview`) | Gọi endpoint preview khi mở hộp/thẻ | Máy chủ | `P:breed.preview.outcomes[]` |
| **R** | Biên nhận của lệnh ghi | Trả về từ endpoint mutation | Máy chủ | `R:receipt.result.rewards[]` |
| **D** | Giá trị suy ra trên client | Công thức ở §4, chỉ để hiển thị | Client | `D:buffer_now(building)` |
| **L** | Cài đặt cục bộ | Bộ nhớ máy (PlayerPrefs hoặc tương đương) | Client | `L:settings.text_scale` |

Câu chữ cố định lấy từ khóa bản địa hóa `ui.*` (ghi là **K:** `ui.hatch.start`). Tên nội dung lấy từ catalog (`C:…name_vi`) qua khóa `<loại>.<id>.name` khi có bản dịch ([LOCALIZATION](../../04-Business-LiveOps/LOCALIZATION.md)).

## 2. Kho dữ liệu client

Mỗi kho giữ bản sao **chỉ đọc** của dữ liệu máy chủ, cập nhật từ bootstrap, delta và biên nhận. Thành phần không gọi mạng trực tiếp; chúng đọc kho và gửi lệnh qua `CommandBus`.

| Kho | Bảng máy chủ (D23 §2) | Trường chính | Ghi chú |
|---|---|---|---|
| `SessionStore` | `sessions`, phản hồi bootstrap | `server_now`, `clock_offset_ms`, `session_epoch`, `config_version`, `revision`, `feature_flags{}` | `clock_offset_ms = server_now − giờ máy lúc nhận`; mọi đồng hồ đếm ngược dùng giờ đã hiệu chỉnh |
| `AccountStore` | `accounts` | `uid`, `region_profile`, `status`, `leader_name`, `leader_model`, `leader_level`, `leader_exp`, `hq_level`, `linked`, `birth_year` | `status = deleting` → hộp hủy xóa khi vào game |
| `BalanceStore` | `balances` | `gold`, `food`, `wood`, `stone`, `crystal`, `diamond` (`amount`), `diamond_paid` | Số dư **thật**; phần đặt trước nằm ở `reservations` |
| `ReservationStore` | `reservations` | theo `job_id`: `resource`, `amount` | Dùng cho chữ "đã giữ cho hàng chờ" |
| `BuildingStore` | `buildings`, `producer_state` | `id`, `type_id`, `level`, `step`, `x`, `y`, `rotation`, `specialization_id`; sản xuất: `rate_per_hour_milli`, `buffer_cap`, `last_settled_at`, `carry_milli` | Đệm hiện tại là giá trị suy ra (§4.1) |
| `JobStore` | `jobs` | `id`, `kind`, `target_id`, `state`, `start_at`, `end_at`, `paused_remaining_ms` | Ô thợ, ô ấp, slot nghiên cứu, tiến hóa đều đọc từ đây theo `kind` |
| `DragonStore` | `dragons`, `bio_state`, `dragon_tasks`, `skill_state` | xem H04 §1 | Trang 50 rồng (D23.30); hồ sơ tải thêm khi mở |
| `EggStore` | `eggs` | `id`, `species_id`, `source`, `state` (+ trường đề xuất §6) | Ô ấp nối `jobs(kind=incubate, target_id=egg_id)` |
| `InventoryStore` | `inventory` | `item_id`, `qty` | Vật phẩm xếp chồng |
| `GearStore` | **đề xuất** `gear_instances` (§6) | `id`, `definition_id`, `enhance`, `substats[]`, `sockets[]`, `equipped_dragon_id`, `preset` | Trang bị là bản thể, không xếp chồng |
| `QuestStore` | **đề xuất** `quest_progress` + `reward_claims` | `quest_id`, `progress`, `state`; `claim_key` | Gồm nhiệm vụ chính, ngày, tuần, cốt truyện, thành tựu |
| `MailStore` | **đề xuất** `mail` | xem §6 | |
| `CodexStore` | **đề xuất** `codex_entries` | `subject_id` (loài/hình thái), `state` (unknown/seen/owned_before/owned), `count` | |
| `LeaderStore` | **đề xuất** `titles_owned`, `accounts.equipped_title_id` | `title_id`, `claimed` | |
| `BattleStore` | `battles` | `id`, `encounter_id`, `result`, `report`, `log` (tải khi phát lại) | Log ≤ 64 KB, tải riêng |
| `ConfigStore` | `ops.config_versions.payload` | Mọi file GameData cần cho client | Lưu đĩa theo `checksum`; chỉ tải lại khi đổi |
| `SettingsStore` | — (L) | âm thanh, hiển thị, trợ năng, thông báo, ngôn ngữ | D21.43 |

## 3. Vòng đời dữ liệu

| Lúc | Làm gì | Kho bị đổi |
|---|---|---|
| Mở game | `session.bootstrap` (≤ 200 KB) → nạp mọi kho; so `config_version` với gói trên đĩa, khác thì tải gói mới trước khi dựng đảo | Tất cả |
| Quay lại app (nền → trước) | `session.delta?since=revision`; quá 1.000 revision → bootstrap lại | Theo delta |
| Mỗi giây | Không gọi mạng. Đồng hồ đếm ngược, đệm sản xuất, thanh sinh học tính lại bằng §4 | Không đổi kho, chỉ view-model |
| Gửi lệnh ghi | `CommandBus.send(endpoint, payload)` → khóa nút (pending) → biên nhận → áp `R` vào kho, đặt `revision` mới → mở khóa | Theo biên nhận |
| Biên nhận có `revision` nhảy > 1 | Gọi `session.delta` để lấy thay đổi khác (ví dụ việc xong do scheduler) | Theo delta |
| Job đến `end_at` trên client | Hiện "Xong" ngay (giao diện), đồng thời gọi `session.delta`; nút **Nhận** chỉ bật khi delta xác nhận `state = done` | `JobStore` |
| `VERSION_MISMATCH` | Tải gói cấu hình mới, gửi lại lệnh một lần với cùng `request_id` | `ConfigStore` |
| Mất mạng | Giữ kho như cũ, khóa mọi lệnh ghi; kết nối lại → delta | — |

**Không bao giờ** hiện thành công trước khi có biên nhận `committed` (D21.35). Không tự cộng/trừ số dư ở client ngoài việc áp biên nhận.

## 4. Giá trị suy ra (D) — chỉ để hiển thị

### 4.1 Đệm sản xuất hiện tại
```
buffer_now(b) = min( b.buffer_cap,
                     floor( (b.carry_milli + b.rate_per_hour_milli × (now − b.last_settled_at)/3600 s) / 1000 ) )
```
`now` = giờ máy + `clock_offset_ms`. Bong bóng thu hoạch (`island.scene.bubble`) hiện khi `buffer_now ≥ 50% buffer_cap` (UX08 B1); nút "Thu hoạch {n}" trong panel hiện khi `buffer_now ≥ 1`. Khi đầy: bong bóng đổi biểu tượng "đầy", **không** đổi màu cảnh báo trên HUD (D11.47).

### 4.2 Thời gian còn lại của việc
```
remaining(job) = job.state = 'paused' ? job.paused_remaining_ms : max(0, job.end_at − now)
```
Định dạng theo C-13 (H08 §1). Ngưỡng miễn phí: `remaining ≤ C:builder_rules.free_finish_thresholds_seconds[era]` → nút "Xong miễn phí".

### 4.3 Chỉ số sinh học hiện tại
Máy chủ trả `bio_state` đã quyết toán ở `settled_at`. Client chiếu tới `now` bằng đúng tham số `C:biology_rules` (`hunger_loss_per_hour`, `energy_delta_per_hour` theo trạng thái) chỉ để thanh không đứng yên; sai số được thay khi có delta. **Không** hiện giá trị tương lai hay "sẽ đói lúc…" (D21.15).

### 4.4 Ngưỡng bảo vệ tài nguyên
```
protected(resource) = Σ C:building_levels_release[type, level].protection_each_resource  (Nhà chính + Kho cơ bản/Kho tinh thể)
                      × (1 + bonus chuyên môn Kho nếu có)
```
Chỉ hiện ở panel Kho ([UX09 §1.2](../UX09-Storage-Inventory.md#12-panel-kho-cơ-bản-bld_008-và-kho-tinh-thể-bld_011)), không hiện trên HUD.

### 4.5 Giá và thời gian công trình
`C:building_levels_release[id = <type>_<level+1>]`: `cost_each_step`, `seconds_each_step`, `steps`, `min_hq`. Tốc độ nhiều thợ: `C:builder_rules.combined_speeds[n−1]`; rồng hỗ trợ cộng theo `dragon_support_cap`. Client chỉ **ước tính** để hiện trước; con số cuối cùng lấy từ biên nhận.

### 4.6 Thời gian ấp
`30 phút × hệ số độ hiếm × hệ số cỡ`, chặn 30 phút–24 giờ (D07-Detail §6). Dùng cho thẻ trứng trước khi gọi `egg.hatch_preview`; sau preview dùng `P`.

### 4.7 Đếm "làm được ×n" (chế tạo, nâng cấp)
`n = min over inputs ( floor(S:inventory[item].qty / need) ), floor(S:balances[res] / cost) )`, chặn bởi `batch_max`.

## 5. View-model: hợp đồng giữa kho và thành phần

Mỗi thành phần nhận một object phẳng đã định dạng, không tự tra kho. Ví dụ:

```text
ResourceChipVM   { resource_id, icon_key, amount_text, amount_exact, is_new_change }
JobSlotVM        { job_id, title_text, remaining_ms, progress_0_1, state: running|paused|done|idle, can_free_finish, actions[] }
DragonCardVM     { dragon_id, name_text, species_text, level_text, element_ids[], rarity_text, age_stage, badge: hungry|tired|sick|busy|done|null, task_text }
CostLineVM       { icon_key, name_text, need, have, after, is_short }
RewardItemVM     { icon_key, name_text, qty_text, is_new }
ActionVM         { label_key, enabled, disabled_reason_key, pending, ux_id, endpoint }
```

`ActionVM.disabled_reason_key` bắt buộc khi `enabled = false` (mọi nút khóa phải nói lý do).

## 6. Dữ liệu máy chủ còn thiếu cho UI (đề xuất thêm vào D23)

Bảng này là phần mở rộng của [D23](../../03-Tech/D23-Server-Detail.md) cho migration P1. Cột phục vụ phase sau chỉ được sử dụng khi phase tương ứng mở.

| Bảng / cột đề xuất | Trường | Dùng ở |
|---|---|---|
| `game.eggs` thêm cột | `rarity`, `size`, `parent_a`, `parent_b`, `reserved_for_job_id`, `created_at` | `hatch`, `breed` (giữ chỗ), thẻ trứng |
| `game.dragons` thêm cột | `nickname`, `size`, `evolution_attempts_used`, `evolution_attempts_max`, `evo_pity`, `is_representative` | Hồ sơ, tiến hóa |
| `game.gear_instances` | `id`, `uid`, `definition_id`, `enhance`, `enhance_pity`, `substats jsonb`, `sockets jsonb`, `equipped_dragon_id`, `preset_mask` | `gear_view`, `bag` |
| `game.quest_progress` | `uid`, `quest_id`, `period_key`, `progress`, `state` | `quest`, `story`, `todo` |
| `game.mail` | `id`, `uid`, `kind`, `title_key`, `body_key`, `params jsonb`, `rewards jsonb`, `entitlement_id`, `expires_at`, `waiting_reason`, `read_at`, `claimed_at` | `mail`, `todo` |
| `game.codex_entries` | `uid`, `subject_id`, `state`, `first_at`, `count` | `codex`, `hatch_reveal` |
| `game.titles_owned` + `accounts.equipped_title_id` | `uid`, `title_id`, `claimed_at` | `leader_profile` |
| `game.autofeed_settings` | `uid`, `enabled`, `feed_below`, `feed_to` | Hộp tự cho ăn |
| `game.obstacles` | `id`, `uid`, `type_id`, `x`, `y`, `state` | Đảo, panel chướng ngại |
| `game.roads` | `uid`, `x`, `y` | Chế độ đặt đường |
| `accounts` thêm cột | `builders_owned`, `island_size`, `tutorial_flags jsonb`, `journey_step`, `last_seen_at`, `link_reminder_snooze_until`, `playtime_today_s` | HUD, hướng dẫn, `welcome_back`, thẻ nhắc |

`session.bootstrap` cần trả thêm: số thư chưa nhận, số nhiệm vụ nhận được (cho huy hiệu HUD), tóm tắt `welcome_back` khi `now − last_seen_at > 4 giờ`.
