# S43 · `pve_result` — Kết quả trận (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 D4](../UX08-Element-Inventory.md#d4-pve_result--w16-w34). Hình: [W16](../wireframes/W16.png), [W34](../wireframes/W34.png). Luật: D13-Detail §9, `pve_stages.json`. Thao tác GSD: `UI_pve_result_replay` (⟲ Xem lại), `UI_pve_result_skip`, `UI_pve_result_back` (Về đảo).

## 1. Bố cục (hộp L4, 560 × 360 dp)
Trên: "Thắng" hoặc "Thua" (40 sp) + biểu tượng (cờ/khiên vỡ) + thời gian trận. ⟲ Xem lại ở góc trên phải. Giữa: phần thưởng (C-18) và XP mỗi rồng. Dưới: nút.

## 2. Nội dung theo kết quả
| Khối | Thắng lần đầu | Thắng lặp, còn lượt | Thắng lặp, hết lượt | Thua |
|---|---|---|---|---|
| Thưởng | `first_win` đầy đủ; trứng hiện thẻ riêng "Trứng {loài} · đã vào kho trứng" | `repeat_win` | "Hết thưởng lặp hôm nay" | Không có |
| XP | Mỗi rồng: chân dung + "+630 XP" + thanh; lên cấp: chip "Lên cấp {n}" | như trái | theo dữ liệu | Không có |
| Lượt | — | "Thưởng lặp còn {n}/3" | "0/3 · làm mới sau {t}" | — |
| Gợi ý | — | — | — | Một câu khách quan: nguyên tố ("Kẻ địch hệ Thủy mạnh hơn rồng hệ Hỏa") hoặc cấp ("Cấp gợi ý 21, đội trung bình 17") |
| Nút chính | **Màn kế tiếp** | **Đánh lại** | **Về đảo** | **Đánh lại** |
| Nút phụ | Đánh lại · Về đảo | Về đảo | Đánh lại | Đổi đội · Về đảo |

Kho trứng đầy khi thắng lần đầu: trứng vào hộp thư, dòng "Kho trứng đầy · trứng gửi vào hộp thư".

## 3. Chuyển động
Tiêu đề phóng 0,9 → 1 trong 200 ms; phần thưởng hiện lần lượt 80 ms mỗi món; thanh XP chạy 600 ms. Chạm bất kỳ đâu để hiện hết ngay. Không có hoạt ảnh buồn kéo dài khi thua.

## 3b. Đóng góp và phản ứng (phần thưởng cảm xúc)
Từ receipt (ứng viên V4 `contributions`): tối đa 5 hàng đóng góp theo slot với thanh ngang cùng thang đo. Nếu có phản ứng được áp dụng thật, thẻ **"Phản ứng đã kích hoạt"** (icon, số lần, rồng kích hoạt) hiện ngay dưới tiêu đề với nhịp sáng 200 ms, kể cả khi thua; nút "Xem lại khoảnh khắc" tua replay S42 tới tick phản ứng đầu tiên, không gửi lại resolve. Không MVP, không điểm sức mạnh. Chi tiết: [EMOTIONAL_REWARD_V1 §4](../EMOTIONAL-REWARD-P1.md).

## 4. Câu chữ
`ui.result.win` "Thắng" · `ui.result.lose` "Thua" · `ui.result.egg` "Trứng {loài} · đã vào kho trứng" · `ui.result.egg_mail` "Kho trứng đầy · trứng gửi vào hộp thư" · `ui.result.no_repeat` "Hết thưởng lặp hôm nay" · `ui.result.tip_element` "Kẻ địch hệ {a} mạnh hơn rồng hệ {b}".

## 5. Chấp nhận
1. Gợi ý khi thua không bao giờ nhắc mua hay kim cương.
2. Kết quả khớp số dư HUD ngay khi hộp mở (receipt từ cùng `request_id`).
3. Thua không trừ tài nguyên nào.

## COMBAT_READINESS_V1 (ứng viên)
Phân biệt thua do toàn đội gục và hết giờ; timeout nêu HP địch còn lại, sát thương thực, hồi máu và shield absorbed nếu receipt có dữ liệu; không suy diễn HP sinh học hoặc bán hàng. Gợi ý thử rồng tấn công, đổi chiến thuật hoặc nâng cấp qua đường F2P. Skip không đổi receipt. Chưa thay endpoint/action/runtime; [QUALITY_GATE_V2](../../00-Product/QUALITY-GATE-V2.md).
