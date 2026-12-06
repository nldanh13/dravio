# S77 · `shop` và S78 · `tower` — Tính năng tắt (đặc tả giữ chỗ)

**Thuộc [khung UX/UI](../README.md).** Luật: DIR (chưa bán tiền thật), D21.31–32, `release_profiles.json`.

## 1. `shop` — tắt
Không có nút ở `release_candidate`. Khi bật trong tương lai: chỉ hàng giá cố định, giá hiện bằng tiền địa phương của cửa hàng, không hộp quà ngẫu nhiên trả tiền, không popup ép mua, hiển thị xác suất nếu luật khu vực yêu cầu. Mọi chỗ trong UI nhắc tới "Cửa hàng" (ví dụ S75) phải đọc cờ này và hiện "Chưa mở bán" thay cho nút mua.

## 2. `tower` — thử nghiệm
Chỉ có trong hồ sơ `experiment_round2`; ở `release_candidate` nút ẩn hẳn. Khi bật: dùng lại S40–S43 với danh sách tầng thay bản đồ màn, "Lượt có thưởng còn {n}" theo D13-Detail §9 (hết lượt vẫn đánh được, không thưởng).

## 3. Chấp nhận
1. Không có nút chết dẫn tới tính năng đang tắt.
