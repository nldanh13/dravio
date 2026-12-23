# Staging Alpha P1 kín · vận hành 10–50 người

**Không phải production.** CURRENT §§2–4 và P1 freeze giữ nguyên. Dùng chung client Android Alpha P1, không bật Realm, P2–P4, Lõi Đảo, march, guild, PvP, shop/IAP, ads hoặc GM. Realm Compose chỉ dành cho multiplayer dev. P1 ghi atomic `island.sav`/`island.bak` riêng từng hồ sơ, **không dùng PostgreSQL/Redis**. Không đưa volume dev lên Internet.

## Khởi chạy (Linux, Node 22, .NET 8)

1. Dùng OS user chuyên dụng, volume riêng ngoài repo (mode 700; `umask 077`); root tuyệt đối không symlink. Publish IslandServer Release; `cd Backend/Realtime && npm ci --omit=dev --ignore-scripts`. Không dùng credentials production. Tạo `invites.json` trong root (mode 600), JSON array tối đa 50 dòng, mỗi dòng có đúng `id` (alias ngẫu nhiên không chứa tên/email, 1–32 chữ thường/số/_/-) và `sha256` (SHA-256 hex của mã mời). Mỗi mã là **32 byte CSPRNG chuyển thành 64 ký tự hex lowercase**, phân phối riêng cho tester, không đưa mã thô vào allowlist, CLI, log hoặc build. Ví dụ tạo danh sách và mã bằng script dưới đây, chỉ chạy trên terminal riêng, không record stdout:

   ```sh
   umask 077
   export DRAVIO_ALPHA_ROOT=/srv/dravio-alpha
   mkdir -m 700 "$DRAVIO_ALPHA_ROOT"
   node --input-type=module <<'JS'
   import {randomBytes,createHash} from 'node:crypto';
   import {writeFileSync} from 'node:fs';
   const rows=Array.from({length:20},(_,i)=>{
     const token=randomBytes(32).toString('hex');
     return {id:'tester-'+(i+1),token,sha256:createHash('sha256').update(token).digest('hex')};
   });
   writeFileSync(process.env.DRAVIO_ALPHA_ROOT+'/invites.json',
     JSON.stringify(rows.map(({id,sha256})=>({id,sha256}))),{mode:0o600,flag:'wx'});
   // Operator privately distributes, then securely removes this handout.
   writeFileSync(process.env.DRAVIO_ALPHA_ROOT+'/alpha-handout.json',
     JSON.stringify(rows.map(({id,token})=>({id,token}))),{mode:0o600,flag:'wx'});
   JS
   ```

2. Dịch vụ (systemd, user không root, restart có kiểm soát):

   ```sh
   export DRAVIO_DEPLOYMENT=alpha-p1 DRAVIO_REALTIME_P1=1
   export DRAVIO_ALPHA_ROOT=/srv/dravio-alpha
   export DRAVIO_ISLAND_SERVER=/abs/publish/Dravio.IslandServer
   export DRAVIO_REALTIME_PORT=2567
   unset DRAVIO_REALTIME_TOKEN DRAVIO_ISLAND_DIR DEBUG
   node server.mjs
   ```

   Thiếu mode P1/roster, roster trùng, hồ sơ không riêng hoặc root đang bị khóa thì từ chối. Danh sách nạp một lần; thu hồi mã: dừng sạch, xóa dòng hoặc thay hash giữ nguyên id; không đổi id hồ sơ. Không chạy hai host trên cùng root. Với lỗi crash giữ `.alpha-lock`: chỉ gỡ sau khi xác minh **host và toàn bộ worker đã chết**, bảo toàn save, backup trước khi khởi chạy; startup bind thất bại cũng có thể giữ khóa. Không dùng host legacy để mở root này.
3. Proxy TLS thật: chỉ mở 443; chỉ route POST `/matchmake/create/island_p1` và WSS seat reservation vào **cùng một** loopback port, không public `/healthz` hoặc `/matchmake/create/island`. Timeout WS ≥40s; bật giới hạn theo IP ở proxy (cân nhắc NAT của tester), body ≤2 KiB cho matchmaking, không truyền log query/body/headers, tắt access/error debug có raw URL. Primary/fallback cùng một backend, không nhân đôi save. Firewall không mở 2567, DB, Redis. Scope máy chủ bảo vệ bằng SHA-256 mã ngẫu nhiên, một worker/account, tối đa 50 invite, 64 upgrade/room dự trữ, bucket matchmaking 64 burst/12 mỗi giây, mỗi invite 6 burst/giây hồi 1, command 12 burst/4 mỗi giây; frame limit/deadline như cũ. Không tin X-Forwarded-For; cap global không thay WAF. Worker không nhận env credentials/gate ngoài P1.
4. Theo dõi nội bộ `curl -fsS http://127.0.0.1:2567/healthz`: chỉ counters rooms/workers/sockets/denied/throttled/connectionErrors/RSS host, không có label theo UID/IP/mã. Cảnh báo khi workers/sockets không giảm sau logout, lỗi tăng, RSS và ổ đĩa tăng liên tục (70%/80% dung lượng), p95 > 1s (ngưỡng quan sát ban đầu, không SLA). Giới hạn journal rotation, disk quota, RSS/cgroup theo kết quả đo host thật; không log payload hay save. Đo RSS cả cây tiến trình, không chỉ Node. Thu thập health từ loopback; không bật OTLP/analytics bên ngoài.

## Backup/restore và diễn tập

- Báo bảo trì, chặn POST/upgrade ở proxy, SIGTERM host, chờ exit 0 và kiểm không còn worker. Không copy live. Root backup và restore riêng tư, cùng OS user, đường dẫn tuyệt đối, đích mới **chưa tồn tại**, parent mode 700.
  ```sh
  node staging-backup.mjs backup /srv/dravio-alpha /private/archive/day1
  node staging-backup.mjs restore /private/archive/day1 /private/recovery/day1
  ```
  Lưu `invites.json` (hash), sav, bak, lock marker; kiểm SHA-256 header và manifest. Bỏ bản tmp chưa commit; primary mất/corrupt thì fail chứ không tự reset. Giữ profile đã cấp kể cả mã bị thu hồi. Copy xong có manifest; bản thiếu manifest không restore. Archive được sao lưu mã hóa ngoài máy, hạn lưu đề xuất 14 ngày trong đợt thử, xác nhận với chủ dự án; manifest chống hỏng vô tình, không thay xác thực/backup bất biến.
- Mở máy chủ thử với root restore, đọc đúng UID/sequence, retry cùng receipt, kiểm không tạo UID mới. Khi cutover, dừng cả hai, đổi service root; không mở song song origin và không hồi sinh mã đã thu hồi: đối chiếu roster hiện tại, danh sách yêu cầu xóa và snapshot trước mở. Bản backup chỉ giữ tiến trình đến mốc copy, không PITR file; RPO theo lịch backup, RTO cần đo thật. Nếu một restore bị lỗi giữ nguyên live/backup. Thử lại thật trước mời tester.
- CI: `DRAVIO_ISLAND_SERVER=/abs/publish/Dravio.IslandServer node test/staging-load.mjs 20 180` (Linux, npm ci dev deps), chỉ tạo root synthetic. Đo p50/p95/p99, RSS host + worker, drain 0 room/socket/worker, backup+restore, reopen UID/receipt. Tăng 50 trên máy staging tương đương trước khi mời đủ 50. Realm PostgreSQL/Redis test riêng `node load.mjs 20 10 --drain-live --soak-seconds=180` với DB/schema disposable loopback; `dr.mjs`/dataops PITR fixture không phải backup cho P1. Không chạy soak vào hồ sơ thật.
