# Đề xuất PR hợp đồng Chặng 2

**Trạng thái đề nghị duyệt.** Ba quyết định dưới đây áp dụng cho P1. Bản triển khai hiện tại tiếp tục dùng giao thức slice đã pin. Việc đổi schema, DTO và pin thuộc PR hợp đồng riêng sau khi chủ sở hữu GameData, backend và client duyệt.

## 1. Dùng chung định danh mutation cho battle.resolve

D23 §2 và `mutation_contract` liệt kê endpoint, gameplay payload và config gửi ban đầu. Wire cho phép bỏ `expected_revision`. Với các mutation đồng bộ mà VS1 hỗ trợ, bộ giải mã đưa trường này vào hash khi có mặt. Allowlist này hiện chưa nhận battle.resolve. Fixture SQL VS2 nhận sẵn `p_hash` từ test. [D23](../../Docs/GDD-2.0/03-Tech/D23-Battle-Transaction-Contract.md) · [Catalog](../../GameData/GCD-1.0/mutation_contract.json) · [Wire](../../GameData/contracts/vertical-slice-v1/schema.json) · [Canonicalizer](../vs1/lib/mutation-wire.mjs) · [Fixture](schema/battle-fixture.sql)

Đề nghị gọi giá trị thường được mô tả là `battle_hash` bằng tên đã lưu trong registry, `payload_hash`. Server xác thực raw request theo schema rồi tính SHA-256 trên UTF-8 canonical của `{endpoint, config_version, payload, expected_revision?}` theo cùng quy tắc VS1. Giữ thứ tự các mảng. Bỏ trường revision và gửi số 0 tạo hai danh tính khác nhau. Giá trị null không hợp lệ. Khóa tra cứu vẫn là `(uid, request_id)`. JWT, epoch và số lần retry nằm ngoài hash. `snapshot_hash` kiểm tính toàn vẹn snapshot combat do server tạo và có vòng đời riêng.

Trong prepare, xác thực phiên hiện tại rồi tra và kiểm lại registry dưới lock. Cùng key và hash trả pending hoặc receipt đã lưu trước khi kiểm revision hiện tại. Khi chỉ còn tombstone, giữ quy tắc tra cứu tombstone hiện hành và chặn tạo job mới. Cùng key khác hash trả `REQUEST_CONFLICT`. Với admission mới, chỉ so revision khi request có trường này. Nếu lệch, đề nghị dùng `VERSION_MISMATCH` trong enum hiện có và không tạo job hoặc reservation. Finalize kiểm fence, snapshot, version và reservation của trận. Thay đổi revision do thu hoạch độc lập giữa A và B vẫn cho phép finalize.

**Test nghiệm thu.** Golden vectors Node/C# cho key order, thứ tự skill, revision vắng mặt, 0 và null. Hai epoch hợp lệ qua takeover cho cùng hash. Retry cùng ID sau khi revision tăng lấy đúng job hoặc receipt. Đổi riêng revision gây conflict. Admission stale không giữ slot. Finalize sau một harvest vẫn cấp thưởng đúng một lần. Giữ nguyên hash các receipt cũ và bộ vector VS1.

## 2. Tóm tắt trận đang chạy trong snapshot và delta

D23 §4 yêu cầu resume sau reconnect. Schema slice hiện mô tả response pending cho `battle.resolve`, còn snapshot và change của `session.delta` chưa có trường để khôi phục trận. [D23 §4](../../Docs/GDD-2.0/03-Tech/D23-Battle-Transaction-Contract.md) · [Schema hiện hành](../../GameData/contracts/vertical-slice-v1/schema.json)

Đề nghị thêm `active_battle` vào **phiên bản wire kế tiếp**. Trong mọi full snapshot hợp lệ của UID, trường bắt buộc chứa null khi không có trận, hoặc bản sao bốn trường của response pending hiện có: `request_id`, `status="pending"`, `battle_id`, `retry_after_ms`, cùng type và giới hạn của schema đó. Delta dùng phép gán tuyệt đối: thiếu trường thì giữ nguyên, object thì thay toàn bộ, null thì xóa. Ghi change và revision cùng transaction tạo job hoặc chuyển terminal. Các thay đổi lease/fence nội bộ không thay đổi giá trị công khai. Bản đọc và cursor phải cùng checkpoint. Server chỉ trả cho đúng UID và phiên được phép đọc. Seed, snapshot, fence, outcome chưa commit và dữ liệu thưởng không có trong projection.

Client đợi checkpoint ready, khóa thao tác tạo trận mới khi còn active. Nếu pending mã hóa khớp UID/request thì retry nguyên envelope sau xác thực phiên. Nếu mất envelope, chỉ đọc bootstrap/delta theo nhịp gợi ý cho tới khi server kết thúc hoặc hủy trận. Không tái tạo payload từ summary. Với pending cục bộ, delta null chưa đủ để xóa lệnh; vẫn cần receipt terminal và read nhất quán. Khi takeover_required hoặc phiên cũ bị từ chối, response không được lộ summary.

**Test nghiệm thu.** Prepare rồi mất response, bootstrap trên thiết bị mới, takeover, delta không đổi, commit/abort xóa summary, delta gap buộc full read, UID khác và callback epoch cũ đều bị chặn. Codec hiện tại từ chối trường lạ, nên chỉ phát trường này sau khi hai phía thống nhất phiên bản. Client cũ tiếp tục nhận đúng schema đã pin.

## 3. Giữ payload rỗng cho region.profile_confirm ở TUT001

H06 §3 gắn `region_profile`, `birth_year`, `tos_version`, `privacy_version` với `account.create`. TUT001 dùng `region.profile_confirm` trên tài khoản đã đăng nhập. Wire yêu cầu `payload: {}` và SQL kiểm đúng object rỗng cùng điều kiện enrollment của fixture. [H06 §3](../../Docs/GDD-2.0/06-UX-UI/handoff/H06-Bind-System-Account.md) · [TUT001](../../GameData/GCD-1.0/tutorial_steps.json) · [Wire](../../GameData/contracts/vertical-slice-v1/schema.json) · [SQL](../vs1/schema/006_early_tutorial.sql)

Đề nghị giữ hai bước riêng. TUT001 chỉ xác nhận điều kiện vùng hiện hành mà server đã xác minh cho UID; envelope giữ request ID, epoch, config và expected revision. Bốn trường onboarding thuộc bước tạo tài khoản theo H06. Dữ liệu OTP và giám hộ tiếp tục thuộc luồng tương ứng. Khi nối tài khoản thật, chủ sở hữu account/legal phải duyệt nguồn xác minh, hiệu lực, thu hồi và lỗi admission trước khi mở route. Server phải kiểm tra điều kiện đã xác minh dưới cùng giao dịch với claim TUT001. Đến lúc đó chỉ fixture được cấp enrollment tổng hợp có hạn. Không suy ra consent hoặc độ tuổi từ việc hoàn tất tutorial.

**Test nghiệm thu.** Enrollment hợp lệ + payload rỗng cho đúng một claim TUT001, exact retry trả cùng receipt. Thử chèn từng trường onboarding, null hoặc bỏ payload bị loại ở codec trước SQL. Enrollment thiếu, hết hạn hoặc sai UID không tiến bước. Không ghi giá trị onboarding vào log hoặc receipt tutorial.

## Thứ tự PR sau khi duyệt

Đồng bộ D23, H06 và mục CURRENT liên quan với nguồn wire, catalog, manifest và test; sinh lại schema/DTO C# và TypeScript bằng generator hiện hành. Kiểm tra fixture cũ và mới, pin nguồn và chỉ cập nhật freeze lock trong PR đã duyệt. Chạy bộ kiểm tra GameData, freeze, wire, SQL race và C# reconnect trước khi nối UI.
