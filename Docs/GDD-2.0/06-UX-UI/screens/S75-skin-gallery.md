# S75 · `skin_gallery` và S83 · `landmark_gallery` — Cảnh quan và đại công trình (P4, đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Luật: D18, D21.32, `island_skins.json` (5 cảnh quan), `landmark_projects.json` (4 đại công trình × 10 bậc), `landmark_levels.json`, `optional_expense_rules.json`. Thao tác: `UI_skin_gallery_preview`, `UI_skin_gallery_buy`, `UI_skin_gallery_apply`; đại công trình theo `season_economy_actions.json` (L16_01–03, chưa có mã `UI_*`).

## 1. Cảnh quan — dữ liệu
| Cảnh quan | Nhận bằng | Giá |
|---|---|---|
| Đảo xanh | Mặc định | 0 |
| Bờ đá | Thành tựu ACH_031 | 0 |
| Rừng sương | Cửa hàng | 100 ◇ |
| Bãi cát | Cửa hàng | 150 ◇ |
| Tuyết nhẹ | Sự kiện Đảo tuyết | 0 |

Chỉ đổi hình (mặt đất, bờ, nước, ánh sáng); giữ nguyên lưới, va chạm, đường, sản xuất, chiến đấu. Mỗi gói tải ~12 MB; thiếu tài nguyên hình thì dùng Đảo xanh.

## 2. Cảnh quan — bố cục và luồng
Lưới thẻ 280 × 200 (ảnh xem trước, tên, cách nhận, nhãn "Đang dùng"/"Đã có"/"Khóa"). Chạm → **Xem thử** (`UI_skin_gallery_preview`): đảo đổi tạm, thanh dưới "Đang xem thử {tên}" + **Áp dụng**/**Mua** + **Thoát xem thử**. Mua: C-15 "Mua {tên} với {giá} ◇? Chỉ thay hình." → `UI_skin_gallery_buy` → hỏi "Tải {12} MB?" khi dùng dữ liệu di động → `UI_skin_gallery_apply`. `ASSET_NOT_READY`: "Đang tải hình, dùng tạm Đảo xanh".

Khi cửa hàng tắt (DIR: chưa bán tiền thật), thẻ mua bằng kim cương hiện "Chưa mở bán" và không có nút mua.

## 3. Đại công trình (module tùy chọn, tắt)
4 dự án: Vườn Huyết Thống (thức ăn), Đài Long Vương (đá), Bến Ngọc Cổ (tinh thể), Rừng Kỷ Niệm (gỗ); mỗi dự án 10 bậc, từ NC 18; **không tăng chỉ số**, chỉ đặt lớp trang trí ngoài vùng xây. Chạy 1 dự án mỗi tài khoản, dùng thợ có sẵn, trả khi bắt đầu, hủy hoàn 50%, không bao giờ chặn Nhà chính.

Màn: danh sách 4 dự án (ảnh, bậc hiện tại "{r}/10", tài nguyên trọng tâm). Chạm → thẻ bậc kế: giá đầy đủ, thời gian (ví dụ bậc 1: 24 giờ), "Không tăng sức mạnh", dòng "≈ {d} ngày sản lượng tham chiếu" để người chơi tự cân nhắc. **Xây bậc {r}** → C-14 → bắt đầu. Đang chạy: dùng ô việc C-12 như công trình.

## 4. Chấp nhận
1. Mọi cảnh quan xem thử được miễn phí trước khi mua.
2. Không có hộp quà ngẫu nhiên.
3. Đại công trình luôn ghi "Không tăng sức mạnh" cạnh giá.
