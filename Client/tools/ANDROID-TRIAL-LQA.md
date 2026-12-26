# Bản Android thử

APK arm64 xuất được bằng `build-android.mjs`; GitHub Actions xuất lại, kiểm quyền, SDK đích 36, trang nhớ 16 KiB và mở game trên máy ảo Android 14 màn 20:9 ở mỗi PR đụng tới `Client/`. **Chưa chạy trên điện thoại thật.**

## Thử riêng P1

Chạy `node Client/tools/play-android.mjs --p1` để dùng máy chủ tắt các tính năng mở rộng. Bản lưu thử nằm trong `Client/.godot/phone-island-p1`, tách khỏi `phone-island`. Dùng cùng tùy chọn khi chơi tiếp. Trên máy chuyên thử, `--new` tạo lại đảo đã chọn **và xóa dữ liệu của ứng dụng trên điện thoại**, kể cả cài đặt và lệnh đang chờ. Nếu điện thoại chặn lệnh xóa hoặc bản cũ ký bằng khóa khác, công cụ gỡ game rồi cài lại.

Máy OPPO, realme và OnePlus có thể chặn lệnh điền mã mời. Bật **Tắt giám sát quyền** (Disable permission monitoring) ở gần cuối Tùy chọn nhà phát triển, hoặc nhập tay theo hướng dẫn công cụ in ra. Mã mời nằm trong tệp `invite.token` của đảo thử; không gửi tệp này cho ai.

Thêm `--shots <thư mục>` để kiểm tra ảnh trước và sau khi chuyển ứng dụng. Công cụ đợi máy chủ thử trả trạng thái lần đầu, kiểm tra game xuống nền, rồi đợi phản hồi đầu tiên của một phiên mới khi ứng dụng trở lại với cùng PID. Thư mục đảo có sẵn và lần đọc thứ hai trên kết nối cũ đều không được tính. Kênh nội bộ giữa hai tiến trình chỉ báo có phiên mới.

Khi dùng `--shots`, công cụ đánh dấu đầu lượt thử bằng thẻ `WingsToLightTrial` trong logcat và giữ nguyên nhật ký có sẵn. Tệp `logcat.txt` chỉ lưu dòng của tiến trình game trong lượt này, với mã mời đã được che. Nếu nhật ký mất mốc hoặc thiếu dòng khởi động của game, công cụ báo lỗi. Kiểm tra ảnh và nhật ký trước khi chia sẻ vì chúng có thể chứa thông tin cá nhân.

Để xác minh phiên chơi trên điện thoại, đối chiếu tên thủ lĩnh, tiến độ, số dư và lệnh đang chờ khi vào lại, rồi thử một thao tác có biên nhận. Ghi bản dựng, mẫu máy, Android, ngôn ngữ và kết quả từng bước. Giữ mã mời và nhật ký cá nhân ngoài PR.

## Cần thử trên máy thật

- Xoay ngang hai chiều, tai thỏ, nút Back, vuốt cạnh.
- Bàn phím không che ô tên thủ lĩnh và ô mã mời; gõ được dấu tiếng Việt.
- Khóa màn hình hoặc sang app khác 2 đến 5 phút rồi mở lại: nhạc dừng khi xuống nền, đảo nối lại đúng chỗ.
- Có cuộc gọi đến khi đang có nhạc.
- Nghe bằng loa máy và tai nghe: nhạc không át hiệu ứng, không rè.
- Rung khi thu hoạch, xây xong, lên cấp, nở trứng; tắt được trong Cài đặt.
- Đổi Wi-Fi sang 4G hoặc 5G (cần máy chủ https).
- FPS, độ nóng và bộ nhớ trên máy 3 GB.

## Khóa ký

`build-android.mjs` tự tạo khóa thử ở `~/.android/wings-trial.keystore` cho APK. APK ký bằng khóa khác thì phải gỡ bản cũ trước khi cài.

Muốn APK từ GitHub Actions cài đè được và giữ đảo thử, làm một lần:

1. Chạy `node Client/tools/trial-key.mjs --copy` trên máy tính. Lệnh tạo khóa nếu chưa có và chép vào bộ nhớ tạm, không in ra màn hình.
2. Trên GitHub, mở **Settings → Secrets and variables → Actions → New repository secret**, đặt tên `WINGS_TRIAL_KEYSTORE` rồi dán vào ô giá trị.

Từ đó mỗi lượt **Bản Android** chạy tay trên `main` dùng khóa này. APK của PR vẫn ký bằng khóa tạm. Giữ lại tệp `wings-trial.keystore`: mất tệp thì vẫn dựng tiếp được trên GitHub, nhưng APK dựng ở máy tính sẽ khác khóa.

Khóa thử không dùng để phát hành. Bản gửi Google Play cần khóa riêng qua `GODOT_ANDROID_KEYSTORE_RELEASE_PATH`, `_USER`, `_PASSWORD`; không đưa khóa hay mật khẩu vào repo.

Đặt `WINGS_ANDROID_STAGING_ORIGINS` khi xuất để APK mang sẵn địa chỉ https của máy chủ. Tăng `version/code` trong `Client/export_presets.cfg` mỗi lần gửi Google Play.

Điều kiện phát hành nằm ở [Google Play Alpha](../../Docs/GOOGLE-PLAY-ALPHA-CHECKLIST.md). Quy trình của bản Unity cũ còn xem được ở [nhánh lưu trữ](https://github.com/nldanh13/wingstolight/blob/archive/unity-client/Client/tools/ANDROID-TRIAL-LQA.md).
