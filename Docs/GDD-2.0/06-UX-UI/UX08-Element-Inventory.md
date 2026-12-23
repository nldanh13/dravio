# UX08 — Bảng phần tử từng màn và từng tab

**Thuộc [khung UX/UI](README.md).** Liệt kê **mọi phần tử nhìn thấy** của từng màn và từng tab: nút, tab, ô, danh sách, nhãn, thanh. Dùng bảng này để dựng màn, viết khóa bản địa hóa và kiểm thử: mỗi dòng là một thứ phải có.

**Cột:**
- **Mã:** `màn.vùng.tên`. Mã này cũng là gốc của khóa bản địa hóa (`ui.<mã>`) và tên sự kiện chạm trong analytics.
- **Loại:** mã thành phần trong [UX05](UX05-Design-System.md#2-thư-viện-thành-phần).
- **Cỡ:** dp. `64` là nút chính, `48` là nút thường/biểu tượng, `56` là tab, `72` là dòng danh sách.
- **Vị trí:** TT trên trái · TG trên giữa · TP trên phải · GT giữa trái · G giữa · GP giữa phải · DT dưới trái · DG dưới giữa · DP dưới phải; "thanh trên" là thanh 72 dp của màn toàn phần (C-06).
- **Trạng thái:** ngoài *mặc định* và *nhấn* mà mọi nút đều có. *khóa* luôn đi với câu lý do.
- **Khi chạm:** thao tác (`UI_*` trong `screen_actions.json`, **[Mới]** nếu chưa có), màn đích hoặc điểm vào sâu.

Phần chung của mọi màn toàn phần (không nhắc lại ở từng màn):

| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `*.top.back` | C-02 | ← | 48 | thanh trên, trái | — | Đóng màn (= Back Android) |
| `*.top.title` | chữ | Tiêu đề màn | 26 sp | thanh trên | — | — |
| `*.top.balance` | C-03 nhỏ | Số dư tài nguyên **màn này dùng** (tối đa 2) | 24 biểu tượng | thanh trên, phải | — | `resource_ledger` |
| `*.top.close` | C-02 | × | 48 | thanh trên, phải cùng | — | Về đảo (đóng cả ngăn xếp) |

---

## A. Hệ thống và tài khoản

### A1. `boot` — W52
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `boot.logo` | ảnh | Logo Wings to Light | 160 cao | G | — | — |
| `boot.progress` | C-10 | Thanh tải theo bước thật | 12 cao, 50% rộng | DG | chạy · dừng | — |
| `boot.tip` | chữ | Mẹo ngắn ≤ 80 ký tự | 16 sp | DG | — | — |
| `boot.retry` | C-01b | "Thử lại" | 48 | DG | ẩn · hiện khi lỗi mạng | Chạy lại bước lỗi |
| `boot.version` | chữ | Số phiên bản + mã người chơi rút gọn | 12 sp | DP | — | Giữ 2 giây: sao chép mã |

### A2. Màn hệ thống `force_update`, `maintenance`, `session_replaced`, `playtime_limit`, `offline_full` — W53–W57
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `sys.icon` | ảnh | Minh họa theo loại (hộp quà mới, búa, hai điện thoại, mặt trăng, mây đứt) | 120 | G trên | — | — |
| `sys.title` | chữ | Tiêu đề (UX03 §2) | 26 sp | G | — | — |
| `sys.body` | chữ | Giải thích + giờ địa phương nếu có | 16 sp | G | — | — |
| `sys.jobs` | C-09 ×3 | Chỉ `playtime_limit`: 3 việc đang chạy và giờ xong | 72 | G | — | — |
| `sys.primary` | C-01 | Cập nhật · Thử lại · Vào lại trên máy này · Đóng game · Thử lại | 64 | DG | chờ (khi thử lại) | Theo màn |
| `sys.link` | C-01b | "Trang cộng đồng" (chỉ `maintenance`) | 48 | DG | — | Mở trình duyệt |

### A3. `region_gate` — W58
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `region.title` | chữ | "Chào mừng tới Wings to Light" | 26 sp | TG | — | — |
| `region.region_label` | chữ | "Khu vực: Việt Nam" (từ cửa hàng) | 12 sp | TG | — | — |
| `region.birth_year` | bánh xe chọn | Năm sinh, mặc định trống | 56 | G | trống · đã chọn · lỗi | Mở bánh xe |
| `region.tos_check` | ô tích | "Tôi đồng ý Điều khoản dịch vụ" | 48 | G | chưa tích · tích | Đổi |
| `region.tos_link` | link | "(đọc)" | 48 vùng chạm | G | — | Trang điều khoản trong app |
| `region.privacy_check` | ô tích | "Tôi đã đọc Chính sách riêng tư" | 48 | G | chưa tích · tích | Đổi |
| `region.privacy_link` | link | "(đọc)" | 48 | G | — | Trang chính sách |
| `region.start` | C-01 | "Bắt đầu" | 64 | DP | khóa tới khi đủ 3 mục | `vn_phone_verify` hoặc `tutorial` |

### A4. `vn_phone_verify` và `guardian_consent` — W59, W60
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `vnv.explain` | chữ | Vì sao cần số điện thoại (1–2 câu, link Chính sách) | 16 sp | TG | — | — |
| `vnv.phone` | ô nhập | Số điện thoại, bàn phím số, tiền tố +84 | 56 | G | trống · hợp lệ · lỗi | — |
| `vnv.send` | C-01b | "Gửi mã" | 48 | G phải | khóa · chờ · đếm 60 giây | Gửi OTP |
| `vnv.otp` | 6 ô số | Mã OTP, tự nhảy ô, dán được | 56 mỗi ô | G | trống · đủ · sai | — |
| `vnv.confirm` | C-01 | "Xác nhận" | 64 | DP | khóa · chờ | Bước kế |
| `gdn.explain` | chữ | "Bạn dưới 16 tuổi nên cần phụ huynh xác nhận" | 16 sp | TG | — | — |
| `gdn.phone`, `gdn.otp`, `gdn.confirm` | như trên | Số và mã của phụ huynh | — | — | như trên | `tutorial` |

### A5. `leader_create` — W61
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `leader.model_a` / `leader.model_b` | C-08 | Hai mẫu thủ lĩnh (nam, nữ) | 240 × 320 | G trái / G phải | chọn · không | Chọn |
| `leader.name` | ô nhập | Tên 3–16 ký tự có dấu | 56 | DG | trống · hợp lệ · lỗi (đỏ + "!") | Bàn phím |
| `leader.random` | C-02 | 🎲 "Tên ngẫu nhiên" | 48 | cạnh ô tên | — | Điền tên |
| `leader.confirm` | C-01 | "Xác nhận" | 64 | DP | khóa · chờ | Tạo thủ lĩnh |

### A6. `tutorial` (lớp phủ) — W62
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `tut.scrim` | C-24 | Nền mờ 60% có lỗ sáng | toàn màn | — | — | Ngoài lỗ: bàn tay rung |
| `tut.hand` | C-24 | Bàn tay chỉ | 96 | cạnh đích | động · tĩnh (giảm chuyển động) | — |
| `tut.bubble` | C-24 | Câu ≤ 60 ký tự (không có ở bước tìm trứng) | 16 sp | gần đích | — | — |
| `tut.skip_intro` | C-01b | "Bỏ qua" (chỉ cảnh cập đảo, sau 3 giây) | 48 | TP | ẩn · hiện | Bỏ cảnh |
| `journey.card` | C-08 | "Hành trình đầu tiên": bước hiện tại, thưởng | 272 × 96 | DT trên thẻ mục tiêu | mặc định chỉ là chữ "Hành trình n/10" (`journey.chip`) cuối thẻ mục tiêu; chạm mở thẻ | — |
| `journey.go` | C-01b | "Đi tới" | 48 | trên thẻ | — | Điểm vào sâu của bước |
| `journey.collapse` | C-02 (chữ, không nền) | Chữ "Ẩn" (không dùng ký hiệu ˅: font vẽ thành chữ "V") | 48 | góc thẻ | — | Thu gọn/mở |

### A7. Hộp thoại dùng chung — W17, W66–W69
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `dlg.title` | chữ | Câu hỏi = hành động + đối tượng | 26 sp | trên | — | — |
| `dlg.cost` | C-14 khối giá | Từng tài nguyên/vật phẩm, số dư sau khi trừ | 16 sp | giữa | đủ · thiếu (đỏ + ✕) | — |
| `dlg.meta` | chữ | Thời gian, xác suất, lượt còn | 16 sp | giữa | — | — |
| `dlg.keep` | chữ | "Giữ nguyên: …" / "Mất đi: …" | 16 sp | giữa | — | — |
| `dlg.warn` | biểu tượng + chữ | "Không thể hoàn tác" (chỉ C-15) | 16 sp | giữa | — | — |
| `dlg.type_word` | ô nhập | Gõ "XÓA" / "GIỮ" (xóa tài khoản, chọn bản giữ) | 56 | giữa | trống · đúng | — |
| `dlg.cancel` | C-01b | "Hủy" | 48 | dưới trái | — | Đóng |
| `dlg.confirm` | C-01 / nguy hiểm | Tên hành động | 64 | dưới phải | khóa (thiếu, chưa gõ đúng, chờ mạng) · chờ | Gửi kèm `preview_id` |
| `reward.grid` | C-18 | Biểu tượng + số, nhãn "Mới" | 96 mỗi ô | giữa | — | Giữ: tên vật phẩm |
| `reward.claim` | C-01 | "Nhận" | 64 | DG | chờ | Đóng, số bay về |
| `exit.stay` / `exit.quit` | C-01 / C-01b | "Ở lại" / "Thoát" | 64 / 48 | dưới | — | Đóng / thoát app |

---

## B. Đảo

### B1. `island` (HUD) — W01, W19
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `island.hud.avatar` | C-04 | Ảnh thủ lĩnh, vòng XP, chip cấp | 64 | TT | có chấm khi có danh hiệu mới | `leader_profile` |
| `island.hud.res.gold` … `.diamond` | C-03 ×6 | Vàng, Thức ăn, Gỗ, Đá, Tinh thể, Kim cương | 32 biểu tượng | TG–TP | Tinh thể ẩn tới nhà chính 10 | `UI_island_hud_resources` → `resource_ledger` |
| `island.side.quest` | C-02 (không hộp) | 📜 Nhiệm vụ, đầu thẻ mục tiêu (nhãn chữ hiện bên phải khi chạm giữ/rê chuột) | art 30 · chạm 48 | DT, thẻ mục tiêu | ẩn tới xong tân thủ · huy hiệu số = nhiệm vụ nhận được + dòng việc cần làm; không có nhiệm vụ nhận được mà còn việc thì mở `quest?tab=todo` | `UI_island_quest` |
| `island.side.more` | C-02 (không hộp) | Ba vạch kem có bóng (≡) mở/đóng ngăn kéo Hộp thư · Codex; huy hiệu = tổng huy hiệu hai nút | chạm 48 | TP dưới Túi | ẩn khi cả hai chưa mở | Mở/đóng ngăn kéo |
| `island.side.mail` | C-02 (không hộp) | ✉ Hộp thư, trong ngăn kéo ≡ (nhãn chữ hiện bên trái khi chạm giữ/rê chuột) | art 32 · chạm 48 | TP dưới ≡ khi mở | ẩn tới nhà chính 2 · huy hiệu | `mail` |
| `island.side.bag` | C-02 (không hộp) | 🎒 Túi (nhãn chữ hiện bên trái khi chạm giữ/rê chuột) | art 32 · chạm 48 | TP dưới bánh răng | ẩn tới nhà chính 2 · chấm "Mới" | `bag` [Mới] |
| `island.side.codex` | C-02 (không hộp) | 📖 Codex, trong ngăn kéo ≡ (nhãn chữ hiện bên trái khi chạm giữ/rê chuột) | art 32 · chạm 48 | TP dưới ≡ khi mở | ẩn tới nhà chính 3 · huy hiệu mốc | `codex` [Mới] |
| `island.side.settings` | C-02 (không hộp) | ⚙ Cài đặt, bánh răng nhỏ (nhãn chữ hiện bên trái khi chạm giữ/rê chuột) | art 24 · chạm 48 | TP sát góc | chấm khi có bản cập nhật khuyến nghị | `settings` [Mới] |
| `island.builder.slot[1..3]` | C-12 | Việc + đếm ngược; ô rảnh/khóa là chấm trong viên trạng thái `island.hud.builders` (rảnh: chấm xanh, khóa: chấm mờ; chạm ô khóa hiện điều kiện mở) | thẻ chạy ≥ 64 cao · chấm 12 | Thẻ chạy: DT · chấm: TG sau tài nguyên | chạy · rảnh · bị chặn · xong · khóa (thợ chưa có) | Chạy: `island?focus=building`; Rảnh: `build_catalog` |
| `island.hud.builders` | C-03 (dải mảnh) | Viên "Thợ ●●○": chữ "Thợ" + một chấm cho mỗi ô rảnh/khóa. Là chỉ báo trạng thái, không dùng khung nút vuông hay biểu tượng búa | 30 cao | TG ngay sau dải tài nguyên | ẩn khi không có ô rảnh/khóa hoặc khi thẻ chi tiết mở | Có thợ rảnh: `build_catalog`; chỉ còn ô khóa: toast điều kiện |
| `island.main.todo` | — | Đảo cục bộ: gộp vào `island.side.quest` (tab đầu "Việc cần làm" của màn Nhiệm vụ, Duy Anh chốt 22/12/2026); đảo máy chủ vẫn giữ nút Jobs riêng | — | — | ẩn | `quest?tab=todo` |
| `island.main.dragons` | C-01c | 🐉 Rồng | 48 | DP | — | `dragon_list` |
| `island.main.pve` | C-01c | ⚔ PvE | 48 | DP | ẩn tới nhà chính 3 | `UI_island_pve` |
| `island.main.build` | C-01c | 🏗 Xây | 48 | DP sát góc (cuối hàng PvE · Rồng · Xây) | chấm khi có công trình mới mở | `build_catalog` |
| `island.scene.bubble` | C-20 | Biểu tượng tài nguyên | 40 (vùng ≥ 48) | trên công trình | hiện khi đệm ≥ 50% | `UI_building_collect` |
| `island.scene.dragon_icon` | C-21 | Đói / kiệt sức / sức khỏe thấp / xong việc | 32 | trên đầu rồng | 1 biểu tượng ưu tiên | `dragon_panel` |
| `island.scene.building` | vùng chạm | Công trình; nhãn: vạch màu loại · tên chữ trắng viền nâu, không hộp nền; "Cấp n" chữ nhạt chỉ thêm khi phóng gần (không dùng số trong vòng màu, dễ nhầm huy hiệu). Hết chỗ thì thử lệch phải/trái/dưới, cuối cùng chỉ giữ tên | ≥ 48 ở zoom xa | cảnh | chọn (viền vàng) | `UI_island_building` → `building` |
| `island.scene.dragon` | vùng chạm | Rồng | ≥ 48 | cảnh | chọn | `UI_island_dragon` → `dragon_panel` |
| `island.banner` | C-19 | Mất mạng / bảo trì sắp tới / đã kết nối | 40 cao | dưới thanh tài nguyên | ẩn · hiện | — |
| `island.net_cue` | C-19 | Mất mạng dưới 3 giây hoặc đang đồng bộ sau chập chờn: chấm nhấp nháy, không chặn chạm; từ 3 giây chuyển sang `island.banner` | 44 × 24 | góc phải dưới thanh trên | ẩn · hiện | — |
| `island.link_reminder` | C-08 | Thẻ nhắc liên kết | 320 × 120 | GT | ẩn · hiện (D01-Detail §2.2) | `account_link` |

### B2. `welcome_back` — W63
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `wb.title` | chữ | "Khi bạn vắng mặt" | 26 sp | trên | — | — |
| `wb.line[1..3]` | C-09 | Công trình đầy, việc đã xong, rồng đói | 72 | giữa | — | — |
| `wb.harvest_all` | C-01 | "Thu hoạch tất cả" | 64 | dưới | chờ | `UI_island_harvest_all` |
| `wb.close` | C-02 | × | 48 | TP | — | Đóng |

### B3. `todo` — W02
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `todo.title`, `todo.close` | chữ, C-02 | "Việc cần làm", × | 26 sp, 48 | trên panel | — | Đóng |
| `todo.row.harvest` | C-09 + C-01 | "{n} công trình đầy hàng" · **Thu hoạch tất cả** | 72 dòng, nút 64 | danh sách | chờ · biến mất khi xong | `UI_island_harvest_all` |
| `todo.row.feed` | C-09 + C-01 | "{n} rồng đói" · **Cho ăn tất cả** | 72, 64 | danh sách | chờ · thiếu thức ăn (khóa + lý do) | `UI_island_feed_all` |
| `todo.row.claim` | C-09 + C-01b | "Trứng … đã nở" / "Tiến hóa xong" / "Nhiệm vụ nhận được" · **Nhận** | 72, 48 | danh sách | — | Màn tương ứng |
| `todo.row.builder` | C-09 + C-01b | "Thợ rảnh · đủ tài nguyên nâng {công trình}" · **Xem** | 72, 48 | danh sách | — | `island?focus=building` |
| `todo.row.hatch` | C-09 + C-01b | "Ô ấp trống · {n} trứng chờ" · **Ấp** | 72, 48 | danh sách | — | `hatch` |
| `todo.row.pve` | C-09 + C-01b | "PvE còn {n} lượt thưởng" · **Đánh** | 72, 48 | danh sách | — | `pve` |
| `todo.row.mail` | C-09 + C-01b | "{n} thư chưa nhận" · **Mở** | 72, 48 | danh sách | — | `mail` |
| `todo.empty` | C-25 | "Đảo đang ổn. Việc tiếp theo lúc {giờ}." | — | giữa | — | — |

### B4. `resource_ledger` — W64
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `ledger.row[6]` | C-09 | Biểu tượng + tên + số chính xác | 56 | hộp dưới thanh tài nguyên | — | — |
| `ledger.to_storage` | C-01b | "Ngưỡng bảo vệ xem ở Kho" · **Tới Kho** | 48 | dưới hộp | ẩn nếu chưa xây Kho | `island?focus=building:BLD_008` |

### B5. `building` (panel) — W03, W20, W21
Thanh đầu panel: `bld.title` (tên + cấp, 26 sp), `bld.tabs` (Thông tin · Nâng cấp · Chuyên môn, 56), `bld.close` (×, 48).

**Tab Thông tin**
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `bld.info.image` | ảnh | Hình công trình | 104 | trái | — | — |
| `bld.info.effect` | chữ | Hiệu ứng hiện tại → cấp kế (D21.11) | 16 sp | giữa | — | — |
| `bld.info.buffer` | C-10 | Đệm "180 / 240" + "Đầy lúc 14:20" (chỉ công trình sản xuất) | 12 cao | giữa | — | — |
| `bld.info.job` | C-12 | Việc đang chạy, thợ, rồng hỗ trợ | 72 | giữa | chạy · xong | — |
| `bld.info.move` | C-01b | "Di chuyển" | 48 | dưới trái | khóa khi đang nâng | `placement` (chế độ di chuyển) |
| `bld.info.more` | C-02 | ⋯ (Hủy việc, Thông tin chi tiết) | 48 | dưới trái | — | Menu |
| `bld.info.collect` | C-01b | "Thu hoạch {n}" | 48 | dưới phải | ẩn khi đệm rỗng · chờ | `UI_building_collect` |
| `bld.info.primary` | C-01 | Nâng cấp / Xem tiến độ / Thiếu tài nguyên / Đi tới màn riêng | 64 | DP | khóa (thiếu → C-16; nhà chính thấp; không thợ) · chờ | `UI_building_upgrade` hoặc màn riêng |
| `bld.info.cancel` | menu | "Hủy việc" | 48 | trong ⋯ | ẩn khi không có việc | `UI_building_cancel` (C-15) |

**Tab Nâng cấp**
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `bld.up.compare` | bảng 2 cột | Chỉ số cấp hiện tại và cấp kế | 16 sp | giữa | tăng ▲ màu lục + mũi tên | — |
| `bld.up.steps` | C-10 bậc | 2 bậc mỗi cấp (DIR.09): bậc 1, bậc 2 | 12 cao | giữa | xong · đang · chưa | — |
| `bld.up.cost` | khối giá | Giá bậc kế, thời gian, thợ | 16 sp | giữa | đủ · thiếu | Chạm số thiếu → C-16 |
| `bld.up.req` | chữ | Yêu cầu nhà chính | 16 sp | giữa | ✓ / ✕ | ✕ → `island?focus=building:BLD_001` |
| `bld.up.primary` | C-01 | "Nâng bậc {k}" | 64 | DP | như trên | `UI_building_upgrade` |

**Tab Chuyên môn** (ẩn tới khi mở nghiên cứu)
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `bld.spec.a` / `bld.spec.b` | C-08 | Tên, hiệu ứng cấp 1/cấp 2 | 360 × 200 | giữa | đang chọn (viền + ✓) · không | Chọn |
| `bld.spec.apply` | C-01 | "Áp dụng" | 64 | DP | ẩn khi không đổi · chờ | [Mới] `UI_building_specialize` |

**Kho (BLD_008, BLD_011)** — W65 — thay tab Thông tin bằng bảng ngưỡng bảo vệ: xem [UX09 §1.2](UX09-Storage-Inventory.md#12-panel-kho-cơ-bản-bld_008-và-kho-tinh-thể-bld_011).

### B6. `build_catalog` — W22
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `catalog.tabs` | C-07 ×5 | Sản xuất · Rồng · Kho · Trang trí · Đường | 56 | dưới thanh trên | chấm "Mới" | Đổi tab |
| `catalog.card` | C-08 | Ảnh, tên, giá, thời gian, "đã xây/tối đa" | 240 × 300 | lưới cuộn ngang | mở · khóa ("Nhà chính {n}") · đã đủ số lượng | `placement` |
| `catalog.builders` | chữ | "Thợ rảnh 1/2" | 16 sp | thanh trên | — | — |

### B7. `placement` — W04
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `place.info` | thẻ | Tên, giá, thời gian, "Kéo để di chuyển" | 360 × 96 | TT | — | — |
| `place.ghost` | vật thể | Công trình bán trong suốt theo ngón tay | theo ô | cảnh | hợp lệ (viền lục + ✓) · không (viền đỏ + ✕ + lý do) · chờ | Kéo |
| `place.reason` | chip | "✕ Chồng lên đường" / "✕ Ngoài đảo" | 40 | trên vật thể | chỉ khi không hợp lệ | — |
| `place.rotate` | C-01b | "⟳ Xoay" | 48 | DP | — | Xoay 90° |
| `place.cancel` | C-01b | "Hủy" | 48 | DP | — | Thoát chế độ |
| `place.confirm` | C-01 | "Đặt" | 64 | DP sát góc | khóa khi không hợp lệ · chờ | `UI_building_build` |

### B8. `leader_profile` — W23
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `leader.tabs` | C-07 ×3 | Hồ sơ · Danh hiệu · Lịch sử | 56 | dưới thanh trên | — | Đổi tab |
| `leader.portrait` | ảnh | Hình thủ lĩnh | 320 cao | GT | — | — |
| `leader.name`, `leader.rename` | chữ, C-02 | Tên, ✎ | 26 sp, 48 | G | — | Hộp đổi tên |
| `leader.xp` | C-10 | Cấp + XP | 12 cao | G | — | — |
| `leader.stats` | lưới 2 × 2 | Số rồng · Nhà chính · Codex % · Ngày chơi | 16 sp | G | — | — |
| `leader.progress` | C-01b | "Tiến trình" | 48 | DP | — | `progress` |
| `leader.titles.grid` | C-08 | Danh hiệu đã mở / chưa (bóng) | 160 | tab Danh hiệu | đeo · chưa · khóa (điều kiện) | Đeo |
| `leader.history.row` | C-09 | Sự kiện kinh tế lớn: bị cướp, hoàn trả, biên nhận (30 ngày) | 72 | tab Lịch sử | — | Mở chi tiết |

---

## C. Rồng

### C1. `dragon_list` — W05, W24
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `dlist.count` | chữ | "Đàn rồng · 12/20" | 26 sp | thanh trên | đầy: thêm "· Đầy" | — |
| `dlist.sort` | C-01b | "Sắp xếp: Cấp ▾" (Cấp, Độ hiếm, Mới nhất, Đói trước) | 48 | thanh trên | — | Menu |
| `dlist.filter` | C-01b | "Lọc" (nguyên tố, giai đoạn tuổi, trạng thái) | 48 | thanh trên | huy hiệu số bộ lọc | Tấm lọc (W24) |
| `dlist.search` | C-02 | 🔍 | 48 | thanh trên | — | Ô tìm tên |
| `dlist.card` | C-08 | Chân dung, tên, cấp, chip nguyên tố, viền độ hiếm, huy hiệu (Đói/Bận/Tiến hóa) | 160 × 200 | lưới | — | `dragon_profile` |
| `dlist.feed_all` | C-01 | "Cho ăn tất cả" + 🍖 tổng | 64 | DP | ẩn khi không rồng nào cần · chờ | `UI_island_feed_all` |
| `dlist.filter_sheet` | tấm dưới | Chip lọc nhiều chọn + "Xóa lọc" + "Áp dụng" | 48 mỗi chip | dưới | — | — |

### C2. `dragon_panel` — W25
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `dpanel.name` | chữ | Tên, cấp, chip nguyên tố | 26 sp | trên | — | — |
| `dpanel.bio` | C-11 | No · Năng lượng · Sức khỏe | 3 × 40 | giữa | bình thường · đói · bảo tồn | — |
| `dpanel.task` | chữ | Việc đang làm + đếm ngược | 16 sp | giữa | — | — |
| `dpanel.assign` | C-01b | "Giao việc" | 48 | dưới | khóa khi đói/bận | Chọn công trình trên đảo |
| `dpanel.profile` | C-01b | "Hồ sơ" | 48 | dưới | — | `dragon_profile` |
| `dpanel.feed` | C-01 | "Cho ăn" + 🍖 số | 64 | DP | khóa (no 100, thiếu thức ăn) · chờ | `UI_dragon_profile_feed` |

### C3. `dragon_profile` — W06, W26–W29
Chung: `dprof.model` (chân dung 152 × 152 trong thẻ rồng cột trái 248 dp; danh tính và cấp ngay dưới, luôn thấy ở mọi tab), `dprof.prev` / `dprof.next` (‹ › hai bên chân dung, 48), `dprof.tabs` (5 tab dọc, 56 mỗi tab, chấm khi có việc), `dprof.more` (⋯: Đổi tên, Thả rồng nếu có).

**Tab Tổng quan** (W06)
| Mã | Loại | Nội dung | Cỡ | Trạng thái | Khi chạm |
|---|---|---|---|---|---|
| `dprof.ov.identity` | chip + chữ | Nguyên tố · loài · độ hiếm · giai đoạn tuổi (cột trái, dưới chân dung) | 12 sp | — | Chip: chú giải |
| `dprof.ov.level` | C-10 | Cấp + XP | 12 cao | — | — |
| `dprof.ov.bio` | C-11 | Ba chỉ số + chữ trạng thái và lý do | 3 × 48 | bình thường · đói · bảo tồn | Chạm "?" : giải thích ngưỡng |
| `dprof.ov.combat` | lưới 2 × 3 | HP, Tấn công, Phòng thủ, Tốc độ, Chí mạng, Kháng | 16 sp | — | Giữ: giải thích |
| `dprof.ov.task` | chữ | Việc đang làm | 16 sp | — | — |
| `dprof.ov.feed` | C-01 | "Cho ăn" | 64 | khóa · chờ | `UI_dragon_profile_feed` |

**Tab Di truyền** (W26)
| Mã | Loại | Nội dung | Cỡ | Trạng thái | Khi chạm |
|---|---|---|---|---|---|
| `dprof.gen.known` | lưới chip | Gen đã biết (gen chưa biết hiện "?") | 48 | — | Giữ: mô tả gen |
| `dprof.gen.parents` | 2 thẻ nhỏ | Bố, mẹ (hoặc "Hoang dã") | 120 | đã thả: nhãn "Đã thả" | Mở hồ sơ bố/mẹ nếu còn |
| `dprof.gen.tree` | C-01b | "Xem phả hệ" | 48 | — | `UI_dragon_profile_genetics` → `genetics_view` |
| `dprof.el.main` / `dprof.el.sub` | C-22 lớn | Nguyên tố chủ, phụ (≤ 3 tổng, DIR) | 72 | — | Chú giải |
| `dprof.el.stats` | bảng | Affinity, thành thạo, kháng từng nguyên tố | 16 sp | — | — |
| `dprof.gen.breed` | C-01 | "Lai tạo" | 64 | khóa (chưa trưởng thành, bận) | `breed` với rồng này là bố/mẹ |

**Tab Kỹ năng** (W27)
| Mã | Loại | Nội dung | Cỡ | Trạng thái | Khi chạm |
|---|---|---|---|---|---|
| `dprof.sk.slots` | 5 ô | Kỹ năng đang trang bị (biểu tượng, cấp) | 96 | trống · có | Chi tiết kỹ năng |
| `dprof.sk.known` | chữ | "Đã học 6/8" | 16 sp | — | — |
| `dprof.sk.manage` | C-01 | "Quản lý kỹ năng" | 64 | — | `UI_dragon_profile_skills` |

**Tab Trang bị** (W28)
| Mã | Loại | Nội dung | Cỡ | Trạng thái | Khi chạm |
|---|---|---|---|---|---|
| `dprof.gear.slots` | 3 thẻ | Tấn công · Phòng thủ · Hỗ trợ | 120 cao | trống · có · khóa ("Cấp 15") | Chi tiết |
| `dprof.gear.preset` | C-07 ×3 | Bộ 1 · 2 · 3 | 56 | đang dùng | `UI_gear_view_preset_apply` |
| `dprof.gear.manage` | C-01 | "Quản lý trang bị" | 64 | — | `UI_dragon_profile_gear` |

**Tab Tiến hóa** (W29)
| Mã | Loại | Nội dung | Cỡ | Trạng thái | Khi chạm |
|---|---|---|---|---|---|
| `dprof.evo.current` | chữ | Bậc hiện tại (E1…EX) + hình nhỏ | 16 sp | — | — |
| `dprof.evo.branches` | C-08 nhỏ | Nhánh kế tiếp | 160 × 120 | mở · khóa (điều kiện) | `evolve` chọn sẵn nhánh |
| `dprof.evo.attempts` | chữ | "Lượt tiến hóa còn 4/6" | 16 sp | — | — |
| `dprof.evo.go` | C-01 | "Tiến hóa" | 64 | khóa · đang tiến hóa (thanh) · xong (Nhận) | `UI_dragon_profile_evolution` |

### C4. `genetics_view` (phả hệ) — W30
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `gtree.node` | thẻ nhỏ | Rồng trong phả hệ (tên, loài, nguyên tố) | 160 × 96 | cây ngang | còn · đã thả (mờ + nhãn) | Mở hồ sơ nếu còn |
| `gtree.expand` | C-02 | + (tải thêm một đời, D21.18) | 48 | cạnh nút | chờ | Tải nhánh |
| `gtree.legend` | chữ | Chú giải màu nguyên tố, ký hiệu đã thả | 12 sp | DT | — | — |

### C5. `skills` — W07, W31
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `skills.books` | chữ | "📕 {n} sách" | 16 sp | thanh trên | — | — |
| `skills.slot[1..5]` | ô | Kỹ năng đang trang bị | 96 | trái trên | trống · có · chọn | Chọn ô |
| `skills.known[1..8]` | ô | Kỹ năng đã học | 80 | trái dưới | đang trang bị (dấu ✓) · chưa | Chọn → chi tiết |
| `skills.learn_slot` | ô viền đứt | "📕 Học" | 80 | sau danh sách | khóa khi đủ 8 | Hộp chọn cuộn (W31) |
| `skills.detail` | thẻ | Tên, cấp, loại, hồi chiêu, hệ số hiện tại → cấp kế | 560 rộng | phải | — | — |
| `skills.compare` | thẻ 2 cột | So với kỹ năng ở ô đang chọn (giữ lâu) | — | phải | — | — |
| `skills.upgrade_info` | chữ | Giá sách, tỷ lệ, bảo hộ (từ `skill.upgrade_preview`) | 16 sp | phải | đang tải (C-26) | `UI_skills_preview` |
| `skills.unequip` | C-01b | "Tháo" | 48 | DP | ẩn khi kỹ năng không ở ô | `UI_skills_equip` (danh sách mới) |
| `skills.equip` | C-01b | "Trang bị" | 48 | DP | ẩn khi đã ở ô · khóa khi đủ 5 | `UI_skills_equip` |
| `skills.upgrade` | C-01 | "Nâng cấp" + 📕 · % | 64 | DP | khóa (cấp 5, thiếu sách) · chờ | `UI_skills_upgrade` |
| `skills.learn.dialog` | hộp | Danh sách cuộn trong túi, mô tả kỹ năng, **Học** | 64 | giữa | — | `UI_skills_learn` |

### C6. `gear_view` — W08, W32
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `gear.presets` | C-07 ×3 | Bộ 1 · 2 · 3 | 56 | thanh trên | đang dùng | `UI_gear_view_preset_apply` |
| `gear.slot.atk/def/sup` | C-08 | Ô tấn công, phòng thủ, hỗ trợ | 200 cao | trái | trống · có · khóa (cấp 5/15/25) · chọn | Lọc túi theo ô |
| `gear.list` | lưới C-08 | Trang bị cùng ô trong túi | 120 | giữa | đang mặc ở rồng khác (nhãn) | `UI_gear_view_inspect` |
| `gear.list.filter` | C-01b | Lọc độ hiếm / sắp xếp | 48 | trên lưới | — | Menu |
| `gear.compare` | thẻ 2 cột | Đang mặc ↔ món chọn, chỉ số khác tô đậm | 560 rộng | phải | — | — |
| `gear.sockets` | ●○ | Ô khảm của món chọn | 48 mỗi ô | trên thẻ | trống · có ngọc · khóa (độ hiếm) | Khảm/tháo ngọc |
| `gear.enhance` | C-01b | "Cường hóa" | 48 | DP | khóa ở +10 | Hộp cường hóa (W32) |
| `gear.rarity` | C-01b | "Nâng độ hiếm" | 48 | trong ⋯ | khóa (chưa đủ 3 món) | Màn chọn 3 món |
| `gear.salvage` | C-01b nguy hiểm | "Phân rã" | 48 | trong ⋯ | khóa khi đang mặc | C-15 |
| `gear.equip` | C-01 | "Mặc" / "Tháo" | 64 | DP | chờ | `UI_gear_view_equip` / `UI_gear_view_unequip` |
| `gear.enh.dialog` | C-14 | Cấp → cấp kế, chỉ số trước/sau, vàng + đá, tỷ lệ, lần trượt tới bảo hộ | — | giữa | — | `UI_gear_view_enhance_preview` → `UI_gear_view_enhance` |
| `gear.socket.dialog` | C-14 | Chọn ngọc, hiệu ứng | — | giữa | — | `UI_gear_view_socket` / `UI_gear_view_unsocket` |
| `gear.rar.dialog` | C-14 | 3 món đầu vào, chọn món đầu ra, giữ cường hóa cao nhất | — | giữa | — | `UI_gear_view_rarity_preview` → `UI_gear_view_rarity_upgrade` |

### C7. `hatch` — W09
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `hatch.caps` | chữ | "Đàn 12/20 · Kho trứng 4/8" | 16 sp | thanh trên | đầy: tô vàng + chữ "Đầy" | — |
| `hatch.slot[1..3]` | C-12 | Ô ấp | 300 × 240 | trên | trống · chạy · xong (Nhận) · khóa (nghiên cứu) | Trống: chọn trứng; Xong: `UI_hatch_claim` |
| `hatch.egg[n]` | C-08 trứng | Trứng trong kho | 160 | dưới | chọn · giữ chỗ cho lai (mờ) | `UI_hatch_select` |
| `hatch.preview` | thẻ | Loài/họ, độ hiếm, thời gian ấp | 560 rộng | dưới phải | đang tải | `UI_hatch_preview` |
| `hatch.sort` | C-01b | Sắp xếp/lọc trứng | 48 | trên kho | — | Menu |
| `hatch.start` | C-01 | "Ấp" | 64 | DP | khóa (đàn đầy, không ô trống) · chờ | `UI_hatch_start` |

### C8. `hatch_reveal` — W33
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `reveal.anim` | cảnh | Trứng nứt / ánh tiến hóa (≤ 3 giây) | toàn màn | G | — | — |
| `reveal.skip` | C-01b | "Bỏ qua" | 48 | TP | — | Tới kết quả |
| `reveal.card` | thẻ | Tên loài, độ hiếm (nhãn chữ), nguyên tố, "Mới" nếu lần đầu trong codex | 560 rộng | G | — | — |
| `reveal.name` | C-01b | "Đặt tên" | 48 | DG | — | Hộp đặt tên |
| `reveal.home` | C-01 | "Về đảo" (hoặc "Xem hồ sơ") | 64 | DP | — | `island` / `dragon_profile` |

### C9. `breed` — W10
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `breed.parent_a` / `breed.parent_b` | C-08 lớn | Bố, mẹ | 360 × 420 | GT | trống · có | Chọn ô để thay |
| `breed.candidates` | lưới C-08 | Rồng có thể chọn | 160 | dưới | hợp lệ · mờ + lý do (chưa trưởng thành, huyết thống gần, sức khỏe thấp, bận) | `UI_breed_select_parents` |
| `breed.outcomes` | danh sách thanh | Loài có thể ra + % | 48 mỗi dòng | GP | đang tải · có | `UI_breed_preview` |
| `breed.genes` | chip | Gen đã biết có thể truyền | 40 | GP | — | — |
| `breed.disclaimer` | chữ | "Xác suất, không đảm bảo" | 12 sp | GP | — | — |
| `breed.cost` | khối giá | Thời gian, giá, ô kho trứng giữ chỗ | 16 sp | GP | đủ · thiếu | — |
| `breed.confirm` | C-01 | "Bắt đầu lai" | 64 | DP | khóa (chưa đủ cặp, kho trứng đầy) · chờ | `UI_breed_confirm` (C-14) |

### C10. `evolve` — W11
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `evolve.attempts` | chữ | "Lượt còn 4/6" | 16 sp | thanh trên | — | Giải thích cách thêm lượt |
| `evolve.tree` | thẻ nhánh | E1 → E2 (các nhánh) → E3 → EX | 56 cao | trên | đã đạt ✓ · chọn · mở · khóa 🔒 | `UI_evolve_branch` |
| `evolve.before_after` | mô hình | Trước → sau | 300 / 360 | giữa | — | Kéo xoay |
| `evolve.req` | danh sách | Yêu cầu ✓/✕ | 16 sp | phải | — | ✕ → nguồn kiếm |
| `evolve.meta` | chữ | Thời gian, giá, xác suất, bảo hộ, "Giữ nguyên: cấp, kỹ năng, kích thước" | 16 sp | phải | — | `UI_evolve_preview` |
| `evolve.confirm` | C-01 | "Tiến hóa" | 64 | DP | khóa (thiếu) · chờ · đang chạy (thanh) · xong ("Nhận") | `UI_evolve_confirm` (C-14) / `UI_evolve_claim` |
| `evolve.fail` | thẻ | "Lần này chưa thành. Bảo hộ {k}/6" (chỉ EX) | — | giữa | — | — |

---

## D. Chiến đấu

### D1. `pve` — W12
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `pve.region_tabs` | C-07 | Vùng (Bìa rừng, …) | 56 | thanh trên | khóa | Đổi vùng |
| `pve.node[1..20]` | nút tròn | Số màn | 64 | bản đồ | đã thắng ✓ · kế tiếp (sáng) · khóa 🔒 · trùm (viền đỏ + chip) | `UI_pve_stage` |
| `pve.card` | thẻ | Tên, kẻ địch (chip nguyên tố), gợi ý cấp/số rồng/vai trò, điều kiện thắng, thưởng đầu/lặp, lượt còn | 560 rộng | phải | — | — |
| `pve.prepare` | C-01 | "Chuẩn bị" | 64 | DP | khóa (màn khóa) | `pve_prep` |
| `pve.quick` | C-01b | "Đánh nhanh với đội cũ" | 48 | trên nút chính | ẩn nếu chưa có đội cũ | `UI_pve_resolve` |

### D2. `pve_prep` — W13
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `prep.pos[0..4]` | ô | Vị trí 1–5 | 220 × 280 | trên | trống · có rồng · lỗi (viền đỏ) | Chọn ô; kéo đổi chỗ |
| `prep.roster` | lưới C-08 | Rồng khả dụng | 180 | dưới | mờ + lý do (đói, bận, tiến hóa) | `UI_pve_lineup` |
| `prep.enemy` | thẻ | Kẻ địch, khắc chế bằng chữ + biểu tượng | 560 rộng | phải | — | — |
| `prep.tactics` | C-01b menu | "Mục tiêu: Gần nhất ▾" | 48 | phải | — | `UI_pve_tactics` |
| `prep.auto_fill` | C-01b | "Điền đội lần trước" | 48 | trên | ẩn nếu đội hiện tại = đội cũ | Điền |
| `prep.fight` | C-01 | "Đánh" | 64 | DP | khóa (đội trống) · chờ | `UI_pve_resolve` |

### D3. `battle_replay` — W14
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `replay.timer` | chip | Đồng hồ trận | 36 | TT | — | — |
| `replay.enemy_hp` | C-10 HP | Thanh HP tổng của địch | 12 cao | TG | — | — |
| `replay.speed` | C-01b ×3 | 1× · 2× · 4× | 48 | TP | chọn (viền vàng) | `UI_pve_replay` |
| `replay.skip` | C-01 | "Bỏ qua" | 64 | TP sát góc | — | `UI_pve_skip` |
| `replay.card[1..5]` | thẻ | Chân dung, HP, khiên, kỹ năng đang thi triển | 300 × 190 | dưới | gục (xám + ✕) | — |
| `replay.float` | chữ nổi | Số sát thương, "Khắc chế", "Chí mạng" (chữ + màu) | 24 sp | cảnh | tắt bớt khi giảm chuyển động | — |

### D4. `pve_result` — W16, W34
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `result.title` | chữ | "Thắng" / "Thua" + biểu tượng | 40 sp | trên | — | — |
| `result.rewards` | C-18 | Thưởng, XP mỗi rồng | 96 | giữa | thua: không thưởng | — |
| `result.tip` | chữ | Gợi ý khách quan khi thua | 16 sp | giữa | chỉ khi thua | — |
| `result.left` | chữ | "Lượt thưởng lặp còn {n}/3" | 12 sp | giữa | — | — |
| `result.home` | C-01b | "Về đảo" | 48 | dưới | — | `island` |
| `result.retry` | C-01b / C-01 | "Đánh lại" (chính khi thua) | 48 / 64 | dưới | — | `pve_prep` |
| `result.next` | C-01 | "Màn kế tiếp" (chính khi thắng) | 64 | dưới | ẩn khi thua | `pve_prep` màn kế |
| `result.replay` | C-02 | ⟲ Xem lại | 48 | TP | — | `battle_replay` |

---

## E. Tiến trình, kho, cài đặt

### E1. `quest` — W15, W35
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `quest.tabs` | C-07 ×4 | Chính · Ngày · Tuần · Hành trình | 56 | dưới thanh trên | chấm khi có cái nhận | Đổi tab |
| `quest.reset` | chữ | "Làm mới sau {thời gian}" (Ngày/Tuần; làm mới 00:00 UTC = 07:00 giờ Việt Nam) | 12 sp | cạnh tab | — | — |
| `quest.claim_all` | C-01b | "Nhận tất cả ({n})" | 48 | TP dưới thanh | ẩn khi < 2 | `UI_quest_claim` (lặp) |
| `quest.row` | C-09 | Mô tả, thanh tiến độ "2/3", thưởng | 72 | danh sách | khóa · đang làm · nhận được · đã nhận (mờ, cuối danh sách) | — |
| `quest.row.claim` | C-01 | "Nhận" | 64 | phải dòng | chờ | `UI_quest_claim` |
| `quest.row.go` | C-01b | "Đi tới" | 48 | phải dòng | — | `UI_quest_track` → điểm vào sâu |
| `quest.points` | C-10 mốc | Thanh điểm ngày/tuần với 3–5 rương mốc | 12 cao | trên danh sách (tab Ngày/Tuần) | rương: khóa · nhận được · đã nhận | Nhận rương |

### E2. `progress` — W36
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `progress.next_hq` | thẻ | Nhà chính cấp kế: điều kiện khách quan | 560 rộng | GT | — | — |
| `progress.unlocks` | danh sách | Tính năng/công trình mở ở cấp kế | 72 | GP | — | — |
| `progress.go` | C-01 | "Tới Nhà chính" | 64 | DP | — | `island?focus=building:BLD_001` |

### E3. `mail` — W37
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `mail.tabs` | C-07 ×3 | Phần thưởng · Báo cáo · Thông báo | 56 | dưới thanh trên | huy hiệu số | Đổi tab |
| `mail.row` | C-09 | Biểu tượng loại, tiêu đề, ngày, "Còn {n} ngày" | 72 | trái | chưa đọc (đậm + chấm) · đã đọc · đã nhận (✓) · chờ chỗ trống | Mở thư |
| `mail.detail` | thẻ | Nội dung, phần thưởng (C-18) | 60% rộng | phải | — | — |
| `mail.claim` | C-01 | "Nhận" | 64 | DP | khóa "Chờ chỗ trống" · chờ | `UI_mail_claim` |
| `mail.claim_all` | C-01b | "Nhận tất cả" (chỉ thư an toàn) | 48 | thanh trên | ẩn khi không có | `UI_mail_claim_all` |
| `mail.delete_read` | C-01b | "Xóa thư đã nhận" | 48 | trong ⋯ | — | Xác nhận một bước |

### E4. `bag` — W38, W39
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `bag.tabs` | C-07 dọc, cuộn | Tất cả · Kỹ năng · Tiến hóa · Nguyên liệu · Tăng tốc · Trang bị · Khác | 56 | trái | chấm "Mới" | `UI_bag_filter` |
| `bag.search` | C-02 | 🔍 | 48 | thanh trên | — | Ô tìm |
| `bag.sort` | C-01b | "Sắp xếp ▾" | 48 | thanh trên | — | Menu |
| `bag.cell` | ô | Biểu tượng, viền độ hiếm, "×12", chấm "Mới" | 96 | lưới | chọn | `UI_bag_inspect` |
| `bag.detail` | thẻ | Tên, độ hiếm, mô tả, số lượng | 560 rộng | phải | — | — |
| `bag.sources` | danh sách | Nguồn kiếm + "Đi tới" | 48 mỗi dòng | trong thẻ | — | Điểm vào sâu |
| `bag.action` | C-01 | Sử dụng / Dùng cho rồng / Xem nơi dùng / Mặc cho rồng | 64 | DP | khóa (không dùng được ở đây) | `UI_bag_use` (hộp W39) hoặc màn đích |
| `bag.use.dialog` | hộp | Bộ chọn số lượng (C-23), chọn mục tiêu, kết quả xem trước, **Sử dụng** | — | giữa | — | `UI_bag_use` |
| `bag.empty` | C-25 | Câu trống theo tab + nút đi tới nguồn | — | giữa | — | — |

### E5. `codex` — W40
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `codex.tabs` | C-07 ×2 | Loài · Tiến hóa | 56 | dưới thanh trên | — | `UI_codex_species` / `UI_codex_forms` |
| `codex.filter` | C-01b | Họ · nguyên tố · độ hiếm | 48 | thanh trên | huy hiệu số | `UI_codex_filter` |
| `codex.progress` | C-10 | "Đã mở 14/30 loài · 22/210 hình thái" | 12 cao | trên lưới | — | — |
| `codex.family_header` | chữ | Tên họ (6 họ cổ) | 20 sp | đầu mỗi nhóm | — | — |
| `codex.cell` | C-08 | Hình loài | 160 | lưới | chưa biết (bóng "???") · đã thấy · từng sở hữu ("đã thả") · đang có (×n) | Thẻ chi tiết |
| `codex.detail` | thẻ | Tên, họ, nguyên tố, nơi gặp, mô tả lore | 560 rộng | phải | theo trạng thái | — |
| `codex.milestone` | C-10 mốc + C-01 | Mốc thưởng codex · "Nhận" | 64 | dưới | khóa · nhận được · đã nhận | [Mới] `UI_codex_claim` |

### E6. `settings` — W18, W41–W43, W49, W51
Chung: `settings.tabs` (cột tab dọc trái, 8 tab, cuộn được, 56 mỗi tab). Mọi thay đổi có hiệu lực ngay, không nút Lưu.

| Tab | Phần tử (mã `settings.<tab>.<tên>`) |
|---|---|
| Âm thanh (W41) — `UI_settings_audio` | `music` thanh trượt 0–100 · `sfx` thanh trượt · `voice` thanh trượt · `mute_all` công tắc. Thanh trượt cao 48, có nút −/+ 48 dp hai đầu |
| Hiển thị (W49) | `quality` 3 nút chọn Thấp/Trung/Cao + chữ "Tự đặt theo máy" · `fps` 30/60 · `battery_saver` công tắc |
| Trợ năng (W18) | `text_scale` 4 nút 100/125/150/200% · `high_contrast` · `reduce_motion` · `colorblind` · `vibration` (công tắc 48 dp, nhãn Bật ✓ / Tắt) |
| Thông báo (W42) | `push_master` công tắc · `push.economy` (đệm đầy) · `push.hatch` · `push.evolve` · `push.quest` · `push.research` (mặc định tắt) · `push.event` · dòng "Không gửi 22:00–08:00" · nút `open_system` "Mở cài đặt hệ thống" khi quyền bị tắt |
| Ngôn ngữ — `UI_settings_language` | `lang` danh sách chọn một: Tiếng Việt, English |
| Tài khoản — `UI_settings_account` | → `account_view` (dưới) |
| Hỗ trợ (W43) | `player_id` + nút sao chép · `report_bug` C-01 "Gửi báo lỗi" (đính kèm log, ô mô tả) · `faq` link · `community` link |
| Pháp lý (W51) | `tos`, `privacy`, `licenses` — mỗi mục một dòng 72 dp mở trang trong app |

### E7. `account_view`, `account_link`, `account_delete`, `link_reminder` — W44–W47
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `acc.status` | thẻ | UID rút gọn, khu vực, trạng thái liên kết (Khách / Google / Email) | 560 rộng | trên | khách: chữ vàng "Chưa liên kết" | — |
| `acc.link` | C-01 | "Liên kết tài khoản" | 64 | giữa | ẩn khi đã liên kết | `account_link` |
| `acc.logout` | C-01b | "Đăng xuất" | 48 | dưới | ẩn khi là khách | Xác nhận → `boot` |
| `acc.delete` | C-01b nguy hiểm | "Xóa tài khoản" | 48 | dưới cùng | — | `account_delete` |
| `link.provider` | C-01b ×2 | "Google", "Email" | 64 cao | giữa | chờ | Đăng nhập nhà cung cấp |
| `link.conflict.card_a/b` | C-08 | Tên thủ lĩnh, nhà chính, số rồng, kim cương, lần chơi cuối | 480 × 360 | giữa | chọn | Chọn bản giữ |
| `link.conflict.warn` | chữ | Cảnh báo nếu bản bị bỏ có kim cương mua | 16 sp | dưới thẻ | — | — |
| `link.conflict.hold` | C-01 | "Giữ 3 giây để chọn bản này" (vòng tiến độ) | 64 | DP | đang giữ | Xác nhận |
| `del.step1` | chữ + danh sách | Những gì bị xóa, giữ 7 ngày | 16 sp | giữa | — | "Tiếp tục" |
| `del.step2` | ô nhập | Gõ "XÓA" | 56 | giữa | — | — |
| `del.confirm` | C-01 nguy hiểm | "Xóa tài khoản" | 64 | DP | khóa tới khi gõ đúng · chờ | Lên lịch xóa |
| `del.step3` | chữ | "Đã lên lịch xóa ngày {d}…" + "Đóng" | 16 sp | giữa | — | `boot` |
| `remind.card` | C-08 | "Liên kết để giữ đảo và rồng khi đổi máy" + quà | 320 × 120 | GT | — | — |
| `remind.link` / `remind.later` | C-01b ×2 | "Liên kết" / "Để sau 7 ngày" | 48 | trên thẻ | — | `account_link` / ẩn 7 ngày |

### E8. `story` — Hành trình đảo
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `story.chapters` | C-07 dọc ×5 | Chương 1–5: tên, NPC, ✓ | 240 × 88 | trái | xong · đang mở · gợi ý NC (mờ, vẫn chạm được) | Đổi chương |
| `story.npc` | ảnh + chữ | Chân dung NPC, tên, tóm tắt chương | 96 | trên phải | — | — |
| `story.row` | C-09 | Tên nhiệm vụ, mục tiêu, thanh "{a}/{b}", thưởng | 72 | phải | khóa ("Sau: …") · đang làm · nhận được · đã nhận | — |
| `story.row.go` | C-01b | "Đi tới" | 48 | phải dòng | — | Điểm vào sâu theo `progress_event_id` |
| `story.row.claim` | C-01 | "Nhận" | 64 | phải dòng | chờ | `UI_story_claim` |
| `story.bubble` | bong bóng | Thoại NPC, rồi lời Rồng Mộc khi đã nhận; ≤ 60 ký tự | 16 sp | dưới | — | Chạm để qua |

### E9. `craft` — Chế tạo
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `craft.station_tabs` | C-07 | Nhà chính · Tổ rồng | 56 | thanh trên | ẩn trạm chưa xây | Đổi trạm |
| `craft.filter` | C-01b | Tất cả · Làm được · Trang bị · Vật phẩm | 48 | trên danh sách | — | Lọc |
| `craft.row` | C-09 | Đầu ra, tên, "Làm được ×{n}" | 72 | trái | đủ · thiếu · khóa (NC, nghiên cứu) | Chọn |
| `craft.output` | ô | Đầu ra + số; trang bị có chỉ số chính, độ hiếm, "Chỉ số phụ ngẫu nhiên" | 96 | phải trên | — | — |
| `craft.inputs` | danh sách | "{tên} {cần} · có {có}" | 48 mỗi dòng | phải | thiếu (đỏ + ✕) | C-16 nguồn kiếm |
| `craft.qty` | C-23 | Số lần 1–10 | 48 | phải | — | `UI_craft_preview` |
| `craft.confirm` | C-01 | "Chế tạo" | 64 | DP | khóa (thiếu) · chờ | `UI_craft_confirm` |

---

## F. Phase sau (chỉ khung)

### F1. `research` (P2) — W48
| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `research.era_tabs` | C-07 ×5 | Thời đại I–V | 56 | dưới thanh trên | thời đại kế mờ · khóa | `UI_research_tree` |
| `research.branch_col` | cột ×4 | 4 nhánh, thẻ công nghệ nối mũi tên | 4 × 360 | giữa | — | — |
| `research.node` | C-08 | Tên, cấp/tối đa, U hoặc S | 320 × 96 | trong cột | khóa (tiền đề) · đủ · đang chạy · xong | Chi tiết |
| `research.slots` | C-12 ×2 | 2 ô chạy, mỗi ô 1 đặt trước | 72 | trên | chạy · chờ · bị chặn · xong | — |
| `research.start` / `research.queue` | C-01 / C-01b | "Nghiên cứu" / "Xếp hàng" | 64 / 48 | DP | khóa · chờ | `UI_research_start` / `UI_research_queue` |

---

### F2. Xem người chơi khác (P2–P3) — W72–W76
Phần tử `pcard.*`, `lineup.*`, `dinsp.*`, `mapisland.*`, `visit.*` có bảng đầy đủ trong [S84](screens/S84-player-card.md#4-phần-tử), [S85](screens/S85-lineup-inspect.md#4-phần-tử), [S86](screens/S86-dragon-inspect.md#2-bố-cục-w74), [S87](screens/S87-island-visit.md).

---

## Kiểm đếm

- 61 mã `UI_*` gốc của P1 xuất hiện ít nhất một lần ở cột "Khi chạm". 42 mã GSD 1.5 thêm sau (`story`, `mail`, `craft`, các `target_view` và màn P2–P4) nằm trong bảng thao tác UX03 §21–30 và bảng phần tử E8–E9 dưới đây; phần tử của màn P2–P4 ở từng file trong [screens/](screens/README.md).
- Thao tác **[Mới]** chưa có trong `screen_actions.json`: xem [danh sách đầy đủ](screens/README.md#2-thao-tác-mới-đề-xuất) và bản máy đọc `GameData/GCD-1.0/ux_action_additions.json`.
