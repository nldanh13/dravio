# GBD 1.0 — cân bằng và cổng kiểm chứng

Không dùng số lượng JSON làm chỉ số hoàn thiện. Dữ liệu có ba tầng: luật GDD đã chốt, baseline đề xuất, bằng chứng đo. Các bảng XP được materialize từ công thức GDD: [dragon XP](../../GameData/GCD-1.0/dragon_xp_levels.json), [leader XP](../../GameData/GCD-1.0/leader_xp_levels.json).

| Gate | Bằng chứng cần có | Trạng thái |
|---|---|---|
| ID, tham chiếu, dạng dữ liệu | kiểm tra static được ghi kết quả | Một phần PASS |
| Di truyền | seed, nhiều thế hệ, compatibility, cận huyết, mutation, phân phối | 30k mẫu đơn giản PASS; còn lại chưa chạy |
| Kinh tế | mô phỏng 365 ngày, đầy đủ source/sink, không deadlock, 2–4 phiên/ngày | HQ scheduler đã chạy, full economy chưa |
| Chiến đấu | 10Hz, seed, đủ hitbox/status/AI, 20 màn, win rate/duration, log CPU | Chưa chạy |
| Tương tác | 33 ca GSD trên Unity/server, retry, RLS 2 UID | Chưa chạy |
| Hành vi người chơi | alpha/beta thực, retention, feedback, accessibility | Chưa đo |

Không chỉnh hệ số chỉ để ép số liệu đạt mục tiêu. Báo cả thử nghiệm fail và assumption. Không đưa JSON production khi chưa đủ cổng.

## Consistency 1.3

21 kiểm tra tĩnh và scheduler đã qua; 13 kiểm tra độc lập đọc lại catalog từ branch cũng PASS; [validate-consistency.mjs](../../GameData/GCD-1.0/validate-consistency.mjs) tái chạy độc lập. Đã có hai bảng riêng. So sánh [PROFILE-COMPARISON-1.3](PROFILE-COMPARISON-1.3.md): release_candidate 185,75–189,5 ngày, experiment_round2 248,5–254 ngày trong scheduler đơn giản, không phải release forecast. Chưa chạy full economy, combat hoặc integration. [Audit](../GCD-1.0/CONSISTENCY-1.3.md).

## GBD 1.5

[DEPTH-1.5](../GCD-1.0/DEPTH-1.5.md): 6 kịch bản ngân sách 365 ngày; 180 kịch bản prototype 10Hz; 30k kiểm tra số học. Còn nhiều boss khó và dư tài nguyên; không khóa balance. [Budget](../../GameData/GCD-1.0/simulate-budget-365.mjs) · [Combat prototype](../../GameData/GCD-1.0/simulate-combat-10hz-prototype.mjs) · [World arithmetic](../../GameData/GCD-1.0/validate-world-arithmetic.mjs).

## GBD 1.6

[12 kịch bản ngân sách có/không có chi tùy chọn](../GCD-1.0/SEASONS-ECONOMY-1.6.md). Không coi nhu cầu mỹ phẩm là chắc chắn; không khóa balance.

## Hồi quy trên pull request

Chạy `node GameData/check-balance-regression.mjs` từ gốc repo. CI đối chiếu số trận thắng của từng màn qua ba đội hình × ba seed và số vàng cuối kỳ trong sáu kịch bản 365 ngày. Mốc tham chiếu lấy từ main tại dbf07df. Giảm số trận thắng hoặc tăng tồn vàng so với từng mốc sẽ làm job thất bại. PVE_004 và PVE_020 đang có 0/9 trận thắng, được ghi cảnh báo riêng; mức tồn vàng lớn được in theo từng kịch bản. Đây là điểm yếu đã biết của mô hình. Khi thay đổi cân bằng có chủ ý, review cả kết quả trước/sau và nguyên nhân trước khi sửa mốc. Cổng phát hành vẫn cần mô hình đầy đủ và playtest.

Sau sửa sai số ở biên tầm đánh, cùng 180 trận trên seed 11/29/73 giảm từ 17 timeout xuống 0. Cập nhật ngưỡng số trận thắng theo kết quả mới. PVE_004 và PVE_020 đều còn 9 trận thua do đội bị hạ; dùng kết quả này để phân tích đội hình trước khi đổi chỉ số boss.
