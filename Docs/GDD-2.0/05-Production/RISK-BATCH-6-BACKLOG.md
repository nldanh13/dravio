# Đối chiếu rủi ro đợt 6 và backlog

**Trạng thái:** backlog, không phải luật P1. Ngày 21/12/2026. Danh sách gốc viết cho stack Go/Protobuf, iOS và mô hình 4X Pure IAP. Wings to Light dùng Unity C# (chỉ Android), IslandServer C#, Realm Node/Colyseus với PostgreSQL và Redis, phạm vi P1 chơi một mình, F2P, không bán sức mạnh ([CURRENT](../../CURRENT.md) §2). Luật đã chốt áp dụng cho mọi mục: kho không bao giờ đầy; không bán sức mạnh; item, trứng, rồng, gear không bao giờ bị cướp; rồng không bao giờ chết.

Ký hiệu: **Đã có** (repo đã xử lý), **Đã làm** (sửa trong đợt này), **Backlog** (ghi lại, chưa viết mã), **Đề xuất** (luật thiết kế mới, chờ Duy Anh duyệt, chưa chốt), **Đã chốt** (Duy Anh đã duyệt), **Không áp dụng**.

## 1. Thứ tự lệnh, phát tin, tái hiện trận, kết nối

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Thứ tự lệnh theo từng người chơi | Đã có | Mỗi đảo là một tiến trình C# riêng; một luồng duy nhất xử lý tuần tự lệnh, quyết toán thời gian và mọi khung trả lời (`Backend/IslandServer/RoomWorker.cs`). Gateway từ chối lệnh thứ hai khi lệnh trước chưa xong (`Backend/Realm/worker.mjs`, `Backend/Realtime/server.mjs`), client chỉ giữ một lệnh chờ kèm `expected_revision` (`Core/Network/SessionBarrier.cs`). Lệnh xã hội: mỗi người chơi một lệnh đang chạy và tối đa một lệnh xếp hàng (`social.mjs` `run`/`finish`), một kết nối hợp lệ mỗi tài khoản. Không có Webshop hay REST ghi song song. |
| Đóng gói lặp lại khi phát tin | Một phần Đã làm, còn lại Backlog | Gói `state` của mỗi người là riêng (danh sách chặn chat, vùng nhìn, lời mời), nên không dùng chung được byte. Đã làm: danh sách người chơi trực tuyến dựng một lần cho mỗi thay đổi thay vì một lần cho mỗi người nhận (`social.mjs` `sharedRoster`, O(n) thay vì O(n²)). Backlog: khi tách tin chat liên minh thành sự kiện riêng, `JSON.stringify` một lần rồi gửi cùng chuỗi cho mọi socket; gộp vòng làm mới 5 giây đang đọc snapshot liên minh từ DB cho từng người. |
| Tái hiện trận lỗi | Đã làm | Trận PvE và trận giao hữu lưu input bất biến 72 giờ trong `dravio_battle_inputs` (`Backend/Realm/battle-inputs.mjs`, `Backend/IslandServer/BattleCapture.cs`): đảo đúng như engine thấy, lệnh gốc, giờ trận, bản build và băm kết quả. `node replay-battle.mjs <id>` in MATCH/MISMATCH; `--export` để chạy `--replay-battle` trong debugger. Kiểm thử: trận PvE thật qua realm và trận giao hữu đều tái hiện khớp; đổi chỉ số một rồng thì báo khác. Xem [OPERATIONS](../../../Backend/Realm/OPERATIONS.md). |
| Treo kết nối do IPv6/DNS | Một phần Đã làm, còn lại Backlog | Đã làm: `Core/Net/EndpointList.cs`, client nhận tối đa 4 origin, mỗi origin 5 giây, chỉ chuyển khi chưa có phản hồi HTTP, nhớ origin chạy được. Kiểm thử: origin chính chết, đảo vẫn vào qua origin dự phòng. Quy ước DNS: tên dự phòng chỉ có bản ghi A, TTL 60 giây. Backlog: đua IPv4/IPv6 ở mức socket cần `SocketsHttpHandler.ConnectCallback`, Mono của Unity chưa hỗ trợ; làm khi transport Android được duyệt. |

## 2. Phục hồi sau thua, đấu trường, bang hội (P3, đang tắt)

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Phục hồi sau khi bị đánh nát | Không áp dụng | Rồng không bao giờ chết và không có quân tiêu hao hay bệnh viện. Rồng phòng thủ gục trong snapshot không mất HP thật (D14.33); item, trứng, rồng, gear không bị cướp (D14.22); chỉ phần tài nguyên vượt ngưỡng bảo vệ có thể mất. Không cần kho dự bị. |
| Câu giờ khóa hạng ở đấu trường | Không áp dụng lúc này, Đề xuất cho P3 | Hiện chỉ có đấu giao hữu, không xếp hạng (`battle.mjs`); khóa `busy` chỉ giữ trong một lần mô phỏng (mili giây). Đề xuất khi có đấu trường xếp hạng: điểm kiểu Elo, đánh vào **snapshot đội phòng thủ** nên nhiều người đánh cùng lúc, không khóa mục tiêu, trận giải quyết ngay trên máy chủ với trần thời gian cứng. |
| Sự kiện boss hẹn giờ cho bang | Đề xuất | Boss liên minh hiện là bất đồng bộ theo tuần, mở 00:00 UTC thứ Hai ([D16-Alliance-Boss-Contract](../01-Gameplay/D16-Alliance-Boss-Contract.md)). Đề xuất: biến thể đồng bộ chu kỳ 48 giờ, R4/R5 chọn khung giờ theo múi giờ bang, tập kết 30 phút, không có PvP, không mất gì. |
| Đấu giá chiến lợi phẩm bằng Đá Quý | Không áp dụng | D17.26 cấm đấu giá. Đấu giá bằng tiền tệ trả phí cho vật phẩm hiếm mâu thuẫn với "không bán sức mạnh". Nếu sau này có đấu giá bằng tài nguyên trong game, dùng đóng mềm: trả giá trong 30 giây cuối cộng 30 giây, tối đa 10 phút. |

## 3. Unity: vật liệu, khởi động lạnh, PC, build

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Rò rỉ từ `renderer.material` | Đã có, Đã làm kiểm tra CI | Mã chỉ dùng `sharedMaterial`, `MaterialPropertyBlock` (`WorldKit.cs`) và vật liệu tự tạo có `Destroy` khi hủy. Đã làm: `Client/tools/check-runtime-hygiene.mjs` chặn mọi `.material`/`.materials` trong mã (bỏ qua chuỗi và chú thích), chạy trong workflow GameData. |
| Khởi động lạnh và `Resources/` | Một phần Đã làm, còn lại Backlog | Không có Scene lớn (UI và đảo dựng bằng mã). `Resources/` chỉ có 5 shader đảo, 3 font và skin UI, khoảng 8,5 MB. Đã làm: danh sách đóng và ngân sách 9 MiB/110 tệp (`Client/tools/resources-budget.json`), thêm mục mới thì CI hỏng. Backlog: chuyển skin `dravio_v2` sang Addressables (đã có gói `Client/Optional/com.dravio.dragon-addressables`), đo thời gian tới khung tải đầu tiên trên máy Android rẻ. |
| Chuột, bàn phím, màn hình siêu rộng | Một phần có, còn lại Backlog | Đã có: con lăn chuột thu phóng đảo và bản đồ (`IslandCamera.cs`, `WorldMapScreen.Flights.cs`), Esc là nút Back (`UiRoot.cs`), thẻ đáy có bề rộng tối đa (`BottomCard.MaxWidth`). Chỉ phát hành Android; Google Play Games trên PC là P3. Backlog: chuyển sang New Input System (cần Editor), phím Space/số, khóa bề rộng khung UI trên 21:9, tách kéo bản đồ khỏi chạm chọn đảo khi dùng chuột. |
| Khóa toolchain và thử máy thật | Một phần Đã làm, còn lại Backlog | Đã làm: `toolchain.json` là nguồn duy nhất; `global.json` khóa .NET SDK 8.0 (không tự nhảy lên 9/10); `Client/tools/check-toolchain.mjs` kiểm Unity `6000.6.10f1 (40e81493c67d)` khớp ProjectVersion và workflow, Node 22, .NET 8.0.x, Action dùng tag/SHA chứ không dùng nhánh, mọi dự án npm có lockfile và CI dùng `npm ci`, gói Unity khóa phiên bản chính xác, không có template Gradle tùy chỉnh (Gradle/NDK/JDK đi theo bản vá Unity). Backlog: ghim Action theo SHA, chạy kịch bản khói trên 5 máy Android rẻ qua Firebase Test Lab trước mỗi bản phát hành (cần dự án Google Cloud và khóa dịch vụ). |

## 4. Gói nạp, đền bù, hồ sơ nhà phát hành (P3/IAP, chưa viết mã)

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Thẻ tháng tiêu hao thay vì gia hạn tự động | Đã chốt (G3.09) | Duy Anh chốt 21/12/2026, ghi ở [P3-IAP-GUARDRAILS](P3-IAP-GUARDRAILS-V1.md). Chưa có IAP (GCD1.10). Khi mở IAP: thẻ tháng là gói tiêu hao 30 ngày, cộng dồn tối đa 180 ngày, cùng định nghĩa cho Google Play và Webshop; không dùng subscription. Thẻ chỉ cho tiện ích và mỹ phẩm theo [P3-IAP-GUARDRAILS](P3-IAP-GUARDRAILS-V1.md). |
| Không xóa, không dùng lại SKU | Đã chốt (G3.10) | Duy Anh chốt 21/12/2026: sổ SKU chỉ thêm; SKU ngừng bán gắn `archived` ở cửa hàng, định nghĩa cấp phát trên máy chủ giữ vĩnh viễn để xử lý giao dịch treo, hoàn tiền và đối soát. Kiểm bằng CI khi có catalog SKU. |
| Đền bù bảo trì theo tuổi vương quốc | Đã chốt (G3.11) | Duy Anh chốt 21/12/2026: đền bù tính theo tuổi vương quốc hoặc cấp lõi đảo, ưu tiên tăng tốc, khiên, thể lực cho vương quốc mới thay vì Đá Quý lớn; gửi qua cơ chế đền bù idempotent đã ghi ở OPERATIONS. |
| Hồ sơ kỹ thuật cho nhà phát hành | Một phần có, còn lại Backlog | Đã có: workflow audit phụ thuộc, font OFL kèm giấy phép, skin có SHA-256 và người duyệt (`check-skins.mjs`), build Android trên CI, analytics phễu IAP đã định nghĩa. Backlog: danh mục giấy phép phụ thuộc (SBOM), sổ chuỗi quyền tài sản art/âm thanh, xuất cohort retention và LTV ròng từ analytics. |
