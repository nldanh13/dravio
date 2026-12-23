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
| R13 | Tên "Wings to Light" trùng nhãn hiệu | Pháp lý | Chưa đánh giá | Cao | Tra cứu và nộp đơn sớm | Phản đối khi công bố đơn | Pháp lý §4 |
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

## Rủi ro sau P1 (đối chiếu 2026-12-21)

Không làm trong P1 (không IAP, không PvP, chưa có tương tác giữa UID, chỉ Android). Ghi lại để mở đúng gate thì xử lý ngay từ thiết kế, không vá sau.

| # | Rủi ro | Gate | Giảm thiểu khi mở gate |
|---|---|---|---|
| R29 | Đánh nhầm đồng minh vì chỉ có "bang mình / còn lại" | P3 liên minh, bản đồ | Quan hệ ngoại giao Đồng minh / Trung lập / Địch thủ (và NAP) giữa các bang, màu cờ riêng trên bản đồ, hộp thoại cảnh báo đỏ trước khi do thám, tấn công hay cắt tập kết của đồng minh |
| R30 | Một liên minh top hút hết người, vương quốc mất cạnh tranh | P3 liên minh, Thánh Địa; G2 IAP | Sĩ số mở dần theo công nghệ bang thay cho trần cố định 30 (`alliance_rules.json`), trần số Thánh Địa giữ cùng lúc, không để quà bang trả phí là lý do chính để đổi bang |
| R31 | Ngủ dậy không hiểu chuyện gì đã xảy ra, hòm thư ngập báo cáo | P3 PvP, sự kiện server | Biên niên sử vương quốc (chiếm Thánh Địa, mốc lớn) và một thẻ tóm tắt khi quay lại gom các báo cáo do thám/tấn công thay vì từng thư |
| R32 | Bản dịch thứ ba trở đi sai số nhiều hoặc mất biến | Thêm ngôn ngữ ngoài vi/en | Chuyển bảng sang ICU MessageFormat (plural/select), giữ kiểm biến `{x}` khớp với bản nguồn trong CI (`project-p1-localization.mjs`, `check-localization-lqa.mjs`) cho mọi ngôn ngữ |
| R33 | Báo cáo doanh thu sai chuẩn IFRS 15 / ASC 606 | G2 IAP | Hai chỉ số BI riêng từ đầu: Bookings (tiền thu) và Recognized Revenue (ghi nhận khi tiêu `gems_paid`, từ ledger tiền tệ) |
| R34 | Bị ẩn khỏi store ở Hàn Quốc / Đài Loan vì phân loại tuổi | Phát hành ngoài VN | Ngoài IARC (LEGAL_COMPLIANCE), khai GRAC và phân loại Đài Loan cho gacha trả phí, PvP và chat tự do trước chiến dịch quảng cáo |
| R35 | Phiếu hỗ trợ dồn khi viral hoặc lỗi thanh toán | G2 IAP, soft launch | Nút tự đối soát giao dịch trong màn hỗ trợ, macro xử lý gộp trên admin cho phiếu cùng nguyên nhân; hiện chỉ có ticket theo mẫu ở realm thử (`support.mjs`) |
| R36 | Tiền bị giữ 30–60 ngày khi store/MoR rà soát | G2 IAP | Quỹ dự phòng 3–6 tháng chi phí server và nhân sự ngoài ngân sách quảng cáo, hồ sơ pháp lý/bản quyền sẵn để kháng nghị, lớp thanh toán webshop đổi được sang MoR dự phòng |
| R37 | Index phình to trên bảng lớn | Khi bảng ngoài chat/guild log vượt vài GB | Chat và guild log đã chia partition theo ngày (bỏ cả ngày, không DELETE). Bảng khác: đo bloat, dùng `pg_repack` ngoài giờ cao điểm, index mới bằng `createIndexConcurrently` (Backend/Realm/schema.mjs) |
| R38 | Âm thanh rè hoặc tắt nhạc khi nhiều nguồn phát cùng lúc | Thêm SFX thu hoạch/đảo | Dùng chung bộ giới hạn như `IslandBattleAudio` (vài kênh, giãn cách theo loại, đổi nhẹ cao độ); không phát một tiếng cho mỗi nhà/rồng khi Thu hoạch tất cả |

R13: ưu tiên clearance trước truyền thông, không coi khả năng trùng đã được loại trừ. R12: ảnh hưởng Cao do cosmetic-first. [DRAVIO_READINESS_V3](../00-Product/DRAVIO-READINESS-V3.md).
