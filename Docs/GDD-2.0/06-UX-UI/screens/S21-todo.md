# S21 · `todo` — Việc cần làm (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Logic: [UX01 §4.1](../UX01-Principles-IA.md#41-việc-cần-làm-todo). Phần tử: [UX08 B3](../UX08-Element-Inventory.md#b3-todo--w02). Hình: [W02](../wireframes/W02.png). Luật: DIR.03 (phiên 5–10 phút), D21-Detail §1.1.

## 1. Mục đích
Trục của phiên ngắn. Mở ra là thấy mọi việc làm được ngay, theo thứ tự đáng làm, và làm luôn hai việc thường nhất (thu hoạch, cho ăn) mà không rời panel.

## 2. Vào và ra
Vào: nút "Việc cần làm" (DP), dòng trong `welcome_back`. Ra: ×, chạm nền đảo, Back, hoặc chạm một dòng điều hướng (panel tự đóng).

## 3. Bố cục
Panel L2 **bên phải**, rộng 560 dp, cao tối đa 45% màn tính từ đáy (nếu > 5 dòng thì panel cao tới 80% và cuộn được — ngoại lệ có chủ ý vì đây là danh sách, cảnh phía trái vẫn thấy). Đầu panel 56 dp: tiêu đề + ×. Dòng 72 dp, cách 8 dp: biểu tượng 48 · nội dung (1 dòng chính 16 sp + 1 dòng phụ 12 sp) · nút bên phải.

## 4. Nguồn dữ liệu và luật sinh dòng
Sinh ở client từ trạng thái đã đồng bộ; không gọi server khi mở. Làm mới khi có receipt hoặc delta mới.

| Ưu tiên | Dòng | Điều kiện hiện | Dòng chính | Dòng phụ | Nút | Kết quả |
|---|---|---|---|---|---|---|
| 1 | Thu hoạch | ≥ 1 công trình đệm ≥ 50% | "{n} công trình đầy hàng" | Tên 3 công trình đầu | **Thu hoạch tất cả** (64) | `UI_island_harvest_all`; dòng biến mất |
| 2 | Cho ăn | ≥ 1 rồng no < 25 | "{n} rồng đói" | "Hiệu quả công việc 50%" hoặc "{k} rồng đang ngủ bảo tồn" | **Cho ăn tất cả** (64) | `UI_island_feed_all` tới no 75, giữ dự trữ 20% |
| 3a | Nhận rồng | Ô ấp xong | "Trứng {loài} đã nở" | — | Nhận | `hatch?slot=` |
| 3b | Nhận tiến hóa | Tiến hóa xong | "{tên} tiến hóa xong" | — | Nhận | `evolve` |
| 3c | Nhận nhiệm vụ | ≥ 1 nhiệm vụ nhận được | "{n} nhiệm vụ có thưởng" | — | Nhận | `quest` tab có thưởng |
| 4 | Thợ rảnh | Thợ rảnh và có ≥ 1 nâng cấp đủ tài nguyên | "Thợ rảnh · đủ tài nguyên nâng {công trình}" | — | Xem | `island?focus=building:<id>` tab Nâng cấp |
| 5 | Ô ấp trống | Ô ấp trống và kho có trứng | "Ô ấp trống · {n} trứng chờ" | — | Ấp | `hatch` |
| 6 | PvE | Còn lượt thưởng lặp hôm nay hoặc có màn mới mở | "PvE còn {n} lượt thưởng" / "Màn mới: {tên}" | — | Đánh | `pve?stage=` |
| 7 | Hộp thư | Có thư chưa nhận | "{n} thư chưa nhận" | — | Mở | `mailbox` |
| 8 | Đàn đầy (chặn) | Đàn đầy và có trứng chờ | "Đàn đã đầy" | "Nâng Tổ rồng để thêm chỗ" | Xem | Tổ rồng tab Nâng cấp |

Mỗi loại tối đa một dòng; tổng tối đa 8 dòng. Chọn "công trình đáng nâng" ở dòng 4: công trình có nhiệm vụ chính đang chờ, nếu không thì công trình rẻ nhất tính theo vàng.

Huy hiệu trên nút HUD = tổng số **dòng** ưu tiên 1–3 (không phải số đối tượng). Không huy hiệu khi chỉ có dòng 4–8.

## 5. Trạng thái
| Trạng thái | Hiện |
|---|---|
| Có việc | Danh sách |
| Một dòng đang chờ server | Nút dòng quay; các dòng khác vẫn dùng được |
| Lỗi một dòng | Dòng rung, dòng phụ đổi thành câu lỗi + việc kế tiếp (ví dụ "Không đủ thức ăn khả dụng · Thu hoạch nông trại") |
| Trống | Minh họa rồng ngủ + "Đảo đang ổn. Việc tiếp theo lúc {giờ}." (giờ gần nhất có đệm ≥ 50% hoặc việc xong) |
| Mất mạng | Nút ghi "Chờ mạng"; nút điều hướng vẫn dùng được |

## 6. Câu chữ
| Khóa | Tiếng Việt |
|---|---|
| `ui.todo.title` | Việc cần làm |
| `ui.todo.harvest` | {n} công trình đầy hàng |
| `ui.todo.feed` | {n} rồng đói |
| `ui.todo.builder` | Thợ rảnh · đủ tài nguyên nâng {tên} |
| `ui.todo.empty` | Đảo đang ổn. Việc tiếp theo lúc {giờ}. |

## 7. Chuyển động
Dòng làm xong: trượt ra phải 200 ms, các dòng dưới dồn lên 150 ms. Tài nguyên bay về HUD như S20 §8.

## 8. Trường hợp biên
1. Thu hoạch tất cả khi một công trình vừa được thu ở máy khác: server trả phần còn lại; dòng vẫn biến mất.
2. Cho ăn tất cả khi thức ăn chỉ đủ một phần: server cho theo thứ tự ưu tiên D06-Detail §2.4; dòng đổi thành "Còn {k} rồng đói · thiếu thức ăn".
3. Panel đang mở khi có việc mới: dòng mới chèn đúng vị trí ưu tiên với hiệu ứng mờ dần; không cuộn danh sách.

## 9. Đo và chấp nhận
Sự kiện `todo_open` (`rows`, `badge`), `todo_row_tap` (`type`, `rank`). M-35: thời gian từ vào đảo tới thao tác có ích đầu tiên ≤ 10 giây.
1. **Khi** có 3 công trình đầy và 2 rồng đói, **thì** 2 dòng đầu là Thu hoạch và Cho ăn, huy hiệu = 2.
2. Hai thao tác này mỗi cái đúng 1 chạm sau khi mở panel.
3. **Khi** không có việc, **thì** không huy hiệu và panel hiện giờ việc kế tiếp chính xác tới phút.
