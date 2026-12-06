# 08 — Khung chat và bạn bè

**Phiên bản 2.0 | 2026-12-06 | Trạng thái: backlog P3+, không triển khai P0–P2.** Theo [BUS 1.0](../04-Business-LiveOps/MONETIZATION-SOCIAL-ROADMAP.md) và DIR.SOC, tương tác cấu trúc trước, chat tự do cần gate riêng; không tạo schema, log, Realtime hay archive chat trước gate. Các mô tả phase dưới đây là phạm vi ứng viên cũ, không phải cam kết phát hành. Bản thiết kế đầy đủ cho trò chuyện và quan hệ xã hội trong game: nội dung từng kênh, giao diện, quản lý bạn bè, kiểm duyệt và backend xử lý bên trong. Chưa dựng gì trong Unity hay Supabase.

**Phạm vi do người dùng chốt 2026-12-06:** chat thế giới, chat liên minh, chat nhóm, tin riêng, chat hệ thống và quản lý bạn bè, làm đầy đủ. Quyết định này thay D15.44 và phần "không chat toàn cầu alpha" của D16.13; các quyết định khác giữ nguyên và được gom lại ở đây: D16.13–14, D16.40–41, D16.47–48, D16.50, D17.27, D21.44, D22.29, D22.36, D23.30–31, D23.38, [pháp lý](../04-Business-LiveOps/LEGAL_COMPLIANCE.md), [hỗ trợ](../04-Business-LiveOps/SUPPORT_COMMUNITY.md). Chỗ bộ này phải chọn thêm có mã **CH.xx**, **F.xx**, **G.xx**.

## Tóm tắt

- **Sáu kênh trong một bảng chat 4 tab:** 🌐 Thế giới (phòng 100 người theo khu vực và ngôn ngữ, chế độ chậm, thẻ tuyển liên minh) · 🛡 Liên minh (Trò chuyện + Hoạt động) · ✉ Tin nhắn (tin riêng giữa bạn bè, nhóm 3–20 người) · 📢 Hệ thống (thông báo, tin cá nhân, tin vui của bạn bè).
- **Bạn bè:** kết bạn hai chiều qua mã người chơi hoặc từ ngữ cảnh (chat, liên minh, nhóm), không tìm theo tên; trần 100; lời mời, ghi chú tên, ghim, quyền riêng tư; tin riêng chỉ giữa bạn bè.
- **An toàn:** chặn cứng số điện thoại, liên kết, mạo danh; lọc vi/en; giới hạn tốc độ theo người và theo phòng; báo cáo kèm ngữ cảnh; thang hình phạt; dưới 18 lọc chặt, mặc định chỉ nhận lời mời từ cùng liên minh; `vn` dưới 16 không có Thế giới, tin riêng, nhóm và chỉ dùng tin nhắn nhanh trong liên minh.
- **Backend:** Edge Function `chat.send` → Postgres → Supabase Realtime Broadcast kênh riêng tư. Kênh đông người có hai bản (gốc và đã che); tin riêng và nhóm phát vào hộp thư đến cá nhân `inbox:<uid>`. Realtime chỉ khi bảng chat mở; số chưa đọc đi theo `session.delta`.
- **Phase:** P0–P2 chỉ notice/Hộp thư server, không chat/bạn bè; P3+ backlog tương tác cấu trúc rồi chat tự do theo gate riêng. P3a/b cũ là nhãn thiết kế, không tự bật.

## Đọc theo thứ tự

| # | Tài liệu | Trả lời câu hỏi |
|---|---|---|
| 1 | [CH01 — Phạm vi, kênh và mở khóa](CH01-Scope-Channels.md) | Sáu kênh, phase, điều kiện mở, bảng quyền theo tuổi × khu vực, cờ tính năng |
| 2 | [CH02 — Giao diện và nội dung](CH02-UI-Content.md) | Lối vào, bảng chat, từng tab, bảng phần tử, trạng thái, câu chữ, luồng, bàn phím màn ngang |
| 3 | [CH06 — Quản lý bạn bè](CH06-Friends.md) | Kết bạn, lời mời, danh sách, quyền riêng tư, nhóm, schema và endpoint |
| 4 | [CH03 — An toàn và kiểm duyệt](CH03-Safety-Moderation.md) | Lọc, giới hạn tốc độ, báo cáo, chặn, hình phạt, quản trị liên minh và nhóm, lưu trữ, pháp lý |
| 5 | [CH04 — Backend xử lý bên trong](CH04-Backend.md) | Schema, topic Realtime, endpoint, xử lý gửi từng bước, chưa đọc, thông báo đẩy, mã lỗi, việc định kỳ, dung lượng |
| 6 | [CH05 — Hiệu năng, trợ năng, kiểm thử](CH05-Perf-A11y-QA.md) | Ngân sách, trợ năng, analytics không chứa nội dung, ca kiểm thử, gate bật cờ |
| — | [Wireframe](wireframes/README.md) | 23 khung 1920 × 1080 cùng quy ước với [06-UX-UI](../06-UX-UI/wireframes/README.md) |

## Năm nguyên tắc

1. **An toàn mặc định.** Lọc bật sẵn; thông tin cá nhân, liên kết, mạo danh bị chặn cứng (bảo vệ trẻ em, chống lừa đảo và mua bán ngoài game D17.27); không nhắn riêng cho người lạ; không tự cấm vĩnh viễn chỉ vì từ khóa (D16.48).
2. **Máy chủ quyết định.** Quyền, lọc, giới hạn tốc độ, cấm chat đều kiểm ở server (D23.07); client chỉ kiểm sơ bộ để phản hồi nhanh.
3. **Không làm phiền.** Chỉ đẩy thông báo cho tin riêng của bạn bè (không kèm nội dung) và khi bật nhắc tên; không đẩy cho tin thường (D16.40); âm tắt mặc định (D22.29); không có "đã xem".
4. **Bạn bè không phải tiền tệ.** Không tặng tài nguyên, không buff, không điểm thân thiết; trần bạn bè không mua được.
5. **Rẻ và nhẹ.** Realtime chỉ khi bảng chat mở (D23.31), danh sách ảo hóa (D21.44), lịch sử phân trang (D23.30), phòng thế giới có trần người và trần tin.

## Câu hỏi mở cần chốt

| Mã | Câu hỏi | Đề xuất của bộ này |
|---|---|---|
| Q3 | Có trộn người chơi `vn` và `global` trong liên minh, bạn bè, nhóm, phòng thế giới không? | Không trộn (CH.07). Cần đối chiếu D16 |
| Q4 | Người dưới 16 ở `vn` có được gõ tự do trong liên minh nếu phụ huynh cho phép? | Mặc định chỉ tin nhắn nhanh; phụ huynh bật được trong bước xác nhận. Cần luật sư |
| Q6 | Trần bạn bè 100, nhóm 20, phòng thế giới 100 có đúng cỡ? | Giữ làm baseline, xem lại sau alpha theo tải và hành vi |

Đã chốt: Q1 (tin riêng) và Q5 (kênh thế giới) làm cả hai; **Q2 lưu chat 24 tháng** cho mọi khu vực, người chơi vẫn chỉ thấy 30 ngày (Thế giới 7 ngày), lưu trữ của người chơi `vn` đặt tại Việt Nam ([CH03 §8](CH03-Safety-Moderation.md#8-lưu-trữ-dữ-liệu-cá-nhân-và-khu-vực), [CH04 §2.6](CH04-Backend.md#26-lưu-trữ-24-tháng-ch23)).

## Mã mới bộ này thêm

- **Màn [Mới]:** `chat_panel` (4 tab), `chat_full`, `chat_message_menu`, `chat_report`, `chat_mute_member`, `chat_rules`, `chat_blocklist`, `group_create`, `group_info`, `social` (Bạn bè · Lời mời · Thêm bạn · Nhóm · Đã chặn), `friend_card`; tab `alliance?tab=chat`, `settings?tab=chat`, `settings?tab=privacy`. Đã đăng ký 11 mã màn vào `ui_screens.json`, 54 endpoint vào `screen_actions.json`; 23 wireframe ánh xạ màn/tab/trạng thái. P3 tắt. Tất cả action chat đánh dấu `payload_review_required`: `payload_spec_text` giữ mô tả gốc, chưa phải schema request có thể dùng để code; `request_fields` rỗng không có nghĩa endpoint không cần tham số.
- **Endpoint:** `chat.*` ([CH04 §3](CH04-Backend.md#3-endpoint)), `friend.*`, `group.*`, `privacy.*`, `player_code.*` ([CH06 §8.2](CH06-Friends.md#82-endpoint)).
- **Mã lỗi:** `CHAT_*`, `FRIEND_*`, `GROUP_*`. Đã đồng bộ 47 mã lỗi cụ thể từ CH04/CH06 vào `error_catalog.json`; chưa có runtime. Lỗi riêng của chat dùng thông báo chung không tiết lộ bị chặn hoặc sự tồn tại tài khoản.
- **Cờ tính năng:** [CH01 §6](CH01-Scope-Channels.md#6-cờ-tính-năng).
