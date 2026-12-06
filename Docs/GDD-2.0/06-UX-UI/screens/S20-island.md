# S20 · `island` — Đảo và HUD (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Đặc tả tổng quát: [UX03 §5](../UX03-Screen-Specs.md#5-island--đảo-và-hud). Phần tử: [UX08 B1](../UX08-Element-Inventory.md#b1-island-hud--w01-w19). Hình: [W01](../wireframes/W01.png), [W19](../wireframes/W19.png). Luật: D03, D21.01–12, D11.47.

---

## 1. Mục đích

Đảo là màn người chơi nhìn lâu nhất. Trong **10 giây đầu** người chơi phải biết: đảo đang ổn hay có việc, việc nào làm được ngay, và chạm vào đâu để làm.

Không đặt trên đảo: bảng kinh tế, biểu đồ, quảng cáo, đếm ngược sự kiện, cảnh báo đầy kho (D11.47, N6).

---

## 2. Vào và ra

| Từ | Cách | Trạng thái camera khi vào |
|---|---|---|
| `boot` | Tải xong | Vị trí và mức zoom lần trước (lưu local); lần đầu: nhìn toàn đảo, tâm nhà chính |
| Màn toàn phần bất kỳ | ← hoặc × | Giữ nguyên camera trước khi mở màn |
| Điểm vào sâu `island?focus=…` | Từ Việc cần làm, nhiệm vụ, thông báo | Bay tới đối tượng (400 ms) và mở panel của nó |

| Tới | Cách |
|---|---|
| Panel công trình / rồng / chướng ngại | Chạm đối tượng |
| `todo`, `dragon_list`, `pve`, `build_catalog` | 4 nút chính |
| `quest`, `mail`, `bag`, `codex`, `settings` | Menu phụ |
| `leader_profile` | Avatar |
| `resource_ledger` | Chạm số dư |
| Thoát app | Back Android khi không có panel → `exit_confirm` |

---

## 3. Bố cục có kích thước

Khung tham chiếu: 768 × 432 dp (1920 × 1080 px, 1 dp = 2,5 px). Mọi tọa độ tính từ mép **safe area**; lề 16 dp. Trên màn dài hơn 16:9, phần dư chia đều hai bên **cảnh**, HUD vẫn bám mép safe area.

| Vùng | Phần tử | x | y | rộng × cao (dp) | Neo |
|---|---|---:|---:|---|---|
| Trên trái | Avatar | 16 | 16 | 64 × 64 | trên trái |
| Trên | 6 ô tài nguyên | 104 | 16 | mỗi ô 84 × 36, cách 8 | trên trái, xếp ngang |
| Mép phải | 5 nút phụ | phải 16 | 70 | 48 × 48, cách 8 (cao tổng 272) | trên phải, xếp dọc |
| Dưới trái | Thanh thợ (1–3 ô) | 16 | dưới 16 | mỗi ô 180 × 60, cách 8 | dưới trái |
| Dưới trái, trên thợ | Thẻ "Hành trình đầu tiên" | 16 | dưới 84 | 320 × 96 | dưới trái |
| Dưới phải | Việc cần làm | phải 24 | dưới 24 | 64 × 64 | dưới phải |
| Dưới phải | Rồng | phải 116 | dưới 24 | 64 × 64 | dưới phải |
| Dưới phải | PvE | phải 208 | dưới 24 | 64 × 64 | dưới phải |
| Dưới phải | Xây | phải 116 | dưới 116 | 64 × 64 | dưới phải |
| Dưới thanh tài nguyên | Banner (mất mạng, bảo trì) | 0 | 60 | toàn rộng × 40 | trên |
| Giữa trái | Thẻ nhắc liên kết | 16 | 120 | 320 × 120 | trên trái |

Nhãn 12 sp nằm **dưới** mỗi nút chính, nằm trong vùng chạm mở rộng (nút 64 dp + nhãn = vùng 64 × 84).

**Vùng cấm che:** khối giữa 400 × 220 dp quanh tâm màn không có phần tử HUD nào. Panel ngữ cảnh mở từ dưới lên, cao ≤ 45% (194 dp).

---

## 4. Trạng thái màn

| Trạng thái | Khi nào | Người chơi thấy | Thao tác được |
|---|---|---|---|
| `loading` | Vừa vào, cảnh chưa dựng xong | HUD hiện số dư đã cache, mờ 50%; cảnh dựng dần từ nhà chính ra | Chưa chạm được (≤ 6 giây) |
| `ready` | Bình thường | Đầy đủ | Mọi thứ |
| `offline_reconnect` | Mất mạng 2–30 giây | Banner vàng; nút ghi trên panel đổi "Chờ mạng"; cảnh vẫn chạy | Xem, pan, mở panel; không ghi |
| `tutorial` | Chưa xong tân thủ | Chỉ HUD vàng + thức ăn; nút chính ẩn; lớp hướng dẫn | Chỉ đích của bước |
| `placement` | Đang đặt/di chuyển công trình | HUD thay bằng thanh đặt (W04) | Kéo, xoay, hủy, đặt |
| `expanding` | Đang mở rộng đảo | Vùng mới có viền nhấp nháy nhẹ (tắt khi giảm chuyển động), ô thợ hiện "Mở rộng đảo" | Mọi thứ trong vùng cũ |
| `playtime_warning` | `vn`, dưới 18, còn ≤ 5 phút | Đồng hồ nhỏ 24 dp cạnh avatar "còn 4:59" | Mọi thứ |

---

## 5. Đối tượng trên cảnh

| Đối tượng | Chạm | Giữ 0,5 giây | Dấu hiệu trên đầu |
|---|---|---|---|
| Công trình | Mở `building` panel, viền vàng 4 dp quanh công trình | Vào chế độ di chuyển | Bong bóng thu hoạch (đệm ≥ 50%) · búa (đang nâng) · ✓ (nâng xong chưa xem) |
| Rồng | Mở `dragon_panel`, camera giữ nguyên | — | Một biểu tượng theo ưu tiên: sức khỏe thấp > bảo tồn > đói > kiệt sức > xong việc |
| Chướng ngại (bụi, cây, đá) | Mở panel chướng ngại (§5.1) | — | Không |
| Ô đất trống | Đóng panel đang mở | — | — |
| Bãi biển mở rộng | Mở panel mở rộng (§5.2) | — | Biển gỗ "Mở rộng" khi đủ cấp nhà chính |
| Đường | Không phản hồi (trừ chế độ sửa) | — | — |

Hai đối tượng chồng nhau: chọn đối tượng gần camera; chạm lần nữa trong 1 giây ở cùng chỗ để đổi sang đối tượng phía sau (D21-Detail §2).

### 5.1 Panel chướng ngại (mới, D03 §2)
Panel ngữ cảnh nhỏ, cao 140 dp:
- Tiêu đề: "Cây đổ"; dòng "Dọn: ● 50 · ⏱ 30 giây → nhận ▮ 100".
- Nút chính **Dọn** 64 dp. Không cần thợ; dọn nhiều cái cùng lúc được (D03.14).
- Đang dọn: thanh tiến độ trên vật thể; xong thì vật thể biến mất, số nhận bay về HUD.
- Thiếu vàng: nút khóa "Thiếu 20 vàng" → C-16.
- Thao tác mới cần thêm vào `screen_actions.json`: `UI_island_clear_obstacle` → `island.clear_obstacle` (lỗi `INSUFFICIENT`, `NOT_OWNED`).

### 5.2 Panel mở rộng đảo (mới, D03 §1)
Mở từ biển "Mở rộng" ở bãi biển hoặc từ panel nhà chính:
- "Mở rộng lần {n}: {a} × {a} → {b} × {b} (+{ô} ô)", điều kiện nhà chính, giá, thời gian, 1 thợ.
- Nút chính **Mở rộng**; có `confirm_cost` vì giá lớn và dùng thợ lâu.
- Lỗi `HQ_LOW` (tên trong D03; tương đương `HQ_LOCKED` của catalog lỗi), `INSUFFICIENT`, `NO_BUILDER`.
- Thao tác mới: `UI_island_expand` → `island.expand`.

---

## 6. Camera và cử chỉ

| Cử chỉ | Kết quả | Thông số |
|---|---|---|
| Kéo một ngón | Pan | Dừng mềm ở mép vùng đã mở + 4 ô bãi biển (D03 §6); quán tính 300 ms |
| Chụm hai ngón | Zoom | Từ toàn đảo tới ~12 × 7 ô; 3 mức chặn mềm: toàn đảo · khu · gần |
| Chạm đúp vào nền | Zoom về mức kế (gần hơn), tâm vào điểm chạm | 250 ms |
| Chạm | Chọn / đóng panel | Chạm = di chuyển < 8 dp và < 250 ms |
| Giữ 0,5 giây trên công trình | Di chuyển | Rung 20 ms khi vào chế độ (nếu bật) |
| Xoay hai ngón | Không làm gì | Camera góc cố định (D21.01) |

Khi panel mở, pan vẫn được; nếu đối tượng đã chọn ra khỏi màn, panel tự đóng.

---

## 7. Câu chữ

| Khóa | Tiếng Việt |
|---|---|
| `ui.island.main.todo` | Việc cần làm |
| `ui.island.main.dragons` | Rồng |
| `ui.island.main.pve` | PvE |
| `ui.island.main.build` | Xây |
| `ui.island.builder.idle` | Rảnh |
| `ui.island.builder.locked` | Thợ thứ {n}: mở ở {điều kiện} |
| `ui.island.banner.offline` | Đang kết nối lại… Bạn vẫn xem được, thao tác tạm khóa. |
| `ui.island.banner.online` | Đã kết nối |
| `ui.island.banner.maintenance` | Bảo trì lúc {giờ}. Việc đang chạy không bị ảnh hưởng. |
| `ui.island.obstacle.clear` | Dọn |
| `ui.island.expand.title` | Mở rộng đảo |
| `ui.island.exit.title` | Thoát game? |
| `ui.island.exit.body` | Công việc trên đảo vẫn chạy khi bạn rời đi. |

---

## 8. Chuyển động và âm thanh

| Sự kiện | Hình | Âm | Rung |
|---|---|---|---|
| Thu hoạch một công trình | Biểu tượng bay theo đường cong về ô tài nguyên (500 ms), ô nảy 1,1× | "leng keng" ngắn | — |
| Thu hoạch tất cả | Các biểu tượng bay lệch nhau 60 ms | Một âm dài | 20 ms |
| Nâng cấp xong (đang ở đảo) | Giàn giáo rơi, ánh sáng 600 ms, dấu ✓ trên đầu | "hoàn thành" | — |
| Mở panel | Trượt lên 200 ms | "mở" nhẹ | — |
| Chạm nút bị khóa | Lắc ngang 2 lần (150 ms) + câu lý do | "từ chối" nhẹ | 20 ms |

Giảm chuyển động: biểu tượng không bay, số chỉ đổi; không ánh sáng; panel mờ dần 100 ms.

---

## 9. Trường hợp biên

1. **Vào lại sau 3 ngày:** máy chủ tính lười rồi mới trả trạng thái; đảo hiện `loading` cho tới khi có bootstrap. `welcome_back` tóm tắt tối đa 3 dòng.
2. **Hai công trình đầy cùng lúc khi đang mở panel khác:** bong bóng hiện, không bật thông báo trong game.
3. **Thu hoạch khi đệm vừa đầy và kho đã vượt ngưỡng bảo vệ:** vẫn nhận hết (D11.38); không cảnh báo.
4. **Chạm bong bóng trong lúc mất mạng:** bong bóng lắc, toast "Chờ mạng"; không giả vờ đã thu.
5. **Rồng đi ra khỏi màn khi panel rồng đang mở:** panel giữ nguyên tới khi người chơi đóng (rồng có thể đi lại); camera không tự đuổi theo.
6. **Có trên 40 rồng hoặc 350 vật thể:** theo D03 §6, cảnh báo "Máy có thể chậm" chỉ hiện trong chế độ sửa đảo.
7. **Màn có tai thỏ bên trái:** avatar và thanh thợ dịch vào trong safe area; cảnh vẫn tràn (W19).
8. **Phông chữ 200%:** ô tài nguyên rộng theo số; nếu sáu ô vượt khoảng 104 dp → nút phụ trừ 16, chuyển sang hai hàng 3 ô.

---

## 10. Sự kiện đo

| Sự kiện | Khi nào | Thuộc tính |
|---|---|---|
| `island_ready` | Lần đầu tương tác được sau khi vào | `ms_from_launch`, `cold`/`warm` |
| `ui_tap` | Mọi chạm phần tử HUD | `element_id` (mã UX08), `locked` true/false |
| `harvest` | Thu hoạch | `source` (bubble/panel/todo/welcome_back), `count` |
| `camera_focus` | Bay camera từ điểm vào sâu | `from` |
| `first_useful_action` | Thao tác ghi đầu tiên của phiên | `seconds_since_ready` (M-35) |

---

## 11. Tiêu chí chấp nhận

1. **Cho** người chơi đã xong tân thủ, **khi** vào đảo lần sau trên máy hạng thấp, **thì** đảo tương tác được ≤ 6 giây (M-14).
2. **Cho** 3 công trình đầy, **khi** chạm Việc cần làm → Thu hoạch tất cả, **thì** server nhận đúng 1 lệnh `building.collect_all` và số dư HUD tăng đúng theo receipt (2 chạm).
3. **Cho** mạng bị cắt, **khi** chạm bong bóng, **thì** không có số nào thay đổi và banner hiện trong ≤ 2 giây.
4. **Cho** chữ 200% trên máy 20:9, **thì** không phần tử HUD nào chồng nhau hay ra ngoài safe area.
5. **Cho** hai công trình chồng nhau trên màn, **khi** chạm hai lần cùng chỗ, **thì** lần hai chọn công trình phía sau.
6. **Cho** tính năng PvE chưa mở, **thì** nút PvE không hiện (không có nút chết).


## SHOWCASE_V1 — Chụp đảo (P1)

Menu phụ có mục Chụp đảo sau tutorial và export gate. Render composition riêng chỉ từ scene own đã load, 1280×720, ẩn HUD/PII/tên custom; preview → Chia sẻ (native sheet) hoặc Hủy. Không đổi camera/job, không upload, không reward; UI_island_showcase local. Chi tiết và gate: [SHOWCASE_V1](../SHOWCASE-P1.md). W01/W19 là hình cũ, không thêm screen ID; cần cập nhật thiết kế visual trước ship.

Ở zoom toàn đảo, áp dụng thứ tự chạm HUD → công trình → nền để zoom theo [UX10 §2](../UX10-Camera-2.5D.md). Chọn cá thể trên đảo bắt đầu ở mức vừa/gần.
