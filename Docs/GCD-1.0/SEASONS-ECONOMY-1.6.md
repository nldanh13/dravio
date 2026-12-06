# GCD 1.6 — Mùa giải, trị thương và cân bằng nguồn chi

Nguồn main `12dbb9607e2a82be3d5feb678306e1eb46e99c60`. D06 giữ tách HP trận và sức khỏe sinh học, hồi tự nhiên miễn phí; D13/DIR01 giữ server authoritative; D14/DIR02 raid không đổi; D20 mùa 28 ngày. Các module mới đều tắt, không production. Giải đấu P3 độc lập raid, đại công trình P4; trị thương và phí skill P1 chỉ là module thí nghiệm. Mệt mỏi thực chiến là đề xuất riêng, không đổi D06 mặc định.

- [Mùa giải](Catalog/11-TOURNAMENTS.md)
- [Trị thương và toàn bộ giá](Catalog/12-TREATMENT-COSTS.md)
- [Mô phỏng 365 ngày](../../GameData/GCD-1.0/simulate-season-economy-365.mjs)

## Kết quả 12 kịch bản

| Phiên/ngày | Tham gia chi tiêu | Ngày HQ25 | Vàng cuối năm | Thức ăn cuối năm | Cấp đại công trình hoàn thành |
| --- | --- | --- | --- | --- | --- |
| 2 | none | 196 | 65.883.973 | 4.254.494 | 0 |
| 2 | low | 197 | 45.229.348 | 3.865.045 | 26 |
| 2 | medium | 196 | 13.992.633 | 4.156.257 | 40 |
| 2 | high | 196,5 | 13.010.856 | 4.241.126 | 40 |
| 3 | none | 190,67 | 67.650.399 | 4.330.006 | 0 |
| 3 | low | 192 | 46.857.926 | 4.099.867 | 26 |
| 3 | medium | 190,67 | 15.749.335 | 4.282.749 | 40 |
| 3 | high | 190,67 | 14.762.423 | 4.322.542 | 40 |
| 4 | none | 191 | 67.804.327 | 4.367.762 | 0 |
| 4 | low | 191 | 45.448.889 | 4.188.714 | 27 |
| 4 | medium | 192,75 | 15.633.913 | 4.315.313 | 40 |
| 4 | high | 191 | 14.960.749 | 4.360.919 | 40 |

12 deterministic budget stress scenarios from existing 365-day model; all active playstyle; participation variants purchase optional landmark jobs with one builder, wallet reserve, and synthetic healing/skill fee budgets; no actual heal demand/skill books, no ownership model, no archive commissions. No player behavior inference.

Ở 3 phiên/ngày, none 67.650.399 vàng; medium 15.749.335; high 14.762.423. Kịch bản không tham gia khớp mô hình 1.5. Chênh lệch không chứng minh hành vi thật; chi mỹ phẩm hữu hạn, không thể cân bằng dài hạn chỉ bằng cách này. Chi tiêu trị thương/skill chỉ giả lập ngân sách, không xác nhận có đủ rồng bị thương/sách. Food sink thay thế một phần ngân sách XP, không phải toàn bộ giảm trực tiếp tồn kho. Nghiên cứu, gear, trade, raid, nguồn/sink chưa mô phỏng đầy đủ. Cần mô hình kinh tế 2+ năm và nghiệm thu người chơi trước khi khóa giá.

## Kiểm tra

- PASS: six 28-day tournament definitions
- PASS: phases contiguous exactly 28 days
- PASS: tournament title IDs unique and valid
- PASS: 60 treatment price examples
- PASS: free recovery preserved and no HP coupling
- PASS: 40 finite positive cost landmark levels
- PASS: optional modules all off
- PASS: tournament mints no resources
- PASS: baseline replay exact
- PASS: all scenario balances nonnegative
- PASS: landmark rank bounded
- PASS: no mandatory project spending
- PASS: 10000 healing arithmetic cases
- PASS: 325 qualifier point combinations
- PASS: tournament caps and bracket seeding valid
- PASS: new endpoint contract identifiers unique
- PASS: treatment free path and exertion trial opt-out

17 ca acceptance thiết kế, chưa chạy runtime. Chưa triển khai Unity/Supabase, không mở mùa giải live. Phát hiện luật thắng raid trong pvp_rules.json khác D13.33; không sửa raid trong PR này, tournament tách riêng. Chỉ số chi phí, tên mùa, hạng, phần thưởng và landmark là lựa chọn tác giả.
