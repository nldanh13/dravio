# LiveOps — vận hành nội dung sau ra mắt

**Trạng thái:** đề xuất, cần duyệt. Dựa trên D20 (mùa PvP 28 ngày, sự kiện theo thời hạn, sự kiện cuối tuần đầu tháng giảm 20% thời gian), DIR.12 (Tháp Thử thách) và cờ tính năng D23. Lên nhà chính 25 mất khoảng 180 ngày (DIR.05), nên phải có nội dung mới đều đặn để người chơi giữa game không thấy trống.

## Lịch tự động trong 3–6 tháng đầu

Nhiệm vụ ngày và năm mốc tuần dùng lịch UTC hiện hành. Cuối tuần đầu tháng chỉ chạy mẫu lễ hội xây dựng khi đã duyệt giá trị và phase. Mỗi lần chạy dùng ID mẫu, phiên bản và kỳ UTC để chống nhận thưởng trùng. Khi lỗi, tắt mẫu và đối soát giao dịch đã ghi.

Trước lần bật đầu và mỗi lần đổi mẫu, thử ranh giới kỳ, reconnect, nhận thưởng lặp và ảnh hưởng kinh tế trên staging. Người vận hành theo dõi cảnh báo lỗi và tổng hợp phản hồi theo tháng. Chỉ bổ sung sự kiện thủ công hoặc nội dung P2/P3 sau khi có nguồn lực và đạt gate trong [kế hoạch sản xuất](../05-Production/PRODUCTION_PLAN.md).
