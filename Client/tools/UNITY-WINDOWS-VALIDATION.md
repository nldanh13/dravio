# Kiểm thử Unity trên Windows và lấy log

## Chạy tự động

Máy cần Git, Node 22+ trong PATH và Unity **6000.6.10f1** đã mở được qua Hub. Lưu scene rồi đóng Editor đang mở chính project này. Bộ test tự dựng mock/demo của nó; không cần backend hoặc descriptor.

Với checkout `B:\Dravio\Dravio`, chạy một lệnh PowerShell:

```powershell
powershell -NoProfile -File B:\Dravio\Dravio\Client\tools\run-unity-validation.ps1
```

Nếu Unity cài khác thư mục mặc định, thêm `-UnityPath 'D:\Unity\6000.6.10f1\Editor\Unity.exe'`. Có thể thêm `-OutputRoot 'B:\Dravio\Dravio-evidence'`; thư mục output phải nằm ngoài repository, kể cả khi đi qua junction/symlink. Nếu PowerShell chặn script theo execution policy, giữ nguyên chính sách và gửi lỗi để chọn cách chạy phù hợp với máy.

Runner xác nhận phiên bản bằng `Unity.exe -version`, rồi chạy lần lượt:

| Lượt | Phạm vi | Loại bằng chứng |
|---|---|---|
| `editmode` | Assembly `Dravio.Tests.EditMode` | Compile và logic trong Unity Editor |
| `startup` | `AuthoritativeStartupSmokeTests` | PlayMode với checkpoint mock; không HTTP thật |
| `lqa` | PlayMode category `LQA` | Đo layout demo VI/EN 100–200%; không thay native/device LQA |

Không dùng `-quit`, `-nographics` hay `-runSynchronously`. Mỗi lượt có một Editor process riêng. Chỉ môi trường của process con được bỏ `DRAVIO_EDITOR_CONNECTION`/`DRAVIO_EDITOR_MODE`; môi trường terminal của bạn giữ nguyên. Runner không đọc descriptor, vault hoặc credential, không đóng Editor đang mở và không xóa lock. Nếu quá 30 phút/lượt, runner ghi PID và dừng các lượt sau; process đang chạy được để nguyên để bạn kiểm tra.

## Gửi kết quả

Console in `Result`, đường `manifest.json` và **Evidence ZIP** khi đóng gói thành công. Mặc định chúng nằm trong `B:\Dravio\Dravio-evidence\unity-<UTC>-<commit>-<id>` và ZIP cùng tên bên cạnh.

- `plan.json` ghi checkout SHA, trạng thái có sửa local, phiên bản project/framework và các tham số test.
- `manifest.json` ghi phiên bản Unity thực tế, thời gian UTC, PID, exit code, số test, trạng thái từng lượt và kết quả đóng gói `archive`. HTTP manual, DPAPI, Android và native LQA vẫn là `not_run`.
- Mỗi lượt có log Unity, stdout/stderr và NUnit XML. Chỉ PASS khi exit code 0, XML đúng assembly/case, có test thực thi và không failed/skipped/inconclusive. XML thiếu hoặc không parse được là chưa hoàn tất, không phải PASS.

Exit code runner: `0` = cả ba lượt PASS và ZIP hoàn tất; `1` = có test không đạt; `2` = bị chặn/chưa hoàn tất, kể cả ZIP lỗi. Nếu đóng gói lỗi, `archive.status` là `failed`, các log/XML và kết quả từng suite vẫn còn trong thư mục output; gửi `manifest.json` cùng log liên quan, không dùng ZIP dở dang. Nếu ZIP đã hoàn tất thì gửi ZIP; không sửa XML hoặc bỏ các test lỗi để đổi kết quả. ZIP chỉ lấy các tên log/XML/manifest do runner tạo, không gom cả project. Xem lại log trước khi gửi; không thêm descriptor, vault, token hoặc credential. Unity chưa chạy trên Windows trong quá trình chuẩn bị công cụ này; kết quả sẽ được ghi nhận từ lượt chạy của bạn.

## Lượt chơi HTTP thật riêng sau đó

Mở lại Editor theo [Editor Bridge](EditorBridge/README.md#manual-editor-evidence-protocol-requires-unity-and-windows). `git pull` không cập nhật DB đang chạy; kiểm tra fixture theo [backend](../../Backend/vs1/README.md#upgrade-an-existing-disposable-local-database). Giữ backend foreground hoạt động trong lượt chơi. Ghi commit, phiên bản Editor, ngày giờ, ảnh/video và kết quả cho từng mục:

1. Hoàn thành TUT001–011 bằng trạng thái server; quan sát timer và đồng bộ, food chỉ đổi sau read xác nhận.
2. Thu hoạch, xây, nâng một cấp và nhận quest đang claimable; công việc hoàn tất sau đồng bộ, không đổi level/vị trí/tài sản trước server.
3. Giữ xác nhận chi phí qua một lần refresh; lựa chọn cũ phải bị chặn. Nếu thiếu số dư khả dụng đã biết (`amount - reserved`), xác nhận phải bị khóa và không tạo pending. Thử ô bị chiếm hoặc điều kiện chỉ server biết; ghi rejected receipt và trạng thái sau read.
4. Dùng probe mất receipt hiện có, reconnect/explicit takeover và retry đúng pending ID; không debit/grant lần hai. Ghi rõ probe này không phải một lần ngắt mạng vật lý.
5. Thử Back/Home, modal che input đảo, camera và VI/EN ở 100/150/200%; ghi màn/scale/ảnh của chữ tràn hoặc nút khó bấm.

Đây là lượt thử 15–30 phút, không yêu cầu chờ trưởng thành. 013 đã bỏ cutoff 900s cho lịch sử founder được hỗ trợ; enrollment vẫn 2h, tuổi sinh học không tự nâng Lv2 lên Lv5. Không ghi nhận thiết bị Android hay PvE thật từ các bước trên. Gửi ghi chú và ảnh/video manual riêng; runner không tự biến chúng thành PASS.

Tham chiếu CLI: [Unity Test Framework 1.4.6](https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/reference-command-line.html), [Unity 6000.6 command line](https://docs.unity3d.com/6000.6/Documentation/Manual/EditorCommandLineArguments.html).
