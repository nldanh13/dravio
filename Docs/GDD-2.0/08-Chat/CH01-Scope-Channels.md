# CH01 — Phạm vi, kênh và mở khóa

**Thuộc [khung chat](README.md).** Chat có gì, mở khi nào, ai được đọc và gửi.

---

## 1. Kênh trong alpha (P3)

| Kênh | Mã kênh | Ai đọc | Ai gửi | Loại nội dung | Nguồn |
|---|---|---|---|---|---|
| **Liên minh** | `alliance:<alliance_id>` | Thành viên hiện tại | Thành viên đủ điều kiện §3 | Chữ (≤ 200 ký tự), tin nhắn nhanh, dòng hệ thống nhẹ (vào/rời, đổi vai trò) | D16.13, D16.41 |
| **Hoạt động** | `alliance_feed:<alliance_id>` | Thành viên hiện tại | Chỉ máy chủ | Thẻ có nút: yêu cầu trợ giúp, boss, mốc dự án, thông báo của Trưởng | D16.15, D16.40, D16.41 |

- **CH.01** Hai kênh nằm chung một bảng (`chat_panel`), hai tab. Kênh Liên minh là nơi người nói; Hoạt động là nơi game nói. Tách ra để yêu cầu trợ giúp không bị chữ trôi mất và chữ không bị thẻ hệ thống lấn.
- **CH.02** Thông báo vận hành (bảo trì, sự kiện) **không** vào chat; giữ ở `mailbox` và banner như [UX06](../06-UX-UI/UX06-States-Feedback-Copy.md).
- **CH.03** Một tin chỉ thuộc một kênh. Rời liên minh thì mất quyền đọc kênh cũ ngay (kể cả lịch sử); gia nhập liên minh mới thì thấy **50 tin gần nhất** của kênh đó, không thấy xa hơn (tránh đào lịch sử của người lạ).

## 2. Kênh không có trong alpha

| Kênh | Quyết định | Lý do | Điều kiện để xem xét lại |
|---|---|---|---|
| Thế giới / khu vực | Không có | D15.44, D16.13 | Q5: đo tải chat liên minh ở alpha; đội kiểm duyệt xử lý báo cáo trong 24 giờ ổn định 4 tuần; tỷ lệ tin bị báo cáo < 0,5%; có lọc ngôn ngữ thứ hai |
| Tin riêng | Không có | Rủi ro dụ dỗ trẻ em, lừa đảo, mua bán ngoài game (D17.27); không có trong GDD | Q1: nếu mở thì P4, chỉ trong cùng liên minh, cả hai đều ≥ 18 hoặc hồ sơ `global` ≥ 16, chặn liên kết như kênh liên minh |
| Thương lượng giao thương | Không bao giờ | D17.27: không chat để thỏa thuận ngoài game; giao thương dùng phiếu có cấu trúc của D17 | — |
| Thoại, hình, file, sticker tải lên | Không có | D16.13, D22.36, D22.37 | — |
| Liên kết | Chặn cứng | Lừa đảo, mạo danh nhân viên (ToS mục 5) | — |
| Emoji Unicode tự do | Không có ở alpha | Font TMP cần sprite riêng, mỗi emoji là một kiểu né bộ lọc | **CH.04** Thay bằng 8 biểu cảm game vẽ sẵn (sprite atlas 1 tấm) chèn qua nút 💬; emoji gõ từ bàn phím bị lược bỏ khi gửi và báo cho người gửi |

## 3. Điều kiện mở

Nút Trò chuyện **ẩn** (không hiện nút khóa, D21.31) cho tới khi đủ mọi điều kiện:

1. Cờ `chat.alliance` bật cho khu vực của tài khoản (§6).
2. Tài khoản đã liên kết và nhà chính ≥ 5 (điều kiện liên minh, D16.01).
3. Đang là thành viên một liên minh.
4. Không bị tắt chat bởi chính người chơi (Cài đặt › Trò chuyện › Bật trò chuyện).

Khi đủ điều kiện, **lần đầu mở** hiện `chat_rules` (W: [CW09](wireframes/README.md)). Chưa bấm "Đã hiểu" thì đọc được nhưng chưa gửi được. Máy chủ lưu `rules_ack_version`; đổi quy tắc thì hỏi lại.

## 4. Theo tuổi và hồ sơ khu vực

`age_band` lấy từ hồ sơ tài khoản (D01-Detail: `player_profiles.age_band`). Google Play chọn đối tượng 13+, nên không có tài khoản dưới 13.

| Khả năng | `global` ≥ 18 | `global` 13–17 | `vn` ≥ 18 | `vn` 16–17 | `vn` < 16 |
|---|---|---|---|---|---|
| Đọc kênh Liên minh, Hoạt động | Có | Có | Có | Có | Có |
| Tin nhắn nhanh | Có | Có | Có | Có | Có |
| Gõ tự do | Có | Có | Có | Có | **Không**, trừ khi phụ huynh bật (Q4) |
| Tắt được lọc từ thô tục | Có (mặc định bật) | Không | Có (mặc định bật) | Không | Không |
| Nhận bản đã che từ máy chủ ([CH04 §4.1](CH04-Backend.md#41-payload-realtime)) | Chỉ khi bật lọc | Luôn | Chỉ khi bật lọc | Luôn | Luôn |
| Đẩy thông báo khi được @ | Tùy chọn, mặc định tắt | Tùy chọn, mặc định tắt | Tùy chọn, mặc định tắt | Tùy chọn, mặc định tắt | Không |
| Làm Trưởng/Phó có quyền ẩn tin, cấm chat | Có | Có | Có | Có | Không (quyền quản trị chat bị ẩn) |

- **CH.05** Giới hạn giờ chơi dưới 18 tuổi ở `vn`: khi máy chủ trả `PLAYTIME_LIMIT`, `chat.send` cũng bị từ chối như mọi mutation; người chơi bị đăng xuất mềm theo [W56](../06-UX-UI/wireframes/README.md). Thời gian mở bảng chat **có tính** vào giờ chơi (chat là foreground).
- **CH.06** Người chơi `vn` < 16 thấy câu "Gõ tự do: phụ huynh chưa bật" thay cho ô nhập (CW07). Không có nút "xin phép" trong game; phụ huynh đổi trong luồng xác nhận phụ huynh ([W60](../06-UX-UI/wireframes/README.md)).

## 5. Khu vực và dữ liệu

- **CH.07** Liên minh gắn **một** `region_profile` khi tạo; chỉ người cùng hồ sơ được gia nhập (Q3). Hệ quả: toàn bộ tin trong một kênh thuộc một khu vực, nên tin của người chơi `vn` nằm trọn ở CSDL đặt tại Việt Nam nếu luật yêu cầu ([CH04 §9](CH04-Backend.md#9-hồ-sơ-vn-và-nơi-đặt-dữ-liệu)). Cùng tinh thần D17.29 (chợ không lách vùng).
- Ngôn ngữ liên minh (D16.11) chỉ để hiển thị và lọc khi tìm liên minh; không đổi bộ lọc. Bộ lọc luôn chạy cả tiếng Việt và tiếng Anh.

## 6. Cờ tính năng

Theo `ops.feature_flags` (D23-Detail §2), phạm vi `global`, `region:vn`, `uid:<uuid>`.

| Cờ | Mặc định | Tác dụng khi tắt |
|---|---|---|
| `chat.alliance` | Tắt tới khi đạt gate [CH05 §5](CH05-Perf-A11y-QA.md#5-gate-bật-cờ) | Ẩn nút, tab Trò chuyện; mục Hoạt động vẫn có trong tab Trợ giúp của `alliance` |
| `chat.free_text` | Bật (khi `chat.alliance` bật) | Cả khu vực chỉ dùng tin nhắn nhanh; dùng khi sự cố kiểm duyệt (công tắc khẩn cấp) |
| `chat.push_mention` | Tắt ở alpha | Không gửi thông báo đẩy khi được @ |
| `chat.slow_mode` | Tắt | Bật thì giãn cách gửi tối thiểu thành 10 giây cho mọi kênh (chống bão spam) |

Tắt cờ **không xóa** tin; bật lại thì lịch sử còn nguyên trong hạn lưu.

## 7. Phase

| Phase | Có gì |
|---|---|
| P0–P2 | Không có chat. Không có nút. Hồ sơ phát hành G2 (LEGAL §1.1) |
| P3 | Kênh Liên minh + Hoạt động, tin nhắn nhanh, báo cáo, chặn, cấm chat, quản trị liên minh. Cần giấy phép G1 ở Việt Nam trước khi bật cờ `region:vn` |
| P4 | Ghim nhiều tin, dịch tự động (cân nhắc), kênh rộng hơn và tin riêng nếu Q1, Q5 được duyệt |
