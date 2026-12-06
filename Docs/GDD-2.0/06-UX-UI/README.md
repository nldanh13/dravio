# 06 — Khung UX/UI Dravio

**Phiên bản 1.1 | 2026-12-06.** Bộ khung sườn UX/UI đầy đủ cho bản phát hành đầu (P0 + P1 + 20 màn PvE, theo [DIR](../00-Product/DIR-2026-12-06-Direction.md)), và đặc tả các màn P2–P4 cùng module tùy chọn của GCD 1.6 (đều đang tắt). Bộ này **không thêm luật gameplay**; nó sắp xếp các quyết định đã có (D21, D01–D20, GSD) thành bản thiết kế trước khi dựng: sơ đồ, đặc tả màn, hệ thống thiết kế và wireframe. Bộ này chưa dựng gì trong Unity.

## Đọc theo thứ tự

| # | Tài liệu | Trả lời câu hỏi |
|---|---|---|
| 1 | [UX01 — Nguyên tắc và kiến trúc thông tin](UX01-Principles-IA.md) | Game được tổ chức thế nào, đi từ đâu tới đâu, lớp nào nằm trên lớp nào |
| 2 | [UX02 — Danh mục màn hình](UX02-Screen-Inventory.md) | Có bao nhiêu màn, mã gì, thuộc phase nào, mở từ đâu |
| 3 | [UX03 — Đặc tả từng màn](UX03-Screen-Specs.md) | Bố cục, thành phần, trạng thái, thao tác, lỗi của từng màn |
| 4 | [UX04 — Luồng người dùng](UX04-User-Flows.md) | Người chơi đi qua các màn ra sao trong từng việc |
| 5 | [UX05 — Hệ thống thiết kế](UX05-Design-System.md) | Token màu, chữ, khoảng cách, chuyển động và thư viện thành phần |
| 6 | [UX06 — Trạng thái, phản hồi và câu chữ](UX06-States-Feedback-Copy.md) | Chờ server, lỗi, mất mạng, thông báo, cách viết chữ |
| 7 | [UX07 — Trợ năng và kiểm thử UX](UX07-Accessibility-QA.md) | Checklist duyệt từng màn trước khi merge |
| 8 | [UX08 — Bảng phần tử từng màn và tab](UX08-Element-Inventory.md) | Mọi nút, tab, ô, danh sách của từng màn: nhãn, cỡ, vị trí, trạng thái, khi chạm |
| 9 | [UX09 — Các kho](UX09-Storage-Inventory.md) | Kho tài nguyên, kho trứng, túi đồ, trang bị, đàn rồng, hộp thư chờ |
| 10 | [Đặc tả sâu từng màn](screens/README.md) | Mỗi màn một file: bố cục có kích thước, mọi trạng thái, câu chữ, chuyển động, trường hợp biên, tiêu chí chấp nhận; 55 thao tác và 40 mã màn mới cần thêm vào GSD (gồm 5 màn xem người chơi khác); 9 điểm lệch đã chốt |
| 10b | [UX10 — Camera và khung hình 2.5D](UX10-Camera-2.5D.md) | Giữ rồng 3D, camera cố định góc 2.5D cho đảo, trận, hồ sơ; ảnh chụp/xuất sẵn cho chân dung và bản đồ; chống giật và rồng ở xa đổi sang ảnh |
| 11 | [Bàn giao lập trình UI](handoff/README.md) | Khung nào dùng mẫu nào và cây node; 6 nguồn dữ liệu, kho client, bootstrap/delta/biên nhận; bảng gắn dữ liệu cho từng phần tử của mọi màn P1 (nguồn, định dạng, khi nào cập nhật, khi rỗng); cổng cờ P2–P4; định dạng, bản địa hóa, asset, analytics, lỗi, mất mạng, kiểm thử |
| — | [Wireframe tĩnh](wireframes/README.md) | 70 hình khung 1920 × 1080: cả 50 màn, mọi tab, các kho và hộp thoại |

## Nguồn đúng khi lệch nhau

Theo thứ tự ưu tiên chung trong [README GDD](../README.md): DIR > Consistency 1.3 > IMP > D-spec > Detail/GameData. Trong phạm vi UI:

1. [D21-Interface.md](../03-Tech/D21-Interface.md) (50 quyết định) và [D21-Interface-Detail.md](../03-Tech/D21-Interface-Detail.md) (con số đo được) là nguồn luật.
2. `GameData/GCD-1.0/ui_screens.json`, `screen_actions.json`, `error_catalog.json`, `ux_specs.json` là hợp đồng dữ liệu. Bộ 06 dùng đúng mã màn (`island`, `dragon_profile`…), mã thao tác (`UI_*`) và mã lỗi trong các file này.
3. Bộ 06 thêm **mã màn mới** cho những màn chưa có trong `ui_screens.json` (khởi động, đăng nhập, hộp thư, PvE chi tiết…). Mã mới có tiền tố rõ và được đánh dấu **[Mới]** trong UX02. Khi bản thiết kế được duyệt, thêm chúng vào `ui_screens.json` và `screen_actions.json`.
4. Mockup HTML cũ trong `Simulations/` là tư liệu lịch sử, không phải nguồn (D21.50).

## Quy ước

- **dp** là đơn vị độc lập mật độ của Android (1 dp = dpi/160 px). **sp** là dp cho chữ, có tính phóng chữ.
- Canvas tham chiếu 1920 × 1080 px, khớp theo chiều cao. Trên máy tham chiếu 1080p ~400 dpi, 1 dp ≈ 2,5 px; con số px trong wireframe chỉ để vẽ, **luật là dp**.
- Mã màn: chữ thường, gạch dưới. Mã thành phần: `C-xx`. Mã luồng: `F-xx`. Mã trạng thái chung: `ST-xx`.
- Nhãn **[P1]**, **[P2]**… là phase của tính năng theo D24; màn P2 trở đi chỉ phác khung.
