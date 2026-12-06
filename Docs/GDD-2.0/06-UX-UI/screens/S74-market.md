# S74 · `market` và S81 · `breed_contract` — Chợ và hợp đồng lai (P3, đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Luật: D17, D21.17, D21.32, `market_rules.json`. Thao tác chợ: `UI_market_filter`, `UI_market_list`, `UI_market_preview`, `UI_market_buy`, `UI_market_cancel`. Hợp đồng lai: `UI_breed_contract_preview`, `UI_breed_contract_confirm`, `UI_breed_contract_cancel`.

## 1. Luật hiển thị lấy từ dữ liệu
| Mục | Giá trị |
|---|---|
| Mở | NC 10, đã liên kết, xong hướng dẫn, khu vực cho phép; công trình Chợ (BLD_016) |
| Hàng được bán | Gỗ (100–10.000, bước 50, 1–4 vàng/đơn vị) · Đá (1–5) · Thức ăn (100–15.000, 1–3) · Tinh thể (NC 15, cờ phụ tắt; 10–500, 12–36) |
| Cấm | Kim cương, rồng, trứng, trang bị, vật phẩm khóa, bán cho chính mình |
| Đăng bán | Tối đa 5 tin; phí đăng 10 vàng; hết hạn 24 giờ |
| Phí bán | 5% (làm tròn xuống) |
| Giới hạn | 10 giao dịch thành công/ngày; tổng bán theo NC: 10.000 · 50.000 · 150.000 · 300.000 vàng |
| Lịch sử | 30 ngày |

## 2. Bố cục chợ
Tab **Mua** · **Bán** · **Tin của tôi** · **Lịch sử**. Trên: lọc tài nguyên, sắp xếp theo giá. Dòng tin 72 dp: tài nguyên, số lượng, giá/đơn vị, người bán (tên, không lộ đảo), thời gian còn. Dải trên cùng: "Giao dịch hôm nay {n}/10 · Đã bán {x}/{trần} vàng".

## 3. Mua
Chọn tin → hộp: C-23 số lượng (theo bước), **tự gọi** `UI_market_preview` → tổng vàng, số dư sau. **Mua** → C-15 (không hoàn tác) → `UI_market_buy`. `PRICE_CHANGED`/hết hàng: hộp hiện giá mới tô vàng, cần xác nhận lại. Không có nút "mua nhanh không xem".

## 4. Bán
Chọn tài nguyên → C-23 số lượng, ô giá/đơn vị với giới hạn min–max hiển thị; dòng "Nhận về {gộp} − phí 5% {phí} = {thực nhận}" và "Phí đăng 10 vàng". **Đăng** → C-14 → `UI_market_list`. Tin bị chặn (số dư giảm vì bị cướp): nhãn "Bị chặn · thiếu {n}" + **Bổ sung** / **Giảm số lượng** / **Hủy tin** (`UI_market_cancel`, hoàn phần chưa bán, không hoàn phí đăng).

## 5. `breed_contract` (cờ phụ `cross_player_breed`, tắt)
Từ S37: tab **Hợp đồng**. Chọn rồng của mình + rồng đối tác (từ danh sách bạn/hội), ai giữ trứng, phí vàng → `UI_breed_contract_preview` (dự báo như S37, giá chia hai bên) → **Gửi đề nghị** → bên kia nhận hộp so sánh và **Đồng ý** → `UI_breed_contract_confirm`. Bên gửi có **Rút yêu cầu** trước khi được nhận. Cả hai nhận biên nhận giống nhau trong Hộp thư.

## 6. Chấp nhận
1. Không giao dịch nào dùng kim cương hay tiền thật.
2. Phí và số thực nhận luôn hiện trước khi đăng.
3. Giá đổi giữa lúc xem và lúc mua luôn bắt xác nhận lại.
