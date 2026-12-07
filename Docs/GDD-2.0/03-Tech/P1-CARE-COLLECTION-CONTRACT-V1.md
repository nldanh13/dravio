# P1 CARE_COLLECTION_CONTRACT_V1 — bản đề xuất API typed

Ngày 2026-12-07. Phạm vi **thiết kế/offline**, chưa duyệt runtime, không thay manifest, giá, flags, catalog pins, dữ liệu Unity, DB hoặc triển khai. Nguồn: [CURRENT](../../CURRENT.md), [D06 chi tiết](../01-Gameplay/D06-Biology-Detail.md), [D11 chi tiết](../01-Gameplay/D11-Economy-Detail.md), [READINESS V3](../00-Product/DRAVIO-READINESS-V3.md), GameData/GCD-1.0/{screen_actions,mutation_contract,biology_rules,resources,error_catalog}.json. Bốn trong 34 endpoint P1; chưa thay thế contract đã pin.

## 1. Kiểu dữ liệu đề xuất (không suy ra UUID từ tên trường)

| Kiểu | Biểu diễn ứng viên | Kiểm tra |
|---|---|---|
| InstanceId | string opaque, nonempty | tồn tại, thuộc UID; độ dài/format theo schema sau khi xác nhận |
| Quantity | JSON integer > 0, <= 9007199254740991 | còn phải <= số khả dụng, giới hạn endpoint cần duyệt; không nhận float, string, NaN |
| SatietyTarget | JSON integer 0..100 | trường target_hunger biểu thị độ no, không phải mức đói; chỉ tăng no |
| Revision | JSON integer 0..9007199254740991 | server monotone; kiểm tra stale trong transaction |
| ResourceAmount | JSON integer 0..9007199254740991 | đơn vị tài nguyên; fixed-point phần lẻ sản xuất thuộc server, không tự làm tròn mỗi lần thu |
| Timestamp | UTC RFC3339 string | giờ máy chủ |

Giới hạn safe integer là ứng viên wire interoperability, không phải trần ví. Reject unknown fields, duplicate JSON keys và giá trị ngoài miền; tuyệt đối không nhận owner_id, rate, cost, clock, XP, reward từ client. Nếu storage hoặc transport cần số lớn hơn, review encoding trước sinh DTO. Không coi draft này là schema triển khai.

## 2. Request/response

Mọi endpoint là mutation, P1, online-only. Envelope theo mutation_contract: request_id UUID; session_epoch server-issued integer; config_version server-issued version; expected_revision bắt buộc riêng cho hai bulk action (một vị trí envelope, không lặp trong payload); payload typed. Quy tắc revision còn lại theo contract chung. Không tự quyết định hash có bao gồm revision hay không: cần thống nhất với D23 trước code.

| Endpoint / action ID | Payload bắt buộc | Kết quả committed đề xuất |
|---|---|---|
| dragon.feed / UI_dragon_profile_feed | dragon_id:InstanceId, food_qty:Quantity | dragon_id, consumed_food:ResourceAmount, hunger_before/after:SatietyTarget, xp_granted:ResourceAmount |
| dragon.feed_all / UI_island_feed_all | target_hunger:SatietyTarget, maximum_food:Quantity; expected_revision ở envelope | consumed_food:ResourceAmount, entries:[{dragon_id, consumed_food, hunger_before, hunger_after, xp_granted}], skipped:[{dragon_id, reason}] |
| building.collect / UI_building_collect | building_id:InstanceId | entries:[{building_id, resource_id, collected:ResourceAmount}], wallet_delta:[{resource_id, amount:ResourceAmount}] |
| building.collect_all / UI_island_harvest_all | payload {} ; expected_revision ở envelope | cùng kiểu kết quả collect, nhiều công trình |

Result là delta từ server; receipt chứa request_id, status committed/rejected, server_time, revision và ledger_ids theo mutation_contract. Rejected không có thành quả; error_code từ error_catalog, params theo parameter_keys (hiện rỗng với lỗi liên quan). OFFLINE là lỗi kết nối client, không giả receipt. Pending của UI chỉ là trạng thái transport; bốn endpoint không có trạng thái pending battle. Các kiểu result, skip reasons, lỗi schema và stale dưới đây là ứng viên, cần khóa định dạng trước DTO generation.

## 3. Quy tắc nghiệp vụ

- Feed: rồng active thuộc UID, không tiến hóa/bảo tồn/đang được reservation cấm thay đổi. Food khả dụng trừ lượng đã giữ chỗ; mỗi food cho 1 EXP theo D06, kể cả bồi dưỡng thủ công khi đã no. No không vượt 100. Chi phí 1/2/3 theo tuổi, modifier loài nếu catalog cho phép. Không tự đổi XP cap/overflow, quy tắc làm tròn hay policy thức ăn.
- Feed all: chỉ active roster đủ điều kiện; không bồi dưỡng vượt target, không vượt maximum_food, không xâm phạm reserve hoặc food đã giữ chỗ. Ứng viên dùng thứ tự conservation → hungry → working → baby → other trên **tập active**, tie-break ổn định theo InstanceId, không bao gồm rồng preserved. Quy tắc auto-feed là nguồn tham khảo, không tự động áp mọi hành vi auto-feed vào bulk thủ công. Cần chốt XP của bulk và phân phối thiếu food.
- Collect: server settle tại một mốc thời gian, theo rate/cap/biology/job/config hợp lệ ở từng đoạn. Thu từ đệm của công trình thuộc UID, giảm đệm bằng đúng lượng credit wallet, giữ phần lẻ; không mint từ client. Collect all dùng cùng thuật toán và cùng mốc thời gian cho toàn bộ công trình eligible. Không có rate mới hoặc thêm thưởng. Chưa chốt semantics zero/no-op, producer invalid, partial failure.
- Khóa transaction ứng viên: receipt unique (uid,request_id) được kiểm tra dưới lock; serialize account, sau đó lock wallet/reservations và đối tượng theo thứ tự ổn định (cần đối chiếu global lock order D23). Đọc revision và config, settle, kiểm tra eligibility/cap/reserve, ghi state/ledger/receipt trong cùng transaction. Không thực hiện side effect khi rejected. Retry cùng request_id/hash trả receipt cũ kể cả state đã tiến; changed payload REQUEST_CONFLICT; session invalid từ chối. Không lấy revision mới để tự retry một mutation khác nội dung.
- Error hiện có: dragon.feed NOT_OWNED, DRAGON_BUSY, INVALID_QUANTITY, INSUFFICIENT_FOOD, DRAGON_PRESERVED; feed_all INVALID_QUANTITY, INSUFFICIENT_FOOD; collect NOT_PRODUCER; cả bốn SESSION_REPLACED/OFFLINE/REQUEST_CONFLICT. Mismatch revision/config, feature gate, malformed body và producer ownership chưa đầy đủ trong screen_actions; không tự thêm error code chính thức.

## 4. Acceptance fixtures (specified_not_run)

| ID | Given / When | Then |
|---|---|---|
| CARE01 | Rồng non active no 40, food khả dụng 10, feed 10; fixture không modifier/cap | no 50, food -10, XP +10, receipt + ledger đồng bộ |
| CARE02 | Rồng non active no 100, feed 5 thủ công; fixture không XP cap | no 100, food -5, XP +5 |
| CARE03 | Rồng preserved hoặc đang tiến hóa | từ chối, không food/XP/age change |
| CARE04 | Food total 100, reserved 95, yêu cầu feed 6 | INSUFFICIENT_FOOD; không xâm phạm reservation |
| CARE05 | feed_all target 75, max 10; nhiều active, một preserved | tổng trừ <=10, preserved không đổi, không vượt target, tôn trọng reserve |
| CARE06 | Hai feed cạnh tranh cùng một wallet không đủ cho cả hai | không âm, không chi hai lần, ledger đối soát |
| COL01 | Đệm gold có 120 nguyên đơn vị, không elapsed mới | wallet +120, đệm -120, credit đúng một lần |
| COL02 | Thu hai công trình gold 120, wood 30 tại cùng server_time | +120 gold/+30 wood, mỗi đệm giảm đúng lượng |
| COL03 | Rate đổi giữa hai mốc, đệm có phần lẻ, thu liên tục | đúng tích phân đoạn, không mint/mất phần lẻ do số lần thu |
| COL04 | 100 concurrent retries cùng UID/id/hash | một mutation, một receipt, cùng kết quả, không double credit |
| CORE01 | UID B gửi instance ID của UID A | không lộ dữ liệu A, không đổi tài sản A |
| CORE02 | request_id cũ, khác gameplay payload | REQUEST_CONFLICT, không thêm ledger |
| CORE03 | stale bulk revision / config / session | fail closed, không mutation; error mapping cần duyệt |
| CORE04 | fault sau wallet write trước receipt; retry | transaction rollback hoặc commit nguyên khối; đúng một tác động |
| CORE05 | quantity 0/-1/1.5/string, unknown owner_id, target >100 | từ chối typed validation, không mutation |

Các fixture định lượng là dữ liệu test giả lập, không phải số đo live. Chỉ khi đã khóa semantics và chạy DB/API/client integration mới đánh dấu pass.

## 5. Blockers trước implement / sinh DTO

1. Chốt encoding InstanceId, config_version, session_epoch, quantity caps, fractional hunger/resource representation và overflow.
2. Chốt canonical hash (bao gồm expected_revision hay không), envelope placement và error mapping cho stale/schema/feature/ownership.
3. Chốt XP bulk vs auto/manual, rounding food per point, modifier loài, XP cap, skip reasons, reserve formula/priority/tie-break cho bulk.
4. Chốt zero collection/no-op revision, all-or-nothing hay bỏ qua producer ineligible, fraction carry và response size cap.
5. Review D23 global lock ordering, idempotency retention/tombstone, positive/negative fixtures, generated DTO cross-language và actual integration. Các blocker Alpha V3 giữ nguyên.

Không có thay đổi screen_actions, mutation_contract, CURRENT, manifest hoặc production authorization trong PR này. Các đề xuất không được import tự động. 30 endpoint P1 còn lại tiếp tục unverified.
