# Kiểm thử Unity trên Windows và lấy log

## Chạy tự động

Máy cần Git, Node 22+ trong PATH và Unity **6000.6.10f1** đã mở được qua Hub. Lưu scene rồi đóng Editor đang mở chính project này. Bộ test tự dựng mock/demo của nó; không cần backend hoặc descriptor.

Với checkout `B:\Dravio\Dravio`, chạy một lệnh PowerShell:

```powershell
powershell -NoProfile -File 'B:\Dravio\Dravio\Client\tools\run-unity-validation.ps1' -UnityPath 'B:\Dravio\6000.6.10f1\Editor\Unity.exe'
```

Lệnh trên dùng đường dẫn Unity đã xác nhận trên máy Windows của dự án. Nếu cài ở vị trí khác, thay giá trị `-UnityPath` bằng đường dẫn `Unity.exe` thực tế; có thể bỏ tham số này nếu dùng thư mục mặc định của Unity Hub. Có thể thêm `-OutputRoot 'B:\Dravio\Dravio-evidence'`; thư mục output phải nằm ngoài repository, kể cả khi đi qua junction/symlink. Nếu PowerShell chặn script theo execution policy, giữ nguyên chính sách và gửi lỗi để chọn cách chạy phù hợp với máy.

Runner xác nhận phiên bản bằng `Unity.exe -version`, rồi chạy lần lượt:

| Lượt | Phạm vi | Loại bằng chứng |
|---|---|---|
| `editmode` | Assembly `Dravio.Tests.EditMode` | Compile và logic trong Unity Editor |
| `startup` | `AuthoritativeStartupSmokeTests` | PlayMode với checkpoint mock; không HTTP thật |
| `gameplay` | PlayMode category `Gameplay`: `DemoBreedingTests`, `AuthoritativeCanvasTests`, `IslandBuilderMotionTests`, `IslandDragonMotionTests`, `UiDisplayCameraTests` và các case được chọn của `UiShellTests` | HUD dùng chung ở Demo/local, chip số dư và điều hướng qua raycast; Canvas với checkpoint mock; camera Display 0 qua boot/màn toàn màn hình; chạm chọn mẫu, nhập và xác nhận tên thủ lĩnh; hiệu ứng và input/raycast hộp thoại trên demo |
| `lqa` | PlayMode category `LQA` | Đo layout demo VI/EN 100–200%; không thay native/device LQA |

`gameplay` chọn category riêng; không chạy toàn bộ `UiShellTests` rồi lặp lại ma trận LQA. Plan ghi danh sách `required_cases` với tên đầy đủ của từng case startup/gameplay/LQA. Mỗi case phải xuất hiện **đúng một lần**, trong đúng assembly và PASS; chỉ một vài case của category được phát hiện không đủ để nghiệm thu. Khi thêm/đổi tên test, cập nhật danh sách bắt buộc trong planner; kiểm thử Node đối chiếu tên và category từ source để phát hiện lệch danh sách trước khi chạy Editor.

Planner hiện yêu cầu 78 case Gameplay. Hai case đảo cá nhân kiểm tra mở công việc dở dang, đổi rồng, trở về cùng đảo và chặn lối tắt thử nghiệm. Sáu case Demo kiểm tra chọn cặp, xác nhận khi dữ liệu thay đổi, tua đến hạn, chọn đúng trứng, nuôi rồng, học và trang bị kỹ năng, vào trận cùng bố mẹ và xem lại kết quả. Tám case trên đảo local kiểm tra so sánh cặp, chăm sóc, đường đến PvE, nhiệm vụ hoặc nhà ấp, đồng bộ tuổi, giữ đội hình và chọn ô thay thế khi đội đầy. Các case mới cần chạy trong Unity Editor.

Bảy case trong `AuthoritativeHatcheryTests.cs` kiểm tra ấp trứng nhận từ màn thắng, bỏ qua bản phát lại đang tải, trở lại tổ, đưa rồng non đến màn cho ăn, chọn trứng khi đàn đã đầy, chặn lệnh cũ, bỏ qua cảnh nở, đối chiếu rồng bảo tồn với đúng lượt ấp, xác nhận phiên mới và đưa rồng đủ tuổi vào đội hai thành viên. Năm case PvE trong `AuthoritativeIslandBattleTests.cs` kiểm tra chọn đội từ đảo, chặn lệnh trùng hoặc hết hiệu lực, phát lại trận trên sân 3D, nhận thưởng đúng một lần, giảm chuyển động, từ chối bản ghi của trận khác, bỏ qua khi tải chậm và kiểm tra lại lệnh đang chờ. Dữ liệu và phản hồi được mô phỏng tại ranh giới transport.

Ba case giao rồng thu hoạch kiểm tra lấy hàng ở kho đầy, chọn trực tiếp trên đảo, chất hàng sau khi máy chủ xác nhận, gọi về và dừng khi dữ liệu đảo thay đổi. Ba case trong `AuthoritativeHarvestAllTests.cs` kiểm tra thứ tự thẻ thu hoạch, bấm lặp, nhận gộp tài nguyên, thay đổi phiên bản dữ liệu và khả năng hỗ trợ của máy chủ. Năm case khác kiểm tra thẻ xây dựng và đường dẫn đến công việc, khẩu phần khi có thức ăn giữ chỗ, lưới thưởng nhiều món và cảnh quan khi giảm chuyển động. Các case trước kiểm tra điều hướng từ nhiệm vụ, cập nhật thẻ theo dõi, xem trước vị trí xây, điều chỉnh từng ô và phản ứng mừng thu hoạch của rồng. Ba case trong `AuthoritativeDragonWorkTests.cs` kiểm tra hành trình xem thử, trả camera, hủy khi đọc dữ liệu mới, thu hoạch riêng và mở chăm sóc cho rồng đói. Danh sách vẫn có `Canvas_shared_hud_routes_verified_panels_without_demo_state` và `Hud_uses_semantic_icons_and_preserves_navigation`. Ma trận Canvas đo caption thật của nút tròn, số dư trên chip và toàn cây HUD, đồng thời giữ kiểm pending, checkpoint cũ, hộp xác nhận và Back. Các ZIP 19 case Gameplay ở phần lịch sử chưa xác nhận những thay đổi này trong Unity.

Không dùng `-quit`, `-nographics` hay `-runSynchronously`. Mỗi lượt có một Editor process riêng. Chỉ môi trường của process con được bỏ `DRAVIO_EDITOR_CONNECTION`/`DRAVIO_EDITOR_MODE`; môi trường terminal của bạn giữ nguyên. Runner không đọc descriptor, vault hoặc credential, không đóng Editor đang mở và không xóa lock. Nếu quá 30 phút/lượt, runner ghi PID và dừng các lượt sau; process đang chạy được để nguyên để bạn kiểm tra.

Trước khi xác nhận phiên bản và trước mỗi suite, runner kiểm tra `Client\Temp\UnityLockfile` bằng cách thử mở tệp hiện có với quyền độc quyền rồi đóng ngay. Tệp không tồn tại hoặc mở độc quyền được thì cho phép tiếp tục; runner không tạo, sửa nội dung hoặc xóa tệp khóa. Tệp đang bị giữ hoặc lỗi quyền truy cập/I/O làm lượt chạy dừng và ghi chẩn đoán trong `manifest.json`. Tệp còn tồn tại sau khi một Editor process đã thoát không còn là lý do duy nhất để chặn suite kế tiếp. Đây là quan sát tại thời điểm kiểm tra; Unity vẫn tự kiểm soát khóa khi khởi động, nên giữ project đóng trong toàn bộ lượt chạy.

## Gửi kết quả

Console in `Result`, đường `manifest.json` và **Evidence ZIP** khi đóng gói thành công. Mặc định chúng nằm trong `B:\Dravio\Dravio-evidence\unity-<UTC>-<commit>-<id>` và ZIP cùng tên bên cạnh.

- `plan.json` ghi checkout SHA, trạng thái có sửa local, phiên bản project/framework và các tham số test.
- `manifest.json` ghi phiên bản Unity thực tế, thời gian UTC, PID, exit code, số test, `planned_suites`, trạng thái từng lượt, kết quả kiểm tra khóa và kết quả đóng gói `archive`. Mục `results.required_cases` ghi số lần tìm thấy và PASS của từng case bắt buộc; vì vậy có thể phân biệt thiếu discovery với test đã chạy nhưng bị lỗi/bỏ qua. HTTP manual, DPAPI, Android và native LQA vẫn là `not_run`.
- `test_framework_version` giữ nghĩa cũ là bản khai báo trong `Client/Packages/manifest.json`, được chỉ rõ bằng `test_framework_version_source`. Mục `package_versions` ghi riêng bản khai báo và `resolved_from_lock` của Test Framework/uGUI, nguồn tệp và `lock_status`. Đây là snapshot **trước khi gọi Unity**; phiên bản thực tế Unity đăng ký phải đối chiếu trong log. Lock thiếu/không đọc được/không hợp lệ được ghi rõ, không tự thành kết quả package runtime hoặc một gate chạy mới.
- Mỗi lượt có log Unity, stdout/stderr và NUnit XML. Chỉ PASS khi exit code 0, XML đúng assembly và đủ mọi case bắt buộc, có test thực thi và không failed/skipped/inconclusive. XML thiếu hoặc không parse được là chưa hoàn tất, không phải PASS.

Exit code runner: `0` = đủ **bốn lượt trong plan** PASS và ZIP hoàn tất; `1` = có test không đạt; `2` = bị chặn/chưa hoàn tất, kể cả ZIP lỗi. Đếm đủ số lượt chưa đủ: runner đối chiếu đúng ID của từng suite, không cho suite lặp hoặc suite ngoài plan thay thế lượt còn thiếu. Nếu đóng gói lỗi, `archive.status` là `failed`, các log/XML và kết quả từng suite vẫn còn trong thư mục output; gửi `manifest.json` cùng log liên quan, không dùng ZIP dở dang. Nếu ZIP đã hoàn tất thì gửi ZIP; không sửa XML hoặc bỏ các test lỗi để đổi kết quả. ZIP chỉ lấy các tên log/XML/manifest do runner tạo, không gom cả project. Xem lại log trước khi gửi; không thêm descriptor, vault, token hoặc credential.

Các trường mới bổ sung vào format 1. Reader vẫn hiểu `required_case` đơn của plan cũ, gồm prefix startup; plan mới luôn có danh sách exact. ZIP lịch sử ba suite bên dưới giữ nguyên ý nghĩa tại commit đã chạy; chúng không chứng minh suite `gameplay` mới đã PASS. Kết quả Canvas đã thực thi trong Unity được ghi riêng theo từng lượt Windows; kiểm thử planner/PowerShell trong CI không phải bằng chứng runtime.

## Windows PASS camera và tạo thủ lĩnh trên `7132be48`, ngày 15/12/2026

Ảnh màn `leader_create` sau lượt 315 PASS trên `04f23aa3` cho thấy cảnh báo **Display 1 / No cameras rendering**, đồng thời ô tên nằm dưới vùng đang nhìn thấy. Màn demo dùng Canvas overlay nhưng tắt camera đảo khi mở toàn màn hình; bố cục cũ luôn xếp cột tên sau hai thẻ mẫu. Hai case `Full_screen_suspends_island_without_losing_synced_models` và `Leader_create_requires_model_and_name` trước đó chưa thuộc category được runner chọn. Ma trận tràn chữ không kiểm tra camera của Game display hoặc việc bước nhập tên có hiện ngay sau khi chọn mẫu.

Bản sửa thêm camera nền thuộc owner của UI, không mang tag `MainCamera`, không vẽ đối tượng cảnh và nhường lại đầu ra khi camera cảnh hoạt động. Camera render vào texture preview không được tính là đầu ra Display 0. Cả demo và local boot/diagnostics trước khi có đảo đều dùng helper này. Màn tạo thủ lĩnh đặt biểu mẫu cạnh hai thẻ khi đủ chiều rộng; khi hẹp vẫn cuộn được và chọn mẫu đưa ô tên vào vùng nhìn thấy mà không tự mở bàn phím.

ZIP `unity-2026-12-15T15-53-37-154Z-7132be48-16cebb4f-8064-4a9e-935c-889945eb7825.zip` có 20 entry, đã kiểm CRC; SHA-256: `c4a27e0c2daa7ca9eff91a83cbf2a018a1522bb0110176d02294d779915e92ff`. Lượt chạy từ `2026-12-15T15:53:37.5891358Z` đến `2026-12-15T15:55:59.1982400Z` (**22:53–22:55 giờ Việt Nam**). Manifest và plan cùng ghi commit `7132be48647dd4a9d74a7e2014d8ed5d0f619601`, `dirty_at_start: true`. ZIP không kèm danh sách/diff thay đổi local, nên kết quả thuộc working checkout Windows đã chạy; chưa xác nhận tree sạch của commit.

Môi trường: Unity **6000.6.10f1**, Windows 11, PowerShell **5.1.26100.9818**. Cả bốn log đăng ký uGUI **2.6.0** và Test Framework **1.8.0**, ghi hoàn tất test và thoát với code **0**; các tệp stderr rỗng. Đây là phiên bản thực tế được nạp, khác các bản khai báo 2.0.0/1.4.6 trong manifest package. Runner ghi `status: passed`, đóng gói thành công.

| Suite | Test thực thi | PASS | FAIL / skipped / inconclusive |
|---|---:|---:|---:|
| EditMode | 285 | 285 | 0 / 0 / 0 |
| Startup | 7 | 7 | 0 / 0 / 0 |
| Gameplay | 19 | 19 | 0 / 0 / 0 |
| LQA | 11 | 11 | 0 / 0 / 0 |
| **Tổng** | **322** | **322** | **0 / 0 / 0** |

Đã đọc trực tiếp bốn NUnit XML và đối chiếu plan với planner tại `7132be48`: **322 tên case duy nhất**, đúng assembly, không thiếu hoặc trùng case. Mỗi ca bắt buộc xuất hiện đúng một lần và PASS. Runner chọn **37 ca PlayMode** trong assembly có inventory 108 ca; EditMode chạy toàn assembly. Như lượt trước, `ProcModelTests.Export_obj_when_asked` có result Passed với reason “bỏ qua” do `Assert.Pass` khi thiếu biến `DRAVIO_WRITE_PROC_OBJ`; lượt này chưa chứng minh xuất OBJ.

- **Camera:** bốn ca `UiDisplayCameraTests` PASS, gồm đầu ra display khi chưa có world, bỏ qua RenderTexture preview, nhường/khôi phục camera và thu hồi đúng owner. `Full_screen_suspends_island_without_losing_synced_models` PASS với camera đảo/input tạm dừng nhưng camera nền vẫn xuất Display 0. `Canvas_boot_retry_requires_an_explicit_control` cũng PASS qua boot lỗi, Retry và trở lại camera đảo.
- **Tạo thủ lĩnh:** `Leader_create_requires_model_and_name` PASS qua raycast/pointer trên cùng, focus ô tên, tên sai có lỗi và chưa gửi lệnh, rồi receipt giữ đúng tên và mẫu đã chọn. Output ghi viewport thực **640 × 480 px**, text scale **100%**, UI scale **0,85**.
- **Bố cục rộng/hẹp:** `Leader_create_keeps_name_reachable_across_wide_and_narrow_layouts` PASS ở VI/EN, chữ 100% và 200%, với container logic **900 × 510** và **678 × 508**. Case kiểm form nhìn thấy, cuộn chọn lại mẫu và giữ dữ liệu khi đổi chiều rộng. Đây là thay kích thước container trong Editor, chưa phải chạy hai độ phân giải vật lý hoặc thiết bị.
- **Ma trận hiện hành:** P1 có đủ **350 tổ hợp duy nhất** (35 route × VI/EN × 100/125/150/175/200%); Canvas có đủ **10 tổ hợp** ngôn ngữ/cỡ chữ, không finding. Output ghi viewport **640 × 480**, safe area toàn khung, UI scale **0,85**.

**Phạm vi đạt:** các ca tự động Unity Editor được chọn, bao gồm regression camera và thao tác/bố cục tạo thủ lĩnh. ZIP không chứa ảnh màn hình mới hoặc lượt chơi thủ công. Các mục `manual_http_playtest`, `windows_dpapi_http`, `android_device`, `native_lqa` vẫn là `not_run`; bước nghiệm thu tiếp theo nằm trong [kịch bản server local](AUTHORITATIVE-LOCAL-PLAYTEST.md). Log còn cảnh báo CS0618 và UAC0020; kết quả mock không xác nhận việc nạp adapter và giao tiếp HTTP thật. Giữ nguyên các thay đổi local của `ProjectSettings`, ghi nhận chúng khi kiểm thử tiếp.

## Windows PASS trên `04f23aa3`, ngày 15/12/2026

ZIP `unity-2026-12-15T15-14-07-159Z-04f23aa3-8dae4ef1-ba15-4cad-9d9e-9319cca95009.zip` đã kiểm CRC; SHA-256: `57aade7b3ae93191e74e869c478ab019c103a343fd8726b48d21d051a989349d`. Lượt chạy từ `2026-12-15T15:14:07.6678883Z` đến `2026-12-15T15:16:07.9411919Z` (**22:14–22:16 giờ Việt Nam**). Manifest ghi commit `04f23aa3c100153a954fb6cb002f9a004e0626c3`, `dirty_at_start: true`; ZIP không kèm danh sách hoặc diff các thay đổi local. Đây là bằng chứng của checkout Windows đã chạy, chưa xác nhận tree sạch của commit.

Môi trường: Unity **6000.6.10f1**, Windows 11, PowerShell **5.1.26100.9818**. Log của cả bốn Editor process đăng ký uGUI **2.6.0**, Test Framework **1.8.0**, đều kết thúc với exit **0**. Manifest ghi `status: passed`, ZIP tạo thành công.

| Suite | Test thực thi | PASS | FAIL / skipped / inconclusive |
|---|---:|---:|---:|
| EditMode | 285 | 285 | 0 / 0 / 0 |
| Startup | 7 | 7 | 0 / 0 / 0 |
| Gameplay | 13 | 13 | 0 / 0 / 0 |
| LQA | 10 | 10 | 0 / 0 / 0 |
| **Tổng** | **315** | **315** | **0 / 0 / 0** |

Đã đọc trực tiếp cả bốn NUnit XML, đối chiếu assembly và tên case với planner tại `04f23aa3`: không có case trùng, thiếu hoặc mang trạng thái Skipped; mỗi case startup/gameplay/LQA bắt buộc xuất hiện đúng một lần và PASS. Kết quả không chỉ dựa vào trường tổng kết trong manifest. Ba suite PlayMode chọn **30 case** theo filter/category; không phải chạy toàn bộ assembly PlayMode.

Riêng `ProcModelTests.Export_obj_when_asked` được NUnit ghi Passed với lý do “bỏ qua”: test chủ động gọi `Assert.Pass` khi không có biến `DRAVIO_WRITE_PROC_OBJ`. Lượt này không chứng minh xuất tệp OBJ; điều đó không làm thay đổi các số đếm NUnit hoặc kết quả các case Canvas/LQA bắt buộc.

- Ba case từng lỗi trên `6d35f8b` đều PASS: lớp chặn/đổi phiên, ma trận Canvas VI/EN và ma trận tràn chữ P1. Case modal đã chạy qua phần takeover và các callback giữ từ frame trước; ma trận Canvas ghi đủ **Vi/En × 100/125/150/175/200%**, gồm hộp thưởng và focus.
- Ma trận P1 ghi đủ **350 tổ hợp** (35 route × 2 ngôn ngữ × 5 mức chữ) và không báo lỗi layout/touch. Case mới `Dragon_list_tabs_reflow_above_search_and_cards_at_large_text` cũng PASS, kiểm tab lớn, thay đổi chiều rộng, vùng chạm và tìm kiếm.
- Các log ma trận ghi viewport **640 × 480 px**, safe area toàn khung, UI scale **0,85**. Đây là một viewport Editor; phép đổi chiều rộng container trong test tab không phải bằng chứng chạy trên nhiều độ phân giải hoặc thiết bị.

**Phạm vi đạt:** các suite tự động Editor đã chọn, gồm startup/Canvas dùng checkpoint và transport mock, hiệu ứng receipt trên demo, cùng đo layout/touch. Bằng chứng này xác nhận các ca UI đã thực thi trong Unity trên máy Windows đó. Các mục `manual_http_playtest`, `windows_dpapi_http`, `android_device`, `native_lqa` trong manifest vẫn là **`not_run`**; chưa mở gate Android, runtime/production hoặc nội dung đang tắt.

Bước nghiệm thu còn lại cho đường local là [lượt chơi qua HTTP thật](AUTHORITATIVE-LOCAL-PLAYTEST.md), gồm tutorial, năm thao tác, khôi phục pending và ghi hình ở viewport thực tế. Giữ các thay đổi ProjectSettings local và ghi trạng thái Git của lượt đó; không đổi kết quả này thành checkout sạch khi chưa có bằng chứng đối chiếu.

## Bằng chứng Windows ngày 12/12/2026

Lượt chạy thực tế trên checkout sạch `f4660c7176108f2fac80af868975a1c318244095`, Unity **6000.6.10f1**, Windows PowerShell **5.1.26100.9818**, từ `2026-12-12T14:57:22.7998724Z` đến `2026-12-12T14:59:39.2309532Z` (21:57–21:59 giờ Việt Nam). Trường Test Framework **1.4.6** trong manifest của runner là bản khai báo của project, không phải xác nhận package thực tế đã nạp. Kết quả dưới đây được đối chiếu giữa manifest, NUnit XML và log Unity trong ZIP do người kiểm thử gửi; SHA-256 của ZIP: `fe4cac57b466c2f769d1e752ff72c28ada9b8982c216f78c6bbe9fd53ce5b437`.

| Lượt | Kết quả quan sát | Giới hạn |
|---|---|---|
| Xác nhận phiên bản | PASS, exit code 0 | Đúng executable và phiên bản yêu cầu |
| EditMode | **250/250 PASS**, không bỏ qua, exit code 0 | Assembly EditMode trong Unity Editor |
| Startup | **6/6 PASS**, không bỏ qua, exit code 0 | PlayMode với checkpoint mock |
| LQA | **1/1 FAIL**, exit code 2 | Lỗi trong `SetUp`, chưa chạy ma trận đo bố cục |
| Đóng gói | ZIP được tạo thành công | Manifest tổng thể vẫn là `failed` |

Lỗi đầu tiên là `MissingComponentException`: badge rồng chưa có `CanvasGroup` khi `IslandScene.LateUpdate()` đặt alpha. `UiRoot.Create()` dừng trước khi trả về, khiến `UiShellTests.TearDown()` phát sinh thêm `NullReferenceException` khi dọn root chưa được gán. Đây chưa phải kết quả tràn chữ hay kích thước vùng chạm.

Bản sửa khởi tạo và lưu `CanvasGroup` cùng badge, bổ sung kiểm thử vòng đời/che HUD của badge, và dọn được root khởi tạo dở trong teardown. **Cần chạy lại trên commit chứa bản sửa để xác nhận Unity runtime và toàn bộ LQA**; kết quả CI hoặc kiểm thử .NET không thay cho lượt chạy này. HTTP manual, Windows DPAPI + HTTP, Android/device và native LQA vẫn là `not_run`. Không đưa log Unity thô vào repository vì log có thông tin môi trường máy kiểm thử.

## Hai lượt dừng ở kiểm tra khóa ngày 12–13/12/2026

Hai ZIP nhận tiếp theo đã được kiểm CRC và đối chiếu plan, manifest, XML và log có trong từng tệp:

| Checkout được ghi trong manifest | Thời gian Việt Nam | Kết quả thực tế | Phần chưa chạy |
|---|---|---|---|
| `9bfe54810282ddb0ec9ad35c426b16822e75aaae` | 22:16–22:17, 12/12/2026 | Đúng Unity 6000.6.10f1; **261/261 EditMode PASS**, không bỏ qua, exit code 0 | Startup và LQA chưa được khởi động vì guard khóa chặn giữa các suite |
| `023873bbe6399f045ec723c906a58cac326f5f6f` | 21:12:24, 13/12/2026 | `blocked_or_incomplete` ngay ở preflight; `version_probe: null`, `suites: []` | Chưa gọi Unity, chưa xác nhận phiên bản hoặc chạy suite nào |

Cả hai ghi `dirty_at_start: true`; kết quả mô tả working checkout đã chạy, chưa chứng minh một checkout sạch đúng commit vì ZIP không kèm diff local. Log cũ xác nhận EditMode hoàn tất và thoát với code 0. Thông báo guard cũ chỉ cho biết tệp khóa tồn tại; các ZIP không đủ để kết luận tệp đang bị một Editor khác giữ hay chỉ còn lại sau khi thoát. Không ghi nhận đây là lỗi gameplay, compile hoặc LQA mới.

SHA-256 của các tệp **đã nhận**:

- ZIP ngày 12/12, `9bfe548`: `719ee0b42659c97d6f3df43b25f5c212919973f71361e48ba689970cb9ed9ede`.
- ZIP ngày 13/12, `023873b`: `da0705301819a06333d31c04d27bb24d8697bde3fb4a85f248f75e0c3478c8c0`.

ZIP cũ nhận được còn chứa một bản sao ZIP mới giống hoàn toàn về byte; không tính thành lượt chạy thứ ba. Bản sửa runner kiểm tra khả năng mở độc quyền của tệp và giữ nguyên việc chặn lỗi truy cập. Kiểm thử runner trên Windows không thay cho lượt chạy Unity tiếp theo. Lưu scene, đóng project bình thường, cập nhật mã rồi chạy lại lệnh ở đầu trang; gửi ZIP do runner tạo trực tiếp. Nếu vẫn bị chặn, gửi thêm kết quả `git status --short --branch` cùng ZIP để đối chiếu thay đổi local, không xóa khóa hoặc bỏ thay đổi local để ép kết quả PASS.

## Lượt Unity hoàn tất cả ba suite ngày 13/12/2026

ZIP `unity-2026-12-13T14-35-01-417Z-fc754f31-7a1c7174-5ba5-4d9c-9988-777638e65adf.zip` đã kiểm CRC và đối chiếu manifest, cả ba NUnit XML cùng log. SHA-256: `953976d2ee279c0a55dc26c9ba45cb1cb8aa137b7d4e9fcbfeef7eb72014ebd6`.

Lượt này ghi checkout `fc754f310edb7954aa5dd4e9d808242b90ed77bf`, Unity **6000.6.10f1**, Windows PowerShell **5.1.26100.9818**, từ `2026-12-13T14:35:02.1064417Z` đến `2026-12-13T14:38:50.3414803Z` (21:35–21:38 giờ Việt Nam). Cả ba log Unity đăng ký **uGUI 2.6.0**, **Test Framework 1.8.0** và **ext.nunit 2.1.0** từ built-in packages. Trường `test_framework_version: 1.4.6` của runner cũ lấy từ khai báo project; không dùng trường đó để mô tả phiên bản thực tế đã nạp.

| Lượt | Kết quả quan sát |
|---|---|
| Kiểm tra khóa | Preflight và EditMode mở độc quyền được tệp hiện có; startup và LQA không có tệp khóa. Cả ba suite được khởi động. |
| EditMode | **285/285 PASS**, không bỏ qua, exit code 0 |
| Startup | **7/7 PASS**, không bỏ qua, exit code 0 |
| LQA | **1/3 PASS, 2/3 FAIL**, không bỏ qua, exit code 2 |
| Đóng gói | ZIP hoàn tất; manifest tổng thể vẫn là `failed` |

`dirty_at_start` vẫn là `true`. Người kiểm thử gửi thêm `git status --short --branch`: nhánh `main...origin/main`, `M Client/ProjectSettings/ProjectSettings.asset` và `?? Client/ProjectSettings/SceneTemplateSettings.json`. Kết quả status này không liệt kê C# thay đổi, nhưng không kèm diff thiết lập hoặc snapshot tại thời điểm bắt đầu; vì vậy vẫn ghi nhận bằng chứng của working checkout. Giữ nguyên các tệp local đó, không reset/xóa để làm sạch kết quả.

Hai lỗi LQA:

1. `Island_dragon_badges_keep_visibility_and_components_through_refresh` dừng ở tiền điều kiện panel thử nghiệm phải phủ điểm chiếu badge. Những kiểm tra sau đó về che badge, refresh và rebuild chưa chạy tới; lỗi này chưa chứng minh cơ chế che HUD của runtime sai. Fixture được sửa để đưa rồng vào khung camera, đợi một frame render bình thường và xác nhận điểm chiếu, vùng phủ, độ sâu/raycast trước khi kiểm hành vi. Giữ nguyên các kiểm tra alpha, thành phần và vòng đời badge.
2. `P1_text_overflow_matrix_vi_en_100_to_200` ghi **4.852 finding thô**, in **3.200 dòng phân biệt** sau `Distinct()`. HUD chung lặp lại qua nhiều route, và 7 nút chạm nhỏ được kiểm hai lần mỗi ngôn ngữ/mức chữ; không gọi đây là 4.852 lỗi độc lập. Ma trận có **35 route × 2 ngôn ngữ × 5 mức chữ**, chưa có ma trận độ phân giải và ZIP này chưa ghi viewport thực tế. Các hộp chữ cố định 16/18/24 dp cùng hàng/thẻ không tăng theo chữ là nguyên nhân cụ thể trong mã.

Bản sửa bố cục cho phép nút, nhãn, hàng và thẻ tăng chiều cao theo chữ; nhóm điều khiển xuống hàng và nội dung dài có vùng cuộn. Header/footer giữ chỗ theo kích thước thực, các nút 40 dp được nâng lên tối thiểu 48 dp. Không thu chữ, bỏ case VI/EN/200%, tăng dung sai hoặc đổi gate gameplay. Probe vùng chạm kiểm cả hai chiều ≥48 dp với dung sai cũ; bỏ vòng kiểm trùng trong ma trận. Test in kích thước màn hình, safe area, canvas/UI scale và kích thước content để lần chạy tiếp theo đối chiếu được môi trường.

Các test hồi quy mới kiểm chiều cao cha/con, phân cách header/body/footer, caption/badge, hàng nút xuống dòng với raycast vào phần đã nở, và thu hồi chiều cao sau khi nhãn ngắn lại. **Mã sửa và test mới cần chạy lại bằng Unity trên Windows; chưa có bằng chứng PASS cho LQA sau sửa.** CI, kiểm tra cú pháp và .NET không thay cho kết quả này. HTTP manual, DPAPI + HTTP, Android/device và native LQA vẫn là `not_run`.

## Lượt dừng ở biên dịch trên `35d734a`, ngày 13/12/2026

ZIP `unity-2026-12-13T15-30-48-994Z-35d734ac-3ba36c9f-d327-48e8-ba63-ea07719f61aa.zip` đã kiểm CRC; SHA-256: `eb6603fef33bcd0f3b2e0542b7cb4f810316838f5fcedb98e63788b79d9204b1`. Manifest ghi working checkout `35d734acea82a257bbecaad4a5404b9c588534c0`, `dirty_at_start: true`, từ `2026-12-13T15:30:49.5465800Z` đến `2026-12-13T15:31:34.3099013Z` (22:30–22:31 giờ Việt Nam). ZIP không kèm danh sách hoặc diff thay đổi local.

| Bước | Kết quả quan sát |
|---|---|
| Phiên bản / khóa project | Đúng Unity **6000.6.10f1**, version probe exit 0; cả hai kiểm tra khóa đều `absent` |
| EditMode | Unity exit **1** khi biên dịch `Dravio.UI.dll`; **chưa có NUnit XML**, không có số test thực thi để kết luận PASS/FAIL |
| Startup và LQA | Chưa được khởi động; không có log/XML |
| Đóng gói / tổng thể | ZIP được tạo; trạng thái **`blocked_or_incomplete`** |

Hai chẩn đoán riêng biệt trong log là **CS0535** tại `UiButton`: thiếu `ILayoutElement.maxWidth` và `ILayoutElement.maxHeight`. Đây là thiếu sót của bản sửa UI trong PR #252. Log mới đăng ký cùng uGUI 2.6.0, Test Framework 1.8.0 và ext.nunit 2.1.0 như lượt `fc754f3`; không có bằng chứng môi trường package vừa thay đổi.

Bản sửa bổ sung hai getter bằng `LayoutUtility.DefaultMaxSize` để không giới hạn chiều cao chữ. Khi đối chiếu thêm [API LayoutGroup 2.6](https://docs.unity.cn/Packages/com.unity.ugui@2.6/api/UnityEngine.UI.LayoutGroup.html), cả hai lời gọi `SetLayoutInputForAxis` trong `WrappingLayoutGroup` cũng được cập nhật sang năm tham số, có `totalMax`. Đây là lỗi tương thích tìm được khi review API, chưa phải chẩn đoán xuất hiện trong ZIP. Tham chiếu: [ILayoutElement 2.6](https://docs.unity.cn/Packages/com.unity.ugui@2.6/api/UnityEngine.UI.ILayoutElement.html), [LayoutUtility.DefaultMaxSize](https://docs.unity.cn/Packages/com.unity.ugui@2.6/api/UnityEngine.UI.LayoutUtility.html).

CI bổ sung guard source cho đúng các API này và kiểm thử bằng cách bỏ getter hoặc đưa lời gọi về dạng bốn tham số trên nguồn thật. Các guard này không biên dịch toàn bộ Unity UI. **Cần chạy lại runner trên Windows sau sửa; chưa xác nhận Unity compilation, startup hoặc LQA sau bản sửa tương thích.** Giữ các thiết lập local hiện có; không cần đổi Unity/package hoặc xóa khóa để xử lý hai lỗi CS0535 này.

## Lượt chạy đủ bốn suite trên `6d35f8b`, ngày 15/12/2026

ZIP `unity-2026-12-15T14-40-05-349Z-6d35f8b1-8c7fc834-b856-4a4b-9ae1-88169bc50fb4.zip` đã kiểm CRC; SHA-256: `874ad85a93bc6bd18cee11559a7eb610fdf0571ab127b30621f7380efa4f95af`. Manifest ghi commit `6d35f8b1f57d43967ef0ee4cbbbd2cee06f20fdc`, `dirty_at_start: true`, từ `2026-12-15T14:40:05.8419842Z` đến `2026-12-15T14:41:39.4990803Z` (21:40–21:41 giờ Việt Nam). ZIP không có danh sách/diff thay đổi local; các kết quả dưới đây thuộc checkout đã chạy, chưa xác nhận tree sạch của commit.

Unity **6000.6.10f1** đã qua bước giấy phép và tạo NUnit XML cho cả bốn suite. Log đăng ký uGUI **2.6.0**, Test Framework **1.8.0**; Windows PowerShell **5.1.26100.9818**. Không đổi các package theo phiên bản khai báo cũ trong manifest.

| Suite | Kết quả quan sát |
|---|---|
| EditMode | **285/285 PASS**, exit 0 |
| Startup | **7/7 PASS**, exit 0 |
| Gameplay | **11/13 PASS**, 2 FAIL, exit 2 |
| LQA | **8/9 PASS**, 1 FAIL, exit 2 |

Không có case skipped/inconclusive. Trạng thái tổng là `failed`; ZIP hoàn tất không có nghĩa test đạt. Hai test gameplay và một test LQA chưa đạt được xử lý như sau:

- `Canvas_modal_and_takeover_raycasts_fence_the_island`: điểm chạm cố định ở 85% chiều rộng có thể nằm trên nút Xác nhận trong cửa sổ **640 × 480**. Test cũ chấp nhận mọi node con của hộp thoại rồi bấm node đó; lệnh phát sinh không chứng minh chạm xuyên lớp chặn. Test sửa chọn điểm từ hình học thực, bắt buộc nằm ngoài hộp thoại và raycast đầu tiên đúng lớp chặn, rồi vẫn yêu cầu không phát sinh lệnh. Phần takeover phía sau chưa được chạy trong case lỗi này.
- `Canvas_vi_en_text_scale_and_touch_targets_stay_usable`: điều hướng focus xếp sau hộp thưởng làm thay đổi khóa dựng UI dù hộp thưởng vẫn là màn đang hiển thị. Việc dựng lại thay nút/scroll giữa hai frame kiểm thử, khiến raycast ghi nhận `SystemPanel`. Chỉ đưa focus vào khóa khi hiển thị màn Focus; test kiểm nút và vị trí cuộn của hộp thưởng được giữ, đồng thời đo lại đúng control hiện hành trước khi bấm. Lượt cũ dừng ngay **Vi 100%**, nên chưa xác nhận các mức chữ/ngôn ngữ phía sau trong ma trận Canvas này.
- `P1_text_overflow_matrix_vi_en_100_to_200`: chạy đủ **350 tổ hợp** (35 route × 2 ngôn ngữ × 5 mức chữ), ghi đúng hai lỗi: `dlist.tab.active` trên `dragon_list` và `dragon_list?tab=preserved` ở **Vi 200%**, chữ cần **71 dp** nhưng hàng tab chỉ cao **56 dp**. Hàng tab được cho tăng/giảm theo chữ thật, vùng lưới/rỗng đặt bên dưới chiều cao đó; ô tìm kiếm mở thành hàng riêng. Case hồi quy `Dragon_list_tabs_reflow_above_search_and_cards_at_large_text` kiểm resize, thu hồi chiều cao, vùng chạm và tìm kiếm, được thêm vào danh sách bắt buộc của suite LQA.

Review mã cùng đợt còn bổ sung kiểm tra màn đang sở hữu input ngay khi callback chạy: callback đảo được giữ từ frame trước không gửi lệnh khi hộp thoại đã mở. Nút hủy xác nhận cũng gắn với đúng lệnh đã được xem lại, giống nút xác nhận. Đây là hai chỗ được tìm bằng review mã, không phải nguyên nhân đã chứng minh của lỗi tại điểm chạm cố định.

Tại thời điểm xử lý ZIP `6d35f8b`, bản sửa chưa có kết quả Unity. Lượt Windows `04f23aa3` được ghi ở mục **Windows PASS** phía trên đã chạy đủ bốn suite, gồm **10 case LQA bắt buộc**, và đạt 315/315. Không bỏ case, giảm cỡ chữ, nới dung sai hoặc thay kết quả XML. HTTP manual, Windows DPAPI + HTTP, Android/device và native LQA vẫn là `not_run`.

## Lượt chơi HTTP thật riêng sau đó

Đối chiếu chi tiết thao tác Canvas, số dư và bằng chứng theo [AUTHORITATIVE-LOCAL-PLAYTEST.md](AUTHORITATIVE-LOCAL-PLAYTEST.md). Mở lại Editor theo [Editor Bridge](EditorBridge/README.md#manual-editor-evidence-protocol-requires-unity-and-windows). `git pull` không cập nhật DB đang chạy; kiểm tra fixture theo [backend](../../Backend/vs1/README.md#upgrade-an-existing-disposable-local-database). Giữ backend foreground hoạt động trong lượt chơi. Ghi commit, phiên bản Editor, ngày giờ, ảnh/video và kết quả cho từng mục:

1. Hoàn thành TUT001–011 bằng trạng thái server; quan sát timer và đồng bộ, food chỉ đổi sau read xác nhận.
2. Thu hoạch, xây, nâng một cấp và nhận quest đang claimable; công việc hoàn tất sau đồng bộ, không đổi level/vị trí/tài sản trước server.
3. Với backend đã áp dụng migration 014, chọn rồng sau tutorial, nhập lượng thức ăn, xem xác nhận và cho ăn. Ghi số dư trước/sau, lượng đã dùng, XP trong kết quả và cấp/độ no sau read. Cấp phải theo máy chủ; rồng đã no vẫn có thể ăn để nhận XP trong phạm vi được hỗ trợ. Chỉ dùng thức ăn khởi tạo/thu hoạch bình thường cho lượt nghiệm thu này.
4. Giữ xác nhận chi phí qua một lần refresh; lựa chọn cũ phải bị chặn. Nếu thiếu số dư khả dụng đã biết (`amount - reserved`), xác nhận phải bị khóa và không tạo pending. Thử ô bị chiếm hoặc điều kiện chỉ server biết; ghi rejected receipt và trạng thái sau read.
5. Sau TUT011, mở **Chẩn đoán** và bấm **Thử mất biên nhận: chuẩn bị cho lần cho ăn kế tiếp** (EN: **Lost-receipt test: arm the next manual feeding**). Quay về đảo, chọn rồng, nhập lượng, xem lại và xác nhận cho ăn. Bật probe chỉ chuẩn bị việc bỏ một phản hồi thành công; thao tác này chưa gửi lệnh hoặc trừ thức ăn. Reconnect/explicit takeover rồi retry đúng pending ID; kiểm thức ăn và XP chỉ ghi một lần. Probe chỉ tiêu thụ một phản hồi committed của lần cho ăn và không bỏ phản hồi retry. Ghi rõ đây là fault probe, không phải một lần ngắt mạng vật lý.
6. Thử Back/Home, modal che input đảo, camera và VI/EN ở 100/150/200%, gồm form cho ăn và kết quả; ghi màn/scale/ảnh của chữ tràn hoặc nút khó bấm.

Trường hợp lưu pending nhưng server chưa nhận lệnh, rồi một read làm checkpoint thay đổi, được kiểm riêng bằng C# `--care-e2e`: retry phải nhận terminal `VERSION_MISMATCH` và đồng bộ được mà không xóa lệnh thủ công. Kết quả CI của case này không phải bằng chứng Windows; probe giao diện ở bước 5 chỉ bỏ phản hồi sau commit.

Đây là lượt thử 15–30 phút, không yêu cầu chờ trưởng thành. 013 đã bỏ cutoff 900s cho lịch sử founder được hỗ trợ; 014 thêm lịch sử cho ăn thủ công và XP. Enrollment vẫn 2h, tuổi sinh học không tự nâng cấp rồng. `git pull` không tự nâng DB đang chạy lên 014; dùng hướng dẫn doctor trong backend để kiểm tra và áp dụng đúng migration. Không ghi nhận thiết bị Android hay PvE thật từ các bước trên. Gửi ghi chú và ảnh/video manual riêng; runner không tự biến chúng thành PASS.

Tham chiếu CLI của bản khai báo: [Unity Test Framework 1.4.6](https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/reference-command-line.html); phiên bản package Unity đã nạp được ghi riêng ở các lượt bằng chứng phía trên. Tham chiếu Editor: [Unity 6000.6 command line](https://docs.unity3d.com/6000.6/Documentation/Manual/EditorCommandLineArguments.html).
