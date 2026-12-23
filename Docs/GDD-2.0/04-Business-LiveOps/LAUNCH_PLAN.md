# Kế hoạch phát hành

**Trạng thái:** đề xuất, cần duyệt. Alpha ưu tiên tìm lỗi và hiểu trải nghiệm với một nhóm nhỏ. Quyết định mở thị trường, pháp lý, cửa hàng và thanh toán được xem xét riêng. Xem [KPI](../03-Tech/KPI_ANALYTICS.md) và [đề xuất P1](../00-Product/P1-EXPERIENCE-REVIEW.md).

## 1. Quyết định cần chốt trước
| Câu hỏi | Lựa chọn | Đề xuất |
|---|---|---|
| Thị trường đầu tiên | Quốc tế trước, Việt Nam trước hoặc song song | Đánh giá pháp lý, sức hỗ trợ và dữ liệu thị trường trước khi chọn. Nếu thử quốc tế trước, chỉ mở những nước đã duyệt. [Hồ sơ pháp lý](LEGAL_COMPLIANCE.md) |
| Ngôn ngữ ra mắt | Tiếng Anh, tiếng Việt | Nếu chọn quốc tế trước, biên tập tiếng Anh làm bản tham chiếu cho tên loài, UI copy, lore và ASO. Giữ vi/en theo [L10N](LOCALIZATION-MULTILINGUAL.md). |
| Tài khoản Google Play | Cá nhân hay tổ chức | Xác minh điều kiện Play Console cho loại tài khoản thực tế trước khi lập lịch thử kín. |

## 2. Các giai đoạn
| Giai đoạn | Phạm vi | Người chơi | Thời lượng | Điều kiện đi tiếp |
|---|---|---|---|---|
| Thử nội bộ | P0 + phần đầu P1 | Đội và bạn bè, 10–20 người | 2–4 tuần | Không lỗi chặn, không mất dữ liệu |
| Alpha khám phá (thử kín) | P0 + P1 + PvE | 30–50 người đúng nhóm mục tiêu, chia lứa nhỏ | 4–6 tuần dự kiến | Sửa lỗi chặn và xác định vấn đề trải nghiệm. Mở rộng cohort sau khi xử lý lỗi chính để đánh giá gate Alpha → Beta theo KPI §5. |
| Beta (thử mở) | Bản Alpha đã sửa, IAP sandbox | Mở theo lứa dựa trên sức hỗ trợ và gate KPI | 4–8 tuần dự kiến | Gate Beta → soft launch |
| Soft launch | Bản ra mắt; IAP mỹ phẩm chỉ khi qua gate riêng | 1–2 nước thử, có quảng cáo nhỏ | 2–3 tháng | Gate Soft launch → toàn cầu |
| Ra mắt toàn cầu | Bản ra mắt | Các nước mục tiêu | — | — |

**Nước thử** được chọn theo độ phù hợp với nhóm mục tiêu, khả năng hỗ trợ ngôn ngữ, chi phí tuyển và yêu cầu phát hành đã xác minh.

## 3. Tuyển và hỗ trợ người chơi Alpha

- Tuyển người thích sưu tầm rồng và xây căn cứ qua cộng đồng phù hợp, tuân thủ nội quy từng nhóm. Mời theo lứa để đủ thời gian quan sát, phản hồi và sửa lỗi.
- Dùng một kênh thông báo/phản hồi và mẫu báo lỗi. Discord là một lựa chọn nếu có sức hỗ trợ. [Hướng dẫn hỗ trợ](SUPPORT_COMMUNITY.md)
- Khi có đoạn gameplay thật, chọn một cảnh nở trứng, lai, tiến hóa hoặc PvE để đăng cùng lời mời thử. Đánh giá theo số người đúng nhóm mục tiêu nhận lời và phản hồi sử dụng được.
- Tổng hợp câu hỏi, lỗi và clip có đồng ý sau mỗi lứa. Đợt 30–50 người dùng để tìm vấn đề; gate chuyển Beta giữ cỡ mẫu và KPI hiện hành.

## 4. Trang cửa hàng (ASO)
- **Tên:** tiêu đề ngắn, cũng là tên trong game: "Wings to Light". Tiêu đề đầy đủ có thể dùng trên Google Play và App Store: "Wings to Light: Dragon Island" (29 ký tự, giới hạn 30). Dùng nguyên tên này ở mọi ngôn ngữ, không dịch. Tra trùng nhãn hiệu trước khi công bố.
- **Mô tả ngắn (80 ký tự):** Hatch, breed and evolve unique dragons on your own island.
- **Ảnh:** 5–8 ảnh ngang: rồng nở, phả hệ, tiến hóa, đảo, trận PvE, codex. Chữ to trên ảnh.
- **Video:** 30 giây, 5 giây đầu là cảnh trứng nở.
- **Từ khóa:** dragon, breed, evolve, island, collect, strategy (đo bằng công cụ ASO trước khi chốt).
- Đăng ký trước (pre-registration) mở 4–6 tuần trước ra mắt, có quà cho người đăng ký (trang trí, không sức mạnh).

## 5. Bộ tài liệu cần chuẩn bị
- [ ] Press kit: logo, 10 ảnh, 3 GIF, video, mô tả 50/150/500 từ, thông tin liên hệ.
- [ ] Trang web: giới thiệu, chính sách quyền riêng tư, điều khoản, trang xóa tài khoản, liên hệ hỗ trợ.
- [ ] SDK đo nguồn cài đặt (MMP) nếu chạy quảng cáo; khai báo Data safety.
- [ ] Kế hoạch trực ngày ra mắt: ai theo dõi máy chủ, ai trả lời cộng đồng, nút tắt tính năng.

## 6. Ngân sách quảng cáo soft launch (ước tính)
CPI Android 0,6–3,5 USD là giả định lập kế hoạch, không phải báo giá. 1.000–2.000 paid installs tương ứng 600–7.000 USD trước chi phí khác; không cam kết chi. Ưu tiên organic; test paid nhỏ sau duyệt riêng, phân cohort theo nguồn/vùng/phiên bản. Xem [FEASIBILITY_V1](../00-Product/FEASIBILITY-V1.md).


## 7. Phạm vi tinh gọn và gate doanh thu

[BUS 1.0](MONETIZATION-SOCIAL-ROADMAP.md): P0–P2 không tương tác liên UID/chat, không xây vận hành chat. Soft launch vẫn F2P nếu chưa đạt gate IAP; không tự mở thị trường VN, không cam kết ngân sách. Đo net LTV/CAC/payback, chi phí và refund trước tăng quảng cáo.

## 8. Gate mở rộng
Phát hành giới hạn nếu đạt ngưỡng tối thiểu KPI và hard gates; giữ cap chi phí và lịch review. Mở rộng thận trọng khi đạt mục tiêu, chỉ scale paid UA khi net LTV/CAC ≥1,2, payback ≤180 ngày, đóng góp dương và đủ mẫu theo [FEASIBILITY_V1](../00-Product/FEASIBILITY-V1.md). Không ép F2P-only soft launch phải có IAP LTV vượt CPI; nếu chưa chứng minh LTV thì không scale paid.

## Playtest ngôn ngữ trước thị trường
PT0/PT1/PT2 vi/en song song theo [PLAYTEST_PLAN](../05-Production/PLAYTEST_PLAN.md). Nếu chọn quốc tế trước, phải có nhóm en đúng thị trường thử, sửa lỗi thuật ngữ và retest trước UA; không dùng nhóm vi làm đại diện retention quốc tế. PT3/PT4 cohort KPI theo từng thị trường/kênh. Chưa mở thị trường hay cấp ngân sách.
