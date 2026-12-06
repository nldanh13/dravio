# S53 · `codex` — Codex loài (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 E5](../UX08-Element-Inventory.md#e5-codex--w40). Hình: [W40](../wireframes/W40.png). Luật: [D20-Detail §6](../../01-Gameplay/D20-Progression-Detail.md), [LORE](../../02-World-Art-Audio/LORE.md).

## 1. Luật hiển thị
30 loài · 210 hình thái tiến hóa · 6 họ cổ. Bốn trạng thái:
| Trạng thái | Ô | Thẻ chi tiết |
|---|---|---|
| Chưa biết | Bóng đen "???" | "Chưa gặp loài này." + gợi ý nơi gặp nếu đã mở vùng đó |
| Đã thấy | Tên + hình | Tên, họ, nguyên tố, nơi gặp; không chỉ số |
| Từng sở hữu | Đầy đủ + nhãn "đã thả" | Đầy đủ, lore |
| Đang có | Đầy đủ + "×n" | Đầy đủ + **Xem rồng** (S30 lọc loài) |

## 2. Bố cục
Thanh trên: ← · "Codex" · lọc (họ, nguyên tố, độ hiếm) · ×. Tab Loài · Tiến hóa. Thanh "Đã mở 14/30 loài · 22/210 hình thái". Lưới ô 160 dp nhóm theo họ (tiêu đề họ 20 sp). Phải: thẻ chi tiết. Dưới: dải mốc thưởng codex + **Nhận**.

## 3. Tab Tiến hóa
Mỗi loài một hàng: dạng gốc → các nhánh E1/E2/E3/EX (ô nhỏ 96 dp); dạng chưa mở là bóng; lần đầu mở một hình thái có quà `EVOLUTION_CODEX` nhận tại đây.

## 4. Tương tác
`UI_codex_species`, `UI_codex_forms`, `UI_codex_filter` (cục bộ); nhận mốc: [Mới] `UI_codex_claim`. Mọi thứ khác chỉ đọc.

## 4a. Khắc lưu niệm (module P4 `archive_commissions`, tắt)
Từ NC 18, thẻ chi tiết loài có nút phụ **Khắc bia phả hệ** (gốc phả hệ đã khám phá) và Túi/Trang bị có **Bệ trưng bày** (trang bị đang có). Mỗi loại 1 lần/tuần; giá ≈ 0,5 ngày vàng + 0,25 ngày đá (bia) hoặc 0,25 ngày vàng + 0,25 ngày gỗ (bệ) theo sản lượng tham chiếu, làm tròn lên 100. Hộp xem trước ghi "Chỉ để lưu niệm, không tăng sức mạnh, không tiêu hủy vật được khắc" → `archive.commit` (L16_04–05).

## 5. Chấp nhận
1. Thả rồng không làm codex lùi trạng thái.
2. Loài chưa biết không lộ tên hay hình.
