# S76 · `events` — Sự kiện (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Luật: [D20-Detail §8](../../01-Gameplay/D20-Progression-Detail.md#8-sự-kiện-theo-thời-hạn), `event_catalog.json`. Thao tác: `UI_events_detail`, `UI_events_claim`.

## 1. Luật hiển thị lấy từ dữ liệu
| Sự kiện | Phase | Kiểu | Hiển thị chính |
|---|---|---|---|
| Cuối tuần nghiên cứu | P2 | Giảm thời gian 20% khi **bắt đầu** nghiên cứu | Banner + chip "-20%" trên thẻ nghiên cứu; không có mốc |
| Mùa thu hoạch | P4 | Điểm: 100 thức ăn = 1 điểm (≤ 20/ngày), thắng PvE có thưởng = 5 điểm (≤ 15/ngày) | Thanh điểm, mốc 20 · 60 · 120 |
| Tuần chăm rồng, Đảo tuyết | P4 | Theo danh mục | Như trên |

Chung: theo giờ UTC; thưởng đã đạt **không mất**, hết hạn thì 7 ngày nhận nốt rồi tự vào hộp thư; không có vé trả phí.

## 2. Đường vào
Nút sự kiện ở cụm phải HUD chỉ hiện khi có sự kiện đang chạy (không để nút chết). Banner đầu phiên một lần mỗi sự kiện.

## 3. Bố cục
Trái: danh sách sự kiện đang chạy và sắp tới (thẻ 88 dp, thời gian còn "Còn 3n 4g"). Phải: ảnh, mô tả một câu, **cách kiếm điểm** (từng quy tắc + "hôm nay {a}/{trần}"), thanh mốc (C-10 với rương), danh sách mốc: thưởng + **Nhận** (`UI_events_claim`, không hộp xác nhận — xem [chốt](README.md#3-các-điểm-đã-chốt)).

## 4. Chấp nhận
1. Không đếm ngược đỏ, không câu "sắp mất".
2. Hiệu ứng giảm thời gian ghi rõ "áp khi bắt đầu".
