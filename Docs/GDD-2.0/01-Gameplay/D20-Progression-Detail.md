# D20 chi tiết — Nhiệm vụ, thành tựu, codex, sự kiện

**Trạng thái:** đặc tả triển khai, đề xuất. Cụ thể hóa D20 và dữ liệu `quests.json` (100 nhiệm vụ), `achievements.json` (50 thành tựu), `reward_tables.json` (18 bảng), `tutorial_steps.json`. JSON và D20 thắng khi khác; **[Đề xuất]** là phần mới.

## 1. Luồng chung
```
mutation đã commit ──► progress_event (cùng transaction)
                         │
                         ▼
             cập nhật quest_state / achievement_state / codex
                         │ đạt ngưỡng
                         ▼
             trạng thái "hoàn thành, chờ nhận" ──► người chơi bấm nhận (hoặc nhận tất cả)
                         │
                         ▼
        reward_claims(uid, claim_key) unique ──► cấp thưởng + ledger, cùng transaction
```
- Tiến độ chỉ đến từ sự kiện máy chủ đã commit (D20.22); retry không cộng hai lần vì sự kiện gắn `request_id`.
- Thưởng nhận đúng một lần nhờ khóa `claim_key` duy nhất ([D23 chi tiết](../03-Tech/D23-Server-Detail.md) §2.5).
- Mở khóa chức năng (thợ, công trình, tính năng) cấp tự động khi đạt mốc, không cần bấm nhận (D20.21).

## 2. Danh mục trigger
Mỗi trigger là một loại sự kiện máy chủ phát ra. Dữ liệu hiện dùng 17 trigger:

| Trigger | Phát khi | Giá trị cộng | Dùng ở |
|---|---|---|---|
| `hq_level` | Nâng nhà chính xong | Đặt bằng cấp mới (không cộng dồn) | Nhiệm vụ, mốc kim cương |
| `collect_gold`, `collect_food`, `collect_wood`, `collect_stone` | Thu hoạch | Số lượng nhận | Nhiệm vụ, ngày |
| `collect_any` | Thu hoạch bất kỳ | 1 mỗi lần thu | Ngày, tuần |
| `feed_food` | Cho rồng ăn | Lượng thức ăn | Nhiệm vụ, ngày, tuần |
| `build_steps` | Xong một bậc xây/nâng | 1 | Nhiệm vụ, thành tựu |
| `build_steps_or_pve_win` | Xong bậc xây hoặc thắng PvE | 1 | Ngày, tuần |
| `hatch_eggs` | Nở trứng | 1 | Nhiệm vụ |
| `breed_eggs` | Lai ra trứng | 1 | Nhiệm vụ, thành tựu |
| `evolve_success` | Tiến hóa thành công | 1 | Thành tựu |
| `pve_first_wins` | Thắng một màn lần đầu | 1 | Nhiệm vụ, thành tựu, huy hiệu đảo |
| `rewarded_pve_wins` | Thắng PvE còn trong trần thưởng | 1 | Sách tuần |
| `rewarded_pve_wins_with_family` | Như trên, đội có rồng thuộc họ chỉ định, màn ≥ 15 | 1 | Di vật họ |
| `owned_species_discovered` | Lần đầu sở hữu một loài | Đặt bằng số loài đã khám phá | Thành tựu |
| `visit_dragon_profile` | Mở hồ sơ rồng | 1 | Ngày |
| `daily_complete` | Nhận đủ 3/5 nhiệm vụ ngày | 1 | Tuần |

**Quy tắc thêm trigger:** đặt tên `động_từ_đối_tượng`, ghi vào bảng này và vào `validate-catalog.mjs` để kiểm tra mọi `trigger` trong JSON đều có trong danh mục **[Đề xuất]**.

## 3. Nhiệm vụ chính
- 100 nhiệm vụ `QST_001`–`QST_100`, nhận một lần (`claim_once`). Nhóm theo thời đại (D20.13) và theo cấp nhà chính.
- Chuỗi hiển thị: tối đa 3 nhiệm vụ chính đang mở cùng lúc, theo thứ tự ID **[Đề xuất]**. Làm trước vẫn được ghi nhận (D20.11): khi nhiệm vụ mở ra mà điều kiện đã đạt thì hoàn thành ngay.
- Không yêu cầu trả tiền, giờ đăng nhập cố định, hay rồng hiếm ngẫu nhiên (D20.14).
- Vùng tắt tính năng: nhiệm vụ cần tính năng đó đổi sang mục tiêu PvE cùng giá trị thưởng (D20.43).

## 4. Nhiệm vụ ngày và tuần
| Bảng | Đặt lại | Nội dung | Quy tắc |
|---|---|---|---|
| `DAILY` | 00:00 UTC (07:00 giờ Việt Nam) | 5 nhiệm vụ, nhận 3 là đủ | Phần hoàn thành chưa nhận chuyển vào hộp thư, hạn 7 ngày **[Đề xuất]** (D20.19) |
| `WEEKLY` | Thứ Hai 00:00 UTC | 5 mốc | Làm vào bất kỳ ngày nào trong tuần (D20.17) |
| `WEEKLY_MATERIALS`, `WEEKLY_ENHANCE` | Thứ Hai | Đủ 3 ngày hoàn thành | Một lần mỗi tuần |
| `WEEKLY_PVE_BOOKS` | Thứ Hai | 3 trận PvE có thưởng | Một lần mỗi tuần |
| `FAMILY_RELIC_1..6` | Thứ Hai | 3 trận màn ≥ 15 với rồng họ chỉ định | Một lần mỗi họ mỗi tuần |
| `PVE_DAILY_SCALE` | Hằng ngày | Thắng lặp màn ≥ 15 | Theo trần ngày |

- `claim_key` mẫu: `daily:2026-12-06:DLY_02`, `weekly:2026-W49:W3`, `relic:2026-W49:FAM_003`.
- Đặt lại theo UTC máy chủ, không theo giờ máy (D20.18). UI hiện "Làm mới sau 3 giờ 12 phút" theo giờ địa phương.
- Không có chuỗi đăng nhập mất thưởng khi bỏ ngày (D20.20).

## 5. Thành tựu và danh hiệu
- 50 thành tựu `ACH_001`–`ACH_050`, mỗi mốc nhận một lần, có danh hiệu kèm theo, `combat_buff: 0`.
- Danh hiệu mở tự động, sở hữu vĩnh viễn, chọn một để hiển thị (D20.25).
- EXP thủ lĩnh chỉ từ nhiệm vụ và thành tựu (D01.23), dư khi đạt trần không lưu (D20.06).

## 6. Codex
| Trạng thái | Nghĩa | Hiển thị |
|---|---|---|
| Chưa biết | Chưa từng gặp | Bóng đen, "???" |
| Đã thấy | Gặp trong PvE, thấy ở người khác, hoặc trong dự báo lai | Tên, hình, chưa có chỉ số |
| Từng sở hữu | Đã có ít nhất một lần, kể cả đã thả (D20.24) | Đầy đủ, đánh dấu "đã thả" nếu không còn |
| Đang có | Hiện sở hữu | Đầy đủ, số lượng |

- Áp dụng cho 30 loài và 210 hình thái tiến hóa. Lần đầu khám phá một hình thái nhận thưởng `EVOLUTION_CODEX` theo bậc E1/E2/E3/EX; lần đầu thành công mỗi bậc nhận `EVOLUTION_MILESTONES`.
- Thả rồng không mất codex hay phả hệ.

## 7. Mốc kim cương miễn phí
`HQ_MILESTONES`: kim cương khi đạt nhà chính 3, 5 và các mốc tiếp theo trong bảng. Đây là nguồn kim cương F2P có trần (D20.38); tổng phải nằm trong mô hình kim cương của [nguyên tắc kiếm tiền](../04-Business-LiveOps/MONETIZATION_PRINCIPLES.md).

## 8. Sự kiện theo thời hạn
Cấu hình sự kiện **[Đề xuất]**, lưu trong `config_versions`:
```json
{
  "event_id": "EVT_2027_01_BUILD_FEST",
  "type": "time_reduction",
  "start_utc": "2027-01-02T00:00:00Z",
  "end_utc": "2027-01-04T00:00:00Z",
  "region_profiles": ["global", "vn"],
  "effect": { "target": "research_start", "percent": -20 },
  "tasks": [],
  "rewards": [],
  "feature": "P1"
}
```
- Loại: `time_reduction` (D20.35), `task_track` (danh sách nhiệm vụ và mốc điểm), `incubation_boost`, `codex_hunt`.
- Hiệu ứng áp khi **bắt đầu** job (D12.38), không đổi job đang chạy.
- Hết hạn: tự nhận hộ phần đã hoàn thành vào hộp thư, không mất tài sản (D20.36).
- Lịch và quy trình: [LiveOps](../04-Business-LiveOps/LIVEOPS.md).

## 9. Hộp thư
- Chứa: thưởng chưa nhận khi hết hạn, bù lỗi, quà sự kiện, thông báo bảo trì.
- Mỗi thư có `expires_at`, `claim_key`, nội dung theo khóa bản địa hóa. Hạn và xử lý khi hết hạn theo [D11-Detail §6.1](D11-Economy-Detail.md): thư tài nguyên 14 ngày rồi tự nhập kho, thư vật phẩm hoặc chữ 30 ngày.
- Tối đa 100 thư; thư cũ nhất đã nhận bị xóa trước. Kho không có trần nên tài nguyên luôn nhập thẳng kho, không chuyển vào hộp thư.

## 10. UI
- Nút "Việc cần làm" (D21) hiện số nhiệm vụ có thể nhận.
- Màn Nhiệm vụ: 3 tab Chính, Ngày, Tuần; nút "Nhận tất cả".
- Màn Tiến trình (D20.41): mốc nhà chính kế tiếp và điều kiện khách quan, không dự báo kinh tế.
- Thông báo đẩy không gây áp lực mất tài sản (D20.45).

## 11. Kiểm thử
1. Làm trước rồi mới mở nhiệm vụ → hoàn thành ngay.
2. Retry `quest.claim` cùng `request_id` → một lần thưởng.
3. Đổi giờ máy qua nửa đêm → không có nhiệm vụ ngày mới trước 00:00 UTC.
4. Hết ngày với nhiệm vụ đã hoàn thành chưa nhận → có trong hộp thư.
5. Thả rồng → codex vẫn "từng sở hữu".
6. EXP thủ lĩnh ở trần → không lưu dư, phần thưởng khác vẫn nhận.
7. Vùng tắt giao thương → nhiệm vụ liên quan đổi sang PvE.
8. Mọi `trigger` trong JSON có trong danh mục §2.

## DAILY_REWARD_SCALE_V1 (ứng viên)
25 HQ reward rows in system_review_v2, fixed reference gold, 0.5%/task +1% milestone (min20/100), round up5; 3/5 +1 book and daily entitlement preserved. Snapshot assignment HQ/catalog; no repricing or duplicate inbox. Current baseline remains. [SYSTEM_REVIEW_V2](../00-Product/SYSTEM-REVIEW-V2.md).
