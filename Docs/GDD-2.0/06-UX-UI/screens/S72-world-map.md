# S72 · `world_map` và S79 · `expedition` — Quần đảo và đoàn viễn chinh (P2, đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Luật: D15, D21.26, `mission_rules.json`, `world_regions.json` (REG_001 Quần đảo Mầm Xanh, 4 × 3 chunk 8 ô), `world_pois.json` (24 điểm), `world_routes.json` (26 tuyến). Thao tác: `UI_world_map_select`, `UI_world_map_preview`, `UI_expedition_start`, `UI_expedition_recall`, `UI_expedition_claim`.

Thiết kế chính tấm bản đồ (không gian, vùng cảnh, 3 mức zoom, biểu tượng, sương mù, đoàn, hiệu năng) ở [Thiết kế bản đồ thế giới](S72-world-map-design.md); điều kiện mở còn lệch dữ liệu, xem [§12 ở đó](S72-world-map-design.md#12-điểm-lệch-cần-chốt).

## 1. Luật hiển thị lấy từ dữ liệu
| Mục | Giá trị |
|---|---|
| Mở | P2 bật và Nhà chính ≥ 3 (`entry_hq = 3`, `require_bench_building = false`); không yêu cầu Bến viễn chinh BLD_015 |
| Số đoàn | NC 3: 1 · 8: 2 · 13: 3 · 18: 4 · 23: 5 |
| Rồng mỗi đoàn | NC 3: 2 · NC 10: 3 (đoàn chiến đấu tối đa 5) |
| Điều kiện rồng | ≥ Thiếu niên, sức khỏe ≥ 40, năng lượng ≥ 40 để xuất phát; tốn 8 năng lượng/giờ |
| Tốc độ | Mọi rồng bay 30 ô/giờ, cả trên biển lẫn trên đất ([D15 — Di chuyển trên biển](../../01-Gameplay/D15-Sea-Travel.md)) |
| Sức tải | 40/60/80/100/120 mỗi cấp theo sao khai thác; tốc độ khai thác ×1–1,6 |
| Thời gian làm tối đa | 8 giờ |
| Dừng | Đầy hàng, hết mỏ, giữ năng lượng về, hết giờ, thu hồi, mất quyền vào |
| Điểm | 18 mỏ tài nguyên, bến nhà, đảo NPC, di tích (NC 10), đài quan sát (NC 18), bãi góp sức (NC 13), đảo hội ngộ (NC 22) |

## 2. Bố cục `world_map`
Toàn màn, pan/zoom (2 ngón), sương mù theo tài khoản. Trên: ← · "Quần đảo Mầm Xanh" · lọc điểm (Tài nguyên theo loại · NPC · Di tích · Đoàn của tôi) · ×. Dưới trái: dải đoàn (mỗi đoàn một chip 56 dp: biểu tượng trạng thái + ETA). Chạm điểm → panel phải 480 dp: tên, loại, tài nguyên còn "{n}/1.200", hồi lại sau "{t}", ai đang khai thác ("Đang có đoàn" — không lộ tên ở P2), khoảng cách, nút **Gửi đoàn**. Chỉ dựng marker trong khung nhìn.

Đảo của bạn bè và thành viên cùng hội cũng hiện trên bản đồ; chạm vào mở thẻ đảo [S88 `map_island_card`](S87-island-visit.md#1-s88-map_island_card--chạm-một-đảo-trên-bản-đồ-quần-đảo). Đảo người lạ không hiện.

## 3. Màn chuẩn bị đoàn (`expedition`, bước 1)
Chọn loại: **Khai thác** · **Do thám** (1 rồng) · **Chiến đấu** (tới 5 rồng) · Dịch vụ (P3, ẩn). Ô rồng theo giới hạn; danh sách rồng mờ kèm lý do (đói, mệt, đang bận, chưa đủ tuổi, sức khỏe < 40). Chọn xong tự gọi `UI_world_map_preview` → khối xem trước: đường đi trên bản đồ (nét đứt), **ETA đi** (cả đoàn bay), thời gian làm dự kiến, sức tải, năng lượng dùng và giữ để về, lý do dừng dự kiến. **Xuất phát** → `confirm_cost` (dù không tốn tài nguyên, xác nhận vì rồng bị khóa nhiều giờ) → `UI_expedition_start`.

## 4. Theo dõi và kết thúc
| Trạng thái | Chip đoàn | Panel đoàn |
|---|---|---|
| Đang đi | 🕊 + ETA | Đường, vị trí, **Thu hồi** |
| Đang làm | ⛏ + "{hàng}/{tải}" | Tiến độ, lý do sẽ dừng, **Thu hồi** |
| Gặp chuyện | ⚠ | Mô tả sự kiện, kết quả do server tính |
| Đang về | ↩ + ETA | Hàng đang chở |
| Xong | ✓ chấm | **Nhận hàng** → `UI_expedition_claim` → C-18, rồng mở khóa |

Thu hồi → C-15 "Đoàn quay về ngay, giữ hàng đã khai thác" → `UI_expedition_recall`. Lỗi `ROUTE_BLOCKED`, `NODE_OCCUPIED`: panel báo và đề xuất điểm khác cùng loại gần nhất (chỉ liệt kê, không tự gửi).

## 5. Chấp nhận
1. ETA và đường đi hiện trước khi xuất phát; server không tự đổi đường.
2. Rồng đi viễn chinh hiện "Đi xa" ở mọi màn rồng và không chọn được ở nơi khác.
3. Không có nút tăng tốc bằng kim cương cho đoàn.
