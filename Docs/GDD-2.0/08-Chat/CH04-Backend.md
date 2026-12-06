# CH04 — Backend xử lý bên trong

**Thuộc [khung chat](README.md).** Theo khung máy chủ [D23 chi tiết](../03-Tech/D23-Server-Detail.md): ba schema `public` (view đọc, có RLS), `game` (bảng có thẩm quyền, client không chạm), `ops` (cấu hình, audit). Client đọc qua view/RPC và ghi qua Edge Function (D23.10–11). Phần Realtime theo tài liệu Supabase truy cập 2026-12-06 ([Broadcast](https://supabase.com/docs/guides/realtime/broadcast), [Authorization](https://supabase.com/docs/guides/realtime/authorization), [Limits](https://supabase.com/docs/guides/realtime/limits)).

---

## 1. Kiến trúc

~~~text
 Unity client                     Supabase (production hoặc production-vn)
 ─────────────                    ───────────────────────────────────────────
 [chat_panel] ──HTTPS──► Edge Function chat.send
      ▲                     │ 1. JWT → uid, session_epoch, profile, cờ
      │                     │ 2. quyền, cấm chat, giới hạn tốc độ
      │                     │ 3. chuẩn hóa + lọc (ops.chat_terms, cache)
      │                     │ 4. transaction: insert game.chat_messages
      │                     │                 + command_receipts
      │                     │ 5. realtime.send ×2 (bản std, bản strict)
      │                     ▼
      │              Postgres ──logical replication──► Realtime
      │                                                   │
      └────────── WebSocket, kênh riêng tư ◄──────────────┘
                  chat:a:<alliance_id>:<epoch>:<std|strict>
                  (RLS trên realtime.messages kiểm thành viên)

 Mở panel: RPC public.chat_history (phân trang cursor) → rồi mới vào kênh Realtime.
 Panel đóng: không giữ WebSocket chat (D23.31); số chưa đọc đi theo session.delta.
~~~

**CH.30 Broadcast, không dùng Postgres Changes.** Postgres Changes kiểm RLS cho từng người nghe trên từng thay đổi và chạy một luồng, khó mở rộng; Broadcast từ CSDL (`realtime.send`) gửi đúng payload đã chọn, kênh riêng tư kiểm quyền một lần khi vào kênh.

**CH.31 Hai bản tin cho hai nhóm người xem.** Broadcast gửi cùng payload cho mọi người trong kênh. Nếu gửi bản gốc rồi để client che, máy của người dưới 18 vẫn nhận chữ thô (client sửa được). Vì vậy mỗi kênh có hai topic: `std` (bản gốc + vị trí che, client che nếu người xem bật lọc) và `strict` (bản đã che sẵn ở máy chủ). RLS chỉ cho người được phép tắt lọc vào `std`. Chi phí: gấp đôi số lần gửi, không gấp đôi số tin tới tay (mỗi người chỉ nghe một topic).

**CH.32 Epoch kênh.** Quyền vào kênh Realtime chỉ được kiểm khi vào kênh. Người bị loại khỏi liên minh có thể còn nghe tới khi rời kênh. Vì vậy topic có `epoch`; mỗi khi có người rời hoặc bị loại, máy chủ tăng `alliances.chat_epoch` và phát sự kiện `rekey` trên topic cũ; client còn là thành viên vào topic mới. RLS chỉ chấp nhận epoch hiện tại, nên topic cũ không nhận thêm tin nào.

## 2. Schema

### 2.1 Tin nhắn
```sql
-- Một hàng mỗi tin. Partition theo tháng để xóa hết hạn bằng DROP PARTITION, không DELETE hàng loạt.
create table game.chat_messages (
  id            bigint generated always as identity,
  channel_key   text   not null,            -- 'alliance:<uuid>' | 'alliance_feed:<uuid>'
  sender_uid    uuid,                       -- null với tin hệ thống
  kind          text   not null check (kind in ('text','quick','system','feed')),
  body          text,                       -- bản gốc đã chuẩn hóa NFKC (kind=text), ≤ 200 grapheme
  mask_spans    int4range[] not null default '{}',  -- vị trí cần che theo code point
  quick_id      text,                       -- kind=quick: khóa chat.quick.<id>
  payload       jsonb,                      -- kind=system|feed: {type, args} để client dựng câu theo ngôn ngữ
  reply_to      bigint,
  mentions      uuid[] not null default '{}',
  request_id    uuid   not null,            -- idempotency từ client
  region_profile text  not null,            -- global | vn, phải khớp liên minh
  created_at    timestamptz not null default now(),
  hidden_state  text check (hidden_state in ('mod','staff','auto_review','sender_deleted')),
  hidden_by     uuid,
  hidden_at     timestamptz,
  primary key (created_at, id)
) partition by range (created_at);

create unique index on game.chat_messages (sender_uid, request_id, created_at);
create index chat_by_channel on game.chat_messages (channel_key, id desc);
create index chat_by_sender  on game.chat_messages (sender_uid, created_at desc);
```

Ghi chú:
- `body` lưu bản gốc; bản che dựng khi đọc từ `mask_spans` (hàm `game.chat_masked(body, mask_spans)`), không lưu hai bản.
- Tin hệ thống và thẻ Hoạt động lưu `payload` có cấu trúc (ví dụ `{"type":"help_request","job_id":…, "by":"<uid>", "target":"main_hall", "level":9}`), không lưu câu chữ, để bản địa hóa ở client và cập nhật tiến độ thẻ theo `job_id`.
- Unique theo `(sender_uid, request_id)` phải có `created_at` vì bảng partition; Edge Function tra receipt trước (§2.4) nên trùng giữa hai partition không xảy ra trong thực tế.

### 2.2 Đã đọc, chặn, cấm, báo cáo
```sql
create table game.chat_read_state (
  uid uuid not null, channel_key text not null, last_read_id bigint not null default 0,
  updated_at timestamptz not null default now(), primary key (uid, channel_key)
);

create table game.chat_blocks (
  blocker_uid uuid not null, blocked_uid uuid not null, created_at timestamptz not null default now(),
  primary key (blocker_uid, blocked_uid), check (blocker_uid <> blocked_uid)
);

create table game.chat_sanctions (
  id bigint generated always as identity primary key,
  uid uuid not null,
  scope text not null,                    -- 'global' | 'alliance:<uuid>'
  kind text not null check (kind in ('warning','mute','rename','lock')),
  starts_at timestamptz not null default now(),
  ends_at timestamptz,                    -- null = không hết hạn (rename/lock tới khi xử lý)
  reason_code text not null,              -- spam_auto | pii_auto | harassment | scam | …
  source text not null check (source in ('auto','alliance_mod','staff')),
  issued_by uuid, revoked_at timestamptz, revoked_by uuid, appeal_state text,
  created_at timestamptz not null default now()
);
create index on game.chat_sanctions (uid, ends_at);

create table game.chat_reports (
  id bigint generated always as identity primary key,
  reporter_uid uuid not null, reported_uid uuid not null,
  message_id bigint not null, message_created_at timestamptz not null,
  reason text not null, note text,
  context jsonb not null,                 -- 21 tin bản gốc chụp lúc báo cáo
  priority smallint not null,             -- 0 | 1 | 2 (CH03 §4)
  status text not null default 'open' check (status in ('open','actioned','dismissed')),
  case_id bigint,                         -- gom theo người bị báo cáo
  created_at timestamptz not null default now(), resolved_at timestamptz, resolved_by uuid,
  unique (reporter_uid, message_id)
);

create table game.chat_settings (
  uid uuid primary key,
  enabled boolean not null default true,
  filter_on boolean not null default true,
  mention_card boolean not null default true,
  push_mention boolean not null default false,
  rules_ack_version int not null default 0,
  free_text_guardian_ok boolean not null default false   -- vn < 16, do luồng phụ huynh ghi (Q4)
);

create table game.chat_filter_hits (     -- không lưu nội dung; xóa sau 14 ngày
  uid uuid not null, category text not null, at timestamptz not null default now()
);

create table game.alliance_mod_log (
  id bigint generated always as identity primary key,
  alliance_id uuid not null, actor_uid uuid not null, action text not null,
  target_uid uuid, message_id bigint, reason_code text, created_at timestamptz not null default now()
);
```

Thêm vào bảng `game.alliances` của D16/D23 (tên bảng thành viên `memberships` theo D23 §Social; giá trị `age_band` cần chốt cùng D01, ở đây giả định `adult` cho ≥ 18): `alliances.chat_epoch int not null default 0`, `alliances.region_profile text not null`, `alliances.pinned_message_id bigint`.

### 2.3 Cấu hình
```sql
create table ops.chat_terms (
  id bigint generated always as identity primary key,
  version int not null, lang text not null, term text not null,
  category text not null check (category in ('hard','soft','scam','staff','watch')),
  match text not null check (match in ('word','sub')), weight smallint default 1
);
-- Ngưỡng giới hạn tốc độ, câu tin nhắn nhanh, hotline theo khu vực nằm trong ops.config_versions.payload.chat
```

### 2.4 Receipt và đếm tốc độ
- Dùng lại `game.command_receipts(uid, request_id, payload_hash, …)` của D23 cho `chat.send` (idempotency).
- Giới hạn tốc độ đếm bằng truy vấn trên `chat_by_sender` (≤ 60 hàng trong 10 phút, chỉ mục phủ) cộng bảng nhỏ `game.chat_rate_strikes(uid, at)` cho luật "vượt 3 lần trong 10 phút". Không cần Redis ở alpha.

### 2.5 View và RLS
```sql
-- Client không đọc bảng game.*. Đọc qua hàm security definer, kiểm thành viên và chặn ở máy chủ.
create function public.chat_history(p_channel text, p_before bigint default null,
                                    p_after bigint default null, p_limit int default 50)
returns setof jsonb language plpgsql security definer set search_path = '' as $$ … $$;
-- Trả: id, kind, sender {uid_short, name, role, avatar}, body hoặc bản che (theo chat_settings và age_band),
--      mask_spans (chỉ khi được xem bản gốc), quick_id, payload, reply_to {id, sender_name, snippet},
--      created_at, hidden_state (thân rỗng nếu bị ẩn). Bỏ tin của người trong chat_blocks.
-- Thành viên mới: không trả tin có id < (id của tin thứ 50 trước lúc gia nhập).
```

RLS cho Realtime:
```sql
create policy "chat members listen" on realtime.messages
for select to authenticated using (
  realtime.messages.extension = 'broadcast'
  and exists (
    select 1 from game.memberships m                       -- bảng thành viên D23 (Social)
    join game.alliances a on a.id = m.alliance_id
    join game.accounts acc on acc.uid = m.uid
    join game.player_profiles p on p.player_id = m.uid      -- age_band theo D01-Detail
    left join game.chat_settings s on s.uid = m.uid
    where m.uid = (select auth.uid())
      and acc.status = 'active'
      and (select realtime.topic()) =
          'chat:a:' || a.id || ':' || a.chat_epoch || ':' ||
          case when p.age_band <> 'adult' or coalesce(s.filter_on, true) then 'strict' else 'std' end
  )
);
-- Không có policy insert: client không tự phát vào kênh. Chỉ máy chủ gọi realtime.send.
```
Bật "private channels only" trong cài đặt Realtime (tắt truy cập công khai).

## 3. Endpoint

Mỗi endpoint nhận envelope chuẩn D23 (`request_id`, `session_epoch`, `config_version`, `payload`) và trả receipt. Thêm vào bảng endpoint D23-Detail §3, domain **Chat**.

| Endpoint | Payload | Trả về | Lỗi riêng |
|---|---|---|---|
| `chat.send` | `channel_key`, `kind` (`text`/`quick`), `body` hoặc `quick_id`, `reply_to?`, `mentions[]` | `message_id`, `created_at`, `body_shown`, `mask_spans` | `CHAT_DISABLED`, `CHAT_NOT_MEMBER`, `CHAT_RULES_NOT_ACCEPTED`, `CHAT_FREE_TEXT_RESTRICTED`, `CHAT_MUTED`, `CHAT_RATE_LIMIT`, `CHAT_DUPLICATE`, `CHAT_EMPTY`, `CHAT_TOO_LONG`, `CHAT_BLOCKED_CONTENT`, `PLAYTIME_LIMIT` |
| `chat_history` (RPC đọc) | `channel_key`, `before?`, `after?`, `limit ≤ 50` | Tin, `has_more`, `last_read_id` | `CHAT_NOT_MEMBER` |
| `chat.mark_read` | `channel_key`, `last_read_id` | — | Gọi tối đa 1 lần/5 giây, khi đóng panel và khi cuộn tới cuối |
| `chat.unread_summary` | — | `{alliance: n≤99, mention: bool, feed_open: n}` | Cũng được gói trong `session.bootstrap` và `session.delta` |
| `chat.delete_own` | `message_id` | — | `CHAT_DELETE_WINDOW_PASSED` (> 2 phút), `NOT_OWNED` |
| `chat.report` | `message_id`, `reason`, `note?`, `block` | `report_id` | `CHAT_REPORT_DUPLICATE`, `CHAT_REPORT_LIMIT` |
| `chat.block` / `chat.unblock` | `target_uid` | `blocked_count` | `CHAT_BLOCK_LIMIT` |
| `chat.blocklist` | — | Danh sách (tên, uid rút gọn, ngày) | — |
| `chat.mod_hide` / `chat.mod_unhide` | `message_id` | — | `ALLIANCE_ROLE_REQUIRED`, `CHAT_MOD_TARGET_ROLE` |
| `chat.mod_mute` / `chat.mod_unmute` | `target_uid`, `duration` (`1h`/`24h`), `reason_code` | `sanction_id` | `ALLIANCE_ROLE_REQUIRED`, `CHAT_MOD_TARGET_ROLE`, `CHAT_MOD_DAILY_LIMIT` |
| `chat.pin` | `message_id` hoặc `null` | — | `ALLIANCE_ROLE_REQUIRED` |
| `chat.ack_rules` | `version` | — | — |
| `chat.settings_get` / `chat.settings_set` | Các khóa của `chat_settings` (trừ `free_text_guardian_ok`) | Bản đã lưu | `CHAT_SETTING_LOCKED` (dưới 18 tắt lọc) |
| `chat.sanction_history` | — | Hình phạt của chính mình | — |

Tin hệ thống và thẻ Hoạt động **không** có endpoint gửi: các endpoint D16 (`alliance.join`, `alliance.help_request`, `alliance.help_give`, boss, dự án) tự ghi `game.chat_messages` (kind `system`/`feed`) và gọi `realtime.send` trong cùng transaction của chúng.

## 4. Xử lý `chat.send` từng bước

1. Xác thực JWT → `uid`; kiểm `session_epoch`, `accounts.status = active`, cờ `chat.alliance` theo hồ sơ (D23 khung chung bước 1–2).
2. Giới hạn giờ chơi `vn` < 18: đã chạm 60 phút → `PLAYTIME_LIMIT`.
3. Tra `command_receipts(uid, request_id)`: có và cùng hash → trả receipt cũ (thử lại an toàn).
4. Kiểm thành viên của `channel_key` (chỉ `alliance:*`), `rules_ack_version` hiện hành, kênh không ở trạng thái giải tán chỉ đọc.
5. Kiểm `chat_sanctions` còn hiệu lực với scope `global` hoặc `alliance:<id>` → `CHAT_MUTED` kèm `ends_at`, `reason_code`, `source`.
6. `kind=text`: kiểm `chat.free_text` và tuổi (`vn` < 16 cần `free_text_guardian_ok`) → `CHAT_FREE_TEXT_RESTRICTED`. `kind=quick`: `quick_id` phải có trong cấu hình.
7. Giới hạn tốc độ (CH03 §3) → `CHAT_RATE_LIMIT { retry_after_ms }` hoặc `CHAT_DUPLICATE`; ghi strike, đủ 3 thì tự cấm 10 phút.
8. Chuẩn hóa, lọc (CH03 §2): chặn cứng → ghi `chat_filter_hits`, trả `CHAT_BLOCKED_CONTENT { category }`, **không** ghi tin. Che → tính `mask_spans`. Xác thực `mentions` là thành viên; bỏ người đã chặn người gửi.
9. Transaction: insert `chat_messages`, insert `command_receipts`; nếu Q2 bật, insert song song `chat_archive_vn`.
10. Sau commit: `realtime.send` hai lần (§4.1). Lỗi phát không làm hỏng tin (đã lưu); client khác sẽ thấy khi tải lịch sử. Ghi metric lỗi phát.
11. Có `mentions`: ghi `chat_mention_outbox(uid, message_id)` cho thẻ nhắc tên và thông báo đẩy (§6).
12. Trả `{message_id, created_at, body_shown, mask_spans}`.

Mục tiêu thời gian xử lý máy chủ p95 ≤ 150 ms (không tính mạng).

### 4.1 Payload Realtime
```json
{ "event": "msg",
  "payload": {
    "id": 918273, "rid": "7f9c…", "k": "text",
    "s": { "u": "a1b2c3", "n": "Minh Khoa", "r": "leader", "av": "leader_m_02" },
    "b": "@Anh tối nay 20h đánh boss nhé", "m": [],
    "rt": null, "mn": ["d4e5f6"], "t": "2026-12-06T07:05:12Z" } }
```
- Topic `std`: `b` bản gốc, `m` = `mask_spans`. Topic `strict`: `b` đã che, `m` rỗng.
- `s.u` là 6 ký tự đầu của UID băm, đủ để khớp danh sách chặn và nhắc tên trong một liên minh; **không** gửi UID đầy đủ ra kênh.
- Cỡ payload ≤ 1 KB.

Các sự kiện khác trên cùng topic: `hide {id, state}`, `unhide {id}`, `delete {id}`, `pin {id|null}`, `feed_update {id, payload}` (tiến độ thẻ trợ giúp), `member {uid_short, change}`, `rekey {epoch}`, `mute {uid_short, ends_at}` (để client của người bị cấm cập nhật thanh nhập ngay).

## 5. Đường đi của một tin

### 5.1 Mở panel
1. Client đã có `unread_summary` từ `session.delta`.
2. Gọi `chat_history(channel, after=last_read_id, limit=50)`. Nếu `has_more` (vắng lâu), gọi thêm `chat_history(channel, limit=50)` để lấy 50 tin mới nhất và chèn vạch "Tin mới" ở tin đầu của trang đầu tiên; giữa hai trang để khoảng "Tải tin cũ hơn".
3. Tải `chat.blocklist` (bộ nhớ đệm phiên).
4. Vào kênh Realtime `chat:a:<id>:<epoch>:<std|strict>` (supabase-js tương đương trên C#: client `supabase-csharp`/`realtime-csharp`, `private: true`).
5. **Khe hở:** tin đến giữa bước 2 và lúc vào kênh xong. Sau khi `SUBSCRIBED`, gọi lại `chat_history(after=<id lớn nhất đã có>)` một lần. Mọi tin khử trùng theo `id`.

### 5.2 Khi đang mở
- Nhận `msg` → khử trùng theo `id`/`rid` → lọc chặn → thêm vào cuối (hoặc tăng `new_pill`).
- Mất kết nối WebSocket: thử lại backoff 1, 2, 4, 8, tối đa 30 giây có ngẫu nhiên ±20%; vào lại thì làm lại bước 5 của §5.1.
- App xuống nền: rời kênh sau 30 giây ở nền; lên lại thì vào lại như §5.1 bước 4–5.

### 5.3 Đóng panel
- `chat.mark_read(last_id)`; rời kênh Realtime; giải phóng danh sách ngoài 200 tin cuối mỗi kênh.

### 5.4 Số chưa đọc khi panel đóng
- **CH.33** Không giữ WebSocket chat khi panel đóng (D23.31). Số chưa đọc đến theo `session.delta` (gọi khi app trở lại foreground, sau mỗi receipt mutation, và mỗi 60 giây khi đang ở đảo, giãn ra 120 giây nếu không có thay đổi).
- `unread_summary` tính bằng `count(*)` trên `chat_by_channel` với `id > last_read_id`, giới hạn 100 (`limit 100` rồi đếm), cộng cờ `mention` từ `chat_mention_outbox`.
- Thẻ nhắc tên trên đảo vì vậy có thể trễ tới 60 giây khi panel đóng. Chấp nhận ở alpha; nếu playtest thấy cần, P4 cân nhắc một topic cá nhân nhẹ `user:<uid>` chỉ cho sự kiện nhắc tên.

## 6. Thông báo

| Loại | Kênh | Mặc định | Giới hạn | Nội dung đẩy |
|---|---|---|---|---|
| Có người @ bạn | Thẻ trên đảo | Bật | 1 / 30 giây | Tên + 60 ký tự (bản đã che nếu bạn bật lọc) |
| Có người @ bạn khi offline | Đẩy (FCM) | **Tắt**, cờ `chat.push_mention` | 1 / 30 phút; tính vào trần 3 thông báo/ngày; không gửi 22:00–08:00 (UX06 §5.2) | "Minh Khoa nhắc bạn trong liên minh" — **không** kèm nội dung tin |
| `@liênminh` của Trưởng/Phó | Đẩy | Theo cài đặt trên | Như trên | "Trưởng liên minh có thông báo mới" |
| Tin thường | Không đẩy | — | — | D16.40 |
| Thẻ Hoạt động | Hộp thư liên minh gom theo mốc | Theo D16.40 | — | — |

- Không gửi nội dung tin qua FCM (hạ tầng bên thứ ba, có thể hiện trên màn khóa của máy dùng chung).
- Worker `chat.notify` chạy theo cron 1 phút trên `chat_mention_outbox`, gom theo người nhận, kiểm cài đặt, chặn, giờ yên lặng, trần ngày; ghi `notified_at`.
- `vn` < 16: không bao giờ đẩy.

## 7. Mã lỗi mới

Thêm vào `error_catalog.json` khi duyệt. Tất cả `no_side_effect_on_rejection: true`.

| Mã | message_vi | recovery |
|---|---|---|
| `CHAT_DISABLED` | Trò chuyện đang tạm tắt. | `hide_feature` |
| `CHAT_NOT_MEMBER` | Bạn không còn ở liên minh này. | `refresh_state` → đóng panel |
| `CHAT_RULES_NOT_ACCEPTED` | Đọc quy tắc để bắt đầu trò chuyện. | `open_screen:chat_rules` |
| `CHAT_FREE_TEXT_RESTRICTED` | Bạn chỉ dùng được tin nhắn nhanh. | `show_quick_chat` |
| `CHAT_MUTED` | Bạn bị cấm chat đến {ends_at}. | `show_muted_bar` |
| `CHAT_RATE_LIMIT` | Gửi chậm lại một chút. | `cooldown:{retry_after_ms}` (không toast) |
| `CHAT_DUPLICATE` | Bạn vừa gửi tin này rồi. | `toast` |
| `CHAT_EMPTY` | Tin trống. | `inline` |
| `CHAT_TOO_LONG` | Tin dài quá 200 ký tự. | `inline` |
| `CHAT_BLOCKED_CONTENT` | Không gửi: {category}. | `mark_message_blocked` |
| `CHAT_DELETE_WINDOW_PASSED` | Chỉ xóa được trong 2 phút sau khi gửi. | `toast` |
| `CHAT_REPORT_DUPLICATE` | Bạn đã báo cáo tin này. | `toast` |
| `CHAT_REPORT_LIMIT` | Bạn đã gửi nhiều báo cáo. Thử lại sau. | `toast` |
| `CHAT_BLOCK_LIMIT` | Danh sách chặn đã đầy (200). | `open_screen:chat_blocklist` |
| `CHAT_MOD_TARGET_ROLE` | Bạn không quản trị được người này. | `toast` |
| `CHAT_MOD_DAILY_LIMIT` | Hôm nay bạn đã dùng hết lượt cấm chat. | `toast` |
| `CHAT_SETTING_LOCKED` | Cài đặt này luôn bật với tài khoản dưới 18 tuổi. | `inline` |
| `ALLIANCE_ROLE_REQUIRED` | Cần quyền Trưởng hoặc Phó. | `toast` (dùng chung với D16 nếu D16 đã có) |

`{category}` của `CHAT_BLOCKED_CONTENT`: `pii` → "có số điện thoại hoặc liên kết"; `hard`, `scam`, `staff` → "tin vi phạm quy tắc trò chuyện" (không nói từ nào để khỏi dạy cách lách).

## 8. Việc định kỳ

| Việc | Lịch | Làm gì |
|---|---|---|
| `chat.partition_maintain` | Hằng ngày 03:00 UTC | Tạo partition tháng sau; `DROP` partition có toàn bộ tin > 30 ngày (giữ tháng giáp ranh tới khi qua hạn hết). Tin trong báo cáo mở đã nằm trong `chat_reports.context` nên không cần giữ hàng gốc |
| `chat.notify` | Mỗi phút | §6 |
| `chat.sanction_expire` | Mỗi phút | Phát `mute` kết thúc cho kênh liên quan (client tự mở lại thanh nhập) |
| `chat.purge_hits` | Hằng ngày | Xóa `chat_filter_hits`, `chat_rate_strikes` > 14 ngày |
| `chat.report_sla` | Mỗi giờ | Cảnh báo kênh vận hành khi báo cáo P1 mở > 20 giờ, P0 mở > 1 giờ |
| `chat.archive_vn_purge` | Hằng ngày (nếu Q2 bật) | Xóa lưu trữ pháp lý quá hạn luật |

## 9. Hồ sơ `vn` và nơi đặt dữ liệu

- Liên minh gắn một hồ sơ khu vực (CH.07), nên mọi tin của kênh có cùng `region_profile`.
- Supabase hiện không có vùng đặt tại Việt Nam. D23-Detail §1 đã có môi trường `production-vn` "CSDL đặt tại Việt Nam". Nếu luật sư xác nhận tin chat phải ở Việt Nam (Q2), chat của người chơi `vn` chạy trên **bộ Supabase tự host** (Postgres + Realtime + Edge Runtime, mã nguồn mở) đặt ở trung tâm dữ liệu Việt Nam, **cùng schema và cùng Edge Function** như trên. `session.bootstrap` trả `chat_endpoint` và `chat_realtime_url` theo hồ sơ; client không tự chọn.
- Khi đó gameplay liên minh (thành viên, trợ giúp) vẫn ở CSDL chính; dịch vụ chat `vn` cần biết thành viên → đồng bộ một chiều bảng `memberships` rút gọn (alliance_id, uid, role, age_band, joined_at) qua outbox, trễ ≤ 5 giây. Kiểm quyền gửi dùng bản đồng bộ này.
- Hồ sơ `global` dùng thẳng project `production` (Seoul, DIR.08).

## 10. Dung lượng và chi phí

Giới hạn Realtime theo gói (trang Limits, 2026-12):

| | Free | Pro |
|---|---|---|
| Kết nối đồng thời | 200 | 500 |
| Tin/giây | 100 | 500 |
| Vào kênh/giây | 100 | 500 |
| Kênh mỗi kết nối | 100 | 100 |
| Payload Broadcast | 256 KB | 3.000 KB |

Ước lượng baseline (chỉnh sau alpha):
- Giả định 1.000 người chơi đồng thời, 40% trong liên minh, 25% trong số đó đang mở chat → **~100 kết nối chat**. Vừa Free cho alpha nhỏ, Pro cho beta.
- Tin: liên minh hoạt động gửi trung bình 2 tin/phút lúc cao điểm; 13 liên minh hoạt động (400 / 30) → ~0,5 tin gửi/giây; mỗi tin phát 2 topic tới trung bình 8 người nghe → **~4–8 tin Realtime/giây**. Xa ngưỡng 100/500.
- Ngưỡng cảnh báo vận hành: 60% giới hạn gói ở bất kỳ chỉ số nào → xem xét giảm (slow mode) hoặc xin nâng giới hạn.
- Lưu trữ: 200 byte/tin trung bình × 0,5 tin/giây × 30 ngày ≈ 260 MB kể cả chỉ mục, nằm trong gói Pro.
- `realtime.messages` tự xóa sau 3 ngày; partition ngày của nó chỉ được tạo khi có client kết nối trong ngày, nên lỗi `realtime.send` lúc chưa ai kết nối là bình thường và được bỏ qua (§4 bước 10).

## 11. Bảo mật

- Client không có quyền insert/update/delete trên bất kỳ bảng `game.*` hay `realtime.messages`; mọi ghi qua Edge Function dùng service role.
- Không đưa `owner_id`/`sender_uid` từ client (D23-Detail §3 bước 1).
- `chat_history` là `security definer` với `search_path = ''`, tự kiểm `auth.uid()` là thành viên.
- Nhật ký Edge Function **không** ghi thân tin (chỉ `message_id`, độ dài, kết quả lọc).
- Kiểm thử RLS: người ngoài liên minh, người bị loại (epoch cũ), người dưới 18 cố vào topic `std` đều bị từ chối (CH05 §4).
