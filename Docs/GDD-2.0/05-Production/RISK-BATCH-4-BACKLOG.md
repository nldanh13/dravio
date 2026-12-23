# Đối chiếu rủi ro đợt 4 và backlog

**Trạng thái:** backlog, không phải luật P1. Ngày 21/12/2026. Danh sách gốc viết cho stack Go/NATS và mô hình 4X Pure IAP. Wings to Light dùng Unity C#, IslandServer C#, Realm Node/Colyseus với PostgreSQL và Redis, phạm vi P1 chơi một mình, F2P, không bán sức mạnh ([CURRENT](../../CURRENT.md) §2). Mỗi mục dưới đây ghi trạng thái thật trong repo và việc còn lại.

Ký hiệu: **Đã có** (repo đã xử lý), **Đã làm** (sửa trong đợt này), **Backlog** (ghi lại, chưa viết mã), **Đã chốt** (luật thiết kế mới Duy Anh đã duyệt, ghi vào đặc tả).

## 1. Cụm máy chủ, giao dịch chéo, trôi dữ liệu

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Hai nút cùng giữ một vương quốc | Đã có | `Backend/Realm/accounts.mjs` `leaseRealm`: khóa advisory PostgreSQL trên một kết nối riêng, đổi `fence` UUID trước khi mở phòng. Mọi ghi kiểm `fence` (ví dụ `alliance.mjs` `ensureOwner`). Máy dự phòng `--standby` chờ khóa, không tự thu hồi. Mất kết nối khóa thì tiến trình thoát ngay. Không dùng tự nhân bản kiểu Kubernetes; mỗi realm một host. |
| Trừ ví người chơi nhưng chưa cộng quỹ bang | Backlog | P1 không có luồng nào chuyển tài sản từ người chơi sang bang: `contest.mjs` cộng điểm theo lực chiến, `governance.mjs` không tạo đóng góp kinh tế mới, CURRENT cấm chuyển tài nguyên giữa UID. Khi mở quỹ bang ở P3: ví người chơi và quỹ bang cùng nằm trong PostgreSQL của realm, nên ghi cả hai vế trong **một transaction** có `request_id` idempotent. Chỉ dùng outbox khi một vế nằm ngoài DB đó (ví dụ webhook cửa hàng). |
| Pool kết nối kẹt sau failover PostgreSQL | Đã làm | `Backend/Realm/db.mjs`: kết nối sống tối đa 300 giây, đóng kết nối rảnh sau 30 giây, TCP keepalive, và hủy ngay kết nối vừa trả lỗi `25006` (read-only) hoặc `57P01–57P03` (máy chủ đang tắt) thay vì trả về pool. `host.mjs` dùng chính sách này. Kiểm thử: `test/db.test.mjs` chạy trên pg-pool thật với client giả. Chưa diễn tập failover thật (cần replica, xem `OPERATIONS.md`). |
| Trôi lệch âm thầm giữa client và server | Đã có | Client không tự mô phỏng tài nguyên có thẩm quyền. Mỗi lệnh gửi `epoch` và `expected_revision` (`Client/.../Core/Network/SessionBarrier.cs`), máy chủ đẩy **toàn bộ** trạng thái đảo kèm revision (`ColyseusIsland.TryReceivePush`), lệch revision thì đồng bộ lại trước khi gửi tiếp. Không cần checksum cuộn. Xem lại nếu sau này chuyển sang gói delta. |

## 2. Đồn trú, cướp bóc, quỹ bang, bản đồ 4X (P2–P3, đang tắt)

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Chỉ số đội trưởng đồn trú | Đã chốt (D16.51) | Duy Anh chốt 21/12/2026: cả đội đồn trú dùng chỉ số của người chơi mạnh nhất đang đồn trú làm đội trưởng, không lấy chỉ số chủ đảo; số đội tiếp viện tối đa theo cấp công trình liên minh trên đảo. Chưa viết mã vì D14/D16 đang tắt. |
| Tài nguyên cướp được và tài nguyên khóa | Đã chốt (D14.21–22) | Kho không bao giờ đầy, sức chứa là ngưỡng bảo vệ, chỉ phần vượt ngưỡng của vàng/thức ăn/gỗ/đá/tinh thể có thể bị cướp. Duy Anh chốt 21/12/2026: item (gồm nguyên liệu nâng sao, đá và nguyên liệu tiến hóa), trứng, rồng, gear luôn được bảo vệ 100%. Hiện chưa có loot PvP. |
| Hạn mức quỹ bang, nhật ký thu chi, phí duy trì lãnh thổ | Phần lớn không áp dụng | D16 không có ví liên minh: đóng góp dự án là chỗ tiêu, không tặng tài sản tự do (D16 luồng chính, D16.44). Đã có nhật ký quản trị bang 30 ngày cho R4/R5 (`governance.mjs`). Nếu sau này thêm quỹ bang: hạn mức chi mỗi ngày cho R4 và audit thu chi append-only. Phí duy trì lãnh thổ là chỗ tiêu mới, cần duyệt GCD riêng. |
| Ba tầng hiển thị bản đồ theo mức zoom | Một phần có, còn lại Backlog | Đảo đã có hai tầng: xa hơn 190 ô hiện biểu tượng phẳng, gần hơn 170 ô hiện mô hình (NHAT-KY 21/12). Bản đồ thế giới (D15) chưa có; khi làm thì chia Gần / Trung / Chiến lược như đề xuất và đo bằng Profiler trên máy yếu. |

## 3. Kỷ luật dự án Unity

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Xung đột Git trên Scene | Đã có | Repo không có file `.unity` hay prefab. UI và đảo được dựng bằng mã (`UiRoot`, `ViewBase`, `IslandWorld`). Quy ước giữ nguyên: nếu sau này thêm prefab, scene chính chỉ chứa bộ khởi tạo, mỗi cửa sổ là prefab riêng. |
| Phân tầng thiết bị và GPU lỗi | Một phần Đã làm, còn lại Backlog | Đã có: chế độ "Tự động" hạ Low khi RAM dưới 4 GB. Đã làm: `Core/DeviceTier.cs` hạ Low thêm cho GPU thế hệ cũ (Mali-4xx/T-series, Adreno 3xx/4xx, PowerVR GE8xxx); người chơi chọn mức thủ công vẫn được ưu tiên. Backlog: bộ lọc thiết bị Vulkan của Unity 6 (Player Settings, cần Editor) để máy lỗi Vulkan chạy OpenGL ES 3, và danh sách tải từ máy chủ khi có kênh cấu hình production. |
| Phân mảnh bộ nhớ, rò handle Addressables | Một phần có, còn lại Backlog | Chưa dùng Addressables khi chạy. Bộ đệm socket được dùng lại theo kết nối (`ColyseusIsland.Listen`, `RealmPanel.Socket`). Còn một `MemoryStream` cấp mới mỗi gói: để sau khi luồng sửa socket chạy nền gộp xong, tránh sửa trùng. Khi đưa Addressables vào: mỗi cửa sổ giữ handle của mình và `Release` hết khi đóng. |
| Hàng đợi hộp thoại ưu tiên và điều hướng | Đã làm (ưu tiên), Backlog (điều hướng sâu) | `Core/Navigation/Queues.cs`: `DialogQueue` nay chọn hộp chờ có ưu tiên cao nhất (lỗi đồng bộ > xác nhận của người chơi > phần thưởng > chào mừng trở lại), không chen ngang hộp đang hiện. Đã có `DeepLink` và `island?focus=building:...` để trượt camera tới công trình. Backlog: nút "Tìm thêm" tự đóng hộp trung gian rồi khoanh sáng nút hành động. |

## 4. IAP, soft launch, bản dịch, nhịp LiveOps

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Hoàn tiền để cày Rương Quà Liên minh | Backlog | Chưa có IAP (GCD1.10) và CURRENT cấm kim cương trả tiền. Rương quà bang phát Đá Quý từ gói tiền thật mâu thuẫn với "không bán sức mạnh", nên chỉ xét nếu sau này có luật mới. Nếu có: ngoài App Store Server Notifications v2 và Google RTDN đã ghi ở `OPERATIONS.md`, thêm Google Play Voided Purchases API; rương quà từ tài khoản dưới 72 giờ hoặc chưa có lịch sử nạp sạch thì giữ chờ xác nhận; thu hồi theo ledger nợ, không sửa snapshot. |
| Soft launch hai sóng | Backlog | Ghi vào kế hoạch khi có gate IAP: sóng 1 ở thị trường chi phí thấp đo lỗi, 30 phút đầu, D1/D7, tải máy chủ; sóng 2 ở thị trường Tier 1 nhỏ đo giá, tỷ lệ nạp ngày 7, ROAS. Soft launch hiện vẫn F2P ([LAUNCH_PLAN](../04-Business-LiveOps/LAUNCH_PLAN.md) §7), nên sóng 2 chỉ có ý nghĩa sau gate doanh thu. |
| Vá nóng bản dịch không cần build | Backlog | Chuỗi văn bản hiện nằm trong gói client. Khi có kênh cấu hình production: tệp delta JSON có chữ ký, chỉ ghi đè khóa đã tồn tại, giới hạn kích thước, giữ bản gốc khi tệp hỏng. |
| Ma trận nhịp sự kiện 4 tuần | Backlog | P4 đang tắt. Khi thiết kế lịch sự kiện: không đặt hai sự kiện đốt tài nguyên mạnh trong cùng tuần; mẫu chu kỳ Phát triển → Giao tranh nhỏ → Đại chiến → Hợp tác và hồi phục. |
