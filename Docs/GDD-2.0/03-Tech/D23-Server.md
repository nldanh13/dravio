# D23 — Máy chủ và kiến trúc kỹ thuật

**Đặc tả bottom-up 2026-12-05 | 50 quyết định được ủy quyền.** Giữ 547 quyết định trước đó trên main. Số liệu mới là baseline thử nghiệm D24; chưa triển khai, chưa kiểm thử runtime.

## Luồng, phụ thuộc và ngoại lệ

### Mô hình dữ liệu logic (tên dự kiến, không phải migration)
| Domain | Bảng/record chính | Bất biến |
|---|---|---|
| Account | accounts, active_sessions, region_profiles, entitlements | UID stable, 1 active epoch |
| Island | islands, buildings, layouts, builder_assignments | 1 active layout; footprint hợp lệ |
| Economy | balances, ledger_entries, reservations, producer_state | balance ≥0; reservation ≤balance khả dụng khi chạy |
| Dragon | dragons, genome_private, bio_state, lineage, skill_state, gear_instances, egg_store | 1 chủ; 1 nhiệm vụ; không lộ gen ẩn |
| Jobs | jobs, job_assignments, due_index, outbox | transition hợp lệ; receipt unique |
| Tech | tech_catalog, tech_levels | level ≤cap, DAG hợp lệ |
| World/combat | regions, nodes, missions, cargo, battles, battle_tactics, battle_logs, raid_receipts | stock ≥0; một kết quả/trận |
| Social/trade | alliances, memberships, helps, projects, listings, contracts | quyền theo vai trò; match atomic |
| Progress | quest_state, claims, codex, titles, inventory | unique reward, quantity ≥0 |
| Operations | command_receipts, config_versions, feature_flags, audit_events | idempotency, version, rollback |

### Contract API logic
- Đọc: bootstrap, delta, catalog, roster/page, genealogy/branch, map/chunk, battle/report, alliance/page, market/page. Authorization server; cursor bounded.
- Ghi: session/takeover, harvest, build/start/cancel, feed, assign, breed/confirm, hatch, evolve, learn/upgrade/equip, research/queue/start/speedup, mission/start/recall, battle/resolve, layout/save/activate, trade/match, quest/claim. Envelope: request_id, session_epoch, expected_revision (nếu cần), payload; response receipt_id, server_now, revision, result/error_code, delta.
- Bắt buộc idempotency + transaction cho mọi ghi trạng thái; battle.resolve có hai transaction riêng, không bao CPU; kiểm tra input range, owner, version và feature flag. Auth không đồng nghĩa authorization.
- Bất biến tài nguyên: mint/sink có loại nguồn, transfer có debit/credit cùng transaction, không dùng client clock. Nếu scheduler lag, lazy resolver quyết toán đúng cutoff khi đọc.
- **DIR.01 / BATTLE_TX_V1:** `battle/resolve` một lần gọi bình thường, hai transaction ngắn (prepare/finalize) bao quanh mô phỏng 10 Hz thuần ngoài DB. Không giữ connection/row lock khi tính CPU; reservation bền vững và lease/fence chống race. Thưởng, ledger, receipt và giải phóng reservation nguyên tử ở finalize. [Hợp đồng](D23-Battle-Transaction-Contract.md). CPU <500 ms và log ≤64 KB là mục tiêu; PvP/boss tắt, settlement riêng trước mở.
### Kịch bản tải và khôi phục
Chạy local/staging không phát sinh chi phí: 100 users với thu hoạch, bio catchup, 2 tech slots, 5 gather trips, 20 battle sessions. Kiểm tra concurrent harvest/loot/match/claim, fault injection sau commit trước response, restart worker, restore backup. Nếu 100 không đạt thì giới hạn rollout ở mức đã chứng minh, không tăng phí tự động. Không coi các chỉ tiêu là đo thực tế. 

## Truy vết luật gameplay và kỹ thuật
|ID|Chọn|Quyết định|
|---|---|---|
|D23.01|Tùy chỉnh|Giữ Unity Android client và Supabase Seoul; dev/alpha gói miễn phí, từ beta được nâng Pro khoảng 25 USD/tháng có spend cap; chi phí khác phải duyệt riêng. Định hướng 2026-12-06 (DIR.08), thay Ủy quyền.|
|D23.02|Ủy quyền|Kiến trúc modular monolith: Auth/session, account/island, dragons, economy/jobs, world/combat, social/market, rewards; một nguồn dữ liệu có thẩm quyền.|
|D23.03|Ủy quyền|Chỉ server quyết định số dư, sở hữu, RNG, chiến đấu, trạng thái nhiệm vụ, quyền và phiên; Unity render, input, nội suy và preview.|
|D23.04|Ủy quyền|Game online bắt buộc; client mất mạng read-only, không tích lũy lệnh offline, job hợp lệ tiếp tục theo timestamp.|
|D23.05|Ủy quyền|Account UID ổn định; khách online có save server, liên kết theo D01, không dùng device ID làm quyền sở hữu.|
|D23.06|Ủy quyền|Một phiên chơi active/account, server lưu session epoch và expiry; login thiết bị mới có xác nhận takeover, vô hiệu mutation phiên cũ.|
|D23.07|Ủy quyền|Mọi mutation kiểm tra auth subject, active session epoch, account status, profile, ownership, version và idempotency key.|
|D23.08|Ủy quyền|Không tin user_metadata chỉnh được để phân quyền; role/region entitlement server kiểm tra, token cũ không đủ quyền takeover.|
|D23.09|Ủy quyền|Client chỉ giữ key public/publishable và token cần thiết trong secure storage; không service_role, secret, seed RNG, thông tin gen ẩn.|
|D23.10|Ủy quyền|Tách schema nội bộ khỏi API đọc; deny mặc định, bật RLS trên bảng exposed, policy theo owner/member/quyền thực tế.|
|D23.11|Ủy quyền|Không cho client UPDATE số dư, job, dragon, reward hoặc battle result trực tiếp; mutation qua endpoint kiểm tra quyền.|
|D23.12|Ủy quyền|Ưu tiên invoker và grants tối thiểu; privileged function nếu cần ở schema riêng, search_path cố định, auth check, revoke public execute.|
|D23.13|Ủy quyền|Views/API read model chỉ trường được phép, không bypass RLS; kiểm tra BOLA với hai UID và cả khách/linked.|
|D23.14|Ủy quyền|Dữ liệu tiền dùng integer 64-bit và check >=0; giá, lượng, thời gian và cap validate server, không float rounding tùy client.|
|D23.15|Ủy quyền|Mỗi mutation có request_id unique per account/scope, payload hash; retry đúng input trả receipt, cùng key khác payload từ chối.|
|D23.16|Ủy quyền|Giao dịch nhiều tài khoản khóa theo thứ tự UID, nhiều tài sản theo ID; optimistic revision hoặc row lock tránh double-spend.|
|D23.17|Ủy quyền|Mọi event thay đổi trạng thái và outbox nằm cùng transaction; consumer idempotent, không tuyên bố exactly-once network.|
|D23.18|Ủy quyền|Số dư/reservation ledger duy nhất D11.50; giữ chỗ vẫn trong balance, không bảo vệ thêm, active cost đã trừ.|
|D23.19|Ủy quyền|Đặt trước, claim, loot, trade, hatch, equip, breed, evolve là transaction có invariants rõ, không âm stock/quantity.|
|D23.20|Ủy quyền|Một active mission per dragon bằng unique partial index/constraint tương đương; trần đội/job kiểm tra trong lock tài khoản.|
|D23.21|Ủy quyền|Job engine dùng start_at, end_at, paused_remaining, version, state, reservation_id; không per-user/per-second tick.|
|D23.22|Ủy quyền|Mọi thay đổi rate quyết toán đoạn thời gian trước rồi snapshot tốc độ mới; integer/fixed-point tích lũy phần lẻ hợp lý.|
|D23.23|Ủy quyền|Scheduler xử lý due jobs theo index end_at, batch nhỏ, lease/lock chống hai worker; lazy catchup khi đọc/mutation.|
|D23.24|Ủy quyền|Sinh học chỉ no, năng lượng, sức khỏe, tuổi và timestamp theo IMP; resolve ngưỡng/sự kiện, không log mỗi phút.|
|D23.25|Ủy quyền|Sản xuất tính theo thời điểm/rate/cap nội bộ, harvest atomic vào balance; world node stock và regen theo sự kiện.|
|D23.26|Tùy chỉnh BATTLE_TX_V1|Trận dùng snapshot/version/seed bất biến; engine xác định thuần ngoài DB; không lệnh trong trận, không checkout connection trong CPU; recovery cùng seed, fence mới.|
|D23.27|Ủy quyền|PvE alpha chỉ số encounter nhỏ, server kết quả có thẩm quyền, không dùng Unity report làm reward; giới hạn concurrent battle.|
|D23.28|Tùy chỉnh BATTLE_TX_V1|Một lần gọi bình thường, prepare/finalize hai transaction ngắn; reservation bền vững, lease/fence, receipt terminal; tối ưu CPU/replay không đổi kết quả; PvP/boss tắt đến gate riêng.|
|D23.29|Ủy quyền|API bootstrap trả server_now, config_version, revision và state summary; delta từ cursor revision, snapshot mới khi cursor quá cũ.|
|D23.30|Ủy quyền|Payload phân trang roster, genealogy, report, chat, POI; không gửi toàn genome chưa khám phá hoặc toàn world.|
|D23.31|Ủy quyền|Realtime chỉ kênh đang mở và có quyền, ưu tiên pull delta có backoff; không subscribe từng rồng/công trình.|
|D23.32|Ủy quyền|Client countdown nội suy UTC server offset, clock máy không quyết định kết quả; reconnect reconcile revision, không sửa số dư cục bộ.|
|D23.33|Ủy quyền|Config catalog version immutable: tech, loot, recipe, combat, prices, region, feature flags; validate DAG, IDs, caps trước publish.|
|D23.34|Ủy quyền|Job active giữ version cũ; migration idempotent, không xóa quyền sở hữu; staged rollout/rollback config không đổi job đã commit.|
|D23.35|Ủy quyền|Region profiles server-controlled, feature flags theo vùng/tài khoản/phiên bản; fallback PvE, giữ entitlement đã kiếm.|
|D23.36|Ủy quyền|Privacy tối thiểu dữ liệu: email/token auth riêng, không lưu IP/device identifier dư thừa; log redaction, quyền admin audit.|
|D23.37|Ủy quyền|Export/delete account và consent theo policy vùng; trước xóa revoke session, chặn mutation; xử lý retention/billing theo nghĩa vụ xác nhận.|
|D23.38|Ủy quyền · sửa 2026-12-06|Đề xuất retention: command receipt 30 ngày tối thiểu theo retry window, report 30 ngày, chat hiển thị 30 ngày và **lưu trữ 24 tháng** (người dùng chốt, [08-Chat](../08-Chat/CH03-Safety-Moderation.md)), raw log 14 ngày; ledger/entitlement theo audit cần thiết.|
|D23.39|Ủy quyền|Không xóa receipt còn cần chống double claim: durable unique transaction/reward IDs giữ suốt vòng đời tài khoản hoặc tombstone phù hợp.|
|D23.40|Ủy quyền|Backup/export định kỳ trong khả năng plan, restore rehearsal trước mở beta; không giả định free plan có PITR hoặc SLA.|
|D23.41|Ủy quyền|Rate limit theo account/IP ở mức tối thiểu cần thiết, exponential backoff+jitter, pagination cap và circuit breaker.|
|D23.42|Ủy quyền|Theo dõi p50/p95/p99 latency, DB CPU/connection/storage/egress, lỗi, conflict, scheduler lag, FPS và crash; chỉ aggregate không telemetry nhạy cảm.|
|D23.43|Ủy quyền|Ngân sách alpha đo 1/10/50/100 concurrent users và 5/20 battle đồng thời; đây là mục tiêu test, không cam kết capacity.|
|D23.44|Ủy quyền|Mục tiêu p95 mutation ≤400ms server-side, bootstrap ≤2s trên mạng test, error rate <1%, job due lag ≤60s; đo trước tuyên bố.|
|D23.45|Tùy chỉnh ROSTER_V1|Unity quality low/medium/high, low 30 FPS, cap active 40 cuối game; owned cap riêng tới 1.000, preserved không entity 3D. Bootstrap active+counts, page ≤50, đo máy thật/DB. Không giới hạn sở hữu theo thiết bị.|
|D23.46|Ủy quyền|Không tự bật Cloud Build trả phí, project Singapore hoặc deploy production; APK test manual chỉ khi có yêu cầu và gate.|
|D23.47|Ủy quyền|Mọi thay đổi DB cần migration review, RLS/security advisors, test staging/local; xác minh phiên bản docs Supabase trước implementation.|
|D23.48|Ủy quyền|Test security: owner isolation, replay, stale session, token leak, price tamper, claim race, RNG, region bypass, recovery/restore.|
|D23.49|Ủy quyền|Release gate: no blocker P0/P1, no double asset, load budget thực đo dưới quota đã kiểm tra, monitoring/rollback sẵn; nếu không thì thu hẹp rollout.|
|D23.50|Ủy quyền|Tài liệu D23 là thiết kế logic, chưa đối chiếu schema/Unity hiện hành, chưa thay Supabase, chưa đo tải hoặc chứng nhận pháp lý.|


ROSTER_V1: [đặc tả](../01-Gameplay/D05-Dragon-Roster-Preservation.md), server UID lock khi reserve owned slot/hatch/claim/move/swap/release; kiểm battle reservation, không tick/stream toàn bộ preserved. Không triển khai schema trước migration review.
