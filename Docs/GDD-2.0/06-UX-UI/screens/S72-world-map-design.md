# Thiết kế bản đồ thế giới — Quần đảo Mầm Xanh (P2, đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Bổ sung cho [S72 `world_map`](S72-world-map.md): S72 mô tả màn và luồng gửi đoàn, file này mô tả **chính tấm bản đồ**: không gian, vùng cảnh, các mức zoom, biểu tượng, đường đi, sương mù, đoàn đang chạy, đảo người chơi, camera, hiệu năng và dữ liệu. Luật: D15, D11.26–28, D21.26. Dữ liệu: `world_regions.json` (REG_001), `world_pois.json` (24 điểm), `world_routes.json` (26 tuyến), `mission_rules.json`. Wireframe: W77 (toàn vùng), W78 (mặc định), W79 (cận + panel) là sơ đồ nhìn thẳng để đọc tọa độ; **W80 là hải đồ đích** khi vào game, W81 là xem trước hải trình (§1.3, §14).

## 1. Không gian

| Mục | Giá trị | Nguồn |
|---|---|---|
| Vùng | REG_001 "Quần đảo Mầm Xanh" | `world_regions.json` |
| Lưới | 4 × 3 chunk, mỗi chunk 8 × 8 ô → **32 × 24 ô** | `chunk_size`, `grid_chunks` |
| Đơn vị | Ô thế giới (`world_tile`); khoảng cách tuyến tính bằng ô | `coordinate_unit` |
| Gốc tọa độ | (0, 0) góc trên trái; x tăng sang đông, y tăng xuống nam | — |
| Seed | 20261206 (vị trí phụ ngẫu nhiên của hình trong một điểm) | `seed`, `spawn_policy` |

### 1.1 Hai dải
Cả 24 điểm trong dữ liệu nằm ở y 2–7, tức hàng chunk đầu tiên. Bản đồ chia thành hai dải:

| Dải | Ô | Nội dung | Ghi chú |
|---|---|---|---|
| **Chuỗi đảo** | y 0–7 (chunk hàng 0) | 24 điểm và 26 tuyến, đi từ tây sang đông, cấp mỏ tăng dần | Dùng chung cho mọi người chơi (bản mẫu) |
| **Biển đảo nhà** | y 8–23 (chunk hàng 1–2) | Đảo của bạn bè và thành viên cùng hội (S88) | **Đề xuất UX.** Máy chủ cấp chỗ (`home_slot_policy`), không phải vị trí thật của tài khoản (D15.39) |

Đảo của chính người chơi luôn hiện ở **Bến Khởi Hành** (POI_019, ô 1,4), là điểm xuất phát của mọi tuyến. Theo `home_slot_policy`, "gốc bản mẫu không phải vị trí riêng thật", nên mọi người chơi đều thấy đảo mình ở cùng chỗ này.

### 1.2 Bốn vùng cảnh (tên là đề xuất)

Mỗi chunk của chuỗi đảo là một vùng cảnh. Màu nền và chất liệu theo [ART_BIBLE §4](../../02-World-Art-Audio/ART_BIBLE.md#4-đảo-và-môi-trường) ("nền cỏ ấm, nước biển trong, đá tròn cạnh"), `art_brief` "nước xanh, bờ đá thấp, năm cụm đảo stylized" và [LORE](../../02-World-Art-Audio/LORE.md) ("sương quanh đảo tan dần" ở Nhà chính 10–18).

| Vùng | Ô x | Nhà chính | Cảnh | Điểm |
|---|---|---|---|---|
| Vịnh Khởi Hành | 0–7 | 3 | Bãi cát vàng, rừng non, nước nông xanh ngọc | POI_019, 001–004 |
| Bờ Đá Trắng | 8–15 | 3–10 | Vách đá trắng, suối, đồi cỏ | POI_020, 005–010 |
| Cổng Lam | 16–23 | 10–16 | Di tích phủ rêu, sương lam mỏng, mỏ tinh thể phát sáng nhẹ | POI_021, 023, 011–014 |
| Vực Sương | 24–31 | 18–22 | Núi cao, vực sâu, mây thấp, đảo hội ngộ có cờ nhiều màu | POI_022, 024, 015–018 |

Biển đảo nhà: nước sâu xanh đậm hơn, ít chi tiết, để đảo người chơi nổi lên.

### 1.3 Góc nhìn 2.5D hình thoi (đích)

Bản đồ trong game nhìn nghiêng cố định giống camera đảo ở [UX10 §2](../UX10-Camera-2.5D.md#2-thông-số-camera-theo-cảnh): lưới xoay 45° thành hình thoi, không xoay được, chỉ kéo và zoom. Nền là **biển**; mỗi điểm nằm trên một hòn đảo thật (§14). W80 là hình đích, W81 là xem trước hải trình; W77–W79 giữ dạng nhìn thẳng chỉ để đọc tọa độ và khoảng cách.

| Mục | Quy tắc |
|---|---|
| Chiếu | Hình thoi 2 : 1. Ô (x, y) ra màn hình: `sx = cx + (x − y) · t / 2`, `sy = cy + (x + y) · t / 4`, với `t` là bề ngang một ô theo mức zoom. Bản đồ dựng 3D với camera của UX10, công thức này chỉ để đặt lớp UI (nhãn, chạm) |
| Thứ tự vẽ | Marker sắp theo `x + y` tăng dần, điểm gần người xem (dưới màn hình) vẽ sau và đè lên |
| Đảo | Các điểm nối nhau bằng tuyến đất là **một đảo**; điểm chỉ có tuyến biển là đảo nhỏ riêng. Dữ liệu hiện tại cho 15 đảo (§14.2) |
| Marker | Đứng thẳng, luôn quay mặt về camera, có bóng elip dưới chân. Chip cấp mỏ T1–T5 ở góc trên phải marker |
| Vùng cảnh | **Không tô mảng đất.** Chỉ đổi màu cỏ của đảo theo vùng, ranh vùng là đường chấm mờ trên mặt nước, tên vùng viết hoa giãn chữ đặt trên mặt nước ở mép bắc |
| Ranh đã khám phá | Viền đứt nét màu cam; ngoài viền là "Chưa có hải đồ" (§6, §14) |
| Nhãn tên | Bảng tên tối dưới marker. Nếu chạm marker khác hay nhãn khác thì lên trên marker; vẫn chạm thì ẩn. Ưu tiên: điểm không phải mỏ trước, rồi mỏ cấp cao trước cấp thấp. Nhãn ẩn hiện lại khi zoom gần hơn |
| Bản đồ nhỏ | Góc trên phải, 128 × 80 dp: chấm đảo, sương mù và khung đang xem (trắng). Chạm để nhảy tới. Dưới là dòng tọa độ "Ô x, y · tên vùng" của tâm màn hình |
| La bàn, thước | Góc dưới trái vùng bản đồ (§14.4) |
| Danh sách đoàn | Cột trái 168 dp, thay dải đoàn ở Z2–Z3: mỗi ô đoàn một thẻ (phương thức đang dùng, điểm đến, tiến độ hoặc thời gian còn). Chạm "Đoàn n/m" để thu gọn còn một dòng. Ở Z1 vẫn dùng dải chip §7 |
| Vùng an toàn | Danh sách đoàn, chú giải, bản đồ nhỏ và nút Về bến có nền đặc; tâm mặc định lệch phải để Bến Khởi Hành không nằm dưới danh sách đoàn |

## 2. 24 điểm, khoảng cách và thời gian đi

Khoảng cách là đường ngắn nhất từ Bến Khởi Hành theo 26 tuyến. Thời gian tính bằng `travel_speed_tiles_per_hour`: bay 30 ô/giờ; đoàn không bay dùng thuyền NPC 24 ô/giờ (nhanh hơn đi bộ 18, máy chủ chọn ETA nhỏ nhất). Đây là số cho người thiết kế kiểm tra nhịp chơi; con số người chơi thấy luôn lấy từ `UI_world_map_preview`.

| ID | Tên | Loại | Ô | Nhà chính | Khoảng cách (ô) | Bay (phút) | Thuyền (phút) |
|---|---|---|---|---|---|---|---|
| POI_001 | Bãi quả Lộc | resource · food | 3,4 | 3 | 2 | 4 | 5 |
| POI_002 | Rừng Cành Non | resource · wood | 5,2 | 3 | 4,5 | 9 | 11 |
| POI_003 | Mỏ đá Vân | resource · stone | 5,6 | 3 | 4,5 | 9 | 11 |
| POI_004 | Bãi vàng Cát | resource · gold | 7,4 | 3 | 6 | 12 | 15 |
| POI_005 | Rừng Gió Nhẹ | resource · wood | 9,2 | 4 | 9,2 | 18 | 23 |
| POI_006 | Bờ đá Nâu | resource · stone | 9,6 | 4 | 9,2 | 18 | 23 |
| POI_007 | Vườn quả Mây | resource · food | 12,2 | 7 | 12,2 | 24 | 31 |
| POI_008 | Lòng suối Vàng | resource · gold | 12,6 | 7 | 12,2 | 24 | 31 |
| POI_009 | Mỏ tinh thể Lam | resource · crystal | 15,3 | 10 | 15,4 | 31 | 38 |
| POI_010 | Rừng Cổ Vân | resource · wood | 15,7 | 10 | 15,4 | 31 | 38 |
| POI_011 | Cánh đồng Mộc | resource · food | 18,2 | 13 | 19,6 | 39 | 49 |
| POI_012 | Vách đá Ngọc | resource · stone | 18,6 | 13 | 19,6 | 39 | 49 |
| POI_013 | Mỏ vàng Bình Minh | resource · gold | 21,2 | 16 | 22,6 | 45 | 57 |
| POI_014 | Mỏ tinh thể Sương | resource · crystal | 21,6 | 16 | 22,6 | 45 | 57 |
| POI_015 | Rừng Bóng Núi | resource · wood | 25,3 | 19 | 30,3 | 61 | 76 |
| POI_016 | Vách đá Vực | resource · stone | 25,7 | 19 | 32,0 | 64 | 80 |
| POI_017 | Vườn quả Cổ | resource · food | 28,2 | 22 | 33,5 | 67 | 84 |
| POI_018 | Mỏ tinh thể Vực Sâu | resource · crystal | 28,6 | 22 | 35,2 | 70 | 88 |
| POI_019 | Bến Khởi Hành | home_anchor | 1,4 | 3 | 0 | 0 | 0 |
| POI_020 | Đảo Đá Trắng | npc | 8,4 | 3 | 7 | 14 | 18 |
| POI_021 | Di tích Cổng Lam | ruin | 16,4 | 10 | 16,8 | 34 | 42 |
| POI_022 | Đài Quan Sát Cổ | scout | 24,4 | 18 | 28,9 | 58 | 72 |
| POI_023 | Bãi Góp Sức | community_resource · wood | 20,4 | 13 | 24,9 | 50 | 62 |
| POI_024 | Đảo Hội Ngộ | meeting | 30,4 | 22 | 36,3 | 73 | 91 |

Bảng trên là khi **tắt hải lưu**. Khi bật [Dòng Ấm](../../01-Gameplay/D15-Sea-Travel.md#4-hải-lưu-sea_current_v1-đã-duyệt-đang-tắt), chặng biển đi về đông nhanh hơn, về tây chậm hơn: thuyền ±10%, bơi ±20%, bay không đổi; khứ hồi lệch dưới 3%.

**Nhận xét cho cân bằng (không đổi số):** mỏ cấp 1 cách bến 4–15 phút, cấp 8 khoảng 1,5 giờ đi một chiều. Với giới hạn làm việc 8 giờ (`max_work_seconds`), chuyến xa nhất vẫn có hơn 5 giờ khai thác.

## 3. Ba mức zoom

Khung tham chiếu 768 × 432 dp. Zoom là liên tục bằng hai ngón; ba mức dưới đây là **ngưỡng đổi cách vẽ** (LOD).

| Mức | Cỡ ô | Thấy được | Hiện | Ẩn |
|---|---|---|---|---|
| **Z1 Toàn vùng** (W77) | ≤ 24 dp | Cả 32 × 24 ô | Vùng cảnh tô màu, điểm dạng chấm 12 dp có biểu tượng, tuyến mảnh, sương mù, đảo bạn bè/cùng hội dạng chấm, đoàn dạng chấm | Tên điểm, cấp mỏ, số tồn kho |
| **Z2 Mặc định** (W78) | 25–72 dp (mặc định 42 dp ≈ 18 × 10 ô) | 1–2 chunk | Marker đầy đủ 40 dp, chip cấp "T{n}", tên điểm, tên vùng, tuyến theo kiểu biển/đất, đoàn có biểu tượng trạng thái | Số tồn kho (chỉ trong panel) |
| **Z3 Cận** (W79) | > 72 dp | ½ chunk | Như Z2 + vòng tồn kho quanh marker, hình đảo chi tiết, đoàn hiện số rồng | — |

- Mở màn: Z2, căn giữa vào lần xem cuối (lưu `L:`), lần đầu căn giữa Bến Khởi Hành.
- Chạm đúp: phóng một mức quanh điểm chạm. Nút **＋ / －** 48 dp cho người không dùng được hai ngón.
- Giới hạn khung: không kéo ra ngoài lưới quá 2 ô; ở Z1 toàn bộ lưới vừa màn.
- Giảm chuyển động: bỏ quán tính kéo, chuyển zoom tức thời.

## 4. Biểu tượng (marker)

### 4.1 Theo loại điểm
Hình dạng khác nhau cho từng loại, không chỉ khác màu (D21, UX07).

| Loại (`type`) | Hình nền | Biểu tượng | Cỡ ở Z2 |
|---|---|---|---|
| `resource` | Tròn | Biểu tượng tài nguyên của HUD (vàng, thức ăn, gỗ, đá, tinh thể) + chip "T{tier}" góc trên phải | 40 dp, vùng chạm 48 |
| `home_anchor` | Khiên | ⚓ + chân dung thủ lĩnh nhỏ | 56 dp |
| `npc` | Lục giác | Đảo có cây | 48 dp |
| `ruin` | Vòm | Cột đá | 48 dp |
| `scout` | Tháp | Ống nhòm | 48 dp |
| `community_resource` | Tròn viền kép | Tài nguyên + hai bàn tay | 48 dp |
| `meeting` | Cờ đuôi nheo | Lều nhiều màu | 48 dp |
| Đảo bạn bè / cùng hội | Đảo nhỏ | Chấm xanh lá "Bạn" / cờ hội | 40 dp |
| Cụm đảo người chơi | Bong bóng | Số đảo | 40 dp |

### 4.2 Trạng thái (phủ lên marker)

| Trạng thái | Điều kiện | Cách vẽ |
|---|---|---|
| Khóa | `min_hq` > Nhà chính hoặc `requires_tech` chưa có | Marker xám + ổ khóa nhỏ; chạm: "Mở ở Nhà chính {n}" |
| Trong sương | Chưa khám phá (§6) | Không vẽ marker; chỉ hình mây |
| Sẵn sàng | Còn hàng, chưa ai giữ quyền | Marker sáng |
| Đang có đoàn | Đoàn khác giữ quyền (`exclusive_first_arrival`) | Chấm cam + chữ "Đang có đoàn" trong panel; **không** lộ tên (S72) |
| Đoàn của tôi | Có đoàn của mình đang tới hoặc đang làm | Viền vàng + biểu tượng đoàn |
| Cạn | `stock` = 0 | Marker mờ 50% + vòng đếm ngược hồi |
| Chia chung | `atomic_shared_stock` | Viền kép, thanh tồn kho chung |

Vòng tồn kho (Z3): cung tròn quanh marker, đầy = `stock` tối đa. Số chính xác chỉ ở panel.

### 4.3 Chữ trên bản đồ
- Tên điểm 14 sp dưới marker. Hai điểm cách nhau ≤ 1,5 ô thì điểm bên trái đưa tên lên trên. Dữ liệu hiện có 2 cặp sát nhau: Bãi vàng Cát (7,4) với Đảo Đá Trắng (8,4) cách 1 ô; Mỏ tinh thể Lam (15,3) với Di tích Cổng Lam (16,4) cách 1,4 ô.
- Còn chồng chữ thì ẩn tên điểm cấp thấp hơn trước, giữ tên đảo NPC, di tích, đài, đảo hội ngộ.
- Tên vùng 20 sp đậm, chỉ ở Z2, nằm đầu vùng.

## 5. Tuyến đường

| Kiểu | Điều kiện | Vẽ |
|---|---|---|
| Biển (`terrain = sea`) | 15 tuyến | **Luồng**: nét đứt trắng xanh 3 dp, hai cặp phao xanh/đỏ hai bên ở Z2–Z3, bến gỗ ở mỗi đầu cập đảo (§14.3) |
| Đất (`terrain = land`) | 11 tuyến | Nét liền nâu 4 dp |
| Đang xem trước | Đường do `UI_world_map_preview` trả về | Nét vàng 6 dp, mũi tên chạy theo chiều đi, số chặng và biểu tượng phương thức ở giữa chặng dài (cánh, sóng, thuyền, chân); bảng chặng ở panel (§14.5, W81) |
| Bị chặn | `ROUTE_BLOCKED` | Nét đỏ + ✕ ở đoạn lỗi |

- Chỉ vẽ tuyến có **cả hai đầu** đã khám phá.
- Đường vẽ là spline mượt đi qua hai đầu (D15.13); độ dài hiển thị là `distance_tiles`, không đo từ hình vẽ.

## 6. Sương mù

- Theo tài khoản, không reset (D15.06). Mở khi: đoàn tới điểm, do thám thành công (D15.31), hoặc lần đầu đạt `min_hq` của điểm (đề xuất UX: điểm đủ Nhà chính thì thấy hình, nhưng tên và tồn kho chỉ hiện khi đã tới hoặc đã do thám).
- Cách vẽ: lớp mây trắng xám 80%, mép mềm 1 ô. Vùng chưa đủ Nhà chính có thêm chữ "Mở dần theo Nhà chính" ở Z1.
- Lúc mở: mây tan từ điểm ra ngoài 800 ms, có âm thanh gió nhẹ; giảm chuyển động thì mờ dần 200 ms.
- Phần thưởng khám phá lần đầu (D15.32) hiện bằng C-18 sau khi mây tan, một lần cho mỗi điểm.
- Biển đảo nhà không có sương.

## 7. Đoàn trên bản đồ

| Phần tử | Mô tả |
|---|---|
| Biểu tượng đoàn | Chân dung rồng dẫn đầu 32 dp trong vòng tròn màu trạng thái + biểu tượng (⛵ đi, ⛏ làm, ⚠ gặp chuyện, ↩ về) |
| Vị trí | Client nội suy dọc spline theo `depart_at`, `arrive_at`, cập nhật 2 lần/giây; vị trí thật chỉ lấy từ máy chủ khi đổi trạng thái |
| Ở Z1 | Chấm 8 dp màu trạng thái |
| Dải đoàn (dưới trái, Z1) | Một chip 56 dp cho mỗi ô đoàn đã mở (`slots_by_hq`); ô trống "＋ Đoàn trống" mở màn chuẩn bị |
| Chạm biểu tượng đoàn | Mở panel đoàn (S72 §4) |
| Đoàn của người khác | Không vẽ (D15.05) |

## 8. Đảo người chơi

Ở biển đảo nhà chỉ có đảo của bạn bè và người cùng hội, theo quyền riêng tư (D15.39, [S87 §1](S87-island-visit.md#1-s88-map_island_card--chạm-một-đảo-trên-bản-đồ-quần-đảo)). Từ 4 đảo trở lên gần nhau ở Z1 thì gom thành bong bóng số. Đảo người lạ không hiện. Không có tuyến khai thác tới đảo người chơi; tuyến tới đảo chỉ dành cho đoàn dịch vụ ở P3.

## 9. Điều khiển và lối vào

Cổng chung: P2 bật và HQ ≥ 3, không yêu cầu BLD_015. Deep link, preview và gửi đoàn cũng kiểm cổng; giữ mọi guard khác trong mission_rules. Khi P2 tắt, không mở map hoặc gửi đoàn.

| Điều khiển | Vị trí | Tác dụng |
|---|---|---|
| ← / × | Thanh trên | Về đảo |
| **Lọc** | Thanh trên phải | Tài nguyên theo loại · NPC · Di tích · Đoàn của tôi · Đảo bạn bè (D15.40). Lọc chỉ làm mờ marker khác, không ẩn tuyến |
| ⚓ Về bến | Cột phải | Căn giữa Bến Khởi Hành |
| ＋ / － | Cột phải | Đổi một mức zoom |
| Danh sách đoàn | Cột trái, thu gọn được | §1.3, §7 |
| Bản đồ nhỏ | Trên phải | §1.3 |

Điểm vào sâu: `world_map?poi=POI_xxx` (căn giữa và mở panel), `world_map?mission=<id>` (căn theo đoàn), `world_map?friend=<player_ref>` (căn theo đảo bạn bè).

## 10. Hiệu năng

| Mục | Quy tắc | Nguồn |
|---|---|---|
| Tải theo chunk | Chỉ tải chunk trong khung nhìn + 1 chunk viền; bỏ chunk xa khi bộ nhớ thấp | D15.02, D15.43 |
| Nền | Mỗi chunk một ảnh vẽ sẵn 1024 × 1024 (2.5D stylized), 2 mức chi tiết; không dựng 3D | D15.05 |
| Marker | Tối đa 60 trên màn; tái dùng (pool); ngoài khung không cập nhật | D15.43 |
| Dữ liệu điểm | Chỉ tải lại điểm đã đổi (`stock`, `next_at`) qua delta; không tick theo giây | D15.33 |
| Đảo người chơi | Phân trang theo chunk | D15.46 |
| Nội suy đoàn | 2 Hz; tắt khi app ở nền | — |

## 11. Dữ liệu

| Nguồn | Nội dung |
|---|---|
| `C:world_regions`, `C:world_pois`, `C:world_routes` | Lưới, điểm, tuyến (tĩnh theo `config_version`) |
| `S:map.region_state(region_id)` (đề xuất) | Điểm đã khám phá, `stock` và `next_at` của điểm đã khám phá, điểm đang có đoàn (chỉ cờ, không tên) |
| `S:jobs(kind = mission)` + `missions` | Đoàn của mình: `state`, `path[]`, `depart_at`, `arrive_at`, `cargo` |
| `S:map.islands_in_view(chunk_ids)` | Đảo bạn bè/cùng hội (S87 §3) |
| `L:world_map.last_view` | Tâm và zoom lần xem cuối |

Mất mạng: bản đồ chỉ đọc với dữ liệu cũ, nút **Gửi đoàn** khóa "Chờ mạng"; không xếp lệnh chờ để tự gửi khi có mạng (D15.35).

## 14. Hải đồ: đi biển cho đúng

Phần này lấy cách người đi biển thật đọc bản đồ và lập hải trình, rồi giữ lại những gì hợp với luật D15. Nguyên tắc: **mượn cách trình bày, không mượn cơ chế**. Sóng, gió, thủy triều chỉ là cảnh (D15.37); đường đi theo đồ thị tuyến (D15.13); không có tàu phải mua (D15.12). Luật di chuyển trên biển và tác động của từng yếu tố biển ở [D15 — Di chuyển trên biển](../../01-Gameplay/D15-Sea-Travel.md).

### 14.1 Kiến thức tham khảo và cách áp dụng

| Ngoài đời | Dùng trong Dravio | Lý do |
|---|---|---|
| Hải đồ tô nước theo độ sâu: nông màu nhạt, sâu màu đậm, có đường đẳng sâu (Chart No. 1 của NOAA) | Ba dải nước quanh mỗi đảo: nông (xanh ngọc), vừa, sâu (nền). Một đường chấm mờ ở mép dải vừa | Người chơi nhận ra ngay đâu là đảo, đâu là biển khơi. Chỉ là hình, không ảnh hưởng tốc độ |
| Hải đồ ghi rạn, bãi cạn, xác tàu là chướng ngại | Rạn nhỏ rải trên mặt nước, **không nằm trên luồng**, chú giải ghi "chỉ cảnh" | Có chất biển mà không tạo nguy hiểm ngẫu nhiên (D15.37). Nguy hiểm thật chỉ là điểm có biểu tượng rõ |
| Luồng tàu có phao hai bên (xanh và đỏ) và cập bến ở cầu tàu | Tuyến biển vẽ như luồng có phao; đầu tuyến cập đảo có bến gỗ nhỏ | Cho thấy đoàn chỉ đi theo luồng cố định, không lái tự do |
| Hải đồ có la bàn, lưới kinh vĩ độ và thước tỉ lệ | La bàn chỉ Bắc lệch theo góc camera; tọa độ "Ô x, y"; thước 2 ô kèm thời gian bay và bơi | Góc nhìn nghiêng làm hướng khó đoán; thước bằng thời gian dễ hiểu hơn bằng ô |
| Lập hải trình (route planning): chia chặng qua các điểm, mỗi chặng có độ dài, tốc độ, thời gian, cộng dồn và giờ tới (ETA) | Panel xem trước có bảng chặng: điểm đầu → cuối, đất hay biển, phương thức, ô, phút; dòng tổng ô và giờ tới theo giờ máy | Người chơi thấy vì sao mất 23 phút, và chặng nào phải đi thuyền |
| Phần mềm hải đồ tô đỏ chặng có dòng chảy mạnh hay nơi không an toàn | Chặng lỗi (`ROUTE_BLOCKED`) tô đỏ trong bảng chặng và trên bản đồ | Giữ thói quen đọc "đỏ là có vấn đề" |
| Bản đồ chiến thuật vẽ vòng tầm xa quanh tàu | Vòng thời gian 15 và 30 phút quanh Bến Khởi Hành theo tốc độ của đoàn đang chọn | Biết ngay điểm nào đi về nhanh. Vòng tính theo đường thẳng nên ghi "ước lượng", giờ tới thật lấy từ bảng chặng |
| Vùng chưa khảo sát để trống, ghi "chưa có số liệu" | Ngoài ranh khám phá phủ màu giấy cũ, chữ nghiêng "Chưa có hải đồ" | Giống sương mù (§6) nhưng hợp chất biển hơn |

### 14.2 Đảo và bến

- Dữ liệu cho 15 đảo: 9 đảo một điểm (Bến Khởi Hành, Đảo Đá Trắng, Di tích Cổng Lam, Đài Quan Sát Cổ, Đảo Hội Ngộ và 4 bãi mỏ của Vịnh Khởi Hành) và 6 đảo dài nhiều điểm nối bằng đường bộ (ví dụ Rừng Gió Nhẹ – Vườn quả Mây – Mỏ tinh thể Lam).
- Cách dựng hình mỗi đảo: lõi cỏ màu theo vùng, viền cát, dải nước nông. Đảo dài là chuỗi lõi nối theo tuyến đất.
- Bến gỗ đặt ở chỗ tuyến biển cập đảo. Đây là nơi đoàn đổi phương thức (lên hoặc xuống thuyền, xuống nước, cất cánh).

### 14.3 Phương thức theo từng chặng

Dữ liệu: mỗi tuyến có `allowed_modes` (biển: bay, bơi, thuyền NPC; đất: đi bộ, bay, thuyền NPC), tốc độ ở `travel_speed_tiles_per_hour` (bay 30, bơi 24, thuyền 24, bộ 18 ô/giờ) và luật `team_speed` (đi theo rồng chậm nhất, nếu không cùng phương thức thì dùng vận chuyển NPC).

| Đoàn | Chặng biển | Chặng đất |
|---|---|---|
| Cả đoàn bay | 🕊 Bay, 30 | 🕊 Bay, 30 |
| Có rồng chỉ bơi, còn lại bay hoặc bơi | 🌊 Bơi, 24 | Theo máy chủ |
| Có rồng không bơi, không bay | ⛵ Thuyền NPC, 24 | 🐾 Đi bộ, 18 |

- Bảng chặng hiện phương thức máy chủ trả về cho từng chặng, không để client tự đoán.
- Thẻ đoàn trong panel tô vàng rồng khiến cả đoàn phải đổi phương thức, kèm dòng "→ Chặng biển đi thuyền NPC, 24 ô/giờ".
- Trên bản đồ, biểu tượng đoàn đổi theo chặng đang đi (cánh, sóng, thuyền, chân); danh sách đoàn bên trái dùng đúng biểu tượng đó.

### 14.4 La bàn và thước

- La bàn 64 dp: Bắc (đỏ) là chiều y giảm, trên màn hình chỉ chéo lên phải vì lưới đã xoay 45°. Không xoay theo camera vì camera không xoay.
- Thước là đoạn 2 ô dọc trục x, ghi "2 ô · bay 4 phút · bơi, thuyền 5 phút". Thước co giãn theo zoom, chữ giữ cỡ.

### 14.5 Xem trước hải trình (W81)

| Vùng | Nội dung |
|---|---|
| Đầu panel | Biểu tượng, tên, cấp mỏ, vùng, ô, tồn kho gần nhất (D15.42) |
| Thẻ đoàn | Số rồng, phương thức của từng rồng, rồng khiến đoàn đổi phương thức |
| Bảng chặng | Số chặng · điểm đầu → cuối · đất/biển · phương thức · dòng (↗ thuận / ↙ ngược, khi bật hải lưu) · ô · phút. Chặng lỗi tô đỏ |
| Tổng | Tổng ô, tổng phút, giờ tới theo giờ máy (ví dụ "23 phút · tới lúc 22:08") |
| Ghi chú | "Đường cố định khi gửi. Đã tính Dòng Ấm. Sóng, gió chỉ là cảnh." (D15.13, D15.37, SEA_CURRENT_V1) |
| Nút | Đổi đoàn · **Gửi đoàn** |
| Trên bản đồ | Đường vàng, số chặng, biểu tượng phương thức, vòng 15/30 phút quanh bến |

Ví dụ trong W81, đường tới Rừng Gió Nhẹ là 3 chặng biển (6 + 1 + 2,2 ô = 9,2 ô). Đoàn có một rồng chỉ đi bộ nên cả 3 chặng đi thuyền NPC. Tắt hải lưu: 24 ô/giờ, tổng 23 phút, khớp bảng §2. W81 vẽ khi đã bật hải lưu: cả 3 chặng đi về đông nên thuận Dòng Ấm, 13,6 + 2,3 + 5,4 = 21 phút; mũi tên dòng vẽ mờ trên mặt nước.

### 14.6 Không làm

- Không cho lái tự do hay vẽ đường tùy ý (D15.13: đường do máy chủ chọn).
- Không cho gió, sóng, thủy triều hay bão đổi giờ tới hoặc làm mất rồng (D15.37). Ngoại lệ duy nhất là hải lưu cố định theo tuyến ([SEA_CURRENT_V1](../../01-Gameplay/D15-Sea-Travel.md#4-hải-lưu-sea_current_v1-đã-duyệt-đang-tắt), người dùng duyệt 2026-12-08, cờ đang tắt): biết trước trong xem trước, chốt khi gửi, không ngẫu nhiên.
- Không có tàu để mua hay nâng cấp (D15.12).
- Không hiện tàu hay đoàn của người lạ trên biển (D15.05).

### 14.7 Nguồn

- NOAA, [Nautical chart tutorial: chart information](https://oceanservice.noaa.gov/education/tutorial_nautical_charts/nautical_charts02_information.html).
- NOAA, [U.S. Chart No. 1: symbols, abbreviations and terms](https://www.nauticalcharts.noaa.gov/publications/docs/us-chart-1/ChartNo1.pdf).
- TimeZero, [Route detail and simulation](https://userguide.mytimezero.com/tz-navigator/Route_Detail_Simulation.htm) (bảng chặng, ETA, tô đỏ chặng nguy hiểm).
- Atlantic '41 devlog, [Tactical chart deep dive](https://stephanrewind.itch.io/atlantic-41/devlog/647244/tactical-chart-deep-dive) (vòng tầm xa, một lớp phủ mỗi lúc, vùng ngoài tầm nhìn tối lại).

## 12. Điểm lệch cần chốt

1. **Đã đồng bộ baseline mở bản đồ:** P2 bật và Nhà chính ≥ 3; `require_bench_building = false`. BLD_015 vẫn mở HQ5 P2 nhưng không là điều kiện truy cập/gửi đoàn; không tự thêm buff/slot hoặc xác định vai trò mới. Số đoàn theo `slots_by_hq`. P2 hiện tắt.
2. **Biển đảo nhà** (y 8–23) là đề xuất UX vì dữ liệu chưa dùng hai hàng chunk này.
3. **Tên bốn vùng cảnh** là đề xuất, cần duyệt cùng LORE.

## 13. Chấp nhận

1. 24 điểm và 26 tuyến vẽ đúng tọa độ và kiểu địa hình trong GameData; không điểm nào nằm ngoài lưới 32 × 24.
2. Marker phân biệt được bằng hình khi bật chế độ mù màu và thang xám.
3. Điểm trong sương không lộ tên, loại hay tồn kho.
4. Không vẽ đoàn và đảo của người lạ.
5. Ở Z2 không có hai tên điểm chồng nhau với dữ liệu hiện tại.
6. Kéo và zoom giữ 30 khung hình/giây trên máy hạng thấp với 60 marker.
7. Nhìn bản đồ thấy rõ nền là biển: mọi điểm nằm trên đảo có viền cát, không có mảng đất lớn giữa các đảo.
8. Bảng chặng có tổng phút khớp bảng §2 với cùng phương thức khi tắt hải lưu, và khớp `validate-sea-travel.mjs` khi bật; chặng nào đổi phương thức đều ghi rõ.
9. Không có yếu tố thời tiết nào làm đổi giờ tới; chỉ hải lưu cố định được đổi.
