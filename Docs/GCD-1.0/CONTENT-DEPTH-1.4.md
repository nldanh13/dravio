# Content Depth 1.4 — tăng chiều sâu dữ liệu

Nguồn trước thay đổi: `e1517c34f9a35c9e0267a9851196d5a63023a098`. Không tăng số lượng để giả định đã hoàn thiện. Giữ ID và luật lõi; các chi tiết mới là thiết kế thử nghiệm.

## Dữ liệu đã sửa
- 60 skill có mục tiêu, guard, phạm vi, điều kiện, Lv1–5; 52 kỹ năng ngoài mẫu GDD được phân vai. Hình thái không khóa kỹ năng; thêm dạy skill trong họ và entitlement chọn một scroll đã mở/tuần.
- 25 kẻ địch có bộ chỉ số và chiến thuật riêng, 5 boss có 10 pha riêng tổng cộng; tất cả địch có màn sử dụng, 20 màn và 5 vùng có tên, mục tiêu dạy và đội hình riêng. Giữ P1 không có world-map travel.
- 100 quest và 50 achievement có sự kiện typed, mốc trước, định danh nhận một lần; vẫn là chuỗi mốc tích lũy, chưa có nội dung kể chuyện riêng từng quest. 21 bước tutorial structured; chuyển thức ăn từ buffer không mint lại. Tính hỗ trợ farm tân thủ vào hành trình bằng retroactive.
- 30 loài × 10 locus ngoại hình có kiểu hình cụ thể (300 nhóm), hệ số sinh học và tính cách; không đổi hitbox hay hình thái. Gen mutation +2 budget theo D07, không vượt 10/locus.
- 88 vật phẩm có nguồn và nơi dùng, gồm entitlement hoãn theo phase; 49 gear có hiệu ứng/điều kiện họ, 41 recipe, blueprint Rare/Epic, hai nguyên liệu P2 có sink. Không phát item P2 từ nguồn P1. Không ngẫu nhiên trả tiền.
- Danh mục đọc được trực tiếp: [Catalog](Catalog/README.md). Bảng cấp dùng profile release_candidate, không phải giá đã chốt.

## Kiểm tra
- PASS: 60 skill descriptions and guards
- PASS: all skill specs synchronized
- PASS: all enemy skill IDs exist
- PASS: 25 distinct enemy stat profiles
- PASS: 5 distinct boss phase profiles
- PASS: 20 stages and location names match
- PASS: all quests and achievements have typed event IDs
- PASS: 100 quests and 50 achievement entitlement keys unique
- PASS: all tutorial steps structured
- PASS: 30 species each with 10 defined appearance loci
- PASS: 88 item source and sink records
- PASS: No P2 item directly granted by P1 source
- PASS: Every P1 item has a P1 source
- PASS: Every item has source evidence
- PASS: Every item has at least one defined sink or cosmetic use
- PASS: P1 gear covers each family in all slots
- PASS: Recipes consume feature-compatible existing items and output gear
- PASS: All 25 enemies used by PVE
- PASS: Substat pool supports distinct line count
- PASS: Advanced recipes only in P2 with explicit unlock

Proxy đòn thường chạy lại: 60 kịch bản, 48 thắng, 29 trong 30–90 giây. Không có skill/boss phase/gear/di chuyển/cadence thật, không dùng để khóa difficulty. Kết quả đầy đủ validation.json. Dữ liệu mới có thể làm trận khó hơn, cần mô phỏng 10Hz và playtest.

## Còn thiếu, không tuyên bố hoàn thiện
- Mô phỏng 10Hz đầy đủ, thời gian và win rate, skill budget theo D24, kinh tế 365 ngày đồng thời tất cả sink, lai nhiều thế hệ có phả hệ.
- Mỗi loài vẫn dùng base stat theo role; hình thái tiến hóa dùng motif có quy tắc, chưa concept art độc lập. Cần duyệt art và hành vi.
- Quest vẫn là mốc, chưa nhiệm vụ kể chuyện/phối hợp nhiều bước ngoài hành trình đầu; chưa cân lại ngưỡng.
- Toàn bộ P2/P3/P4 (world map, defense, trade, alliance, event, shop, skin) chưa được đặc tả đến mức production; flags không đổi.
- Các số HP/ATK/DEF của địch, skill guard, giá craft, compatibility gear, màu allele, nguồn scroll là đề xuất tác giả. Không triển khai Unity/Supabase. 
