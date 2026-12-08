# S41 · `pve_prep` — Chuẩn bị trận (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 D2](../UX08-Element-Inventory.md#d2-pve_prep--w13). Hình: [W13](../wireframes/W13.png). Luật: [D13-Detail §4, §7](../../01-Gameplay/D13-Combat-Detail.md), D13.04, D13.18.

## 1. Đầu vào gửi server
Chỉ `dragon_id`, `position` (0–4), `tactics` (`target_priority`, `skill_order` mỗi rồng), `encounter_id`, `request_id`. Mọi chỉ số do server khóa — UI không gửi số.

## 2. Bố cục
Thanh trên: ← · "{tên màn}" · ×. Trên trái: 5 ô vị trí (220 × 280 dp mỗi ô ở khung 1920, xếp như `player_positions` của chiến trường: 3 cột trước, 2 cột sau) với nhãn "Trước/Sau" **chỉ để bố trí**. Dưới: hàng rồng khả dụng cuộn ngang (thẻ 180 dp). Phải: thẻ kẻ địch + chiến thuật. DP: **Đánh** (64).

## 3. Ô vị trí
| Trạng thái | Hiện |
|---|---|
| Trống | "+" và số vị trí |
| Có rồng | Chân dung, cấp, nguyên tố (chip chữ), HP %, 5 biểu tượng kỹ năng đang trang bị |
| Lỗi | Viền đỏ + "!" + câu ("Rồng đang bận") khi rồng đổi trạng thái sau khi chọn |

Kéo ô ↔ ô để đổi vị trí; kéo ô ra hàng dưới để bỏ; chạm rồng ở hàng dưới → vào ô trống đầu tiên (`UI_pve_lineup`).

## 4. Hàng rồng khả dụng
Sắp xếp mặc định: sức mạnh giảm dần; lọc nguyên tố. Rồng không dùng được hiện mờ và **một** lý do theo thứ tự: Đang tiến hóa · Đang làm việc/đi xa · Chưa đủ tuổi ({tuổi} cần) · Sức khỏe dưới 40 · Đã trong đội. Chạm rồng mờ → toast lý do + "Gọi về" nếu là việc trên đảo.

## 5. Thẻ kẻ địch và khắc chế
Danh sách kẻ địch (biểu tượng, tên, cấp, nguyên tố). Dưới mỗi rồng trong đội, chip so sánh nguyên tố với kẻ địch chính: "Mạnh hơn ▲" / "Yếu hơn ▼" / "Ngang" — chữ + mũi tên, không chỉ màu. Không có "điểm sức mạnh đề xuất" hay nút "tự xếp đội tối ưu".

## 5b. Phản ứng nguyên tố (phần thưởng cảm xúc)
Khi một cặp trong đội có thể tạo phản ứng (`element_rules.reactions`), nối hai ô bằng dải sáng mảnh hai màu, giữa có icon phản ứng; tối đa 2 thẻ gợi ý có nhãn **"Có thể"**. Khi vừa mở ra phản ứng mới lúc kéo rồng vào ô: dải sáng chạy 300 ms kèm âm "khớp". Điều kiện hiển thị theo [Game Feel §5](../GAME_FEEL_SPECS.md); trình bày theo [EMOTIONAL_REWARD_V1 §3](../EMOTIONAL-REWARD-P1.md). Không dự báo thắng, không tự xếp đội.

## 6. Chiến thuật
Menu "Mục tiêu: Gần nhất ▾" áp cho cả đội (mặc định), mở rộng "Từng rồng" để đặt riêng. Lựa chọn và giải thích một dòng:
| Mã | Nhãn | Giải thích |
|---|---|---|
| `nearest` | Gần nhất | Đánh kẻ địch gần nhất |
| `lowest_hp` | Máu thấp nhất | Kết liễu kẻ yếu |
| `strongest` | Mạnh nhất | Nhắm kẻ có tấn công cao nhất |
| `protect_ally` | Bảo vệ đồng đội | Đánh kẻ đang nhắm đồng đội yếu nhất |

Thứ tự kỹ năng (`skill_order`): danh sách kéo thả các kỹ năng chủ động đã trang bị; mặc định theo thứ tự ô. Gửi bằng `UI_pve_tactics` (lưu cục bộ, đi kèm lệnh Đánh).

## 7. Nút Đánh
Khóa khi đội trống ("Chọn ít nhất 1 rồng"). Đội ít hơn gợi ý: không chặn, chỉ hiện chữ vàng "Ít hơn số rồng gợi ý ({n})". Chạm → trạng thái chờ (vòng xoay trong nút, không đổi kích thước) → `battle.resolve` p95 ≤ 1,5 giây → S42. Lỗi `LINEUP_INVALID`/`DRAGON_INELIGIBLE`: đánh dấu ô lỗi, không mất lượt. `VERSION_MISMATCH`: hộp "Cần tải dữ liệu mới" → tải lại rồi giữ đội.

## 8. Chấp nhận
1. Đội lần trước luôn nạp sẵn; đánh lại ≤ 1 chạm trên màn này.
2. Không có gợi ý mua hay tự xếp đội.
3. Mọi rồng mờ có lý do đọc được.


**BATTLE_TX_V1:** pending/timeout không phải thất bại hay thắng. Giữ request_id và đội hình đã gửi; disable tạo trận khác, retry cùng ID theo retry_after_ms hoặc resume qua bootstrap/delta. Chỉ sang S42 khi terminal committed có replay; BATTLE_ABORTED hiển thị lỗi hệ thống, không tính thua, refresh và cho đánh lại sau terminal. BATTLE_BUSY hướng tới trận đang xử lý, không tạo ID mới tự động. [Hợp đồng](../../03-Tech/D23-Battle-Transaction-Contract.md).
