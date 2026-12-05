# C30 — Kiểm tra cấu trúc và mô phỏng sơ bộ

Trong quá trình tạo: kiểm tra 30 loài, ID duy nhất, skill có 5 cấp, tham chiếu innate skill và scroll, parent tiến hóa, đội địch tối đa 5, bảng HQ 25 cấp, 40 gear. Kiểm tra bổ sung trên snapshot nhánh:
- PASS: research prereq exists
- PASS: research DAG
- PASS: every PVE team resolves
- PASS: model asset IDs unique
- PASS: every dragon model exists
- PASS: HQ level rows 25

## Chiếu kinh tế sơ bộ
[balance_projection.json](../../GameData/balance_projection.json). Giả định 2 lần login/ngày cách 12h; mọi công trình sản xuất bằng cấp HQ, không rồng/tech/event; min(12h, buffer) × rate × 2 × số công trình. Đây là trần thu nhập theo cấu hình, không mô phỏng toàn bộ quá trình nâng, sinh học hay hành vi thực tế.

| HQ | Food/ngày | Gold/ngày | Thời gian HQ kế (ngày) |
|---:|---:|---:|---:|
| 1 | 2880 | 1920 | 0.003 |
| 5 | 6681 | 4454 | 0.042 |
| 10 | 37027 | 12342 | 1.000 |
| 18 | 144048 | 96000 | 14.000 |
| 25 | 458832 | 305904 | 0.000 |

Tổng thời gian cơ sở HQ 1→25: **180.917 ngày** từ bảng đang lưu. Đối chiếu mục tiêu DIR.05 khoảng 180 ngày: JSON HQ ghi min_elapsed_seconds bằng thời gian nền, không cho speedup/thợ giảm sàn theo DIR.05; kiểm thử engine thực tế trước release. Giá HQ lấy từ bảng hiển thị làm tròn, giá công trình dùng nice theo baseline.py; cần kiểm tra đồng nhất khi import.

## Gate còn mở (không đánh dấu pass)
- Full Monte Carlo genetics/skill pity, breeding acquisition, đủ giới tính/độ tuổi, tất cả EX khả thi; 3 thế hệ, gene ≥7, đủ vảy cổ; các founder không là tài sản live.
- Simulation kinh tế theo 2–4 phiên/ngày, chi phí công trình, food XP, queue/slot, HQ sàn 180 ngày, nguồn crystal và gem; kiểm tra không kẹt, reward farming, dư tài nguyên cuối game.
- Battle simulator đúng D13/DIR, thử từng 20 stage, win rate theo đội, duration 30–90s, DPS/heal/shield sidegrade, replay log <=64KB, CPU mục tiêu <500ms.
- Kiểm thử integration với Unity/Supabase, RLS, idempotency, 2 UID, offline clock, scheduler, ledger; playtest Android và legal/store. Không được xem merge GCD là green light release.
- Catalog chỉ baseline, cần review art/audio budget, tên/đặc tính từng loài, skill overlap, UI từng trạng thái và localizations. Chưa có model/animation/sound thực, không bật tính năng hoặc phát sinh phí.


## Rà soát cuối
- PASS: hq2 prereq no mine/store
- PASS: hq3 prereq no gold mine
- PASS: HQ floor
- PASS: all founder species source
- PASS: unique quest ids
- PASS: genome budgets
- PASS: unique assets
- PASS: unique skill ids

## Kiểm tra bổ sung
- PASS: EX2 parent EX
- PASS: EX2 6 families
- PASS: quest unique
- PASS: asset unique
- PASS: F2P gems milestone total >=1000
