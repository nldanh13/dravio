# CH05 — Hiệu năng, trợ năng, analytics và kiểm thử

**Thuộc [khung chat](README.md).** Bổ sung cho [UX07](../06-UX-UI/UX07-Accessibility-QA.md) và [D21 chi tiết](../03-Tech/D21-Interface-Detail.md).

---

## 1. Ngân sách hiệu năng

Đo trên máy tham chiếu thấp của D21-Detail (tier thấp).

| Chỉ số | Mục tiêu | Cách làm |
|---|---|---|
| Mở panel (có bộ nhớ đệm) | ≤ 200 ms tới khi thấy tin | Prefab panel nạp sẵn khi vào đảo nếu đủ điều kiện chat; dữ liệu cũ hiện ngay, trang mới chèn sau |
| Mở panel (lần đầu trong phiên) | ≤ 800 ms p90 trên 4G | 1 RPC lịch sử ≤ 20 KB nén |
| Gửi → thấy "✓" | ≤ 500 ms p90 trên 4G | [CH04 §4](CH04-Backend.md#4-xử-lý-chatsend-từng-bước): p95 máy chủ ≤ 150 ms |
| Gửi → người khác thấy | ≤ 1 giây p90 | Broadcast |
| Thời gian khung khi có tin mới | ≤ 2 ms thêm trên khung đó | Chỉ dựng lại 1 dòng; không rebuild cả canvas (canvas riêng cho danh sách) |
| Cấp phát bộ nhớ mỗi tin | ≤ 2 KB sau khởi động, 0 GC spike thấy được | Pool dòng (D21.44), parse JSON không tạo object trung gian |
| Số dòng UI tồn tại | Số dòng nhìn thấy + 4 | Danh sách ảo hóa, chiều cao dòng đo trước và đệm |
| Tin giữ trong bộ nhớ | 200 mỗi kênh | Cuộn lên quá thì bỏ phần dưới, tải lại khi cần |
| Topic Realtime cùng lúc | ≤ 3 (inbox, tab đang mở, tab vừa rời 30 giây) | CH04 §5.1 |
| Danh sách bạn bè 100 người | Tải ≤ 8 KB, dựng ≤ 100 ms | Ảo hóa, ảnh avatar từ atlas mẫu thủ lĩnh, không tải ảnh người dùng |
| Pin/mạng khi panel đóng | Không có WebSocket chat | CH.33 |
| Font | Dùng font chính và font dự phòng D21.46; sprite atlas biểu cảm 1 tấm ≤ 256 KB | Không thêm font emoji |

## 2. Trợ năng

| Mục | Yêu cầu |
|---|---|
| Cỡ chữ | Phóng 100/125/150/200% áp cho thân tin, tên, giờ. Ở 200% panel vẫn 440 dp, tin xuống dòng; thanh nhập cao lên tối đa 2 dòng |
| Tương phản | Dùng token UX05. Chữ phụ (giờ, dòng hệ thống) `color.text.tertiary` 4,85:1 trên panel; tin của bạn nền `#2F4A5C` với chữ chính ≥ 7:1 (kiểm bằng script UX07 §4 khi duyệt) |
| Không chỉ dựa vào màu | Tin nhắc bạn: nền + vạch trái + huy hiệu "@"; tin lỗi: biểu tượng ⚠ + chữ; vai trò: chip có chữ |
| Vùng chạm | Mọi nút ≥ 48 dp; ô tin nhắn nhanh 44 dp cao trong lưới nhưng vùng chạm 48 dp (đệm) |
| Giữ để mở menu | Có cách thay thế: chạm tên/avatar cũng mở menu (người khó giữ lâu) |
| Đọc màn hình | Nếu dự án bật module trợ năng của Unity cho Android, mỗi tin đọc theo thứ tự "Tên, vai trò, giờ, nội dung"; tin bị ẩn đọc đúng câu thay thế. Không bắt buộc ở alpha, ghi lại để không chặn đường |
| Giảm chuyển động | Theo UX05 §1.7 |
| Tương phản cao | Viền 2 dp quanh mỗi bong bóng tin |

## 3. Analytics

Theo [KPI_ANALYTICS](../03-Tech/KPI_ANALYTICS.md): **không gửi nội dung tin, tên người khác, UID người khác**. Tên sự kiện theo mã phần tử UX08.

| Sự kiện | Thuộc tính |
|---|---|
| `chat_panel_open` | `source` (hud, mention_card, alliance, social, push), `tab`, `unread_bucket` (0, 1–9, 10–49, 50+) |
| `chat_tab_view` | `tab` (world, alliance, inbox, system), `seconds_bucket` |
| `chat_world_room_switch` | — |
| `chat_send` | `channel_type` (world, alliance, group, dm), `kind` (text, quick), `len_bucket` (1–20, 21–80, 81–200), `has_reply`, `mentions_n`, `latency_ms` |
| `chat_send_rejected` | `code` (mã lỗi), `category` nếu là `CHAT_BLOCKED_CONTENT` |
| `chat_report` | `reason`, `with_block` |
| `chat_block` / `chat_unblock` | — |
| `chat_mod_action` | `action` (hide, mute_1h, mute_24h, pin) |
| `chat_rules_ack` | `version` |
| `chat_setting_change` | `key`, `value` |

Chỉ số theo dõi trên dashboard: tỷ lệ người trong liên minh gửi ≥ 1 tin/tuần; tin/người hoạt động/ngày; tỷ lệ tin bị từ chối theo mã; tỷ lệ tin bị báo cáo; thời gian xử lý báo cáo P1; số hình phạt/1.000 người; giữ chân D7 của người có chat so với không (chỉ quan sát, không kết luận nhân quả).

## 4. Ca kiểm thử

### 4.1 Chức năng
| # | Ca | Kỳ vọng |
|---|---|---|
| T01 | Chưa vào liên minh | Không có nút 💬, không có tab Trò chuyện |
| T02 | Lần đầu mở | `chat_rules` hiện; chưa đồng ý thì `chat.send` trả `CHAT_RULES_NOT_ACCEPTED` |
| T03 | Gửi tin thường | Hiện "Đang gửi" → "✓"; người khác thấy trong ≤ 1 giây |
| T04 | Thử lại khi mất mạng | Cùng `request_id`, chỉ một tin trên máy chủ |
| T05 | Gửi số điện thoại dạng "0 9 1 2…", "không chín một hai…", "+84…" | Bị chặn `pii`, không có hàng trong `chat_messages` |
| T06 | Gửi liên kết `bit.ly/…`, `abc . com` | Bị chặn `pii` |
| T07 | Từ thô tục nhẹ có dấu cách, leetspeak | Bị che `***` với người bật lọc; người tắt lọc (≥ 18) thấy bản gốc |
| T08 | Từ nhóm `staff` ("admin Wings to Light") | Bị chặn |
| T09 | Gửi 7 tin trong 30 giây | Tin 7 bị `CHAT_RATE_LIMIT`, nút Gửi đếm ngược |
| T10 | Vượt cửa sổ ngắn 3 lần trong 10 phút | Tự cấm 10 phút, `muted_bar` hiện lý do "spam (tự động)" |
| T11 | Báo cáo kèm chặn | Báo cáo có `context` 21 tin; tin người đó biến mất ở máy người báo |
| T12 | 3 người khác nhau báo một tin trong 1 giờ | Tin hiện "đang được xem xét" với mọi người |
| T13 | Phó ẩn tin của Trưởng | `CHAT_MOD_TARGET_ROLE` |
| T14 | Phó cấm chat thành viên 1 giờ | Thành viên thấy `muted_bar`; vẫn giúp được; hết giờ tự mở |
| T15 | Xóa tin của mình sau 2 phút | `CHAT_DELETE_WINDOW_PASSED` |
| T16 | Người mới gia nhập | Chỉ thấy 50 tin gần nhất trước lúc vào |
| T17 | Rời liên minh trong lúc panel mở | Panel đóng; client cũ không nhận thêm tin (epoch tăng) |
| T18 | Hai thiết bị cùng tài khoản | Thiết bị cũ bị `session.takeover` (D23) đóng kênh |
| T19 | Tin nhanh với người chơi đổi ngôn ngữ | Người nhận thấy câu theo ngôn ngữ của mình |
| T21 | Nhà chính 5 mở tab Thế giới | Đọc được; thanh nhập khóa với câu "từ Nhà chính 6" |
| T22 | Phòng 100 người, người thứ 101 vào | Tự xếp phòng khác hoặc mở phòng mới |
| T23 | 41 tin trong một phút ở một phòng | Tin 41 `CHAT_ROOM_BUSY` |
| T24 | Tin riêng tới người không phải bạn qua API | `CHAT_DM_NOT_ALLOWED` |
| T25 | Hủy kết bạn khi đang mở hội thoại riêng | Thanh nhập đổi sang "không còn là bạn bè", hội thoại chỉ đọc |
| T26 | Tin nhóm 20 người | Mọi người nhận qua `inbox`, `unread_count` đúng, máy chủ ≤ 250 ms |
| T27 | Người bị chặn ở trong cùng nhóm gửi tin | Người chặn không thấy, không tăng chưa đọc |
| T28 | Tin Hệ thống "Vào nhóm" khi nhóm đã đầy | `GROUP_FULL`, thẻ đổi sang "Nhóm đã đầy" |
| T29 | Đăng thông báo vận hành chưa có người duyệt | Không đăng |
| T20 | Bàn phím ngang trên 3 máy có bàn phím khác nhau (Gboard, Samsung, SwiftKey) | Thanh nhập không bị bàn phím che; fallback đúng khi không đọc được vùng |

### 4.2 Tuổi và khu vực
| # | Ca | Kỳ vọng |
|---|---|---|
| T30 | `vn` < 16 không có phụ huynh bật | Không có ô gõ; `kind=text` trả `CHAT_FREE_TEXT_RESTRICTED`; tin nhanh gửi được |
| T31 | `global` 16 tuổi cố tắt lọc qua API | `CHAT_SETTING_LOCKED` |
| T32 | Tài khoản dưới 18 cố vào topic `std` | RLS từ chối |
| T33 | `vn` < 18 chạm 60 phút trong lúc gõ | `PLAYTIME_LIMIT`, đăng xuất mềm |
| T34 | Người `global` xin vào liên minh `vn` | Bị từ chối theo CH.07 |
| T35 | `vn` < 16 là Trưởng | Không có mục quản trị chat trong menu |
| T36 | `vn` < 16 | Tab Thế giới ẩn; không có nhóm, tin riêng; vẫn có bạn bè cùng liên minh |
| T37 | 15 tuổi `global` gửi từ thô tục nhẹ ở Thế giới | Bị chặn cứng (không chỉ che) |
| T38 | Người dưới 18 cố vào `inbox` của người khác | RLS từ chối |

### 4.3 Bảo mật và tải
| # | Ca | Kỳ vọng |
|---|---|---|
| T40 | Client gọi `realtime.send` hoặc broadcast trực tiếp vào topic | Bị từ chối (không có policy insert) |
| T41 | Người ngoài liên minh đoán topic | RLS từ chối |
| T42 | Gọi `chat_history` kênh khác | `CHAT_NOT_MEMBER` |
| T43 | Payload 10 KB, ký tự RLO, chuỗi zalgo | Bị cắt/chuẩn hóa, không vỡ giao diện |
| T44 | Tải: 50 liên minh × 30 người, mỗi liên minh 10 tin/phút trong 30 phút trên staging | Gửi p95 ≤ 150 ms máy chủ; không lỗi Realtime; CPU CSDL < 50% |
| T45 | 30 người vào kênh cùng lúc sau `rekey` | Không vượt giới hạn vào kênh/giây; client có độ trễ ngẫu nhiên 0–2 giây trước khi vào lại |
| T46 | Xóa partition quá 30 ngày | Tin trong báo cáo mở vẫn xem được qua `context` |

## 5. Gate bật cờ

**P3a** (bạn bè, Hệ thống, Liên minh, Tin riêng, Nhóm) bật cho một khu vực khi đủ:

1. Liên minh (D16) đã bật ổn định ở khu vực đó (D16.50).
2. Pass T01–T46 trên staging; T44 đạt ngưỡng.
3. Danh sách từ vi/en ≥ phiên bản 1 đã qua người đọc lại; bộ kiểm thử lọc gồm ≥ 300 câu dương tính và ≥ 300 câu bình thường, tỷ lệ chặn nhầm câu bình thường < 1%.
4. Bảng điều khiển kiểm duyệt dùng được và có ít nhất một người trực đọc hàng đợi mỗi ngày.
5. Chính sách riêng tư và Điều khoản đã cập nhật mục chat; quy tắc trò chuyện được duyệt.
6. Riêng `region:vn`: có giấy phép G1; luật sư đã trả lời Q4 và duyệt câu chữ lưu trữ 24 tháng; dịch vụ chat và lưu trữ `vn` đặt tại Việt Nam đã chạy (CH04 §9).
8. Lưu trữ 24 tháng: ghi đủ cả tin bị chặn, ẩn, xóa; thử xuất một tháng ra Storage và tìm lại được; `legal_search` từ chối khi thiếu số văn bản.
7. Công tắc khẩn cấp (`chat.free_text`, `chat.slow_mode`) đã thử trên staging.

**P3b** (kênh Thế giới) bật thêm khi:

1. P3a chạy ổn định 4 tuần: báo cáo P1 xử lý trong 24 giờ ≥ 95%; tỷ lệ tin bị báo cáo < 0,5%.
2. Tải thử kênh Thế giới: 5 phòng × 100 người nghe × 40 tin/phút trong 30 phút trên staging gói Pro; tin giao/giây ≤ 60% giới hạn gói.
3. Có ca trực xem phòng giờ cao điểm tuần đầu (CH03 §6.2).
4. Gói Supabase và giới hạn Realtime đủ cho dự báo người chơi đồng thời ([CH04 §10](CH04-Backend.md#10-dung-lượng-và-chi-phí)).

## 6. Checklist duyệt khi dựng (thêm vào UX07)

- [ ] Mọi chuỗi qua khóa bản địa hóa `ui.chat_*`, `chat.quick.*`; ô chữ chịu dài hơn 30%.
- [ ] Không có nút chết: nút 💬 ẩn khi chưa đủ điều kiện.
- [ ] Mọi trạng thái ở CH02 §5 có trên thiết bị thật.
- [ ] Panel không che nút "Việc cần làm" và thanh thợ khi đóng; khi mở thì chạm đảo phía phải đóng panel.
- [ ] Back Android: đóng menu tin → đóng bàn phím → đóng panel (đúng thứ tự lớp UX01 §3.1).
- [ ] Không phát âm hay rung cho tin thường.
- [ ] Không gửi nội dung tin vào log, analytics, crash report.
