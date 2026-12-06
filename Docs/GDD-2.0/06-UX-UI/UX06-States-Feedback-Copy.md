# UX06 — Trạng thái, phản hồi và câu chữ

**Thuộc [khung UX/UI](README.md).** Luật chung cho mọi thao tác: chờ server, lỗi, mất mạng, thông báo và cách viết chữ. Nguồn: D21.35–39, `error_catalog.json`, `mutation_contract.json`.

---

## 1. Vòng đời một thao tác ghi

~~~mermaid
stateDiagram-v2
  [*] --> Idle
  Idle --> Pressed: chạm (phản hồi ≤ 1 khung)
  Pressed --> Pending: gửi request_id mới
  Pending --> Pending: > 1 giây → vòng xoay trên nút
  Pending --> Success: receipt ok
  Pending --> Rejected: lỗi nghiệp vụ
  Pending --> Retrying: OFFLINE / hết 10 giây
  Retrying --> Pending: gửi lại cùng request_id
  Pending --> Locked: SESSION_REPLACED
  Success --> Idle: cập nhật trạng thái từ receipt, toast/animation
  Rejected --> Idle: làm mới trạng thái, hiện lý do + việc kế tiếp
~~~

| Trạng thái | Nút | Màn | Luật |
|---|---|---|---|
| Idle | Bình thường | Bình thường | — |
| Pressed | Lún 80 ms | — | Phản hồi hình ảnh không chờ server |
| Pending ≤ 1 giây | Khóa, không đổi hình | Đối tượng có thể hiện bóng mờ "đang làm" | **Không** trừ số dư, **không** hiện thành công (D21.35) |
| Pending > 1 giây | Vòng xoay thay nhãn | Như trên | Người chơi được rời màn; receipt về sau thì toast |
| Pending > 10 giây | Nhãn "Mạng chậm, thử lại" | — | Tự gửi lại cùng `request_id`; nút chạm được để thử lại tay |
| Success | Trở lại Idle | Số dư chạy, animation | Mọi số lấy từ receipt, không từ dự đoán client |
| Rejected | Trở lại Idle | Toast lỗi hoặc thông báo tại chỗ | Theo bảng §2 |

**Thao tác xem trước** (`preview`): không khóa màn; khung xương tải (C-26) ở vùng kết quả; lỗi chỉ hiện tại vùng đó.
**Thao tác cục bộ**: không có trạng thái chờ.

### 1.1 Nơi hiện lỗi

| Mức | Khi nào | Hình thức |
|---|---|---|
| Tại chỗ | Lỗi gắn với một ô nhập hoặc một lựa chọn (tên, cặp lai, vị trí đặt) | Chữ đỏ + biểu tượng ngay dưới phần tử |
| Toast | Lỗi nghiệp vụ sau khi gửi | C-17, có nút việc kế tiếp nếu có |
| Banner | Mạng, bảo trì sắp tới | C-19 |
| Toàn màn | Phiên bị thay, bắt cập nhật, hết giờ chơi, mất mạng > 30 giây | L5 |

Luật vàng: **lý do + việc hợp lệ kế tiếp** (`error_message_rule` trong `ui_screens.json`). Không hiện mã lỗi thô cho người chơi; mã chỉ ở log và trong "Gửi báo lỗi".

---

## 2. Bảng lỗi đầy đủ

Cột "Câu hiện" lấy nguyên từ `error_catalog.json`. Cột "Việc kế tiếp" là nút hoặc gợi ý đi kèm do bộ này đề xuất. Cột "Khôi phục" là giá trị `recovery` của server.

| Mã | Câu hiện | Việc kế tiếp | Hiện ở | Khôi phục |
|---|---|---|---|---|
| `NOT_OWNED` | Không tìm thấy nội dung thuộc tài khoản. | Làm mới; đóng màn của đối tượng không còn | `building`, `dragon_profile`, `evolve`, `gear_view`, `hatch`, `quest`, `skills` | `refresh_state_show_requirement` |
| `ITEM_MISSING` | Không đủ vật phẩm. | C-16: nguồn kiếm vật phẩm | `bag`, `gear_view`, `skills` | `refresh_state_show_requirement` |
| `BUSY` | Đang có công việc khác. | Hiện việc đang chạy và giờ xong | `breed`, `evolve`, `gear_view`, `skills` | `refresh_state_show_requirement` |
| `DRAGON_BUSY` | Rồng đang bận. | Hiện rồng đang làm gì, giờ xong; nút "Gọi về" nếu được | `dragon_profile` | `refresh_state_show_requirement` |
| `INSUFFICIENT_FOOD` | Không đủ thức ăn khả dụng. | Nút "Thu hoạch" nếu có nông trại đầy | `dragon_profile`, `island` | `refresh_state_show_requirement` |
| `INSUFFICIENT` | Không đủ tài nguyên. | C-16: thiếu bao nhiêu, nguồn kiếm | `breed`, `building`, `evolve`, `gear_view`, `research` | `refresh_state_show_requirement` |
| `INVALID_QUANTITY` | Số lượng không hợp lệ. | Đặt lại bộ chọn số về giá trị hợp lệ | `bag`, `dragon_profile`, `island` | `refresh_state_show_requirement` |
| `PREVIEW_EXPIRED` | Thông tin đã thay đổi, hãy xem lại. | Tự tải lại xem trước tại chỗ, giữ lựa chọn | `bag`, `breed`, `building`, `evolve`, `gear_view`, `hatch` | `refresh_preview` |
| `DRAGON_CAP_FULL` | Sức chứa sở hữu đã đầy. Trứng vẫn an toàn. | Xem mốc HQ/giới hạn kỹ thuật, không gợi ý thả | `hatch` | `show_owned_capacity_and_hq_unlock` |
| `HATCH_SLOT_FULL` | Không còn ô ấp. | Hiện ô ấp sớm xong nhất | `hatch` | `refresh_state_show_requirement` |
| `NOT_READY` | Chưa đủ điều kiện. | Hiện điều kiện còn thiếu hoặc giờ xong | `evolve`, `hatch`, `quest` | `refresh_state_show_requirement` |
| `ALREADY_CLAIMED` | Đã nhận phần thưởng. | Làm mới; bỏ dòng khỏi danh sách (không báo lỗi to) | `evolve`, `hatch`, `quest` | `refresh_state_show_requirement` |
| `PAIR_INVALID` | Cặp bố mẹ không hợp lệ. | Làm mờ ứng viên, nói lý do | `breed` | `refresh_state_show_requirement` |
| `AGE_LOCKED` | Rồng chưa trưởng thành. | Hiện giờ trưởng thành | `breed` | `refresh_state_show_requirement` |
| `KINSHIP_BLOCKED` | Cặp này có quan hệ huyết thống gần. | Gợi ý xem phả hệ | `breed` | `refresh_state_show_requirement` |
| `BIOLOGY_LOW` | Rồng cần nghỉ ngơi hoặc chăm sóc. | Nút "Cho ăn" / "Cho nghỉ" | `breed` | `refresh_state_show_requirement` |
| `EGG_CAP_FULL` | Kho trứng đã đầy. | Nút "Ấp trứng" hoặc nâng Tổ | `breed` | `refresh_state_show_requirement` |
| `REQ_MISSING` | Chưa đạt điều kiện. | Liệt kê điều kiện thiếu | `evolve` | `refresh_state_show_requirement` |
| `NO_EVOLUTION_ATTEMPT` | Không còn lượt tiến hóa. | Giải thích cách thêm lượt (tinh chất) | `evolve` | `refresh_state_show_requirement` |
| `FEATURE_LOCKED` | Tính năng chưa mở. | Hiện mốc mở khóa | `building`, `gear_view`, `pve`, `research` | `refresh_state_show_requirement` |
| `HQ_LOCKED` | Cần nâng cấp nhà chính. | Nút tới Nhà chính | `building` | `refresh_state_show_requirement` |
| `CELL_OCCUPIED` | Vị trí không hợp lệ hoặc đã có vật thể. | Giữ chế độ đặt, viền đỏ + lý do | `building` | `refresh_state_show_requirement` |
| `NO_BUILDER` | Không có thợ rảnh. | Hiện thợ sớm rảnh nhất | `building` | `refresh_state_show_requirement` |
| `LEVEL_INVALID` | Cấp đích không hợp lệ. | Làm mới cấp hiện tại | `building`, `gear_view`, `research`, `skills` | `refresh_state_show_requirement` |
| `NOT_PRODUCER` | Công trình không sản xuất tài nguyên. | Làm mới panel | `building` | `refresh_state_show_requirement` |
| `JOB_FINISHED` | Công việc đã hoàn tất. | Làm mới; hiện nút Nhận | `building` | `refresh_state_show_requirement` |
| `ALREADY_LEARNED` | Rồng đã học kỹ năng này. | Làm mới danh sách kỹ năng | `skills` | `refresh_state_show_requirement` |
| `SKILL_CAP` | Đã đạt giới hạn học. | Giải thích giới hạn 8 kỹ năng đã học | `skills` | `refresh_state_show_requirement` |
| `SKILL_NOT_LEARNED` | Rồng chưa học kỹ năng. | Làm mới; mở danh sách học | `skills` | `refresh_state_show_requirement` |
| `SLOT_CAP` | Không đủ ô kỹ năng. | Gợi ý tháo một kỹ năng | `skills` | `refresh_state_show_requirement` |
| `DUPLICATE_SKILL` | Kỹ năng bị trùng. | Đánh dấu ô trùng | `skills` | `refresh_state_show_requirement` |
| `TARGET_INVALID` | Không thể sử dụng với mục tiêu này. | Mở lại bộ chọn mục tiêu | `bag` | `refresh_state_show_requirement` |
| `STAGE_LOCKED` | Màn chưa mở. | Hiện màn trước cần thắng / mốc nhà chính | `pve` | `refresh_state_show_requirement` |
| `LINEUP_INVALID` | Đội hình không hợp lệ. | Quay lại chuẩn bị, đánh dấu ô lỗi | `pve` | `refresh_state_show_requirement` |
| `DRAGON_INELIGIBLE` | Có rồng chưa đủ điều kiện tham chiến. | Đánh dấu rồng, nói lý do (đói, bận…) | `pve` | `refresh_state_show_requirement` |
| `TACTICS_INVALID` | Chiến thuật không hợp lệ. | Đặt lại chiến thuật mặc định | `pve` | `refresh_state_show_requirement` |
| `VERSION_MISMATCH` | Dữ liệu đã cập nhật; hãy đồng bộ lại. | Tự đồng bộ cấu hình rồi thử lại 1 lần | `pve` | `refresh_state_show_requirement` |
| `SLOT_BUSY` | Ô đang hoạt động. | Hiện việc trong ô và giờ xong | `research` | `refresh_state_show_requirement` |
| `QUEUE_FULL` | Hàng chờ đã đầy. | Hiện hàng chờ | `research` | `refresh_state_show_requirement` |
| `PREREQ_MISSING` | Thiếu công nghệ tiên quyết. | Nút tới công nghệ tiên quyết | `research` | `refresh_state_show_requirement` |
| `SESSION_REPLACED` | Tài khoản đang được sử dụng ở thiết bị khác. | Màn `session_replaced` | mọi thao tác ghi | `return_login` |
| `OFFLINE` | Mất kết nối. Thử lại khi có mạng. | Banner, tự thử lại cùng `request_id` | mọi thao tác ghi | `retry_same_request` |
| `REQUEST_CONFLICT` | Yêu cầu trùng mã nhưng khác nội dung. | Làm mới trạng thái; ghi log (lỗi client) | mọi thao tác ghi | `refresh_state_show_requirement` |
| `GEAR_INCOMPATIBLE` | Trang bị không tương thích với rồng hoặc ô. | Lọc danh sách theo món hợp lệ | `gear_view` | `refresh_state_show_requirement` |
| `GEAR_ALREADY_EQUIPPED` | Trang bị đang được rồng khác sử dụng. | Hỏi "Tháo từ {rồng} và mặc?" | `gear_view` | `refresh_state_show_requirement` |
| `GEAR_NOT_EQUIPPED` | Ô này chưa có trang bị. | Làm mới ô | `gear_view` | `refresh_state_show_requirement` |
| `SOCKET_CAP` | Không đủ ô khảm hợp lệ. | Hiện số ô khảm theo độ hiếm | `gear_view` | `refresh_state_show_requirement` |
| `SOCKET_OCCUPIED` | Ô khảm đã có ngọc. | Gợi ý tháo ngọc cũ | `gear_view` | `refresh_state_show_requirement` |
| `SOCKET_EMPTY` | Ô khảm chưa có ngọc. | Làm mới ô | `gear_view` | `refresh_state_show_requirement` |
| `GEAR_RECIPE_INVALID` | Ba trang bị hoặc đầu ra nâng độ hiếm không hợp lệ. | Đánh dấu món không hợp lệ | `gear_view` | `refresh_state_show_requirement` |
| `ROUTE_BLOCKED` | Tuyến đường không hợp lệ. | Panel điểm hiện lý do; liệt kê điểm cùng loại gần nhất (không tự gửi) | `expedition`, `world_map` | `refresh_state_show_requirement` |
| `NODE_OCCUPIED` | Điểm tài nguyên đang có đoàn khác. | Hiện "Đang có đoàn", giờ dự kiến trống; gợi ý điểm khác | `expedition`, `world_map` | `refresh_state_show_requirement` |
| `SHIELD_ACTIVE` | Đảo đang được bảo vệ. | Thẻ đối thủ chuyển xám "Vừa có khiên"; làm mới danh sách khi hết 60 giây | `raid` | `refresh_state_show_requirement` |
| `RAID_CAP` | Đã đạt giới hạn đột kích. | "Hết lượt có loot hôm nay. Lượt mới sau {t}." | `raid` | `refresh_state_show_requirement` |
| `MARKET_BLOCKED` | Lô hàng không còn đủ số lượng. | Làm mới tin; hiện số còn lại, cho chỉnh số lượng | `market` | `refresh_state_show_requirement` |
| `PRICE_CHANGED` | Giá hoặc số lượng thay đổi. | Hộp hiện giá mới tô vàng, cần xác nhận lại | `market` | `refresh_state_show_requirement` |
| `ROLE_FORBIDDEN` | Vai trò không có quyền. | Làm mới quyền; ẩn nút không còn quyền | `alliance` | `refresh_state_show_requirement` |
| `REGION_LOCKED` | Tính năng chưa khả dụng ở khu vực. | Ẩn tính năng; toast một lần "Chưa có ở khu vực của bạn" | `alliance`, `breed_contract`, `market`, `raid` | `refresh_state_show_requirement` |
| `ASSET_NOT_READY` | Tài sản đồ họa chưa tải xong. | Dùng tạm hình mặc định; thanh tải nhỏ; tự áp khi tải xong | `skin_gallery` | `refresh_state_show_requirement` |

Khi thêm mã lỗi mới vào `error_catalog.json`, thêm một dòng vào bảng này cùng lúc.

---

## 3. Mất mạng và phiên

Chi tiết thời gian ở [UX04 F-16, F-17](UX04-User-Flows.md#f-16--mất-mạng).

- Khi mất mạng, màn vẫn đọc được với dữ liệu cũ; mọi nút ghi đổi nhãn "Chờ mạng" và khóa (D21.36). Đồng hồ đếm ngược vẫn chạy theo giờ client.
- Kết nối lại: đồng bộ `revision`; nếu dữ liệu đổi khác nhiều (ví dụ việc đã xong ở server), cập nhật lặng lẽ, không popup.
- `VERSION_MISMATCH`: tải cấu hình mới trong nền (thanh nhỏ trên banner), rồi tự thử lại thao tác một lần.
- Cập nhật app bắt buộc chỉ khi giao thức không còn hỗ trợ; bản khuyến nghị thì hiện chấm trên Cài đặt, không chặn.

---

## 4. Phản hồi khi thành công

| Sự kiện | Phản hồi | Thời lượng |
|---|---|---|
| Thu hoạch | Biểu tượng bay từ công trình về HUD, số chạy, âm "leng keng" | ≤ 600 ms |
| Cho ăn | Rồng ăn (animation ngắn), thanh no tăng | ≤ 800 ms |
| Bắt đầu xây/nâng | Giàn giáo xuất hiện, thợ chạy tới, ô thợ bắt đầu đếm | ≤ 500 ms |
| Xong việc (khi đang ở đảo) | Biểu tượng trên đầu đối tượng + chấm "Việc cần làm" | — |
| Nhận thưởng nhiều mục | `reward_popup` một lần | Người chơi đóng |
| Rồng nở / tiến hóa xong | `hatch_reveal` | ≤ 3 giây, Bỏ qua được |
| Lên cấp thủ lĩnh | Toast lớn + vòng XP đầy, mở khóa mới liệt kê | 2,5 giây |

Không phát hiệu ứng "chúc mừng" cho thao tác thường ngày quá 1 giây; người chơi làm lại nhiều lần mỗi ngày.

---

## 5. Thông báo

### 5.1 Trong game
- Chấm đỏ có số: chỉ trên nút dẫn tới việc làm được ngay. Mở màn thì chấm mất.
- Chấm "Mới" (không số): tính năng/vật phẩm mới, mất khi đã xem.
- Không chấm cho quảng cáo, sự kiện chưa tham gia được, hoặc thứ chỉ để mua.

### 5.2 Thông báo đẩy

| Nhóm | Ví dụ | Mặc định | Giới hạn |
|---|---|---|---|
| Kinh tế: đệm sản xuất đầy, bị cướp (P3) | "Nông trại và mỏ vàng đã đầy" | Bật, tắt riêng từng loại | Gộp **tối đa 1 / ngày** khi offline (D11.49) |
| Ấp / tiến hóa xong | "Trứng Thủy đã nở!" | Bật | Gom nếu nhiều việc xong trong 10 phút |
| Nhiệm vụ ngày làm mới | "Nhiệm vụ mới đã có." | Tắt | 1 / ngày |
| Nghiên cứu xong | "Nghiên cứu Canh tác cấp 2 đã xong." | **Tắt** (D21.34) | Gom |
| Sự kiện | "Sự kiện Mùa nở hoa bắt đầu." | Bật | ≤ 2 / tuần |

- Tổng tối đa 3 thông báo/ngày; không gửi 22:00–08:00 giờ địa phương.
- Không có câu đe dọa mất tài sản ("Đảo của bạn sắp bị…") (D20.45).
- Xin quyền thông báo (Android 13+) **sau** khi người chơi bắt đầu ấp trứng thứ hai, kèm câu giải thích trước hộp hệ thống; không xin ở lần mở đầu.
- Mỗi thông báo mở đúng màn bằng điểm vào sâu (UX01 §3.2).

---

## 6. Câu chữ

### 6.1 Giọng
Thân thiện, ngắn, trực tiếp; nói "bạn"; rồng có tính cách nhưng hệ thống thì trung tính. Không chữ in hoa toàn bộ trừ nhãn 1–2 từ. Không dùng dấu chấm than cho lỗi.

### 6.2 Mẫu câu

| Tình huống | Mẫu | Ví dụ |
|---|---|---|
| Nút | Động từ + đối tượng ngắn | "Nâng cấp", "Cho ăn tất cả", "Nhận rồng" |
| Nút khóa | Lý do ngắn | "Thiếu tài nguyên", "Đàn đã đầy" |
| Lỗi | Chuyện gì xảy ra. Làm gì tiếp. | "Không có thợ rảnh. Việc sớm nhất xong sau 3 phút." |
| Xác nhận | Câu hỏi = hành động + đối tượng? | "Tiến hóa Rồng Lửa lên E2?" |
| Trống | Tình trạng. Cách có. | "Túi trống. Vật phẩm kiếm từ PvE và nhiệm vụ." |
| Xác suất | Số % + "không đảm bảo" | "40% thành công. Bảo hộ sau 6 lần chưa thành." |

### 6.3 Số, giờ, đơn vị
- Số nhóm hàng nghìn theo locale (vi: 12.450; en: 12,450). HUD rút gọn theo C-03.
- Giờ hiển thị theo giờ máy người chơi, 24 giờ ở vi.
- Đếm ngược theo C-13.
- Mọi chuỗi đi qua khóa bản địa hóa (D21.41); quy ước khóa trong [LOCALIZATION](../04-Business-LiveOps/LOCALIZATION.md).

### 6.4 Từ cấm
"Mua ngay", "Ưu đãi có hạn", "Sắp hết", "Bạn sẽ mất…", "Đừng bỏ lỡ" và mọi câu tạo áp lực giờ hoặc sợ mất (N6, D21.32).


ROSTER_V1: `ACTIVE_ROSTER_FULL` → chọn swap rồng idle; `DRAGON_PRESERVED` → đưa ra đảo trước thao tác; `ROSTER_MOVE_BLOCKED` → giải thích đại diện/active cuối/job; `ROSTER_MOVE_COOLDOWN` → thời gian còn lại. Không đổi số dư/scene trước receipt.
