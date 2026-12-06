# CH06 — Quản lý bạn bè

**Thuộc [khung chat](README.md).** Bạn bè là nền cho tin riêng và nhóm (CH.08). Bạn bè **không** cho lợi ích gameplay: không tặng tài nguyên (D16, D17.27), không buff, không điểm thân thiết. Mục đích là tìm lại người mình muốn chơi cùng.

Wireframe: CW19–CW23.

---

## 1. Quy tắc

| Mã | Quy tắc | Giá trị baseline |
|---|---|---|
| F.01 | Bạn bè là quan hệ **hai chiều**: một người gửi lời mời, người kia đồng ý | — |
| F.02 | Trần bạn bè | 100 người, không tăng bằng tiền |
| F.03 | Lời mời đang chờ đã gửi | Tối đa 20; tối đa 30 lời mời gửi mỗi ngày |
| F.04 | Lời mời đang chờ đã nhận | Giữ tối đa 100; quá thì lời mời cũ nhất tự hết hạn |
| F.05 | Lời mời hết hạn | 14 ngày |
| F.06 | Từ chối | Không báo cho người gửi; người gửi thấy lời mời "đã hết hạn" khi tới hạn. Không gửi lại cho cùng người trong 7 ngày |
| F.07 | Hủy kết bạn | Không báo; hai bên mất quyền nhắn riêng ngay; hội thoại cũ chỉ đọc 7 ngày rồi ẩn |
| F.08 | Chặn | Chặn = hủy kết bạn + hủy lời mời hai chiều + không thể gửi lời mời mới + ẩn tin ở mọi kênh (CH03 §7) |
| F.09 | Cùng khu vực | Chỉ kết bạn trong cùng `region_profile` (CH.07) |
| F.10 | Tuổi | Theo bảng CH01 §4: dưới 18 mặc định chỉ nhận lời mời từ người cùng liên minh; `vn` < 16 khóa ở mức đó |
| F.11 | Tài khoản khách | Chưa liên kết thì không có bạn bè (cùng điều kiện với chat) |
| F.12 | Xóa tài khoản | Xóa mọi quan hệ bạn bè, lời mời, ghi chú tên của người đó; bạn bè của họ thấy người đó biến khỏi danh sách |

## 2. Cách thêm bạn

| Cách | Ở đâu | Ghi chú |
|---|---|---|
| **Mã người chơi** | Bạn bè › Thêm bạn (CW21) | Mã 8 ký tự dạng `DRV-XXXX-XX`, không chứa UID, đổi được 1 lần/30 ngày (khi bị làm phiền). Cùng mã ở Cài đặt › Hỗ trợ |
| Từ tin chat | Menu tin › Xem hồ sơ thủ lĩnh › Kết bạn | Mọi kênh |
| Từ danh sách thành viên liên minh | `alliance` › Thành viên › ⋯ › Kết bạn | |
| Từ thành viên nhóm | Thông tin nhóm › tên › Kết bạn | |
| Từ kết quả PvP/phòng thủ (P3) | Báo cáo trận › tên đối thủ | Chỉ khi đối thủ cho phép lời mời từ Mọi người |
| **Gợi ý** | Bạn bè › Thêm bạn › Gợi ý | Cùng liên minh chưa là bạn; người vừa trò chuyện với bạn ở Thế giới trong 24 giờ (cả hai đều gửi ít nhất 1 tin cách nhau ≤ 10 phút). Chỉ gợi ý người bật "Hiện trong gợi ý" và ≥ 18 tuổi (hoặc cùng liên minh) |

**CH.40 Không tìm theo tên.** Tên thủ lĩnh không duy nhất (D01-Detail) và tìm theo tên cho phép dò tìm người lạ. Chỉ có mã người chơi và các lối từ ngữ cảnh.

## 3. Danh sách bạn bè (CW19)

| Mã | Loại | Nội dung | Trạng thái | Khi chạm |
|---|---|---|---|---|
| `social.friends.search` | ô chữ | Tìm **trong** danh sách bạn (tên, ghi chú) | — | Lọc tại chỗ |
| `social.friends.sort` | C-01b | Sắp xếp: Hoạt động · Tên · Ngày kết bạn | — | — |
| `social.friends.row` | C-09 72 dp | Avatar, ★ nếu ghim, tên (hoặc ghi chú tên), Nc, tag liên minh, trạng thái | đang chơi (●, chữ xanh) · "x phút/giờ trước" · "> 1 ngày" · "Ẩn trạng thái" | Mở `friend_card` |
| `social.friends.row.msg` | C-02 | 💬 | ẩn nếu bạn là `vn` < 16 hoặc người kia tắt nhắn riêng | Mở hội thoại riêng |
| `social.friends.row.more` | C-02 | ⋯ | — | Mở `friend_card` |
| `social.friends.count` | chữ | 24/100 | — | — |

Thứ tự mặc định: ghim trước, rồi đang chơi, rồi theo lần hoạt động gần nhất. Danh sách ảo hóa (D21.44); 100 dòng tải một lần (≤ 8 KB).

**Trạng thái hoạt động** thô theo D16.12: "Đang chơi" (heartbeat trong 5 phút), "x phút trước" (< 1 giờ), "x giờ trước" (< 24 giờ), "> 1 ngày". Không bao giờ hiện giờ chính xác, thiết bị, vị trí.

## 4. Thẻ bạn bè `friend_card` (CW22)

L4. Hồ sơ công khai theo D01-Detail (tên, avatar, cấp, danh hiệu, liên minh) cộng "Bạn bè từ dd/mm". Đây là biến thể bạn bè của thẻ hồ sơ người chơi dùng chung [S84 `player_card`](../06-UX-UI/screens/S84-player-card.md).

| Nút | Điều kiện | Tác dụng |
|---|---|---|
| 💬 Nhắn tin | Cả hai cho phép nhắn riêng | Mở hội thoại riêng |
| 👥 Mời vào nhóm | Bạn ở trong nhóm còn chỗ, người kia cho phép mời nhóm | Chọn nhóm → `group.invite` |
| 🛡 Mời vào liên minh | Bạn là Trưởng/Phó/Điều phối có quyền mời (D16.06), người kia chưa có liên minh, đủ nhà chính 5 | Gửi lời mời liên minh theo D16.05 |
| ✎ Ghi chú tên | — | Đặt tên riêng ≤ 16 ký tự, chỉ bạn thấy, qua bộ lọc tên |
| ★ Ghim / Bỏ ghim | Tối đa 10 bạn ghim | Đưa lên đầu danh sách |
| 🔕 Tắt thông báo | — | Không đẩy thông báo tin riêng từ người này (vẫn có huy hiệu) |
| Hủy kết bạn | — | Hộp xác nhận C-15 "Hủy kết bạn với {tên}?" |
| ⛔ Chặn | — | Hộp xác nhận, F.08 |
| ⚑ Báo cáo | — | Báo cáo hồ sơ: tên không phù hợp, mạo danh, quấy rối (gom vào hồ sơ CH03 §4) |

## 5. Lời mời (CW20)

- **Đã nhận:** mỗi dòng có nguồn ("Từ kênh Thế giới", "Cùng liên minh", "Qua mã người chơi"), thời gian, hạn còn lại; nút Từ chối, Đồng ý. Nút "Từ chối tất cả" khi ≥ 5 lời mời.
- **Đã gửi:** dòng có nút Hủy; bộ đếm `n/20`.
- Huy hiệu số trên tab Lời mời và trên nút 👥 Bạn bè ở tab Tin nhắn = số lời mời đã nhận chưa xử lý. Không có thông báo đẩy cho lời mời kết bạn (tránh làm phiền); có một dòng trong kênh Hệ thống khi lời mời **của bạn** được đồng ý.
- Đồng ý khi một trong hai đã đủ 100 bạn: `FRIEND_LIMIT` ("Danh sách bạn của {ai} đã đầy").
- Hai người gửi lời mời cho nhau cùng lúc: máy chủ tự ghép thành bạn bè.

## 6. Quyền riêng tư (CW23)

Tab mới **Quyền riêng tư** trong `settings` (sau Trò chuyện).

| Mục | Lựa chọn | Mặc định ≥ 18 | Mặc định < 18 |
|---|---|---|---|
| Ai được gửi lời mời kết bạn | Mọi người · Cùng liên minh · Không ai | Mọi người | Cùng liên minh (`vn` < 16: khóa) |
| Ai được nhắn riêng cho bạn | Chỉ bạn bè · Không ai | Chỉ bạn bè | Chỉ bạn bè (`vn` < 16: không có) |
| Ai được mời bạn vào nhóm | Bạn bè · Không ai | Bạn bè | Bạn bè (`vn` < 16: không có) |
| Ai thấy bạn đang chơi | Bạn bè · Cùng liên minh · Không ai | Bạn bè | Bạn bè |
| Hiện trong gợi ý kết bạn | Bật/tắt | Bật | Tắt, khóa |
| Chia sẻ tin vui với bạn bè | Bật/tắt | Tắt | Tắt |
| Ai được xem đảo của bạn ([S87](../06-UX-UI/screens/S87-island-visit.md)) | Bạn bè và liên minh · Chỉ liên minh · Không ai | Bạn bè và liên minh | Chỉ liên minh |

"Ai thấy bạn đang chơi = Không ai" là hai chiều: bạn cũng không thấy trạng thái của người khác (tránh dùng tính năng để rình người khác mà không bị thấy lại).

## 7. Nhóm

| Mã | Quy tắc | Giá trị |
|---|---|---|
| G.01 | Ai tạo được | Người có ≥ 2 bạn bè, đủ điều kiện nhóm theo CH01 §4 |
| G.02 | Kích thước | 3–20 người |
| G.03 | Số nhóm | Tham gia tối đa 10, tạo tối đa 3 |
| G.04 | Tên nhóm | 3–24 ký tự, qua bộ lọc tên; không cần duy nhất |
| G.05 | Vai trò | Chủ nhóm (1), Quản trị (tối đa 3), Thành viên |
| G.06 | Mời | Chỉ mời **bạn bè của người mời**; người được mời nhận lời mời trong kênh Hệ thống với nút Vào nhóm / Từ chối; hết hạn 7 ngày |
| G.07 | Dưới 18 | Chỉ vào được nhóm mà **mọi** thành viên đều là bạn của mình; máy chủ kiểm lại mỗi khi có người mới vào, nếu vi phạm thì lời mời cho người mới bị từ chối `GROUP_MINOR_RULE` |
| G.08 | Quản trị | Chủ nhóm và Quản trị: mời, loại thành viên, ẩn tin, đổi tên. Chủ nhóm: phong/gỡ Quản trị, chuyển chủ, giải tán |
| G.09 | Chủ nhóm rời | Phải chuyển chủ trước; chủ nhóm vắng 30 ngày thì tự chuyển cho Quản trị hoạt động gần nhất, không có thì thành viên hoạt động gần nhất |
| G.10 | Giải tán | Xác nhận C-15; hội thoại chỉ đọc 7 ngày rồi ẩn |
| G.11 | Còn 2 người | Nhóm vẫn tồn tại nhưng không gửi được tin mới cho tới khi có người thứ ba ("Nhóm cần ít nhất 3 người") |
| G.12 | Thông báo | Mỗi người tắt thông báo nhóm riêng (`🔕`) |

Tạo nhóm: `group_create` (CW17) — tên + chọn bạn bè (tối thiểu 2) → `group.create`. Thông tin nhóm: `group_info` (CW16), panel bên phải.

## 8. Backend

### 8.1 Schema
```sql
create table game.friend_requests (
  id bigint generated always as identity primary key,
  from_uid uuid not null, to_uid uuid not null,
  source text not null,            -- code | world | alliance | group | battle | suggestion
  status text not null default 'pending' check (status in ('pending','accepted','declined','cancelled','expired')),
  created_at timestamptz not null default now(), expires_at timestamptz not null, resolved_at timestamptz,
  check (from_uid <> to_uid)
);
create unique index on game.friend_requests (from_uid, to_uid) where status = 'pending';
create index on game.friend_requests (to_uid, status, created_at desc);

create table game.friendships (            -- một hàng mỗi cặp, uid_a < uid_b
  uid_a uuid not null, uid_b uuid not null, since timestamptz not null default now(),
  primary key (uid_a, uid_b), check (uid_a < uid_b)
);
create index on game.friendships (uid_b);

create table game.friend_prefs (           -- dữ liệu riêng của từng phía
  owner_uid uuid not null, friend_uid uuid not null,
  nickname text, pinned boolean not null default false, muted boolean not null default false,
  primary key (owner_uid, friend_uid)
);

create table game.friend_decline_cooldown (from_uid uuid, to_uid uuid, until timestamptz, primary key (from_uid, to_uid));

create table game.player_codes (
  uid uuid primary key, code text not null unique, rotated_at timestamptz not null default now()
);

create table game.privacy_settings (
  uid uuid primary key,
  friend_requests_from text not null default 'everyone',   -- everyone | alliance | nobody
  dm_from text not null default 'friends',                 -- friends | nobody
  group_invites_from text not null default 'friends',
  presence_visible_to text not null default 'friends',     -- friends | alliance | nobody
  suggestable boolean not null default true,
  share_good_news boolean not null default false
);

create table game.presence (
  uid uuid primary key, last_seen_at timestamptz not null    -- cập nhật theo heartbeat session hiện có (60 giây), không thêm request
);

create table game.chat_groups (
  id uuid primary key default gen_random_uuid(),
  name text not null, owner_uid uuid not null, region_profile text not null,
  chat_epoch int not null default 0, created_at timestamptz not null default now(), disbanded_at timestamptz
);
create table game.chat_group_members (
  group_id uuid not null, uid uuid not null,
  role text not null check (role in ('owner','admin','member')),
  joined_at timestamptz not null default now(), muted boolean not null default false,
  primary key (group_id, uid)
);
create index on game.chat_group_members (uid);
create table game.group_invites (
  id bigint generated always as identity primary key, group_id uuid not null,
  from_uid uuid not null, to_uid uuid not null, status text not null default 'pending',
  created_at timestamptz not null default now(), expires_at timestamptz not null
);
```

Giá trị mặc định của `privacy_settings` cho dưới 18 được ghi khi tạo hàng theo `age_band` (bảng §6).

### 8.2 Endpoint

| Endpoint | Việc | Lỗi riêng |
|---|---|---|
| `friend.request` | `target` (mã người chơi hoặc `uid_ref` từ ngữ cảnh), `source` | `FRIEND_SELF`, `FRIEND_ALREADY`, `FRIEND_REQUEST_PENDING`, `FRIEND_REQUEST_LIMIT`, `FRIEND_LIMIT`, `FRIEND_NOT_ALLOWED` (quyền riêng tư, chặn, khác khu vực, tuổi), `FRIEND_COOLDOWN`, `FRIEND_CODE_NOT_FOUND` |
| `friend.respond` | `request_id`, `accept` | `FRIEND_LIMIT`, `FRIEND_REQUEST_GONE` |
| `friend.cancel` | `request_id` | `FRIEND_REQUEST_GONE` |
| `friend.remove` | `friend_uid` | `NOT_OWNED` |
| `friend.list` (RPC đọc) | — | Bạn bè + `friend_prefs` + trạng thái thô theo quyền riêng tư |
| `friend.requests` (RPC đọc) | — | Đã nhận, đã gửi |
| `friend.suggestions` (RPC đọc) | — | Tối đa 10 |
| `friend.set_pref` | `friend_uid`, `nickname?`, `pinned?`, `muted?` | `FRIEND_PIN_LIMIT`, `NAME_REJECTED` |
| `player_code.get` / `player_code.rotate` | — | `CODE_ROTATE_COOLDOWN` |
| `privacy.get` / `privacy.set` | Các khóa §6 | `CHAT_SETTING_LOCKED` |
| `group.create` | `name`, `member_uids[]` (≥ 2, đều là bạn) | `GROUP_LIMIT`, `GROUP_SIZE`, `NAME_REJECTED`, `GROUP_MINOR_RULE` |
| `group.invite` / `group.respond` | | `GROUP_FULL`, `GROUP_NOT_FRIEND`, `GROUP_MINOR_RULE`, `FRIEND_NOT_ALLOWED` |
| `group.leave` / `group.kick` / `group.set_role` / `group.transfer` / `group.rename` / `group.disband` / `group.mute` | | `GROUP_ROLE_REQUIRED`, `GROUP_OWNER_MUST_TRANSFER` |

Mọi endpoint theo envelope và idempotency D23. `friend.respond` khóa hai hàng `accounts` theo thứ tự UID (D23.16) để không vượt trần 100 khi hai lời mời được đồng ý cùng lúc.

### 8.3 Sự kiện sinh ra
- Đồng ý kết bạn → tin `system_user:<from_uid>` "{tên} đã đồng ý kết bạn" (nút Nhắn tin).
- Mời nhóm → tin `system_user:<to_uid>` có nút Vào nhóm / Từ chối.
- Hủy kết bạn, chặn → không có tin.
- Mọi thay đổi bạn bè tăng `revision` của tài khoản để `session.delta` mang huy hiệu lời mời và danh sách mới.

## 9. Analytics (không có UID người khác)

`friend_request_sent {source}`, `friend_request_resolved {result, age_hours_bucket}`, `friend_removed`, `friend_count_bucket` (ngày), `group_created {size}`, `group_left {reason}`, `player_code_rotated`. Chỉ số: tỷ lệ người có ≥ 1 bạn sau 7 ngày từ khi mở tính năng; giữ chân D30 theo số bạn (quan sát).

## 10. Ca kiểm thử bổ sung

| # | Ca | Kỳ vọng |
|---|---|---|
| T60 | Gửi lời mời bằng mã sai | `FRIEND_CODE_NOT_FOUND`, không lộ mã đó có tồn tại ở khu vực khác hay không |
| T61 | Hai người mời nhau cùng lúc | Thành bạn bè đúng một lần |
| T62 | 101 người đồng ý cùng lúc khi đang 99 bạn | Đúng 1 thành công, còn lại `FRIEND_LIMIT` |
| T63 | 16 tuổi `global`, người lạ ngoài liên minh gửi lời mời | `FRIEND_NOT_ALLOWED` |
| T64 | Chặn người đang là bạn | Mất bạn, hội thoại riêng ẩn, lời mời mới bị từ chối |
| T65 | Dưới 18 được mời vào nhóm có người không là bạn | `GROUP_MINOR_RULE` |
| T66 | Chủ nhóm rời khi chưa chuyển | `GROUP_OWNER_MUST_TRANSFER` |
| T67 | Hủy kết bạn | Hội thoại riêng chỉ đọc, sau 7 ngày ẩn |
| T68 | Ẩn trạng thái "Không ai" | Không thấy trạng thái người khác, người khác thấy "Ẩn trạng thái" |
| T69 | `vn` thêm mã của người `global` | `FRIEND_CODE_NOT_FOUND` (CH.07) |
