# GCD 1.2 — bổ sung chiều sâu

> Tài liệu lịch sử. Các mâu thuẫn Sữa rồng, research và gate được cập nhật tại [Consistency 1.3](CONSISTENCY-1.3.md).

Giữ GDD làm luật ưu tiên. Không đổi cờ production, không triển khai Unity/Supabase.

| Nhóm | Bổ sung |
|---|---|
| Rồng | 30 hồ sơ tên tiếng Anh, lore, giải phẫu, palette, hành vi, âm thanh, rig và LOD |
| Tiến hóa | 210 brief hình thái, không đổi kích thước/hitbox; cần concept review |
| Trứng | sức chứa, slot, trạng thái và entitlement khi đầy |
| Vật phẩm | 88 hồ sơ sử dụng, thêm đá cường hóa và nguồn |
| Gear | sửa cấp mở ô 5/15/25, chỉ số công, ô khảm và bảng chi phí +1..10 theo D05 |
| Công trình | 17 hồ sơ tương tác, các mốc visual |
| Kỹ năng | 60 effect spec có đơn vị, stacking, pity và VFX/SFX |
| Nguyên tố | affinity, mastery, synergy, 6 reaction |
| XP | 64 cấp rồng và 50 cấp thủ lĩnh |
| GSD | 51 hợp đồng thao tác, 43 lỗi, 20 test case |

Kiểm tra trong vòng này: 15 phép kiểm tra tĩnh PASS. Không phải bằng chứng cân bằng hoặc test thực tế.

## Chưa chốt

- Hồ sơ visual vẫn là text brief; không có model/animation/audio được sản xuất. Thiết kế tiến hóa dùng motif theo loài/nhánh, cần phân biệt rõ hơn bằng concept.
- Bổ sung 9 gear Legendary–Primordial (tổng 49) và 46 đường nâng rarity có đầu ra cụ thể. Các bậc cao giữ P2 tắt; chỉ số thử nghiệm.
- D06 có Sữa rồng, D19.31 cấm thức ăn đặc biệt; đánh dấu xung đột cần quyết định, không đưa vào production tự động.
- Cần giải quyết số node research 49/50, toàn bộ P2–P4, balance skill/gear, engine combat, mô phỏng kinh tế đa hệ, review pháp lý và test người chơi.
- Tên tiếng Anh, palette, chi tiết anatomy, UI và một số giá trị gear/nguồn item là đề xuất tác giả, chưa được xác nhận riêng.

Xem [GSD](../GSD-1.0/README.md) và [GBD](../GBD-1.0/README.md).

## Kiểm tra catalog và proxy chiến đấu

- [validate-catalog.mjs](../../GameData/GCD-1.0/validate-catalog.mjs) — kiểm tra ID/tham chiếu/ô gear: PASS trong phép kiểm tra cùng logic JS.
- [simulate-combat-proxy.mjs](../../GameData/GCD-1.0/simulate-combat-proxy.mjs) — 60 kịch bản đòn thường, 56 thắng, 10 trong khoảng 30–90s. Không có skill, gear, pathing, reaction, kháng hay RNG. Không coi đây là win rate thực tế hay engine hoàn chỉnh. Không tự chỉnh difficulty theo proxy.
