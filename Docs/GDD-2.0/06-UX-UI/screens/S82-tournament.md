# S82 · `tournament` và `tournament_lineup` — Giải đấu mùa (P3, module tắt, đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Luật: `tournament_rules.json` (TOURNAMENT_V1), `tournament_seasons.json` (6 giải xoay vòng), [Catalog 11](../../../GCD-1.0/Catalog/11-TOURNAMENTS.md). Thao tác theo `season_economy_actions.json` T16_01–05 (đăng ký, chụp đội hình, thách đấu, rút, nhận); chưa có mã `UI_*`, đề xuất ở [mục lục §2](README.md#2-thao-tác-mới-đề-xuất).

Chạm đối thủ ở bảng đấu hoặc bảng xếp hạng mở [đội hình đã chụp](S85-lineup-inspect.md); chạm tên mở [hồ sơ người chơi](S84-player-card.md).

## 1. Luật hiển thị lấy từ dữ liệu
| Mục | Giá trị |
|---|---|
| Chu kỳ | 28 ngày: Đăng ký ngày 0–2 · Vòng loại 3–23 · Tứ kết 24 · Bán kết 25 · Chung kết 26 · Tổng kết 27 |
| Hạng đấu | D1 NC 5–9 (rồng tính tối đa cấp 25) · D2 NC 10–17 (cấp 40) · D3 NC 18–25 (cấp 50); khóa theo NC lúc đăng ký |
| Đội | Theo giải: 3, 4 hoặc 5 rồng; là **ảnh chụp**, rồng thật không bị khóa |
| Vòng loại | 3 lượt/ngày, 24 lượt/mùa; cần ≥ 12 trận để xếp hạng; thắng 3 · hòa 1 · thua 0 điểm; gặp cùng người tối đa 2 lần/mùa |
| Chung kết | 8 người mỗi hạng; cặp 1–8, 4–5, 2–7, 3–6; chạy tự động với sự đồng ý lúc đăng ký |
| Phần thưởng | Chỉ danh hiệu và huy hiệu; **không** tài nguyên, không sức mạnh |
| Chiến đấu | Không loot, không mất sức khỏe, không tốn năng lượng, không phí vào |

## 2. Bố cục `tournament`
Đầu: tên giải ("Giải Mầm Xanh · Chiến thuật đội nhỏ · đội 3"), dòng thời gian 6 giai đoạn (giai đoạn hiện tại sáng), hạng đấu của mình. Theo giai đoạn:
| Giai đoạn | Khối chính | Nút |
|---|---|---|
| Đăng ký | Điều kiện ✓/✕, ô tích "Đồng ý cho đội tự thi đấu ở vòng chung kết" | **Đăng ký** (C-14) |
| Vòng loại | Điểm, thắng/hòa/thua, "Lượt hôm nay {n}/3", thứ hạng (khi ≥ 12 trận), bảng xếp hạng | **Thách đấu** · **Đổi đội hình** · **Tập miễn phí** |
| Chung kết | Sơ đồ 8 người, kết quả từng ván (thắng 2/3), nút xem phát lại | — |
| Tổng kết | Danh hiệu nhận được | **Nhận** |

⋯: **Rút khỏi giải** (C-15; sau hạn chót thì "Bỏ cuộc, đối thủ đi tiếp").

## 3. `tournament_lineup`
Như S41 với số ô theo giải; rồng được hiện ở **cấp hiệu lực** ("Cấp 32 → tính cấp 25"), kỹ năng/trang bị vượt cấp hiệu lực hiện gạch "Không dùng ở hạng này". Chụp lại đội được mỗi ngày một lần trước trận xếp hạng đầu tiên.

## 4. Chấp nhận
1. Không phần nào gợi ý chi tiền để thắng giải.
2. Rồng thật vẫn làm việc khác bình thường khi đang có ảnh chụp đội.
3. Không có đối thủ hợp lệ thì không trừ lượt và báo rõ.
