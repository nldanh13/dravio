# 08 — Khung chat

**Phiên bản 1.0 | 2026-12-06 | Trạng thái: đề xuất, cần duyệt.** Bản thiết kế riêng cho trò chuyện trong game: nội dung từng kênh, giao diện, kiểm duyệt và backend xử lý bên trong. Chưa dựng gì trong Unity hay Supabase.

Bộ này **không đổi luật đã chốt**. Nó gom các quyết định rải rác (D16.13–14, D16.40–41, D16.47–48, D16.50, D15.44, D17.27, D21.44, D22.29, D22.36, D23.30–31, D23.38, [pháp lý](../04-Business-LiveOps/LEGAL_COMPLIANCE.md), [hỗ trợ](../04-Business-LiveOps/SUPPORT_COMMUNITY.md)) thành một bản đặc tả đủ để dựng. Chỗ nào bộ này phải chọn thêm thì ghi mã **CH.xx** và để trong mục câu hỏi mở nếu cần người dùng chốt.

## Tóm tắt một đoạn

Chat ra mắt cùng liên minh ở **P3**, sau cờ `chat.alliance`, chỉ có **một kênh gõ chữ: kênh liên minh** (tối đa 30 người). Bên cạnh là mục **Hoạt động** chỉ đọc (yêu cầu trợ giúp, boss, dự án, vào/rời). Không có chat thế giới, tin riêng, thoại, hình, file hay liên kết trong alpha. Mọi tin đi qua Edge Function `chat.send` (kiểm quyền, giới hạn tốc độ, lọc từ và thông tin cá nhân), ghi vào Postgres, rồi phát qua **Supabase Realtime Broadcast kênh riêng tư** tới người đang mở bảng chat. Người dưới 16 tuổi ở hồ sơ `vn` chỉ dùng **tin nhắn nhanh** (câu soạn sẵn). Tin giữ 30 ngày cho người chơi xem; với hồ sơ `vn` có thể phải lưu trữ lâu hơn tại Việt Nam (câu hỏi Q2).

## Đọc theo thứ tự

| # | Tài liệu | Trả lời câu hỏi |
|---|---|---|
| 1 | [CH01 — Phạm vi, kênh và mở khóa](CH01-Scope-Channels.md) | Có kênh nào, phase nào, ai được đọc/gửi, khác nhau theo tuổi và khu vực ra sao |
| 2 | [CH02 — Giao diện và nội dung](CH02-UI-Content.md) | Chat nằm đâu trên màn, từng phần tử, trạng thái, câu chữ, luồng thao tác, bàn phím màn ngang |
| 3 | [CH03 — An toàn và kiểm duyệt](CH03-Safety-Moderation.md) | Lọc, giới hạn tốc độ, báo cáo, chặn, cấm chat, quyền quản trị liên minh, trẻ em, lưu trữ, pháp lý |
| 4 | [CH04 — Backend xử lý bên trong](CH04-Backend.md) | Schema, endpoint, đường đi một tin, Realtime, phân trang, chưa đọc, thông báo, mã lỗi, vận hành |
| 5 | [CH05 — Hiệu năng, trợ năng, kiểm thử](CH05-Perf-A11y-QA.md) | Ngân sách, trợ năng, analytics không chứa nội dung, ca kiểm thử, gate bật cờ |
| — | [Wireframe](wireframes/README.md) | 12 khung 1920 × 1080 cùng quy ước với [06-UX-UI](../06-UX-UI/wireframes/README.md) |

## Năm nguyên tắc

1. **Chat phục vụ hợp tác, không phải mạng xã hội.** Liên minh cần phối hợp boss, trợ giúp, dự án; vì vậy chỉ có kênh liên minh. Kênh rộng hơn chỉ mở khi đã đo được tải và năng lực kiểm duyệt (D16.50).
2. **An toàn mặc định.** Lọc bật sẵn; số điện thoại, liên kết, tài khoản ngoài game bị chặn cứng (bảo vệ trẻ em, chống lừa đảo và mua bán ngoài game D17.27). Không tự cấm vĩnh viễn chỉ vì từ khóa (D16.48).
3. **Máy chủ quyết định.** Client chỉ kiểm sơ bộ để phản hồi nhanh; quyền, lọc, giới hạn tốc độ và cấm chat đều kiểm ở server (D23.07).
4. **Không làm phiền.** Không thông báo đẩy cho từng tin (D16.40), âm tắt mặc định (D22.29), không chấm đỏ cho tin thường; chỉ nhắc khi có người gọi tên bạn.
5. **Rẻ và nhẹ.** Realtime chỉ khi bảng chat đang mở (D23.31), danh sách ảo hóa (D21.44), lịch sử phân trang (D23.30).

## Câu hỏi mở cần chốt

| Mã | Câu hỏi | Đề xuất của bộ này |
|---|---|---|
| Q1 | Có tin riêng (người với người) không, và khi nào? | Không ở alpha. Nếu có thì P4, chỉ giữa thành viên cùng liên minh, tắt cho dưới 18 tuổi ở `vn` ([CH01 §2](CH01-Scope-Channels.md#2-kênh-không-có-trong-alpha)) |
| Q2 | Tin chat của người chơi `vn` phải lưu tại Việt Nam và giữ tối thiểu 24 tháng (Nghị định 53/2022) hay chỉ 30 ngày (D23.38)? | Cần luật sư. Thiết kế sẵn hai lớp: người chơi xem 30 ngày; bản lưu trữ pháp lý tách riêng, chỉ đội pháp lý truy cập ([CH03 §8](CH03-Safety-Moderation.md#8-lưu-trữ-dữ-liệu-cá-nhân-và-khu-vực)) |
| Q3 | Liên minh có được trộn người chơi `vn` và `global` không? | Không trộn: liên minh gắn một hồ sơ khu vực, để chat của người `vn` nằm trọn ở CSDL Việt Nam. Cần đối chiếu D16 ([CH01 §5](CH01-Scope-Channels.md#5-khu-vực-và-dữ-liệu)) |
| Q4 | Người dưới 16 ở `vn` có được gõ tự do nếu phụ huynh cho phép? | Mặc định chỉ tin nhắn nhanh; phụ huynh bật được trong bước xác nhận phụ huynh. Cần luật sư |
| Q5 | Kênh thế giới/khu vực ở P4? | Để quyết định riêng sau alpha, kèm điều kiện tiên quyết ở [CH01 §2](CH01-Scope-Channels.md#2-kênh-không-có-trong-alpha) |

## Mã mới bộ này thêm

- **Màn [Mới]:** `chat_panel`, `chat_message_menu`, `chat_report`, `chat_mute_member`, `chat_rules`, `chat_blocklist`; tab `alliance?tab=chat`, tab `settings?tab=chat`. Khi duyệt, thêm vào `ui_screens.json`, `screen_actions.json`.
- **Endpoint:** `chat.*` ([CH04 §3](CH04-Backend.md#3-endpoint)).
- **Mã lỗi:** `CHAT_*` ([CH04 §7](CH04-Backend.md#7-mã-lỗi-mới)). Khi duyệt, thêm vào `error_catalog.json`.
- **Cờ tính năng:** `chat.alliance`, `chat.free_text`, `chat.push_mention` ([CH01 §6](CH01-Scope-Channels.md#6-cờ-tính-năng)).
