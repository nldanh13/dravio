# Sổ tay xử lý sự cố vương quốc (runbook)

Mục tiêu: bất kỳ kỹ sư nào trong nhóm, không cần hỏi trưởng nhóm, đưa vương quốc về trạng thái chơi được trong **dưới 15 phút**. Mỗi kịch bản có: dấu hiệu, lệnh kiểm chứng, cách xử lý, cách xác nhận đã ổn và việc **không được làm**.

Repo chưa có hạ tầng production (xem [OPERATIONS.md](OPERATIONS.md)); các lệnh dưới đây đúng với host Node trong `Backend/Realm`, PostgreSQL và Redis hiện có. Chạy từ `Backend/Realm`, với `DATABASE_URL`, `REDIS_URL` và `DRAVIO_OPERATOR` đã cấp riêng. Không dán URL, mật khẩu, token hay UID người chơi vào chat, GitHub hay ảnh chụp.

## Quy tắc chung khi trực

1. Ghi giờ bắt đầu, người trực và mã vương quốc vào kênh sự cố trước khi làm gì.
2. Ưu tiên **công tắc ngắt** (`ops.mjs pause`) hơn sửa dữ liệu. Công tắc được ghi vào `dravio_ops_audit` và có thể mở lại.
3. Không sửa tài sản người chơi bằng SQL tay. Bồi thường đi qua `admin.mjs` (maker–checker, kịch bản 10).
4. Mọi lệnh đọc hồ sơ, hóa đơn hay phiếu hỗ trợ đọc từ **nút chính** PostgreSQL. Repo hiện không dùng bản sao đọc; khi thêm, xem mục "Đọc bản sao" ở cuối.
5. Kết thúc: ghi mốc giờ phục hồi, lệnh đã chạy và việc cần làm tiếp vào biên bản. Diễn tập theo lịch ở cuối tệp.

## Truy vấn dùng chung

```sql
-- Q1. Chuỗi khóa: ai chặn ai, đã chờ bao lâu.
SELECT a.pid, now() - a.query_start AS waited, a.state, pg_blocking_pids(a.pid) AS blocked_by,
       left(a.query, 120) AS query
FROM pg_stat_activity a
WHERE cardinality(pg_blocking_pids(a.pid)) > 0 ORDER BY waited DESC;

-- Q2. Giao dịch mở lâu (giữ khóa, chặn VACUUM).
SELECT pid, now() - xact_start AS open_for, state, left(query, 120) AS query
FROM pg_stat_activity WHERE xact_start < now() - interval '30 seconds' ORDER BY open_for DESC;

-- Q3. Nút này là chính hay bản sao.
SELECT pg_is_in_recovery() AS replica, now() - pg_last_xact_replay_timestamp() AS replay_lag;
```

## 1. Host vương quốc chết hoặc không sẵn sàng

- **Dấu hiệu:** người chơi không vào được đảo; `/healthz` lỗi hoặc `ready:false`.
- **Kiểm chứng:** `node local.mjs health` (máy dev) hoặc `curl -s http://<host nội bộ>:2568/healthz`. Xem `ready`, `workers/limit`, `paused`.
- **Xử lý:** nếu có standby (`node host.mjs --standby` cùng realm, cùng DB), nó tự lấy khóa vương quốc khi host chính mất lease; chờ tối đa 30 giây. Không có standby: khởi động lại host bằng service manager (SIGTERM, không `kill -9`).
- **Xác nhận:** `/healthz` `ready:true`; mở lại đúng một tài khoản thử, gửi lệnh thu hoạch, thấy biên nhận.
- **Không:** chạy hai host chính cùng realm bằng tay. Khóa advisory và fence đã ngăn ghi kép, nhưng host thừa chỉ làm rối log.

## 2. PostgreSQL nghẽn khóa

- **Dấu hiệu:** lệnh đảo và chat của **mọi** vương quốc chậm cùng lúc; log `slow island command` tăng.
- **Kiểm chứng:** chạy Q1 và Q2. Tìm pid đứng đầu chuỗi (không nằm trong `blocked_by` của ai).
- **Xử lý:** `SELECT pg_cancel_backend(<pid>);` cho câu lệnh đứng đầu. Chỉ dùng `pg_terminate_backend` khi cancel không có tác dụng sau 30 giây. Nếu là DDL lúc khởi động: host đã đặt `lock_timeout` 2 giây và tự thử lại; dừng host vừa khởi động thay vì giết giao dịch người chơi.
- **Xác nhận:** Q1 rỗng; p95 lệnh đảo về mức thường (trace hoặc log).
- **Không:** `CREATE INDEX` không `CONCURRENTLY` trên bảng đang có dữ liệu. Index mới phải qua `createIndexConcurrently` (kịch bản xây dựng ở [OPERATIONS.md](OPERATIONS.md)).

## 3. PostgreSQL chuyển nút chính (failover) hoặc chỉ đọc

- **Dấu hiệu:** lỗi `25006 read-only transaction`, `57P01` trong log; ghi thất bại, đọc vẫn chạy.
- **Kiểm chứng:** Q3 trên địa chỉ `DATABASE_URL` đang dùng. `replica = true` nghĩa là DNS hoặc proxy còn trỏ vào nút cũ.
- **Xử lý:** `db.mjs` tự bỏ kết nối báo chỉ đọc và giới hạn tuổi kết nối, nên sau khi DNS/proxy trỏ đúng nút chính mới, host tự hồi phục trong tối đa vòng đời kết nối. Nếu sau 2 phút vẫn lỗi: khởi động lại host (kịch bản 1).
- **Xác nhận:** Q3 `replica = false`; một lệnh thu hoạch thử có biên nhận.
- **Không:** trỏ host vào bản sao để "đỡ" ghi.

## 4. Lưu trữ WAL lỗi hoặc ổ đĩa sắp đầy

- **Dấu hiệu:** `node dr.mjs status --max-rpo 60` thoát mã 2; dung lượng đĩa PostgreSQL tăng nhanh.
- **Kiểm chứng:** `node dr.mjs status --max-rpo 60` (đọc `pg_stat_archiver`); `SELECT pg_size_pretty(pg_database_size(current_database()));`
- **Xử lý:** sửa đích lưu trữ (quyền, dung lượng, mạng) để `archive_command` chạy lại; WAL tồn sẽ tự đẩy. Dung lượng do bảng: chat và nhật ký liên minh tự `DROP` theo ngày; bảng khác xem `pg_stat_user_tables` trước khi dọn.
- **Xác nhận:** `dr.mjs status` thoát mã 0, segment cuối dưới 60 giây.
- **Không:** xóa tệp trong `pg_wal` bằng tay.

## 5. Redis/Valkey mất hoặc chậm

- **Dấu hiệu:** `/healthz` `ready:false` vì `redis.isReady`; analytics `dropped` tăng.
- **Kiểm chứng:** `redis-cli -u "$REDIS_URL" PING`; `redis-cli -u "$REDIS_URL" INFO memory | grep used_memory_human`.
- **Xử lý:** Redis không phải nguồn sự thật. Khôi phục dịch vụ Redis; host giữ trạng thái công tắc đã biết, không tự mở lại. Sau khi Redis trống (mất dữ liệu), bật lại các công tắc còn hiệu lực theo nhật ký:
  `SELECT DISTINCT ON (feature) feature, action, reason FROM dravio_ops_audit WHERE realm_id='<realm>' ORDER BY feature, at DESC;` rồi `node ops.mjs pause <realm> <feature> "<lý do cũ>"` cho mỗi dòng `pause`.
- **Xác nhận:** `node ops.mjs status <realm>` khớp nhật ký; `/healthz` `ready:true`.
- **Không:** chạy `FLUSHALL` hoặc xóa khóa `dravio:{<realm>}:*` để "làm sạch".

## 6. Cảnh báo khai thác kinh tế

- **Dấu hiệu:** Slack/Telegram báo đột biến hoặc vượt trần mỗi tài khoản, kèm lệnh `ops.mjs pause` gợi ý.
- **Kiểm chứng:** `node inspect.mjs economy <realm>` (chi tiết, có UID: chỉ xem trong terminal riêng).
- **Xử lý:** `node ops.mjs pause <realm> <feature> "<mô tả lỗi, bản client>"`. Tính năng: `breeding`, `hatchery`, `crafting`, `gear`, `mail`, `quests`, `pve`, `expeditions`, `survival`, `research`, `rally`, `beacon`, `duel`, `chat`, `alliance`, `tickets`. Timer đang chạy vẫn kết toán; nếu lỗi nằm trong kết toán thì dừng cả realm (kịch bản 1, không bật lại).
- **Xác nhận:** `node ops.mjs status <realm>` có tính năng trong `paused`; khung 5 phút kế tiếp không còn cờ mới.
- **Không:** trừ tài sản bằng SQL. Thu hồi qua quy trình bồi thường/điều chỉnh có duyệt (kịch bản 10).

## 7. Bản client lỗi đang lan

- **Dấu hiệu:** lỗi chỉ xuất hiện ở một phiên bản app; phiếu hỗ trợ cùng triệu chứng.
- **Xử lý:** nếu lỗi gắn với một tính năng, `ops.mjs pause` tính năng đó (kịch bản 6). Nếu cần buộc cập nhật đường social, đặt `DRAVIO_REALM_MIN_CLIENT=2` cho host chính và standby rồi khởi động lại; client cũ nhận màn cập nhật. Tạm dừng phát hành theo tỷ lệ trên Google Play Console.
- **Xác nhận:** phiếu mới cùng triệu chứng dừng tăng.
- **Không:** tải mã C# hoặc Lua từ máy chủ để "vá nóng" ngoài quy trình review ([OPERATIONS.md](OPERATIONS.md)).

## 8. Lệnh đảo chậm (người chơi báo "đơ")

- **Kiểm chứng:** tìm dòng `slow island command` có `trace_id`; với collector OTLP, mở trace đó. Bốn chặng `worker.compute`, `pg.commit`, `realm.publish`, `client.send` cho biết chậm ở đâu.
- **Xử lý:** `pg.commit` cao → kịch bản 2. `worker.compute` cao trên mọi lệnh → CPU host; giảm `DRAVIO_REALM_WORKERS` hoặc chuyển realm sang máy khác. Chỉ một endpoint → `ops.mjs pause` tính năng đó.
- **Không:** gắn UID hay mã liên minh làm nhãn metric/span để "dễ lọc". Nhãn chỉ nhận tập hữu hạn (`trace.mjs` `SPAN_ATTRIBUTES`); tra theo người chơi bằng log hoặc trace id.

## 9. Mất dữ liệu: khôi phục tới một thời điểm

- **Kiểm chứng:** xác định mốc cuối còn đúng (giờ UTC) từ log, cảnh báo kinh tế hoặc báo cáo người chơi.
- **Xử lý:** dừng host chính và standby (SIGTERM). Trên máy staging cùng major PostgreSQL: `node dr.mjs drill --base <base> --wal <wal> --target <ISO UTC> --max-rto 1800` để thử trước, rồi khôi phục cụm thật theo cùng mốc; đổi DNS/endpoint chỉ sau khi đếm hồ sơ khớp.
- **Xác nhận:** số hồ sơ theo realm khớp kết quả drill; tài khoản thử mở được và biên nhận cuối trước mốc còn nguyên.
- **Không:** khôi phục đè lên cụm đang chạy khi chưa có bản sao của nó.

## 10. Bồi thường hoặc điều chỉnh tài sản

- **Xử lý:** người lập: `node admin.mjs propose <realm> <account> '<items json>' "<lý do>"`; người duyệt khác: `node admin.mjs pending`, `node admin.mjs approve <grant_id>`. Kiểm chuỗi kiểm toán: `node admin.mjs verify`.
- **Xác nhận:** `verify` báo chuỗi nguyên vẹn; người chơi nhận đúng một lần.
- **Không:** một người vừa lập vừa duyệt khoản trên ngưỡng; sửa `dravio_admin_audit_logs` (trigger từ chối).

## Đọc bản sao (khi thêm Read Replica)

Hiện mọi truy vấn đọc nút chính. Khi thêm bản sao đọc để giảm tải bảng xếp hạng hay hồ sơ công khai:

- Đọc **của chính tài khoản** trong 5 giây sau lần ghi gần nhất của tài khoản đó phải về nút chính (read-your-own-writes). Lưu mốc ghi cuối theo tài khoản ở host, không ở client.
- Tra cứu hóa đơn, biên nhận nạp tiền, phiếu hỗ trợ và mọi đối soát CSKH luôn đọc nút chính.
- Bản sao trễ quá 3 giây (`replay_lag` ở Q3) thì host ngừng gửi đọc sang nó cho tới khi về dưới 1 giây.

## Lưu trữ và chi phí mạng (khi dựng production)

- Đặt host realm, PostgreSQL và Redis của cùng realm trong **một vùng sẵn sàng**; bản sao chỉ dùng để chuyển dự phòng. Lưu lượng chéo AZ tính phí từng GB ở hai chiều.
- Tài nguyên tĩnh (Addressables, bản vá dữ liệu khi được duyệt) đặt sau CDN hoặc kho không tính phí egress; không phục vụ từ host realm.
- Theo dõi egress theo dịch vụ hằng tuần; báo động khi một tuần tăng quá 30% so với số phiên.

## Diễn tập (GameDay) mỗi quý

| Quý | Kịch bản | Người chạy | Đạt khi |
|---|---|---|---|
| 1 | 1 + 2 (host chết, nghẽn khóa) | kỹ sư chưa từng trực | phục hồi < 15 phút chỉ với tệp này |
| 2 | 9 (khôi phục tới thời điểm) trên staging | kỹ sư backend | RTO < 30 phút, RPO < 1 phút |
| 3 | 5 + 6 (Redis mất, công tắc ngắt) | kỹ sư client | công tắc khớp nhật ký sau khôi phục |
| 4 | 3 + 7 (failover, client lỗi) | trưởng nhóm quan sát, không làm | không ai phải hỏi trưởng nhóm |

Sau mỗi buổi: sửa ngay bước nào sai hoặc thiếu lệnh trong tệp này, cùng PR với biên bản.
