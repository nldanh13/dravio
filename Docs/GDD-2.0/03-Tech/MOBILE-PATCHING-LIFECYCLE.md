# Tải tài nguyên và vòng đời app mobile

> Mã client nêu dưới đây thuộc bản Unity đã lưu ở [nhánh `archive/unity-client`](https://github.com/nldanh13/wingstolight/tree/archive/unity-client/Client). Client Godot 4 chưa làm phần này ([ADR 0014](../../adr/0014-client-godot-4-standard.md)).

Trạng thái: **hợp đồng kỹ thuật và mã nền, tắt mặc định**. Không đổi phạm vi P1 trong [CURRENT](../../CURRENT.md). Chưa có CDN được duyệt, chưa có bộ Addressables từ xa trong bản build, chưa có bản iOS hay Android chạy máy chủ thật. Mã ở đây chỉ hoạt động khi có nguồn tải đã duyệt.

## 1. Mục tiêu

- Bộ cài gốc dưới 150 MB. Phần còn lại tải sau từ CDN (Cloudflare R2 qua tên miền riêng).
- Mạng chập chờn không làm thanh tải chạy lại từ 0%. Mỗi byte đã ghi xuống đĩa được giữ lại.
- Báo thiếu dung lượng **trước** khi ghi, kèm số MB cần giải phóng, thay vì để hệ điều hành báo lỗi giữa chừng.
- Người chơi vào hướng dẫn ngay khi xong nhóm `boot`. Nhóm `background` tải ngầm trong lúc chơi.
- Khi ẩn app xuống nền: dừng mô phỏng phía client, hạ CPU/GPU gần 0, tắt tiếng, và khi quay lại thì đọc lại giờ và trạng thái máy chủ trước khi cho ghi.

## 2. Manifest bản vá

Tệp JSON trên CDN, được `PatchManifestRules.Validate` kiểm trước khi dùng (`Client/Assets/_Project/Core/Patching/PatchManifest.cs`):

```json
{
  "schema": 1,
  "content_version": "1.0.3",
  "base_url": "https://<tên miền CDN đã duyệt>/wings/",
  "bundles": [
    { "name": "dragons_core.bundle", "size": 41234567, "sha256": "<64 hex>", "group": "boot", "unpacked_size": 0 },
    { "name": "islands_hd.bundle", "size": 98765432, "sha256": "<64 hex>", "group": "background", "unpacked_size": 0 }
  ]
}
```

- Chỉ HTTPS, đúng host đã duyệt, cổng mặc định, không có thông tin đăng nhập hay tham số. Host khác bị từ chối.
- Tên tệp chỉ gồm `a-z0-9_.-`, không có `/` hay `..`. Mỗi tệp có kích thước (tối đa 512 MiB) và SHA-256.
- URL tệp là `base_url + content_version + "/" + name`. Mỗi phiên bản một thư mục, **không bao giờ ghi đè** tệp đã phát hành. Vì vậy cache của CDN không thể trộn hai phiên bản.
- `unpacked_size` là dung lượng thêm mà bộ nhớ đệm AssetBundle cần khi nén lại (ví dụ LZMA sang LZ4). Để 0 nếu bundle được lưu nguyên dạng.
- Manifest lỗi là lỗi phát hành, không phải lỗi mạng: game dừng tải và chơi tiếp bằng bản cài gốc.

Cấu hình CDN cần kiểm: R2 trả `Accept-Ranges: bytes`, `206 Partial Content` với `Content-Range` đúng, ETag mạnh, và không nén lại tệp `.bundle` theo kiểu `Content-Encoding` (nếu nén thì Range tính trên bản nén, không dùng được).

## 3. Tải tiếp khi đứt mạng

`PatchDownloader` (`Client/Assets/_Project/App/Patching/PatchDownloader.cs`) tải từng tệp vào `persistentDataPath/Patch/<content_version>/<name>.part`.

1. Nếu đã có `n` byte, gửi `Range: bytes=n-` và `If-Range: <ETag>` đã lưu.
2. Bộ ghi chỉ quyết định nối thêm hay ghi lại **sau khi nhận dòng trạng thái**, theo `RangeResume.Classify`:
   - `206` và `Content-Range` đúng `bytes n-(size-1)/size`: nối thêm.
   - `200`: máy chủ bỏ qua Range hoặc tệp đã đổi, ghi lại từ đầu.
   - `416` khi đã đủ kích thước: chuyển sang kiểm SHA-256.
   - `Content-Range` không khớp manifest: xóa phần dở và tải lại.
   - Lỗi mạng hoặc 5xx: giữ phần dở, chờ rồi thử lại.
3. Ghi xuống đĩa và `Flush` mỗi khoảng 1 MiB. App bị hệ điều hành đóng cứng chỉ mất tối đa chừng đó.
4. Thử lại theo 1, 2, 4, 8, 15, 30 giây có dao động ±25%. Chỉ các lần **không có tiến triển** mới bị đếm. Sau 8 lần liên tiếp không tải thêm được byte nào thì dừng và báo lỗi mạng. Mạng chậm nhưng vẫn chạy thì không bao giờ bị dừng.
5. Đủ kích thước thì tính SHA-256 trên luồng nền. Khớp thì đổi tên thành tệp chính, ghi vào `verified.txt` và đăng ký vào `PatchedFiles`. Không khớp thì xóa và tải lại.
6. Thanh tiến độ (`PatchProgress`) tính cả byte trong tệp `.part`. Mở lại app thì thanh tiếp tục từ chỗ cũ.
7. Khi ẩn app, yêu cầu đang chạy bị hủy chủ động. Khi quay lại, tải tiếp bằng Range.
8. Chỉ khi phiên bản hiện tại đã đủ mới xóa thư mục của phiên bản cũ.

Trên iOS, thư mục bản vá được đặt cờ không sao lưu iCloud, vì có thể tải lại.

### Nối với Addressables

Gói tùy chọn `com.wings.dragon-addressables` thêm `PatchedBundleLocator`. Nó đổi id của bundle từ xa thành đường dẫn tệp đã kiểm SHA-256, nên Addressables đọc từ đĩa và không tự mở một lượt tải không hỗ trợ Range. Bundle chưa tải xong giữ nguyên id cũ. Catalog Addressables nằm trong bản cài hoặc trong nhóm `boot`. `DragonModelPack` vẫn đối chiếu SHA-256 với bản duyệt skin như trước.

## 4. Kiểm dung lượng trống

Trước mỗi tệp, `StorageBudget.Check` so dung lượng trống với: phần còn thiếu của mọi tệp chưa xong, cộng `unpacked_size`, cộng biên an toàn `max(64 MiB, 10%)`.

- Android: `android.os.StatFs.getAvailableBytes`.
- iOS: `NSURLVolumeAvailableCapacityForImportantUsageKey` (plugin `Plugins/iOS/WingsToLightFreeSpace.mm`), có tính cả dung lượng iOS tự giải phóng được.
- Desktop: `DriveInfo.AvailableFreeSpace`.
- Nếu hệ điều hành không trả lời được (-1) thì không chặn. Lỗi ghi đĩa vẫn dừng tải và chuyển sang trạng thái `NeedSpace`.

Khi thiếu, `Space.Shortfall` cho biết số byte cần giải phóng. UI hiển thị con số này và nút "Thử lại" (`PatchDownloader.RetrySpace`). Game cũng tự kiểm lại mỗi 10 giây.

## 5. Ẩn ứng dụng xuống nền

`AppLifecycle` (Core, không phụ thuộc Unity) nhận `OnApplicationFocus` và `OnApplicationPause` từ `AppLifecycleDriver`, và suy ra một trong ba trạng thái:

| Trạng thái | Khi nào | Tác động |
|---|---|---|
| Foreground | Bình thường | FPS theo Cài đặt, render mọi khung |
| Unfocused | Mất focus hơn 1 giây mà chưa bị pause (kéo thanh thông báo, chia đôi màn hình) | 10 FPS, render 1/6 khung, dừng mô phỏng client, tắt tiếng |
| Background | `OnApplicationPause(true)` | 1 FPS, dừng mô phỏng, tắt tiếng, hủy lượt tải đang chạy |

- Thứ tự sự kiện khác nhau giữa iOS và Android, có khi lặp. Mô hình giữ hai cờ riêng nên sự kiện lặp hoặc thiếu không làm app kẹt ở trạng thái dừng. Android đôi khi quay lại mà không gửi focus. `Pause(false)` tự coi là đã có focus.
- Bàn phím ảo trên Android gây mất focus. Trường hợp này bị bỏ qua để không giảm FPS khi người chơi đang gõ.
- "Mô phỏng client" là phần trình diễn: rồng thợ đi lại, thủ lĩnh, hiệu ứng công trình (`SimulationGate.Frozen`). Công việc, tăng trưởng và đếm ngược luôn tính theo timestamp của máy chủ, nên dừng hình không làm lệch tiến trình.
- Khi quay lại sau pause, hoặc sau hơn 5 giây mất focus, `CommandBus.ResumeFromBackground` gọi đồng bộ lại. Lệnh này chỉ chạy nếu trước khi ẩn phiên đang rảnh và ghi được. Nó không gửi lại lệnh, không thử lại một lần đọc đã lỗi và không chiếm phiên. Đồng hồ `ServerSyncedClock` lấy lại giờ máy chủ từ lần đọc mới, không dùng giờ máy.
- Trên mobile, `Application.runInBackground = false`. Desktop giữ nguyên hành vi cũ.

## 6. Kiểm thử

- `Client/Assets/_Project/Tests/EditMode/MobilePatchLifecycleTests.cs`, chạy bằng `dotnet test` trong `Client/DotnetTests` hoặc Unity EditMode: manifest, Range, thử lại, dung lượng, tiến độ, ánh xạ bundle, thứ tự sự kiện iOS và Android, bàn phím, mất focus lâu.
- Chưa có: biên dịch Unity Editor, PlayMode, kiểm trên máy thật với R2 thật, đo tỷ lệ rời bỏ ở màn tải. Trước khi bật cần chạy thử trên thiết bị: tắt Wi-Fi giữa chừng, chuyển 4G, đầy bộ nhớ, ẩn app 30 giây và 10 phút, hệ điều hành đóng app khi đang tải.

## 7. Bật cho bản thử

1. Dựng bucket R2 với tên miền riêng, tải manifest và bundle theo §2.
2. Bản Editor hoặc bản build có define `DEBUG` (Development Build): đặt `WINGS_PATCH_MANIFEST_URL=https://.../manifest.json`. Bản phát hành bỏ qua biến này.
3. Khi host và nội dung đã duyệt, ghi vào `PatchConfiguration.Approved` qua một PR riêng.
