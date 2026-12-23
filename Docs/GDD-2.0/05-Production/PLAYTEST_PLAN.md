# Kế hoạch playtest

**Trạng thái:** đề xuất, cần duyệt. Mục tiêu: kiểm chứng giả thuyết trong [người chơi mục tiêu](../00-Product/AUDIENCE_COMPETITORS.md), cân bằng D24 và KPI trong [KPI và analytics](../03-Tech/KPI_ANALYTICS.md). Số liệu cân bằng hiện là baseline, chưa đo người thật.

## 1. Các vòng
| Vòng | Khi nào | Người chơi | Hình thức | Câu hỏi chính |
|---|---|---|---|---|
| PT0 Giấy | Tiền sản xuất | 10 người (5 vi, 5 en) | Mô phỏng HTML (Simulations/Dravio-UI-Lab.html), phỏng vấn | Người chơi hiểu gen, lai, tiến hóa ra sao? |
| PT1 Tân thủ | Cuối P1 sớm | 12 người chưa biết game (6 vi, 6 en) | Ngồi cạnh quan sát, ghi màn hình, nói to suy nghĩ | Có kẹt ở bước nào? 90 giây tới trứng nở có đạt? |
| PT2 Vòng lõi | P1 xong | 30 người (15 vi, 15 en), chơi tại nhà 7 ngày | Bản thử kín + khảo sát ngày 1, 3, 7 | Phiên có 5–10 phút? Quay lại mấy lần/ngày? Muốn làm gì tiếp? |
| PT3 Alpha khám phá | Alpha | 50 người (25 vi, 25 en) đúng nhóm mục tiêu, chia lứa nhỏ | Thử kín, phỏng vấn và telemetry theo scope đã duyệt | Phát hiện lỗi chặn, hiểu FTUE và vòng lõi. Sau khi sửa lỗi chính, mở rộng mẫu đánh giá D1 lên ít nhất 200 người và áp dụng đầy đủ [KPI Alpha → Beta](../03-Tech/KPI_ANALYTICS.md). |
| PT4 Kinh tế dài | Beta | 1.000+ người, 4–8 tuần | Telemetry, khảo sát giữa game | Tài nguyên dư, thời gian chờ, cảm giác tiến bộ ở nhà chính 8–15 |
| PT5 Máy yếu | Song song mọi vòng | 3 hạng máy D21 | Lab đo M-01–M-22 | Ngân sách hiệu năng |

## 2. Kịch bản PT1 (tân thủ, 45 phút mỗi người)
1. Không giải thích gì; đưa máy đã cài game.
2. Quan sát 10 phút đầu và ghi thời gian từng bước TUT, chỗ dừng lại lâu hơn 10 giây, chỗ chạm sai. Với bản có cảnh PvE mẫu, tiếp tục quan sát tới phút 15. Ghi riêng lúc thấy lời mời, xem hoặc bỏ qua cảnh mẫu, và lúc đủ điều kiện vào PvE001. Nếu chưa đạt mốc trong phiên, ghi rõ để giữ người chơi đó trong mẫu báo cáo.
3. Để chơi tiếp tới 35 phút (Hành trình đầu tiên).
4. Phỏng vấn 10 phút (dưới đây).

**Câu hỏi phỏng vấn**
- Game này nói về gì? (kiểm tra người chơi hiểu ý tưởng)
- Con rồng đầu tiên của bạn khác gì con khác?
- Lúc nào bạn thấy vui nhất? Lúc nào thấy khó hiểu?
- Bạn có muốn mở lại game tối nay không? Vì sao?
- Nếu được đổi một thứ, bạn đổi gì?

## 3. Khảo sát PT2 (thang 1–5 và câu mở)
- Tôi hiểu vì sao con rồng của mình mạnh hoặc yếu.
- Tôi muốn lai thêm thế hệ mới để xem kết quả.
- Thời gian chờ là hợp lý.
- Mỗi lần mở game tôi có việc gì đó để làm.
- Tôi thấy game công bằng với người không trả tiền.
- Điều gì làm bạn muốn dừng chơi?

## 4. Ghi nhận và xử lý
- Mỗi vòng có báo cáo 1 trang: 3 vấn đề lớn nhất, bằng chứng (clip, số liệu), đề xuất thay đổi, mã GDD bị ảnh hưởng.
- Thay đổi luật đã chốt phải ghi vào CHANGELOG và DESIGN_DECISIONS; không âm thầm sửa số.
- PT1 tuyển người chưa chơi Wings to Light và ngoài đội. PT3 ưu tiên cộng đồng sưu tầm/chiến thuật xây căn cứ phù hợp với thị trường thử. [Kế hoạch tuyển](../04-Business-LiveOps/LAUNCH_PLAN.md)
- Đồng ý tham gia: giải thích ghi màn hình và dữ liệu thu thập; người dưới 18 tuổi cần phụ huynh đồng ý.

## PT1-PD — quá tải nhận thức
Áp dụng [DRAGON_DISCLOSURE_V1](../06-UX-UI/DRAGON-DISCLOSURE-P1.md). 8–12 novice, ≥5 experienced, blind task; đo first_feed, phân biệt tuổi/cấp, setup PvE khi đủ điều kiện, tìm chi tiết ≤30s. Target từng nhiệm vụ ≥80%, ghi tử số/mẫu và lỗi. D1/D7 theo cohort, không tuyên bố hiệu quả trước đo. 12 ca PD01–12 chưa chạy, cần thiết bị thấp và vi/en, 200% text.

## Prototype P1 — đề xuất

Thử cảnh PvE mẫu sau lần cho ăn đầu và phần trình diễn tiến hóa trên một nhánh Rồng Mộc. Ghi thời điểm, tỷ lệ xem/bỏ qua, điều người chơi nhớ được và khả năng nhận biết khác biệt ở góc đảo. Thử preview lai bằng hai nhiệm vụ dành cho người mới và người có kinh nghiệm. Báo tử số/mẫu và tình huống thất bại. [Kịch bản và tiêu chí](../00-Product/P1-EXPERIENCE-REVIEW.md)

## PLAYTEST_BILINGUAL_V1
Tuyển en bản ngữ hoặc thông thạo thuộc thị trường ứng viên; không dùng bản dịch máy thay người chơi. PT0–2 là định tính, báo từng ngôn ngữ, tử số/mẫu, lỗi/blocker; không gộp để kết luận retention. PT3 khám phá 50 không thay cohort D1 ≥200; PT4 ≥1.000 theo thị trường mục tiêu và KPI. Nhiệm vụ tuổi/cấp ≥90%, nguyên tố ≥85%, độ hiếm ≥85%, gen/kết quả lai ≥80%, tiến hóa ≥90%, tìm chi tiết ≤30s, tutorial không trợ giúp ≥85%; không hard gate thống kê từ mẫu nhỏ, lỗi dịch gây hiểu sai giá/odds/hành động phải sửa và retest. Dùng script/task tương đương vi/en, thứ tự cân bằng; consent ghi màn hình, không thu PII không cần. [QUALITY_GATE_V2](../00-Product/QUALITY-GATE-V2.md). Chưa tuyển/chạy.
