# S87 · `island_visit` — Thăm đảo người khác, và S88 · `map_island_card` — Chạm đảo trên bản đồ (P2–P3, đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Luật: D15.05, D15.39 (thấy đảo liên minh/bạn khi quyền cho phép; không công khai tọa độ chính xác), D14.15 (không chọn nạn nhân đột kích), D14.17, D18.38 (người xem có thể dùng skin dự phòng), D16.33 (không đánh đảo cùng hội), D21.31. Thao tác: `UI_map_island_select`, `UI_player_card_visit`, `UI_island_visit_building`, `UI_island_visit_leave`.

## 1. S88 `map_island_card` — chạm một đảo trên bản đồ quần đảo

### 1.1 Loại đảo trên bản đồ (S72)

| Loại | Marker | Hiện cho ai | Chạm mở |
|---|---|---|---|
| Đảo của mình | Cờ nhà, viền vàng | Luôn | Panel "Về đảo" |
| Đảo NPC, di tích, mỏ, đài, bãi góp sức | Như S72 | Theo sương mù | Panel điểm của S72 (đã có) |
| **Đảo bạn bè** | Đảo nhỏ + chấm xanh lá + chữ "Bạn" | Khi người kia cho xem đảo (S84 §5) | `map_island_card` |
| **Đảo thành viên hội** | Đảo nhỏ + cờ hội | Cùng hội | `map_island_card` |
| Đảo người lạ | **Không hiện** (D15.05, D15.39) | — | — |

Marker đảo người chơi theo cụm: ≥ 4 đảo gần nhau ở zoom xa gom thành bong bóng số, chạm thì phóng to. Vị trí hiển thị là **ô chunk** (D15.02), không phải tọa độ chính xác.

### 1.2 Bố cục thẻ đảo (W75, bên phải)

Panel phải 480 dp, cùng chỗ với panel điểm S72 (một lúc chỉ một panel).

| Mã | Loại | Nội dung | Cỡ | Trạng thái | Khi chạm |
|---|---|---|---|---|---|
| `mapisland.preview` | ảnh | Hình minh họa cục bộ theo skin. Chỉ lấy bố cục khi mở S87 và có quyền thăm | 480 × 200 | Chưa có ảnh: hình đảo chung theo skin | — |
| `mapisland.owner` | C-04 + chữ | Avatar, tên, cấp, thẻ hội | 48 | — | `player_card` |
| `mapisland.meta` | chữ | "Nhà chính {n} · Cảnh quan: {tên skin}" · "Vùng {tên vùng}" | 16 sp | — | — |
| `mapisland.relation` | chip | "Bạn bè" / "Cùng hội · {vai trò}" | 40 | — | — |
| `mapisland.distance` | chữ | "Cách đảo bạn {n} ô · bay {t}" (tham khảo, cho đoàn dịch vụ P3) | 12 sp | Ẩn khi không có đoàn dịch vụ | — |
| `mapisland.visit` | C-01 | "Thăm đảo" | 64 | Ẩn khi không đủ quyền | `UI_player_card_visit` → `island_visit` |
| `mapisland.profile` | C-01b | "Hồ sơ" | 48 | — | `player_card` |
| `mapisland.help` | C-01b | "Trợ giúp ({n})" — việc của thành viên đang cần giúp | 48 | Chỉ cùng hội và có việc cần giúp | Tab Trợ giúp của S73, lọc người này |

**Không có nút "Đột kích"** trên thẻ đảo: đột kích chỉ qua tìm trận (D14.15), và đảo hiện trên bản đồ chỉ là bạn bè hoặc cùng hội (D16.33). Thẻ cũng **không** hiện khiên, tài nguyên hay hộ vệ.

## 2. S87 `island_visit` — thăm đảo

### 2.1 Luật

| Mục | Giá trị |
|---|---|
| Ai được thăm | Theo quyền S84 §5; máy chủ kiểm lại mỗi lần mở |
| Thấy gì | Công trình (loại, cấp, vị trí, xoay), trang trí, đường, cảnh quan (skin), chướng ngại còn lại, kích thước đảo |
| Không thấy | Tài nguyên, đệm sản xuất, việc đang chạy, rồng, hộ vệ, bố cục phòng thủ khác bố cục đang dùng, chuyên môn công trình |
| Rồng | Không có rồng trên đảo khi thăm (D01-Detail §9: không lộ rồng chi tiết; cũng giảm tải). Cảnh có chim, mây và thợ xây NPC chạy vòng cho đảo không trống |
| Skin | Dùng skin chủ đảo; máy yếu dùng bản dự phòng (D18.38), có chữ nhỏ "Đang xem bản nhẹ" |
| Dữ liệu | Snapshot dữ liệu bố cục tại thời điểm mở; không cập nhật trực tiếp |
| Thời gian | Không giới hạn; rời khi bấm ← hoặc ×. Mất mạng giữa chừng: vẫn xem được bản đã tải |

### 2.2 Bố cục (W76)

Thay L1 bằng đảo của người kia; HUD của mình **ẩn hết** (không có tài nguyên, nút xây, thợ). Chỉ còn:

| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `visit.banner` | thanh | Avatar 48 + "Đảo của {tên}" + chip quan hệ | 72 cao | trên | — | Avatar: `player_card` |
| `visit.leave` | C-01 | "← Về đảo của tôi" | 64 | TT | — | `UI_island_visit_leave` |
| `visit.building` | vùng chạm | Công trình | ≥ 48 | cảnh | chọn (viền trắng, không viền vàng như đảo mình) | `UI_island_visit_building` |
| `visit.building_card` | thẻ nổi | Tên, "Cấp {n}", ảnh nhỏ; **không** nút nâng cấp, thu hoạch, di chuyển | 280 × 120 | gần công trình | — | Chạm ngoài để đóng |
| `visit.skin_tag` | chip | "Cảnh quan: {tên}" | 40 | DP | — | Mở `skin_gallery` ở chế độ xem mẫu (P4) |
| `visit.lite` | chữ | "Đang xem bản nhẹ" | 12 sp | DT | Chỉ khi dùng skin dự phòng | — |
| `visit.help` | C-01b | "Trợ giúp ({n})" | 48 | DP | Chỉ cùng hội và có việc cần giúp | Như `mapisland.help` |

Camera, pan, zoom như đảo mình; giới hạn zoom như đảo mình. Không có chế độ đặt công trình, không có bong bóng thu hoạch, không biểu tượng trên đầu rồng.

### 2.3 Luồng

```mermaid
flowchart LR
  A[Thẻ đảo trên bản đồ] -->|Thăm đảo| C
  B[Hồ sơ người chơi] -->|Xem đảo| C
  C[island.visit_get] --> D{Được phép?}
  D -->|Có| E[Tải bố cục + asset, khung xương đảo]
  E --> F[island_visit]
  D -->|Không| G[Toast: Người này không cho xem đảo]
  F -->|Về đảo của tôi| H[island]
```

Chuyển cảnh dùng mây che (≤ 600 ms, tắt khi giảm chuyển động). Đang có việc chờ biên nhận ở đảo mình thì vẫn cho đi; biên nhận về sau hiện toast khi quay lại.

### 2.4 Lỗi

| Mã | Câu |
|---|---|
| `ROLE_FORBIDDEN` | "Người này không cho xem đảo." |
| `TARGET_INVALID` | "Đảo không còn tồn tại." |
| `ASSET_NOT_READY` | Tải dự phòng; nếu vẫn lỗi: "Chưa tải được đảo. Thử lại." |
| `OFFLINE` | "Cần kết nối để thăm đảo." |

## 3. Dữ liệu

- `map.islands_in_view(chunk_ids[])` → danh sách `{player_ref, chunk_id, relation, hq_level, skin_id}` chỉ cho bạn bè/cùng hội, phân trang theo chunk (D15.46).
- `UI_map_island_select` → `map.island_card(player_ref)` → thêm `display_name`, `avatar_model`, `alliance`, `preview_url`, `help_requests_open`, `can_visit`.
- `UI_player_card_visit` → `island.visit_get(player_ref)` → `{layout_version, size, skin_id, buildings[] {type_id, level, x, y, rotation}, decorations[], roads[], obstacles[]}`. Không có `id` công trình thật (dùng chỉ số trong mảng).

## 4. Chấp nhận

1. Không phần tử nào của HUD đảo mình hiện khi đang thăm; không có lối nào gửi lệnh ghi vào đảo người khác.
2. Phản hồi `island.visit_get` không có tài nguyên, job, rồng, chuyên môn (kiểm bằng schema).
3. Đảo người lạ không xuất hiện trên bản đồ.
4. Thẻ đảo không có nút đột kích.
5. Chuyển qua lại thăm đảo ↔ đảo mình không làm mất trạng thái chờ của lệnh đang gửi.
