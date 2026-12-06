# Kế hoạch phát hành

**Trạng thái:** đề xuất, cần duyệt. Gắn với gate trong D24 và [KPI](../03-Tech/KPI_ANALYTICS.md). Bối cảnh thị trường và nguồn ở tài liệu nghiên cứu [Những mảng một doanh nghiệp game cần ngoài GDD](https://claude.ai/artifact/4QYLBHtw4fLib8Pd3JXbd1).

## 1. Quyết định cần chốt trước
| Câu hỏi | Lựa chọn | Đề xuất |
|---|---|---|
| Thị trường đầu tiên | (A) Quốc tế trước, chặn Việt Nam; (B) Việt Nam trước; (C) Cả hai | **A**: tránh thủ tục giấy phép trước khi game được kiểm chứng; Việt Nam sau khi có pháp nhân và hạ tầng dữ liệu trong nước ([pháp lý](LEGAL_COMPLIANCE.md)) |
| Ngôn ngữ ra mắt | Tiếng Anh, tiếng Việt | Cả hai đã có key (D21.41); A thì tiếng Anh là chính |
| Tài khoản Google Play | Cá nhân hay tổ chức | Tổ chức: không bị yêu cầu 12 người thử × 14 ngày, uy tín hơn |

## 2. Các giai đoạn
| Giai đoạn | Phạm vi | Người chơi | Thời lượng | Điều kiện đi tiếp |
|---|---|---|---|---|
| Thử nội bộ | P0 + phần đầu P1 | Đội và bạn bè, 10–20 người | 2–4 tuần | Không lỗi chặn, không mất dữ liệu |
| Alpha (thử kín Google Play) | P0 + P1 + PvE | 100–300 người từ Discord | 4–6 tuần | Gate Alpha → beta (KPI §5) |
| Beta (thử mở) | Như alpha, đã sửa; sandbox IAP, không tiền thật | 1.000–5.000 người | 4–8 tuần | Gate Beta → soft launch |
| Soft launch | Bản ra mắt; IAP mỹ phẩm chỉ khi qua gate riêng | 1–2 nước thử, có quảng cáo nhỏ | 2–3 tháng | Gate Soft launch → toàn cầu |
| Ra mắt toàn cầu | Bản ra mắt | Các nước mục tiêu | — | — |

**Nước thử:** chọn theo hành vi người chơi giống thị trường đích chứ không mặc định Canada hay Úc. Với game midcore, các chuyên gia thường gợi ý Thổ Nhĩ Kỳ hoặc Brazil (PocketGamer.biz, 01/2026). Philippines phù hợp nếu dùng quảng cáo có thưởng. Tránh ra mắt toàn cầu vào quý 4.

## 3. Cộng đồng trước ra mắt
- Discord: kênh thông báo, góp ý, báo lỗi, khoe rồng; quy tắc ứng xử ([hỗ trợ](SUPPORT_COMMUNITY.md)).
- Video ngắn (TikTok, YouTube Shorts, Reels) 2–3 lần mỗi tuần: nở trứng, lai ra rồng lạ, tiến hóa, đảo về đêm. Đây là các khoảnh khắc dễ chia sẻ nhất của Dravio.
- Nhật ký phát triển mỗi 2 tuần.
- Mục tiêu: 500 thành viên Discord trước alpha, 3.000 trước beta (đề xuất).

## 4. Trang cửa hàng (ASO)
- **Tên:** "Dravio: Dragon Island" (đề xuất; tra trùng trước).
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
CPI Android tham khảo 0,6–3,5 USD tùy vùng. Cần khoảng 1.000–2.000 người mỗi nước thử để đọc D7 và D30 có ý nghĩa, tức khoảng **1.000–5.000 USD mỗi nước**. Chốt khi chọn nước.


## 7. Phạm vi tinh gọn và gate doanh thu

[BUS 1.0](MONETIZATION-SOCIAL-ROADMAP.md): P0–P2 không tương tác liên UID/chat, không xây vận hành chat. Soft launch vẫn F2P nếu chưa đạt gate IAP; không tự mở thị trường VN, không cam kết ngân sách. Đo net LTV/CAC/payback, chi phí và refund trước tăng quảng cáo.
