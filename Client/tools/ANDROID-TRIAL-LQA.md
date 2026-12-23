# Bản Android thử

APK arm64 xuất được bằng `build-android.mjs`; GitHub Actions xuất lại, kiểm quyền, SDK đích 36, trang nhớ 16 KiB và mở game trên máy ảo Android 14 màn 20:9 ở mỗi PR đụng tới `Client/`. **Chưa chạy trên điện thoại thật.**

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

`build-android.mjs` tự tạo khóa thử ở `~/.android/dravio-trial.keystore` cho APK. APK từ máy khác hoặc từ GitHub Actions có khóa khác nên phải gỡ bản cũ trước khi cài. Bản gửi Google Play cần khóa riêng qua `GODOT_ANDROID_KEYSTORE_RELEASE_PATH`, `_USER`, `_PASSWORD`; không đưa khóa hay mật khẩu vào repo.

Đặt `DRAVIO_ANDROID_STAGING_ORIGINS` khi xuất để APK mang sẵn địa chỉ https của máy chủ. Tăng `version/code` trong `Client/export_presets.cfg` mỗi lần gửi Google Play.

Điều kiện phát hành nằm ở [Google Play Alpha](../../Docs/GOOGLE-PLAY-ALPHA-CHECKLIST.md). Quy trình của bản Unity cũ còn xem được ở [nhánh lưu trữ](https://github.com/nldanh13/dravio/blob/archive/unity-client/Client/tools/ANDROID-TRIAL-LQA.md).
