# CH02 — Giao diện và nội dung

**Thuộc [khung chat](README.md).** Quy ước cỡ (dp, sp), lớp hiển thị (L0–L5), mã thành phần (C-xx) và cách viết bảng phần tử theo [06-UX-UI](../06-UX-UI/README.md). Wireframe ở [wireframes/](wireframes/README.md).

---

## 1. Chat nằm ở đâu

| Lối vào | Mở ra | Lớp | Khung |
|---|---|---|---|
| Nút 💬 **Trò chuyện** trên đảo, mép trái giữa | `chat_panel`, mở lại tab dùng lần trước | L2, panel bên trái | CW01, CW02 |
| Tab **Trò chuyện** trong màn Liên minh (`alliance`, S73) | Kênh liên minh rộng hơn, thêm cột phải | L3 | CW10 |
| Nút **Bạn bè** ở tab Tin nhắn, hoặc ⤢ khi đang ở tab Tin nhắn | `social` (Bạn bè · Lời mời · Thêm bạn · Nhóm · Đã chặn) | L3 | CW19–CW21 |
| Hồ sơ thủ lĩnh (`leader_profile`) › Bạn bè | `social` | L3 | — |
| Thẻ nhắc tên trên đảo (có người @ bạn hoặc tin riêng mới) | `chat_panel` mở đúng hội thoại, cuộn tới tin | L2 | CW01 |
| Thông báo đẩy (nếu bật) | Điểm vào sâu `chat?ch=<channel>&msg=<id>` | L2 | — |
| Thẻ Hoạt động "cần giúp" | Liên minh › Hoạt động | L2 | CW04 |
| Thẻ tuyển ở kênh Thế giới | Hồ sơ liên minh với nút Xin vào | L3 | CW13 |

**Huy hiệu nút 💬** = tổng tin chưa đọc của Liên minh + Tin nhắn (riêng và nhóm, trừ hội thoại đã tắt thông báo) + lời mời kết bạn, tối đa "99+". Kênh Thế giới **không** cộng vào huy hiệu (quá nhiều tin, không phải việc của bạn). Có tin nhắc bạn hoặc tin riêng mới thì huy hiệu hiện "@" thay cho số.

**Vì sao mép trái giữa.** Mép phải giữa đã có 5 nút phụ và 4 nút chính dưới phải (UX01 §4); thêm nút thứ 6 sẽ đè lên "Việc cần làm". Mép trái giữa đang là chỗ của thẻ nhắc liên kết (`island.link_reminder`), nhưng thẻ đó chỉ hiện khi **chưa** liên kết, còn chat chỉ có khi **đã** liên kết, nên hai thứ không bao giờ cùng lúc.

**CH.10 Panel bên trái, không phải panel dưới.** Màn ngang chỉ cao ~432 dp; panel dưới 45% (≈ 194 dp) chỉ chứa 3 tin. Panel bên trái rộng **440 dp**, cao hết vùng an toàn, giữ một phần đảo bên phải để người chơi không mất bối cảnh. Đây là biến thể mới của C-05 (panel ngữ cảnh), đăng ký vào UX05 với token `size.panel.chat_width = 440 dp`. Chạm vùng đảo còn thấy thì đóng panel (luật L2).

**Mở rộng.** Nút ⤢ mở màn L3 tương ứng với tab đang xem: Liên minh → `alliance?tab=chat`; Tin nhắn → `social`; Thế giới và Hệ thống → `chat_full` (cùng nội dung, rộng toàn màn, thêm cột danh sách phòng hoặc bộ lọc). Đóng L3 thì về đảo, không mở lại panel.

**Bốn tab đầu panel** (CH.01): 🌐 Thế giới · 🛡 Liên minh · ✉ Tin nhắn · 📢 Hệ thống. Tab rộng ~100 dp, biểu tượng + chữ 12 sp; ở cỡ chữ ≥ 150% chỉ còn biểu tượng và huy hiệu (nhãn đọc bằng trợ năng). Tab chưa đủ điều kiện (CH01 §3) vẫn hiện, bên trong là câu giải thích; tab bị cấm theo tuổi (Thế giới với `vn` < 16) thì ẩn.

## 2. `chat_panel` — bố cục

~~~text
┌──────────── 440 dp ─────────────┐
│ 🌐Thế giới 🛡Liên minh ✉Tin nhắn③ 📢 ⤢✕│  đầu panel 60 dp
│ [Trò chuyện] [Hoạt động ②]   ●8 │  mục con, chỉ ở tab Liên minh
├─────────────────────────────────┤
│ ──── Hôm nay ────               │
│   Lan Vy đã gia nhập liên minh   │  dòng hệ thống
│ (A) Minh Khoa [Trưởng] 13:58     │
│     Ai còn thợ rảnh giúp mình…   │
│ ──── Tin mới ────               │  vạch đỏ: tin đầu tiên chưa đọc
│▌(A) Minh Khoa [Trưởng] 14:05     │  vạch vàng trái: tin nhắc tên bạn
│▌    @Anh tối nay 20h đánh boss   │
│               ✓ 14:06            │
│        Ok, mình vào đúng giờ!    │  tin của bạn, canh phải
│        [ ↓ 5 tin mới ]           │  chỉ hiện khi đang cuộn lên
├─────────────────────────────────┤
│ [💬] [ Nhắn liên minh… 0/200 ] [➤]│  thanh nhập 60 dp
└─────────────────────────────────┘
~~~

- **Danh sách** mới nhất ở dưới. Mở panel thì nhảy tới vạch "Tin mới" nếu có, không thì nhảy xuống cuối.
- **Gom tin:** hai tin liên tiếp của cùng người trong 2 phút thì tin sau không lặp avatar và tên.
- **Vạch ngày:** "Hôm nay", "Hôm qua", sau đó "Thứ Năm, 03/12".
- **Giờ** theo giờ máy, 24 giờ (UX06 §6.3). Chạm giữ vào giờ hiện ngày giờ đầy đủ.
- **Avatar** là ảnh thủ lĩnh 32 dp (C-04 nhỏ). Chạm avatar hoặc tên mở `chat_message_menu` ở mục "Xem hồ sơ thủ lĩnh".
- **Chip vai trò** chỉ cho Trưởng, Phó, Điều phối (D16.06). Thành viên thường không có chip.
- **Nhắc tên:** `@Tên` tô màu `color.state.info`, đậm; tin nhắc **bạn** có nền vàng nhạt và vạch trái 4 dp `color.brand.primary` (không chỉ dựa vào màu: còn có vạch và biểu tượng @ ở huy hiệu nút).
- **Trả lời:** khối trích 1 dòng (tên + 40 ký tự đầu) trên thân tin; chạm khối trích thì cuộn tới tin gốc (nếu còn trong 200 tin đã tải, không thì tải trang chứa nó).
- **Từ bị che:** hiện `***` màu `color.text.secondary`, giữ độ dài cố định 3 ký tự (không lộ độ dài từ gốc).

## 3. Bảng phần tử

Cột theo [UX08](../06-UX-UI/UX08-Element-Inventory.md). Mã mới đều là **[Mới]**.

### 3.1 Nút trên đảo — CW01

| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `island.side.chat` | C-02 | 💬, nhãn "Trò chuyện" dưới nút (12 sp) | 48 | GT | ẩn (chưa đủ điều kiện CH01 §3) · huy hiệu số chưa đọc (≤ 99, quá thì "99+") · huy hiệu "@" màu brand khi có tin nhắc bạn (ưu tiên hơn số) | `chat_panel` |
| `island.chat_mention_card` | C-08 nhỏ | Khi có người @ bạn hoặc bạn bè nhắn riêng: avatar, tên, chip vai trò hoặc tên nhóm, 1 dòng tin (cắt 60 ký tự, bản đã che nếu bạn bật lọc) | 304 × 64 | GT, bên phải nút chat | hiện 4 giây rồi mờ; tối đa 1 thẻ mỗi 30 giây; không hiện trong `battle_replay`, hộp thoại L4, màn L3 | `chat_panel?msg=<id>` |

### 3.2 `chat_panel` — CW02, CW03, CW04, CW07, CW08

| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `chat_panel.tab.world` | C-07 | 🌐 Thế giới | 56 | đầu | ẩn (`vn` < 16) · không huy hiệu | Đổi tab |
| `chat_panel.tab.alliance` | C-07 | 🛡 Liên minh | 56 | đầu | huy hiệu số chưa đọc · "@" | Đổi tab |
| `chat_panel.tab.inbox` | C-07 | ✉ Tin nhắn | 56 | đầu | huy hiệu tổng chưa đọc riêng + nhóm + lời mời | Đổi tab |
| `chat_panel.tab.system` | C-07 | 📢 Hệ thống | 56 | đầu | huy hiệu số tin cá nhân chưa đọc (thông báo chung không tính) | Đổi tab |
| `chat_panel.sub.chat` | C-01b | Trò chuyện | 40 | dưới đầu panel, tab Liên minh | chọn | Đổi mục |
| `chat_panel.sub.feed` | C-01b | Hoạt động | 40 | như trên | huy hiệu số thẻ có nút chưa xử lý (yêu cầu giúp còn mở mà bạn chưa giúp) | Đổi mục |
| `chat_panel.online` | chữ | ● N hoạt động | 12 sp | đầu | N = thành viên hoạt động trong 15 phút (thô, D16.12) | — |
| `chat_panel.expand` | C-02 | ⤢ | 48 | đầu, phải | — | `alliance?tab=chat` |
| `chat_panel.close` | C-02 | ✕ | 48 | đầu, phải cùng | — | Đóng panel |
| `chat_panel.list` | C-09 ảo hóa | Tin, vạch ngày, dòng hệ thống | — | giữa | đang tải (C-26, 3 dòng xương) · trống (C-25) · lỗi tải (dòng "Không tải được. Thử lại") | Cuộn lên tải trang cũ |
| `chat_panel.msg` | dòng tin | Avatar, tên, chip, giờ, thân, trích | ≥ 48 cao | danh sách | thường · của bạn · nhắc bạn · đang gửi · lỗi gửi · bị chặn gửi · đã ẩn · từ người bạn chặn (ẩn hẳn) | Giữ 500 ms → `chat_message_menu`; chạm "Thử lại" ở tin lỗi → gửi lại cùng `request_id` |
| `chat_panel.sys_line` | chữ | "X đã gia nhập", "X thành Phó"… | 12 sp | danh sách, giữa | — | — |
| `chat_panel.new_pill` | C-01b nhỏ | ↓ N tin mới | 40 | trên thanh nhập, giữa | chỉ hiện khi đang cuộn lên và có tin đến | Cuộn xuống cuối |
| `chat_panel.input.quick` | C-02 | 💬 | 48 | thanh nhập, trái | mở · đóng | Mở/đóng lưới tin nhắn nhanh (thay chỗ bàn phím) |
| `chat_panel.input.field` | ô chữ | "Nhắn liên minh…", bộ đếm `n/200` | 48 cao | thanh nhập | trống · đang gõ · gần hết (≥ 180, bộ đếm vàng) · hết (200, không gõ thêm) · ẩn (dưới 16 không có gõ tự do; bị cấm chat) | Mở bàn phím |
| `chat_panel.input.send` | C-01 nhỏ | ➤ | 48 | thanh nhập, phải | khóa khi trống · chờ (vòng đếm ngược khi bị giới hạn tốc độ, hiện số giây) · "Chờ mạng" khi mất mạng | `chat.send` |
| `chat_panel.reply_bar` | dải | "Trả lời Minh Khoa: …" + ✕ | 32 | trên thanh nhập | chỉ khi đang trả lời | ✕ bỏ trả lời |
| `chat_panel.mention_picker` | danh sách nổi | Thành viên khớp chữ sau `@` | 48/dòng, tối đa 4 dòng | trên thanh nhập | hiện khi gõ `@` | Chèn `@Tên` |
| `chat_panel.muted_bar` | C-19 nội bộ | 🔇 "Bạn bị cấm chat đến {giờ}", lý do, nút Khiếu nại | 60 | thay thanh nhập | chỉ khi bị cấm | Khiếu nại → Cài đặt › Hỗ trợ có điền sẵn mã xử lý |
| `chat_panel.quick.grid` | lưới 2 cột | 8 câu soạn sẵn + 8 biểu cảm (trang 2) | 44/ô | thay bàn phím | — | Gửi ngay (`chat.send`, `kind=quick`) |
| `chat_panel.feed.card` | C-08 | Thẻ Hoạt động: biểu tượng, câu, tiến độ, nút | ≥ 72 | tab Hoạt động | còn mở · đã giúp · hết hạn (mờ) | Nút "Giúp" gọi endpoint trợ giúp của D16; "Xem" mở tab tương ứng của `alliance` |

### 3.3 `chat_message_menu` — CW05

Menu nổi (L4, không chồng L4) neo cạnh tin được giữ. Tin được giữ nổi lên với viền `stroke.focus`, phần còn lại mờ.

| Mã | Mục | Hiện khi | Khi chạm |
|---|---|---|---|
| `chat_menu.reply` | ↩ Trả lời | Tin chưa bị ẩn | Hiện `reply_bar` |
| `chat_menu.mention` | @ Nhắc tên | Tin người khác | Chèn `@Tên ` vào ô nhập |
| `chat_menu.profile` | 👤 Xem hồ sơ thủ lĩnh | Tin người khác | Hồ sơ công khai rút gọn (tên, cấp, danh hiệu, vai trò liên minh); **không** có UID đầy đủ |
| `chat_menu.add_friend` | ＋ Kết bạn | Chưa là bạn, chưa có lời mời, quyền riêng tư người kia cho phép (máy chủ trả sẵn cờ `can_friend` theo từng người gửi trong trang lịch sử) | `friend.request` với `source` theo kênh |
| `chat_menu.dm` | ✉ Nhắn riêng | Đã là bạn và cả hai cho phép | Mở hội thoại riêng |
| `chat_menu.invite_alliance` | 🛡 Mời vào liên minh | Bạn có quyền mời, người kia chưa có liên minh (kênh Thế giới) | Lời mời D16.05 |
| `chat_menu.copy` | ⧉ Sao chép | Tin dạng chữ chưa bị ẩn | Sao chép **bản đang hiển thị** (bản đã che nếu đang lọc) |
| `chat_menu.report` | ⚑ Báo cáo | Tin người khác, chưa báo cáo tin này | `chat_report` |
| `chat_menu.block` | ⛔ Chặn {tên} | Tin người khác | Hộp xác nhận ngắn "Chặn {tên}? Bạn sẽ không thấy tin của họ." → `chat.block` |
| `chat_menu.mod_hide` | 🙈 Ẩn tin này | Bạn là Trưởng/Phó, tin của người có vai trò thấp hơn | `chat.mod_hide` ngay, có toast "Đã ẩn · Hoàn tác" 5 giây |
| `chat_menu.mod_mute` | 🔇 Cấm chat trong liên minh… | Như trên | `chat_mute_member` |
| `chat_menu.delete_own` | 🗑 Xóa tin của bạn | Tin của bạn, trong 2 phút sau khi gửi | `chat.delete_own`; mọi người thấy "Tin đã được người gửi xóa" |

**CH.11 Không sửa tin.** Sửa làm phức tạp báo cáo (bản nào bị báo cáo?). Chỉ có xóa trong 2 phút; bản gốc vẫn giữ cho kiểm duyệt nếu đã có báo cáo.

### 3.4 `chat_report` — CW06

| Mã | Loại | Nội dung | Trạng thái | Khi chạm |
|---|---|---|---|---|
| `chat_report.quote` | thẻ | Tin bị báo cáo (bản đang hiển thị) | — | — |
| `chat_report.reason[1..7]` | nút chọn một | Quấy rối, xúc phạm · Nội dung người lớn, bạo lực · Lừa đảo, mua bán ngoài game · Spam, quảng cáo · Chia sẻ thông tin cá nhân · Đe dọa, tự gây hại · Khác | bắt buộc chọn một | — |
| `chat_report.note` | ô chữ | Thêm mô tả, ≤ 200 | không bắt buộc | — |
| `chat_report.block` | công tắc | Chặn {tên} sau khi gửi | mặc định bật | — |
| `chat_report.send` | C-01 | Gửi báo cáo | khóa tới khi chọn lý do | `chat.report` → toast "Đã gửi báo cáo. Cảm ơn bạn." |

Chọn "Đe dọa, tự gây hại" thì sau khi gửi hiện thêm một thẻ thông tin hỗ trợ (đường dây nóng theo khu vực, cấu hình từ server); không chặn người chơi tiếp tục.

### 3.5 `chat_mute_member` — CW12

Trưởng/Phó chọn **1 giờ** hoặc **24 giờ** và **lý do** (Spam · Xúc phạm · Lạc đề liên tục · Khác). Nút xác nhận C-15 (không hoàn tác ngay, nhưng Trưởng gỡ được trong `alliance` › Thành viên). Người bị cấm thấy `muted_bar` với lý do "Quản trị liên minh: Spam". Phạm vi chỉ trong liên minh, không ảnh hưởng toàn game.

### 3.6 Tab Trò chuyện trong `alliance` — CW10

Cùng thành phần danh sách và thanh nhập như `chat_panel`, chiếm ~65% chiều ngang. Cột phải:
- **Tin ghim** (1 tin, Trưởng/Phó ghim từ `chat_message_menu` › "📌 Ghim", chỉ trong màn này). Ghim tin mới thay tin cũ.
- **Hoạt động gần đây:** thành viên, vai trò, "●" nếu hoạt động trong 15 phút, không thì "15 phút", "2 giờ", "> 1 ngày" (thô, D16.12).
- Tab Hoạt động không lặp ở đây; nó chính là tab **Trợ giúp** và **Boss** của `alliance`.

### 3.7 Cài đặt › Trò chuyện — CW11

Thêm tab **Trò chuyện** vào cột tab của `settings` (sau Thông báo). Cột tab đã cuộn được (06-UX-UI W41).

| Mã | Mục | Mặc định | Ghi chú |
|---|---|---|---|
| `settings.chat.enabled` | Bật trò chuyện | Bật | Tắt: ẩn nút 💬 và tab Trò chuyện; vẫn thấy Hoạt động trong `alliance` |
| `settings.chat.filter` | Lọc từ ngữ thô tục | Bật | Khóa ở trạng thái bật cho dưới 18 (CH01 §4), câu lý do dưới công tắc |
| `settings.chat.mention_card` | Thẻ nhắc khi có người @ bạn | Bật | |
| `settings.chat.push_dm` | Thông báo đẩy khi bạn bè nhắn riêng | Bật | Không kèm nội dung; ẩn nếu cờ `chat.push` tắt hoặc `vn` < 16 |
| `settings.chat.push_mention` | Thông báo đẩy khi được @ | Tắt | Ẩn nếu cờ `chat.push` tắt hoặc `vn` < 16 |
| `settings.chat.sound` | Âm khi có tin mới | Tắt | Chỉ phát khi panel đang mở (D22.29) |
| `settings.chat.blocklist` | Người đã chặn · N | — | Mở `chat_blocklist`: danh sách tên + nút Bỏ chặn |
| `settings.chat.rules` | Quy tắc trò chuyện | — | Mở `chat_rules` chỉ đọc |
| `settings.chat.history` | Lịch sử bị xử lý | — | Danh sách cảnh báo/cấm chat của bạn: ngày, lý do, thời hạn, nút Khiếu nại |

Lưu ở máy chủ (`chat.settings_set`) vì ảnh hưởng tới bản tin máy chủ gửi (lọc) và thông báo đẩy; khác với cài đặt hiển thị lưu local (D21.43).

### 3.8 Tab Thế giới — CW13

| Mã | Loại | Nội dung | Trạng thái | Khi chạm |
|---|---|---|---|---|
| `chat_world.room` | C-01b | "Phòng Tiếng Việt 3 · 87 người ▾" | — | Danh sách phòng của khu vực và ngôn ngữ: tên, số người, nút Vào; phòng đầy (100) khóa với lý do "Phòng đầy" |
| `chat_world.slow` | chữ | 🐢 Chế độ chậm 10 giây | 30 giây khi bật `chat.slow_mode` | — |
| `chat_world.msg` | dòng tin | Như tin liên minh, thêm chip `Nc {cấp nhà chính}` và tag liên minh | — | Như `chat_panel.msg` |
| `chat_world.recruit` | C-08 | Thẻ tuyển (CH01 §2.1) | — | Xem → hồ sơ liên minh |
| `chat_world.input` | thanh nhập | "Nhắn kênh thế giới…", `n/120` | khóa với câu lý do khi chưa đủ CH01 §3 · nút Gửi hiện số giây chờ | `chat.send` |

- Không có `@tên` ở kênh Thế giới (chống quấy rối hàng loạt); trả lời dùng khối trích như liên minh.
- Mở tab: chỉ tải 50 tin cuối của phòng, không có vạch "Tin mới", không đếm chưa đọc.
- Rời tab hoặc đóng panel: rời phòng sau 30 giây (để chuyển tab qua lại không phải vào lại).

### 3.9 Tab Tin nhắn — CW14

| Mã | Loại | Nội dung | Trạng thái | Khi chạm |
|---|---|---|---|---|
| `chat_inbox.friends` | C-01b | 👥 Bạn bè + huy hiệu lời mời | — | `social` |
| `chat_inbox.new_group` | C-01b | ＋ Nhóm mới | ẩn khi chưa đủ G.01 hoặc đã tạo 3 nhóm | `group_create` (CW17) |
| `chat_inbox.search` | C-02 | 🔍 | — | Lọc hội thoại theo tên |
| `chat_inbox.row` | C-09 72 dp | Avatar (bạn) hoặc biểu tượng nhóm, tên + số người (nhóm), trạng thái ● (riêng), tin cuối 1 dòng ("Bạn: …" nếu của bạn), giờ, huy hiệu chưa đọc | thường · đã tắt thông báo (🔕, huy hiệu xám) · chỉ đọc (đã hủy bạn hoặc nhóm giải tán, chữ phụ) | Mở hội thoại |
| `chat_inbox.row` giữ | menu | Ghim lên đầu · Tắt thông báo · Đánh dấu đã đọc · Ẩn hội thoại | — | — |
| `chat_inbox.empty` | C-25 | "Chưa có tin nhắn. Kết bạn để nhắn riêng." + Thêm bạn | — | `social?tab=add` |

Xếp: hội thoại ghim (≤ 3), rồi theo tin mới nhất. Tải 30 hội thoại đầu, cuộn tải thêm.

### 3.10 Hội thoại riêng — CW15

Thay nội dung panel, giữ 4 tab. Đầu: ← (về danh sách), avatar, tên (hoặc ghi chú tên), trạng thái thô, ⋯ (mở `friend_card`). Danh sách và thanh nhập như liên minh, ô nhập "Nhắn {tên}…". Không có chip vai trò, không có `@`. Dấu "✓" chỉ nghĩa là máy chủ đã nhận; **không có "đã xem"** (giảm áp lực phải trả lời, đỡ lộ hoạt động).

Trạng thái riêng:
| Tình huống | Hiện |
|---|---|
| Đã hủy kết bạn | Thanh nhập thay bằng "Các bạn không còn là bạn bè" + nút Kết bạn lại (nếu được phép) |
| Người kia đặt "Không ai được nhắn riêng" | "{tên} đang tắt tin nhắn riêng" |
| Bạn bị chặn bởi người kia | Gửi trả `CHAT_DM_NOT_ALLOWED` như trường hợp trên, không nói là bị chặn |

### 3.11 Nhóm — CW16, CW17

- Hội thoại nhóm: đầu có ←, biểu tượng nhóm, tên, "n thành viên · m đang chơi", ⓘ mở `group_info`.
- `group_info` là panel bên phải (L2 phụ, rộng 320 dp) trên phần đảo còn thấy: danh sách thành viên + vai trò, nút Mời bạn, Đổi tên, Tắt thông báo, Rời nhóm; chủ nhóm và quản trị thấy thêm ⋯ trên từng người (Loại, Phong quản trị, Chuyển chủ nhóm), Giải tán nhóm.
- Có `@tên` trong nhóm (≤ 3 mỗi tin), không có `@tất cả`.
- `group_create`: ô tên (3–24, đếm ký tự), danh sách bạn bè có ô chọn, dòng "đã chọn n, tối đa 19", nút Tạo nhóm khóa tới khi đủ 2 người và có tên. Bạn bè không nhận mời nhóm thì dòng mờ với lý do "Không nhận lời mời nhóm".

### 3.12 Tab Hệ thống — CW18

| Mã | Loại | Nội dung | Khi chạm |
|---|---|---|---|
| `chat_system.filter` | C-01b ×4 | Tất cả · Thông báo · Cá nhân · Tin vui | Lọc |
| `chat_system.card` | C-08 | Biểu tượng, tiêu đề đậm, nhóm · giờ, nút hành động tùy loại; vạch trái màu theo loại (cảnh báo vàng, thông tin lam, cá nhân lục, tin vui vàng brand) | Nút: Xem (điểm vào sâu), Nhắn tin, Vào nhóm/Từ chối, Mở hộp thư, Khiếu nại |
| `chat_system.pinned` | C-08 + 📌 | Thông báo vận hành đang ghim (tối đa 2), luôn ở đầu tới khi hết hạn | — |

Loại tin hệ thống:

| Nhóm | Loại | Ví dụ | Nút |
|---|---|---|---|
| Thông báo | `ops_announce` | Bảo trì, sự kiện bắt đầu, bản cập nhật, thay đổi điều khoản | Xem |
| Cá nhân | `friend_accepted` | "Bảo Ngọc đã đồng ý kết bạn" | Nhắn tin |
| Cá nhân | `group_invite` | "Minh Khoa mời bạn vào nhóm Săn Trứng Hiếm" | Vào nhóm · Từ chối |
| Cá nhân | `alliance_invite`, `alliance_application_result` | Theo D16.05 | Xem |
| Cá nhân | `report_resolved` | "Báo cáo của bạn đã được xử lý" | — |
| Cá nhân | `sanction` | "Bạn bị cấm chat 1 ngày: Quấy rối" | Khiếu nại |
| Cá nhân | `mail_reward` | "Có quà trong Hộp thư" | Mở hộp thư |
| Tin vui | `good_news` | "Lan Vy vừa tiến hóa rồng lên E4" (CH01 §2.2) | — |

Kênh chỉ đọc: không có thanh nhập; đáy panel là dòng "Kênh chỉ đọc. Phần thưởng luôn nằm trong Hộp thư."

### 3.13 Bạn bè và Quyền riêng tư

Màn `social` (CW19–CW21), thẻ `friend_card` (CW22) và Cài đặt › Quyền riêng tư (CW23) đặc tả ở [CH06](CH06-Friends.md).

## 4. Bàn phím ở màn ngang — CW03

Bàn phím Android ở màn ngang chiếm ~50–60% chiều cao. Thiết kế:

1. Dùng ô nhập trong game (TextMeshPro input) và đọc chiều cao vùng bàn phím mỗi khung khi bàn phím mở (`TouchScreenKeyboard.area` hoặc plugin đọc `WindowInsets` IME). Không dùng ô nhập toàn màn hình mặc định của hệ thống trừ khi đọc được vùng bàn phím thất bại.
2. Khi bàn phím mở: panel co lại phía trên bàn phím; đầu panel thu thành 40 dp ("Liên minh" + "Thu gọn"); danh sách giữ **1–2 tin cuối**; thanh nhập dính sát mép trên bàn phím.
3. Cảnh đảo phía sau không đổi kích thước, không di chuyển camera.
4. Nút Gửi trên bàn phím (IME action "send") gửi tin; xuống dòng không cho phép (tin 1 dòng logic, hiển thị tự xuống dòng).
5. Đóng bàn phím (Back hoặc chạm danh sách) thì panel về cỡ đầy, giữ chữ đang gõ. Đóng panel thì giữ bản nháp theo kênh trong bộ nhớ tới khi thoát app.
6. Fallback: nếu thiết bị không báo vùng bàn phím, dùng chế độ ô nhập hệ thống (`hideInput = false`), panel không co.

## 5. Trạng thái và câu chữ

Cách viết theo [UX06 §6](../06-UX-UI/UX06-States-Feedback-Copy.md#6-câu-chữ): chuyện gì xảy ra, làm gì tiếp; không chấm than cho lỗi.

| Trạng thái | Hiện ở | Câu chữ (vi) | Khung |
|---|---|---|---|
| Trống | danh sách | "Chưa có tin nào. Chào cả liên minh nhé." + nút "👋 Chào cả nhà!" | CW09 |
| Đang tải | danh sách | 3 dòng xương C-26 | — |
| Lỗi tải | danh sách | "Không tải được tin. Thử lại" | — |
| Đang gửi | tin của bạn, mờ 60% | "⏳ Đang gửi" | CW08 |
| Gửi lỗi mạng | tin của bạn | "⚠ Không gửi được · Thử lại" | CW08 |
| Bị chặn gửi: thông tin cá nhân, liên kết | tin của bạn (chỉ bạn thấy) | "⚠ Không gửi: có số điện thoại hoặc liên kết" | CW08 |
| Bị chặn gửi: từ cấm nặng | tin của bạn | "⚠ Không gửi: tin vi phạm quy tắc trò chuyện" | — |
| Trùng lặp | toast | "Bạn vừa gửi tin này rồi." | — |
| Giới hạn tốc độ | nút Gửi | Vòng đếm ngược + số giây; không toast | CW08 |
| Bị cấm chat | thay thanh nhập | "Bạn bị cấm chat đến {HH:mm} {hôm nay/ngày}" + "Lý do: {lý do} ({tự động/quản trị liên minh/đội kiểm duyệt})" + Khiếu nại | CW08 |
| Tin bị quản trị ẩn | thay thân tin | "Tin nhắn đã bị ẩn bởi quản trị liên minh" (nghiêng, chữ phụ) | CW08 |
| Tin bị đội kiểm duyệt ẩn | thay thân tin | "Tin nhắn đã bị ẩn vì vi phạm quy tắc" | — |
| Tin người gửi xóa | thay thân tin | "Tin đã được người gửi xóa" | — |
| Người gửi đã xóa tài khoản | tên | "Người chơi đã rời", thân "Tin đã bị xóa" | — |
| Mất mạng | banner chung C-19 | Nút Gửi đổi nhãn "Chờ mạng"; **không** xếp hàng tin chờ gửi | — |
| Vừa rời liên minh | panel | Đóng panel, toast "Bạn đã rời liên minh." Nút 💬 ẩn | — |
| Bị loại khỏi liên minh | panel | Như trên, câu "Bạn không còn ở liên minh {tên}." | — |
| Phòng thế giới đông | thanh nhập | "Phòng đang đông, thử lại sau ít giây" (`CHAT_ROOM_BUSY`) | — |
| Chưa đủ điều kiện gửi Thế giới | thanh nhập | "Bạn gửi được ở kênh Thế giới từ Nhà chính 6." | — |
| Nhóm còn 2 người | thanh nhập | "Nhóm cần ít nhất 3 người. Mời bạn" | — |
| Liên minh giải tán | panel | Chỉ đọc 24 giờ (D16.43), thanh nhập thay bằng "Liên minh sẽ giải tán lúc {giờ}" | — |

**CH.12 Không xếp hàng tin khi mất mạng.** Tin chờ gửi lâu rồi bật ra sau vài phút làm lệch ngữ cảnh. Tin gửi lúc mất mạng hiện ngay trạng thái "Không gửi được · Thử lại".

## 6. Tin nhắn nhanh

8 câu ở trang 1, 8 biểu cảm vẽ sẵn ở trang 2. Mỗi câu có khóa bản địa hóa `chat.quick.<id>`; **máy chủ chỉ lưu id**, người nhận thấy câu theo ngôn ngữ của mình. Vì vậy tin nhắn nhanh không cần lọc và an toàn cho người dưới 16.

| Id | vi | en |
|---|---|---|
| `hello` | 👋 Chào cả nhà! | 👋 Hi everyone! |
| `thanks` | 🙏 Cảm ơn nhé! | 🙏 Thanks! |
| `need_help` | 🔨 Ai giúp mình với? | 🔨 Can someone help? |
| `helped` | ✅ Đã giúp rồi | ✅ Helped! |
| `boss_go` | ⚔ Đánh boss thôi! | ⚔ Let's hit the boss! |
| `later` | ⏰ Mình vào sau | ⏰ Back later |
| `agree` | 👍 Đồng ý | 👍 Agreed |
| `nice` | 😄 Hay quá! | 😄 Nice! |

Biểu tượng trong câu là sprite trong atlas, không phải emoji Unicode (CH.04). Danh sách câu nằm trong cấu hình server (`config_versions`) nên đổi được không cần bản cập nhật.

## 7. Luồng

### F-C1 Lần đầu mở
Đủ điều kiện → nút 💬 xuất hiện kèm chấm "Mới" (UX06 §5.1) → chạm → `chat_panel` + `chat_rules` (L4) → "Đã hiểu" (`chat.ack_rules`) → ô nhập dùng được. "Để sau" → đọc được, ô nhập hiện "Đọc quy tắc để bắt đầu trò chuyện" (chạm mở lại `chat_rules`).

### F-C2 Gửi tin
1. Gõ, chạm ➤. Client kiểm: không trống sau khi cắt khoảng trắng, ≤ 200 ký tự, không trong thời gian chờ.
2. Client tạo `request_id` (UUID), thêm tin vào danh sách ở trạng thái "Đang gửi" (lạc quan), xóa ô nhập.
3. `chat.send` trả `{message_id, created_at, body_shown}`. Client thay tin tạm bằng tin thật (cùng `request_id`), dùng `body_shown` (có thể đã bị che).
4. Bản phát Realtime của chính tin này đến sau thì bỏ qua (khớp `request_id`).
5. Lỗi: xem bảng §5. Lỗi mạng hoặc hết thời gian chờ 8 giây → "Không gửi được · Thử lại"; thử lại dùng **cùng** `request_id` nên không thành hai tin (D23 idempotency).

Số chạm: 1 chạm mở panel, gõ, 1 chạm gửi.

### F-C3 Báo cáo và chặn
Giữ tin → ⚑ Báo cáo → chọn lý do → (bật sẵn) chặn → Gửi → toast. Tin của người đó biến khỏi danh sách của bạn ngay. Tổng: 4 chạm.

### F-C4 Bị cấm chat
Máy chủ trả `CHAT_MUTED` hoặc phát sự kiện `sanction` → thanh nhập đổi thành `muted_bar`; tin đang gõ giữ lại trong ô (ẩn) để không mất chữ. Hết hạn → thanh nhập trở lại không cần tải lại.

### F-C5 Mở lại sau khi vắng
Mở panel → tải `chat.history?after=<last_read_id>` (tối đa 50) → nếu còn nhiều hơn, hiện vạch "Tin mới" ở đầu trang và "Tải tin cũ hơn" khi cuộn lên → vào kênh Realtime. Chi tiết ở [CH04 §5](CH04-Backend.md#5-đường-đi-của-một-tin).

### F-C7 Làm quen ở Thế giới rồi nhắn riêng
Kênh Thế giới → giữ tin → ＋ Kết bạn (`source=world`) → người kia đồng ý ở `social` › Lời mời → bạn nhận tin Hệ thống "đã đồng ý" → Nhắn tin → hội thoại riêng. Không có đường tắt nhắn riêng cho người lạ (CH.08).

### F-C8 Lập nhóm
Tin nhắn → ＋ Nhóm mới → đặt tên, chọn ≥ 2 bạn → Tạo nhóm → bạn được chọn nhận lời mời ở Hệ thống → ai bấm Vào nhóm thì thành thành viên; nhóm gửi được tin khi có 3 người.

### F-C6 Quản trị ẩn tin
Trưởng/Phó giữ tin → 🙈 Ẩn → toast "Đã ẩn · Hoàn tác" (5 giây) → mọi người thấy câu thay thế. Hoàn tác trong 5 giây gọi `chat.mod_unhide`. Sau 5 giây chỉ Trưởng gỡ được trong nhật ký liên minh.

## 8. Âm thanh, rung, chuyển động

- Panel trượt vào từ trái `motion.panel` 200 ms; giảm chuyển động thì mờ dần 100 ms.
- Tin mới đến: không animation khi đang ở cuối danh sách ngoài một lần mờ 100 ms; đang cuộn lên thì chỉ cập nhật `new_pill`.
- Âm tin mới mặc định tắt (D22.29); bật thì tối đa 1 âm mỗi 5 giây. Không rung cho tin. Rung 20 ms cho lỗi gửi theo UX05 §1.8.
- Thẻ nhắc tên trên đảo: trượt 150 ms, hiện 4 giây.
