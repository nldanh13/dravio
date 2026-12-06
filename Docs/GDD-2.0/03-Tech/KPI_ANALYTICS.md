# KPI và analytics

**Trạng thái:** đề xuất, cần duyệt. Gom các chỉ tiêu rải rác (D02-Detail, D21 cách đo M-30–M-38, D24.44, Research §1) vào một chỗ và bổ sung phần còn thiếu: giữ chân dài hạn, kinh tế, đặt tên event, A/B và gate.

## 1. Cây KPI
Mục tiêu cuối: **người chơi quay lại nhiều ngày và thấy công bằng.** Khi bắt đầu bán, thêm doanh thu.

| Tầng | KPI | Định nghĩa | Mục tiêu đề xuất | Căn cứ |
|---|---|---|---|---|
| Kỹ thuật | Crash, ANR | Play Console vitals, 28 ngày | ≤ 0,5% và ≤ 0,2% | M-30, M-31 |
| Kỹ thuật | Khởi động lạnh tới đảo tương tác | Trung vị | Theo D21 (M-13, M-14) | D21 |
| Tân thủ | Mở app → trứng nở | Trung vị | ≤ 90 giây | D02-Detail |
| Tân thủ | Hoàn thành phần bắt buộc | Người xong bước 10 / người bắt đầu | ≥ 90% | D02-Detail |
| Tân thủ | Hoàn thành Hành trình đầu tiên trong 24 giờ | Như M-34 | ≥ 60% | M-34 |
| Gắn bó | Độ dài phiên | Trung vị | 5–10 phút | M-36, DIR.03 |
| Gắn bó | Số phiên mỗi ngày | Trung vị trên DAU | 2–4 | DIR.03 |
| Giữ chân | D1 | Người quay lại ngày 1 / cài mới | ≥ 30% | D02-Detail |
| Giữ chân | D7 | Như trên, ngày 7 | ≥ 8% | Research §1 (top 25% là 7–8%) |
| Giữ chân | D30 | Như trên, ngày 30 | ≥ 3% | Research §1 (75% dự án D28 dưới 3%) |
| Kinh tế | Tỷ lệ tài nguyên vượt ngưỡng | % người chơi có phần vượt > 1× ngưỡng | Theo dõi, mục tiêu cuối game khoảng 1× | DIR.10 |
| Kinh tế | Nguồn/sink mỗi tài nguyên | Tổng vào / tổng ra theo ngày, theo cấp nhà chính | Gần 1 ở giữa game | D24.44 |
| Kinh tế | Thời gian chờ không có việc | Phút thợ rảnh trên phiên | Thợ bận 70–80% | DIR.09 |
| Tiến trình | Thời gian tới nhà chính N | Trung vị ngày theo cohort | Nhà chính 25 khoảng 180 ngày | DIR.05 |
| Nội dung | Tỷ lệ thắng PvE theo màn | Thắng / lượt | Màn thường 70–90% lần đầu với đội đề xuất | Đề xuất |
| Công bằng | Kim cương miễn phí / tổng kim cương tiêu | Theo receipt paid/free | Theo dõi; F2P phải mở được mọi thứ | D19.39, DIR.07 |
| Doanh thu (sau DIR.07) | Tỷ lệ trả tiền, ARPDAU, LTV | Chuẩn ngành | Chốt khi có mô hình | — |

## 2. Đặt tên event
Quy ước: `domain_object_action`, chữ thường, gạch dưới, tiếng Anh, thì quá khứ cho kết quả. Mọi event gameplay phát từ **máy chủ sau khi commit** (D20.22), không từ client; event hiệu năng và UI phát từ client theo D21 §9.

**Trường chung:** `event_id`, `event_name`, `ts_server`, `uid_hash` (ẩn danh), `session_id`, `app_version`, `config_version`, `region_profile`, `hq_level`, `device_tier`.

| Event | Nguồn | Trường riêng |
|---|---|---|
| `session_started`, `session_ended` | Client | `duration_s`, `foreground_s` |
| `tutorial_step_completed` | Máy chủ | `step_id`, `elapsed_s` |
| `job_started`, `job_finished`, `job_claimed` | Máy chủ | `job_type` (build, research, incubate, evolve), `target_id`, `duration_s`, `speedup_type` |
| `resource_changed` | Máy chủ | `resource`, `delta`, `reason`, `request_id`, `balance_after`, `overflow_after` |
| `dragon_hatched` | Máy chủ | `species_id`, `rarity`, `source` (tutorial, breed, quest, pve) |
| `breed_resolved` | Máy chủ | `parent_species[]`, `child_species`, `child_rarity`, `generation` |
| `evolve_previewed`, `evolve_resolved` | Máy chủ | `branch_id`, `success`, `pity_count` |
| `skill_upgraded` | Máy chủ | `skill_id`, `level`, `success`, `pity_count` |
| `pve_resolved` | Máy chủ | `stage_id`, `result`, `team_power`, `duration_battle_s`, `replay_speed`, `skipped` |
| `tower_resolved` | Máy chủ | `floor`, `result`, `rewarded` |
| `quest_claimed`, `achievement_claimed` | Máy chủ | `quest_id`, `reward_table_id` |
| `diamond_spent` | Máy chủ | `sink` (builder, speedup, shop_item), `amount`, `paid_part`, `free_part` |
| `notification_opened` | Client | `notification_type` |
| `link_account_completed` | Máy chủ | `provider` |

**Không gửi vào analytics:** gen ẩn, số điện thoại, token, email, nội dung chat, IP thô (GCD RESEARCH, D23.36).

## 3. Lưu trữ và dashboard
- Ghi event vào bảng riêng trong Supabase (hoặc xuất theo lô ra kho rẻ hơn khi vượt dung lượng). Giữ event thô 90 ngày, bảng tổng hợp lâu dài. Phải khớp chính sách quyền riêng tư và Data safety.
- **4 dashboard:** (1) Sức khỏe kỹ thuật theo phiên bản; (2) Phễu tân thủ theo từng bước và từng phút trong 10 phút đầu; (3) Giữ chân theo cohort ngày cài; (4) Kinh tế: nguồn/sink, phần vượt, thời gian chờ theo cấp nhà chính.
- Mỗi bản phát hành có ghi chú phiên bản để so cohort trước và sau.

## 4. Thử nghiệm A/B
- Chỉ A/B những thứ không ảnh hưởng công bằng giữa người chơi: lời thoại, thứ tự gợi ý, thời gian nhắc liên kết, bố cục UI. **Không** A/B giá, xác suất, sức mạnh hay phần thưởng PvP (D24.44 không cá nhân hóa giá).
- Chia nhóm theo `uid_hash` cố định, ghi nhóm vào event.
- Mỗi thử nghiệm ghi trước: giả thuyết, KPI chính, cỡ mẫu, thời gian chạy, điều kiện dừng.

## 5. KPI dùng cho gate phát hành
| Gate | Điều kiện đi tiếp |
|---|---|
| Alpha → beta | Crash ≤ 1%, hoàn thành phần bắt buộc ≥ 85%, D1 ≥ 25% trên ít nhất 200 người thử |
| Beta → soft launch | Crash ≤ 0,5%, M-34 ≥ 60%, D1 ≥ 30%, D7 ≥ 7% trên ít nhất 1.000 người |
| Soft launch → toàn cầu | D7 ≥ 8%, D30 ≥ 3%, kinh tế ổn định 4 tuần, và nếu đã bán: LTV dự báo > CPI |
