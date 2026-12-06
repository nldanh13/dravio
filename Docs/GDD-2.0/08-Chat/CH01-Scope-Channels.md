# CH01 — Phạm vi, kênh và mở khóa

**Thuộc [khung chat](README.md).** Chat có những kênh nào, mở khi nào, ai được đọc và gửi.

**Quyết định người dùng 2026-12-06:** làm đầy đủ chat thế giới, chat liên minh, chat nhóm, tin riêng, chat hệ thống và quản lý bạn bè. Quyết định này **thay** D15.44 ("không chat toàn thế giới trên map alpha") và phần "không… chat toàn cầu alpha" của D16.13. Các giới hạn khác của D16.13 vẫn giữ: không thoại, không hình, không file.

---

## 1. Sáu kênh

| Kênh | Mã kênh | Ai đọc | Ai gửi | Nội dung | Người chơi thấy (lưu trữ: 24 tháng) |
|---|---|---|---|---|---|
| **Thế giới** | `world:<region>:<lang>:<room>` | Người trong phòng | Đủ điều kiện §3 | Chữ ≤ 120 ký tự, tin nhắn nhanh, thẻ tuyển thành viên liên minh | 7 ngày, mỗi phòng chỉ tải 200 tin gần nhất |
| **Liên minh** | `alliance:<alliance_id>` | Thành viên | Thành viên đủ điều kiện | Chữ ≤ 200, tin nhắn nhanh, dòng hệ thống nhẹ | 30 ngày |
| **Hoạt động liên minh** | `alliance_feed:<alliance_id>` | Thành viên | Chỉ máy chủ | Thẻ có nút: trợ giúp, boss, dự án, thông báo của Trưởng | 30 ngày |
| **Nhóm** | `group:<group_id>` | Thành viên nhóm (3–20) | Thành viên nhóm | Chữ ≤ 200, tin nhắn nhanh, dòng hệ thống nhẹ | 30 ngày |
| **Tin riêng** | `dm:<uid_nhỏ>:<uid_lớn>` | Hai người | Hai người, **phải là bạn bè** | Chữ ≤ 200, tin nhắn nhanh | 30 ngày |
| **Hệ thống** | `system:<region>` và `system_user:<uid>` | Mọi người trong khu vực / riêng một người | Chỉ máy chủ và đội vận hành | Thông báo, tin cá nhân, tin vui | 30 ngày; thông báo ghim tới khi hết hạn |

Cộng thêm **quản lý bạn bè** ([CH06](CH06-Friends.md)), là nền của tin riêng và nhóm.

- **CH.01** Bảng chat có 4 tab: **Thế giới · Liên minh · Tin nhắn · Hệ thống**. Liên minh có hai mục con *Trò chuyện* và *Hoạt động*. Tin nhắn là danh sách hội thoại gồm cả tin riêng và nhóm, xếp theo tin mới nhất.
- **CH.02** Hệ thống và Hộp thư chia việc như sau: **phần thưởng luôn ở Hộp thư** (`mailbox`). Kênh Hệ thống chỉ báo tin và dẫn tới Hộp thư khi có quà. Bảo trì sắp tới vẫn có banner theo UX06.
- **CH.03** Một tin chỉ thuộc một kênh. Rời liên minh hoặc nhóm thì mất quyền đọc kênh đó ngay. Người mới vào liên minh hoặc nhóm chỉ thấy **50 tin gần nhất** trước lúc vào.

## 2. Mỗi kênh dùng để làm gì

| Kênh | Việc chính | Không dùng cho |
|---|---|---|
| Thế giới | Hỏi đáp, làm quen, tìm liên minh (thẻ tuyển), tìm bạn | Mua bán, thương lượng giao thương (D17.27), quảng cáo |
| Liên minh | Phối hợp boss, trợ giúp, dự án | — |
| Nhóm | Nhóm bạn nhỏ, nhóm đi cùng giữa các liên minh | Thay thế liên minh (nhóm không có buff, kho, dự án) |
| Tin riêng | Bạn bè nói chuyện một-một | Liên lạc với người lạ |
| Hệ thống | Thông báo vận hành, tin cá nhân (kết bạn, kết quả báo cáo, hình phạt), tin vui của bạn bè | Quảng cáo bán hàng, đếm ngược gây áp lực (UX06 §6.4) |

### 2.1 Thẻ tuyển thành viên (trong kênh Thế giới)
- Chỉ Trưởng/Phó liên minh đang ở chế độ Mở hoặc Duyệt đơn (D16.05) đăng được, từ `alliance` › Tổng quan › "Đăng tuyển".
- Thẻ có cấu trúc: tên, tag, số thành viên, điều kiện, ngôn ngữ, chế độ. Không có chữ tự do ngoài mô tả liên minh đã qua lọc (D16.11).
- Mỗi liên minh 1 thẻ / 6 giờ / phòng. Chạm "Xem" mở hồ sơ liên minh với nút Xin vào.

### 2.2 Tin vui (trong kênh Hệ thống)
- Do máy chủ tạo khi bạn bè đạt mốc: tiến hóa lên E3+, nở rồng độ hiếm Sử thi trở lên, mốc thành tựu.
- Chỉ gửi cho **bạn bè** của người đó, và chỉ khi người đó bật "Chia sẻ tin vui" (mặc định **tắt**). Không phát toàn server, không nhắc tới mua bán, không có nút "Bạn cũng thử đi" (tránh tạo áp lực, N6/D21.32).

## 3. Điều kiện mở

Nút Trò chuyện trên đảo **hiện** khi tài khoản đã liên kết (D16.01) và cờ `chat.enabled` bật cho khu vực. Mỗi tab có điều kiện riêng. Tab chưa đủ điều kiện vẫn hiện nhưng chỉ có câu giải thích ngắn và đường đi tới (vì là tab của một màn đã mở, không phải nút chết trên HUD, D21.31).

| Tab / việc | Điều kiện | Câu khi chưa đủ |
|---|---|---|
| Đọc Thế giới | Nhà chính ≥ 3 | "Kênh Thế giới mở ở Nhà chính 3." |
| Gửi Thế giới | Nhà chính ≥ 6, tài khoản ≥ 3 ngày tuổi, đã đồng ý quy tắc | "Bạn gửi được ở kênh Thế giới từ Nhà chính 6." |
| Liên minh | Là thành viên liên minh (D16.01: nhà chính ≥ 5) | "Tham gia liên minh để trò chuyện." + nút Tìm liên minh |
| Tin nhắn | Có ít nhất một bạn bè hoặc một nhóm | "Kết bạn để nhắn riêng." + nút Thêm bạn |
| Hệ thống | Luôn có | — |
| Bạn bè | Đã liên kết | — |

Lần đầu mở bảng chat hiện `chat_rules` (CW09). Chưa đồng ý thì đọc được, chưa gửi được. Máy chủ lưu `rules_ack_version`.

### 3.1 Vì sao kênh Thế giới khó gửi hơn
Kênh Thế giới là nơi người lạ gặp nhau, nên là nơi spam, lừa đảo và dụ dỗ dễ xảy ra nhất. Ngưỡng nhà chính 6 và 3 ngày tuổi làm tài khoản rác tốn công; chế độ chậm 10 giây giữ kênh đọc được.

### 3.2 Phòng thế giới
- Phòng chia theo `region_profile` (không trộn `vn` và `global`, CH.07) và ngôn ngữ (vi, en).
- **Mỗi phòng tối đa 100 người đang nghe**. Vào kênh thì máy chủ xếp vào phòng còn chỗ có nhiều người nhất (để phòng không vắng). Người chơi đổi phòng được từ nút chọn phòng (CW13), thấy số người từng phòng.
- Số 100 xuất phát từ giới hạn tin Realtime ([CH04 §10](CH04-Backend.md#10-dung-lượng-và-chi-phí)), chỉnh sau alpha.
- Mỗi phòng tối đa **40 tin / phút** tổng; vượt thì tin bị từ chối `CHAT_ROOM_BUSY` ("Phòng đang đông, thử lại sau ít giây").

## 4. Theo tuổi và hồ sơ khu vực

`age_band` lấy từ `player_profiles.age_band` (D01-Detail). Google Play chọn đối tượng 13+, nên không có tài khoản dưới 13.

| Khả năng | `global` ≥ 18 | `global` 13–17 | `vn` ≥ 18 | `vn` 16–17 | `vn` < 16 |
|---|---|---|---|---|---|
| Thế giới: đọc | Có | Có | Có | Có | **Không** (tab ẩn) |
| Thế giới: gửi | Có | Có, lọc chặt | Có | Có, lọc chặt | Không |
| Liên minh: gõ tự do | Có | Có | Có | Có | **Không**, chỉ tin nhắn nhanh (Q4: phụ huynh bật được) |
| Nhóm | Có | Chỉ nhóm mà mọi thành viên là bạn bè của bạn | Có | Như 13–17 | **Không** |
| Tin riêng | Bạn bè | Bạn bè | Bạn bè | Bạn bè | **Không** |
| Kết bạn: ai được gửi lời mời tới bạn | Theo cài đặt, mặc định Mọi người | Mặc định Cùng liên minh; chọn được Mọi người | Theo cài đặt | Như 13–17 | Chỉ Cùng liên minh, khóa |
| Xuất hiện trong gợi ý kết bạn | Mặc định bật | Tắt, khóa | Mặc định bật | Tắt, khóa | Tắt, khóa |
| Tắt được lọc từ thô tục | Có | Không | Có | Không | Không |
| Thông báo đẩy chat | Tùy chọn | Tùy chọn | Tùy chọn | Tùy chọn | Không |
| Quyền quản trị chat (Trưởng/Phó, chủ nhóm) | Có | Có | Có | Có | Không |

- **Lọc chặt** = máy chủ chỉ gửi bản đã che ([CH04 §4.1](CH04-Backend.md#41-payload-realtime)) và ở kênh Thế giới chặn luôn nhóm từ `soft` thay vì chỉ che.
- **CH.05** Giới hạn giờ chơi dưới 18 tuổi ở `vn`: khi máy chủ trả `PLAYTIME_LIMIT`, mọi endpoint chat ghi cũng bị từ chối; thời gian mở bảng chat tính vào giờ chơi.
- **CH.06** `vn` < 16 thấy câu "Gõ tự do: phụ huynh chưa bật" thay cho ô nhập ở Liên minh (CW07). Phụ huynh đổi trong luồng xác nhận phụ huynh (W60).
- **CH.08** Tin riêng chỉ giữa **bạn bè hai chiều**. Không có "tin nhắn chờ" từ người lạ. Muốn nói chuyện với người lạ thì gửi lời mời kết bạn trước; người nhận quyết định.

## 5. Khu vực và dữ liệu

- **CH.07** Mọi quan hệ xã hội (liên minh, bạn bè, nhóm, phòng thế giới) chỉ trong cùng `region_profile`. Hệ quả: dữ liệu chat, quan hệ và lưu trữ 24 tháng của người chơi `vn` nằm trọn ở CSDL Việt Nam ( [CH04 §9](CH04-Backend.md#9-hồ-sơ-vn-và-nơi-đặt-dữ-liệu)). Cùng tinh thần D17.29.
- Bộ lọc luôn chạy cả tiếng Việt và tiếng Anh, kể cả ở phòng tiếng Anh.

## 6. Cờ tính năng

Theo `ops.feature_flags` (D23-Detail §2), phạm vi `global`, `region:vn`, `uid:<uuid>`.

| Cờ | Tác dụng khi tắt |
|---|---|
| `chat.enabled` | Ẩn toàn bộ nút và bảng chat; bạn bè vẫn dùng được |
| `chat.world` | Ẩn tab Thế giới |
| `chat.alliance` | Ẩn mục Trò chuyện của Liên minh; Hoạt động vẫn có trong `alliance` |
| `chat.group` | Không tạo nhóm mới; nhóm cũ chỉ đọc |
| `chat.dm` | Tin riêng chỉ đọc |
| `social.friends` | Ẩn bạn bè; tắt kéo theo tin riêng và nhóm chỉ đọc |
| `chat.free_text` | Mọi kênh chỉ còn tin nhắn nhanh (công tắc khẩn cấp) |
| `chat.slow_mode` | Bật thì mọi kênh giãn cách tối thiểu 10 giây, kênh Thế giới 30 giây |
| `chat.push` | Không gửi thông báo đẩy chat |
| `chat.good_news` | Không tạo tin vui |

Tắt cờ **không xóa** dữ liệu.

## 7. Phase (backlog, không cam kết mở)

DIR.SOC và [BUS 1.0](../04-Business-LiveOps/MONETIZATION-SOCIAL-ROADMAP.md) ưu tiên: P0–P2 không chat/nhắn nhanh liên UID, bạn bè, nhóm, thăm đảo người thật hay tranh stock. P3 structured trước; các kênh dưới đây chỉ ứng viên sau gate riêng, kể cả nếu P3 đã bật.

| Phase | Có gì |
|---|---|
| P0–P2 | Không có chat, không có bạn bè. Hồ sơ phát hành G2 (LEGAL §1.1) |
| P3a | Bạn bè, Hệ thống, Liên minh, Tin riêng, Nhóm. Cần giấy phép G1 trước khi bật `region:vn` |
| P3b | Thế giới và thẻ tuyển, bật khi đạt gate riêng ([CH05 §5](CH05-Perf-A11y-QA.md#5-gate-bật-cờ)) |
| P4 | Ghim nhiều tin, dịch tự động (cân nhắc), thăm đảo bạn bè (cần thiết kế gameplay riêng) |

P3a và P3b tách ra vì kênh Thế giới cần đội kiểm duyệt và dung lượng lớn hơn hẳn; nếu cả hai sẵn sàng cùng lúc thì bật cùng lúc.
