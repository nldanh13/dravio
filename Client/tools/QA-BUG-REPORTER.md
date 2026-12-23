# Nút báo lỗi QA (bản thử nghiệm)

`Assets/_Project/App/QaBugReporter.cs` thêm nút **BUG** ở góc phải trên và nhận cú lắc máy. Mỗi lần báo lỗi gồm:

- ảnh chụp màn hình (JPG 70%),
- 200 dòng log gần nhất, đã che token, khóa và chuỗi dài giống bí mật (`QaContext.Redact`),
- `player_id` (UID đã được máy chủ xác nhận) và `last_request_id` (mã lệnh đảo gần nhất; máy chủ lưu receipt theo mã này, nên tra log máy chủ theo mã đó),
- FPS, RAM máy, bộ nhớ Unity/Mono/đồ họa, model máy, GPU, độ phân giải, phiên bản.

Client chưa nhận `trace_id` W3C từ máy chủ (trace chỉ có ở `Backend/Realm/trace.mjs`). Khi cần, thêm trace id vào receipt rồi ghi vào `QaContext`.

## Khi nào có nút
Lớp chỉ được biên dịch trong Editor, bản Development, hoặc khi build có define `DRAVIO_QA`. Bản trial phát hành (`AndroidTrialBuild.Ci`, workflow `android-trial.yml`) **không** có nút. `check-android-isolation.mjs` chặn việc đặt `DRAVIO_QA` cố định trong ProjectSettings.

## Build bản QA
```
DRAVIO_QA_WEBHOOK=https://discord.com/api/webhooks/<id>/<token> \
Unity -batchmode -buildTarget Android -executeMethod Dravio.Editor.AndroidTrialBuild.Batch \
  -dravioAndroidOutput /abs/Dravio-trial-qa.apk -dravioQa -quit
```
Hoặc menu **Dravio › Build › Android trial ARM64 (QA, có nút báo lỗi)**. Webhook chỉ được ghi tạm vào `Resources/QaReportEndpoint.txt` trong lúc build rồi bị xóa; tệp này nằm trong `.gitignore`.

Không có webhook thì báo lỗi vẫn được lưu ở `persistentDataPath/qa-reports/<id>/` để lấy bằng `adb`.

## Lưu ý an toàn
- Webhook nằm trong APK QA nên ai có APK đều có thể gửi tin vào kênh đó. Dùng kênh Discord riêng cho QA, chỉ phát APK QA cho người thử được mời, và đổi webhook sau mỗi đợt thử.
- Báo lỗi chỉ gửi khi người thử tự chạm hoặc lắc máy. Không gửi tự động khi crash.
- Ảnh chụp có thể chứa tên người chơi hoặc tin nhắn trong nhóm thử. Kênh QA phải giới hạn người xem và xóa dữ liệu sau đợt thử, như dữ liệu báo cáo chat ở `Backend/Realm/OPERATIONS.md`.
