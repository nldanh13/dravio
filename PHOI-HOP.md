# Phối hợp giữa Claude và ChatGPT

Hai AI cùng làm game này, chia theo loại việc (chủ dự án chốt ngày 24/12/2026). Luật nội dung vẫn ở [AGENTS.md](AGENTS.md) và [Docs/CURRENT.md](Docs/CURRENT.md); tệp này chỉ nói cách làm chung.

**GitHub là nơi hai bên nhìn thấy nhau.** Claude thường làm trên máy chủ riêng, nên thay đổi chỉ nằm trong thư mục `B:\wingstolight` thì Claude chưa biết.

## Ai làm việc gì

| Bên | Việc |
|---|---|
| Claude | Làm tính năng mới, trọn cả `Client/` lẫn `Backend/`, kèm kiểm thử của tính năng đó. Nâng cấp giao diện. |
| ChatGPT | Đi hết 5 mốc kiểm chứng vòng chơi P1, cả phía client lẫn máy chủ: tách bản thử P1, xây đảo và nối lại, nuôi rồng, trận PvE đầu tiên, thử trên Android. Viết kiểm thử và sửa lỗi tìm được trên đường đi. Làm đẹp cảnh đảo. |

- Chia theo việc, không theo thư mục: bên nào cũng được sửa `Client/` và `Backend/` khi việc của mình cần, theo cách nhận tệp bên dưới.
- ChatGPT tìm thấy lỗi trong tính năng Claude đang làm dở (PR còn mở) thì nhắn trong mô tả PR của mình, không tự sửa. Lỗi trên `main` thì ChatGPT sửa luôn.
- Lộ trình chi tiết của 5 mốc do ChatGPT giữ. Cách làm chung chỉ ghi ở tệp này; chỗ nào khác nhau thì theo tệp này.
- Phạm vi sau P1 theo [ADR 0015](Docs/adr/0015-pham-vi-sau-p1.md). Danh sách cờ phải tắt trong bản P1 cũng lấy từ đó, vì mỗi tính năng mới có thể thêm một cờ.

## Trước khi làm

1. Lấy `main` mới nhất: `git fetch origin` rồi tạo nhánh từ `origin/main`.
2. Xem các PR đang mở và danh sách tệp của chúng. PR đang mở là việc đã có người nhận. PR của dependabot không tính.
3. Tệp cần sửa đang nằm trong PR của bên kia thì chọn việc khác, hoặc chờ PR đó gộp rồi mới sửa.
4. Mở **PR nháp ngay từ commit đầu tiên** để nhận việc. Tiêu đề nói việc đang làm; mô tả ghi các tệp hoặc thư mục sẽ sửa.

## Trong khi làm

- Mỗi việc một nhánh. Claude dùng `claude/...`, ChatGPT dùng `chatgpt/...` hoặc `art/...`. Không commit thẳng lên `main` và không đẩy vào nhánh của bên kia.
- Commit và push thường xuyên, không để việc dở chỉ nằm trên máy.
- Cần bên kia sửa hoặc trả lời thì ghi vào mô tả PR của mình, mục "Nhắn bên kia".
- Các tệp hay bị sửa chung: `NHAT-KY.md`, `Client/data/strings.json`, `Client/README.md`, `Client/scripts/island_scene.gd`, `Client/tests/ui_walk.gd`. Sửa ít dòng nhất có thể và không định dạng lại cả tệp.

## Trước khi gộp

1. Gộp `origin/main` mới nhất vào nhánh. Nếu xung đột, giữ phần của cả hai bên; không chọn nguyên một bên để xóa việc của bên kia.
2. Chạy `node GameData/check-all.mjs` và chờ mọi kiểm tra trên GitHub xanh.
3. Chỉ gộp PR của mình.

Mỗi khi `main` hoặc một PR thay đổi, GitHub tự thử gộp các PR đang mở và nhắc ngay trên PR có xung đột mới. Tự kiểm: `node tools/xung-dot/kiem.mjs`.

## Thư mục `B:\wingstolight` trên máy

- Cả thư mục chỉ ở một nhánh tại một thời điểm. Chạy `git status` trước: nếu có thay đổi chưa commit không phải của mình thì dừng, không sửa và hỏi chủ dự án.
- Làm xong thì commit, push, rồi trả thư mục về `main` để `UPDATE.bat` chạy được.
- Không dùng `git reset --hard`, `git clean`, `git checkout -- .`, `git stash drop` hoặc `git push --force`.
- Không xóa, sửa hay chia sẻ `Client/.godot/local-island`: đó là đảo chơi thử của chủ dự án.
