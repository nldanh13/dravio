# Wings to Light — Tóm tắt một trang

**Trạng thái:** tóm tắt từ GDD 2.0, DIR 2026-12-06 và GCD 1.3. Khi khác nhau, tài liệu gốc thắng.

| Mục | Nội dung |
|---|---|
| Thể loại | Chiến thuật nuôi rồng, xây đảo, online (midcore) |
| Nền tảng | Android, màn hình ngang, Godot 4; máy chủ Supabase có thẩm quyền |
| Câu một dòng | Đánh thức trứng cổ trên đảo hoang, nuôi và lai tạo những con rồng có gen, phả hệ và nhánh tiến hóa riêng, rồi dựng lại vương quốc rồng trên quần đảo. |
| Người chơi mục tiêu | 18–35 tuổi, thích sưu tầm và xây dựng dài hạn, chơi 5–10 phút, 2–4 lần mỗi ngày ([chi tiết](AUDIENCE_COMPETITORS.md)) |
| Điểm khác biệt | Mỗi con rồng là một cá thể có gen, tuổi, phả hệ; lai nhiều thế hệ có chiến lược; rồng không bao giờ chết; mọi rồng có mặt đều tồn tại trong 3D trên đảo |
| Bản phát hành đầu | P0 + P1 + chuỗi 20 màn PvE quanh đảo; không bán bằng tiền thật (DIR.04, DIR.07). DIR.09–12 (bậc công trình, giá nhà chính cuối, trần kim cương, Tháp) đang ở profile thử nghiệm, chưa bật |
| Nhịp dài hạn | Nhà chính 25 sau khoảng 180 ngày chơi F2P (DIR.05); scheduler profile `release_candidate` cho 185,75–189,5 ngày ([GBD](../../GBD-1.0/PROFILE-COMPARISON-1.3.md)) |

## Sáu trụ cột
1. Xây đảo tự do trong lưới mở dần 32 → 64 ô.
2. Rồng phát triển đa chiều: độ hiếm, tuổi, cấp, nguyên tố, tiềm năng, tiến hóa, kỹ năng là các trục riêng.
3. Nuôi dài hạn, không chết, tiến trình tiếp tục khi vắng mặt.
4. Lai tạo chiến lược nhiều thế hệ, giữ phả hệ, mỗi lần lai hợp lệ luôn ra một trứng.
5. Tiến hóa phân nhánh, giữ thành quả, có bảo hộ khi có xác suất.
6. Online bắt buộc, tối ưu máy yếu, máy chủ quyết định mọi kết quả.

## Vòng lặp
- **Phiên 5–10 phút:** thu hoạch, cho ăn, giao việc, xếp hàng xây/nghiên cứu/ấp, đánh 1–2 màn PvE.
- **Theo ngày:** hàng chờ và đệm sản xuất 8 giờ kéo người chơi quay lại 2–4 lần.
- **Theo tuần/tháng:** lên nhà chính, mở đất, lai thế hệ mới, mở nhánh tiến hóa (sau P1). Tháp Thử thách đã bỏ khỏi bản đầu (DIR.12).

## Nội dung khi ra mắt (GCD)
6 họ rồng, 30 loài, 210 hình thái tiến hóa, 9 nguyên tố, 60 kỹ năng, 17 công trình, 25 cấp nhà chính, 20 màn PvE, 25 loại địch, 100 nhiệm vụ, 50 thành tựu, 30 đồ trang trí.

## Chưa chốt
Mô hình kiếm tiền ([nguyên tắc](../04-Business-LiveOps/MONETIZATION_PRINCIPLES.md)), thị trường ra mắt ([kế hoạch](../04-Business-LiveOps/LAUNCH_PLAN.md)), pháp nhân và giấy phép ([pháp lý](../04-Business-LiveOps/LEGAL_COMPLIANCE.md)).
