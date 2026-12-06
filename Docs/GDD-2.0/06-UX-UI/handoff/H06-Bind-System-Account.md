# H06 — Gắn dữ liệu: Hệ thống, tài khoản, hộp thoại, thư, túi, cài đặt

**Thuộc [bàn giao lập trình](README.md).** Mã phần tử theo [UX08 §A, §E](../UX08-Element-Inventory.md#a-hệ-thống-và-tài-khoản).

## 1. `boot` và chuỗi khởi động

| Bước | Gọi | `boot.progress` | Lỗi → màn |
|---|---|---|---|
| 1. Kiểm phiên bản app | `GET /version` → `min_version` | 10% | Thấp hơn → `force_update` |
| 2. Đăng nhập (khách hoặc đã liên kết) | Supabase Auth | 25% | Mạng → `boot.retry` |
| 3. `session.bootstrap` | — | 50% | `MAINTENANCE` → `maintenance`; `SESSION_REPLACED` → `session_replaced` |
| 4. Gói cấu hình nếu `config_version` khác | Tải + kiểm `checksum` | 75% | Lỗi checksum → thử lại 1 lần rồi `boot.retry` |
| 5. Tải asset cảnh đảo | Addressables | 100% | — |
| 6. Định tuyến | `account` rỗng → `region_gate`; `leader_name` rỗng → `leader_create`; hướng dẫn chưa xong → `tutorial`; còn lại → `island` (+ `welcome_back`) | — | — |

`boot.tip`: ngẫu nhiên từ `K:ui.tip.*`. `boot.version`: `Application.version` + 8 ký tự đầu `uid`.

## 2. Màn hệ thống (K7)

| Màn | Dữ liệu |
|---|---|
| `force_update` | `min_version`, đường dẫn cửa hàng theo nền tảng |
| `maintenance` | `S:flags.maintenance_end_at` → giờ địa phương |
| `session_replaced` | Không dữ liệu; nút gọi lại bootstrap |
| `playtime_limit` | `S:account.playtime_today_s` [ĐX], giới hạn theo hồ sơ `vn` (D23 §6); `sys.jobs` = 3 job kết thúc sớm nhất |
| `offline_full` | Không dữ liệu |

## 3. Tạo tài khoản

| Mã | Nguồn / gửi | Kiểm tra client | Lỗi máy chủ |
|---|---|---|---|
| `region.region_label` | Quốc gia cửa hàng → `region_profile` | — | — |
| `region.birth_year` | Chọn → gửi `birth_year` | 1900 … năm hiện tại | UX06 |
| `region.start` | `account.create` (`region_profile`, `birth_year`, `tos_version`, `privacy_version`) | Đủ 3 mục | — |
| `vnv.*`, `gdn.*` | `vn.phone_otp_send`, `vn.phone_otp_verify`; dưới 16 tuổi → `guardian_consent` | Số VN 9–10 chữ số | Mã sai, hết hạn → UX06 |
| `leader.name` | `leader.create` (`leader_name`, `leader_model`) | 3–16 ký tự, chữ có dấu, số, khoảng trắng đơn | `NAME_TAKEN`, `NAME_INVALID` → ô đỏ + câu |
| `leader.random` | Ghép từ `K:ui.leader.random_parts.*` | Kiểm như trên | — |

## 4. `tutorial`

Mỗi bước từ `C:tutorial_steps[i].fields`: đích (ux_id cần khoét lỗ), câu bong bóng, điều kiện hoàn thành (`progress_event_id`). Lớp phủ đọc **ux_id** để tìm vị trí trên màn (H01 §3), nên mọi node đích phải có `ux_id` đúng. Hoàn thành: máy chủ ghi `tutorial_flags` [ĐX] trong biên nhận của chính hành động đó.

## 5. Hộp thoại dùng chung (K6)

| Mã | Nguồn |
|---|---|
| `dlg.title` | `K:ui.dlg.<action>.title` + tên đối tượng |
| `dlg.cost` | `P:*.preview.cost` (ưu tiên) hoặc catalog; số dư sau = `S:balances − cost` |
| `dlg.meta` | `P:*.preview`: `seconds`, `success_percent`, lượt còn |
| `dlg.keep` | `P:*.preview.keeps[]`, `loses[]` |
| `dlg.confirm` | Gửi lệnh kèm `preview_id`; khóa khi thiếu, khi chưa gõ đúng, khi mất mạng |
| `reward.grid` | `R:result.rewards[]`; "Mới" khi item chưa từng có (`L:seen_items`) |

**Xem trước hết hạn:** khi lệnh trả `PREVIEW_EXPIRED`/`VERSION_MISMATCH`, hộp gọi lại preview, cập nhật số, giữ hộp mở, đổi nút thành "Xác nhận giá mới".

## 6. `mail` (K3)

| Mã | Nguồn [ĐX `game.mail`] | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `mail.tabs` | `kind` ∈ reward / report / notice | Huy hiệu chưa đọc | — |
| `mail.row` | `title_key` + `params`, `created_at`, `expires_at`, `read_at`, `claimed_at`, `waiting_reason` | "Còn {n} ngày" (ẩn khi không hết hạn); "Chờ chỗ trống" | Tab trống: C-25 |
| `mail.detail` | `body_key` + `params`, `rewards[]` | `RewardItemVM[]` | — |
| `mail.claim` | → `UI_mail_claim` (`mail_id`) | — | Khóa "Chờ chỗ trống" khi `waiting_reason` (đàn/kho trứng đầy) |
| `mail.claim_all` | Thư có thưởng, không `waiting_reason` | — | Ẩn khi không có |

Mở thư đánh dấu đọc bằng `mail.read` (không cần chờ biên nhận để đổi giao diện; đây là ngoại lệ duy nhất vì không đổi tài sản).

## 7. `bag` (K3)

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `bag.tabs` | `C:item_details.ui_category` | 7 tab | — |
| `bag.cell` | `S:inventory` (`item_id`, `qty`) + `GearStore`; `C:item_details.icon_key`, `C:items.name_vi` | "×{qty}" rút gọn; chấm "Mới" theo `L:seen_items` | — |
| `bag.detail` | `C:item_details.description_vi`, `stack_max`, `expires` | — | — |
| `bag.sources` | `C:item_details.acquisition_refs[]` → router | "Đi tới" | Không nguồn: ẩn |
| `bag.action` | `C:item_details.use_action`, `target_rule` | Nhãn theo hành động | `use_action = none` → "Xem nơi dùng" |
| `bag.use.dialog` | `P:item.use_preview` (`qty`, `target_id`) | C-23 + kết quả | — |
| `bag.empty` | Tab rỗng | `K:ui.bag.empty.<tab>` | — |

## 8. `settings` (K3)

Toàn bộ là **L:** (đổi có hiệu lực ngay, lưu `PlayerPrefs`), trừ:

| Mục | Nguồn / gửi |
|---|---|
| `notify.push_master`, `notify.push.*` | L + đồng bộ `account.notification_prefs` lên máy chủ (để máy chủ biết có gửi push không); quyền hệ thống đọc từ Android |
| `lang` | L; đổi → tải bảng chữ của ngôn ngữ, dựng lại màn hiện tại |
| `support.player_id` | `S:account.uid` |
| `support.report_bug` | Gửi `support.report` với mô tả + log 200 dòng cuối + `config_version`, `app_version`, thiết bị |
| `display.quality` mặc định | `C:perf_budgets` theo hạng máy |

## 9. Tài khoản

| Mã | Nguồn / gửi | Ghi chú |
|---|---|---|
| `acc.status` | `S:account.uid` (rút gọn), `region_profile`, `linked` (provider) | Khách: "Chưa liên kết" màu vàng |
| `link.provider` | Supabase Auth link identity | Thành công → `link_account_completed` |
| `link.conflict.card_a/b` | `account.link_conflict_preview`: `leader_name`, `hq_level`, `dragon_count`, `diamond`, `diamond_paid`, `last_seen_at` | `link.conflict.warn` khi bản bị bỏ có `diamond_paid > 0` |
| `link.conflict.hold` | Giữ 3 giây → `account.link_resolve` (`keep = a|b`) | — |
| `del.*` | `account.delete_request` → `status = deleting`, ngày xóa = +7 ngày | Đăng nhập lại trong 7 ngày: hộp hủy xóa |
| `remind.later` | `account.link_reminder_snooze` (7 ngày) [ĐX] | — |
