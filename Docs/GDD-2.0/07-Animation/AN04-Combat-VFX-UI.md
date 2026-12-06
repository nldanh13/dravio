# AN04 — Chiến đấu, VFX và giao diện

**Trạng thái:** đề xuất. Nguồn: DIR.01, D13.19/.26/.45/.47/.48, [D13 chi tiết §11–13](../01-Gameplay/D13-Combat-Detail.md), `combat_rules.json`, `basic_attacks.json`, `skills.json`, `statuses.json`, `boss_profiles.json`, `audio_vfx.json`, UX03 §20 `battle_replay`, UX05 §1.7.

## 1. Từ nhật ký trận sang animation
Máy chủ trả trọn nhật ký trước khi phát (≤ 64 KB, định dạng ở D13 chi tiết §11). Clip bắt đầu tại sự kiện mã 2 "Bắt đầu thi triển" và marker trúng đúng sự kiện mã 3 "Trúng" hoặc mã 4 "Hồi máu/khiên". Vì Unity biết trước mọi sự kiện, nó lên lịch được cả khi hai mốc lệch nhau (ví dụ sự kiện 2 bị gộp khi `log_compacted`): khi đó **lên lịch ngược từ mốc trúng**.

| Mã sự kiện (D13 chi tiết §11) | Animation |
|---|---|
| 1 Di chuyển | `root` nội suy, `walk` |
| 2 Bắt đầu thi triển (`skill_id` 0 = đòn thường) | Bắt đầu `attack` hoặc `skill`, xoay mặt về mục tiêu |
| 3 Trúng | Marker `ev_contact`/`ev_release` của nguồn; `hit` additive, số sát thương, cue `hit` ở đích; cờ chí mạng/trượt/khiên đổi VFX và chữ |
| 4 Hồi máu / khiên | VFX `heal`/`shield` ở `sk_chest` của đích |
| 5 Trạng thái | Bật/tắt VFX và biểu tượng §2 |
| 6 Phản ứng nguyên tố | VFX phản ứng 0,5 s tại đích, chữ tên phản ứng |
| 7 Gục | `defeat` |
| 8 Kết thúc | `victory` cho bên thắng còn đứng, rồi mở `pve_result` |

| Đại lượng | Công thức |
|---|---|
| Thời gian trận của tick `k` | `t = k / 10` giây |
| Thời gian thực khi phát ở tốc độ `s` (1, 2, 4) | `t_real = t / s` |
| Bắt đầu clip `attack` cho sát thương ở tick `k` | `k/10 − 0,5` (marker `ev_contact`) |
| Bắt đầu clip `skill` cho hiệu ứng ở tick `k` | `k/10 − 0,6` (marker `ev_release`) |
| Tốc độ phát clip | `s` (clip 1,0 s chạy 0,25 s ở 4×) |

Quy tắc:
1. **Nhật ký là sự thật.** Animation không bao giờ làm chậm, dời hay bỏ sự kiện. Số sát thương và thanh HP đổi đúng tick, kể cả khi clip chưa kịp tới mốc.
2. Nếu clip mới phải bắt đầu khi clip cũ chưa xong, cắt clip cũ với crossfade 0,05 s (đòn thường bị kỹ năng chen, bị ngắt `Tê`).
3. Đòn ở tick 0–4 (không đủ 0,5 s chuẩn bị): bắt đầu clip giữa chừng sao cho `ev_contact` vẫn trùng.
4. Mọi marker là bội số 0,1 s nên luôn rơi đúng tick; `validate-animation.mjs` kiểm tra marker = windup + commit của dữ liệu chiến đấu.
5. Thời lượng hiển thị tối thiểu sau khi chia tốc độ: `hit` 0,1 s, số sát thương 0,4 s; nếu ngắn hơn thì giữ thời lượng tối thiểu và gộp số liên tiếp trên cùng mục tiêu.

### 1.1 Ví dụ một đòn thường (Lâm long, ATK_001)
| Tick | Server | Unity ở 1× |
|---:|---|---|
| 10 | (bắt đầu windup) | Bắt đầu `attack` lúc 1,0 s |
| 14 | windup xong, commit | Đầu chồm tới |
| 15 | Sát thương áp dụng | `ev_contact`: VFX trúng, cue `hit`, `hit` additive trên mục tiêu, số bay từ `sk_hit` |
| 15–29 | recovery 1,5 s | Clip hồi 0,5 s rồi crossfade 0,2 s về `idle` |
| 30 | Đòn tiếp (interval 2 s) | Lặp lại |

### 1.2 Bỏ qua và tua
- **Bỏ qua:** mở ngay màn kết quả (D13 chi tiết §13); không phát `victory` hay sự kiện giữa trận. Nền 3D phía sau đặt rồng ở trạng thái cuối (rồng gục ở khung cuối `defeat`) rồi tắt camera theo D21.
- **Đổi tốc độ giữa trận:** đổi `s` cho mọi clip đang chạy và lịch sắp tới; không khởi động lại clip.
- **Di chuyển:** nhật ký cho vị trí ô theo tick; `root` nội suy tuyến tính giữa các mốc, `walk` phát với tốc độ = vận tốc ô / bước chuẩn × `s`.

## 2. Trạng thái hiệu ứng (`statuses.json`)
Nguyên tắc: **không đổi tốc độ clip theo chỉ số** (dễ gây hiểu lầm và lệch tick). Hiệu ứng thể hiện bằng VFX + biểu tượng ở `sk_head_top` + màu, đúng D21.29 (hình + màu + chữ).

| ID | Hiệu ứng | Animation | VFX/biểu tượng |
|---|---|---|---|
| STS_001 Bỏng | Sát thương theo giây | `hit` additive nhẹ mỗi lần trừ máu | Lửa nhỏ lặp ở `sk_chest` |
| STS_002 Trói | Không di chuyển | Khóa `walk`, chỉ `idle`/`attack` | Dây leo ở `sk_ground` |
| STS_003 Nặng nề | −20% di chuyển | `walk` chậm theo vận tốc thật (tự động từ §1.2) | Vệt bùn ở chân |
| STS_004 Tê | Ngắt kỹ năng đang tụ | Cắt `skill`, `hit` mạnh 0,3 s | Tia điện ngắn, biểu tượng tia sét |
| STS_005 Ướt | −10% di chuyển | Như Nặng nề | Giọt nước rơi |
| STS_006 Lạnh | −25% tốc độ đánh | Không kéo giãn clip; khoảng nghỉ giữa đòn dài hơn tự nhiên vì tick server | Băng phủ màu xanh nhạt |
| STS_007 Đẩy lùi | Lùi 1 ô | `root` trượt 0,2 s (ease-out) + `hit` | Bụi ở `sk_ground` |
| STS_008 Chói | +15 điểm trượt | Không đổi | Vầng sáng trên đầu; chữ "Trượt" khi trượt |
| STS_009 Suy yếu | −10% tấn công | Không đổi | Mũi tên xuống, màu tối |

Khống chế cứng tối đa 3 giây trong 10 giây (`hard_cc_max_seconds_in_10s`): khi kháng, hiện chữ "Kháng" ở `sk_head_top`, không phát animation khống chế.

## 3. Telegraph boss
| Thành phần | Quy định |
|---|---|
| Animation | Boss phát `telegraph` lặp suốt `telegraph_seconds` (1,5–2,0 s), bắt đầu đúng tick pha |
| Decal | Vòng/vùng trên đất màu cảnh báo, viền đậm, lấp đầy dần theo thời gian còn lại |
| Chữ | `warning_vi` của pha (ví dụ "Vua Bọ đang dựng giáp.") trên thanh HP boss |
| Âm | Cue cảnh báo riêng (D22) |
| Giảm chuyển động / tắt animation | Bỏ lặp `telegraph`, giữ decal + chữ + âm: **không mất telegraph** (D21) |

## 4. VFX
### 4.1 Mẫu VFX theo hình dạng kỹ năng
Không làm VFX riêng cho 60 kỹ năng. Mỗi kỹ năng = **mẫu hình dạng × màu nguyên tố** (ART_BIBLE §3), tham số hóa bằng `range_tiles`, `area_radius_tiles`, `cone_angle_deg` của `skills.json`.

| Mẫu | Target trong `skills.json` | Hình ảnh | Thời lượng |
|---|---|---|---:|
| `fx_cone` | `enemy_cone`, `cone_3_tiles` | Luồng phóng từ `sk_mouth` | 0,4 s |
| `fx_projectile` | Mục tiêu đơn ở xa (`furthest_enemy_in_range`, `lowest_hp_enemy`…) | Viên bay từ `sk_mouth`, chạm đúng tick hiệu ứng | bay ≤ 0,3 s |
| `fx_circle_self` | `enemy_circle_self`, `allies_circle_self`, `radius_2_tiles` | Vòng lan từ `sk_ground` | 0,5 s |
| `fx_circle_target` | `enemy_circle_target` | Vòng nổ tại mục tiêu | 0,5 s |
| `fx_ally_beam` | `lowest_hp_ally`, `highest_atk_ally`, `frontline_ally_pair`… | Dải sáng tới đồng minh | 0,4 s |
| `fx_self_aura` | `self` (buff, khiên) | Hào quang ở `sk_chest` | 0,6 s + lặp nhẹ khi còn hiệu lực |
| `fx_passive_proc` | Kỹ năng bị động/trigger | Lóe biểu tượng nhỏ ở `sk_head_top` | 0,3 s |

Viên đạn được bắn sớm sao cho chạm đúng tick hiệu ứng (bắt đầu = tick − thời gian bay), giống cách lên lịch clip.

### 4.2 Bộ cue hệ thống (`audio_vfx.json`)
| Nhóm | Cue | Thời lượng | Đồng thời tối đa | Gắn với |
|---|---|---:|---:|---|
| Sinh sản | `hatch` | 2 s | 2 | Clip `hatch` |
| Chăm sóc | `feed`, `collect` | 1 s | 2 | `eat`; biểu tượng bay về HUD |
| Xây dựng | `build_start`, `build_finish` | 1 s | 2 | Giàn giáo, tween công trình |
| Lai tạo | `breed_start`, `breed_finish` | 1 s | 2 | Hai rồng `happy` |
| Tiến hóa | `evolution_start/success/fail` | 1 s | 2 | AN03 §3.2 |
| Trận | `attack`, `hit`, `heal`, `shield`, `defeat`, `victory` | 1 s | 2 (hit: 6) | Marker clip |
| Môi trường | `waves`, `island_day`, `island_night` | 1 s | 2 | Shader nước, ánh sáng |

### 4.3 Giới hạn VFX (máy thấp)
- Tối đa 300 hạt trên màn, 20 hệ hạt hoạt động; vượt thì bỏ hiệu ứng ưu tiên thấp (trang trí trước, phản hồi gameplay sau cùng).
- Hạt dùng một atlas VFX chung, shader unlit additive/alpha; không ánh sáng động từ VFX ở máy thấp.
- Nhiệt > 0,85: tắt VFX phụ (bụi bước chân, lá rơi, lớp procedural) theo D21-Detail §7.2.

## 5. Camera trong trận
| Việc | Quy định |
|---|---|
| Góc | Cố định nhìn nghiêng landscape, đủ 5 vs 5 trong khung (UX03 §20) |
| Rung màn | Chỉ khi chí mạng và boss vào pha; biên độ ≤ 0,1 m, 0,15 s; tắt ở giảm chuyển động |
| Zoom | Không zoom tự động giữa trận (tránh say) |

## 6. Giao với giao diện (theo UX05, không định nghĩa lại)
Thời gian và easing UI lấy từ token UX05 §1.7 (`motion.press`, `motion.panel`, `motion.screen`, `motion.number`, `motion.camera_focus`, `motion.toast`). Tài liệu này chỉ chốt các chỗ thế giới 3D và UI gặp nhau:

| Tình huống | 3D | UI | Tổng |
|---|---|---|---|
| Chạm rồng | Rồng quay đầu nhìn (lớp nhìn) trong 1 khung | Panel rồng `motion.panel` | ≤ 250 ms |
| Cho ăn (UX06 ≤ 800 ms) | `eat` 0,8 s bắt đầu ngay khi bấm (lạc quan), không chờ receipt | Thanh no tăng `motion.number` khi có receipt | Nếu bị từ chối: dừng `eat`, rồng lắc đầu (`hit` nhẹ), toast lỗi |
| Thu hoạch (≤ 600 ms) | Tween nảy công trình 150 ms | Biểu tượng bay về HUD + `motion.number` | ≤ 600 ms |
| Bắt đầu xây (≤ 500 ms) | Giàn giáo hiện 300 ms, thợ/rồng `walk` tới | Ô thợ bắt đầu đếm | ≤ 500 ms |
| Bay tới đối tượng | `motion.camera_focus` 400 ms | Mở panel sau khi camera dừng | ≤ 600 ms |
| Mở màn toàn phần (hồ sơ rồng) | Tắt camera đảo; dựng rồng một mình bằng render texture, `idle` + xoay bằng kéo, 30 FPS | `motion.screen` | Theo D21-Detail §7.2 |
| Thẻ rồng trong phát lại | Chân dung tĩnh, không render 3D | Thanh HP chạy `motion.number` theo tốc độ `s` | |

**Giảm chuyển động (UX05):** giữ animation của rồng (là nội dung), nhưng tắt rung màn, chớp trắng tiến hóa (thay bằng mờ dần 100 ms), hạt trang trí, lớp procedural; telegraph giữ theo §3.
