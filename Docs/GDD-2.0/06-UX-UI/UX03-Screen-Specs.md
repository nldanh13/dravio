# UX03 — Đặc tả từng màn

**Thuộc [khung UX/UI](README.md).** Mỗi màn theo cùng một mẫu: **Mục đích · Vào/ra · Bố cục · Thành phần · Trạng thái · Thao tác · Ghi chú**. Bảng thao tác của các màn có trong GSD được sinh từ `screen_actions.json` (không gõ tay), nên mã lỗi khớp hợp đồng server. Câu chữ của từng mã lỗi và nút "việc kế tiếp" nằm ở [UX06 §2](UX06-States-Feedback-Copy.md#2-bảng-lỗi-đầy-đủ).

Ký hiệu trong bảng thao tác: **L** = thao tác cục bộ (không gọi server); **P** = xem trước (gọi server, không đổi tài sản); **M** = ghi (đổi tài sản, cần `request_id`, có trạng thái chờ). Cột "XN" = có hộp xác nhận. Ba lỗi chung `SESSION_REPLACED`, `OFFLINE`, `REQUEST_CONFLICT` có ở mọi thao tác ghi và được xử lý toàn cục (UX06 §3), nên không nhắc lại trong cột lỗi.

Wireframe vẽ trên lưới 1920 × 1080. Hình khung ở [wireframes/](wireframes/README.md). Bản đặc tả sâu (kích thước, mọi trạng thái, câu chữ, trường hợp biên, tiêu chí chấp nhận) của từng màn ở [screens/](screens/README.md); khi lệch, file trong `screens/` mới hơn.

---

## 1. `boot` — Khởi động

**Mục đích:** đưa người chơi vào đảo nhanh nhất; khung hình đầu ≤ 3 giây, đảo tương tác được ≤ 6 giây ở lần sau.

| Bước | Hiện | Thời gian mục tiêu | Lỗi |
|---|---|---|---|
| 1 | Logo trên nền tĩnh (không video) | ≤ 3 giây tới khung đầu | — |
| 2 | Thanh tải + dòng mẹo ngắn; kiểm tra phiên bản giao thức | ≤ 1 giây | Cũ → `force_update` |
| 3 | Làm mới token / tạo khách ẩn danh | ≤ 1 giây | Mạng → nút "Thử lại" ngay trên màn |
| 4 | `bootstrap` (≤ 200 KB) | ≤ 2 giây | Bảo trì → `maintenance` |
| 5 | Dựng đảo, ẩn màn tải | — | — |

- Thanh tải chạy theo bước thật, không giả. Quá 10 giây ở một bước: hiện "Mạng chậm, đang thử lại…" kèm nút "Thử lại".
- Lần đầu: sau bước 3 chuyển `region_gate`.

## 2. Màn hệ thống (L5)

| Mã | Nội dung | Nút | Ghi chú |
|---|---|---|---|
| `force_update` | "Đã có bản mới. Cập nhật để tiếp tục chơi." | **Cập nhật** (mở cửa hàng) | Không có nút đóng; tài sản an toàn ở server |
| `maintenance` | "Wings to Light đang bảo trì tới {giờ địa phương}." + link trang cộng đồng | **Thử lại** | Giữa phiên: banner báo trước 15 phút, lúc bắt đầu hiện màn này |
| `session_replaced` | "Tài khoản đang được dùng ở thiết bị khác." | **Vào lại trên máy này** | Khóa mọi thao tác; công việc đang chạy không mất (D21.37). Vào lại sẽ đá phiên máy kia |
| `playtime_limit` | "Hôm nay bạn đã chơi đủ {60} phút. Hẹn gặp lại lúc {00:00}." + 3 dòng việc đang chạy và giờ xong | **Đóng game** | Cảnh báo trước ở mốc 30 phút và 5 phút còn lại (toast); D01-Detail §3 |

## 3. `region_gate` — Khu vực, tuổi và điều khoản

**Mục đích:** gán hồ sơ khu vực lúc tạo tài khoản (D01-Detail §3), lấy đồng ý điều khoản và chính sách riêng tư.

~~~text
┌─────────────────────────────── Chào mừng tới Wings to Light ───────────────────────────────┐
│  Năm sinh của bạn   [ 2008 ▾ ]                                                              │
│  [✓] Tôi đồng ý Điều khoản dịch vụ (đọc)   [✓] Tôi đã đọc Chính sách riêng tư (đọc)       │
│                                                                    [ Bắt đầu  (64 dp) ]    │
└─────────────────────────────────────────────────────────────────────────────────────────────┘
~~~

- Khu vực lấy từ quốc gia cửa hàng, **không** hỏi người chơi. Chỉ hiện chữ nhỏ "Khu vực: Việt Nam".
- Năm sinh dùng bánh xe chọn, mặc định trống (không gợi ý năm đủ tuổi).
- Hai ô đồng ý mặc định **chưa tích**. Link mở trang văn bản trong app, có nút quay lại.
- Hồ sơ `vn`: sau "Bắt đầu" → `vn_phone_verify` (số điện thoại, OTP 6 số, gửi lại sau 60 giây). Dưới 16 tuổi → `guardian_consent` (số điện thoại phụ huynh + OTP, giải thích ngắn vì sao).
- Hồ sơ `global`: vào `tutorial` ngay.

## 4. `tutorial` và `leader_create`

Nguồn: [D02-Tutorial-Detail](../01-Gameplay/D02-Tutorial-Detail.md), `tutorial_steps.json` TUT_001–011.

- Lớp hướng dẫn là một lớp phủ mờ 60% có **một lỗ sáng** quanh đối tượng cần chạm và một bàn tay chỉ. Không có chữ ở bước tìm trứng (D02.02); các bước khác tối đa một câu ≤ 60 ký tự.
- Không có nút "Bỏ qua hướng dẫn" ở 10 bước bắt buộc (tổng ~2,5 phút); cảnh cập đảo có "Bỏ qua" sau 3 giây.
- Chạm ngoài lỗ sáng: bàn tay rung nhẹ, không có âm báo lỗi.
- Ngắt giữa chừng (thoát app): mở lại tiếp đúng bước theo cờ server (`egg_found`, `farm_1_built`…).
- `leader_create`: hai thẻ mẫu nam/nữ (chạm chọn), ô tên 3–16 ký tự có dấu, nút "Tên ngẫu nhiên", nút chính "Xác nhận". Lỗi tên: hiện dưới ô, chữ đỏ + biểu tượng "!" (không chỉ màu).
- Sau TUT_011: thẻ **"Hành trình đầu tiên"** (dưới trái, trong thẻ mục tiêu cạnh Nhiệm vụ · Việc cần làm) với bước hiện tại, phần thưởng và nút "Đi tới". Mặc định chỉ là chữ "Hành trình n/10" cuối thẻ mục tiêu; chạm mở thẻ đầy đủ ngay phía trên, nút "Ẩn" thu lại.

## 5. `island` — Đảo và HUD

**Mục đích:** nhà của người chơi; thấy trạng thái và việc cần làm trong 10 giây. Bố cục HUD: [UX01 §4](UX01-Principles-IA.md#4-hud-đảo). Wireframe W01.

| Thành phần | Mã UX05 | Hành vi |
|---|---|---|
| Thanh tài nguyên 6 số | C-03 | Dải mảnh 30 dp bán trong suốt sát mép trên, số 16 sp đậm. Rút gọn (12,4K), chạm mở `resource_ledger`. Số tăng chạy 300 ms khi có receipt. Mỗi ô rộng theo số của nó |
| Avatar thủ lĩnh | C-04 | Ảnh + cấp + vòng XP; mở `leader_profile` |
| Nút chính | C-01 | Một hàng tròn 48 dp, nhãn 12 sp đậm viền nâu: PvE · Rồng · Xây (Xây sát góc phải dưới) |
| Thẻ mục tiêu | C-02 + C-08 | Dưới trái, một dải mảnh: Nhiệm vụ · Việc cần làm (biểu tượng không hộp, huy hiệu tròn) · "Hành trình n/10" |
| Menu hệ thống | C-02 | Bánh răng nhỏ sát góc phải trên; dưới nó Túi · ≡ (ngăn kéo Hộp thư, Codex). Biểu tượng không hộp, vùng chạm 48, nhãn chữ hiện khi chạm giữ, ẩn khi tính năng chưa mở |
| Thanh thợ | C-12 | Việc đang chạy: thẻ đếm ngược ở dưới trái. Ô rảnh/khóa: chấm trong viên "Thợ ●●○" cạnh dải tài nguyên |
| Bong bóng thu hoạch | C-20 | Nổi trên công trình đầy ≥ 50%; chạm = `building.collect` |
| Biểu tượng trên đầu rồng | C-21 | Chỉ khi có hậu quả: đói, kiệt sức, sức khỏe thấp, ấp/tiến hóa xong (D21.14) |

**Cử chỉ camera:** kéo một ngón = pan; chụm hai ngón = zoom (3 mức chặn mềm); chạm = chọn; giữ trên công trình 0,5 giây = vào chế độ di chuyển (có nút "Di chuyển" thay thế trong panel). Không xoay camera (D21.01).

**Khung mở màn:** camera vào giữa vùng đã xây, gần hơn mức vừa (UX10 §2) để nhà cửa chiếm phần lớn màn; chỉ nới ra tới mức vừa khi vùng đã xây rộng. Tâm khung lùi sang phải 6% bề ngang màn để cụm nhà không dồn sát cột nút bên phải.

**Nhãn công trình:** không hộp nền, chỉ vạch màu loại · tên chữ trắng 12 sp viền nâu đậm + bóng; "Cấp n" chỉ thêm khi phóng gần hơn khoảng cách 38. (Còn hiện thường trực vì mô hình thử nghiệm khó phân biệt; khi có art thật có thể chỉ hiện khi chạm.)

**Trạng thái:** `loading` (đảo dựng dần, HUD hiện số đã cache, mờ 50%) · `ready` · `offline_reconnect` (banner, nút ghi khóa, xem được).

**`welcome_back`:** chỉ khi vắng > 4 giờ: "Khi bạn vắng mặt" — tối đa 3 dòng (sản xuất được bao nhiêu, việc nào xong, rồng nào đói) và nút **Thu hoạch tất cả**. Đóng bằng chạm nền.

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_island_hud_resources` | Tài nguyên | L | — | `resource_ledger` | — | — |
| `UI_island_dragon` | Chọn rồng | L | — | `dragon_profile` | — | — |
| `UI_island_building` | Chọn công trình | L | — | `building` | — | — |
| `UI_island_quest` | Nhiệm vụ | L | — | `quest` | — | — |
| `UI_island_pve` | Thử thách | L | — | `pve` | — | — |
| `UI_island_harvest_all` | Thu hoạch tất cả | M | `building.collect_all` | `island` | — | — |
| `UI_island_feed_all` | Cho ăn cả đàn | M | `dragon.feed_all` | `island` | — | `INVALID_QUANTITY`, `INSUFFICIENT_FOOD` |

## 6. `todo` — Việc cần làm

**Mục đích:** gom mọi việc làm được ngay; là trục của phiên 5 phút (DIR.03). Logic và thứ tự dòng: [UX01 §4.1](UX01-Principles-IA.md#41-việc-cần-làm-todo). Wireframe W02.

- Panel L2 bên phải, cao tối đa 45% màn, rộng 560 dp. Mỗi dòng 72 dp: biểu tượng · mô tả 1 dòng · nút hành động 48 dp ở bên phải.
- Nút trên dòng thu hoạch và cho ăn **gọi server ngay**; dòng chuyển sang trạng thái chờ rồi biến mất khi có receipt, kèm số tài nguyên bay về HUD.
- Dòng còn lại điều hướng bằng điểm vào sâu (UX01 §3.2) và đóng panel.
- Trống: minh họa nhỏ + "Đảo đang ổn. Việc tiếp theo lúc {giờ}." Không thúc mua gì.

## 7. `resource_ledger` — Chi tiết tài nguyên

Hộp thoại nhỏ neo dưới thanh tài nguyên: số chính xác của sáu tài nguyên (nhóm hàng nghìn theo locale, D21.41–42) và nút **Tới Kho** để xem ngưỡng bảo vệ (D21.02). Không sản lượng/giờ, không biểu đồ (D11.47). Chạm ngoài để đóng. Chi tiết các kho: [UX09](UX09-Storage-Inventory.md).

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_resource_ledger_close` | Đóng | L | — | `resource_ledger` | — | — |

## 8. `building` — Panel công trình

**Mục đích:** một chỗ để xem và làm mọi việc với công trình đã chọn (D21.11). Wireframe W03.

~~~text
┌──────────────────────────── Nông trại · Cấp 4 ───────────────────────── [×] ┐
│ [Ảnh]  Sản xuất 60 thức ăn/giờ → Cấp 5: 75/giờ                             │
│        Đệm: 180 / 240 ███████░░                                            │
│ Nâng cấp: 820 vàng · 400 gỗ · 30 phút · cần 1 thợ   [Di chuyển] [⋯]       │
│                                     [ Thu hoạch 180 ]  [ Nâng cấp (64 dp) ]│
└──────────────────────────────────────────────────────────────────────────────┘
~~~

- **Nút chính** đổi theo trạng thái: có hàng → "Thu hoạch"; đang nâng → "Xem tiến độ" (và "Hủy" trong menu ⋯); rảnh → "Nâng cấp". Chỉ một nút 64 dp, nút còn lại 48 dp.
- Thiếu tài nguyên: số thiếu tô đỏ **kèm** biểu tượng "thiếu" và chữ "Thiếu 120 gỗ"; nút chính đổi thành "Thiếu tài nguyên" bị khóa, chạm vào hiện nguồn kiếm (C-16).
- Ba tab trên panel: **Thông tin** (mặc định, như hình), **Nâng cấp** (chỉ số cấp hiện tại và cấp kế, 2 bậc mỗi cấp theo DIR.09 với thanh bậc), **Chuyên môn** (ẩn tới khi mở nghiên cứu, D04-Detail §5).
- Công trình đặc biệt có thêm một nút vào màn riêng: Tổ rồng → `hatch`, Học viện → `research` (P2), Kho → bảng ngưỡng bảo vệ ([UX09 §1.2](UX09-Storage-Inventory.md#12-panel-kho-cơ-bản-bld_008-và-kho-tinh-thể-bld_011)).
- Nâng cấp không có hộp xác nhận (huỷ được, D21.39); Hủy việc có `confirm_irreversible` nói rõ phần hoàn trả.

**Trạng thái:** `locked` (bóng mờ + "Mở ở nhà chính {n}") · `active` (đang xây/nâng, thanh tiến độ, giờ xong) · `ready` (đầy hàng) · `insufficient`.

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_building_build` | Xây | M | `building.create` | `building` | — | `FEATURE_LOCKED`, `HQ_LOCKED`, `CELL_OCCUPIED`, `NO_BUILDER`, `INSUFFICIENT` |
| `UI_building_upgrade` | Nâng cấp | M | `building.upgrade` | `building` | — | `NOT_OWNED`, `LEVEL_INVALID`, `HQ_LOCKED`, `NO_BUILDER`, `INSUFFICIENT` |
| `UI_building_collect` | Thu hoạch | M | `building.collect` | `building` | — | `NOT_PRODUCER` |
| `UI_building_cancel` | Hủy | M | `building.cancel_job` | `building` | Có | `NOT_OWNED`, `JOB_FINISHED`, `PREVIEW_EXPIRED` |

## 9. `build_catalog` và `placement`

**`build_catalog`** (L3, wireframe W04): tab theo nhóm (Sản xuất, Rồng, Kho, Trang trí, Đường). Mỗi thẻ: ảnh, tên, giá, thời gian, số đã xây / tối đa. Thẻ khóa hiện "Nhà chính {n}". Chọn thẻ → `placement`.

**`placement`** thay HUD bằng thanh công cụ đặt:
- Lưới ô hiện mờ; công trình đi theo ngón tay, snap ô (D21.08).
- Hợp lệ: viền xanh + biểu tượng ✓; không hợp lệ: viền đỏ + biểu tượng ✕ + chữ lý do ("Chồng lên đường", "Ngoài đảo"). Không chỉ dùng màu.
- Thanh dưới: **Xoay** · **Hủy** · **Đặt (64 dp)**. Đặt gọi `building.create`; trong lúc chờ công trình hiện bán trong suốt có vòng xoay.
- Di chuyển công trình đã có dùng cùng chế độ; không tốn tài nguyên.
- Chế độ sửa đảo (P3, D21.09–10): bản nháp layout, nút "Cất tạm", 5 slot layout; chỉ phác khung.

## 10. `leader_profile` — Hồ sơ thủ lĩnh

Ba tab: **Hồ sơ** (tên, mẫu, cấp và XP, danh hiệu đang đeo, số rồng, cấp nhà chính, codex %), **Danh hiệu** (lưới danh hiệu đã mở, chạm để đeo), **Lịch sử** (sự kiện kinh tế lớn 30 ngày: bị cướp, hoàn trả, biên nhận kim cương — D11.48). Nút "Đổi tên" (theo D01) và "Tiến trình" (`progress`). Không so sánh với người khác ở P1.

## 11. `dragon_list` — Đàn rồng

**Mục đích:** tìm trong tới 1.000 owned, tối đa 40 active; phân trang ≤50. Wireframe W05.

- Lưới thẻ 3 hàng, cuộn ngang, danh sách ảo hóa (D21.44). Thẻ 160 × 200 dp: chân dung, tên, cấp, biểu tượng nguyên tố (hình + màu), huy hiệu trạng thái (đói / bận / đang tiến hóa).
- Thanh trên: sắp xếp (Cấp, Độ hiếm, Mới nhất, Đói trước) · lọc nguyên tố · lọc giai đoạn tuổi · ô tìm tên. Hiện owned/owned_cap và active/active_cap riêng.
- Nút chính: **Cho ăn tất cả** (cùng thao tác `UI_island_feed_all`).
- Chạm thẻ → `dragon_profile`.

## 12. `dragon_panel` và `dragon_profile`

**`dragon_panel`** (L2): chạm rồng trên đảo. Tên, cấp, 3 thanh no/năng lượng/sức khỏe, việc đang làm. Nút chính **Cho ăn**; nút phụ **Hồ sơ**, **Giao việc**.

**`dragon_profile`** (L3, wireframe W06): bên trái là mô hình rồng xoay được bằng kéo (chỉ trục ngang), giữa là cột tab dọc, bên phải là nội dung. D21.13 liệt kê 8 nhóm thông tin; gom thành **5 tab** vì màn ngang chỉ cao ~410 dp, 5 tab × 56 dp vừa khít còn 7 tab thì không:

| Tab | Gom các nhóm D21.13 | Nội dung | Thao tác chính |
|---|---|---|---|
| Tổng quan | Tổng quan, sinh học, nhiệm vụ | Loài, họ, độ hiếm, giai đoạn tuổi, cấp + XP, chỉ số chiến đấu; 3 chỉ số no/năng lượng/sức khỏe với lý do chặn (C-11, D21.15, không dự báo); việc đang làm | Cho ăn, Giao việc |
| Di truyền | Gen/huyết thống, nguyên tố | Gen đã biết, huyết thống, nút phả hệ tải theo nhánh (D21.18) → `genetics_view`; nguyên tố chủ/phụ, affinity, thành thạo, kháng (D21.23) | Xem phả hệ, Lai tạo |
| Kỹ năng | Kỹ năng | 5 ô đang trang bị, tối đa 8 kỹ năng đã học → `skills` | Quản lý |
| Trang bị | Gear | 3 ô (tấn công mở ở cấp 5, phòng thủ 15, hỗ trợ 25), bộ đang dùng → `gear_view` | Quản lý |
| Tiến hóa | Tiến hóa | Nhánh khả dụng, lượt còn → `evolve` | Tiến hóa |

- Mũi tên trái/phải ở hai bên mô hình để chuyển sang rồng trước/sau theo thứ tự `dragon_list` hiện tại.
- Menu ⋯: Đổi tên, Thả rồng (P2 nếu có; `confirm_irreversible`).

**Trạng thái:** `ready` · `busy` (đang làm việc/trận: thao tác ghi khóa, nói lý do) · `locked` (tab chưa mở) · `insufficient`.

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_dragon_profile_feed` | Cho ăn | M | `dragon.feed` | `dragon_profile` | — | `NOT_OWNED`, `DRAGON_BUSY`, `INVALID_QUANTITY`, `INSUFFICIENT_FOOD` |
| `UI_dragon_profile_skills` | Kỹ năng | L | — | `skills` | — | — |
| `UI_dragon_profile_genetics` | Di truyền | L | — | `genetics_view` | — | — |
| `UI_dragon_profile_evolution` | Tiến hóa | L | — | `evolve` | — | — |
| `UI_dragon_profile_gear` | Trang bị | L | — | `gear_view` | — | — |

**`genetics_view`:**

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_genetics_view_pedigree` | Phả hệ | L | — | `genetics_view` | — | — |

## 13. `skills` — Kỹ năng

**Mục đích:** học, trang bị, nâng cấp kỹ năng; so sánh khách quan, không gợi ý (D21.21). Wireframe W07.

- Trái: 5 ô trang bị (kéo thả hoặc chạm ô rồi chạm kỹ năng). Phải: danh sách kỹ năng đã học (≤ 8) và cuộn sách có thể học.
- Thẻ kỹ năng: biểu tượng, tên, cấp 1–5, loại (chủ động/bị động), hồi chiêu, hệ số. Chạm giữ = so sánh với kỹ năng đang ở ô đã chọn (hai cột, chỉ số khác nhau tô đậm).
- Nâng cấp: hiện số sách, tỷ lệ thành công và pity từ `skill.upgrade_preview` (ví dụ "80% · bảo hộ sau 1 lần trượt"). Không có nút "Tự trang bị".

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_skills_learn` | Học | M | `skill.learn` | `skills` | — | `NOT_OWNED`, `BUSY`, `ALREADY_LEARNED`, `SKILL_CAP`, `ITEM_MISSING` |
| `UI_skills_equip` | Trang bị | M | `skill.equip` | `skills` | — | `NOT_OWNED`, `BUSY`, `SKILL_NOT_LEARNED`, `SLOT_CAP`, `DUPLICATE_SKILL` |
| `UI_skills_upgrade` | Nâng cấp | M | `skill.upgrade` | `skills` | — | `NOT_OWNED`, `BUSY`, `SKILL_NOT_LEARNED`, `LEVEL_INVALID`, `ITEM_MISSING` |
| `UI_skills_preview` | Xem trước | P | `skill.upgrade_preview` | `skills` | — | — |

## 14. `gear_view` — Trang bị

**Mục đích:** mặc, so sánh, cường hóa, khảm ngọc, nâng độ hiếm, đổi bộ (D21.22). Wireframe W08.

- Trái: 3 ô trang bị của rồng, ô khóa hiện "Mở ở cấp {5/15/25}". Ba nút bộ 1–3 (preset), bộ đang dùng có viền.
- Phải: danh sách trang bị trong túi lọc theo ô; thẻ so sánh hai cột khi chọn.
- Cường hóa (tối đa +10): hộp xem trước hiện giá, tỷ lệ thành công (100% → 50%), số lần trượt còn lại tới bảo hộ, chỉ số trước/sau. Nút "Cường hóa" mở `confirm_cost`.
- Nâng độ hiếm: chọn 3 món cùng ô, xem trước đầu ra, xác nhận.

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_gear_view_inspect` | Xem trang bị | L | — | `gear_view` | — | — |
| `UI_gear_view_equip` | Mặc trang bị | M | `gear.equip` | `gear_view` | — | `NOT_OWNED`, `BUSY`, `LEVEL_INVALID`, `GEAR_INCOMPATIBLE`, `GEAR_ALREADY_EQUIPPED` |
| `UI_gear_view_unequip` | Tháo trang bị | M | `gear.unequip` | `gear_view` | — | `NOT_OWNED`, `BUSY`, `GEAR_NOT_EQUIPPED` |
| `UI_gear_view_enhance_preview` | Xem trước cường hóa | P | `gear.enhance_preview` | `gear_view` | — | `NOT_OWNED`, `LEVEL_INVALID` |
| `UI_gear_view_enhance` | Cường hóa | M | `gear.enhance` | `gear_view` | Có | `NOT_OWNED`, `BUSY`, `LEVEL_INVALID`, `INSUFFICIENT`, `ITEM_MISSING`, `PREVIEW_EXPIRED` |
| `UI_gear_view_socket` | Khảm ngọc | M | `gear.socket` | `gear_view` | Có | `FEATURE_LOCKED`, `NOT_OWNED`, `BUSY`, `SOCKET_CAP`, `ITEM_MISSING`, `SOCKET_OCCUPIED` |
| `UI_gear_view_unsocket` | Tháo ngọc | M | `gear.unsocket` | `gear_view` | Có | `FEATURE_LOCKED`, `NOT_OWNED`, `BUSY`, `SOCKET_EMPTY` |
| `UI_gear_view_rarity_preview` | Xem trước nâng độ hiếm | P | `gear.rarity_preview` | `gear_view` | — | `FEATURE_LOCKED`, `NOT_OWNED`, `GEAR_RECIPE_INVALID` |
| `UI_gear_view_rarity_upgrade` | Nâng độ hiếm | M | `gear.rarity_upgrade` | `gear_view` | Có | `FEATURE_LOCKED`, `NOT_OWNED`, `GEAR_RECIPE_INVALID`, `BUSY`, `PREVIEW_EXPIRED` |
| `UI_gear_view_preset_apply` | Đổi bộ trang bị | M | `gear.preset_apply` | `gear_view` | — | `NOT_OWNED`, `BUSY`, `GEAR_ALREADY_EQUIPPED`, `GEAR_INCOMPATIBLE`, `LEVEL_INVALID` |

## 15. `hatch` — Ấp trứng

**Mục đích:** biến trứng thành rồng; thấy ô ấp, kho trứng và sức chứa đàn (D21.19). Wireframe W09.

~~~text
┌─ Ấp trứng ───────────────────── Đàn 12/20 · Kho trứng 4/8 ───────── [×] ┐
│ Ô ấp:  [● Trứng Lửa 12:40]  [ + Trống ]  [🔒 Nghiên cứu]                  │
│ Kho trứng:  [Trứng Mộc] [Trứng Thủy] [Trứng ?] [Trứng Lôi]               │
│ Đã chọn: Trứng Thủy · Phổ thông · 30 phút · Họ Thủy Long                 │
│                                            [ Ấp (64 dp) ]               │
└────────────────────────────────────────────────────────────────────────────┘
~~~

- Ô ấp: 1 mặc định, tối đa 3 (mở qua nghiên cứu). Ô chạy hiện vòng tiến độ và giờ xong; ô xong rung nhẹ và có nút **Nhận rồng**.
- Kho trứng 6–26 ô; trứng không hết hạn. Active full vẫn ấp, claim preserved. Owned + hatch reservation full: khóa Ấp, giữ trứng; HQ mở owned cap, không phải Tổ rồng.
- **`hatch_reveal`**: trứng nứt (≤ 3 giây, có nút Bỏ qua), rồng hiện với tên, độ hiếm, nguyên tố; nút **Đặt tên** và **Về đảo**. Không hiện chỉ số ẩn.

**Trạng thái:** `empty` · `active` · `ready` · `cap_full`.

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_hatch_select` | Chọn trứng | L | — | `hatch` | — | — |
| `UI_hatch_preview` | Xem trước | P | `egg.hatch_preview` | `hatch` | — | — |
| `UI_hatch_start` | Ấp | M | `egg.hatch_start` | `hatch` | — | `NOT_OWNED`, `HATCH_SLOT_FULL`, `DRAGON_CAP_FULL`, `PREVIEW_EXPIRED` |
| `UI_hatch_claim` | Nhận rồng | M | `egg.hatch_claim` | `dragon_profile` | — | `NOT_OWNED`, `NOT_READY`, `ALREADY_CLAIMED` |

## 16. `breed` — Lai tạo

**Mục đích:** chọn cặp bố mẹ và hiểu kết quả có thể có, không hứa trước (D21.17). Wireframe W10.

- Hai ô bố/mẹ lớn ở giữa, danh sách ứng viên bên dưới. Rồng không hợp lệ vẫn hiện nhưng mờ, chạm vào nói lý do (chưa trưởng thành, huyết thống gần, sức khỏe thấp).
- Xem trước từ `breed.preview`: loài có thể ra với xác suất (thanh ngang có số %), gen đã biết có thể truyền, thời gian, giá. Ghi rõ "Xác suất, không đảm bảo".
- Nút **Bắt đầu lai** → `confirm_cost` (giá, thời gian, bố mẹ bận trong bao lâu). Ô kho trứng được giữ chỗ khi bắt đầu.

**Trạng thái:** `invalid_pair` · `busy` · `ready` · `insufficient`.

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_breed_select_parents` | Chọn bố mẹ | L | — | `breed` | — | — |
| `UI_breed_preview` | Xem kết quả dự kiến | P | `breed.preview` | `breed` | — | — |
| `UI_breed_confirm` | Bắt đầu lai | M | `breed.start` | `breed` | Có | `PAIR_INVALID`, `AGE_LOCKED`, `BUSY`, `KINSHIP_BLOCKED`, `BIOLOGY_LOW`, `EGG_CAP_FULL`, `PREVIEW_EXPIRED`, `INSUFFICIENT` |

## 17. `evolve` — Tiến hóa

**Mục đích:** chọn nhánh, thấy rõ giá, xác suất, lượt còn và thứ được giữ (D21.20). Wireframe W11.

- Hàng nhánh (E1 → E2 → E3, EX nếu có) dạng cây ngang; nhánh khóa hiện điều kiện thiếu.
- Panel xem trước: mô hình trước/sau, yêu cầu (cấp, vật phẩm), thời gian, giá, **xác suất** (thường 100%; EX 40% + 10 điểm mỗi lần trượt, bảo hộ sau 6 lần), **lượt tiến hóa còn {n}/6**, dòng cố định "Giữ nguyên: cấp, kỹ năng, kích thước".
- Nút **Tiến hóa** → `confirm_cost`. Khi chạy: rồng đóng băng no (D08.28), hồ sơ hiện thanh tiến độ.
- Thất bại (chỉ EX): "Lần này chưa thành. Bảo hộ: {k}/6." Không hoạt ảnh gây buồn kéo dài.

**Trạng thái:** `locked` · `active` · `failed` · `pity` · `ready`.

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_evolve_branch` | Chọn nhánh | L | — | `evolve` | — | — |
| `UI_evolve_preview` | Xem trước | P | `evolution.preview` | `evolve` | — | — |
| `UI_evolve_confirm` | Tiến hóa | M | `evolution.start` | `evolve` | Có | `NOT_OWNED`, `BUSY`, `REQ_MISSING`, `PREVIEW_EXPIRED`, `NO_EVOLUTION_ATTEMPT`, `INSUFFICIENT` |
| `UI_evolve_claim` | Nhận kết quả | M | `evolution.claim` | `dragon_profile` | — | `NOT_OWNED`, `NOT_READY`, `ALREADY_CLAIMED` |

## 18. `pve` — Bản đồ màn

**Mục đích:** chọn màn PvE quanh đảo (20 màn ở bản đầu). Wireframe W12.

- Bản đồ cuộn ngang các vùng (Bìa rừng…), mỗi màn là một nút tròn 64 dp nối đường. Màn đã thắng có dấu ✓; màn kế tiếp nhấp nháy nhẹ; màn khóa có ổ khóa và "Nhà chính {n}".
- Chọn màn → thẻ bên phải: tên, kẻ địch (biểu tượng nguyên tố), cấp rồng gợi ý, số rồng gợi ý, thưởng lần đầu / thưởng lặp, **lượt thưởng lặp còn {n}/3 hôm nay**, điều kiện thắng (`win_condition`), vai trò gợi ý (`recommended_roles`, ghi rõ "gợi ý, không bắt buộc"), mô tả ngắn (`description_vi`) và dòng cố định "Thua không mất rồng hay tài nguyên" (`on_defeat`). Màn trùm có thêm chip "Trùm · {n} giai đoạn" (`boss_phase_config`). Nút chính **Chuẩn bị**.

**Trạng thái:** `locked` · `ready` · `busy` · `result` · `reconnect`.

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_pve_stage` | Chọn màn | L | — | `pve` | — | — |
| `UI_pve_lineup` | Đội hình | L | — | `pve` | — | — |
| `UI_pve_tactics` | Chiến thuật | L | — | `pve` | — | — |
| `UI_pve_resolve` | Đánh | M | `battle.resolve` | `pve_result` | — | `FEATURE_LOCKED`, `STAGE_LOCKED`, `LINEUP_INVALID`, `DRAGON_INELIGIBLE`, `TACTICS_INVALID`, `VERSION_MISMATCH` |
| `UI_pve_replay` | Phát lại | L | — | `pve_result` | — | — |
| `UI_pve_skip` | Bỏ qua | L | — | `pve_result` | — | — |

## 19. `pve_prep` — Chuẩn bị trận

Theo D21.27. Wireframe W13.

- 5 ô vị trí (position 0–4). Nhãn "hàng trước/hàng sau" chỉ là bố trí, không cộng sức mạnh (D13.04). Đội lần trước được nạp sẵn: đánh lại chỉ cần 1 chạm "Đánh".
- Dưới: danh sách rồng khả dụng; rồng đang bận/đói/kiệt sức hiện mờ với lý do.
- Bên phải: kẻ địch, nguyên tố khắc chế (biểu tượng + chữ "Mạnh hơn"/"Yếu hơn"), chiến thuật (mục tiêu ưu tiên) chọn từ danh sách.
- Nút chính **Đánh (64 dp)**: gửi `battle.resolve`; nút chuyển trạng thái chờ; p95 ≤ 1,5 giây tới phát lại.

## 20. `battle_replay` — Phát lại trận

Theo D21.28 và [D13-Combat-Detail](../01-Gameplay/D13-Combat-Detail.md). Wireframe W14.

- Kết quả đã có ở server; phát lại chỉ để xem. **Không** có nút lệnh, không avatar thủ lĩnh.
- Dưới: 5 thẻ rồng ta (chân dung, thanh HP, khiên, biểu tượng kỹ năng đang thi triển). Trên: thanh HP địch, đồng hồ trận.
- Phải trên: tốc độ **1× / 2× / 4×** (nhớ lựa chọn), nút **Bỏ qua** 64 dp (1 chạm, D21-Detail §6).
- Tín hiệu combat dùng hình + màu + chữ (D21.29); chế độ giảm chuyển động tắt rung màn và chớp sáng.

## 21. `pve_result` — Kết quả

Hộp thoại L4: **Thắng** hoặc **Thua** (chữ lớn + biểu tượng, không chỉ màu), phần thưởng (C-18), XP mỗi rồng, lượt thưởng lặp còn lại. Nút: **Đánh lại** · **Màn kế tiếp** (chính khi thắng) · **Về đảo**. Thua: một dòng gợi ý khách quan ("Kẻ địch hệ Thủy mạnh hơn rồng hệ Hỏa") — không gợi ý mua gì.

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_pve_result_replay` | Phát lại | L | — | `pve_result` | — | — |
| `UI_pve_result_skip` | Bỏ qua | L | — | `pve_result` | — | — |
| `UI_pve_result_back` | Về đảo | L | — | `pve_result` | — | — |

## 22. `quest` — Nhiệm vụ

Theo [D20-Progression-Detail §10](../01-Gameplay/D20-Progression-Detail.md#10-ui). Wireframe W15.

- 3 tab: **Chính · Ngày · Tuần**. Dòng nhiệm vụ: mô tả, thanh tiến độ "3/5", thưởng, nút **Nhận** (khi xong) hoặc **Đi tới** (điểm vào sâu).
- Nút **Nhận tất cả** ở đầu tab khi có ≥ 2 dòng nhận được.
- Ngày/Tuần hiện giờ làm mới theo giờ địa phương; không đếm ngược đỏ gây áp lực.
- `progress`: mốc nhà chính kế tiếp và điều kiện khách quan, không dự báo kinh tế (D20.41).

**Trạng thái dòng:** `locked` · `active` · `claimable` · `claimed`.

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_quest_track` | Theo dõi | L | — | `quest` | — | — |
| `UI_quest_claim` | Nhận thưởng | M | `quest.claim` | `quest` | — | `NOT_OWNED`, `NOT_READY`, `ALREADY_CLAIMED` |

## 23. `mail` — Hộp thư

Theo D21.33 và D20-Detail §9. Mã màn theo GSD là `mail` (trước đây khung này gọi `mailbox`). Ba nhóm tab: **Phần thưởng · Báo cáo · Thông báo**. Thư có hạn hiện "Còn {n} ngày". **Nhận tất cả** chỉ nhận thư không cần chọn (an toàn); thư có lựa chọn phải mở. Báo cáo trận (P3) mở `battle_replay`. Đặc tả sâu: [S51](screens/S51-mail.md).

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_mail_claim` | Nhận | M | `mail.claim` | `mail` | Có | `FEATURE_LOCKED`, `ALREADY_CLAIMED` |
| `UI_mail_claim_all` | Nhận tất cả | M | `mail.claim_all` | `mail` | Có | `FEATURE_LOCKED`, `ALREADY_CLAIMED` |

## 24. `bag` — Túi đồ

Lưới ô 96 dp, tab (Tất cả, Nguyên liệu, Sách, Trứng, Trang bị, Khác), ô số lượng ở góc. Chạm → thẻ chi tiết bên phải: mô tả, nguồn kiếm, nút **Sử dụng** nếu dùng được (chọn số lượng bằng thanh trượt + nút ±, chọn mục tiêu nếu cần). Trống: "Túi trống. Vật phẩm kiếm từ PvE và nhiệm vụ."

**Trạng thái:** `empty` · `ready` · `pending`.

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_bag_filter` | Lọc | L | — | `bag` | — | — |
| `UI_bag_inspect` | Chi tiết | L | — | `bag` | — | — |
| `UI_bag_use` | Sử dụng | M | `item.use` | `bag` | Có | `ITEM_MISSING`, `INVALID_QUANTITY`, `TARGET_INVALID`, `PREVIEW_EXPIRED` |

## 25. `codex`

Lưới loài theo họ (6 họ cổ, xem [LORE](../02-World-Art-Audio/LORE.md)). Bốn trạng thái theo D20-Detail §6; chưa biết là bóng đen "???", đã thấy hiện tên và hình, từng sở hữu và đang có hiện đầy đủ. Tab Tiến hóa hiện các dạng đã mở. Lọc theo họ, nguyên tố, độ hiếm. Mốc codex có thưởng nhận ở đây. Chỉ đọc trừ nhận mốc.

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_codex_species` | Loài | L | — | `codex` | — | — |
| `UI_codex_forms` | Tiến hóa | L | — | `codex` | — | — |
| `UI_codex_filter` | Lọc | L | — | `codex` | — | — |

## 26. `settings` và tài khoản

**`settings`** — cột tab trái: Âm thanh · Hiển thị · Trợ năng · Thông báo · Ngôn ngữ · Tài khoản · Hỗ trợ · Pháp lý.

| Tab | Mục |
|---|---|
| Âm thanh | Nhạc, hiệu ứng, giọng rồng (thanh trượt 0–100), tắt hết |
| Hiển thị | Chất lượng (Thấp/Trung/Cao, tự đặt bằng benchmark), 30/60 FPS, tiết kiệm pin |
| Trợ năng | Cỡ chữ 100/125/150/200%, tương phản cao, giảm chuyển động, rung, chế độ mù màu (thêm hoa văn) |
| Thông báo | Bật/tắt theo nhóm (thu hoạch đầy, ấp xong, nhiệm vụ, sự kiện); nghiên cứu xong mặc định tắt (D21.34) |
| Ngôn ngữ | Tiếng Việt, English |
| Tài khoản | → `account_view` |
| Hỗ trợ | Mã người chơi (sao chép), gửi báo lỗi kèm log, trang cộng đồng |
| Pháp lý | Điều khoản, Chính sách riêng tư, giấy phép mã nguồn mở |

Cài đặt hiển thị lưu local (D21.43); đổi có hiệu lực ngay, không nút "Lưu".

**`account_view`:** UID rút gọn, trạng thái liên kết (Khách / Google / Email), khu vực, nút **Liên kết**, **Đăng xuất** (chỉ khi đã liên kết), **Xóa tài khoản**.

**`account_link`:** chọn nhà cung cấp. Xung đột theo D01-Detail §2.3: hai thẻ so sánh cạnh nhau, chọn một, gõ "GIỮ" hoặc giữ nút 3 giây; cảnh báo rõ nếu bản bị bỏ có kim cương mua.

**`account_delete`:** 3 bước — (1) giải thích những gì bị xóa và thời hạn giữ 7 ngày; (2) xác nhận bằng gõ "XÓA"; (3) màn "Đã lên lịch xóa ngày {d}. Đăng nhập lại trước ngày này để hủy." Cùng chức năng có trên web (yêu cầu Google Play).

**`link_reminder`:** thẻ không chặn ở góc trái, theo điều kiện D01-Detail §2.2. Nút **Liên kết** và **Để sau 7 ngày**.

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_settings_audio` | Âm thanh | L | — | `settings` | — | — |
| `UI_settings_language` | Ngôn ngữ | L | — | `settings` | — | — |
| `UI_settings_account` | Tài khoản | L | — | `account_view` | — | — |

**`account_view`:**

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_account_view_link` | Liên kết | M | `account.link` | `account_view` | Có | `FEATURE_LOCKED`, `NOT_READY` |

## 27. `research` — Học viện (P2, khung)

5 tab thời đại, mỗi tab 4 nhánh dạng cột; nút U/S rõ; thẻ công nghệ hiện cấp, tiền đề, giá, thời gian; 2 slot chạy + 1 đặt trước mỗi slot theo pattern hàng chờ C-12; thời đại kế tiếp hiện mờ (D21.24).

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_research_tree` | Cây nghiên cứu | L | — | `research` | — | — |
| `UI_research_start` | Nghiên cứu | M | `research.start` | `research` | — | `FEATURE_LOCKED`, `SLOT_BUSY`, `PREREQ_MISSING`, `LEVEL_INVALID`, `INSUFFICIENT` |
| `UI_research_queue` | Xếp hàng | M | `research.queue` | `research` | — | `FEATURE_LOCKED`, `QUEUE_FULL`, `PREREQ_MISSING`, `LEVEL_INVALID` |

## 28. `story` — Hành trình đảo

5 chương × 5 nhiệm vụ cốt truyện, mỗi chương một NPC; không bắt buộc để nâng Nhà chính, tính cả việc đã làm trước. Mở từ tab **Hành trình** trong `quest`. Đặc tả sâu: [S27](screens/S27-story.md).

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_story_claim` | Nhận thưởng | M | `story.claim` | `story` | Có | `FEATURE_LOCKED`, `NOT_READY`, `ALREADY_CLAIMED` |

## 29. `craft` — Chế tạo

Công thức theo trạm (Nhà chính: trang bị; Tổ rồng: Tinh hoa), tức thời, xem trước bắt buộc, tối đa 10 lần một lệnh. Đặc tả sâu: [S28](screens/S28-craft.md).

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_craft_preview` | Xem trước | P | `craft.preview` | `craft` | — | `FEATURE_LOCKED`, `INSUFFICIENT`, `PREVIEW_EXPIRED` |
| `UI_craft_confirm` | Chế tạo | M | `craft.commit` | `craft` | Có | `FEATURE_LOCKED`, `INSUFFICIENT`, `PREVIEW_EXPIRED` |

## 30. Màn P2–P4 có trong GSD

Đặc tả sâu từng màn ở thư mục [screens/](screens/README.md). Bảng thao tác dưới đây sinh từ `screen_actions.json`.

### 30.1 `world_map` — Quần đảo (P2) · [S72](screens/S72-world-map.md)

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_world_map_select` | Chọn điểm | L | — | `world_map` | — | — |
| `UI_world_map_preview` | Xem đường | P | `mission.preview` | `world_map` | — | `FEATURE_LOCKED`, `ROUTE_BLOCKED`, `NODE_OCCUPIED`, `BUSY` |

### 30.2 `expedition` — Đoàn viễn chinh (P2) · [S72](screens/S72-world-map.md)

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_expedition_start` | Xuất phát | M | `mission.start` | `expedition` | Có | `FEATURE_LOCKED`, `ROUTE_BLOCKED`, `NODE_OCCUPIED`, `BUSY` |
| `UI_expedition_recall` | Thu hồi | M | `mission.recall` | `expedition` | Có | `FEATURE_LOCKED`, `ROUTE_BLOCKED`, `NODE_OCCUPIED`, `BUSY` |
| `UI_expedition_claim` | Nhận hàng | M | `mission.claim` | `expedition` | Có | `FEATURE_LOCKED`, `ROUTE_BLOCKED`, `NODE_OCCUPIED`, `BUSY` |

### 30.3 `defense` — Phòng thủ (P3) · [S71](screens/S71-defense.md)

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_defense_assign` | Gán hộ vệ | M | `defense.assign` | `defense` | Có | `FEATURE_LOCKED`, `NOT_READY` |
| `UI_defense_save` | Lưu bố cục | M | `defense.save_layout` | `defense` | Có | `FEATURE_LOCKED`, `NOT_READY` |
| `UI_defense_activate` | Đổi bố cục | M | `defense.activate_layout` | `defense` | Có | `FEATURE_LOCKED`, `NOT_READY` |

### 30.4 `raid` — Đột kích (P3) · [S80](screens/S80-raid.md)

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_raid_search` | Tìm đối thủ | P | `raid.search_preview` | `raid` | — | `FEATURE_LOCKED`, `SHIELD_ACTIVE`, `RAID_CAP`, `REGION_LOCKED` |
| `UI_raid_preview` | Xem đối thủ | P | `raid.preview` | `raid` | — | `FEATURE_LOCKED`, `SHIELD_ACTIVE`, `RAID_CAP`, `REGION_LOCKED` |
| `UI_raid_resolve` | Đột kích | M | `raid.resolve` | `raid` | Có | `FEATURE_LOCKED`, `SHIELD_ACTIVE`, `RAID_CAP`, `REGION_LOCKED` |

### 30.5 `alliance` — Liên minh (P3) · [S73](screens/S73-alliance.md)

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_alliance_create` | Tạo hội | M | `alliance.create` | `alliance` | Có | `FEATURE_LOCKED`, `ROLE_FORBIDDEN`, `REGION_LOCKED` |
| `UI_alliance_join` | Gia nhập | M | `alliance.join` | `alliance` | Có | `FEATURE_LOCKED`, `ROLE_FORBIDDEN`, `REGION_LOCKED` |
| `UI_alliance_leave` | Rời hội | M | `alliance.leave` | `alliance` | Có | `FEATURE_LOCKED`, `ROLE_FORBIDDEN`, `REGION_LOCKED` |
| `UI_alliance_help` | Trợ giúp | M | `alliance.help` | `alliance` | Có | `FEATURE_LOCKED`, `ROLE_FORBIDDEN`, `REGION_LOCKED` |
| `UI_alliance_donate` | Đóng góp | M | `alliance.donate` | `alliance` | Có | `FEATURE_LOCKED`, `ROLE_FORBIDDEN`, `REGION_LOCKED` |
| `UI_alliance_boss` | Đánh boss | M | `alliance.boss_resolve` | `alliance` | Có | `FEATURE_LOCKED`, `ROLE_FORBIDDEN`, `REGION_LOCKED` |
| `UI_alliance_claim` | Nhận mốc | M | `alliance.claim` | `alliance` | Có | `FEATURE_LOCKED`, `ROLE_FORBIDDEN`, `REGION_LOCKED` |

### 30.6 `market` — Chợ (P3) · [S74](screens/S74-market.md)

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_market_filter` | Lọc | L | — | `market` | — | — |
| `UI_market_list` | Đăng bán | M | `market.list` | `market` | Có | `FEATURE_LOCKED`, `MARKET_BLOCKED`, `PRICE_CHANGED`, `REGION_LOCKED` |
| `UI_market_preview` | Xem tổng tiền | P | `market.buy_preview` | `market` | — | `FEATURE_LOCKED`, `MARKET_BLOCKED`, `PRICE_CHANGED`, `REGION_LOCKED` |
| `UI_market_buy` | Mua | M | `market.buy` | `market` | Có | `FEATURE_LOCKED`, `MARKET_BLOCKED`, `PRICE_CHANGED`, `REGION_LOCKED` |
| `UI_market_cancel` | Hủy đăng | M | `market.cancel` | `market` | Có | `FEATURE_LOCKED`, `MARKET_BLOCKED`, `PRICE_CHANGED`, `REGION_LOCKED` |

### 30.7 `breed_contract` — Hợp đồng lai (P3) · [S74](screens/S74-market.md)

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_breed_contract_preview` | Xem trước | P | `contract.preview` | `breed_contract` | — | `FEATURE_LOCKED`, `PREVIEW_EXPIRED`, `BUSY`, `REGION_LOCKED` |
| `UI_breed_contract_confirm` | Xác nhận | M | `contract.confirm` | `breed_contract` | Có | `FEATURE_LOCKED`, `PREVIEW_EXPIRED`, `BUSY`, `REGION_LOCKED` |
| `UI_breed_contract_cancel` | Rút yêu cầu | M | `contract.cancel` | `breed_contract` | Có | `FEATURE_LOCKED`, `PREVIEW_EXPIRED`, `BUSY`, `REGION_LOCKED` |

### 30.8 `skin_gallery` — Cảnh quan đảo (P4) · [S75](screens/S75-skin-gallery.md)

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_skin_gallery_preview` | Xem thử | L | — | `skin_gallery` | — | — |
| `UI_skin_gallery_buy` | Mua bằng kim cương | M | `skin.buy` | `skin_gallery` | Có | `FEATURE_LOCKED`, `ASSET_NOT_READY` |
| `UI_skin_gallery_apply` | Áp dụng | M | `skin.apply` | `skin_gallery` | Có | `FEATURE_LOCKED`, `ASSET_NOT_READY` |

### 30.9 `events` — Sự kiện (P4) · [S76](screens/S76-events.md)

**Thao tác (từ `screen_actions.json`):**

| Mã | Nhãn | Loại | Endpoint | Đích | XN | Lỗi riêng |
|---|---|---|---|---|---|---|
| `UI_events_detail` | Chi tiết | L | — | `events` | — | — |
| `UI_events_claim` | Nhận mốc | M | `event.claim` | `events` | Có | `FEATURE_LOCKED`, `NOT_READY`, `ALREADY_CLAIMED` |


## ROSTER_V1 — bổ sung thao tác hồ sơ

| Action | Endpoint | Điều kiện |
|---|---|---|
| `UI_dragon_profile_roster_move` | `dragon.roster_move` | owner, idle, cap, đại diện, cooldown, không job/battle; swap nguyên tử |

`dragon.roster_page` đọc theo cursor ≤50; preserved chỉ đọc, không feed/progress/job. Chi tiết [ROSTER_V1](../01-Gameplay/D05-Dragon-Roster-Preservation.md).

## DRAGON_DISCLOSURE_V1 — S30/S32
Bố cục đầy đủ của dragon_profile là mode Chi tiết; mode Đơn giản mặc định chỉ 3 nhóm và 1 CTA chính. Chuyển mode local sau tutorial_done; không thêm screen/endpoint. Không giấu điều kiện, giá, odds, hậu quả ở confirm. [Đặc tả](DRAGON-DISCLOSURE-P1.md).
