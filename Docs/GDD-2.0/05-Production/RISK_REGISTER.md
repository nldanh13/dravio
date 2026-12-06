# Bảng rủi ro

**Trạng thái:** đề xuất, cập nhật mỗi tháng. Mức: Thấp / Trung bình / Cao. Rủi ro nào có điểm (khả năng × ảnh hưởng) cao nhất thì xử lý trước.

| # | Rủi ro | Mảng | Khả năng | Ảnh hưởng | Cách giảm | Dấu hiệu sớm | Nguồn |
|---|---|---|---|---|---|---|---|
| R01 | Phạm vi quá lớn (24 nhóm, 210 hình thái, 312 asset) | Sản xuất | Cao | Cao | Cắt bản đầu theo DIR.04; biến thể tiến hóa ra dần; ước tính lại sau 4 tuần P0 | Sprint trễ 2 lần liên tiếp | [Sản xuất](PRODUCTION_PLAN.md) |
| R02 | Luật Việt Nam buộc lưu dữ liệu trong nước, xung đột Supabase Seoul | Pháp lý | Cao nếu ra mắt VN | Cao | Ra mắt quốc tế trước; thiết kế tách dữ liệu định danh hồ sơ `vn` sớm | Luật sư xác nhận yêu cầu máy chủ | [Pháp lý](../04-Business-LiveOps/LEGAL_COMPLIANCE.md) |
| R03 | Game bị gỡ khỏi Google Play tại Việt Nam vì không phép | Pháp lý | Cao nếu không xin phép | Cao | Chặn quốc gia Việt Nam trong Play Console tới khi có phép | — | Pháp lý |
| R04 | Nhịp 180 ngày tới nhà chính 25 làm người chơi giữa game chán | Thiết kế | Trung bình | Cao | Kiểm chứng sink và nội dung P1; Tháp Thử thách đang tắt; đo D7/D30 | D30 dưới 3% | DIR.05, [LiveOps](../04-Business-LiveOps/LIVEOPS.md) |
| R05 | Gen và lai tạo quá phức tạp với người mới | Thiết kế | Trung bình | Cao | Ẩn độ sâu tới khi người chơi cần; dự báo lai trực quan; đo phễu tân thủ | M-34 dưới 60% | [Playtest](PLAYTEST_PLAN.md) |
| R06 | Engine trận vượt ngân sách CPU Edge Function | Kỹ thuật | Trung bình | Cao | Đo trong P0; tối ưu engine/log, không đổi 10 Hz khi chưa duyệt | Trận 5v5 vượt 500 ms | DIR.01 |
| R07 | Máy yếu không chịu được mọi rồng trong 3D | Kỹ thuật | Trung bình | Cao | LOD, culling, chia rig; cảnh mẫu trên máy hạng thấp ở tiền sản xuất | FPS dưới ngân sách D21 | D21, MASTER §5 |
| R08 | Chi phí Supabase tăng vọt khi đông người | Vận hành | Thấp | Trung bình | Spend cap (DIR.08); đo egress; gom request | Egress gần 250 GB/tháng | DIR.08 |
| R09 | Không có doanh thu để duy trì sau ra mắt | Tài chính | Cao | Cao | Chốt nguyên tắc kiếm tiền trước soft launch; tìm nguồn vốn | Runway dưới 6 tháng | [Kiếm tiền](../04-Business-LiveOps/MONETIZATION_PRINCIPLES.md) |
| R10 | Đa tài khoản phá kinh tế khi bật giao thương | Kinh tế | Cao khi P3 | Trung bình | Điều kiện mở, giới hạn chuyển, phát hiện liên kết | Chuyển một chiều lặp lại | [Chống gian lận](../03-Tech/ANTI_CHEAT.md) |
| R11 | Lỗi kinh tế làm lạm phát tài nguyên | Kinh tế | Trung bình | Cao | Simulator D24, kiểm tra bất biến ledger, nút tắt sự kiện | Phần vượt tăng nhanh bất thường | D24, KPI |
| R12 | Asset làm bằng script không đạt kỳ vọng chất lượng hình ảnh | Sản xuất | Trung bình | Cao | Duyệt Rồng Mộc mẫu ở tiền sản xuất; phương án dự phòng: asset có giấy phép hoặc AI 3D rồi làm sạch | Duy Anh không duyệt phong cách sau 2 vòng | [Sản xuất](PRODUCTION_PLAN.md) §3 |
| R17 | Duyệt PR và thử máy chậm làm nghẽn tiến độ | Sản xuất | Trung bình | Cao | PR nhỏ, APK hằng tuần, kết nối máy để Claude tự thử | Hơn 5 PR chờ duyệt quá 3 ngày | Sản xuất §5 |
| R13 | Tên "Dravio" trùng nhãn hiệu | Pháp lý | Chưa đánh giá | Cao | Tra cứu và nộp đơn sớm | Phản đối khi công bố đơn | Pháp lý §4 |
| R14 | Target API Google Play mới không được Unity/SDK hỗ trợ kịp | Kỹ thuật | Thấp | Trung bình | Theo dõi hạn mỗi năm (API 36 từ 31/08/2026) | SDK không hỗ trợ | Pháp lý §2 |
| R15 | Mất dữ liệu người chơi | Vận hành | Thấp | Cao | Sao lưu tự động, thử khôi phục hằng tháng | Lần thử khôi phục thất bại | [Hỗ trợ](../04-Business-LiveOps/SUPPORT_COMMUNITY.md) |
| R16 | Không đủ người chơi thử (12 người × 14 ngày, alpha 100–300) | Phát hành | Trung bình | Trung bình | Xây Discord sớm; dùng tài khoản tổ chức | Discord dưới 200 thành viên trước alpha | [Phát hành](../04-Business-LiveOps/LAUNCH_PLAN.md) |

## Rủi ro bổ sung V3

| # | Rủi ro | Khả năng | Ảnh hưởng | Giảm thiểu / dấu hiệu |
|---|---|---|---|---|
| R18 | RTT liên vùng/cold start | Cao | Cao | Benchmark vùng; E2E p95 >1,5s block rollout |
| R19 | Replay boss fallback | Trung bình | Cao | Golden fixtures, đo summary; boss không replay là blocker Alpha |
| R20 | Catalog egress | Cao | Trung bình | Allowlist client pack, hash/cache/compression, không raw JSON |
| R21 | API chưa typed đầy đủ | Cao | Cao | Contract audit P1, schema/fixture/authorization trước code |
| R22 | Schema phụ thuộc luật chưa duyệt | Trung bình | Cao | Ledger/job/version độc lập catalog; block ambiguity |
| R23 | Hook đầu game thụ động | Cao | Cao | A/B bài luyện tập NPC tùy chọn, đo 15 phút |
| R24 | Cạn động lực ngày 7–14 | Cao | Cao | Audit lịch mục tiêu ngày 7/14/30, playtest |
| R25 | E1 thiếu asset/phase | Cao | Cao | Gate art và progression trước Alpha |
| R26 | Retention/xóa dữ liệu | Trung bình | Cao | Policy theo region/purpose, legal review |
| R27 | Lỗi tích hợp xuyên tầng | Cao | Cao | Local harness, fixtures, fault injection và correlation ID |
| R28 | CI xanh nhưng balance không đạt | Cao | Cao | Gate readiness độc lập; fail closed |

R13: ưu tiên clearance trước truyền thông, không coi khả năng trùng đã được loại trừ. R12: ảnh hưởng Cao do cosmetic-first. [DRAVIO_READINESS_V3](../00-Product/DRAVIO-READINESS-V3.md).
