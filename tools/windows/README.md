# Công cụ phát triển Windows — Wings to Light

Chạy 5 file .bat ở thư mục gốc của repo bằng cách nhấp đúp. Cần Git, Godot 4.8 Standard, Node.js 22 (>=22.14) và .NET SDK 8. Các launcher dùng Windows PowerShell 5.1; không cần quyền admin. Tất cả đường dẫn dựa trên vị trí repo, không cố định ổ B:.

| File | Tác dụng |
| --- | --- |
| PLAY.bat | Chơi với máy chủ cục bộ qua play-local.mjs; giữ đảo hiện tại; build/cài phụ thuộc nếu thiếu. |
| EDIT.bat | Mở Client/project.godot trong Godot Editor. |
| UPDATE.bat | Đóng game và Editor trước; yêu cầu main sạch; sao lưu đảo rồi git pull --ff-only origin main, build và npm ci. |
| TEST.bat | Đóng game và Editor trước; kiểm toolchain, toàn bộ GameData (gồm freeze), C#, Node, import Godot, GDScript và live session. Dữ liệu test Godot chuyển vào APPDATA tạm; server live dùng thư mục tạm riêng. Không chạy PvE dùng faketime Linux. |
| BACKUP.bat | Đóng game/backend trước; sao chép toàn bộ local-island, gồm mã mời, và đối chiếu SHA-256 từng file. |

Lần đầu PLAY/EDIT/TEST tự tìm Godot từ biến GODOT, PATH, cấu hình đã lưu hoặc tiến trình đang mở; nếu chưa tìm được, chọn file .exe Godot Standard. Đường dẫn lưu tại `%LOCALAPPDATA%\WingsToLight\WindowsDev\godot-path.txt`. Xóa file đó để chọn lại (hoặc đặt GODOT trong môi trường). Các launcher cảnh báo nếu Node không phải 22; không tự cài đặt hoặc thay phiên bản.

## Sao lưu và khôi phục

Backup nằm ở `%LOCALAPPDATA%\WingsToLight\Backups\<timestamp-id>\local-island`, ngoài Git. Không chia sẻ thư mục vì có invite.token. Không tự xóa backup cũ. Thư mục .partial là bản sao chưa hoàn tất, không dùng để khôi phục.

Khôi phục thủ công: đóng game/backend, đổi tên `Client\.godot\local-island` hiện tại thành tên khác để giữ bản cũ, sau đó sao chép nguyên thư mục local-island từ backup về `Client\.godot\`. Không chỉ sao chép tệp lưu đảo mà bỏ mã mời. Backup này chỉ bao gồm đảo và token, không bao gồm các thiết lập riêng ở Godot user:// hay mã nguồn.

## An toàn

Không có --new, reset, stash, force-push hay tự merge. Không ghi lên máy chủ Internet. Không sửa luật game, GameData, manifest, freeze lock hoặc cấu hình Godot. Không chạy đồng thời launcher với lệnh phát triển thủ công; khóa chỉ phối hợp các launcher cùng repo. Nếu UPDATE dừng do lỗi build sau pull, mã nguồn vẫn ở commit mới: sửa lỗi hoặc kiểm tra Git trước khi làm tiếp. PLAY không tự rebuild backend đã có; nếu chỉnh sửa C#, chạy dotnet build -c Release Backend/IslandServer trước.

Lệnh gốc và giới hạn: [Client/README.md](../../Client/README.md). Cần kiểm thử các launcher thực tế trên Windows trước khi coi là đã nghiệm thu.
