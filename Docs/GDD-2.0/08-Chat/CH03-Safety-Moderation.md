# CH03 — An toàn và kiểm duyệt

**Thuộc [khung chat](README.md).** Cụ thể hóa D16.13–14, D16.48 và [SUPPORT_COMMUNITY §4](../04-Business-LiveOps/SUPPORT_COMMUNITY.md). Mọi kiểm tra ở đây chạy **trên máy chủ**; client chỉ lặp lại phần rẻ để phản hồi nhanh.

---

## 1. Các lớp bảo vệ

| Lớp | Ở đâu | Chặn gì |
|---|---|---|
| 1. Quyền | `chat.send` | Không phải thành viên, chưa đồng ý quy tắc, bị cấm chat, dưới 16 gõ tự do, hết giờ chơi |
| 2. Giới hạn tốc độ | `chat.send` | Spam, bão tin (§3) |
| 3. Chuẩn hóa văn bản | `chat.send` | Né lọc bằng dấu, ký tự lạ, giãn chữ (§2.1) |
| 4. Chặn cứng | `chat.send` | Thông tin cá nhân, liên kết, từ cấm nặng: **không lưu, không phát**, báo lại người gửi |
| 5. Che | `chat.send` | Từ thô tục nhẹ: lưu bản gốc, đánh dấu vị trí che; người xem có lọc thấy `***` |
| 6. Báo cáo của người chơi | `chat.report` | Những gì bộ lọc bỏ sót (§4) |
| 7. Quản trị liên minh, chủ nhóm | `chat.mod_*`, `group.*` | Ẩn tin, cấm chat trong liên minh, loại khỏi nhóm (§6) |
| 8. Đội kiểm duyệt | Bảng điều khiển ops | Cảnh báo, cấm chat toàn game, đổi tên, khóa tài khoản (§5) |

## 2. Bộ lọc

### 2.1 Chuẩn hóa trước khi so
1. Unicode NFKC; bỏ ký tự điều khiển, ký tự độ rộng 0, ký tự hai chiều (RLO…).
2. Bản so khớp: chữ thường; bỏ dấu tiếng Việt (`đ` → `d`); thay leetspeak phổ biến (`0→o, 1→i, 3→e, 4→a, 5→s, 7→t, @→a, $→s`); gộp ký tự lặp > 2 lần (`nguuuu` → `nguu`); bỏ dấu câu và khoảng trắng chen giữa chữ (`đ.m`, `d m`).
3. Bản lưu và hiển thị giữ nguyên chữ người gõ (sau bước 1), chỉ dùng bản so khớp để tìm vị trí.
4. Emoji Unicode bị lược khi gửi (CH.04); nếu tin chỉ còn khoảng trắng thì từ chối `CHAT_EMPTY`.

### 2.2 Danh sách từ
Bảng `ops.chat_terms` (CH04 §2), có phiên bản, sửa không cần cập nhật app. Mỗi mục có `lang` (vi, en), `category`, `action`, `match` (`word` khớp cả từ, `sub` khớp chuỗi con trong bản đã bỏ khoảng trắng).

| Nhóm | Hành động | Ví dụ loại (không liệt kê từ trong tài liệu) |
|---|---|---|
| `hard` | Chặn cứng | Lăng mạ chủng tộc, tôn giáo, giới; nội dung tình dục với trẻ em; kêu gọi bạo lực |
| `soft` | Che | Chửi thề thông dụng |
| `scam` | Chặn cứng | "bán acc", "nạp hộ", "kim cương giá rẻ", "cày thuê", tên ví điện tử đi kèm số |
| `staff` | Chặn cứng | Mạo danh: "admin", "GM", "nhân viên Wings to Light", "hỗ trợ chính thức" (ToS mục 5) |
| `watch` | Cho qua, ghi điểm | Từ dễ hiểu nhầm; đủ điểm thì đẩy vào hàng đợi xem (không tự phạt) |

Tên thủ lĩnh và tên liên minh dùng chung bộ lọc (SUPPORT_COMMUNITY §4).

### 2.3 Thông tin cá nhân và liên kết (chặn cứng)
Chạy trên bản so khớp đã bỏ khoảng trắng và dấu chấm:

| Mẫu | Quy tắc |
|---|---|
| Số điện thoại Việt Nam | `(\+?84|0)(3|5|7|8|9)\d{8}` sau khi đổi chữ số viết bằng chữ ("không chín…") sang số |
| Chuỗi số dài | ≥ 9 chữ số liên tiếp (tài khoản ngân hàng, CCCD) |
| Email | `\S+@\S+\.\S+` (sau khi đổi "a còng", "chấm" thành ký tự) |
| Liên kết, tên miền | `https?://`, `www.`, `\w+\.(com|vn|net|me|gg|io|xyz|app|link)\b`, `bit.ly`… |
| Tài khoản ngoài game | "zalo", "fb", "facebook", "tele", "telegram", "discord", "tiktok", "ig" đi cùng chuỗi số hoặc @tên |

Người gửi thấy "⚠ Không gửi: có số điện thoại hoặc liên kết". **Không** ghi bản gốc vào bảng tin người chơi thấy; bản gốc chỉ vào lưu trữ 24 tháng (CH.23) với sự kiện `blocked`. Ghi thêm một dòng thống kê `chat_filter_hits(uid, category, at)` để phát hiện người cố lách (≥ 5 lần/ngày → tự cấm chat 1 giờ, §5).

### 2.4 Giới hạn
- Dài ≤ 200 ký tự (đếm grapheme), ≤ 3 dòng hiển thị trên panel 440 dp ở cỡ chữ 100%.
- Tối đa 3 `@tên` mỗi tin. `@liênminh` (gọi tất cả) chỉ Trưởng/Phó, 3 lần/ngày.
- Chữ in hoa > 70% và dài > 20 ký tự: tự hạ về chữ thường trước khi lưu.

**CH.20** Bộ lọc là danh sách + biểu thức, chạy trong Edge Function, < 5 ms mỗi tin. Không gọi dịch vụ AI kiểm duyệt bên ngoài ở P3, vì gửi nội dung người chơi ra nước ngoài đụng chạm dữ liệu khu vực (§8) và tốn chi phí. Kênh Thế giới là ứng viên đầu tiên nếu P4 thêm lớp phân loại tự động; khi đó chỉ dùng nhà cung cấp đặt trong khu vực dữ liệu cho phép.

## 3. Giới hạn tốc độ

Kiểm ở `chat.send` bằng chỉ mục `(sender_uid, created_at)` trên bảng tin cộng bảng đếm ngắn (CH04 §2.4). Số là baseline, chỉnh qua cấu hình.

| Luật | Giá trị | Khi vượt |
|---|---|---|
| Khoảng cách tối thiểu giữa hai tin | 1,5 giây | `CHAT_RATE_LIMIT`, `retry_after_ms` |
| Cửa sổ ngắn | ≤ 6 tin / 30 giây | `CHAT_RATE_LIMIT` |
| Cửa sổ dài | ≤ 60 tin / 10 phút | `CHAT_RATE_LIMIT` |
| Trùng lặp | Cùng nội dung (bản so khớp) ≥ 3 lần / 60 giây | `CHAT_DUPLICATE` |
| Thành viên mới (< 24 giờ trong liên minh) | 1 tin / 5 giây, ≤ 20 tin / 10 phút | `CHAT_RATE_LIMIT` |
| Chế độ chậm (`chat.slow_mode`) | 1 tin / 10 giây | `CHAT_RATE_LIMIT` |
| Vượt cửa sổ ngắn 3 lần trong 10 phút | — | Tự cấm chat 10 phút, lý do "spam (tự động)" |
| Báo cáo | ≤ 10 báo cáo / giờ / người báo | `CHAT_REPORT_LIMIT` |
| Chặn | ≤ 200 người trong danh sách | `CHAT_BLOCK_LIMIT` |

Theo kênh (áp **thêm** vào các luật chung ở trên):

| Kênh | Luật | Giá trị |
|---|---|---|
| Thế giới | Khoảng cách tối thiểu | 10 giây (30 giây khi `chat.slow_mode`) |
| Thế giới | Mỗi người | ≤ 30 tin / 10 phút; ≤ 200 tin / ngày |
| Thế giới | Mỗi phòng | ≤ 40 tin / phút tổng → `CHAT_ROOM_BUSY` |
| Thế giới | Đổi phòng | ≤ 5 lần / 10 phút (chống né chế độ chậm) |
| Thế giới | Thẻ tuyển | 1 thẻ / liên minh / phòng / 6 giờ |
| Liên minh, Nhóm | Như bảng chung | — |
| Tin riêng | Khoảng cách tối thiểu | 1 giây |
| Tin riêng | Mở hội thoại mới | ≤ 20 người khác nhau / ngày (chống nhắn rải) |
| Bạn bè | Lời mời | ≤ 30 / ngày, ≤ 20 đang chờ (CH06 F.03) |

Client giữ cùng bảng số (từ cấu hình) để khóa nút Gửi trước, tránh gọi thừa; máy chủ vẫn là nơi quyết định.

## 4. Báo cáo

- Mỗi báo cáo lưu: người báo, tin, người bị báo cáo, lý do, ghi chú, **ảnh chụp ngữ cảnh** (10 tin trước, 10 tin sau trong cùng kênh, bản gốc chưa che) chụp tại thời điểm báo cáo. Ảnh chụp giữ lại ngay cả khi tin gốc bị xóa hoặc hết hạn 30 ngày, tới khi báo cáo đóng + 30 ngày (D23.38 "report 30 ngày").
- Một người báo một tin một lần. Báo nhiều tin của cùng người thì gom thành một **hồ sơ** theo người bị báo cáo (SUPPORT_COMMUNITY §4).
- **Tự ẩn tạm** (CH.21): tin bị ≥ 3 người khác nhau báo trong 1 giờ, mỗi người có tài khoản ≥ 7 ngày tuổi và đã liên kết, thì ẩn tạm với mọi người ("đang được xem xét") cho tới khi đội kiểm duyệt quyết. Không phạt người gửi chỉ vì bị tự ẩn. Người gửi không bị lộ ai báo.
- **Ưu tiên hàng đợi:**

| Mức | Lý do | Mục tiêu xử lý |
|---|---|---|
| P0 | Đe dọa, tự gây hại; nội dung tình dục liên quan trẻ em | Ngay khi ca trực đọc; quy trình chuyển cơ quan chức năng theo luật sư soạn |
| P1 | Quấy rối, lừa đảo, thông tin cá nhân | ≤ 24 giờ (SUPPORT_COMMUNITY §4) |
| P2 | Spam, khác | ≤ 72 giờ |

- Người báo nhận thư hệ thống (mailbox) khi có kết quả: "Báo cáo của bạn về một tin nhắn đã được xử lý." Không nói hình phạt cụ thể.
- Báo cáo sai có chủ đích nhiều lần (≥ 5 báo cáo bị bác trong 7 ngày) → trọng số báo cáo của người đó về 0 trong tự ẩn.

## 5. Hình phạt

Thang theo SUPPORT_COMMUNITY §4, ghi `game.chat_sanctions`, mọi lần ghi có `reason_code`, người ra quyết định và nhật ký `ops.audit_events`.

| Bậc | Hình phạt | Ai ra | Ghi chú |
|---|---|---|---|
| Tự động | Cấm chat 10 phút (spam) hoặc 1 giờ (cố gửi thông tin cá nhân ≥ 5 lần/ngày) | Máy chủ | Không tính vào thang bậc, không tự leo thang lên khóa (D16.48) |
| 1 | Cảnh báo | Đội kiểm duyệt | Thư hệ thống kèm điều khoản vi phạm |
| 2 | Cấm chat 1 ngày | Đội kiểm duyệt | |
| 3 | Cấm chat 7 ngày | Đội kiểm duyệt | |
| 4 | Cấm chat 30 ngày | Đội kiểm duyệt | |
| 5 | Đổi tên bắt buộc | Đội kiểm duyệt | Khi tên vi phạm |
| 6 | Khóa tài khoản | Đội kiểm duyệt, hai người duyệt | Theo ToS; P0 có thể nhảy thẳng |

- Bậc giảm 1 sau mỗi 90 ngày sạch.
- Bị cấm chat: vẫn đọc, vẫn dùng Trợ giúp, boss, dự án; **không** mất tài nguyên, không bị loại khỏi liên minh.
- **Khiếu nại:** từ `muted_bar` hoặc Cài đặt › Trò chuyện › Lịch sử bị xử lý → form hỗ trợ có sẵn `sanction_id`. Người khác (không phải người ra quyết định) xem lại trong 72 giờ. Kết quả gửi qua mailbox.

## 6. Quản trị liên minh

| Quyền | Trưởng | Phó | Điều phối | Thành viên |
|---|---|---|---|---|
| Ẩn tin của vai trò thấp hơn | Có | Có | Không | Không |
| Bỏ ẩn | Có (mọi tin) | Chỉ tin mình ẩn, trong 5 giây | Không | Không |
| Cấm chat trong liên minh 1 giờ / 24 giờ | Có | Có | Không | Không |
| Gỡ cấm chat liên minh | Có | Chỉ lệnh của mình | Không | Không |
| Ghim tin (1 tin) | Có | Có | Không | Không |
| `@liênminh` | Có | Có | Không | Không |
| Xem báo cáo, xem tin đã bị đội kiểm duyệt ẩn | Không | Không | Không | Không |

- Mỗi thao tác quản trị ghi **nhật ký liên minh** (ai, gì, lúc nào, lý do) mà Trưởng và Phó xem được, giữ 30 ngày. Thành viên bị xử lý thấy lý do.
- Phó cấm chat tối đa 5 lượt/ngày; vượt thì cần Trưởng.
- Lạm quyền quản trị: thành viên báo cáo bằng lý do "Khác" trên dòng hệ thống "X đã bị cấm chat" → đội kiểm duyệt xem nhật ký liên minh.
- **CH.22** Tài khoản `vn` dưới 16 tuổi không có quyền quản trị chat dù giữ vai trò Trưởng/Phó (các quyền khác của D16.06 giữ nguyên).

### 6.1 Quản trị nhóm
Chủ nhóm và Quản trị: ẩn tin trong nhóm, loại thành viên (không có cấm chat có thời hạn; nhóm nhỏ thì loại là đủ). Mỗi thao tác hiện dòng hệ thống trong nhóm ("Minh Khoa đã loại Tuấn"). Không có nhật ký riêng.

### 6.2 Kênh Thế giới
- Không có quản trị là người chơi. Chỉ đội kiểm duyệt và máy chủ.
- **Tự ẩn tạm** ở Thế giới với ngưỡng 3 báo cáo trong 15 phút (thay vì 1 giờ), cùng điều kiện người báo như §4.
- Tài khoản bị tự cấm chat ≥ 2 lần trong 7 ngày thì mất quyền gửi ở Thế giới 7 ngày (vẫn chat liên minh, nhóm, bạn bè).
- Tài khoản spam ở Thế giới bị **cấm ngầm** (shadow-mute): vẫn thấy tin mình gửi thành công, người khác không thấy. Chi tiết: [G3.04](../05-Production/P3-IAP-GUARDRAILS-V1.md#g304-cấm-ngầm-ở-kênh-thế-giới).
- Bảng điều khiển có chế độ "xem phòng" (đọc trực tiếp một phòng) cho ca trực trong giờ cao điểm 19:00–23:00 giờ Việt Nam ở tuần đầu bật.

### 6.3 Tin riêng và nhóm: quyền riêng tư
Đội kiểm duyệt **không** đọc tự do tin riêng và tin nhóm. Chỉ xem được đoạn nằm trong ảnh chụp ngữ cảnh của một báo cáo (21 tin quanh tin bị báo cáo). Điều này ghi vào Chính sách riêng tư. Yêu cầu của cơ quan có thẩm quyền đi qua quy trình pháp lý, không qua bảng điều khiển.

## 7. Chặn

- Một chiều, không báo cho người bị chặn. Có hiệu lực ở mọi kênh, qua mọi liên minh, cho tới khi bỏ chặn.
- Người bị chặn: tin của họ **không hiện** với người chặn (không để dòng giữ chỗ, để không tò mò mở ra); `@` họ gửi tới người chặn không tạo thẻ nhắc hay thông báo đẩy.
- Lọc ở **máy chủ** khi trả lịch sử; với tin Realtime, client lọc theo danh sách chặn đã tải lúc mở panel (danh sách ≤ 200 nên rẻ).
- Chặn không ảnh hưởng gameplay liên minh (vẫn giúp, vẫn cùng đánh boss).

## 8. Lưu trữ, dữ liệu cá nhân và khu vực

| Dữ liệu | Giữ bao lâu | Ai xem | Nguồn |
|---|---|---|---|
| Tin liên minh, nhóm, riêng, hệ thống | 30 ngày, sau đó xóa theo partition | Thành viên hiện tại (tối đa 50 tin trước khi họ vào); tin riêng: hai người | D23.38 |
| Tin kênh Thế giới | 7 ngày | Người trong phòng (chỉ 200 tin cuối) | CH01 §1 |
| Quan hệ bạn bè, nhóm, quyền riêng tư | Tới khi xóa quan hệ hoặc xóa tài khoản | Người liên quan | CH06 |
| Lời mời kết bạn đã xử lý | 30 ngày | Hệ thống (chống gửi lại) | CH06 F.06 |
| Ảnh chụp ngữ cảnh báo cáo | Tới khi đóng báo cáo + 30 ngày | Đội kiểm duyệt | D23.38 |
| Hình phạt | Suốt vòng đời tài khoản (cần cho thang bậc) | Người bị phạt, đội kiểm duyệt | SUPPORT_COMMUNITY |
| Lần bị lọc chặn cứng (`chat_filter_hits`) | 14 ngày, không có nội dung | Hệ thống | D23.38 "log thô 14 ngày" |
| Nhật ký liên minh | 30 ngày | Trưởng, Phó | CH03 §6 |
| **Lưu trữ chat** (mọi kênh, gồm cả tin đã ẩn, đã xóa trong 2 phút và tin bị chặn cứng) | **24 tháng** kể từ khi gửi | Chỉ vai trò pháp lý, khi có yêu cầu hợp lệ; người chơi không thấy | Người dùng chốt 2026-12-06 (Q2), NĐ 53/2022 |
| Quan hệ bạn bè, nhóm đã kết thúc | 24 tháng kể từ khi kết thúc, trong lưu trữ | Chỉ vai trò pháp lý | NĐ 53/2022 (dữ liệu quan hệ) |

- **Phân tích:** không gửi nội dung tin vào analytics (KPI_ANALYTICS §2). Chỉ gửi sự kiện đếm ([CH05 §3](CH05-Perf-A11y-QA.md#3-analytics)).
- **Xuất dữ liệu** (`account.export`, Luật 91/2025): gồm tin **của chính người đó** còn trong hạn, danh sách bạn bè (tên hiển thị), nhóm đang tham gia, danh sách chặn, cài đặt quyền riêng tư, lịch sử hình phạt. Không gồm tin người khác.
- **Xóa tài khoản:** trong game, thân các tin của người đó đổi thành rỗng và tên hiển thị "Người chơi đã rời" ngay. Bản trong **lưu trữ 24 tháng vẫn giữ tới hết hạn** rồi mới xóa, vì đây là nghĩa vụ lưu trữ; tin trong báo cáo mở cũng giữ tới khi đóng. Điều này ghi rõ trong [PRIVACY_POLICY_DRAFT](../04-Business-LiveOps/PRIVACY_POLICY_DRAFT.md) §6.
- **Q2 đã chốt (người dùng, 2026-12-06): lưu chat 24 tháng.** Căn cứ: doanh nghiệp trong nước (Wings to Light cần pháp nhân Việt Nam để có G1, LEGAL §1.2) thuộc diện phải lưu tại Việt Nam dữ liệu do người dùng tạo ra và dữ liệu quan hệ (nhóm, người tương tác), tối thiểu 24 tháng ([GV Lawyers](https://gvlawyers.com.vn/wp-content/uploads/2022/11/VN_Legal-alert-for-Decree-53-on-Cybersecurity.pdf), [PLO](https://plo.vn/3-loai-du-lieu-nguoi-dung-internet-phai-duoc-luu-tru-tai-viet-nam-post694901.html)).
  - **CH.23 Hai lớp.** *Lớp hiển thị* giữ như cũ: người chơi thấy 30 ngày (Thế giới 7 ngày), để danh sách nhẹ và đỡ lộ chuyện cũ. *Lớp lưu trữ* giữ **mọi** tin 24 tháng, chỉ vai trò pháp lý đọc được (CH04 §2.6).
  - **CH.24 Một luật cho mọi khu vực.** Áp 24 tháng cho cả `global` để chỉ có một đường dữ liệu và một câu trong chính sách riêng tư. Khác biệt duy nhất: lưu trữ của người chơi `vn` đặt tại Việt Nam (CH04 §9); của `global` ở Seoul.
  - Luật sư vẫn cần xác nhận câu chữ chính sách riêng tư và quy trình trả lời yêu cầu của cơ quan có thẩm quyền; thời hạn thì đã chốt.

## 9. Đối chiếu pháp lý

| Yêu cầu | Nguồn | Đáp ứng ở |
|---|---|---|
| Có hệ thống kỹ thuật quản lý nội dung trao đổi, chia sẻ trong trò chơi | NĐ 147/2024 Điều 39(1)(h) ([văn bản](https://hethongphapluat.com/decree-no-147-2024-nd-cp-dated-november-9-2024-on-management-provision-and-use-of-internet-services-and-cyber-information/dieu-39)) | §1–§6: lọc, báo cáo, đội kiểm duyệt, nhật ký |
| Biện pháp quản lý nội dung, thông tin tài khoản | Điều 39(1)(i) | Lọc tên, hình phạt, audit |
| Dưới 16 tuổi do cha mẹ đăng ký và giám sát nội dung | Điều 39(1)(đ) | CH01 §4: chỉ tin nhắn nhanh mặc định; phụ huynh bật gõ tự do (Q4) |
| Dưới 18 tuổi tối đa 60 phút/game/ngày | Điều 39(1)(e) | CH.05: chat tính vào giờ chơi, bị chặn khi `PLAYTIME_LIMIT` |
| Lưu dữ liệu người dùng tại Việt Nam, tối thiểu 24 tháng | NĐ 53/2022 | §8 (CH.23, CH.24), CH04 §2.6, §9 |
| Xem, sửa, xóa dữ liệu; báo sự cố 72 giờ | Luật 91/2025 | §8; sự cố lộ tin chat theo quy trình D23 |
| Cấm quấy rối, lừa đảo, mạo danh nhân viên | ToS dự thảo mục 4–5 | §2.2 nhóm `scam`, `staff` |
| Không thỏa thuận tiền ngoài game | D17.27 | §2.2 `scam`, §2.3 |

Tất cả ở trạng thái **cần luật sư xác nhận**, như LEGAL_COMPLIANCE.

## 10. Vận hành kiểm duyệt

- **Bảng điều khiển** (web nội bộ, P3, có thể dựng bằng Supabase Studio + view riêng ở alpha): hàng đợi theo mức; mở hồ sơ thấy ảnh chụp ngữ cảnh, lịch sử hình phạt, điểm `watch`; nút Bác · Ẩn tin · Cảnh báo · Cấm chat (1/7/30) · Đổi tên · Đề xuất khóa.
- **Quyền:** vai trò `moderator` chỉ đọc nội dung trong hồ sơ được giao; không tìm kiếm tự do theo nội dung. Mọi lần mở hồ sơ ghi `ops.audit_events`.
- **Ca trực:** khi bật chat cho alpha, tối thiểu một người đọc hàng đợi mỗi ngày (SUPPORT_COMMUNITY §4 "đọc báo cáo trong 24 giờ").
- **Công tắc khẩn cấp:** tắt `chat.free_text` theo khu vực trong < 1 phút (chỉ còn tin nhắn nhanh), bật `chat.slow_mode`, hoặc tắt hẳn `chat.alliance`.
- **Cập nhật danh sách từ:** sửa `ops.chat_terms` → tăng phiên bản → Edge Function tải lại trong ≤ 5 phút (bộ nhớ đệm theo phiên bản).
