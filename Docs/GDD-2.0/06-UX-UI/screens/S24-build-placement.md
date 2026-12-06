# S24–S25 · `build_catalog` và `placement` — Xây, đặt, sửa đảo (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Tổng quát: [UX03 §9](../UX03-Screen-Specs.md#9-build_catalog-và-placement). Phần tử: [UX08 B6, B7](../UX08-Element-Inventory.md#b6-build_catalog--w22). Hình: [W22](../wireframes/W22.png), [W04](../wireframes/W04.png). Luật: D03 (đường, trang trí, bố cục), D04, D21.08–10.

## 1. `build_catalog`

### 1.1 Bố cục
Màn toàn phần. Thanh trên: ← · "Xây" · "Thợ rảnh 1/2" · ×. Dưới là 5 tab ngang 56 dp. Nội dung: lưới thẻ 240 × 300 dp **cuộn ngang** một hàng (màn ngang nên cuộn ngang tự nhiên hơn), 5 thẻ thấy cùng lúc trên 16:9.

### 1.2 Tab và nội dung
| Tab | Gồm | Ghi chú |
|---|---|---|
| Sản xuất | Nông trại, mỏ vàng, xưởng gỗ, mỏ đá, mỏ tinh thể | Số "đã xây/tối đa" theo nhà chính (nông trại 2 từ nhà chính 10) |
| Rồng | Tổ rồng (chỉ di chuyển, có sẵn) | Thẻ "Đã có" |
| Kho | Kho cơ bản, kho tinh thể | |
| Trang trí | Cơ bản, theo thời đại, đặc biệt (◇), thành tựu | Không giới hạn số lượng (D03.29); thẻ thành tựu "Không bán · nhận từ …" |
| Đường | Vật liệu theo thời đại | Mở **chế độ lát đường** (§3) thay vì đặt một vật |

### 1.3 Thẻ
Ảnh · tên · giá (biểu tượng + số, số thiếu đỏ + ✕) · thời gian ("Xong ngay" nếu dưới ngưỡng miễn phí) · "1/2". Trạng thái: **mở** · **khóa** (ảnh xám + "Nhà chính {n}") · **đủ số lượng** (mờ, "Đã đủ") · **mới** (chấm "Mới" lần đầu thấy). Chạm thẻ khóa → toast lý do, không vào đặt.

### 1.4 Sắp xếp mặc định
Mở được và đủ tài nguyên trước; rồi mở được nhưng thiếu; rồi khóa theo cấp nhà chính tăng dần.

## 2. `placement` — đặt một công trình

### 2.1 Bố cục
HUD ẩn. Thẻ thông tin TT (360 × 96): tên, giá, thời gian, "Kéo để di chuyển". Thanh dưới phải: **Xoay** (48) · **Hủy** (48) · **Đặt** (64, sát góc). Lưới ô hiện mờ trên toàn vùng đã mở.

### 2.2 Vị trí đầu tiên
Ô trống hợp lệ gần **tâm màn** nhất; nếu không có trong khung nhìn, camera bay tới ô hợp lệ gần nhà chính nhất.

### 2.3 Kéo
Công trình theo ngón tay, **lệch lên 48 dp** để ngón tay không che; snap ô mỗi khi qua nửa ô; rung 10 ms mỗi lần snap (nếu bật). Kéo sát mép màn 32 dp → camera tự pan 200 dp/giây.

### 2.4 Hợp lệ
| Kết quả | Hình | Chữ |
|---|---|---|
| Hợp lệ | Viền lục + ✓ | "Hợp lệ" |
| Chồng công trình | Viền đỏ + ✕ | "Chồng lên {tên}" |
| Chồng đường | Viền đỏ + ✕ | "Chồng lên đường" |
| Chồng chướng ngại | Viền đỏ + ✕ | "Có {cây/đá} · dọn trước" |
| Ngoài vùng | Viền đỏ + ✕ | "Ngoài đảo" |
| Vùng đang mở rộng | Viền đỏ + ✕ | "Vùng chưa mở xong" |

Nút **Đặt** khóa khi không hợp lệ; chạm vào vẫn nói lý do.

### 2.5 Gửi
Đặt → `UI_building_build` (`def_id, x, y, rotation`). Chờ: công trình bán trong suốt + vòng xoay. Receipt: giàn giáo, thợ chạy tới, thoát chế độ, camera giữ nguyên. Lỗi `CELL_OCCUPIED` (ví dụ chướng ngại vừa tái sinh): ở lại chế độ đặt, viền đỏ + lý do.

## 3. Chế độ lát đường (D03 §3)
- Chạm từng ô hoặc **kéo** để vẽ một đường thẳng/gấp khúc; ô đã chọn hiện viền lục.
- Thẻ TT cập nhật "{n} ô · ● {giá}".
- Nút: **Hoàn tác ô cuối** · **Xóa chọn** · **Lát** (64). Không cần thợ, xong ngay.
- Chế độ **Gỡ đường**: công tắc trên thanh dưới; chạm ô đường để gỡ (hoàn theo D03).
- Thao tác mới: `UI_island_place_road`, `UI_island_remove_road`.

## 4. Di chuyển công trình đã có
Giữ 0,5 giây trên công trình hoặc nút "Di chuyển" trong panel → cùng chế độ đặt, thẻ TT ghi "Di chuyển {tên} · miễn phí". Đang xây/nâng vẫn di chuyển được, tiến độ không đổi (D03 §4). Thao tác mới: `UI_building_move`.

## 5. Chế độ sửa đảo (bố cục, P3)
Khung cho sau: thanh trên "Bố cục 1 (đang dùng) ▾"; nút **Cất tất cả**, ngăn kéo công trình đã cất ở dưới (công trình cất vẫn sản xuất); **Lưu** kiểm tra đủ công trình chức năng; đổi bố cục hoạt động có thời gian chờ 24 giờ hiện rõ; không có nút mua ô bố cục (D21.10).

## 6. Câu chữ
| Khóa | Tiếng Việt |
|---|---|
| `ui.place.drag_hint` | Kéo để di chuyển |
| `ui.place.valid` | Hợp lệ |
| `ui.place.overlap_building` | Chồng lên {tên} |
| `ui.place.overlap_road` | Chồng lên đường |
| `ui.place.obstacle` | Có {vật} · dọn trước |
| `ui.place.outside` | Ngoài đảo |
| `ui.place.confirm` | Đặt |
| `ui.road.count` | {n} ô · {giá} |

## 7. Trường hợp biên
1. Thoát app giữa chế độ đặt: không có gì được gửi; mở lại về đảo bình thường.
2. Tài nguyên giảm (máy khác tiêu) khi đang đặt: chạm Đặt nhận `INSUFFICIENT` → C-16; vị trí giữ nguyên.
3. Đặt trang trí đặc biệt (◇): luôn qua `confirm_cost`.

## 8. Chấp nhận
1. Xây công trình mới tối đa 4 chạm từ đảo (Xây → thẻ → kéo → Đặt).
2. Ở vị trí không hợp lệ, không có lệnh nào được gửi và lý do luôn hiện bằng chữ.
3. Ngón tay không che công trình đang kéo trên máy 6 inch.
