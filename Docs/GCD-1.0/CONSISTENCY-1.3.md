# Consistency Audit — GCD 1.3 (2026-12-06)

Người dùng đồng ý giải quyết theo đề xuất. Bản này chốt cách diễn giải baseline và loại bỏ đường dữ liệu mơ hồ, không xác nhận balance hay bật production. Nguồn trước sửa: `81a43a0b4d2c23b370e73fe737c8f5fc0a97ebca`.

| ID | Vấn đề | Quyết định/đường kiểm tra | Trạng thái |
|---|---|---|---|
| CA01 | Sữa rồng vs một thức ăn | ITM_087 đổi tên Xúc tác tăng trưởng, không no/EXP; 30 phút tối đa mỗi lần, 25% xúc tác/50% tổng, không hiệu lực không tiêu | Sửa baseline |
| CA02 | HQ vs diện tích đảo | max_unlock_grid chỉ là trần mở khóa; EXP_001 khởi tạo hoàn tất, các lần sau trả giá, chạy job, claim | Sửa baseline |
| CA03 | Huyết thống E3 | LINEAGE_E3: tổ tiên E2 trong 2 thế hệ tại lúc tạo trứng hoặc GEN_ANCIENT | Sửa baseline |
| CA04 | E2 khóa nguyên tố | Giữ nguyên primary và secondary thực tế của rồng, bỏ lock theo loài | Sửa baseline |
| CA05 | Gate đường gear | Gate cao nhất của nguồn/đầu ra, server kiểm tra từng đầu ra | Sửa baseline |
| CA06 | DIR09–12 | release_candidate false, experiment_round2 true; bảng release riêng một bậc/giá D24, cả hai không được deploy | Sửa cấu hình và bảng baseline; chưa cân bằng |
| CA07 | 49/50 nút research | Tách gỗ/đá, giữ ID cũ cho gỗ; thêm hai nút D04 hàng chờ; tổng 52, 12/10/12/9/9 | Sửa baseline |
| CA08 | Hàng chờ | 2 cơ bản + 3 node II/IV/V, max5, P2 tắt thì 2 | Sửa baseline |
| CA09 | Thưởng tuần trùng | Bỏ reward tổng, chỉ 5 milestone, 5 sách một lần/tuần; key theo UID/tuần/mốc | Sửa baseline |
| CA10 | 60 E3 không có rule ID | Tất cả tham chiếu LINEAGE_E3 | Sửa baseline |
| CA11 | 10 đường P1 sang P2 | Chuyển gate, không mở nâng rarity ở P1 khi đầu ra P2 | Sửa baseline |
| CA12 | Ô kỹ năng | 1/10/25/40 → 2/3/4/5; học tối đa 8; một bộ | Sửa baseline |
| CA13 | Mastery | cap min(10,6+số lần tiến hóa thành công); thắng/thua 10/4 cho nguyên tố tham gia; memory max(cũ,floor(EXP/2)) | Sửa baseline |
| CA14 | UI gear thiếu | 10 action, 7 mã lỗi mới, 13 ca hồi quy tổng thêm | Đặc tả, chưa chạy |
| CA15 | Mythic/Primordial | Legendary → E3 → EX Mythic → tinh luyện EX Primordial (cùng form, HQ25 Lv50, LINEAGE_PRIMORDIAL, 5 lượt thành công tính từ E0); không tăng rarity lặp | Đường logic hợp lệ; chưa chứng minh thời gian/chi phí thực |

## Quy tắc chống exploit và điểm cần đo
- EX tinh luyện không phải hình thái thứ 211; một lần thành công, không thêm bonus hình thái, rarity giữ khi hoàn nguyên, không tái nhận tăng rarity. GEN_ANCIENT là gen phi nguyên tố: xác suất đột biến 0,5% nếu bố/mẹ từng đạt E2; kế thừa 50% theo bố/mẹ mang gen. Đây là đề xuất mới cần playtest; không truyền hình thái.
- Sách F2P: 7 ngày + 5 mốc tuần + 3 từ entitlement thắng PvE có thưởng 3 lần/tuần = 15 nếu hoàn thành; thưởng PvE mới độc lập với milestone tuần, không được claim hai lần.
- Hai nút hàng chờ mới và giá, điều kiện EX refinement, gen cổ, việc đóng gate nâng rarity P1 là lựa chọn cụ thể của trợ lý dựa trên luật; chưa đo với người chơi.
- 21 kiểm tra tĩnh và scheduler PASS lúc tạo dữ liệu, 33 acceptance cases chỉ đặc tả. Chạy lại script và integration trước release. Kết quả không xác nhận RLS/idempotency thực tế.
- Vẫn còn: phê duyệt bảng release HQ/build sau playtest, mô phỏng economy đa hoạt động, combat 10Hz, nhiều thế hệ có phả hệ/đột biến, đo người chơi. Không coi các vấn đề cân bằng là đã giải quyết. Không triển khai Unity/Supabase.

[JSON checks](../../GameData/GCD-1.0/consistency_checks.json) · [Release profiles](../../GameData/GCD-1.0/release_profiles.json) · [Regression cases](../../GameData/GCD-1.0/acceptance_cases.json).

Đã tạo bảng riêng và chạy 6 kịch bản: [PROFILE-COMPARISON-1.3](../GBD-1.0/PROFILE-COMPARISON-1.3.md). Không dùng kết quả giới hạn để khóa cân bằng.

Kiểm tra lại 13 điều kiện cốt lõi trên các file đã đọc lại từ branch: PASS. [Script](../../GameData/GCD-1.0/validate-consistency.mjs) · [Kết quả](../../GameData/GCD-1.0/consistency_regression_result.json). Kiểm thử 33 ca runtime vẫn chưa chạy.
