# S42 · `battle_replay` — Phát lại trận (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 D3](../UX08-Element-Inventory.md#d3-battle_replay--w14). Hình: [W14](../wireframes/W14.png). Luật: [D13-Detail §11, §13](../../01-Gameplay/D13-Combat-Detail.md), D21.28–29.

## 1. Nguyên tắc
Kết quả đã tính xong ở server. Phát lại chỉ nội suy vị trí và chạy animation (`attack`, `skill`, `hit`, `defeat`) theo nhật ký 10 bước/giây; không có nút lệnh, không có avatar thủ lĩnh. Tắt app giữa chừng không đổi kết quả.

## 2. Bố cục
Cảnh chiến trường lưới 12 × 8 ô, camera cố định 35°. Trên giữa: đồng hồ trận "1:42" (đếm xuôi tới tối đa 3:00) + thanh HP tổng địch. Trên phải: 1× · 2× · 4× (48 dp mỗi nút) và **Bỏ qua** (64 dp, sát góc). Dưới: 5 thẻ rồng ta (300 × 190 ở khung 1920): chân dung, thanh HP, khiên (lớp trắng trên HP, tối đa 25%), biểu tượng kỹ năng đang thi triển với vòng hồi chiêu.

## 3. Tín hiệu trên cảnh
| Sự kiện | Hình | Chữ | Âm |
|---|---|---|---|
| Sát thương | Số nổi trắng | "-128" | đòn đánh |
| Chí mạng | Số to hơn, vàng | "Chí mạng" | nặng |
| Khắc chế | Viền nguyên tố | "Khắc chế" | — |
| Trạng thái (9 loại) | Biểu tượng trên đầu | tên trạng thái khi áp lần đầu | nhẹ |
| Phản ứng (6 loại) | Hiệu ứng riêng | tên phản ứng | riêng |
| Khống chế | Biểu tượng xích/băng | "Trói"/"Đóng băng" | — |
| Hồi máu | Số xanh "+80" và dấu + | — | nhẹ |
| Gục | Thẻ xám + ✕ | — | ngã |

Giảm chuyển động: tắt rung màn và chớp sáng; số nổi rút còn chí mạng và phản ứng; vẫn giữ chữ.

## 4. Điều khiển
| Hành động | Kết quả |
|---|---|
| Đổi tốc độ | `UI_pve_replay`; nhớ lựa chọn cho lần sau (lưu cục bộ) |
| Bỏ qua | `UI_pve_skip` → S43 ngay, 1 chạm, không xác nhận |
| Chạm thẻ rồng | Bật nhãn tên trên rồng đó 2 giây |
| Back hệ thống | Như Bỏ qua |

## 5. Trường hợp biên
1. Nhật ký không tải được (mạng): hiện kết quả S43 kèm "Không tải được phát lại · Thử lại" ở nút ⟲.
2. Mở lại app sau khi tắt giữa trận: Việc cần làm có "Xem kết quả trận"; kết quả đã ghi.
3. Thiết bị yếu (P50 < 30 FPS): tự giảm hiệu ứng hạt, không đổi tốc độ logic.

## 6. Chấp nhận
1. Không có phần tử nào cho phép tác động vào trận.
2. Bỏ qua luôn hiện và luôn 1 chạm.
3. Mọi tín hiệu có chữ hoặc hình ngoài màu.
