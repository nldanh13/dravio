# CH04 — Backend xử lý bên trong

**Thuộc [khung chat](README.md).** Theo khung máy chủ [D23 chi tiết](../03-Tech/D23-Server-Detail.md): ba schema `public` (view đọc, có RLS), `game` (bảng có thẩm quyền, client không chạm), `ops` (cấu hình, audit). Client đọc qua RPC và ghi qua Edge Function (D23.10–11). Phần Realtime theo tài liệu Supabase truy cập 2026-12-06 ([Broadcast](https://supabase.com/docs/guides/realtime/broadcast), [Authorization](https://supabase.com/docs/guides/realtime/authorization), [Limits](https://supabase.com/docs/guides/realtime/limits)). Bạn bè và nhóm có schema riêng ở [CH06 §8](CH06-Friends.md#8-backend).

---

## 1. Kiến trúc

~~~text
 Unity client                         Supabase (production hoặc production-vn)
 ─────────────                        ────────────────────────────────────────────────
 [chat_panel] ──HTTPS──► Edge Function chat.send
      ▲                     │ 1. JWT → uid, session_epoch, profile, cờ, tuổi
      │                     │ 2. quyền theo loại kênh, cấm chat, giới hạn tốc độ
      │                     │ 3. chuẩn hóa + lọc (ops.chat_terms, cache theo phiên bản)
      │                     │ 4. transaction: insert game.chat_messages + command_receipts
      │                     │                 (+ chat_conversations cho riêng/nhóm)
      │                     │ 5. phát Realtime theo loại kênh (§1.1)
      │                     ▼
      │              Postgres ──logical replication──► Realtime
      │                                                   │
      └──────── WebSocket, kênh riêng tư (RLS) ◄─────────┘

 Mở tab / hội thoại: RPC chat_history (phân trang cursor) → rồi mới vào topic Realtime.
 Panel đóng: không giữ WebSocket chat (D23.31); số chưa đọc đi theo session.delta.
~~~

### 1.1 Topic theo loại kênh

| Kênh | Topic Realtime | Ai nghe | Phát mỗi tin |
|---|---|---|---|
| Thế giới | `chat:w:<room_id>:std` và `:strict` | Người đang mở tab Thế giới ở phòng đó | 2 lần (bản gốc, bản đã che) |
| Liên minh | `chat:a:<alliance_id>:<epoch>:std` và `:strict` | Thành viên đang mở mục Trò chuyện | 2 lần |
| Hoạt động liên minh | `chat:af:<alliance_id>:<epoch>` | Thành viên đang mở mục Hoạt động | 1 lần |
| Hệ thống chung | `chat:s:<region>` | Người đang mở tab Hệ thống | 1 lần |
| Riêng, nhóm, hệ thống cá nhân | `inbox:<uid>` | Chính người đó, khi bảng chat đang mở (bất kỳ tab nào) | 1 lần **cho mỗi người nhận**, payload đã chọn bản gốc/bản che theo người đó |

**CH.30 Broadcast, không dùng Postgres Changes.** Postgres Changes kiểm RLS cho từng người nghe trên từng thay đổi, khó mở rộng; Broadcast từ CSDL (`realtime.send`) gửi đúng payload đã chọn, kênh riêng tư kiểm quyền một lần khi vào kênh.

**CH.31 Hai bản tin cho kênh đông người.** Broadcast gửi cùng payload cho mọi người trong topic. Gửi bản gốc rồi để client che thì máy của người dưới 18 vẫn nhận chữ thô. Vì vậy kênh đông người (Thế giới, Liên minh) có hai topic `std` (bản gốc + vị trí che) và `strict` (bản đã che). RLS chỉ cho người được phép tắt lọc vào `std`.

**CH.32 Epoch kênh.** Quyền vào topic chỉ được kiểm khi vào. Khi có người rời hoặc bị loại khỏi liên minh, máy chủ tăng `chat_epoch` và phát `rekey` trên topic cũ; người còn là thành viên vào topic mới. RLS chỉ chấp nhận epoch hiện tại.

**CH.34 Hộp thư đến cá nhân cho riêng và nhóm.** Tin riêng và nhóm không có topic riêng từng hội thoại; máy chủ phát vào `inbox:<uid>` của từng người nhận (nhóm tối đa 20 người → tối đa 20 lần phát). Lợi ích: (1) một kết nối nhận được mọi hội thoại để cập nhật danh sách và huy hiệu khi bảng chat đang mở; (2) chọn bản gốc/bản che theo từng người; (3) rời nhóm hay hủy bạn không cần epoch vì người đó không còn được phát tới; (4) chặn được lọc ở máy chủ.

## 2. Schema

### 2.1 Tin nhắn
```sql
-- Một hàng mỗi tin. Partition theo tháng để xóa hết hạn bằng DROP PARTITION.
create table game.chat_messages (
  id            bigint generated always as identity,
  channel_key   text   not null,            -- world:<region>:<lang>:<n> | alliance:<uuid> | alliance_feed:<uuid>
                                            -- group:<uuid> | dm:<uid_lo>:<uid_hi> | system:<region> | system_user:<uid>
  channel_type  text   not null check (channel_type in ('world','alliance','alliance_feed','group','dm','system','system_user')),
  sender_uid    uuid,                       -- null với tin hệ thống
  kind          text   not null check (kind in ('text','quick','system','feed','recruit','notice')),
  body          text,                       -- bản gốc đã chuẩn hóa NFKC (kind=text)
  mask_spans    int4range[] not null default '{}',
  quick_id      text,
  payload       jsonb,                      -- system|feed|recruit|notice: {type, args} dựng câu ở client
  reply_to      bigint,
  mentions      uuid[] not null default '{}',
  request_id    uuid,                       -- idempotency (null với tin máy chủ tạo)
  region_profile text  not null,
  created_at    timestamptz not null default now(),
  expires_at    timestamptz,                -- tin ghim hệ thống
  hidden_state  text check (hidden_state in ('mod','staff','auto_review','sender_deleted')),
  hidden_by     uuid, hidden_at timestamptz,
  primary key (created_at, id)
) partition by range (created_at);

create unique index on game.chat_messages (sender_uid, request_id, created_at) where request_id is not null;
create index chat_by_channel on game.chat_messages (channel_key, id desc);
create index chat_by_sender  on game.chat_messages (sender_uid, created_at desc);
```
- Bản che dựng khi đọc từ `mask_spans` (`game.chat_masked(body, mask_spans)`), không lưu hai bản.
- Tin máy chủ (hệ thống, thẻ Hoạt động, thẻ tuyển) lưu `payload` có cấu trúc, ví dụ `{"type":"help_request","job_id":…,"by":"<uid>","target":"main_hall","level":9}`, để bản địa hóa ở client và cập nhật tiến độ thẻ theo `job_id`.

### 2.2 Hội thoại và đã đọc
```sql
-- Một hàng cho mỗi (người, hội thoại riêng/nhóm, kênh liên minh, kênh hệ thống cá nhân). Không dùng cho Thế giới.
create table game.chat_conversations (
  uid uuid not null, channel_key text not null, channel_type text not null,
  last_read_id bigint not null default 0,
  last_message_id bigint, last_message_at timestamptz, last_preview jsonb,  -- {sender_name, snippet_masked}
  unread_count int not null default 0,       -- giữ tới 100
  pinned boolean not null default false, muted boolean not null default false,
  hidden boolean not null default false, read_only_until timestamptz,
  primary key (uid, channel_key)
);
create index on game.chat_conversations (uid, pinned desc, last_message_at desc);
```
`chat.send` cho riêng/nhóm cập nhật hàng của mọi người nhận trong cùng transaction (≤ 20 hàng): `last_message_*`, `last_preview` (bản đã che, cắt 60 ký tự), `unread_count = least(unread_count + 1, 100)`, bỏ `hidden`. Với liên minh, cập nhật hàng loạt 30 người mỗi tin là thừa; số chưa đọc liên minh tính khi đọc (§5.4).

### 2.3 Phòng thế giới
```sql
create table game.world_rooms (
  id int generated always as identity primary key,
  region_profile text not null, lang text not null, room_no int not null,
  open boolean not null default true, unique (region_profile, lang, room_no)
);
create table game.world_room_listeners (     -- heartbeat khi tab Thế giới đang mở
  room_id int not null, uid uuid not null, last_seen_at timestamptz not null,
  primary key (room_id, uid)
);
create index on game.world_room_listeners (room_id, last_seen_at);
```
- Số người trong phòng = hàng có `last_seen_at` trong 90 giây. Client gửi `chat.world_heartbeat` mỗi 60 giây khi tab Thế giới mở (gộp chung với heartbeat phiên nếu đang có).
- `chat.world_join` chọn phòng đông nhất còn < 100; tất cả đều ≥ 90 thì mở phòng mới. Phòng trống quá 24 giờ thì đóng (`open=false`) và không xếp người mới.

### 2.4 Chặn, cấm, báo cáo, cài đặt
```sql
create table game.chat_blocks (
  blocker_uid uuid not null, blocked_uid uuid not null, created_at timestamptz not null default now(),
  primary key (blocker_uid, blocked_uid), check (blocker_uid <> blocked_uid)
);
create index on game.chat_blocks (blocked_uid);

create table game.chat_sanctions (
  id bigint generated always as identity primary key,
  uid uuid not null,
  scope text not null,                    -- 'global' | 'world' | 'alliance:<uuid>'
  kind text not null check (kind in ('warning','mute','rename','lock')),
  starts_at timestamptz not null default now(), ends_at timestamptz,
  reason_code text not null,              -- spam_auto | pii_auto | harassment | scam | …
  source text not null check (source in ('auto','alliance_mod','staff')),
  issued_by uuid, revoked_at timestamptz, revoked_by uuid, appeal_state text,
  created_at timestamptz not null default now()
);
create index on game.chat_sanctions (uid, ends_at);

create table game.chat_reports (
  id bigint generated always as identity primary key,
  reporter_uid uuid not null, reported_uid uuid not null,
  target_type text not null check (target_type in ('message','profile','group_name')),
  message_id bigint, message_created_at timestamptz, channel_type text,
  reason text not null, note text,
  context jsonb not null,                 -- 21 tin bản gốc quanh tin, chụp lúc báo cáo; hồ sơ: tên, avatar, danh hiệu
  priority smallint not null,             -- 0 | 1 | 2 (CH03 §4)
  status text not null default 'open' check (status in ('open','actioned','dismissed')),
  case_id bigint, created_at timestamptz not null default now(), resolved_at timestamptz, resolved_by uuid
);
create unique index on game.chat_reports (reporter_uid, message_id) where message_id is not null;

create table game.chat_settings (
  uid uuid primary key,
  enabled boolean not null default true,
  filter_on boolean not null default true,
  mention_card boolean not null default true,
  push_dm boolean not null default true,
  push_mention boolean not null default false,
  sound boolean not null default false,
  last_tab text not null default 'alliance',
  rules_ack_version int not null default 0,
  free_text_guardian_ok boolean not null default false   -- vn < 16, chỉ luồng phụ huynh ghi (Q4)
);

create table game.chat_filter_hits (uid uuid not null, category text not null, at timestamptz not null default now());
create table game.chat_rate_strikes (uid uuid not null, at timestamptz not null default now());

create table game.alliance_mod_log (
  id bigint generated always as identity primary key,
  alliance_id uuid not null, actor_uid uuid not null, action text not null,
  target_uid uuid, message_id bigint, reason_code text, created_at timestamptz not null default now()
);

create table ops.chat_terms (
  id bigint generated always as identity primary key,
  version int not null, lang text not null, term text not null,
  category text not null check (category in ('hard','soft','scam','staff','watch')),
  match text not null check (match in ('word','sub')), weight smallint default 1
);

create table ops.chat_announcements (       -- đội vận hành soạn tin Hệ thống chung
  id bigint generated always as identity primary key,
  region_profile text not null, lang text not null,
  title text not null, body text not null, deep_link text,
  publish_at timestamptz not null, expires_at timestamptz, pinned boolean not null default false,
  created_by uuid not null, approved_by uuid                -- hai người: soạn và duyệt
);
```
Thêm vào `game.alliances` (D16/D23): `chat_epoch int not null default 0`, `region_profile text not null`, `pinned_message_id bigint`. Giá trị `age_band` cần chốt cùng D01; ở đây giả định `adult` cho ≥ 18.

Ngưỡng giới hạn tốc độ, câu tin nhắn nhanh, đường dây hỗ trợ theo khu vực nằm trong `ops.config_versions.payload.chat`.

### 2.6 Lưu trữ 24 tháng (CH.23)
```sql
create schema archive;                          -- không cấp quyền cho anon/authenticated
create table archive.chat_messages (
  id bigint not null, channel_key text not null, channel_type text not null,
  sender_uid uuid, kind text not null, body text, payload jsonb, reply_to bigint,
  region_profile text not null, created_at timestamptz not null,
  event text not null check (event in ('sent','blocked','hidden','deleted','edited_meta')),
  event_at timestamptz not null default now(), detail jsonb,   -- lý do chặn/ẩn, người ẩn
  primary key (created_at, id, event)
) partition by range (created_at);
create index on archive.chat_messages (sender_uid, created_at);
create index on archive.chat_messages (channel_key, created_at);

create table archive.social_edges (            -- bạn bè, nhóm, liên minh đã kết thúc
  kind text not null, uid_a uuid not null, uid_b_or_group text not null,
  started_at timestamptz, ended_at timestamptz not null, reason text
);

create table archive.access_log (               -- mọi lần đọc lưu trữ
  id bigint generated always as identity primary key,
  actor uuid not null, legal_ref text not null, query jsonb not null, rows int, at timestamptz default now()
);
```
- **Ghi:** `chat.send` ghi `sent` trong cùng transaction với `game.chat_messages` (bước 9). Tin bị chặn cứng ghi `blocked` kèm `detail.category` (không ghi vào `game`, người chơi không thấy). Ẩn, xóa trong 2 phút ghi thêm một hàng sự kiện, **không** xóa hàng `sent`.
- **Đọc:** chỉ vai trò `legal_officer` qua hàm `archive.legal_search(uid hoặc channel, từ, đến, legal_ref)`; bắt buộc số văn bản yêu cầu; mỗi lần gọi ghi `archive.access_log` và `ops.audit_events`. Hai người: một người tìm, một người duyệt xuất file.
- **Lưu chỗ:** partition tháng nằm trong Postgres 3 tháng, sau đó xuất ra tệp nén (Parquet hoặc JSONL gzip) vào bucket Storage riêng tư cùng khu vực, có checksum, rồi `DROP` partition. Tìm trong tệp cũ bằng công cụ nội bộ nạp tạm vào bảng tạm.
- **Xóa:** việc định kỳ `archive.purge` xóa tệp và partition có `created_at` quá 24 tháng; quan hệ đã kết thúc quá 24 tháng. Xóa tài khoản **không** xóa sớm lưu trữ (CH03 §8).

### 2.5 Đọc lịch sử và RLS
```sql
-- Client không đọc bảng game.*. Đọc qua hàm security definer, kiểm quyền và chặn ở máy chủ.
create function public.chat_history(p_channel text, p_before bigint default null,
                                    p_after bigint default null, p_limit int default 50)
returns setof jsonb language plpgsql security definer set search_path = '' as $$ … $$;
-- Kiểm quyền theo loại kênh:
--   world:*        người gọi đủ điều kiện đọc (CH01 §3, §4), chỉ 200 tin cuối
--   alliance:*     thành viên; thành viên mới không thấy tin cũ hơn 50 tin trước lúc vào
--   group:*        thành viên; như trên
--   dm:a:b         người gọi là a hoặc b
--   system:<r>     cùng khu vực;  system_user:<u>  người gọi là u
-- Trả: id, kind, sender {uid_short, name, role, hq_level, alliance_tag, avatar, can_friend}, body (gốc hoặc che),
--      mask_spans (chỉ khi được xem bản gốc), quick_id, payload, reply_to {id, sender_name, snippet},
--      created_at, hidden_state. Bỏ tin của người trong chat_blocks (hai chiều).

create function public.chat_inbox(p_before timestamptz default null, p_limit int default 30)
returns setof jsonb language sql security definer set search_path = '' as $$ … $$;
-- Danh sách hội thoại riêng + nhóm của người gọi từ chat_conversations, xếp pinned rồi last_message_at.
```

RLS cho Realtime (một policy, rẽ nhánh theo tiền tố topic):
```sql
create policy "chat topics" on realtime.messages
for select to authenticated using (
  realtime.messages.extension = 'broadcast'
  and game.chat_can_listen((select auth.uid()), (select realtime.topic()))
);
-- game.chat_can_listen(uid, topic) security definer, stable:
--   inbox:<u>                 u = uid
--   chat:a:<id>:<ep>:<std|strict>   thành viên, ep = chat_epoch hiện tại, đúng biến thể lọc
--   chat:af:<id>:<ep>         thành viên, ep hiện tại
--   chat:w:<room>:<std|strict>  đủ điều kiện đọc Thế giới, phòng đúng khu vực + đúng biến thể lọc
--   chat:s:<region>           cùng khu vực
-- Biến thể: strict nếu age_band <> 'adult' hoặc filter_on; std chỉ khi adult và tắt lọc.
-- Không có policy insert: client không tự phát vào topic. Chỉ máy chủ gọi realtime.send.
```
Bật "private channels only" trong cài đặt Realtime.

## 3. Endpoint

Mỗi endpoint nhận envelope chuẩn D23 (`request_id`, `session_epoch`, `config_version`, `payload`) và trả receipt. Thêm vào D23-Detail §3, domain **Chat** và **Social** (Social ở CH06 §8.2).

| Endpoint | Payload | Trả về | Lỗi riêng |
|---|---|---|---|
| `chat.send` | `channel_key`, `kind` (`text`/`quick`), `body` hoặc `quick_id`, `reply_to?`, `mentions[]` | `message_id`, `created_at`, `body_shown`, `mask_spans` | §7 |
| `chat_history` (RPC) | `channel_key`, `before?`, `after?`, `limit ≤ 50` | Tin, `has_more`, `last_read_id` | `CHAT_NOT_MEMBER`, `CHAT_WORLD_LOCKED` |
| `chat_inbox` (RPC) | `before?` | Hội thoại | — |
| `chat.open_dm` | `friend_uid` | `channel_key` (tạo hàng `chat_conversations` hai phía nếu chưa có) | `CHAT_DM_NOT_ALLOWED` |
| `chat.world_rooms` | — | Phòng của khu vực + ngôn ngữ, số người | `CHAT_WORLD_LOCKED` |
| `chat.world_join` | `room_id?` (null = tự xếp) | `room_id`, topic | `CHAT_ROOM_FULL`, `CHAT_ROOM_SWITCH_LIMIT` |
| `chat.world_heartbeat` | `room_id` | — | — |
| `chat.recruit_post` | `room_id` | `message_id` | `ALLIANCE_ROLE_REQUIRED`, `CHAT_RECRUIT_COOLDOWN` |
| `chat.mark_read` | `channel_key`, `last_read_id` | — | Tối đa 1 lần/5 giây/kênh |
| `chat.unread_summary` | — | `{alliance, alliance_mention, inbox, inbox_mention, system_user, friend_requests}` (mỗi số ≤ 99) | Gói trong `session.bootstrap`, `session.delta` |
| `chat.conversation_set` | `channel_key`, `pinned?`, `muted?`, `hidden?` | — | `CHAT_PIN_LIMIT` |
| `chat.delete_own` | `message_id` | — | `CHAT_DELETE_WINDOW_PASSED`, `NOT_OWNED` |
| `chat.report` | `target_type`, `message_id` hoặc `target_uid`, `reason`, `note?`, `block` | `report_id` | `CHAT_REPORT_DUPLICATE`, `CHAT_REPORT_LIMIT` |
| `chat.block` / `chat.unblock` / `chat.blocklist` | `target_uid` | | `CHAT_BLOCK_LIMIT` |
| `chat.mod_hide` / `chat.mod_unhide` | `message_id` | — | `ALLIANCE_ROLE_REQUIRED`, `GROUP_ROLE_REQUIRED`, `CHAT_MOD_TARGET_ROLE` |
| `chat.mod_mute` / `chat.mod_unmute` | `target_uid`, `duration`, `reason_code` (liên minh) | `sanction_id` | `ALLIANCE_ROLE_REQUIRED`, `CHAT_MOD_TARGET_ROLE`, `CHAT_MOD_DAILY_LIMIT` |
| `chat.pin` | `message_id` hoặc `null` (liên minh) | — | `ALLIANCE_ROLE_REQUIRED` |
| `chat.ack_rules` | `version` | — | — |
| `chat.settings_get` / `chat.settings_set` | Các khóa `chat_settings` (trừ `free_text_guardian_ok`) | Bản đã lưu | `CHAT_SETTING_LOCKED` |
| `chat.sanction_history` | — | Hình phạt của chính mình | — |

Tin máy chủ **không** có endpoint gửi công khai: endpoint D16 (gia nhập, trợ giúp, boss, dự án), CH06 (bạn bè, nhóm) và việc định kỳ `chat.publish_announcements` tự ghi `game.chat_messages` và phát trong cùng transaction của chúng.

## 4. Xử lý `chat.send` từng bước

1. Xác thực JWT → `uid`; kiểm `session_epoch`, `accounts.status = active`, cờ theo hồ sơ (`chat.enabled` + cờ của loại kênh).
2. `vn` < 18 đã chạm 60 phút → `PLAYTIME_LIMIT`.
3. Tra `command_receipts(uid, request_id)`: có và cùng hash → trả receipt cũ.
4. **Quyền theo loại kênh:**
   - `world`: đang ở phòng đó (`world_room_listeners` trong 90 giây), nhà chính ≥ 6, tài khoản ≥ 3 ngày, không `vn` < 16 → `CHAT_WORLD_LOCKED`.
   - `alliance`: thành viên, liên minh không ở trạng thái giải tán chỉ đọc → `CHAT_NOT_MEMBER`.
   - `group`: thành viên, nhóm ≥ 3 người, chưa giải tán → `CHAT_NOT_MEMBER`, `GROUP_TOO_SMALL`.
   - `dm`: người gửi là một trong hai, còn là bạn bè, người nhận `dm_from = friends`, không chặn nhau, cả hai không `vn` < 16 → `CHAT_DM_NOT_ALLOWED` (một mã cho mọi lý do, không lộ bị chặn).
   - `system*`, `alliance_feed`: không gửi được → `CHAT_READ_ONLY`.
   - Đã đồng ý quy tắc hiện hành → `CHAT_RULES_NOT_ACCEPTED`.
5. Cấm chat còn hiệu lực với scope `global`, `world` (khi kênh là Thế giới) hoặc `alliance:<id>` → `CHAT_MUTED { ends_at, reason_code, source }`.
6. `kind=text`: kiểm `chat.free_text` và tuổi (`vn` < 16 cần `free_text_guardian_ok`, chỉ ở liên minh) → `CHAT_FREE_TEXT_RESTRICTED`. `kind=quick`: `quick_id` phải có trong cấu hình.
7. Giới hạn tốc độ theo người và theo kênh (CH03 §3) → `CHAT_RATE_LIMIT { retry_after_ms }`, `CHAT_DUPLICATE`, `CHAT_ROOM_BUSY`; ghi strike, đủ 3 trong 10 phút thì tự cấm 10 phút.
8. Chuẩn hóa, lọc (CH03 §2). Chặn cứng → ghi `chat_filter_hits`, trả `CHAT_BLOCKED_CONTENT { category }`, không ghi tin. Kênh Thế giới với người gửi dưới 18: nhóm `soft` cũng chặn cứng. Che → `mask_spans`. Xác thực `mentions` (liên minh, nhóm; Thế giới và riêng không có) và bỏ người đã chặn người gửi.
9. Transaction: insert `chat_messages`, `command_receipts`; riêng/nhóm: cập nhật `chat_conversations` của mọi người nhận (bỏ người đã chặn người gửi); insert `archive.chat_messages` (`sent`).
10. Sau commit: phát Realtime theo §1.1. Lỗi phát không làm hỏng tin (đã lưu); ghi metric.
11. Có `mentions`, tin riêng, hoặc tin nhóm: ghi `chat_notify_outbox(uid, message_id, reason)` cho thẻ nhắc trên đảo và thông báo đẩy (§6).
12. Trả `{message_id, created_at, body_shown, mask_spans}`.

Mục tiêu thời gian xử lý máy chủ p95 ≤ 150 ms (nhóm 20 người ≤ 250 ms).

### 4.1 Payload Realtime
```json
{ "event": "msg",
  "payload": {
    "ch": "alliance:9b1e…", "id": 918273, "rid": "7f9c…", "k": "text",
    "s": { "u": "a1b2c3", "n": "Minh Khoa", "r": "leader", "hq": 9, "tag": "RLV", "av": "leader_m_02" },
    "b": "@Anh tối nay 20h đánh boss nhé", "m": [],
    "rt": null, "mn": ["d4e5f6"], "t": "2026-12-06T07:05:12Z" } }
```
- Topic `std`: `b` bản gốc, `m` = `mask_spans`. Topic `strict` và `inbox` của người bật lọc: `b` đã che, `m` rỗng.
- `s.u` là 6 ký tự đầu của UID băm theo kênh (khác nhau giữa các kênh), đủ để khớp chặn và nhắc tên; không gửi UID đầy đủ ra kênh đông người. Trong `inbox` gửi `uid_ref` mã hóa để client gọi `friend.*` và `chat.block`.
- Cỡ payload ≤ 1 KB.

Sự kiện khác: `hide`, `unhide`, `delete`, `pin`, `feed_update`, `member`, `rekey`, `mute`, `conv` (trên `inbox`: hội thoại mới, đổi tên nhóm, rời nhóm, hủy bạn → chỉ đọc), `friend` (trên `inbox`: lời mời mới, được đồng ý, để cập nhật huy hiệu khi bảng chat đang mở).

## 5. Đường đi của một tin

### 5.1 Mở bảng chat
1. Client đã có `unread_summary` từ `session.delta`.
2. Vào `inbox:<uid>` (luôn, khi bảng chat mở) → nhận mọi tin riêng, nhóm, hệ thống cá nhân, sự kiện bạn bè.
3. Mở tab nào thì tải lịch sử tab đó (`chat_history` hoặc `chat_inbox`) rồi vào topic của tab (Thế giới: `chat.world_join` trước).
4. **Khe hở:** sau khi topic báo `SUBSCRIBED`, gọi lại `chat_history(after=<id lớn nhất đã có>)` một lần. Khử trùng theo `id`.
5. Tối đa 3 topic cùng lúc: `inbox`, topic của tab đang mở, và topic tab vừa rời (giữ 30 giây).

### 5.2 Khi đang mở
- Nhận `msg` → khử trùng `id`/`rid` → lọc chặn → thêm vào hội thoại đang xem hoặc cập nhật dòng ở danh sách và huy hiệu tab.
- Mất kết nối: backoff 1, 2, 4, 8, tối đa 30 giây có ngẫu nhiên ±20%; vào lại thì làm lại §5.1 bước 4.
- App xuống nền: rời mọi topic sau 30 giây.

### 5.3 Đóng bảng chat
- `chat.mark_read` cho hội thoại đang xem; rời mọi topic; giữ tối đa 200 tin mỗi hội thoại đã mở trong bộ nhớ.

### 5.4 Số chưa đọc khi bảng chat đóng
- **CH.33** Không giữ WebSocket khi bảng chat đóng (D23.31). `unread_summary` đến theo `session.delta` (khi app trở lại foreground, sau mỗi receipt mutation, và mỗi 60 giây khi ở đảo, giãn ra 120 giây nếu không đổi).
- Riêng, nhóm, hệ thống cá nhân: cộng `unread_count` từ `chat_conversations` (đã đếm sẵn khi gửi).
- Liên minh: `count(*)` trên `chat_by_channel` với `id > last_read_id`, `limit 100`.
- Thẻ nhắc trên đảo vì vậy có thể trễ tới 60 giây. Nếu playtest thấy cần, P4 cân nhắc cho `inbox:<uid>` mở cả khi bảng chat đóng, chỉ nhận sự kiện nhắc tên và tin riêng.

## 6. Thông báo đẩy

| Loại | Mặc định | Giới hạn | Nội dung đẩy |
|---|---|---|---|
| Tin riêng mới từ bạn bè | **Bật** (`push_dm`) | 1 / hội thoại / 10 phút; hội thoại đã tắt thông báo hoặc bạn đã tắt thông báo người đó thì không | "{tên} nhắn cho bạn" — **không** kèm nội dung |
| Tin nhóm nhắc tên bạn | Tắt (`push_mention`) | 1 / nhóm / 30 phút | "{tên} nhắc bạn trong {nhóm}" |
| Liên minh nhắc tên bạn, `@liênminh` | Tắt | 1 / 30 phút | "{tên} nhắc bạn trong liên minh" |
| Tin nhóm thường, liên minh thường, Thế giới | Không đẩy | — | D16.40 |
| Lời mời kết bạn | Không đẩy | — | CH06 §5 |
| Lời mời nhóm | Không đẩy, chỉ huy hiệu | — | — |

- Tất cả tính vào trần **3 thông báo/ngày** và giờ yên lặng 22:00–08:00 giờ địa phương (UX06 §5.2); tin riêng được ưu tiên khi chạm trần.
- Không gửi nội dung tin qua FCM (hạ tầng bên thứ ba, hiện trên màn khóa).
- Worker `chat.notify` chạy cron mỗi phút trên `chat_notify_outbox`: gom theo người nhận, kiểm cài đặt, chặn, đang online (đang mở bảng chat thì không đẩy), giờ yên lặng, trần ngày; ghi `notified_at`.
- `vn` < 16: không bao giờ đẩy chat.
- Xin quyền thông báo Android 13+ đã theo UX06 §5.2; không xin thêm lần nào riêng cho chat.

## 7. Mã lỗi mới

Thêm vào `error_catalog.json` khi duyệt. Tất cả `no_side_effect_on_rejection: true`. Lỗi bạn bè và nhóm ở [CH06 §8.2](CH06-Friends.md#82-endpoint).

| Mã | message_vi | recovery |
|---|---|---|
| `CHAT_DISABLED` | Trò chuyện đang tạm tắt. | `hide_feature` |
| `CHAT_NOT_MEMBER` | Bạn không còn ở kênh này. | `refresh_state` → về danh sách |
| `CHAT_READ_ONLY` | Kênh này chỉ đọc. | `inline` |
| `CHAT_RULES_NOT_ACCEPTED` | Đọc quy tắc để bắt đầu trò chuyện. | `open_screen:chat_rules` |
| `CHAT_FREE_TEXT_RESTRICTED` | Bạn chỉ dùng được tin nhắn nhanh. | `show_quick_chat` |
| `CHAT_WORLD_LOCKED` | Bạn gửi được ở kênh Thế giới từ Nhà chính 6. | `inline` (câu theo điều kiện thiếu) |
| `CHAT_DM_NOT_ALLOWED` | {tên} đang tắt tin nhắn riêng. | `inline` |
| `CHAT_MUTED` | Bạn bị cấm chat đến {ends_at}. | `show_muted_bar` |
| `CHAT_RATE_LIMIT` | Gửi chậm lại một chút. | `cooldown:{retry_after_ms}` (không toast) |
| `CHAT_ROOM_BUSY` | Phòng đang đông, thử lại sau ít giây. | `cooldown:3000` |
| `CHAT_ROOM_FULL` | Phòng đã đầy. | `refresh_rooms` |
| `CHAT_ROOM_SWITCH_LIMIT` | Bạn đổi phòng nhiều quá. Thử lại sau. | `toast` |
| `CHAT_RECRUIT_COOLDOWN` | Liên minh đã đăng tuyển ở phòng này. Đăng lại sau {giờ}. | `toast` |
| `CHAT_DUPLICATE` | Bạn vừa gửi tin này rồi. | `toast` |
| `CHAT_EMPTY` | Tin trống. | `inline` |
| `CHAT_TOO_LONG` | Tin dài quá {n} ký tự. | `inline` |
| `CHAT_BLOCKED_CONTENT` | Không gửi: {category}. | `mark_message_blocked` |
| `GROUP_TOO_SMALL` | Nhóm cần ít nhất 3 người. | `inline` |
| `CHAT_DELETE_WINDOW_PASSED` | Chỉ xóa được trong 2 phút sau khi gửi. | `toast` |
| `CHAT_PIN_LIMIT` | Chỉ ghim được 3 hội thoại. | `toast` |
| `CHAT_REPORT_DUPLICATE` | Bạn đã báo cáo tin này. | `toast` |
| `CHAT_REPORT_LIMIT` | Bạn đã gửi nhiều báo cáo. Thử lại sau. | `toast` |
| `CHAT_BLOCK_LIMIT` | Danh sách chặn đã đầy (200). | `open_screen:chat_blocklist` |
| `CHAT_MOD_TARGET_ROLE` | Bạn không quản trị được người này. | `toast` |
| `CHAT_MOD_DAILY_LIMIT` | Hôm nay bạn đã dùng hết lượt cấm chat. | `toast` |
| `CHAT_SETTING_LOCKED` | Cài đặt này cố định với tài khoản dưới 18 tuổi. | `inline` |
| `ALLIANCE_ROLE_REQUIRED` | Cần quyền Trưởng hoặc Phó. | `toast` (dùng chung với D16 nếu D16 đã có) |

`{category}` của `CHAT_BLOCKED_CONTENT`: `pii` → "có số điện thoại hoặc liên kết"; `hard`, `scam`, `staff`, `soft` (Thế giới, dưới 18) → "tin vi phạm quy tắc trò chuyện".

## 8. Việc định kỳ

| Việc | Lịch | Làm gì |
|---|---|---|
| `chat.partition_maintain` | Hằng ngày 03:00 UTC | Tạo partition tháng sau; `DROP` partition có toàn bộ tin > 30 ngày. Tin Thế giới > 7 ngày xóa theo lô 5.000 hàng/lần ngoài giờ cao điểm (vì chung partition) |
| `chat.publish_announcements` | Mỗi phút | Đăng `ops.chat_announcements` tới hạn (đã có người duyệt) vào `system:<region>` |
| `chat.notify` | Mỗi phút | §6 |
| `chat.sanction_expire` | Mỗi phút | Phát `mute` kết thúc cho kênh liên quan |
| `chat.world_rooms_gc` | 5 phút | Xóa `world_room_listeners` > 90 giây; đóng phòng trống 24 giờ |
| `social.requests_expire` | Mỗi giờ | Lời mời kết bạn > 14 ngày, lời mời nhóm > 7 ngày → `expired` |
| `social.readonly_gc` | Hằng ngày | Ẩn hội thoại chỉ đọc quá 7 ngày (đã hủy bạn, nhóm giải tán) |
| `chat.purge_hits` | Hằng ngày | Xóa `chat_filter_hits`, `chat_rate_strikes` > 14 ngày |
| `chat.report_sla` | Mỗi giờ | Cảnh báo kênh vận hành khi báo cáo P1 mở > 20 giờ, P0 mở > 1 giờ |
| `archive.export_month` | Ngày 5 hằng tháng | Xuất partition lưu trữ cũ hơn 3 tháng ra tệp nén trong Storage, kiểm checksum, rồi `DROP` |
| `archive.purge` | Hằng ngày | Xóa lưu trữ quá 24 tháng (CH04 §2.6) |

## 9. Hồ sơ `vn` và nơi đặt dữ liệu

- Mọi quan hệ xã hội chỉ trong cùng `region_profile` (CH.07), nên mọi tin và quan hệ của người chơi `vn` thuộc một khu vực.
- Supabase hiện không có vùng đặt tại Việt Nam. D23-Detail §1 đã có môi trường `production-vn` "CSDL đặt tại Việt Nam". Vì đã chốt lưu chat 24 tháng theo NĐ 53/2022 (Q2), và chat cùng quan hệ bạn bè là "dữ liệu do người dùng tạo ra" và "dữ liệu về mối quan hệ của người dùng", toàn bộ phần chat, bạn bè và lưu trữ của người chơi `vn` chạy trên **bộ Supabase tự host** (Postgres + Realtime + Edge Runtime, mã nguồn mở) đặt ở trung tâm dữ liệu Việt Nam, **cùng schema và cùng Edge Function** như trên. `session.bootstrap` trả `social_endpoint` và `social_realtime_url` theo hồ sơ; client không tự chọn.
- Gameplay liên minh (thành viên, trợ giúp) vẫn ở CSDL chính; dịch vụ chat `vn` nhận bản rút gọn `memberships` (alliance_id, uid, role, age_band, joined_at) và hồ sơ công khai (tên, cấp, avatar) qua outbox một chiều, trễ ≤ 5 giây.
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

"Tin/giây" tính theo **số lần giao tới người nghe**, nên kênh Thế giới là phần đắt nhất. Ước lượng baseline với 1.000 người chơi đồng thời:

| Phần | Giả định | Kết nối | Tin giao/giây |
|---|---|---|---|
| Bảng chat đang mở | 30% người chơi | ~300 | — |
| Thế giới | 15% đang ở tab, phòng 100 người → 2 phòng; mỗi phòng thực tế ~0,3 tin/giây (giới hạn cứng 40/phút = 0,67) | (trong 300) | 2 × 100 × 0,3 = **60** (trần 134) |
| Liên minh | 13 liên minh hoạt động, 2 tin/phút, 8 người nghe | | ~3 |
| Riêng, nhóm | 0,5 tin/giây gửi, trung bình 3 người nhận | | ~1,5 |
| Hệ thống | Hiếm | | ~0 |
| **Tổng** | | ~300 | **~65, trần ~140** |

- Free (200 kết nối) chỉ đủ alpha nhỏ; **beta cần Pro**, và vượt khoảng 1.500 người đồng thời thì phải xin nâng giới hạn hoặc giảm phòng xuống 60 người.
- Ngưỡng cảnh báo vận hành: 60% giới hạn gói ở bất kỳ chỉ số nào → bật `chat.slow_mode` cho Thế giới trước, rồi xin nâng giới hạn.
- Phương án dự phòng nếu Thế giới quá đắt: gộp tin theo lô 1 giây bằng một worker luôn chạy (mỗi người nghe nhận 1 gói/giây thay vì 1 gói/tin). Không cần ở P3b với trần 40 tin/phút.
- Lớp hiển thị: ~200 byte/tin, ~1 tin/giây toàn hệ thống × 30 ngày ≈ 520 MB kể cả chỉ mục.
- Lưu trữ 24 tháng: ~63 triệu tin. Trong Postgres chỉ giữ 3 tháng (~1,6 GB kể cả chỉ mục); phần còn lại nén ~5:1 trong Storage, ~3 GB cho 21 tháng. Cả hai nằm thoải mái trong gói Pro; chi phí chính là dung lượng đĩa Postgres, không phải Storage.
- `realtime.messages` tự xóa sau 3 ngày; partition ngày của nó chỉ tạo khi có client kết nối trong ngày, nên lỗi `realtime.send` lúc chưa ai kết nối được bỏ qua (§4 bước 10).

## 11. Bảo mật

- Client không có quyền insert/update/delete trên `game.*` hay `realtime.messages`; mọi ghi qua Edge Function dùng service role.
- Không nhận `owner_id`/`sender_uid` từ client (D23-Detail §3 bước 1).
- Hàm đọc là `security definer` với `search_path = ''`, tự kiểm `auth.uid()`.
- Nhật ký Edge Function **không** ghi thân tin (chỉ `message_id`, độ dài, kết quả lọc).
- `chat_can_listen` có kiểm thử đơn vị cho từng tiền tố topic; kiểm thử RLS ở [CH05 §4.3](CH05-Perf-A11y-QA.md#43-bảo-mật-và-tải).
- Không lộ sự tồn tại của tài khoản: mã người chơi sai, chặn, khác khu vực đều trả cùng một lỗi (`FRIEND_CODE_NOT_FOUND`, `CHAT_DM_NOT_ALLOWED`).

## CHAT_QUOTA_V2 / CHAT_SYNC_V2 (ứng viên)
[Đặc tả](../00-Product/SYSTEM-REVIEW-V2.md): quota count delivery, notification batching, durable history, per-channel commit cursor, reconnect subscribe/backfill/page50/dedup/reauthorize/purge, periodic reconciliation. P3+ only, no chat infrastructure through P2; no load test.
