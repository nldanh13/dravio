# D23 chi tiết — Máy chủ cho bản phát hành đầu (P0 + P1 + PvE)

**Trạng thái:** đặc tả triển khai, đề xuất. Cụ thể hóa D23 và GSD (`mutation_contract.json`, `screen_actions.json`, `error_catalog.json`) thành schema, endpoint và quy trình cho phạm vi bản đầu. Bổ sung các yêu cầu từ [pháp lý](../04-Business-LiveOps/LEGAL_COMPLIANCE.md): hồ sơ `vn`, giới hạn giờ chơi dưới 18 tuổi, xóa tài khoản, sao lưu. SQL dưới đây là bản phác thảo để review, **chưa phải migration**; phải đối chiếu tài liệu Supabase hiện hành trước khi viết migration thật (D23.47).

## 1. Môi trường
| Môi trường | Dùng cho | Gói | Ghi chú |
|---|---|---|---|
| `local` | Phát triển, test tự động | Supabase CLI | Seed dữ liệu từ GameData |
| `staging` | Thử APK nội bộ, alpha | Free tới alpha | Project Free bị tạm dừng sau 1 tuần không hoạt động; cần ping định kỳ hoặc nâng Pro khi alpha kéo dài |
| `production` | Beta trở đi | Pro (DIR.08), có spend cap | Seoul cho `global` |
| `production-vn` | Chỉ khi phát hành tại Việt Nam | CSDL đặt tại Việt Nam | Chỉ chứa định danh người chơi `vn` (§6) |

## 2. Schema
Ba schema: `public` (chỉ view đọc cho client, bật RLS), `game` (bảng có thẩm quyền, client không truy cập trực tiếp), `ops` (cấu hình, audit, bounded analytics delivery spool và tổng hợp tối thiểu; không raw analytics 90 ngày). Client chỉ đọc qua view và ghi qua Edge Function (D23.10–11).

### 2.1 Tài khoản và phiên
```sql
create table game.accounts (
  uid uuid primary key references auth.users(id),
  region_profile text not null default 'global',      -- global | vn
  status text not null default 'active',              -- active | locked | deleting | deleted
  leader_name text not null,
  leader_model smallint not null,                     -- 0 nam, 1 nữ
  leader_level int not null default 1,
  leader_exp bigint not null default 0,
  hq_level smallint not null default 1,
  revision bigint not null default 0,                 -- tăng mỗi mutation
  linked boolean not null default false,
  birth_year smallint,                                -- chỉ khi hồ sơ yêu cầu; global không bắt buộc
  created_at timestamptz not null default now()
);
create table game.sessions (
  uid uuid primary key references game.accounts(uid),
  epoch bigint not null,                              -- tăng khi takeover (D23.06)
  device_label text, started_at timestamptz not null, expires_at timestamptz not null
);
create table game.command_receipts (
  uid uuid not null, request_id uuid not null,
  endpoint text not null, payload_hash bytea not null,
  receipt jsonb not null, created_at timestamptz not null default now(),
  primary key (uid, request_id)                       -- idempotency (D23.15)
);
```

### 2.2 Kinh tế
```sql
create table game.balances (
  uid uuid not null, resource text not null,          -- gold, food, wood, stone, crystal, diamond
  amount bigint not null check (amount >= 0),
  diamond_paid bigint not null default 0 check (diamond_paid >= 0),  -- D19.39, chỉ dùng cho diamond
  primary key (uid, resource)
);
create table game.ledger_entries (
  id bigint generated always as identity primary key,
  uid uuid not null, resource text not null, delta bigint not null,
  reason text not null,                               -- harvest, build_cost, quest_reward, pve_reward, refund...
  ref_type text, ref_id text, request_id uuid,
  balance_after bigint not null, created_at timestamptz not null default now()
);
create table game.reservations (
  id uuid primary key, uid uuid not null, job_id uuid not null,
  resource text not null, amount bigint not null check (amount > 0)
);
create table game.producer_state (
  uid uuid not null, building_id uuid not null,
  rate_per_hour_milli bigint not null, buffer_cap bigint not null,
  last_settled_at timestamptz not null, carry_milli bigint not null default 0,
  primary key (uid, building_id)
);
```

### 2.3 Đảo, công trình, hàng chờ
```sql
create table game.buildings (
  id uuid primary key, uid uuid not null, type_id text not null,  -- BLD_xxx
  level smallint not null, step smallint not null default 0,      -- bậc trong cấp nếu bật DIR.09
  x smallint not null, y smallint not null, rotation smallint not null default 0,
  specialization_id text
);
create table game.jobs (
  id uuid primary key, uid uuid not null,
  kind text not null,                                 -- build, upgrade, research, incubate, evolve, mission
  target_id text not null, state text not null,       -- queued, running, paused, done, claimed, cancelled
  start_at timestamptz, end_at timestamptz, paused_remaining_ms bigint,
  config_version int not null, reservation_id uuid, version int not null default 0
);
create index jobs_due on game.jobs (end_at) where state = 'running';  -- scheduler (D23.23)
```

### 2.4 Rồng, trứng, kỹ năng
```sql
create table game.dragons (
  id uuid primary key, owner_uid uuid not null, species_id text not null,
  form_id text, rarity smallint not null, level smallint not null default 1, exp bigint not null default 0,
  born_at timestamptz not null, age_stage smallint not null,
  element_primary text not null, element_secondary text[] not null default '{}' check (cardinality(element_secondary) <= 2),
  parent_a uuid, parent_b uuid, generation int not null default 0,
  released_at timestamptz                             -- thả về tự nhiên (D05.18), giữ cho phả hệ
);
create table game.genome_private (                    -- không có view public (D23.09)
  dragon_id uuid primary key references game.dragons(id), loci jsonb not null
);
create table game.bio_state (
  dragon_id uuid primary key, satiety smallint not null, energy smallint not null,
  health smallint not null, settled_at timestamptz not null
);
create table game.dragon_tasks (
  dragon_id uuid primary key, kind text not null, ref_id text not null, until_at timestamptz
);                                                    -- một nhiệm vụ mỗi rồng (D23.20)
create table game.skill_state (
  dragon_id uuid not null, skill_id text not null, level smallint not null,
  equipped_slot smallint, primary key (dragon_id, skill_id)
);
create table game.eggs (
  id uuid primary key, uid uuid not null, species_id text not null, source text not null,
  state text not null                                 -- stored, incubating, hatched
);
```

### 2.5 Trận, nhiệm vụ, vật phẩm, cấu hình

**BATTLE_TX_V1:** bảng battles dưới đây chỉ lưu kết quả cuối, không phải job đang xử lý. Bổ sung registry request pending/terminal dùng chung, battle_jobs, active UID/dragon reservations, lease/fence, snapshot/seed và durable reward keys theo [hợp đồng ba pha](D23-Battle-Transaction-Contract.md). Schema này là phác thảo, chưa migration; không dùng command_receipts schema cũ một mình để xử lý pending.
```sql
create table game.battles (
  id uuid primary key, uid uuid not null, request_id uuid not null,
  mode text not null, encounter_id text not null, result text not null,
  engine_version text not null, config_version int not null,
  report jsonb not null, log bytea not null,          -- ≤ 64 KB (D13 chi tiết §11)
  created_at timestamptz not null default now(), unique (uid, request_id)
);
create table game.reward_claims (
  uid uuid not null, claim_key text not null,         -- ví dụ quest:Q_014, pve_first:PVE_003, weekly:2026-W49:3
  claimed_at timestamptz not null default now(), primary key (uid, claim_key)  -- nhận đúng một lần (D23.39)
);
create table game.inventory (
  uid uuid not null, item_id text not null, qty bigint not null check (qty >= 0), primary key (uid, item_id)
);
create table ops.config_versions (
  version int primary key, published_at timestamptz, payload jsonb not null, checksum text not null
);
create table ops.feature_flags (
  key text not null, scope text not null,             -- global | region:vn | uid:<uuid>
  enabled boolean not null, primary key (key, scope)
);
create table ops.audit_events (
  id bigint generated always as identity primary key,
  actor text not null, action text not null, target_uid uuid, detail jsonb, created_at timestamptz default now()
);
```

## 3. Endpoint bản đầu
Mỗi endpoint là một Edge Function (hoặc một function gom theo domain), nhận envelope chuẩn (`request_id`, `session_epoch`, `config_version`, `payload`) và trả receipt (`mutation_contract.json`). Danh sách lấy từ `screen_actions.json`, giới hạn P1:

| Domain | Endpoint |
|---|---|
| Phiên | `session.bootstrap`, `session.takeover`, `session.delta` |
| Công trình | `building.create`, `building.upgrade`, `building.collect`, `building.collect_all`, `building.cancel_job` |
| Rồng | `dragon.feed`, `dragon.feed_all`, `dragon.release`, `dragon.roster_move`, `dragon.roster_page` (query) |
| Trứng, lai | `egg.hatch_preview`, `egg.hatch_start`, `egg.hatch_claim`, `breed.preview`, `breed.start` |
| Tiến hóa | `evolution.preview`, `evolution.start`, `evolution.claim` |
| Kỹ năng | `skill.learn`, `skill.equip`, `skill.upgrade_preview`, `skill.upgrade` |
| Trận | `battle.resolve` ([D13 chi tiết](../01-Gameplay/D13-Combat-Detail.md)) |
| Tiến trình | `quest.claim`, `achievement.claim` ([D20 chi tiết](../01-Gameplay/D20-Progression-Detail.md)) |
| Vật phẩm | `item.use` |
| Tài khoản | `account.link`, `account.delete_request`, `account.delete_cancel`, `account.export` |
| Tuân thủ | `compliance.verify_phone` (hồ sơ `vn`), `compliance.guardian_consent` |

**Khung xử lý chung một mutation (trừ battle.resolve):**
1. Xác thực JWT → `uid`. Không nhận `owner_id` từ client.
2. Kiểm tra `session_epoch` khớp, `accounts.status = active`, cờ tính năng theo hồ sơ.
3. Tìm `command_receipts(uid, request_id)`: có và `payload_hash` khớp thì trả receipt cũ; khác thì `REQUEST_CONFLICT`.
4. Mở transaction, khóa `accounts` theo `uid` (`select … for update`).
5. Quyết toán lười (lazy settle) sản xuất, sinh học, job đến hạn liên quan.
6. Kiểm tra điều kiện, trừ chi phí, ghi kết quả, ghi `ledger_entries`, tăng `revision`.
7. Ghi `command_receipts`, commit, trả receipt.

Idempotency lookup bước 3 chỉ tối ưu; recheck unique request/hash dưới lock trong transaction trước khi mutate, gồm registry battle pending. Riêng battle.resolve: RPC prepare commit → nhả connection → CPU thuần → RPC finalize commit. Không bọc hai RPC trong BEGIN, không client gọi internal RPC hoặc gửi kết quả. Pending/resume/abort và lease/fence theo [BATTLE_TX_V1](D23-Battle-Transaction-Contract.md).

## 4. Scheduler
- Recovery battle: quét job hết lease/deadline mỗi 60s, batch ≤20; claim/CAS ngắn, nhả DB rồi mới simulate; abort và release đúng owner nguyên tử. Chỉ target chưa đo, có lazy recovery khi retry; không unlock bằng TTL đơn thuần.
- Cron Supabase mỗi phút gọi `jobs.tick`: lấy tối đa 200 job `running` có `end_at ≤ now()` theo `jobs_due`, dùng `for update skip locked`, chuyển sang `done`, ghi outbox thông báo.
- Mọi endpoint đọc cũng quyết toán lười nên trễ scheduler không đổi kết quả (D23.23).
- Mục tiêu trễ ≤ 60 giây (D23.44).

## 5. Bootstrap và delta
- `session.bootstrap` trả: `server_now`, `config_version`, `revision`, tài khoản, số dư, công trình, rồng (trang đầu), job, trứng, nhiệm vụ đang mở, cờ tính năng.
- `session.delta?since=<revision>` trả thay đổi kể từ revision; quá 1.000 revision thì trả snapshot mới.
- Danh sách rồng và phả hệ phân trang 50 mục (D23.30).

## 6. Hồ sơ khu vực `vn`
Chỉ bật khi phát hành tại Việt Nam ([pháp lý](../04-Business-LiveOps/LEGAL_COMPLIANCE.md) §1.2).

| Yêu cầu | Cách làm |
|---|---|
| Lưu họ tên, ngày sinh, số điện thoại tại Việt Nam | Bảng `vn_identity(uid, full_name, birth_date, phone_e164, verified_at, guardian_*)` ở `production-vn`. CSDL gameplay ở Seoul chỉ giữ `uid`, `region_profile` và `birth_year` để tính giới hạn. |
| Xác thực số điện thoại Việt Nam | `compliance.verify_phone` gửi OTP qua nhà cung cấp SMS trong nước; chưa xác thực thì `accounts.status` giữ `pending_verification`, chỉ cho chạy tân thủ bước 0 (TUT_001). |
| Dưới 16 tuổi do cha mẹ đăng ký | `compliance.guardian_consent`: số điện thoại và xác nhận của phụ huynh. |
| Dưới 18 tuổi: 60 phút/game, 180 phút/ngày | Bảng `game.playtime_daily(uid, day_vn, seconds)`. Cộng dồn theo heartbeat 60 giây của phiên đang ở foreground. Đạt 60 phút: mọi mutation trả `PLAYTIME_LIMIT`, client hiện thông báo và đăng xuất mềm. Job, sản xuất và ấp vẫn chạy (không phạt tiến trình). Đặt lại 00:00 giờ Việt Nam. |
| Cảnh báo sức khỏe, nhãn tuổi | Client hiện nhãn tuổi cố định ở HUD; cảnh báo theo cấu hình hồ sơ. |
| Chặn lách vùng | Hồ sơ gán theo quốc gia cửa hàng lúc tạo tài khoản; không đổi bằng ngôn ngữ hay IP (D17.29). |

## 7. Xóa và xuất dữ liệu tài khoản
Đáp ứng Google Play (lối xóa trong app và trên web) và Luật 91/2025.

1. **Yêu cầu:** `account.delete_request` từ app, hoặc form web xác thực bằng đăng nhập liên kết. Tài khoản khách chưa liên kết xóa được trong app.
2. **Chờ 7 ngày** **[Đề xuất]**: `status = deleting`, thu hồi mọi phiên, chặn mutation, job dừng. Người chơi đăng nhập lại có thể hủy (`account.delete_cancel`).
3. **Xóa:** xóa dòng trong mọi bảng `game.*` của `uid`, `vn_identity`, analytics gắn `uid_hash` ở spool/tổng hợp định danh và nhà cung cấp ngoài theo DSR (xác minh hoàn thành, không xóa ledger/legal hold trái quy định); xóa user trong Auth.
4. **Giữ lại có công bố:** `ledger_entries` và `reward_claims` gắn giao dịch mua (khi có bán) được ẩn danh hóa và giữ theo nghĩa vụ kế toán; `ops.audit_events` của xử phạt giữ 1 năm. Ghi rõ trong chính sách quyền riêng tư.
5. **Xuất:** `account.export` tạo file JSON gồm hồ sơ, số dư, rồng, lịch sử lớn; gửi link tải 24 giờ.

## 8. Sao lưu và khôi phục
- Pro có sao lưu hằng ngày của nền tảng; ngoài ra chạy `pg_dump` hằng ngày lên kho lưu trữ riêng, giữ 14 bản (D23.40).
- Thử khôi phục mỗi tháng vào môi trường tạm, chạy kiểm tra bất biến ledger; ghi kết quả.
- Mục tiêu: mất tối đa 24 giờ dữ liệu (RPO), khôi phục trong 4 giờ (RTO) **[Đề xuất]**. Nâng lên PITR khi doanh thu cho phép.

## 9. Bảo mật
- RLS bật trên mọi bảng; client không có quyền `insert/update/delete` trên `game.*`.
- `service_role` chỉ dùng trong Edge Function; không có trong APK (D23.09).
- Play Integrity token xác minh ở `session.bootstrap` và lệnh có giá trị ([chống gian lận](ANTI_CHEAT.md)).
- Rate limit theo `uid`: 60 mutation/phút, 2 `battle.resolve`/10 giây **[Đề xuất]**.
- Kiểm tra định kỳ bằng Supabase security advisors trước mỗi bản phát hành.

## 10. Kiểm thử P0 (gate D24)
1. Hai UID: không đọc/ghi được dữ liệu của nhau qua view, function, hay đoán ID (BOLA).
2. Gửi lại cùng `request_id` 100 lần song song: một kết quả, một bút toán.
3. Takeover phiên: lệnh từ phiên cũ bị từ chối.
4. Đổi giờ máy client: không ảnh hưởng thời gian job.
5. Ngắt kết nối sau commit trước khi trả: gửi lại nhận đúng receipt.
6. Bất biến: `sum(ledger.delta) = balances.amount` cho mọi tài khoản sau test tải.
7. Hồ sơ `vn`: chưa xác thực không chơi được; tài khoản dưới 18 bị chặn ở phút 60; job vẫn chạy.
8. Xóa tài khoản: sau 7 ngày không còn dữ liệu cá nhân; giao dịch mua (nếu có) chỉ còn bản ẩn danh.
9. Battle: fault injection A/B, stale lease, fence, reward UTC, reentry và pool instrumentation theo BATTLE_TX_V1; test thật ở local/staging trước release.


## ROSTER_V1 — schema và gate bổ sung

[Đặc tả](../01-Gameplay/D05-Dragon-Roster-Preservation.md). Schema dragons bổ sung roster_mode, preserved_at, last_roster_move_at, last_evaluated_at; pending hatch reservation theo UID/job unique, all grants/claims/move/release serialized under UID lock. Không cập nhật genome/parent/ID. Bootstrap chỉ active+counts, stored page ≤50. Feed/all/jobs/battle/gear/skill/lai/evolve validate active mode, move kiểm reservation và representative. Không tạo migration từ phác thảo cũ trước review; 1.000 owned là test target, chưa DB/storage benchmark.

## Hợp đồng dữ liệu P1 cho giao diện

[Dữ liệu UI trong H02 §6](../06-UX-UI/handoff/H02-Data-Model.md) là phần mở rộng của schema trên. Migration P1 phải bao phủ cả 11 dòng và ba trường tổng hợp bootstrap. Dùng khóa duy nhất (uid,x,y) cho đường, (uid,quest_id,period_key) cho nhiệm vụ và quyền truy cập theo chủ sở hữu cho mọi bản ghi. Kiểm thử bootstrap trên tài khoản mới/cũ, cạnh tranh claim và truy cập chéo tài khoản.

Người chơi có thể lưu hai mẫu ô Chiến đấu và Lao động cho từng rồng, áp dụng thủ công một chạm trên đảo. Chỉ một bộ có hiệu lực. Kiểm tra quyền sở hữu, ô đã mở, kỹ năng tương thích và trạng thái khóa trước khi thay toàn bộ ô trong một giao dịch. Giữ cooldown và snapshot công việc/trận đã bắt đầu. Dữ liệu cũ giữ bộ hiện hành, tạo mẫu khi người chơi lưu.

Thiết kế FK và vòng đời dữ liệu theo [quy trình xóa tài khoản](../04-Business-LiveOps/LEGAL_COMPLIANCE.md).

## Analytics độc lập
[FEASIBILITY_V1](../00-Product/FEASIBILITY-V1.md): server-authoritative event sau commit, async batch qua adapter; không gọi provider trong transaction, không dùng analytics làm nguồn reward/ban. Bounded spool TTL 24h, cap 10.000 hàng/10 MiB, drop telemetry ưu tiên thấp khi đầy, không ảnh hưởng ledger/receipt/audit. Chưa migration/SDK.

## Máy chủ cập nhật đảo khi người chơi đăng nhập lại

Wings to Light yêu cầu kết nối mạng để chơi. Khi mất kết nối, client báo mất mạng và tạm dừng thao tác gameplay. Khi kết nối lại, client lấy trạng thái và đối chiếu biên nhận của các lệnh đã gửi trước lúc mất mạng. Trong thời gian người chơi vắng mặt, chỉ những tiến trình tự động do luật game cho phép mới được máy chủ tính theo thời gian đã trôi qua.

Đơn vị quyết toán là đảo của một UID. Kho thức ăn, đệm từng nhà, sinh học của rồng active, lịch làm/nghỉ và reservation cùng tham chiếu một revision. Rồng preserved áp dụng freeze của ROSTER_V1. Đọc hồ sơ riêng và bootstrap dùng cùng ảnh trạng thái đã commit. Tách phép tính khỏi transaction dài theo quy trình sau.

1. Chụp revision, watermark UTC, phiên bản luật, trạng thái, phần dư fixed-point và các mốc đã biết. Chốt một thời điểm đích theo giờ server. Chia khoảng tại giao dịch hoặc lần đổi config có hiệu lực để mỗi đoạn dùng đúng luật.
2. Tính ngoài DB. Nhảy thẳng tới mốc sớm nhất có thể đổi tốc độ hoặc quyền phân bổ, gồm đầy đệm, đổi ngưỡng no/năng lượng, hồi phục, kết thúc job và reservation. Tích phân tốc độ trên khoảng nửa mở trước mốc, mang phần dư sang đoạn kế. Đệm đầy chỉ dừng tích lũy ở nhà đó. Thức ăn chưa thu hoạch vẫn ở đệm.
3. Tại cùng timestamp, kết toán khoảng vừa qua, giải phóng job tới hạn, rồi xử lý auto-feed theo D06 (bảo tồn, đói, đang làm nhiệm vụ, rồng non, còn lại). Kiểm tra bật/tắt, mức dự trữ và số dư khả dụng sau mỗi suất. Nếu cùng ưu tiên, dùng ID cá thể ổn định. Đánh giá nghỉ và luân phiên trên trạng thái vừa cập nhật. Duyệt công trình theo ID ổn định, mỗi rồng đủ điều kiện chỉ nhận một chỗ; nhà thiếu người tiếp tục ở tốc độ cơ sở. Lệnh người chơi tại thời điểm đích xét sau các mốc đã đến hạn. Mốc không làm thay đổi trạng thái chỉ được xét lại khi đầu vào liên quan đổi để tránh lặp tại cùng timestamp.
4. Chạy theo ngân sách CPU/số mốc đo trên staging. Tại biên hoàn tất của một timestamp, commit checkpoint, phần dư, watermark và chênh lệch ledger trong một transaction ngắn với điều kiện revision vẫn khớp. Khóa duy nhất theo UID và revision đầu ngăn ghi hai lần. Nếu revision đã đổi, bỏ kết quả tính cũ và đọc lại. Worker tiếp tục từ checkpoint qua hàng đợi bền vững. Khi còn tồn, bootstrap trả snapshot nhất quán kèm as_of, trạng thái đang đồng bộ và mốc đọc tiếp. Lệnh ghi phụ thuộc phải đợi UID bắt kịp tới thời điểm lệnh, retry cùng request_id. Không cấp sản lượng dự kiến hoặc bỏ thời gian còn thiếu để kịp trả lời.

**Nghiệm thu.** So sánh với mô hình tham chiếu bước nhỏ trên cùng seed sau 8 giờ người chơi đã đăng xuất, với, 40 rồng active, 9 nhà và một kho. Thử hết thức ăn đúng lúc hai rồng đói, nhiều nhà tranh cùng rồng, đệm đầy, thay đổi config, crash trước/sau commit, hai thiết bị và login liên tiếp. Chạy cùng khoảng thời gian một lần và chia thành nhiều đoạn tùy ý; đối chiếu số dư, phần dư, ledger ròng, phân công, sinh học và watermark cuối. Đo riêng p95 bootstrap trên mạng thử theo D23.44, thời gian tới khi đảo dùng được và độ trễ hàng đợi. Phản hồi pending nhanh chưa đủ chứng minh mục tiêu trải nghiệm. Chọn kích thước đoạn và kích hoạt worker sau benchmark.
