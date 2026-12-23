# Bàn giao lập trình UI — Wings to Light

**Thuộc [khung UX/UI](../README.md).** Bộ này trả lời ba câu hỏi lập trình viên cần trước khi dựng một màn: **dựng khung gì**, **mỗi ô lấy dữ liệu từ đâu**, và **các quy tắc chung** (định dạng, lỗi, mạng, analytics, kiểm thử). Không thay đổi luật chơi: mọi con số vẫn lấy từ GameData và GDD.

## Nguồn bố cục chuẩn duy nhất

Khi dựng giao diện Unity (kể cả khi giao cho AI), **chỉ dùng [06-UX-UI](../README.md) (UX01–UX10, `screens/`, `wireframes/`) cùng H01–H08 trong thư mục này làm nguồn bố cục**. Các wireframe thô trong GSD-1.0 (`Dravio-Wireframes-1.5.html`, `GameData/GCD-1.0/wireframes.json`) **không phải nguồn chuẩn**: chúng chỉ minh họa action contract, không được dùng để dựng bố cục, kích thước hay thứ tự phần tử. Khi hai nguồn khác nhau, 06-UX-UI và H01–H08 thắng.

## Thứ tự đọc

| File | Nội dung | Dùng khi |
|---|---|---|
| [H01 — Khung](H01-Frames.md) | 6 lớp hiển thị, 7 mẫu khung, cây node chuẩn, mẫu khung của từng màn, router | Dựng prefab và điều hướng |
| [H02 — Mô hình dữ liệu](H02-Data-Model.md) | 6 nguồn dữ liệu, kho client, vòng đời bootstrap/delta/biên nhận, công thức hiển thị, view-model, bảng máy chủ còn thiếu | Dựng tầng dữ liệu |
| [H03 — Gắn dữ liệu: Đảo](H03-Bind-Island.md) | HUD, welcome_back, todo, sổ tài nguyên, panel công trình, danh mục xây, đặt công trình, hồ sơ thủ lĩnh | Dựng màn đảo |
| [H04 — Gắn dữ liệu: Rồng](H04-Bind-Dragons.md) | Đàn rồng, panel rồng, hồ sơ 5 tab, phả hệ, kỹ năng, trang bị, ấp, lai, tiến hóa | Dựng nhóm màn rồng |
| [H05 — Gắn dữ liệu: Chiến đấu và tiến trình](H05-Bind-Combat-Progress.md) | PvE, chuẩn bị, phát lại, kết quả, nhiệm vụ, hành trình, tiến trình, codex, chế tạo | Dựng nhóm màn chiến đấu và tiến trình |
| [H06 — Gắn dữ liệu: Hệ thống, tài khoản, hộp thoại](H06-Bind-System-Account.md) | Khởi động, màn hệ thống, cổng khu vực, tạo thủ lĩnh, hướng dẫn, hộp thoại chung, thư, túi, cài đặt, tài khoản | Dựng lớp hệ thống |
| [H07 — Gắn dữ liệu: P2–P4](H07-Bind-P2-P4.md) | Nguồn dữ liệu và cờ tính năng cho 18 màn phase sau (gồm 5 màn xem người chơi khác) | Chuẩn bị khung, không dựng sớm |
| [H08 — Vấn đề chung](H08-Cross-Cutting.md) | Định dạng số/giờ, bản địa hóa, tài sản, analytics, lỗi, chờ/biên nhận, mất mạng, cờ tính năng, phân trang, mã kiểm thử | Mọi màn |

## Ký hiệu trong bảng gắn dữ liệu

Mỗi dòng: **Mã phần tử** (UX08) · **Nguồn** · **Hiển thị** (định dạng) · **Cập nhật khi** · **Rỗng / lỗi**.

| Ký hiệu | Nghĩa |
|---|---|
| `S:` | Trạng thái máy chủ trong kho client (H02 §2), ví dụ `S:balances.gold` |
| `C:` | Catalog GameData theo `config_version`, ví dụ `C:buildings[type_id].name_vi` |
| `P:` | Kết quả xem trước từ máy chủ, ví dụ `P:egg.hatch_preview.seconds` |
| `R:` | Biên nhận lệnh ghi, ví dụ `R:result.rewards[]` |
| `D:` | Giá trị client tự tính chỉ để hiển thị (H02 §4) |
| `L:` | Cài đặt cục bộ |
| `K:` | Khóa bản địa hóa, ví dụ `K:ui.hud.harvest_all` |
| `→` | Chạm vào: thao tác `UI_*` hoặc màn đích |
| **[ĐX]** | Dữ liệu máy chủ chưa có trong D23, đề xuất ở [H02 §6](H02-Data-Model.md#6-dữ-liệu-máy-chủ-còn-thiếu-cho-ui-đề-xuất-thêm-vào-d23) |

## Quy tắc vàng

1. Thành phần chỉ đọc **view-model**; không gọi mạng, không tự cộng trừ số dư.
2. Mọi lệnh ghi qua CommandBus. Lai, tiến hóa, đánh trận và mua hàng chờ biên nhận trước khi xác nhận kết quả. Khi vẽ đường, gom các ô trong một nét và hiển thị lớp xem trước ngay. Với dọn, ăn và thu hoạch, chỉ đánh dấu mục tiêu đang chờ, cho phép tiếp tục chọn mục tiêu độc lập. Máy chủ tuần tự hóa chi phí trên cùng tài khoản, kiểm tra từng mục và trả kết quả theo ID mục. Retry cùng payload và request_id trả cùng kết quả. Client đối soát từng mục, bỏ xem trước bị từ chối, chỉ cập nhật kho/thưởng từ biên nhận. Sau reconnect đọc lại trạng thái và biên nhận trước khi gửi lại.
3. Nút khóa luôn có lý do; tính năng tắt thì **ẩn** nút, không để nút chết (D21.31).
4. Mỗi node lá mang `ux_id` = mã UX08 để kiểm thử tự động bám được ([H08 §10](H08-Cross-Cutting.md#10-mã-kiểm-thử-và-tiêu-chí-nghiệm-thu)).
