# Vận hành vương quốc Wings to Light trên máy phát triển

> **Client đã chuyển sang Godot 4 từ 23/12/2026** ([ADR 0014](../../Docs/adr/0014-client-godot-4-standard.md)). Client Godot hiện chỉ nối đảo cá nhân qua IslandServer và chưa có chế độ vương quốc, nên các bước mở game và menu **Wings to Light** bên dưới chỉ dùng được với bản Unity lưu trữ. Phần máy chủ vẫn đúng. Client Unity cũ nằm ở nhánh `archive/unity-client`.

Gặp sự cố: mở [sổ tay xử lý sự cố](RUNBOOKS.md) trước.

Vẫn dùng dự án Unity trong `Client`. Chế độ vương quốc lưu hồ sơ trong PostgreSQL và dùng Redis cho thông báo. Bản lưu đảo cá nhân trên máy được giữ riêng. Mọi cổng của cấu hình này chỉ lắng nghe trên máy hiện tại.

## Mở vương quốc trên Windows

Cài Docker Desktop chạy Linux containers với Compose v2 hỗ trợ `--wait`, Node.js từ 22.14, .NET SDK 8 và Unity 6000.6.10f1. Chạy trong PowerShell từ thư mục gốc của kho mã. Dùng cùng một tài khoản Windows cho các cửa sổ bên dưới.

```powershell
Set-Location Backend/Realm
npm ci --ignore-scripts
dotnet build ../IslandServer/WingsToLight.IslandServer.csproj -c Release
node local.mjs up
node local.mjs provision anh
node local.mjs host
```

Giữ cửa sổ này mở. Lệnh `provision` chỉ chạy một lần cho mỗi tài khoản mới. Nếu đã có tài khoản `anh`, bỏ qua dòng đó. Từ lần sau, chạy `up` rồi `host`. Chạy lại lệnh build khi cập nhật mã C# và cài lại gói khi đổi tệp khóa npm.

Ở PowerShell thứ hai, từ thư mục gốc, đóng Unity đang mở dự án rồi chạy các lệnh sau. Thay đường dẫn nếu bạn cài Unity ở nơi khác.

```powershell
Set-Location Backend/Realm
node local.mjs health
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe'
$project = (Resolve-Path ../../Client).Path
node local.mjs play anh $editor -projectPath $project
```

Khi `ready` là `true`, chọn **Wings to Light → Chơi Wings to Light**. Công cụ chuyển mã tài khoản vào tiến trình Unity qua biến môi trường. Mở trực tiếp từ Hub sẽ không nhận mã đó. Để thử hai người, tạo thêm tài khoản bằng `node local.mjs provision binh` và chạy `node local.mjs play binh "C:\Games\Wings to Light\WingsToLight.exe"` với tệp game đã xuất, trong một cửa sổ khác. Mỗi người dùng một tài khoản riêng.

### Nhập mã mời trực tiếp trong Unity (không đưa mã vào biến môi trường)

Sau khi người vận hành đã cấp tài khoản và host sẵn sàng, có thể mở cùng project/cùng bản game bằng:

```powershell
node local.mjs play-prompt $editor -projectPath $project
```

Chọn **Wings to Light → Chơi Wings to Light**. Màn khởi động hiện đúng các origin được cấu hình; nhập mã mời 64 ký tự hex từ người vận hành vào ô che ký tự. Game chỉ giữ mã trong RAM của phiên, không lưu PlayerPrefs, file cấu hình hay nhật ký; lệnh `play-prompt` cũng không đọc file tài khoản hoặc truyền bí mật vào tiến trình. Với bản Windows đã build, thay `$editor -projectPath $project` bằng đường dẫn exe game. Luồng `play anh` có sẵn vẫn dùng được.

Đổi máy: đóng phiên cũ, dùng đúng origin của cùng vương quốc và mã do người vận hành cấp. Khi phiên cũ còn hoạt động, server từ chối phiên thứ hai; không takeover, không tạo đảo mới. Khi mã sai, nhập lại trong game. Địa chỉ Realm phải do người vận hành cấu hình đáng tin; HTTPS/WSS khi qua mạng ngoài loopback (cả origin đảo và social); không gửi mã qua clipboard/chụp màn hình/chat/log hoặc lưu trên GitHub. Nếu mã mất, dùng quy trình xoay mã ngoại tuyến đã có ở dưới (không chỉ dựa vào UID). Không tự nhập đảo cá nhân vào vương quốc, không tự mở Google/Apple, không cấp thưởng liên kết hoặc đăng ký khách công khai.

Để sao chép một hồ sơ cá nhân đáng tin cậy sang **tài khoản mới**, đóng game và dùng `node local.mjs provision moi "C:\DuongDan\island.sav"` thay cho lệnh tạo tài khoản trống. Thao tác này chỉ sao chép một lần. Chỉ người vận hành được nhập dữ liệu đã kiểm tra nguồn gốc.

## Kiểm tra và dừng

- PostgreSQL dùng cổng 55432, Redis dùng 56379. Colyseus chạy ở `http://127.0.0.1:2567/`, WebSocket xã hội ở `ws://127.0.0.1:2568/`. Nếu cổng bận, kiểm tra các dịch vụ khác trước khi mở lại.
- `node local.mjs health` đọc `http://127.0.0.1:2568/healthz`. Theo dõi số phiên đảo `workers`, giới hạn `limit` và số kết nối xã hội `social`. Khi kiểm tra kho lưu, hãy thu hoạch, đợi xác nhận đã lưu, thoát rồi mở lại đúng tài khoản. Chỉ số sẵn sàng không xác nhận mỗi lần ghi.
- Đóng game, nhấn Ctrl+C ở cửa sổ máy chủ và chờ tiến trình thoát. Chạy `node local.mjs stop` để dừng hai dịch vụ dữ liệu. Cả hai dùng volume riêng. Không xóa volume hay dùng `down -v` khi còn cần dữ liệu.
- Thư mục `$HOME\.wings\realm-local` chứa mật khẩu dịch vụ và từng tệp `player-*.json` có mã đăng nhập thật. Giới hạn quyền truy cập vào tài khoản cá nhân. Không chia sẻ tệp, biến môi trường, kết quả kiểm tra cấu hình Docker hay bản sao dữ liệu. Quản trị viên Docker có thể đọc thông tin môi trường của container.

## Máy chủ dự phòng và kiểm thử

Sau khi máy chủ chính báo sẵn sàng, có thể dùng một PowerShell khác trong cùng thư mục để chạy `node local.mjs standby`. Tiến trình này chờ khóa vương quốc trong PostgreSQL rồi mới mở hai cổng. Nếu máy chủ chính dừng, tiến trình dự phòng có thể tiếp quản và phục hồi các lệnh đã ghi. Hãy dừng tiến trình dự phòng trước máy chủ chính khi chủ động bảo trì. Với cấu hình tùy chỉnh, chạy `node host.mjs --standby` với cùng mã vương quốc và cùng cơ sở dữ liệu. Cần giữ nguyên địa chỉ kết nối mà người chơi sử dụng.

Khi chạy kiểm thử tích hợp, dùng cơ sở dữ liệu và Redis riêng trên máy thử. Tài khoản thử cần quyền tạo schema. Chạy trong thư mục này sau khi cài gói và tạo bản Release của máy chủ. Đặt `WINGS_TEST_DATABASE_URL` và `WINGS_TEST_REDIS_URL` trỏ đến hai dịch vụ thử trên loopback. Không dùng kho lưu của người chơi.

```powershell
dotnet build ../IslandServer.Tests -c Release
$env:WINGS_ISLAND_SERVER = (Resolve-Path ../IslandServer/bin/Release/net8.0/WingsToLight.IslandServer.exe).Path
$env:WINGS_REALM_TEST_DLL = (Resolve-Path ../IslandServer.Tests/bin/Release/net8.0/WingsToLight.IslandServer.Tests.dll).Path
npm test
node load.mjs 16 30
```

Các kiểm thử thiếu biến môi trường sẽ bị bỏ qua. Bài tải tạo tài khoản tạm, kiểm tra độ trễ của từng nhóm yêu cầu, khởi động lại máy chủ rồi so khớp hồ sơ và biên nhận. Chỉ dùng trong môi trường kiểm thử riêng.

## Sao lưu và thử phục hồi

Chạy từ `Backend/Realm` khi PostgreSQL đang hoạt động. Trước khi chuyển máy, hãy dừng máy chủ game để hoàn tất ghi. Lệnh thứ hai khôi phục bản sao vào một PostgreSQL tạm cách ly mạng, đếm hồ sơ theo vương quốc, sau đó dừng và xóa container tạm. Chỉ thử với bản sao đã biết nguồn gốc.

```powershell
$dump = node local.mjs backup
if ($LASTEXITCODE -eq 0) { node local.mjs verify $dump }
```

Lưu bản dump cùng bản sao mã hóa của thư mục thông tin đăng nhập ngoài máy này. PostgreSQL chỉ lưu giá trị băm của mã đăng nhập. Redis không thay thế bản sao hồ sơ. Để chuyển sang máy khác, tạo cụm PostgreSQL mới trống, khôi phục dump bằng `pg_restore --exit-on-error --single-transaction` vào cơ sở dữ liệu mới, đối chiếu số hồ sơ và mở thử bằng mã đã lưu. Chỉ chuyển người chơi sang cụm mới sau khi đã kiểm tra đảo. Giữ cụm cũ để có thể quay lại.

## Giới hạn thử nghiệm

Cấu hình mặc định dùng một tiến trình cho vương quốc `home`, 32 phiên đảo và trần 5.000 tài khoản. Trần tài khoản không phải kết quả đo số người chơi đồng thời. Chế độ dự phòng chỉ bảo vệ tiến trình máy chủ game. PostgreSQL và Redis vẫn là từng dịch vụ đơn lẻ. Chưa mở cổng Internet hay cam kết thời gian hoạt động. Khi triển khai riêng, dùng `node host.mjs` cùng `DATABASE_URL`, `REDIS_URL`, `WINGS_ISLAND_SERVER` trỏ đến tệp thực thi bằng đường dẫn tuyệt đối và `WINGS_REALM_ID`. Cần HTTPS/WSS qua proxy, quản lý bí mật, sao lưu ngoài máy, kiểm thử tải và phương án phục hồi trước khi mở cho người chơi bên ngoài. Các lớp chống DDoS, ký gói tin, ghim chứng chỉ, xác thực thiết bị, duyệt hai lớp và bí mật từ file nằm trong [SECURITY.md](SECURITY.md).


WebSocket xã hội sử dụng `WINGS_REALM_SOCIAL_URL` cùng mã mời đang được kết nối đảo giữ trong phiên (không đọc lại biến môi trường sau khi đăng nhập). Chỉ cấp mã cho người được mời. Mặc định liên minh dùng tin nhắn có sẵn, tối đa 3 lần trong 10 giây. Chỉ đặt `WINGS_REALM_CHAT=private` trên máy chủ cho nhóm kín đã thống nhất cách quản lý chat. Chế độ này cho phép văn bản tối đa 200 ký tự với bộ lọc cơ bản. Có báo cáo và mute chat trong nhóm kín (xem mục nâng cấp dưới); chưa đủ kiểm duyệt dành cho dịch vụ công cộng. Lịch sử chat hiển thị tối đa 30 tin từ thời điểm gia nhập. Máy chủ dọn tin cũ và kết quả tập kết đã chốt sau 30 ngày theo lô.

## Bật tranh điểm Hải đăng Mầm Xanh (tùy chọn)

Chỉ dùng trong vương quốc kín. Mặc định tắt. Trước khi chạy `node local.mjs host` (hoặc `node host.mjs`), đặt `$env:WINGS_REALM_CONTEST = '1'` trong PowerShell. Dùng cùng thiết lập cho máy chủ dự phòng; khởi động lại máy chủ để áp dụng. Tắt bằng `Remove-Item Env:WINGS_REALM_CONTEST` rồi khởi động lại.

Người chơi có HQ5, đã gia nhập liên minh và có đội sẵn sàng mở **Vương quốc → Tập kết → Hải đăng Mầm Xanh**. Một vòng kéo dài 5 phút theo giờ DB, mỗi tài khoản đăng ký tối đa một lần bằng đội đã được máy chủ ghi nhận. Điểm là số đội, không phải lực chiến do client gửi. Liên minh có nhiều đội nhất thắng vòng; đồng điểm cao nhất là hòa. Bảng hiện tại (tối đa 50 nhóm) và kết quả vòng liền trước được lưu trong PostgreSQL; các lượt cũ được dọn theo lô. Không thực sự điều quân hoặc chiếm đảo, không cấp thưởng, không làm giảm tài nguyên. Đây là cơ chế thử nghiệm tách khỏi P1, không mở gate production.

## Nâng cấp vận hành vương quốc kín (21/12/2026)

Triển khai máy chủ trước, rồi cập nhật bản Unity chung. Mặc định máy chủ mới chấp nhận wire cũ (không có `client_version`, coi như 1) và wire 2. Bản Unity mới gửi số 2 ở cả hai đường kết nối vương quốc; đường đảo cá nhân giữ giao thức cũ. Chỉ khi tất cả máy chủ chính/dự phòng đã nâng cấp và client đã sẵn sàng, có thể thử `WINGS_REALM_MIN_CLIENT=2`; từ chối handshake wire cũ hoặc không biết bằng 426 trên matchmaking và thông báo update trên social. Đây là version của wire, chưa phải kiểm tra App Store build, chưa có liên kết store. Không thay phiên khi còn lệnh chưa nhận biên nhận. Lần thử lại đầu tiên sau khi phát hiện mất kết nối giảm còn 1 giây, không cam kết tổng thời gian phục hồi mạng.

- **Chat:** Trong Vương quốc → Liên minh chọn Chặn chat/Bỏ chặn chat trên thành viên (tối đa 100). Trong Trò chuyện chọn Báo cáo tin nhắn (tối đa 10 tin mới mỗi 24 giờ, báo cáo lại cùng tin không tạo bản ghi nữa). Máy chủ lưu cặp chặn theo người nhận, nội dung báo cáo từ tin đang có trong kênh, không dùng nội dung do client báo cáo gửi lên. Tin bị chặn không còn xuất hiện cho người chặn, không ảnh hưởng người khác. Đây là mute chat, chưa chặn giao hữu hoặc mọi tương tác. Tin và báo cáo quá 30 ngày được dọn theo lô. Quản trị viên phải duyệt báo cáo bằng quy trình kín; chưa có UI xử lý/moderator và chưa bật chat công cộng.
- **Vùng biển:** chỉ bật `WINGS_REALM_AMBIENT=1` cho nhóm thử khi cần quan sát đoàn tuần tra. Lộ trình mẫu được tính từ giờ máy chủ, hiện rõ NPC, không giả người chơi online, không gia nhập bang, không chat, không khai thác đồ thật; khi >=8 phiên social thật sẽ không thêm tuần tra. Giới hạn là tham số thử nghiệm cosmetic, không phải cân bằng kinh tế.
- **FTUE:** chỉ bật `WINGS_REALM_FTUE=1` sau khi nhóm thử được thông báo. Máy chủ đọc tín hiệu từ snapshot đã commit; không gửi tên, chat, token, thông tin thiết bị hoặc SDK analytics bên ngoài. Bảng riêng liên kết UID nội bộ. Cohort là lần đầu quan sát trong realm đang bật đo lường trước intro; hồ sơ đã tiến triển bị loại. Đếm mốc intro, nở trứng hướng dẫn, thu hoạch đầu, tutorial xong, Nhà chính 3 và chăm Lõi Đảo lần đầu trong cửa sổ 30 phút. Lõi Đảo chưa có cơ chế level 3 nên không chế mốc. Một tài khoản một hàng; không phải cài đặt hoặc tỷ lệ retention thực tế. Thống kê chỉ lấy cohort đã có đủ 30 phút quan sát và trong 30 ngày gần nhất. Chưa có chính sách tự xóa/retention cho dữ liệu FTUE, không dùng trên người chơi bên ngoài.
- **Game feel:** hiệu ứng tiếng thu hoạch tổng hợp nguyên bản sau biên nhận được máy chủ xác nhận (không phát trên lần đọc lại hay lệnh bị từ chối). Tôn trọng âm lượng SFX/mute và focus cùng hệ thống tiếng ấp và trận đã có. Chưa thử loa/thiết bị/rung vật lý.

### Lệnh kiểm tra nội bộ chỉ đọc

Từ `Backend/Realm`, quản trị viên dùng biến môi trường `DATABASE_URL` đã cấp riêng, **không ghi URL/mật khẩu vào lệnh, GitHub hoặc nhật ký**. Các lệnh không tạo, sửa, gộp, xóa hay chuyển người chơi.

```powershell
node inspect.mjs merge s1 s2
node inspect.mjs ftue s1
node inspect.mjs reports s1
```

- Merge: đếm hồ sơ và sức chứa đích, xung đột UID và tên liên minh đã chuẩn hóa; `canExecute=false` luôn vì chưa có giao dịch migration toàn vương quốc, ô đảo dùng chung, quy tắc bảng xếp hạng lịch sử và diễn tập rollback. Đây là kiểm tra thời điểm đọc, không giữ chỗ. Không tự gộp dù không có xung đột.
- FTUE: đếm các bước của cohort hợp lệ đã đủ 30 phút. Nếu chưa bật hoặc bảng chưa tạo thì lệnh không chạy.
- Reports: tối đa 50 báo cáo mới nhất trong đúng realm; có nội dung chat và UID, coi là dữ liệu riêng. Dùng trong terminal riêng của người có nhiệm vụ, không đăng ảnh/log lên GitHub. Không phân quyền moderator qua web.

Khi thử nâng cấp, sau khi dừng host, chạy lại host với schema migration tự động của alliance; PostgreSQL cần hỗ trợ `gen_random_uuid()`. Bản sao cũ vẫn phải được giữ trước khi đổi schema. Không tự áp lên DB sản xuất. Bật cờ tương ứng cả host chính lẫn standby; mặc định ambient và FTUE tắt, min wire 1.

### Cổng ra mắt chưa được mở

Theo CURRENT §2, thu phí, chuyển tài nguyên giữa UID, PvP kinh tế, chợ và LiveOps production chưa được duyệt. Do đó chưa có loot PvP để farm clone lợi dụng; chưa cấp thêm nguồn thu, thuế, giới hạn cướp hoặc tài nguyên khóa tùy ý. Trước khi mở cần quyết định rõ nguồn có thể chuyển/cướp, giới hạn theo ngày UTC và theo tài khoản/cặp, chống giao dịch vòng, ledger atomic và mô phỏng kinh tế. Kiểm tra false positive gia đình/mạng chung, không ban dựa trên IP duy nhất.

Kịch bản full merge cần drain hai realm dưới khóa, chụp/kiểm backup, kiểm toàn bộ FK (guild/member/chat/report/duel/beacon/FTUE), quy tắc tên/ID và ban quản trị, gán ô đảo thực, chuyển hồ sơ và biên nhận trong giao dịch có audit, xử lý bảng xếp hạng theo mùa và kiểm thử quay lui. Bản hiện tại vẫn là đảo cá nhân với vùng biển chiếu dữ liệu riêng: không có tọa độ đảo chung thực sự. Không tạo bảng ghi ảo thay cho migration hoàn chỉnh.

- **Thanh toán:** chưa có IAP thật. Trước đó cần xác minh receipt và chữ ký App Store Server Notifications V2 (bao gồm bundle, môi trường, chứng thư, transaction), Google RTDN/PubSub xác thực và gọi Developer API để đối soát; dedupe theo transaction + reversal, xử lý partial/refund reversal, ledger trả nợ riêng thay vì sửa snapshot tùy tiện. Nếu tiền đã tiêu, xây chính sách hạn chế chi tiêu/phúc tra và thông báo rõ; không tự khóa toàn bộ tài khoản vì một webhook chưa xác minh.
- **Store và dữ liệu:** bảng xác suất lai hiện có trong UI; rà soát mọi cơ chế ngẫu nhiên trả phí trước khi bật IAP. Thiết kế xóa toàn tài khoản từ Settings và URL ngoài app khi phù hợp, thu hồi token, xóa hoặc ẩn danh dữ liệu liên quan và xử lý retention có căn cứ, bằng chứng thực thi và khôi phục từ backup. Không bật theo dõi quảng cáo trước khi consent/ATT phù hợp; không cần ATT chỉ vì dùng đo đạc nội bộ không theo dõi xuyên app. Kiểm duyệt chat cần chức năng chặn giao tiếp tổng thể, tiếp nhận và xử lý report, quy trình vận hành.
- **Pháp lý:** xác minh với tư vấn pháp lý theo nơi phát hành, bao gồm [Nghị định 147/2024/NĐ-CP](https://vanban.chinhphu.vn/?classid=1&docid=211654&orggroupid=2&pageid=27160) và sửa đổi liên quan như Nghị định 116/2026/NĐ-CP, thủ tục G1, phân loại tuổi và bảo vệ dữ liệu. Không coi mở quốc tế là miễn mọi nghĩa vụ tại Việt Nam; chưa chọn thị trường hay pháp nhân.
- **Tiếp thị:** chỉ làm concept/creative thử nghiệm có quyền sử dụng, trang đích minh bạch, giả thuyết CTR/CPI và ngân sách do chủ dự án phê duyệt; không chạy quảng cáo thật hoặc tiêu tiền trong lần nâng cấp này.
- **Khôi phục:** backup hiện có là dump/restore, không phải PITR. Cần cụm PostgreSQL có WAL archive/base backup, retention phù hợp, mã hóa, drill restore tới thời điểm đã chọn ở môi trường khác và RPO/RTO đo được; chỉ đổi DNS/endpoint sau xác minh. Cần admin panel RBAC/MFA/audit và cơ chế gửi bồi thường idempotent trước khi sửa tài sản thật. Không có cấu hình production trong repo.

Nguồn chính thức đối chiếu cho cổng phát hành: [Apple App Review Guidelines](https://developer.apple.com/app-store/review/guidelines/), [Apple account deletion](https://developer.apple.com/help/app-review/guideline-reference/5-1-1-account-deletion/), [Google Play account deletion](https://support.google.com/googleplay/android-developer/answer/13327111), [Apple server notifications](https://developer.apple.com/documentation/appstoreservernotifications/notificationtype), [Google RTDN](https://developer.android.com/google/play/billing/rtdn-reference). Đây là checklist kỹ thuật, không phải kết luận đủ điều kiện phát hành.

## Độ bền 6 tháng: phép thử và cấu hình vương quốc kín

Các công cụ **không** bật P2/P3/P4, không có phần thưởng mới và không đổi giá/loại rồng. Lịch hoạt động chỉ thuộc Hải đăng hiện có khi chủ động bật thử nghiệm; không phải quyền chiến tranh.

- `node GameData/audit-economy.mjs` (từ root): 24 kịch bản, 2/3/4 lượt vào mỗi ngày × active/casual × 30/90/180/365 ngày. Đọc catalog qua resolver, đối chiếu sáu ví theo mở đầu + nguồn vào − nguồn xả = số cuối kỳ, tỷ lệ xả/nguồn vào (null nếu không phát sinh). Không mô hình vật phẩm tiến hóa hiếm hay người chơi thật. Ví dụ 180 ngày/3 lượt/active: 8.579.362 gỗ còn lại, tỷ lệ xả 18,01%; ngày 365 còn 31.583.452 gỗ, tỷ lệ xả 6,61%. Cần khảo sát sink ngang, giữ nguyên giá/chuyển tài nguyên cho tới khi duyệt GCD.
- `node Backend/Realm/balance.mjs [seed]`: 10.000 kết quả (100 cặp có thứ tự, 100 mẫu/cặp) từ 10 đội giả lập 5 rồng, phủ 30 loài P1; seed mặc định 20261221. Xáo vị trí và chia đều lượt đi trước, kiểm đối xứng lật đội/lượt; dùng đúng `battle.mjs` của giao hữu, chỉ số gốc và khắc chế nguyên tố từ catalog. Cờ review ở ≤10% hoặc ≥90% (không phải định mức sản phẩm); 31/90 cặp khác đội đạt cờ với seed này. Chưa mô phỏng đầy đủ kỹ năng, gear, di truyền, PvP hay loài mới; không dùng kết quả làm nerf/buff tự động.
- Mặc định Hải đăng vẫn tắt. Trên **vương quốc thử nghiệm mới** đã bật `WINGS_REALM_CONTEST=1`, đặt `WINGS_REALM_CONTEST_SCHEDULE=rotating-v1` để mở hai giờ mỗi ngày, luân phiên 00:00/08:00/16:00 UTC theo ngày UTC. Mỗi vòng vẫn 5 phút. Lịch được ghim ở DB cho realm; để trống thì dùng `continuous` như trước. Thay timetable khác trên realm đã ghim sẽ từ chối khởi động thay vì lặng lẽ đổi lịch. DB kiểm ngay lúc insert; UI hiển thị ngày/giờ địa phương mở tiếp theo khi đóng và không có nút đăng ký. Không có thưởng, mất tài sản, auto-join hay phạt vắng mặt. Chưa có Event Engine 7/14 ngày đa mô-đun.
- `WINGS_REALM_BEHAVIOR_AUDIT=1` mới bật thống kê thụ động ở test realm. Bộ đệm RAM tối đa 12 khoảng cách sequence tăng dần mỗi phiên; không log timestamp riêng, token, nội dung hay ID tài khoản. Bỏ qua read và retry; `/healthz` nội bộ trả số phiên đang có nhịp đều (không gắn nhãn người chơi). Nhịp đều có thể do công cụ trợ năng/tự động hợp lệ, không phải bằng chứng gian lận. Không CAPTCHA, không ban, không theo dõi giả lập; tắt mặc định. Cần consent/retention và kiểm false positive trước khi đưa vào môi trường thật.
- Load test **loopback, schema dùng một lần**: `node load.mjs 32 20` từ Backend/Realm, cùng ba biến môi trường test đã nêu ở trên. Nhận 2–64 account, nhập từng nhóm 8 để không vượt admission bucket, xác nhận tất cả online đồng thời bằng health, write intro thật, 20 lần đọc/phiên, khởi động lại host rồi xác nhận UID, sequence, snapshot và retry giữ nguyên receipt. Báo p50/p95/p99 từng bước. Lần local 32: 640 read, p95 28,49 ms, p95 open 299,92 ms, resume 264,14 ms; 32/32 giữ tiến trình. Lần 64: 1.280 read, p95 read 93,20 ms, p95 open 372,90 ms, resume 603,03 ms, 64/64 giữ tiến trình. Chưa mô phỏng chat/rally hỗn hợp 5k–10k hay mạng di động; mô hình một worker C# mỗi online account cần đo toàn bộ RSS/CPU, pool DB, Redis, fanout và thiết kế sharding trước test quy mô đó. Không chạy vào endpoint thật.
- Art binary nguồn mới FBX/PSD/BLEND/SPINE/WAV/AIFF trong Client dùng Git LFS (`git lfs install`, `git lfs pull`, `git lfs ls-files`); không rewrite lịch sử, không thay PNG đã duyệt. CI thu báo cáo synthetic aggregate economy/duel/load riêng; không upload snapshot hay token. Unity PlayMode thêm case cache và lịch đóng; thực thi Editor còn cần license.
- Android trial: workflow **Android trial APK (manual, no store release)** chỉ dispatch từ main khi có Unity CI license. Dùng cùng `AndroidTrialBuild` IL2CPP ARM64, landscape, không development, không custom keystore; chỉ tạo APK thử và lưu 7 ngày. Không store upload; Android transport vẫn bị gate hiện hành, chưa có multiplayer mobile release. Chưa chạy workflow này thực tế, chưa có iOS signing/build.

Nguồn đối chiếu cho client: [Unity low memory](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-lowMemory.html), [Unity frame rate](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-targetFrameRate.html), [GameCI custom build method](https://game.ci/docs/github/builder/#buildmethod).

## Bảo vệ tài khoản, hỗ trợ, nhật ký liên minh và bảo trì (21/12/2026)

Tiếp tục trên cùng Unity Boot, hồ sơ và Realm kín. Không đổi pin, manifest, gate hoặc kinh tế P1. Chỉ thử trong môi trường nội bộ, không nhập dữ liệu khách hàng thật.

### Khôi phục quyền truy cập và phiếu hỗ trợ

- Đăng nhập khách cục bộ và cấp mã realm được mời giữ nguyên. Nếu mất mã realm, người vận hành phải xác minh chính chủ bằng quy trình bên ngoài đã được duyệt; **không** coi biết ID là bằng chứng sở hữu. Dừng standby trước, dừng host và kiểm tra đã thoát; với cùng DATABASE_URL và WINGS_REALM_ID, từ Backend/Realm chạy `node host.mjs --rotate-token <account-uuid>`. Chỉ làm khi realm đã offline (khóa độc quyền và fencing từ PostgreSQL). Chuyển stdout trực tiếp vào nơi lưu bí mật có quyền đọc hạn chế, không đưa lên GitHub, chat hoặc telemetry. Đường này thu hồi mã cũ, giữ nguyên UID, snapshot, version và receipt. Không có OAuth hay khôi phục tự phục vụ. Khởi động host lại rồi cập nhật mã kết nối của người thử.
- `WINGS_REALM_SUPPORT=1` chỉ bật ở realm kín; mặc định tắt. Unity Cài đặt → Hỗ trợ (khi kết nối realm); hoặc Vương quốc → Hỗ trợ. Chọn Tài khoản / Tiến trình / Kết nối / Khác, gửi, nhận UUID và sao chép mã phiếu. Danh sách 5 phiếu gần nhất chỉ thuộc tài khoản này. DB dùng UID đã xác thực, phiên bản wire thực tế và giờ máy chủ; không gửi nội dung tự do, mã máy, email, log hay thông tin thanh toán. Giới hạn 3 phiếu mới trong 24h, retry cùng request ID nhận cùng mã (trong thời gian giữ dữ liệu); UI giữ ID khi chưa nhận receipt trong phiên panel. Không hỗ trợ gửi phiếu offline. Nếu đóng panel/thoát app khi chưa nhận receipt, kiểm danh sách trước khi gửi lại.
- Người vận hành có quyền DB tại máy quản trị: `node inspect.mjs support <realm> <ticket-uuid>` đọc đúng phiếu chưa hết hạn, không mở API quản trị công cộng. Đưa mã phiếu vào kênh nội bộ đã kiểm soát; chưa có CS SLA, ticket reply, VIP messaging, upload tệp hoặc cấp bù tài sản. Dữ liệu hết hạn được lọc ngay sau 30 ngày và dọn theo lô khi tính năng đang bật; nếu tắt tính năng, người vận hành phải có lịch dọn có kiểm toán riêng. Không ghi ticket thật vào repo hoặc bản test.
- Nhật ký liên minh lưu trong cùng giao dịch thành lập/tham gia/rời bang, chỉ current member đọc tối đa 12 mục từ lúc vào bang, quay lại vẫn đọc được phần hợp lệ. Bản ghi cũ trước nâng cấp không được backfill. Giữ tối đa 30 ngày về logic đọc, dọn lô trên host. Không cấp quyền R4/R5, phế truất, kick, phá công trình hay thay đổi chủ bang; cần duyệt thiết kế quyền hạn, quota, recovery và test chống lạm dụng trước (P3).

### Dừng và khởi động lại

1. Thông báo bảo trì và dừng standby trước để không tự tiếp quản trong maintenance. Gửi SIGTERM đến host (service manager/container trên Linux; không dùng kill cưỡng bức).
2. Host ngừng cạnh tranh nhận phiên và lệnh mới, từ chối admission; social ngừng nhận lệnh mới và chờ tác vụ đang xử lý, đóng kết nối. Tác vụ còn xếp hàng chưa xử lý có thể bị bỏ, không nhận ACK thành công.
3. Worker thoát qua EOF; chờ commit các frame đảo đang xử lý xuống PostgreSQL trước khi đóng worker và giải phóng Redis/DB/lease. Exit khác 0 hoặc quá timeout 30 giây là bảo trì không sạch; không coi như đã lưu đủ. Kiểm tra health/lease và bản lưu/receipt ở môi trường quản trị trước restart.
4. Khởi động host mới rồi standby; kiểm tra /healthz nội bộ, kết nối lại cả hai đường và gửi lại lệnh đảo chưa nhận receipt bằng cùng ID. Phiếu hỗ trợ cũng dedupe theo ID. Không hứa mọi thao tác chat/social chưa ACK là idempotent. Đảo hiện không có dirty:islands cache trong Redis; đoàn rồng dùng mốc UTC máy chủ và tự đối soát khi đọc lại, chưa có cơ chế đóng băng giờ chiến tranh hoặc cộng bù bảo trì. Trước khi bật PvP đánh đảo phải có Đình chiến 30–60 phút sau mỗi lần mở lại ([G3.05](../../Docs/GDD-2.0/05-Production/P3-IAP-GUARDRAILS-V1.md#g305-đình-chiến-sau-bảo-trì)).

Regression với PostgreSQL thật giữ row lock trên hồ sơ trong khi gửi mutation, chờ phát hiện blocking rồi SIGTERM; nhả lock, xác minh exit thành công, sequence đã ghi và replay không ghi lần hai. Từ Backend/Realm, với ba biến test và DB/schema dùng một lần như hướng dẫn ở trên: `node load.mjs 32 20 --drain-live` / `node load.mjs 64 20 --drain-live`. Hai lượt giữ toàn bộ phiên sống đến khi SIGTERM; lần 64 có 1.280 read, 64 write, 64/64 resume + retry nguyên receipt; p95 read 67,30 ms, open 254,00 ms, resume 260,79 ms (loopback, không phải SLA mobile/production). Đồng hồ server không tiến theo 1.000 lần poll client nhanh và clamp khi giờ server lùi; không dựa nhịp heartbeat để treo tài khoản khi mạng chậm. Chưa có attestation hay obfuscation mới.

### Những cổng chưa được mở

- P1 freeze/GCD1.10 và các quyết định D01/D23/D24: không tự đăng ký Google/Apple, gắn định danh thiết bị, thưởng 300 đá quý, mở D2C, xử lý nạp/hoàn tiền hay thay bảng giá. Thiết kế kế tiếp cần xác minh provider và link idempotent; guest có đường phục hồi rõ, consent phù hợp trước thu thập. Webshop cần ledger giao dịch đã xác minh, đối soát và dedupe, inbox grant nguyên tử, chính sách per-store/per-region; không coi tỷ lệ phí/tiền thu về là cố định. Dùng storefront và tiền tệ đã xác minh, không định giá hay ban chỉ vì IP/VPN. [Google Play Payments](https://support.google.com/googleplay/android-developer/answer/9858738), [Apple App Review Guidelines](https://developer.apple.com/app-store/review/guidelines/).
- Không tự tải C#/Lua thực thi từ CDN để vượt quy trình review. Hiện có version gate, vận hành host và cấu hình server đã được duyệt; bản sửa logic client phải qua signed build/review khi áp dụng. Bản vá dữ liệu/assets về sau cần schema tương thích, kiểm chữ ký, rollback và kiểm review; không tự thay pin/game rules. [Apple Developer Program License Agreement](https://developer.apple.com/support/terms/).
- Không tích hợp ad SDK, UMP/CMP, age gate, gửi dữ liệu cho Discord/WhatsApp hoặc reward mời cộng đồng. Trước phát hành cần phân loại độ tuổi/đối tượng, khu vực và chính sách xử lý dữ liệu; consent không thay căn cứ pháp lý cần thiết. Inventory xóa tài khoản phải bao gồm profile/credential, ticket, guild log, FTUE, moderation, tài chính và backup; giữ dữ liệu bắt buộc chỉ khi có căn cứ, tối thiểu hóa và reapply deletion khi restore. Chưa có quy trình xóa toàn tài khoản hay PITR đã kiểm. [GDPR](https://eur-lex.europa.eu/eli/reg/2016/679/oj), [FTC COPPA](https://www.ftc.gov/legal-library/browse/rules/childrens-online-privacy-protection-rule-coppa).
- Art: tiếp tục dùng sáu nhóm hình thể ở DragonShapes và model dùng chung bằng MeshKit. Chưa có rig/Spine hoặc bộ skin mới. UI Realm dùng SafeAreaFitter, giữ anchors hợp lệ cuối khi hệ điều hành báo rect tạm thời sai và cập nhật lại khi đổi kích thước; test resize/fold mô phỏng đã viết, chưa chạy trên Editor hay thiết bị gập thật. Android IL2CPP có workflow trial sẵn, không claim chống dịch ngược hoàn toàn.

## Pure IAP, báo cáo tập kết và QA trước thương mại hóa (21/12/2026)

Giữ P1 freeze, cùng cảnh Boot và tiến trình server, không mở IAP/tiền trả phí, không bật P3/KvK. Pure IAP là định hướng thương mại sau gate; **không có quảng cáo trong lần nâng cấp**. Kiểm tĩnh `node Backend/QA/check-ad-free.mjs` từ root: dò package trực tiếp/phụ thuộc khóa, tên plugin, marker mã nguồn và quyền AD_ID thường gặp. Không phải kiểm toàn bộ SDK binary hay APK/IPA cuối; cần rà lại manifest sau merge, dependency/SBOM và traffic trên máy thật. Không thêm ad SDK, Rewarded Ads, quảng cáo chen ngang hoặc hành vi theo dõi quảng cáo. UA (marketing bên ngoài game) khác quảng cáo trong game.

### Báo cáo, giao dịch đồng thời

- Vương quốc kín → Tập kết: lịch sử cá nhân tối đa 10 báo cáo đã giải quyết trong 14 ngày, hiển thị kết quả, số đội, thời gian địa phương; tiếng Việt/Anh. Chỉ participant nhận từ tài khoản đã xác thực, kể cả đã rời bang. Người mới vào không thấy quá khứ không tham gia. Client cũ bỏ qua trường bổ sung. Không copy lịch sử chat, tên, roster, tuyến bay hoặc replay đầy đủ.
- PostgreSQL `wings_rally_reports` một row server-owned cho mỗi raid UUID, `wings_rally_report_refs` chỉ chứa realm/report/account UUID và timestamp index, PK chống trùng và FK cascade khi purge. Cùng transaction fenced/guild lock với resolve; phần text ngắn ở rally cũ chỉ phục vụ tương thích client, không phải copy payload theo người. TTL 14 ngày theo thời điểm resolve; snapshot lọc ngay cả khi cleanup trì hoãn, cleanup tối đa 1.000 report/lượt khi host chạy. Không backfill kết quả lịch sử. Dữ liệu mới vẫn tồn tại khi disband; cần đưa refs vào quy trình xóa tài khoản sau này.
- Báo cáo hiện là summary compact, không phải file replay 64 KiB, Hòm thư PvE đang dùng giới hạn 10 bản riêng. Chưa đẩy R2 hay BLOB lớn; khi mở PvP phải kiểm quyền truy cập file theo receipt, checksum, nén, TTL và lifecycle nhất quán, giới hạn byte, không link public/token ghi log. Không cấp quà.
- Kiểm đồng thời bằng DB thật: race 50 lệnh support cho 29 account thực và retry → đúng 30 đội kể cả chủ tập kết; 30 resolve cùng lúc → một thành công, chính xác 1 report + 30 refs. Tài khoản không tham trận không nhận report, cross-realm bị cô lập, hết hạn ẩn/cascade và disband không mất report đã chốt. CAS hồ sơ: hai handle cùng expected version gửi đồng thời, chỉ một commit. Đây không phải mẫu quà giới hạn hay PvP chiếm thành đã mở. Với D13/D23 và P3, giới hạn một worker/UID, PK/khóa guild/fence và CAS hiện có vẫn giữ nguyên; hành quân không thêm phần thưởng hay cơ chế tranh sở hữu.

### Phép thử QA và mô hình không có doanh thu thật

- `node --test Backend/QA/*.test.mjs`, `node Backend/QA/production-preview.mjs`. Công cụ chạy offline bằng dữ liệu giả, không import vào host, không có GM endpoint, không lấy UID hoặc doanh thu thật. Đầu ra CI chỉ aggregate. `IslandServer.Tests` dùng clock delegate sẵn có, chơi qua tutorial rồi nhảy 7/14/30 ngày trong hồ sơ tạm, đối soát daily/weekly/lifetime/tiền/UID và mở lại ngay cùng thời điểm. Kiểm process thật không nhận tham số --time-warp. Chưa có mùa giải 30 ngày hay phần thưởng KvK thật để kiểm.
- Offer preview: tắt mặc định, ngay khi chủ động thử trong QA chỉ cho tối đa 2 lần trong cửa sổ 24h trượt, cách nhau 3h; fail closed dữ liệu giờ sai. Không có popup trả phí thật, không đưa trigger ép người chơi mua lúc thua hoặc thiếu tài nguyên. Sau duyệt GCD1.10/D24 cần persisted exposure ledger khóa account/transaction, chống retry và reconnect, tùy chọn tắt gợi ý, kiểm hiển thị thực tế, không phải chỉ gọi hàm preview.
- KvK: ứng viên mô phỏng top 300 lực chiến hoạt động trong 14 ngày trượt, gồm total top300, top10 và số active; từ chối sample có ID trùng hoặc timestamp tương lai. Kịch bản cờ review: ít hơn 100 active, tỷ lệ top300 >1,20, top10 >1,25 hoặc active count >1,50. Đây là heuristic để review, không ghép cặp tự động, chưa chốt ngưỡng; cần nguồn mutation/activity thực đã xác minh, bot/farm filters, đo công bằng và season transaction. D15–18/P3–P4 chưa cho phép KvK.
- Cashflow demo 180 ngày, đơn vị tiền giả định (không phải VND/USD): 90 ngày đầu chi 1.000/ngày, sau đó 100/ngày; mỗi cohort ngày 0–89 giả định đem 450 proceeds đã net tại mốc 30/60/90 ngày. Tổng chi 99.000, ghi nhận net proceeds 121.500; margin accrual 22.500. Giả định lag cố định 30/45/75 ngày: vốn bù thiếu hụt đỉnh lần lượt 76.950/83.700/91.600; cash cuối 9.000/−4.500/−38.250. Tính chi đầu ngày, giải ngân cuối ngày. Không dự báo CPI, ROAS, thuế, phí hay doanh thu thực; thay bằng ngân sách/cohort và số liệu đối soát cùng kế toán sau duyệt. Không chi tiền quảng cáo.

### Phát hành desktop và pháp nhân

- Unity hiện có menu Wings to Light → Build → Windows x64 và Linux x64, cùng Boot, gói máy chủ cục bộ và kết nối Realm được cấu hình riêng. Không build Mac trong lần này: cần support macOS runtime/kiến trúc, bảo đảm quyền thực thi app bundle, signing/notarization, test kết nối/hành vi mouse trên màn hình thật. Chưa xuất file cài đặt hoặc tạo bản đặc quyền VIP. Không dẫn ra thanh toán web.
- Đối chiếu [Apple payout](https://developer.apple.com/help/app-store-connect/getting-paid/overview-of-receiving-payments): trong 45 ngày sau cuối tháng tài chính khi đủ điều kiện; [Google Play payouts](https://support.google.com/paymentscenter/answer/7159355): bắt đầu khoảng ngày 15 tháng kế tiếp, phụ thuộc ngưỡng/hold/ngân hàng. Đây không phải lag cố định từ từng giao dịch. Dùng lịch thực, tỷ giá, khoản giữ lại và dự phòng hoàn trả để lập kế hoạch 180+ ngày.
- [Google Play closed testing](https://support.google.com/googleplay/android-developer/answer/14151465): account cá nhân mới sau 13/11/2023 áp yêu cầu tối thiểu 12 tester opt-in liên tục 14 ngày trước khi xin quyền production. [Google organization identity](https://support.google.com/googleplay/android-developer/answer/13628312), [Apple D-U-N-S](https://developer.apple.com/help/account/membership/D-U-N-S/): chuẩn bị pháp nhân thật, quyền đại diện, mã D-U-N-S và thông tin ngân hàng khớp. Không đăng ký account hoặc lập pháp nhân thay chủ dự án.
- Đối chiếu [IRS W-8BEN-E](https://www.irs.gov/instructions/iw8bene) và [danh sách hiệp định thuế](https://www.irs.gov/businesses/international-businesses/united-states-income-tax-treaties-a-to-z); W-8BEN-E không mặc nhiên giảm khấu trừ. Không giả định hưởng ưu đãi hiệp định, mức 30% trên mọi loại doanh thu, hoặc phân loại thu nhập khi chưa có tư vấn thuế theo pháp nhân và hợp đồng. Không gửi hồ sơ thuế lên repo.
- MoR là phương án để thẩm định (ví dụ [Xsolla](https://xsolla.com/products/paystation/secure-transaction)); phải có báo giá và hợp đồng thực về thuế gián thu, phạm vi địa lý, refund/chargeback, phí FX/ngân hàng, hold/reserve, KYC, data privacy, quyền truy soát. Không giả định phí 5–8%, miễn nghĩa vụ thuế doanh nghiệp hoặc mọi rủi ro. GCD1.10/D01/D24 và review theo vùng/store vẫn block thanh toán, giá, reward, D2C, merchant; chưa chọn nhà cung cấp.

## Quản trị liên minh vương quốc kín · 21/12/2026

- **Chỉ realm thử nghiệm được cấp tài khoản.** Tạo realm mới chưa có guild và đặt `WINGS_REALM_GOVERNANCE=1` khi khởi động host như runbook trên. Tắt mặc định; không áp dụng cho dữ liệu production/P1. Nếu realm cũ đang có guild, startup từ chối bật: phải thiết kế migration xác định lãnh đạo trước. Đã bật thì DB không cho quay lại mode quyền legacy. Sao lưu thử nghiệm trước khi thay deployment; host cũ không được sử dụng trên realm đã bật quyền. Không đổi protocol min hoặc manifest.
- Cùng Unity Boot → Quần đảo → Vương quốc → Liên minh (HQ5). Nhấn Quản lý theo thành viên, có cấp R1–R5, R5 thay rank/R4 bit 1 (kick), bit 2 (khởi tập kết PvE), nút xác nhận/hủy cho kick/chuyển quyền/giải tán. R4 không thể kick R4/R5, có 48 giờ thử việc chống phá hoại, 3 kick mỗi sĩ quan mỗi 24h trượt và 10 tổng kick của R4/bang/24h; R5 không bị hai quota đó. R1–3 không phát động tập kết nhưng hỗ trợ và resolve PvE như cũ; không chạm tài sản. R5 phải chuyển quyền trước khi tự rời bang còn người. Kick có chờ 24h trước khi tham gia/tạo guild và nhả seat tập kết chưa đến giờ; báo cáo đã ghi không mất. Vẫn trần 30 người của realm hiện tại.
- Mọi mutation xác minh UID, HQ, quyền bằng DB, host fence, advisory lock theo realm và transaction PostgreSQL; quota đếm audit, không dùng Redis làm nguồn sự thật. Request ID idempotent cùng payload; ID trùng payload khác bị từ chối. Retention 30 ngày và retry chỉ trong cửa sổ đó, client giữ draft khi reconnect trong phiên panel, chưa có durable outbox trên disk. Redis chỉ báo refresh không chứa nội dung. UI chỉ render quyền, không phải cơ chế an ninh. Lock theo realm bảo thủ cho test kín; chưa chứng minh khả năng chịu tải production.
- Chuyển thủ công chỉ R4 vào bang đủ 7 ngày. Một unique partial index bảo vệ duy nhất R5; người cũ thành R4 bắt đầu lại probation, hủy yêu cầu giải tán cũ. Cảnh báo lãnh đạo vắng 5 ngày trong UI; từ 7 ngày, tick 60s chọn thành viên còn hoạt động 72h, ưu tiên rank → số báo cáo tập kết PvE đã resolve đúng bang trong 14 ngày từ lúc gia nhập (proxy đóng góp) → vào sớm → power → UID. Không push/email, không dùng tổng điểm kinh tế chưa tồn tại. Socket xã hội không phải nguồn online duy nhất: presence lấy từ worker đảo đã xác thực. Sau 30 ngày không ai hoạt động, ẩn guild khỏi danh sách tuyển; đăng nhập đảo thực khôi phục. Không xóa đảo hay tiến trình.
- Giải tán 72h cho cả bang nhỏ (chọn bảo thủ); không nhận thành viên hoặc tập kết mới trong thời gian chờ, có thể hủy, chuyển quyền sẽ hủy. Đến hạn xóa guild test, chat và rally đang tồn tại theo quan hệ DB, giữ hồ sơ cá nhân/báo cáo đã lưu/audit theo retention; bang chỉ có một người vẫn có thể tự rời. Không phá công trình, không reset tài nguyên. Audit 30 ngày đọc 20 mục mới nhất chỉ cho R4/R5, dọn theo lô; UUID actor/target ở DB hạn chế quyền vận hành, không phải bảng công khai.
- Bài thử `Backend/Realm/test/governance.test.mjs` sử dụng schema riêng; chỉnh timestamp SQL fixture để mô phỏng 48h/5/7/30 ngày và 72h. Không có GM/clock bypass production. C# transport journey bật gate trong realm disposable, kiểm rank, promote/retry và reconnect. PlayMode có regression UI xác nhận, quyền và probation.
- **Chưa làm:** công trình liên minh (D14/D16/D18), phân quyền mời/duyệt/thư bang, phá công trình, shield chống phản bội, vùng đảo cá nhân dormant, PvP/KvK, đóng góp kinh tế, push và webhook ngoài; cần design/gate. Không bắt đầu OAuth, merge Guest hay force logout: D01/D23 giữ phiên đầu, từ chối kết nối trùng 409, có kiểm thử lần đăng nhập tranh chấp và receipt. Đăng nhập/cấp lại mã vẫn là tài khoản nội bộ, không tuyên bố Guest/OAuth đã làm.
- Xóa account: chưa có endpoint phục vụ thật. Cần xác minh sở hữu, nút xóa ngay hoặc theo lịch/hủy được và thực thi cleanup mọi store, OAuth, backup/retention, ledger hợp pháp, kiểm restore không tái tạo UID xóa. Không ghi PII hoặc chạy xóa dữ liệu thật trong thử nghiệm. Đối chiếu [Apple – Offering account deletion in your app](https://developer.apple.com/support/offering-account-deletion-in-your-app/) và [Google Play – Account deletion requirements](https://support.google.com/googleplay/android-developer/answer/13327111) trước khi phát hành; không coi lịch chờ 14 ngày là mặc định pháp lý.

## Vận hành dữ liệu lớn: công tắc ngắt, cảnh báo kinh tế, phân tích, truy vết và phục hồi thảm họa (21/12/2026)

Không đổi pin, manifest, gate, giá hay nội dung P1. Không có dịch vụ production nào trong repo; các lệnh dưới đây chạy với biến môi trường đã cấp riêng, không ghi URL, mật khẩu, webhook hay token vào lệnh, GitHub hoặc nhật ký. `DATABASE_URL`, `REDIS_URL`, `WINGS_ANALYTICS_SALT`, `WINGS_ALERT_SLACK_WEBHOOK` và `WINGS_ALERT_TELEGRAM_TOKEN` cũng nhận dạng `<TÊN>_FILE` như các bí mật khác của host (bắt buộc khi `WINGS_REALM_SECRETS=file`), áp dụng cho `host.mjs`, `ops.mjs`, `analytics.mjs` và `dr.mjs status`.

### Công tắc ngắt từng tính năng (`killswitch.mjs`, `ops.mjs`)

Luôn bật, không cần cờ. Trạng thái nằm trong hash Redis `wings:<realm>:kill`, mỗi thay đổi được phát qua kênh Redis nên host chính áp dụng dưới 1 giây (kiểm thử đo trên loopback), và host tự đọc lại mỗi 5 giây nếu lỡ tin. Nếu Redis tạm mất, host giữ trạng thái đã biết, không tự mở lại.

```powershell
$env:WINGS_OPERATOR = 'Tên người trực'
node ops.mjs status home
node ops.mjs pause home breeding "Lỗi nhận trứng lặp ở bản 1.2.0"
node ops.mjs resume home breeding "Đã vá ở 1.2.1, kiểm lại ledger"
```

- Tính năng hiện có: `breeding` (Hang Lai Tạo), `hatchery`, `crafting`, `gear`, `mail`, `quests`, `pve`, `expeditions`, `survival`, `research` (lệnh đảo) và `rally` (Tập kết), `beacon` (Hải đăng), `duel`, `chat`, `alliance`, `tickets` (social). Cửa hàng Sự kiện và Quà Liên minh chưa tồn tại; module mới phải tự đăng ký trong `FEATURES` trước khi phát hành.
- Lệnh đảo bị tắt nhận `FEATURE_LOCKED` (mã có sẵn trong error catalog, không side effect, vẫn tiêu sequence như mọi lệnh bị từ chối). Lệnh social bị tắt nhận thông báo "Tính năng này đang tạm bảo trì". Phần còn lại của đảo, bản đồ và kết nối vẫn chạy. Mã riêng `FEATURE_PAUSED` cần quyết định sửa error catalog đã khóa, chưa làm.
- Chỉ chặn **thao tác mới**. Timer đã chạy (ví dụ một lượt lai đang ấp) vẫn kết toán theo quy tắc hiện hành. Nếu lỗi nằm trong chính phần kết toán, dùng bảo trì toàn realm.
- Mỗi lần đổi được ghi trước vào `wings_ops_audit` (người, lý do, thời điểm). Trigger PostgreSQL từ chối UPDATE, DELETE và TRUNCATE trên bảng này. Đây chưa phải Maker–Checker hay phân quyền GM; phần đó do luồng bảo mật phụ trách.

### Cảnh báo dị thường kinh tế (`economy.mjs`, `alerts.mjs`)

Bật bằng `WINGS_REALM_ECONOMY=1` trên host chính và standby. Worker C# thêm khối `economy` chỉ dành cho host vào projection (số dư theo loại, số trứng theo độ hiếm kể cả trứng đang ấp, số rồng sở hữu, tổng vật phẩm), không gửi cho người chơi khác. Host so với lần quan sát trước của từng tài khoản (mốc lưu trong `wings_economy_marks`, nên phần sản lượng offline cũng được tính khi mở lại), cộng dồn trong RAM rồi mỗi 30 giây ghi một dòng cho mỗi chỉ số vào `wings_economy_buckets` theo khung 5 phút. Không có truy vấn quét bảng hồ sơ.

Sau khi mỗi khung đóng, sentinel áp hai luật:

1. **Đột biến toàn realm:** lượng sinh ra lớn hơn `multiplier` (mặc định 4) × trung vị 12 khung trước và lớn hơn sàn của nhóm (mặc định: số dư 50.000, trứng 20, rồng 20, vật phẩm 500). Cần ít nhất 6 khung lịch sử.
2. **Trần mỗi tài khoản:** một tài khoản sinh quá 6 trứng hoặc 6 rồng trong 5 phút.

Ngưỡng là tham số vận hành để bắt lỗi khai thác, không phải định mức cân bằng; chỉnh bằng `WINGS_ECONOMY_RULES='{"multiplier":4,"floors":{"balance":50000},"perAccount":{"egg":6}}'`. Mỗi vi phạm được lưu một lần vào `wings_economy_flags` và gửi Slack (`WINGS_ALERT_SLACK_WEBHOOK`, chỉ nhận `hooks.slack.com`) và/hoặc Telegram (`WINGS_ALERT_TELEGRAM_TOKEN`, `WINGS_ALERT_TELEGRAM_CHAT`), kèm lệnh `ops.mjs pause` gợi ý. Tin cảnh báo không chứa UID; người trực xem chi tiết bằng `node inspect.mjs economy home`. Sentinel **không** tự tắt tính năng, rollback hay sửa tài sản.

### Luồng phân tích tách khỏi PostgreSQL (`events.mjs`, `analytics.mjs`)

Bật bằng `WINGS_REALM_ANALYTICS=1` cùng `WINGS_ANALYTICS_SALT` (64 ký tự hex, lưu trong kho bí mật). Host ghi sự kiện `session.open`, `session.close`, `island.command` (endpoint, trace id, thời gian từng chặng, tính năng bị tắt), `economy.delta`, `social.command` và `progress.hq` vào Redis Stream `wings:<realm>:events` (giới hạn ~1 triệu mục, `WINGS_ANALYTICS_STREAM_MAX`). Ghi không chờ, khi Redis chậm thì bỏ sự kiện thay vì làm chậm người chơi; `/healthz` báo số `emitted`/`dropped`. Người chơi chỉ xuất hiện dưới dạng mã giả HMAC của UID, không có tên, token, chat hay payload.

Repo hiện dùng Node + Redis, không có NATS JetStream hay server Go như đặc tả gốc; Redis Stream với consumer group làm đúng vai hàng đợi bền này. Một exporter cho mỗi realm:

```powershell
node analytics.mjs export home D:\wings-lake          # chạy liên tục
node analytics.mjs export home D:\wings-lake --once   # rút cạn rồi thoát (cron)
```

Tệp ra có dạng `realm=home/dt=2026-12-21/hour=13/part-….ndjson.gz`, chỉ xác nhận (XACK) sau khi đã fsync và đổi tên. Exporter chết giữa chừng thì lần sau nhận lại mục treo quá 60 giây, nên có thể trùng (at-least-once): lọc trùng theo cột `id`. DuckDB đọc trực tiếp:

```sql
SELECT endpoint, count(*), quantile_cont(total_ms, 0.95) AS p95_ms
FROM read_json_auto('D:/wings-lake/realm=home/*/*/*.ndjson.gz', hive_partitioning = true)
WHERE type = 'island.command' GROUP BY endpoint ORDER BY p95_ms DESC;
```

**Bức tường tiến độ.** Sự kiện `progress.hq` (`hq`, `from`) ghi lần đầu mỗi phiên thấy người chơi ở một cấp Nhà chính và mỗi lần lên cấp. Thời gian đạt từng cấp tính từ lần mở phiên đầu tiên trong kho, theo phân vị:

```sql
WITH e AS (SELECT * FROM read_json_auto('D:/wings-lake/realm=home/*/*/*.ndjson.gz', hive_partitioning = true)),
start AS (SELECT player, min(ts) AS t0 FROM e WHERE type = 'session.open' GROUP BY player),
reach AS (SELECT player, hq, min(ts) AS t FROM e WHERE type = 'progress.hq' GROUP BY player, hq)
SELECT hq, count(*) AS players,
  quantile_cont((t - t0) / 3600000.0, 0.5) AS p50_hours,
  quantile_cont((t - t0) / 3600000.0, 0.9) AS p90_hours
FROM reach JOIN start USING (player) GROUP BY hq ORDER BY hq;
```

Chỉ tính người chơi có `session.open` đầu tiên nằm trong kho (người cũ hơn sẽ bị tính thiếu). Chưa đo được loại tài nguyên gây tắc: lệnh bị từ chối mới chỉ có cờ `error`, chưa có mã lỗi và tài nguyên thiếu (backlog đợt 8).

Đồng bộ thư mục lên Cloudflare R2/S3 bằng công cụ object storage của bạn; ClickHouse đọc cùng layout qua hàm `s3()`. Chưa có chính sách giữ dữ liệu: phải chốt thời hạn xóa và cơ sở pháp lý trước khi đo người chơi bên ngoài.

### Truy vết từng lệnh đảo (`trace.mjs`)

Mỗi lệnh đảo có trace id W3C và bốn span con: `worker.compute` (worker C# tính lệnh), `pg.commit` (ghi PostgreSQL), `realm.publish` (cập nhật social) và `client.send`. Đặt `OTEL_EXPORTER_OTLP_ENDPOINT=http://127.0.0.1:4318` để gửi OTLP/HTTP JSON tới OpenTelemetry Collector, Jaeger hoặc Tempo trên mạng riêng. Không cần collector thì host vẫn ghi một dòng `slow island command` kèm trace id cho lệnh vượt `WINGS_TRACE_SLOW_MS` (mặc định 1000 ms). Span không chứa token, UID hay payload.

Chặng mạng di động và client Unity chưa có trong trace: wire đảo hiện là giao thức nhị phân riêng đã freeze, thêm trace id từ client cần đổi wire có version.

### Phục hồi thảm họa: RPO/RTO và diễn tập (`dr.mjs`)

Compose cục bộ giờ bật `wal_level=replica`, `archive_mode=on` và `archive_timeout=60`, sao WAL vào volume `wal_archive`. Với dữ liệu đã có, chạy `node local.mjs stop` rồi `node local.mjs up` để áp cấu hình mới; volume dữ liệu được giữ nguyên.

- **RPO dưới 1 phút:** `archive_timeout=60` buộc đóng segment ít nhất mỗi phút. `DATABASE_URL=... node dr.mjs status --max-rpo 60` đọc `pg_stat_archiver`, thoát mã 2 nếu archive tắt, đang lỗi, segment cuối cũ hơn RPO hoặc `archive_timeout` lớn hơn RPO. Gắn lệnh này vào cron/giám sát.
- **Bản sao vật lý:** `node local.mjs basebackup` tạo `base-<thời điểm>.tar` (không kèm WAL), `node local.mjs wal <thư mục mới>` chép các segment đã archive ra ngoài container. Volume archive nằm cùng ổ đĩa, **không** phải bản sao khác vùng.
- **RTO dưới 30 phút:** trên máy staging Linux có binary PostgreSQL cùng major với production (`PG_BIN` trỏ tới thư mục bin), giải nén base backup rồi chạy `node dr.mjs drill --base <thư mục base> --wal <thư mục wal> [--target 2026-12-21T13:00:00Z] [--max-rto 1800]`. Lệnh sao chép base sang cụm tạm chỉ có Unix socket, không mở cổng TCP, phát lại WAL tới thời điểm chọn, promote, đếm hồ sơ theo realm, đo thời gian rồi xóa cụm tạm; không đụng bản sao gốc. Thoát mã 2 nếu vượt RTO. Đặt `DRILL_PGUSER=wings` khi superuser của cụm là `wings` (như compose).
- CI chạy một bài diễn tập thật: cụm PostgreSQL tạm có archive, base backup, ghi thêm, khôi phục đúng tới mốc thời gian (15 hồ sơ, không lấy 100 hồ sơ ghi sau mốc) và tới cuối archive (115 hồ sơ).

Còn thiếu trước khi vận hành thật: đẩy WAL và base backup sang vùng địa lý khác (ví dụ WAL-G hoặc pgBackRest tới R2/S3 có mã hóa, object lock và quyền chỉ ghi), Terraform/Ansible dựng lại hạ tầng (repo chưa có hạ tầng production nào), lịch diễn tập mỗi quý trên staging có ghi biên bản RPO/RTO đo được, và replica PostgreSQL/Redis cho failover. Redis không phải nguồn sự thật: mất Redis chỉ mất trạng thái công tắc đang bật (phải bật lại theo `wings_ops_audit`) và sự kiện phân tích chưa xuất.

## Khóa Redis và cầu chì dịch vụ ngoài (21/12/2026)

**Khóa Redis theo hash tag.** Mọi khóa của một vương quốc dựng bằng `realmKey()` trong `redis-keys.mjs`, dạng `wings:{home}:kill`, `wings:{home}:events`. Redis Cluster chỉ băm phần trong ngoặc nhọn, nên mọi khóa của một vương quốc nằm chung một slot. Lệnh nhiều khóa, `MULTI` hay script Lua trên cùng vương quốc vẫn chạy khi chuyển từ một nút sang cluster, thay vì báo `CROSSSLOT`. Không tự nối chuỗi realm id vào khóa. Script chạm khóa của hai vương quốc khác nhau là sai thiết kế. Khi khởi động, host và `ops.mjs` đổi tên một lần các khóa dạng cũ `wings:home:kill` và `wings:home:events` sang dạng mới, để tính năng đang tạm dừng không tự chạy lại sau khi nâng cấp. Nhóm consumer của stream vẫn giữ nguyên.

**Cầu chì ngắt mạch.** Mọi lệnh gọi ra ngoài đã có `AbortSignal.timeout` 4 đến 5 giây. Thêm vào đó, `breaker.mjs` mở cầu chì sau nhiều lần lỗi liên tiếp và trả lỗi ngay, không chờ hết thời gian chờ, rồi sau một khoảng nghỉ cho đúng một yêu cầu thử đi qua.

| Dịch vụ | Mở sau | Nghỉ | Khi mở |
|---|---|---|---|
| Play Integrity | 5 lỗi liên tiếp (5xx, 401, 403, 429, timeout). Lỗi 400 của một token hỏng không tính. | 30 giây | Xác thực thiết bị thất bại ngay, giữ chặn (fail closed) như khi Google trả lỗi. |
| Mỗi kênh cảnh báo (Slack, Telegram) | 3 lỗi liên tiếp | 60 giây | Bỏ qua kênh đó; kênh còn lại vẫn gửi; dòng log cục bộ luôn được ghi. |

Log `circuit open` và `circuit closed` có tên dịch vụ, không có UID. Dịch vụ ngoài thêm sau này (biên nhận thanh toán, push, dịch tự động) phải đi qua `createBreaker` cùng timeout riêng.

## Chia bảng chat và nhật ký liên minh theo ngày (21/12/2026)

`wings_messages` và `wings_guild_log` là bảng chia partition theo ngày UTC (`partitions.mjs`). Mỗi phút, sau lượt dọn dữ liệu, host tạo sẵn partition cho hôm nay và 3 ngày tới, rồi `DROP` nguyên các ngày đã quá 30 ngày. Không còn `DELETE` từng dòng trên hai bảng này, nên không sinh rác cần VACUUM và không làm nghẽn I/O khi bảng lớn. Mỗi bảng có một partition `_default` để đỡ các dòng nằm ngoài các ngày đã tạo. Chỉ partition này còn được dọn bằng `DELETE` theo lô 1000 dòng.

Lượt bảo trì chạy trong giao dịch riêng với `lock_timeout` 2 giây. Nếu chat đang giữ khóa, lượt đó bỏ qua và thử lại một phút sau. Câu đọc vẫn lọc `> now() - 30 ngày`, nên một ngày bị DROP chậm không bao giờ hiện ra cho người chơi.

Nâng cấp: lần đầu host mới khởi động trên database cũ, bảng thường được đổi tên thành `_unpartitioned`, dữ liệu còn trong hạn được chép sang bảng partition, rồi bảng cũ bị xóa. Tất cả nằm trong một giao dịch, dưới khóa advisory khởi tạo liên minh. Nên sao lưu trước khi nâng cấp như mọi lần đổi schema. Khi có kho lưu trữ lạnh (R2 hoặc Storage), xuất partition ra tệp nén trước khi `DROP` theo [CH04](../../Docs/GDD-2.0/08-Chat/CH04-Backend.md).

## Khởi động không khóa bảng, nhịp kết nối di động (21/12/2026)

Mọi realm dùng chung một PostgreSQL. Trước đây mỗi lần host khởi động lại đều chạy lại `CREATE INDEX IF NOT EXISTS` và `ALTER TABLE ... ADD COLUMN IF NOT EXISTS`. Hai lệnh này vẫn xin khóa bảng dù không có gì để làm. Nếu có một giao dịch ghi đang chạy, lệnh DDL phải xếp hàng chờ khóa, và mọi lệnh đọc/ghi đến sau nó trên cùng bảng (chat của mọi realm) phải chờ theo, tới 8 giây.

- `schema.mjs`: DDL lúc khởi động chạy qua `applySchema` và `schemaTransaction`. Bảng, index hay cột nào đã có thì bỏ qua lệnh đó trước khi xin khóa. Vì vậy một schema đã cập nhật khởi động mà không lấy khóa bảng nào. Lệnh nào còn phải chạy thì đặt `lock_timeout` 2 giây. Nếu không lấy được khóa, cả giao dịch rollback rồi thử lại tối đa 8 lần, có giãn cách. Khóa advisory giữa các host vẫn được lấy trước khi `lock_timeout` có hiệu lực.
- Index mới trên bảng đã có dữ liệu: dùng `createIndexConcurrently(pool, name, 'ON bảng (cột)')`, chạy ngoài giao dịch. Hàm này tự xóa rồi dựng lại index INVALID do lần build trước bị hỏng. Không dùng được cho bảng cha có partition. Muốn đổi cột thì theo expand/contract: thêm cột nullable trước, backfill theo lô, ràng buộc ở bước sau.
- `pg_repack`: chưa cần. Chat và nhật ký liên minh đã chia partition theo ngày. Khi một bảng khác vượt vài GB, đo bloat trước rồi chạy ngoài giờ cao điểm.
- Timer kinh tế chạy bằng `everyExclusive` (`keepalive.mjs`). Nếu lượt trước chưa xong thì lượt sau bị bỏ qua, không chạy chồng; khi dừng host, timer chờ lượt đang chạy xong. Các lượt dọn liên minh và hỗ trợ vốn đã có cờ tương tự. Mỗi realm là một process khởi động vào thời điểm riêng, nên nhịp của các realm tự lệch pha nhau.
- Nhịp kết nối: socket đảo (Colyseus) ping mỗi 25 giây qua `WINGS_PING_SECONDS` (10–55), thay cho mặc định 3 giây của `@colyseus/ws-transport`. Nếu mất 2 ping liền thì đóng kết nối. Worker đẩy snapshot khi rảnh mỗi 20 giây (`RoomWorker.cs`). Watchdog của host là 30 giây, của client 35 giây. Socket social ping 20 giây. Cả hai socket đều tắt `permessage-deflate`. Thử trên 4G/5G thật theo [ANDROID-TRIAL-LQA](../../Client/tools/ANDROID-TRIAL-LQA.md).

## Khe sao chép WAL, lệnh xã hội nặng và mạng nội bộ (21/12/2026)

- **Khe sao chép (replication slot).** Read replica hoặc luồng CDC sang kho phân tích giữ một khe trên PostgreSQL chính. Nếu bên nhận đứng yên vài giờ, máy chính phải giữ lại toàn bộ WAL chưa được xác nhận cho tới khi đầy đĩa và mọi realm cùng sập. Compose cục bộ đặt `max_slot_wal_keep_size=4GB`: vượt mức này PostgreSQL bỏ khe (`wal_status = lost`) thay vì làm đầy đĩa; bên nhận phải dựng lại từ base backup. Production đặt mức này nhỏ hơn khoảng 25% dung lượng trống của ổ WAL. `node dr.mjs status` nay kiểm thêm `pg_replication_slots` và thoát mã 2 khi chưa đặt trần (`SLOT_WAL_UNBOUNDED`), khi khe đã mất (`SLOT_LOST`) hoặc sắp mất (`SLOT_UNRESERVED`), hay khi khe không hoạt động giữ quá 2 GB (`SLOT_INACTIVE_RETAINING`). Hiện repo chưa tạo khe nào.
- **Cảnh báo dung lượng đĩa 70% và 80%.** Đặt ở hệ giám sát máy chủ (node_exporter hoặc agent của nhà cung cấp), không trong host Node, vì PostgreSQL không tự báo dung lượng ổ. Mức 70% báo kênh vận hành, 80% báo khẩn kèm lệnh `node dr.mjs status`. Chưa làm vì repo chưa có hạ tầng production.
- **Lệnh xã hội nặng.** Mọi lệnh trên socket xã hội đã dùng chung xô 10 lệnh, nạp 4 lệnh mỗi giây. Lệnh ghi thành viên, quản trị, báo cáo, phiếu hỗ trợ (`heavyOps` trong `social.mjs`) rút thêm từ xô thứ hai theo tài khoản: 6 lệnh, nạp 6 lệnh mỗi phút, không hồi lại khi kết nối lại. Vượt mức thì trả lỗi "thao tác quá nhanh" và giữ socket. `/healthz` có thêm bộ đếm `throttled`. Chat giữ giới hạn riêng trong `alliance.mjs`. Cổng đảo (Colyseus) đã có xô toàn cục 50/25 cho ghép phòng, và mỗi phòng chỉ xử lý một lệnh mỗi lần.
- **Mạng nội bộ.** Xem [SECURITY.md](SECURITY.md) §1: host, PostgreSQL và Redis chỉ nghe `127.0.0.1`, không có route HTTP quản trị. Phần mTLS giữa các dịch vụ và lớp xác thực danh tính cho công cụ vận hành nằm trong [RISK-BATCH-5-BACKLOG](../../Docs/GDD-2.0/05-Production/RISK-BATCH-5-BACKLOG.md).
## Tái hiện trận đấu và điểm nối dự phòng (21/12/2026)

- **Lưu input trận 72 giờ.** Mỗi trận PvE (`UI_pve_resolve`, sau này `battle.resolve`) và mỗi trận giao hữu ghi một dòng vào `wings_battle_inputs`. PvE: worker C# viết `battle-input.bin` gồm đảo đúng như engine thấy (đã quyết toán tới giờ trận), lệnh gốc và giờ trận; seed là request id, luật đóng gói trong bản server. Giao hữu: hai đội, match id, `duel-v1`. Mỗi dòng có SHA-256 của kết quả để biết tái hiện có khớp không. Tối đa 4 MiB một dòng; lỗi ghi không làm hỏng lệnh của người chơi. `WINGS_BATTLE_INPUT_HOURS` (mặc định 72, tối đa 168, `0` tắt). Dọn mỗi giờ theo lô 1000 dòng. Đặt `WINGS_BUILD` (ví dụ commit SHA) để biết input thuộc bản nào: input PvE chỉ tái hiện đúng trên đúng bản đó.
- **Tái hiện:** `DATABASE_URL=... WINGS_ISLAND_SERVER=/abs/WingsToLight.IslandServer node replay-battle.mjs <input_id>` in `MATCH` hoặc `MISMATCH` (exit 0/3). Để debug từng nhịp: `--export /abs/in.bin` rồi chạy `WingsToLight.IslandServer --replay-battle /abs/in.bin` trong debugger. Dữ liệu này là dữ liệu vận hành, chỉ người có quyền DB đọc, không gửi cho client.
- **Điểm nối dự phòng của client:** `WINGS_REALTIME_URL` nhận tối đa 4 origin cách nhau bằng dấu phẩy, ví dụ `https://realm.example/,https://realm-v4.example/`. Mỗi origin có 5 giây để trả lời matchmaking; chỉ lỗi trước khi có phản hồi HTTP (DNS, định tuyến, TLS, treo kết nối) mới chuyển sang origin kế, nên một đảo không bao giờ giữ hai ghế. Origin chạy được lần trước được thử trước. Cấu hình DNS: tên chính có A và AAAA, tên dự phòng **chỉ có bản ghi A** (IPv4) để né tuyến IPv6 hỏng của nhà mạng; TTL 60 giây cho cả hai. Android chưa có transport mạng (chờ provider được duyệt), khi có thì dùng cùng `EndpointList`.

## Mời bạn vào đúng Vương quốc (thử nghiệm)

Tắt mặc định. Bật bằng `WINGS_REALM_INVITES=1` trên host realm kín. Thiết kế đầy đủ ở [STOREFRONT-CPP-CSL §3](../../Docs/GDD-2.0/04-Business-LiveOps/STOREFRONT-CPP-CSL.md).

- Người chơi từ Nhà chính cấp 3 gửi op `invite` (`{"op":"invite","id":"<32 hex>"}`) trên social socket. State trả `invites.active` (mã chưa dùng của chính họ, tối đa 5) và `invites.joined` (số bạn đã vào), cùng `inviteReceipt` cho lệnh vừa gửi. Giới hạn 5 mã chưa dùng, 10 mã mỗi 24 giờ, hạn 7 ngày. Gửi lại cùng `id` nhận lại cùng mã.
- Mã có dạng `<WINGS_REALM_ID>.<26 ký tự base32>`. Mã của realm khác bị từ chối trước khi chạm DB.
- Cấp tài khoản cho người được mời, ghi kết quả vào tệp riêng như `--provision` thường:

  ```sh
  node host.mjs --provision --invite s1.abcdefghijklmnopqrstuvwxyz [đường-dẫn/island.sav] > private/new-account.json
  ```

  Kết quả có thêm `inviter`. Tạo tài khoản, đánh dấu mã đã dùng và ghi `wings_referrals` (kèm `neighbor_of`) nằm trong cùng một giao dịch. Mã sai, hết hạn, đã dùng hoặc thuộc realm khác thì lệnh thất bại và không có tài khoản nào được tạo.
- Không có phần thưởng mời, không lộ UID người được mời cho người mời. `neighbor_of` chỉ được ghi lại, vì chưa có bản đồ đặt đảo chung (D15, P2).
- Mã chưa dùng hết hạn quá 30 ngày được xóa theo lô mỗi giờ. Quan hệ mời giữ cùng hồ sơ.
- Kiểm thử: `test/invites.test.mjs` (cần `WINGS_TEST_DATABASE_URL`) thử cấp đồng thời cùng request ID, giới hạn, đổi mã một lần, mã hết hạn, realm khác và fence cũ.

## Nhà cung cấp ngoài (adapter)

Máy chủ gọi dịch vụ ngoài qua `Backend/Realm/providers/` ([ADR 0012](../../Docs/adr/0012-dich-vu-ngoai-sau-adapter.md)). Mặc định không cần cấu hình: `WINGS_PROVIDER_IDENTITY=local`, `WINGS_PROVIDER_PUSH=none`, `WINGS_PROVIDER_TRANSLATE=none`. Khi có nhà cung cấp mới, đặt chuỗi theo thứ tự ưu tiên, ví dụ `WINGS_PROVIDER_PUSH=moi,none`, cho cả máy chủ chính và dự phòng rồi khởi động lại. Tên lạ làm máy chủ dừng khi khởi động. Có thể chỉnh `WINGS_PROVIDER_<CỔNG>_TIMEOUT_MS` (100–30000), `WINGS_PROVIDER_FAILURES` (mặc định 3) và `WINGS_PROVIDER_COOLDOWN_MS` (mặc định 30000). Log chỉ ghi tên cổng, adapter và sự kiện `open` hoặc `fallback`, không ghi nội dung lỗi.
