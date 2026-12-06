# H03 — Gắn dữ liệu: Đảo

**Thuộc [bàn giao lập trình](README.md).** Mã phần tử theo [UX08 §B](../UX08-Element-Inventory.md#b-đảo); ký hiệu nguồn theo [README](README.md#ký-hiệu-trong-bảng-gắn-dữ-liệu). Khung của từng màn ở [H01 §4](H01-Frames.md#4-mẫu-khung-cho-từng-màn).

## 1. `island` — HUD và cảnh (K1)

| Mã | Nguồn | Hiển thị | Cập nhật khi | Rỗng / lỗi |
|---|---|---|---|---|
| `island.hud.avatar` | `S:account.leader_model` → `C:art_assets`; `S:account.leader_level`, `leader_exp`; `C:leader_xp_levels[level].next_xp` | Ảnh, vòng XP = `exp / next_xp`, chip "Cấp {n}"; chấm khi có danh hiệu chưa xem | Biên nhận có `leader_exp`; delta | Cấp tối đa: vòng đầy, không số |
| `island.hud.res.<id>` | `S:balances[id].amount`; thứ tự và biểu tượng `C:resources` | Số rút gọn (H08 §1.1); nhảy số 400 ms khi đổi | Biên nhận có `ledger_ids`; delta | Tinh thể ẩn khi `S:account.hq_level < 10`; kim cương luôn hiện |
| `island.side.quest` | `D:count(QuestStore.state = claimable)` [ĐX] | Huy hiệu số, "9+" khi > 9 | Delta; biên nhận `quest.claim` | Ẩn tới khi `S:account.tutorial_flags.done` [ĐX] |
| `island.side.mail` | `S:bootstrap.unclaimed_mail_count` [ĐX], sau đó `MailStore` | Huy hiệu số | Delta; biên nhận `mail.claim*` | Ẩn khi `hq_level < 2` |
| `island.side.bag` | `D:any(InventoryStore.is_new)` (L: danh sách đã xem) | Chấm "Mới" | Biên nhận có vật phẩm | Ẩn khi `hq_level < 2` |
| `island.side.codex` | `D:count(codex mốc nhận được)` [ĐX] | Huy hiệu | Delta | Ẩn khi `hq_level < 3` |
| `island.side.settings` | `S:session.recommended_update` | Chấm | Bootstrap | — |
| `island.builder.slot[i]` | `S:account.builders_owned` [ĐX]; `JobStore` lọc `kind ∈ {build, upgrade}` sắp theo `start_at` | `JobSlotVM` (H02 §5): tên công trình `C:buildings[type_id].name_vi`, "Cấp {n} · bậc {k}/2", `D:remaining` | Mỗi giây (đếm); delta; biên nhận | Ô vượt số thợ: trạng thái khóa + "Mở thợ ở Nhà chính {hq}" từ `C:builder_rules.unlock[i].hq`; ô không việc: "Rảnh" |
| `island.main.todo` | `D:count(todo rows)` (§3) | Huy hiệu số | Như §3 | Không huy hiệu khi 0 |
| `island.main.pve` | `S:account.hq_level`, `C:pve_stages[0].unlock_hq` | — | Biên nhận nâng NC | Ẩn khi chưa đủ |
| `island.main.build` | `D:any(C:buildings.unlock_hq == hq_level và chưa xem)` (L) | Chấm | Nâng NC | — |
| `island.scene.building` | `S:buildings[]`: `type_id`, `level`, `x`, `y`, `rotation`; mô hình `C:buildings[type_id].asset_key` | Đặt theo ô lưới; giàn giáo khi có job chạy | Bootstrap; biên nhận build/move | Thiếu asset: khối xám có tên (chỉ bản dev) |
| `island.scene.bubble` | `D:buffer_now(b)` (H02 §4.1), `C:resources[produces].icon` | Biểu tượng; "đầy" khi `buffer_now = buffer_cap` | Mỗi 5 giây (không cần mỗi giây) | Ẩn khi `< 50% cap` |
| `island.scene.dragon` | `DragonStore` trang hiện tại; vị trí từ `S:dragon_tasks.building_id` hoặc vùng nghỉ | Mô hình theo `species_id`, `form_id`, `age_stage` | Delta | Tối đa số rồng hiện theo `C:perf_budgets` |
| `island.scene.dragon_icon` | `D:badge(dragon)` (H04 §1) | Một biểu tượng ưu tiên: sức khỏe thấp > đói > kiệt sức > xong việc | Mỗi 30 giây; delta | Ẩn khi không có |
| `island.banner` | `SessionStore.connection`; `S:flags.maintenance_at` | Câu UX06 tương ứng | Sự kiện mạng | Ẩn |
| `island.link_reminder` | `S:account.linked`, `link_reminder_snooze_until` [ĐX], `hq_level` | Thẻ | Bootstrap | Ẩn khi đã liên kết hoặc đang hoãn |
| `journey.card` | `S:account.journey_step` [ĐX]; `C:tutorial_steps` / `C:story_quests` | "Bước {k}: {mô tả}", thưởng | Biên nhận bước | Ẩn khi xong hành trình |

**Gửi lệnh:** chạm bong bóng → `building.collect` với `building_id`; chạm công trình/rồng chỉ mở UI (không gọi mạng).

## 2. `welcome_back`

| Mã | Nguồn | Hiển thị | Cập nhật khi | Rỗng / lỗi |
|---|---|---|---|---|
| (điều kiện mở) | `S:now − account.last_seen_at > 4 giờ` [ĐX] | Mở một lần mỗi phiên | Bootstrap | Không mở nếu cả 3 dòng rỗng |
| `wb.line[1]` | `D:count(b : buffer_now(b) = buffer_cap)` | "{n} công trình đầy hàng" | Lúc mở | Ẩn dòng khi 0 |
| `wb.line[2]` | `JobStore.state = done` | "{n} việc đã xong" | Lúc mở | Ẩn khi 0 |
| `wb.line[3]` | `D:count(dragon : satiety < C:biology_rules.hunger_bands[0].min (= 25))` | "{n} rồng đói" | Lúc mở | Ẩn khi 0 |
| `wb.harvest_all` | → `UI_island_harvest_all` | — | — | Ẩn khi dòng 1 = 0 |

## 3. `todo`

Mỗi dòng là một **quy tắc** tính từ kho; danh sách sắp theo thứ tự bảng. Dòng nào bằng 0 thì không hiện.

| Mã | Điều kiện hiện | Câu (khóa) và tham số | Nút |
|---|---|---|---|
| `todo.row.harvest` | `n = count(buffer_now ≥ 1)` > 0 | `K:ui.todo.harvest {n}` | → `UI_island_harvest_all` |
| `todo.row.feed` | `n = count(đói)` > 0 | `K:ui.todo.feed {n}`; tổng thức ăn `D:Σ food cần` | → `UI_island_feed_all`; khóa khi `S:balances.food < 1` với lý do `K:ui.reason.no_food` |
| `todo.row.claim` | `JobStore.state = done` (incubate, evolve) hoặc quest nhận được | `K:ui.todo.claim.<kind>` | Mở màn tương ứng |
| `todo.row.builder` | Có thợ rảnh và `D:affordable(next step)` của ít nhất một công trình | `K:ui.todo.builder {building}` | → `island?focus=building:<id>` |
| `todo.row.hatch` | Ô ấp trống và `EggStore.state = stored` > 0 | `K:ui.todo.hatch {n}` | → `hatch` |
| `todo.row.pve` | Lượt thưởng lặp còn `> 0` (`C:pve_stages.repeat_reward_cap_account_per_day` − đã dùng [ĐX]) | `K:ui.todo.pve {n}` | → `pve` |
| `todo.row.mail` | Thư chưa nhận > 0 | `K:ui.todo.mail {n}` | → `mail` |
| `todo.empty` | Không dòng nào | `K:ui.todo.empty {time}`; `time = min(job.end_at, thời điểm đệm đầy)` | — |

## 4. `resource_ledger`

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `ledger.row[i]` | `S:balances[id].amount`; `C:resources[id].name_vi` | Số đầy đủ có dấu chấm nghìn (H08 §1.1) | — |
| `ledger.to_storage` | `S:buildings` có `type_id = BLD_008` | — | Ẩn khi chưa xây Kho |

## 5. `building` (K2)

Đầu panel: `bld.title` = `C:buildings[type_id].name_vi` + "Cấp {level}". Tab Chuyên môn hiện khi `C:specializations[building_id]` có mục và `S:` đã mở nghiên cứu tương ứng (`unlock_era`).

| Mã | Nguồn | Hiển thị | Cập nhật khi | Rỗng / lỗi |
|---|---|---|---|---|
| `bld.info.image` | `C:buildings.asset_key` | Ảnh 104 dp | — | — |
| `bld.info.effect` | `C:building_levels_release[<type>_<level>]` và `_<level+1>`: `rate_per_hour`, `capacity`, `protection_each_resource` | "Hiện tại → cấp kế" | Biên nhận nâng | Cấp tối đa: chỉ cột hiện tại + "Tối đa" |
| `bld.info.buffer` | `D:buffer_now`, `S:producer_state.buffer_cap`; giờ đầy `= now + (cap − buffer)/rate` | "180 / 240 · Đầy lúc 14:20" (giờ địa phương) | Mỗi giây khi panel mở | Ẩn với công trình không sản xuất |
| `bld.info.job` | `JobStore` `target_id = building.id` | `JobSlotVM`; rồng hỗ trợ từ `S:dragon_tasks` | Mỗi giây | Ẩn khi không có |
| `bld.info.collect` | `D:buffer_now ≥ 1` | "Thu hoạch {n}" | Mỗi giây | Ẩn khi rỗng |
| `bld.info.primary` | Trạng thái: có job → "Xem tiến độ"; có màn riêng (`C:buildings.feature` → màn) → "Đi tới"; còn lại "Nâng cấp" | Lý do khóa theo thứ tự: NC thấp (`min_hq`), không thợ, thiếu tài nguyên | Biên nhận; mỗi khi số dư đổi | — |
| `bld.up.compare` | Như `bld.info.effect` | Bảng 2 cột, ▲ khi tăng | — | — |
| `bld.up.steps` | `S:buildings.step`, `C:building_levels_release.steps` | 2 bậc | Biên nhận | — |
| `bld.up.cost` | `C:…cost_each_step`, `seconds_each_step`; `S:balances`; tốc độ thợ `C:builder_rules.combined_speeds` | `CostLineVM[]` (cần / có / sau); thời gian | Số dư đổi | Thiếu → đỏ + ✕ + C-16 |
| `bld.up.req` | `C:…min_hq` vs `S:account.hq_level` | ✓ / ✕ "Nhà chính {n}" | — | — |
| `bld.spec.a/b` | `C:specializations[building_id]`: `name_vi`, `effect`, `values`; đang chọn `S:buildings.specialization_id` | Thẻ; giá đổi = `switch_cost_fraction` × giá nâng cấp, thời gian `switch_seconds_by_era` | — | Lần chọn đầu: "Miễn phí" |
| `bld.spec.apply` | → `UI_building_specialize` | — | — | Ẩn khi không đổi |

Panel Kho (BLD_008, BLD_011): bảng ngưỡng bảo vệ = `D:protected(resource)` (H02 §4.4) cạnh `S:balances`.

## 6. `build_catalog` (K3)

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `catalog.tabs` | Nhóm theo `C:buildings.feature`/loại; trang trí từ `C:decorations`; đường `C:roads` | 5 tab | Tab không có mục: ẩn |
| `catalog.card` | `C:buildings`: `name_vi`, `asset_key`, giá cấp 1 `C:building_levels_release[<id>_1]`, `unlock_hq`, `max_instances`; đã xây = `count(S:buildings.type_id)` | "Đã xây {a}/{b}" | Khóa: "Nhà chính {unlock_hq}"; đủ số: "Đã đủ" |
| `catalog.builders` | `S:account.builders_owned` [ĐX], job đang chạy | "Thợ rảnh {free}/{total}" | — |

## 7. `placement`

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `place.info` | `C:buildings[id]`, giá cấp 1 | Tên, giá, thời gian | — |
| `place.ghost` | `C:buildings.footprint`; lưới `C:island_rules`, `S:account.island_size` [ĐX], ô bận từ `S:buildings`, `S:obstacles` [ĐX], `S:roads` [ĐX] | Hợp lệ/không, tính ở client | — |
| `place.reason` | Kết quả kiểm tra client | `K:ui.place.reason.<code>` | Máy chủ vẫn kiểm lại, lỗi trả về theo UX06 |
| `place.confirm` | → `UI_building_build` với `type_id`, `x`, `y`, `rotation` | — | Khóa khi không hợp lệ |

## 8. `leader_profile` (K4)

| Mã | Nguồn | Hiển thị | Rỗng / lỗi |
|---|---|---|---|
| `leader.portrait`, `leader.name` | `S:account.leader_model`, `leader_name` | — | — |
| `leader.xp` | `S:account.leader_level`, `leader_exp`; `C:leader_xp_levels` | "Cấp {n}", thanh | — |
| `leader.stats` | Tổng sở hữu `S:bootstrap.owned_count`; đàn hoạt động `active_count`; NC `hq_level`; Codex `D:owned/total` [ĐX]; ngày chơi [ĐX] | Lưới 2×2 | Thiếu dữ liệu: "—" |
| `leader.titles.grid` | `C:title_defs` × `S:titles_owned` [ĐX]; đang đeo `accounts.equipped_title_id` [ĐX] | Đã mở / bóng; điều kiện từ `C:achievements[source_id].description_vi` | — |
| `leader.history.row` | `S:ledger_entries` lọc lý do lớn (raid, refund, purchase), 30 ngày, trang 50 | Dòng: lý do, số, giờ | "Chưa có sự kiện lớn" |
