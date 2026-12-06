# GCD 1.1 — kiểm tra độ đầy đủ và sửa mâu thuẫn

Nguồn main `a3f75ddc3a06df094d1e345263a10f375bae8757`. Đây là bổ sung baseline, không đổi luật đã chốt, không tuyên bố hoàn thành thiết kế.

## Sửa trực tiếp

- Tuổi theo cỡ nhỏ 1,5h + 9h; vừa 2h + 12h; lớn 3h + 18h. Đồng bộ 30 loài, sao năng lực với gen, ngân sách Common ≤40.
- Catalog sinh học, di truyền, mở rộng đảo, 5 chướng ngại, 5 đường, bố cục, thợ xây, tốc độ, ngưỡng miễn phí. Bổ sung 6 chuyên môn cho kho, tổ, học viện (tổng 16).
- 5 nhiệm vụ ngày chọn 3; 5 mốc tuần; vật phẩm Sữa rồng có nguồn; mốc kim cương F2P đề xuất.
- Điều kiện tham chiến PvE theo tuổi, mục tiêu thắng, tọa độ, timeout; 60 kỹ năng có tham số vùng, tầm, pha thi triển, mục tiêu. 25 địch có cấu hình đánh thường, 6 đòn thường theo họ.

## Kiểm tra

- PASS: founder potential budget <=40
- PASS: founder work stars match genes
- PASS: growth by size
- PASS: 16 specialization records
- PASS: daily 5 choose 3
- PASS: weekly 5 milestones
- PASS: 30k seeded inheritance potential tests
- PASS: rarity approximate distribution
- PASS: initial obstacle cells
- PASS: 60 skill timing and range fields
- PASS: 20 encounter team and timeout caps

Monte Carlo 30000 con, hai bố mẹ Common gen 5, seed 122606: số lượng rarity 21108, 6478, 1926, 417, 71; không vi phạm ngân sách; min/max locus 0/10. Chỉ kiểm tra phân phối và chuẩn hóa tiềm năng, chưa phải engine lai đầy đủ.

## Các hạng mục còn mở

| Hạng mục | Tiêu chí đóng | Trạng thái |
|---|---|---|
| Từng loài rồng | Hồ sơ giải phẫu riêng, hành vi, gen allele thực tế, 3D concept, biến thể hình thái không chỉ đổi tên | Chưa đủ |
| 210 hình thái | Điều kiện thực sự đạt được, asset riêng, hệ số gene/lineage, kinh tế EX | Một phần |
| Kinh tế | Mô phỏng đồng thời xây, thức ăn, lai, tiến hóa, kho, thưởng, vật phẩm, nghiên cứu khi bật; phân tầng thói quen chơi | Chưa đủ |
| Combat | Engine tick 10Hz, seeded replay, hitbox, pathing, reaction, test trận 30–90s và ngưỡng kỹ năng | Chưa đủ |
| Vật phẩm | Từng effect, sink, số lượng phát ra/ngày, xác nhận giới hạn và feature | Một phần |
| Giao diện | Mỗi màn mỗi nút, text, lỗi, điều hướng, thao tác pending, wireframe | Chưa đủ |
| P2–P4 | Bản đồ, PvP, liên minh, giao thương, skin, event, âm thanh | Chưa đủ; flag tắt |
| Triển khai | JSON schema, CI, Unity/Supabase import, RLS, atomic claim, idempotency | Chưa đủ |
| Người chơi | Alpha/beta, cohort, kết quả retention và feedback | Chưa đo |

Mọi bổ sung mới không được tự coi là quyết định chính thức. Các đề xuất gồm hồ sơ gene theo vai trò, đòn thường, tham số combat, nguồn kim cương. Không bật production.
