# Changelog — GDD 2.0

## 2026-12-07 — DRAVIO_READINESS_V3
- Rà soát Art/cosmetic, PvE, kinh tế, region, replay, catalog, API, P1 retention/E1, privacy, integration và release readiness. [Đặc tả](00-Product/DRAVIO-READINESS-V3.md). Thêm công cụ offline và gate báo blocker; không thay catalog pin, flags hoặc runtime, không duyệt production.

## 2026-12-07 — QUALITY_GATE_V2
- GENETICS_SIM_V2 và COMBAT_SIM_V2 offline + CI regression, phân loại timeout, lore/tranh tài và tên en ứng viên, PT0–3 vi/en, licensed audio. [Đặc tả](00-Product/QUALITY-GATE-V2.md). Không đổi luật combat/di truyền, catalog pin, phase/production hoặc mua asset.

## 2026-12-06 — FEASIBILITY_V1
- Cosmetic-first giữ nguyên, ngoại lệ thiết kế starter sau tutorial trước 24h chỉ sau gate; thẻ tháng/pass/tiện lợi nghiên cứu riêng. Analytics tách, Art Bible tỷ lệ/cue và animation 25 + 49, Skip không làm tín hiệu ban, solo review, KPI/UA ba mức. [Đặc tả](00-Product/FEASIBILITY-V1.md). Không bật runtime, không đổi catalog/số dư/phase.

## 2026-12-06 — DRAGON_DISCLOSURE_V1
- Hồ sơ đơn giản mặc định, 5 tab chi tiết tùy chọn sau tutorial; giới thiệu bảy trục đúng ngữ cảnh, 1 concept/context và 2 tip/phiên. Không đổi gameplay, tutorial rewards/timers, phase, screen ID hoặc mutation. [Đặc tả](06-UX-UI/DRAGON-DISCLOSURE-P1.md).
- Thêm UX policy máy đọc, manifest pin, CI regression và 12 ca playtest chưa chạy; chưa runtime/retention evidence.

## 2026-12-06 — SHOWCASE_V1: chia sẻ thành quả P1
- DIR.04/DIR.SOC bổ sung ảnh đảo và thẻ rồng own qua native share, local-only; 2 action P1, preview whitelist, không PII/ảnh upload/cross-UID/reward. [Đặc tả](06-UX-UI/SHOWCASE-P1.md).
- Giữ chat/visit/profile P3+ tắt, BUS 1.0/P2 solo, IAP và kinh tế không đổi. Gate region/age/legal/QA; chưa runtime/device/retention test.

## 2026-12-06 — ROSTER_V1: tách sở hữu và active
- Active 4–40 giữ nguyên, owned riêng 12→1.000 theo HQ, bảo tồn miễn phí không tick/scene/thưởng. Hatch reserve owned; active full claim preserved. Giữ gen/phả hệ/ID, không ép thả. [Đặc tả](01-Gameplay/D05-Dragon-Roster-Preservation.md).
- Update JSON/manifest/UI contract và test; cap/cooldown/biology preservation là thiết kế chưa runtime/benchmark, không đổi giá, phase hoặc production.

## 2026-12-06 — BATTLE_TX_V1: hai transaction, CPU ngoài DB
- Theo yêu cầu người dùng, thay transaction dài của DIR.01/D23 bằng prepare commit, simulate thuần ngoài DB, finalize commit. Reservation bền vững, immutable snapshot/seed, lease/fence, terminal receipt, recovery/abort, reward UTC và test gate. [Hợp đồng](03-Tech/D23-Battle-Transaction-Contract.md).
- Đồng bộ D13/D23, CURRENT, GSD/UI, manifest, 2 mã lỗi và CI model test; không đổi gameplay/tick/giá hoặc mở phase. Chưa migration, Edge Function, runtime/load test.

## 2026-12-06 — IAP sớm và xã hội tinh gọn (BUS 1.0)
- Theo yêu cầu người dùng: cập nhật DIR.07, chọn cosmetic-first trước P0; alpha/beta không tiền thật, soft launch gate riêng. DIR.SOC giữ P0–P2 solo/NPC, notice server, không chat hoặc liên UID. P2 node instance theo UID; 08-Chat giữ backlog P3+, không xóa quyết định retention 24 tháng và dữ liệu vn khi áp dụng.
- [BUS 1.0](04-Business-LiveOps/MONETIZATION-SOCIAL-ROADMAP.md) có contract, ví dụ giá chưa duyệt, mô hình chi phí, gate và test; manifest khóa IAP/chat. Không đổi catalog giá, không bật P2/P3/P4, chưa production/pháp lý/runtime.

## 2026-12-06 — Clip animation đời sống và xã hội (đề xuất)
- [AN12](07-Animation/AN12-Life-Social-Clips.md): 29 clip mới với keyframe từng xương cho 8 nhóm: sinh sản và trứng, khoảnh khắc tiến hóa, rồng với rồng, tính cách, nhu cầu (đói, kiệt sức, hồi phục), nước và sóng, thủ lĩnh với rồng, cảnh ngắn.
- Bảng tham số tính cách theo 2 locus Năng động, Hòa đồng (biến thể đứng rảnh, tốc độ, khoảng chờ, bán kính cá nhân); dòng thời gian cảnh lai và tiến hóa; camera cảnh tân thủ trứng nở, mở khóa loài, khoe hình sau tiến hóa.
- AN03 §3.2 và AN06 §4.1–4.3 trỏ sang clip mới thay `sleep`, `happy`, `tired` dùng tạm. Thời tiết ngoài ngày đêm và sóng vẫn ngoài phạm vi (MASTER §5).
- `animation_keyframes.json` lên 49 clip; `validate-keyframes.mjs` kiểm tra đủ.

## 2026-12-06 — Bộ clip animation mở rộng (đề xuất)
- [AN11](07-Animation/AN11-Extended-Clips.md): 20 clip mới cho 7 nhóm (viễn chinh và bản đồ, phòng thủ, thả về tự nhiên, lên cấp/kỹ năng/trang bị, chạm/gọi/kéo, hồ sơ/codex, ngày đêm) với keyframe từng xương, easing, marker; hệ số biên độ xoay, tịnh tiến, nhịp và ánh xạ xương cho 6 họ; thông số chuyển động gốc, VFX, quy tắc kích hoạt và vị trí trong state machine.
- Dữ liệu máy đọc `GameData/GCD-1.0/animation_keyframes.json` và kiểm tra `validate-keyframes.mjs` (xương theo hợp đồng AN10, kênh vị trí, clip lặp khép kín).

## 2026-12-06 — Keyframe animation chi tiết (đề xuất)
- [AN07](07-Animation/AN07-Dragon-Keyframes.md): dòng thời gian từng khung (30 fps), tư thế, góc xương, easing cho 13 clip rồng; bảng khác biệt của 6 họ.
- [AN08](07-Animation/AN08-Human-Enemy-Keyframes.md): keyframe clip thủ lĩnh, thợ xây, NPC; 3 rig quái; hệ số quái trên rig rồng; tư thế telegraph từng boss.
- [AN09](07-Animation/AN09-Research-Decisions.md): đối chiếu cách người làm game xử lý animation (GDC, Unity, Android ADPF, game cùng thể loại) và chốt AN.Q2, AN.Q3 cùng 12 quyết định kỹ thuật kèm nguồn.
- [AN10](07-Animation/AN10-Skeleton-Contract-Appearance.md): hợp đồng khung xương (tên, cha, thứ tự, kênh, LOD, đường dẫn Unity, hash) cho 10 rig; tỷ lệ loài và bộ bù kênh vị trí; mô-đun tiến hóa theo khe và mức; shader bề mặt; quy trình Blender; code Unity đổi hình thái không dựng lại Animator; mã lỗi kiểm tra; checklist thêm loài/hình thái/mô-đun/clip. Số xương LOD1/LOD2 cập nhật theo bảng hợp đồng.
- Chu kỳ đi chỉnh về số khung chẵn: Dực long 1,0 s, Vũ long 0,6 s, côn trùng 0,6 s, linh thể 1,4 s.

## 2026-12-06 — UX/UI: bản đồ thế giới nhìn 2.5D hình thoi
- [Thiết kế bản đồ thế giới §1.3](06-UX-UI/screens/S72-world-map-design.md#13-góc-nhìn-25d-hình-thoi-đích): bản đồ dùng camera nghiêng cố định như [UX10](06-UX-UI/UX10-Camera-2.5D.md), lưới xoay thành hình thoi. Thêm quy tắc chiếu, thứ tự vẽ, marker đứng có bóng, tên vùng, viền ranh giới, nhãn tránh chồng, bản đồ nhỏ có tọa độ, danh sách đoàn thu gọn ở cột trái.
- Wireframe W80 là hình đích; W77–W79 giữ làm sơ đồ nhìn thẳng.

## 2026-12-06 — Thiết kế khung chat và bạn bè (đề xuất)
- **Quyết định người dùng:** làm đầy đủ chat thế giới, liên minh, nhóm, tin riêng, hệ thống và quản lý bạn bè. Thay D15.44 và phần "không chat toàn cầu alpha" của D16.13; giữ các giới hạn khác (không thoại, hình, file).
- Thư mục mới [08-Chat](08-Chat/README.md): 6 kênh trong bảng chat 4 tab; phòng thế giới 100 người theo khu vực và ngôn ngữ; nhóm 3–20 người; tin riêng chỉ giữa bạn bè; kênh Hệ thống chỉ đọc (phần thưởng vẫn ở Hộp thư). Phase P3a (bạn bè, hệ thống, liên minh, riêng, nhóm) và P3b (thế giới).
- [CH06](08-Chat/CH06-Friends.md): kết bạn qua mã người chơi và ngữ cảnh, trần 100, lời mời, quyền riêng tư, nhóm, schema và endpoint.
- Quyền theo tuổi và hồ sơ `vn`: dưới 18 lọc chặt, mặc định chỉ nhận lời mời từ cùng liên minh; `vn` dưới 16 không có thế giới, tin riêng, nhóm.
- Kiểm duyệt: lọc vi/en, chặn cứng thông tin cá nhân và liên kết, giới hạn tốc độ theo người và theo phòng, báo cáo kèm ngữ cảnh, thang hình phạt; đối chiếu NĐ 147/2024, NĐ 53/2022, Luật 91/2025.
- Backend: schema `game.chat_*`, `friend*`, `chat_groups`; Broadcast kênh riêng tư (hai bản std/strict, epoch kênh, hộp thư đến cá nhân); mã lỗi `CHAT_*`, `FRIEND_*`, `GROUP_*`; ước lượng dung lượng Realtime.
- **Quyết định người dùng: lưu chat 24 tháng** (Q2). Người chơi vẫn thấy 30 ngày (Thế giới 7 ngày); lưu trữ `archive.*` chỉ vai trò pháp lý đọc, có nhật ký truy cập; dữ liệu người chơi `vn` đặt tại Việt Nam. Sửa D23.38, chính sách riêng tư §6, LEGAL §3.1.
- 23 wireframe CW01–CW23. Chưa sửa `error_catalog.json`, `ui_screens.json`.
## 2026-12-06 — UX/UI: camera và khung hình 2.5D
- **Quyết định người dùng:** giữ rồng 3D, nhìn bằng camera cố định góc 2.5D, không xuất sprite 2D cho toàn bộ rồng.
- [UX10](06-UX-UI/UX10-Camera-2.5D.md) gồm:
  - thông số camera cho đảo, trận, hồ sơ và thăm đảo (góc, FOV, zoom, không xoay);
  - ánh sáng và lưu ý dựng mô hình cho góc nhìn từ trên;
  - danh sách ảnh chụp trên máy hoặc xuất sẵn (chân dung theo cá thể, Codex, bản đồ);
  - bảng chống giật;
  - rồng ở xa đổi sang ảnh 4 hướng nhuộm màu gen.

## 2026-12-06 — UX/UI: thiết kế bản đồ thế giới
- [Thiết kế bản đồ thế giới](06-UX-UI/screens/S72-world-map-design.md) cho Quần đảo Mầm Xanh (P2), wireframe W77–W79 vẽ đúng tọa độ 24 điểm và 26 tuyến trong GameData:
  - lưới 32 × 24 ô, chia dải chuỗi đảo và biển đảo nhà; 4 vùng cảnh (tên đề xuất);
  - bảng khoảng cách và thời gian bay/thuyền từ bến tới từng điểm;
  - 3 mức zoom, bộ biểu tượng theo loại và trạng thái, cách vẽ tuyến biển/đất và đường xem trước;
  - sương mù, đoàn trên bản đồ, đảo bạn bè/cùng hội, điều khiển, điểm vào sâu, hiệu năng và dữ liệu.
- Ghi điểm lệch: điều kiện mở bản đồ ở S72 (Bến viễn chinh) khác `mission_rules.json` (`require_bench_building = false`).

## 2026-12-06 — UX/UI: xem thông tin người chơi khác (P2–P3)
- 5 màn mới, đặc tả sâu và wireframe W72–W76:
  - [S84 `player_card`](06-UX-UI/screens/S84-player-card.md): một thẻ hồ sơ dùng chung cho mọi lối chạm tên/avatar (chat, hội, bạn bè, bản đồ, đột kích, báo cáo trận, bảng xếp hạng). Thẻ bạn bè của 08-Chat là biến thể của thẻ này.
  - [S85 `lineup_inspect`](06-UX-UI/screens/S85-lineup-inspect.md): đội hình đã chụp của người khác ở đột kích, báo cáo, giải đấu và boss hội.
  - [S86 `dragon_inspect`](06-UX-UI/screens/S86-dragon-inspect.md): rồng của người khác, chỉ đọc, chỉ mở từ đội hình.
  - [S87 `island_visit`, S88 `map_island_card`](06-UX-UI/screens/S87-island-visit.md): thăm đảo bạn bè/cùng hội và chạm đảo trên bản đồ.
- Giữ đúng luật riêng tư:
  - Hồ sơ công khai chỉ gồm tên, avatar, cấp, danh hiệu, mỹ phẩm, huy hiệu thời đại, hội và Nhà chính (D01-Detail §9, D12.39).
  - Không lộ tài nguyên, gen, sinh học, khiên hay tọa độ chính xác (D14.17, D15.39).
  - Đảo người lạ không hiện trên bản đồ. Thẻ đảo không có nút đột kích, vì đột kích chỉ qua tìm trận (D14.15).
- Thêm mục "Ai được xem đảo của bạn" vào tab Quyền riêng tư ([CH06 §6](08-Chat/CH06-Friends.md#6-quyền-riêng-tư-cw23)).
- `ux_action_additions.json`:
  - thêm 5 mã màn và 12 thao tác, nâng tổng lên 40 màn và 55 thao tác;
  - `validate-ux-additions.mjs` nhận thêm loại thao tác `query` (chỉ đọc).

## 2026-12-06 — Bàn giao lập trình UI
- Thư mục mới [06-UX-UI/handoff](06-UX-UI/handoff/README.md), 9 file cho lập trình viên dựng UI:
  - H01: 6 lớp hiển thị, 7 mẫu khung (HUD, panel dưới, danh sách + chi tiết, hồ sơ, màn thao tác, hộp thoại, màn hệ thống), cây node chuẩn và mẫu khung của từng màn.
  - H02: 6 nguồn dữ liệu (máy chủ, catalog, xem trước, biên nhận, suy ra, cục bộ), 17 kho client theo schema D23, vòng đời bootstrap/delta/biên nhận, công thức hiển thị (đệm sản xuất, đếm ngược, sinh học, ngưỡng bảo vệ, ô kho trứng), view-model, và 11 bảng/cột máy chủ còn thiếu cho UI (đề xuất).
  - H03–H06: bảng gắn dữ liệu cho từng mã phần tử UX08 của mọi màn P1: nguồn, cách hiển thị, khi nào cập nhật, khi rỗng hoặc lỗi.
  - H07: cờ tính năng và nguồn dữ liệu của 13 màn P2–P4 và 5 mô-đun tùy chọn.
  - H08: định dạng số và giờ, khóa bản địa hóa, khóa asset, analytics phía client, xử lý lỗi, luồng chờ và biên nhận, mất mạng, cờ tính năng, phân trang, mã kiểm thử `ux_id` và ca kiểm thử tối thiểu mỗi màn.

## 2026-12-06 — Khung UX/UI 1.1: rà soát theo GCD 1.5–1.6, bổ sung và chốt
- Rà toàn bộ màn và luồng so với `ui_screens.json` (30 màn), `screen_actions.json` (103 thao tác) và `season_economy_actions.json`. Bổ sung 2 màn P1 còn thiếu: [Hành trình đảo](06-UX-UI/screens/S27-story.md) và [Chế tạo](06-UX-UI/screens/S28-craft.md), kèm wireframe W70, W71.
- Đặc tả sâu 10 màn P2–P4 có trong GSD (Học viện, Quần đảo và viễn chinh, Phòng thủ, Đột kích, Liên minh, Chợ và hợp đồng lai, Cảnh quan, Sự kiện) và các module GCD 1.6: giải đấu mùa, đại công trình, trị thương, phí luyện kỹ năng, khắc lưu niệm (đều đang tắt).
- Đổi mã `mailbox` thành `mail` cho khớp GSD. Sửa tab Chuyên môn công trình: đổi tốn 20% giá nâng cấp và 2/6 giờ theo D04.32 (bản trước ghi miễn phí); W21 vẽ lại.
- UX03 có bảng thao tác cho cả 103 mã; UX04 thêm 14 luồng F-18–F-31; UX06 thêm 9 mã lỗi mới; UX08 thêm phần tử của `story`, `craft`.
- Tự chốt 9 điểm lệch ([danh sách](06-UX-UI/screens/README.md#3-các-điểm-đã-chốt)), trong đó số ô ấp tối đa 3, nhận thưởng miễn phí không cần hộp xác nhận, bước 10 Hành trình đầu tiên khi Học viện còn ở P2.
- `GameData/GCD-1.0/ux_action_additions.json` và `validate-ux-additions.mjs`: 35 mã màn và 43 thao tác mới do khung UX thêm, kiểm không trùng GSD và mã lỗi có trong `error_catalog.json`.

## 2026-12-06 — Khung UX/UI: đặc tả sâu từng màn
- Thư mục mới [06-UX-UI/screens](06-UX-UI/screens/README.md): 26 file phủ cả 48 màn của bản đầu. Mỗi file có bố cục kèm kích thước, luật hiển thị lấy từ D-spec và GameData, mọi trạng thái, tương tác và thao tác server, khóa câu chữ `ui.*`, chuyển động, trường hợp biên và tiêu chí chấp nhận.
- Danh sách 31 thao tác `UI_*` mới cần thêm vào `screen_actions.json` (dọn chướng ngại, mở rộng đảo, đường, gán thợ và rồng, hoàn thành miễn phí/kim cương, nghỉ/đánh thức/thả rồng, giảng dạy kỹ năng, phân rã, hủy/đổi nhánh/hoàn nguyên tiến hóa, hộp thư, codex, danh hiệu, xóa tài khoản…).
- Ghi 4 điểm chưa thống nhất phát hiện khi viết (số ô ấp tối đa, nhãn làm mới nhiệm vụ, nút `welcome_back`, hạn thư chờ chỗ trống).

## 2026-12-06 — Thiết kế animation (đề xuất)
- Thư mục mới [07-Animation](07-Animation/README.md): 6 rig rồng + 3 rig địch (đã chốt) với cây xương theo LOD và socket; 10 clip lõi + 3 clip mở rộng có marker sự kiện; state machine đảo, trận phát lại, ấp nở, tiến hóa; thủ lĩnh, thợ xây và tương tác giữa rồng (AN06); ánh xạ nhật ký trận 10 bước/giây sang clip ở 1×/2×/4×; VFX theo mẫu hình dạng × nguyên tố; ngân sách theo hạng máy và nhiệt; pipeline Blender Python và gate sản xuất A0–A4.
- `GameData/GCD-1.0/animation_specs.json` và `validate-animation.mjs`: kiểm marker khớp windup + commit của 6 đòn thường, 25 địch, 39 kỹ năng chủ động; rig khớp `families.json`; xương trong giới hạn D21.
- Chuyển động UI giữ theo token UX05; chưa dựng asset nào trong Blender hay Unity.

## 2026-12-06 — Khung UX/UI: đủ khung hình và phần tử
- [UX08](06-UX-UI/UX08-Element-Inventory.md): bảng mọi phần tử (nút, tab, ô, danh sách, nhãn) của từng màn và từng tab, với cỡ, vị trí, trạng thái và thao tác; phủ đủ 61 mã `UI_*`.
- [UX09](06-UX-UI/UX09-Storage-Inventory.md): các kho — tài nguyên và ngưỡng bảo vệ, đệm công trình, kho trứng, ô ấp, túi đồ theo loại vật phẩm, trang bị, đàn rồng, hộp thư chờ.
- Wireframe tăng từ 19 lên 68 hình, phủ cả 48 màn và mọi tab.
- Sửa cho khớp D11: HUD không cảnh báo hay đổi màu khi vượt ngưỡng (D11.47); `resource_ledger` chỉ hiện số chính xác và dẫn tới Kho (D21.02); thông báo kinh tế gộp tối đa 1 lần/ngày (D11.49); lịch sử kinh tế lớn ở Hồ sơ thủ lĩnh (D11.48). Panel công trình có 3 tab: Thông tin, Nâng cấp, Chuyên môn.

## 2026-12-06 — Khung UX/UI
- Thư mục mới [06-UX-UI](06-UX-UI/README.md): nguyên tắc và kiến trúc thông tin, danh mục 48 màn (13 màn GSD + 35 mã mới hoặc target_view), đặc tả từng màn với bảng thao tác sinh từ `screen_actions.json`, 17 luồng người dùng có ngân sách chạm, hệ thống thiết kế (token đã đo tương phản, 26 thành phần), bảng đủ 50 mã lỗi kèm việc kế tiếp, checklist trợ năng và duyệt thiết kế, 19 wireframe 1920 × 1080.
- Là bản thiết kế trước khi dựng; chưa dựng gì trong Unity và chưa đổi `ui_screens.json`.

## 2026-12-06 — Bổ sung đợt 2
- Đặc tả chi tiết cho bản phát hành đầu: [D13 chi tiết](01-Gameplay/D13-Combat-Detail.md) (engine trận 10 bước/giây, số học xác định, công thức sát thương, chọn mục tiêu, nhật ký phát lại), [D20 chi tiết](01-Gameplay/D20-Progression-Detail.md) (trigger, nhiệm vụ, codex, sự kiện, hộp thư), [D23 chi tiết](03-Tech/D23-Server-Detail.md) (schema, endpoint, scheduler, hồ sơ `vn`, xóa tài khoản, sao lưu).
- README: thứ tự ưu tiên tài liệu và bảng nguồn đúng theo chủ đề.
- Bản nháp chính sách quyền riêng tư và điều khoản sử dụng.
- Đồng bộ art bible, cốt truyện, tóm tắt một trang với GCD 1.2/1.3 (hồ sơ loài, profile `release_candidate`).
- `GameData/check-all.mjs` và CI kiểm tra GameData, liên kết Markdown.

## 2026-12-06 — Bổ sung các phần ngoài gameplay (đề xuất)
- 00-Product: tóm tắt một trang, người chơi mục tiêu và đối thủ, bảng thuật ngữ.
- 02-World-Art-Audio: cốt truyện và thế giới (6 dòng cổ, NPC, giọng văn), art bible.
- 03-Tech: KPI và analytics, chống gian lận và chế tài.
- 04-Business-LiveOps: nguyên tắc kiếm tiền, LiveOps, kế hoạch phát hành, pháp lý và tuân thủ (Nghị định 147/2024, Luật 91/2025, Google Play), hỗ trợ và cộng đồng, bản địa hóa.
- 05-Production: kế hoạch sản xuất, bảng rủi ro, kế hoạch playtest.
- Tất cả ở trạng thái đề xuất, không đổi luật gameplay đã chốt; pháp lý cần luật sư xác nhận.

## 2026-12-06 — Consistency 1.3
- Đồng bộ GDD/GCD/GSD/GBD theo yêu cầu giải quyết 15 điểm đã xác định: xúc tác tăng trưởng, điều kiện E2/E3/EX, 52 công nghệ, hàng chờ, feature gates, phần thưởng và UI.
- Chi tiết và giới hạn: [Consistency Audit](../GCD-1.0/CONSISTENCY-1.3.md). Đây là thiết kế baseline, không triển khai Unity/Supabase hay production.

## 2026-12-06 — Sắp xếp lại cấu trúc thư mục
- Thêm 00-Product, 02-World-Art-Audio, 03-Tech, 04-Business-LiveOps, 05-Production, mỗi thư mục có README liệt kê tài liệu đã có và còn thiếu.
- Chuyển DIR-2026-12-06 sang 00-Product; D22 sang 02-World-Art-Audio; D21 (3 file) và D23 sang 03-Tech. Không đổi nội dung, chỉ sửa liên kết; NUMBERS_BASELINE sinh lại giống hệt.

## 2026-12-06 — Dữ liệu UX/UI và hiệu năng dạng JSON
- Thêm GameData/GCD-1.0/ux_specs.json (47 thông số, 8 ngân sách số chạm), perf_budgets.json (3 hạng máy, 3 hồ sơ mạng netem, chuẩn bị lab, 6 sự kiện telemetry), measurements.json (31 phép đo M-01–M-22, M-30–M-38) và validate-ux.mjs kiểm tra chéo. Nhóm C31–C33 trong Docs/GCD-1.0/README.md.

## 2026-12-06 — Phương pháp đo UX/UI và hiệu suất
- Thêm [03-Tech/D21-Interface-Measurement.md](03-Tech/D21-Interface-Measurement.md): 22 phép đo lab (M-01–M-22) và 9 chỉ số sau phát hành (M-30–M-38), mỗi mục có định nghĩa, công cụ (Unity FrameTimingManager/ProfilerRecorder, adb am start -W, Perfetto, Thermal API, BatteryManager, tc netem, camera 240 fps), cỡ mẫu, điều kiện máy và ngưỡng đạt; lớp telemetry đo; ma trận thiết bị và lịch đo.
- D21-Interface-Detail: phản hồi chạm, nhiệt, pin, RAM viết lại thành ngưỡng đo được, dẫn tới mã M-xx.

## 2026-12-06 — Thông số UX/UI và hiệu suất (D21 chi tiết)
- Thêm [03-Tech/D21-Interface-Detail.md](03-Tech/D21-Interface-Detail.md): bố cục HUD theo vùng ngón cái, nút "Việc cần làm", vùng chạm 48/64 dp, chữ và font tiếng Việt, tương phản 4,5:1/3:1/7:1, thời gian phản hồi 0,1/1/10 giây, số chạm thao tác lõi, hạng thiết bị, ngân sách khung hình/RAM/khởi động/mạng, ngưỡng Android vitals, trợ năng, ma trận kiểm thử. Mỗi số ghi nguồn [Nền tảng]/[Nghiên cứu]/[Đề xuất].
- Đổi D21.28 theo DIR.01 (màn phát lại, không lệnh trong trận) và D21.40 (48 dp + 8 dp, nút chính 64 dp).

## 2026-12-06 — Vòng 2: xử lý hệ quả nhịp 6 tháng
- DIR.09: mỗi cấp công trình (từ cấp 2) gồm 2 bậc, giá mỗi bậc 55% cấp cũ, thời gian `max(cũ, 8% thời gian nâng nhà chính)`; thợ bận khoảng 70–80% mỗi cửa sổ.
- DIR.10: giá nhà chính từ cấp 11 gắn với thu nhập cửa sổ (`α = 0,55` từ cấp 14); phần dư cuối game giảm từ khoảng 5× xuống khoảng 1× ngưỡng bảo vệ trước nghiên cứu. Mở rộng đảo giữ công thức cũ.
- DIR.11: kim cương chỉ xong ngay khi còn ≤ 48 giờ.
- DIR.12: Tháp Thử thách PvE lặp vô hạn, trần 5 trận thưởng/ngày.
- Bảng số liệu gốc thêm §9 kiểm tra nhịp; cập nhật D03/D04/D11 chi tiết, D13, MASTER. Sửa D03.25 cho khớp D14.35. Đổi D03.25, D04.28, D24.11 sang "Định hướng 2026-12-06".

## 2026-12-06 — Định hướng sản phẩm (8 câu trắc nghiệm)
- Thêm [00-Product/DIR-2026-12-06-Direction.md](00-Product/DIR-2026-12-06-Direction.md), ưu tiên cao nhất khi mâu thuẫn. Người dùng chọn: 1A chiến đấu tính trọn một lần gọi, 2B giữ PvP cướp phần vượt, 3A phiên 5–10 phút, 4A bản đầu P0 + P1 cộng chuỗi PvE đơn giản (chọn thêm qua thẻ quyết định), 5C nhà chính 25 sau 6 tháng trở lên, 6A tối đa 3 nguyên tố, 7C kiếm tiền quyết định sau, 8B Supabase Pro khoảng 25 USD/tháng từ beta.
- Đổi 21 hàng truy vết sang "Tùy chỉnh … Định hướng 2026-12-06": D01.35, D09.05/21/37, D13.11/12/14/18/19/35/39/40/45/47/48, D23.01/28, D24.02/12/42/46. Tổng số mục giữ 1.150.
- Bảng số liệu gốc: thời gian nâng nhà chính 5 phút → 30 ngày, tổng khoảng 180 ngày (trước khoảng 17 ngày). Giá không đổi; cần simulator kiểm tra sink.
- Cập nhật MASTER_GDD (§0 mới), README, D04/D05/D07/D09/D11 chi tiết, D13, D23, D24 theo các định hướng trên.
- Chỉ tài liệu; không code, schema, deploy hay phát sinh phí.

## 2026-12-05 — Đặc tả chi tiết và số liệu D01–D12
- Thêm [Appendix/NUMBERS_BASELINE.md](Appendix/NUMBERS_BASELINE.md), sinh từ [Simulations/Numbers/baseline.py](Simulations/Numbers/baseline.py): chi phí và thời gian nhà chính 1–25, sản lượng, đệm, ngưỡng bảo vệ, nâng công trình kinh tế, thợ, chi phí nghiên cứu.
- Thêm tài liệu `*-Detail.md` cho D01–D12: bảng số cụ thể, công thức, luồng, dữ liệu, kiểm thử. Không thêm quyết định; mọi số là đề xuất, chỉnh khi playtest (D24). Nơi trùng với D13–D24, quyết định trong đặc tả nhóm ưu tiên.
- Mỗi đặc tả nhóm D01–D12 có liên kết "Đặc tả chi tiết và số liệu" ở đầu; README thêm liên kết.
- Đồng bộ với D13–D24 vừa merge: bảng số liệu gốc tính lại theo D24 (sản lượng 120/180/100/80/5, ngưỡng bảo vệ 1.000 × 1,25^(H−1) + 1.000 × 1,35^(L−1), giá công trình × 1,32, nhà chính 5 phút → 48 giờ, thợ 100/65/45/30/20%, EXP rồng và thủ lĩnh, nghiên cứu giảm tối đa 70%, trần chỉ số +30%, trần sản xuất +100%); sinh học, ấp và lai, cường hóa, khắc chế ×0,8–1,2, kháng 60%, cướp 10% và khiên 12/24 giờ, khai thác 3 rồng mỗi đoàn, kim cương miễn phí, vật phẩm tăng tốc 1/5/15/60 phút; danh mục nút D12 theo §27. Ghi rõ rủi ro: nghiên cứu đầu thời đại III thiếu tài nguyên, thức ăn dư với D24.21.

## 2026-12-05 — Hoàn thành baseline thiết kế bottom-up theo ủy quyền
- Người dùng giao trợ lý quyết định toàn bộ phần còn lại, không hỏi A–E từng chi tiết. Giữ 547 hàng có sẵn trên main (bao gồm D12.18–47 đã đồng bộ ở lần cập nhật khác); bổ sung 603 ID: D12.48–50 và D13–D24. Tổng 1.150 ID duy nhất, 24/24 nhóm có baseline thiết kế.
- Hoàn thiện nghiên cứu, chiến đấu, phòng thủ, bản đồ, liên minh, giao thương, skin, vật phẩm, tiến trình, UI, âm thanh, kiến trúc máy chủ, cân bằng và roadmap P0–P4. Giữ nút Kinh tế III mở slot 2, mỗi slot đặt trước một nghiên cứu, giảm thời gian theo Học viện/thời đại/sự kiện và bước nghiên cứu đầu miễn phí/tức thời.
- Giải quyết D03.25 qua D14.35: 3 slot bố cục còn lại mở miễn phí theo nhà chính 10/18/25; giữ lịch sử. PvP chỉ cướp phần vượt ngưỡng, không mất rồng/công trình thật; F2P, region flags và Supabase Seoul miễn phí.
- Chỉ docs; không đổi code/schema/backend, không chạy build/deploy, không phát sinh phí. Chưa đo tải/cân bằng; con số baseline cần simulator/playtest.

## 2026-12-05 — D12.18–47
- Ghép các quyết định người dùng chốt theo đề xuất trong thread (trước đánh số D12.11–45 ở PR #251) sau bản D12.11–17 trên main, đánh số lại thành D12.18–47. Bỏ các câu trùng hoặc mâu thuẫn với D12.11–17: số thời đại, 5 nhánh mở dần, số nút tăng dần, điều kiện chỉ cho nút hiếm, nhánh mở muộn. Điều chỉnh để khớp main: khai thác thuộc Kinh tế, Chiến đấu gồm tấn công và phòng thủ, cấp Học viện chỉ giảm thời gian (không thêm điều kiện mở thời đại).
- D12.18 tối đa 48 giờ; D12.19–21 độc lập thợ xây, đặt trước 1 nút, slot 2; D12.22–24 thưởng thời đại, bắt kịp, thông báo; D12.25–29 nội dung 4 nhánh và trần; D12.30–34 người mới, liên minh, áp hiệu ứng, lịch sử, máy chủ tính lười; D12.35–41 Học viện, chiến đấu, giữ chỗ, sự kiện, hồ sơ, tăng tốc, vật phẩm; D12.42–47 không ẩn, xem trước, giới hạn giờ chơi, giờ máy chủ, hủy, tổng hợp.
- Tổng 547 mục; D12 47/50.

## 2026-12-05 — D12.11–17
- Chốt 5 thời đại (B), 4 nhánh (C), số công nghệ/cấp/điều kiện/liên kết/chi phí thích ứng (E, D12.13–17). Giữ D12.01–10 và các quyết định D11 trên main.
- Mở rộng đặc tả, bảng minh họa, luồng phụ thuộc, kỹ thuật và kiểm thử đề xuất. Tên/mốc thời đại, 107 công nghệ minh họa, số cấp và hệ số chi phí chưa chốt. Không chọn D12.18.
- Tổng 517 mục (515 câu + 2 lựa chọn độc lập); D12 17/50. Chỉ tài liệu, không code, schema, build/deploy.

## 2026-12-05 — D12.06–10
- D12.06 C xen kẽ nút mở khóa và nút chỉ số; D12.07 C nghiên cứu mở hệ rồng, rồng không làm việc; D12.08 A không nút loại trừ; D12.09 B nâng Học viện không dừng nghiên cứu; D12.10 C giao diện tab thời đại, không gợi ý tự động. Người dùng chốt theo đề xuất.
- Tổng 510 mục; D12 10/50.

## 2026-12-05 — Bắt đầu D12 Nghiên cứu, nguyên tắc tuân thủ theo khu vực
- D12.01 D cây theo thời đại; D12.02 B một Học viện; D12.03 D 1 slot, slot 2 mở bằng tiến trình; D12.04 D chi phí theo nhóm tài nguyên; D12.05 C tăng tốc và ngưỡng miễn phí như xây dựng. Người dùng chốt theo đề xuất.
- GEN-REGION-COMPLIANCE: luật từng nước là mô-đun tuân thủ theo khu vực; tính năng có thể bị hạn chế phải tắt được mà không phá vòng chơi chính (MASTER_GDD §6a).
- Tổng 505 mục; D12 5/50.

## 2026-12-05 — Nghiên cứu tham khảo
- Thêm [Research/RESEARCH_2026-12-05.md](Research/RESEARCH_2026-12-05.md): đối chiếu D01–D11, cải tiến 2026-12-05 và đề xuất D12.01–05 với số liệu giữ chân, game tham khảo (Clash of Clans, Dragon Mania Legends), quy định (Việt Nam NĐ 147/2024, Hàn Quốc, Google Play) và tài liệu Unity.
- Chỉ khuyến nghị; không đổi lựa chọn nào. 7 việc cần người dùng quyết định ghi ở cuối báo cáo.

## 2026-12-05 — Hoàn thành D11 Kinh tế (50/50)
- D11.48 D lịch sử chỉ sự kiện lớn; D11.49 D thông báo bị cướp/đệm đầy, tối đa một lần mỗi ngày; D11.50 A kiến trúc đơn giản. Người dùng chọn theo đề xuất.
- Tổng 499 mục; 11/24 nhóm hoàn thành. Tiếp theo D12 Nghiên cứu.

## 2026-12-05 — Đặc tả chi tiết 11 cải tiến
- Thêm [IMP-2026-12-05-Improvements.md](01-Gameplay/IMP-2026-12-05-Improvements.md): luồng, bảng số đề xuất, giao diện, ngoại lệ, dữ liệu và kiểm thử cho từng cải tiến.
- Các con số (giá thợ, Tinh hoa Tiến hóa, chi phí/xác suất sách kỹ năng, phần thưởng thả rồng, bảng trần rồng, chuỗi 10 nhiệm vụ, công thức ký ức nguyên tố, lịch nhắc liên kết) là đề xuất, chốt ở D24.
- Không đổi lựa chọn hay số ID.

## 2026-12-05 — Cải tiến thiết kế (người dùng duyệt cả 11 đề xuất)
- Sửa 14 ID thành "Tùy chỉnh": D01.02, D02.18, D03.25, D04.11, D04.14, D05.18, D05.20, D06.01, D06.02, D08.43, D08.44, D09.17, D10.23, D11.25. Không thêm ID, tổng vẫn 496.
- F2P: thợ thứ ba qua chuỗi nhiệm vụ đầu; slot bố cục thêm tạm khóa tới D14; nguồn F2P bảo đảm cho lượt tiến hóa và sách kỹ năng, giới hạn mua trong shop.
- Gameplay: thả rồng về tự nhiên; trần cứng số rồng theo nhà chính, trứng chờ kho khi đầy; nông trại thứ hai (nhà chính 10) và mỏ vàng thứ hai (18); chuỗi "Hành trình đầu tiên".
- Gọn hơn: máy chủ chỉ lưu no/năng lượng/sức khỏe; ký ức nguyên tố 50%; nhắc liên kết nhẹ và chọn bản giữ khi liên kết trùng dữ liệu.
- Các con số mới (24 giờ, cấp 3, 30 ngày, 8–10 nhiệm vụ, giới hạn mua) là đề xuất, chốt ở D24.

## 2026-12-05 — Đồng bộ văn bản đặc tả với quyết định mới
- Viết lại các đoạn diễn giải cũ còn trái D01/D09/D10/D11 trong D04, D05, D06, D07. Không đổi lựa chọn nào; sổ truy vết giữ nguyên ID và nội dung lịch sử.
- D05: bỏ tầng chỉ số "liên kết thủ lĩnh", điều kiện "liên kết tối thiểu" khi đổi đại diện và nhóm đồng hành theo cấp/thiên phú thủ lĩnh (D01.18–35); mục kỹ năng theo D10 (Lv5, vật phẩm chung, một loadout, không EXP/preset kỹ năng).
- D06: bỏ đoạn bond thủ lĩnh–rồng và nút vuốt ve riêng (D01.18–20).
- D07: bỏ "nguyên tố ẩn" trong mô tả di truyền (D09.08).
- D04: ghi ngoại lệ một công trình mỗi loại cho 7 công trình kinh tế (D11).
- Người dùng chốt: D05.31 đổi rồng đại diện chỉ cần cooldown, không điều kiện khác; D06.41 bỏ hẳn dự báo (khớp D11.47), D06.44 cảnh báo không dựa dự báo. Không tăng tổng số quyết định.

## 2026-12-05 — Hoàn tất đồng bộ đến D11.47
- Thêm 179 quyết định: D01.06–50 + 1 lựa chọn thiết kế độc lập (46), D08.18–50 (33), D09 (50), D10 (50). Tổng 496 mục, 10 nhóm hoàn thành; D11 47/50.
- Đặc tả thủ lĩnh thuần hình ảnh, không bond/buff; EXP chỉ nhiệm vụ/thành tựu. Tiến hóa một job active, đóng băng sinh học, không tăng tốc. Nguyên tố chỉ bổ trợ rồng; không nguyên tố ẩn hoặc ảnh hưởng phi chiến đấu. Kỹ năng Lv5, chỉ vật phẩm, không EXP/rarity, một loadout ô chung, kiến trúc đơn giản.
- Master GDD, sổ truy vết và ghi chú ưu tiên thay diễn giải cũ. Phần mới tái dựng từ tóm tắt quyết định, không phải nguyên văn; chưa khôi phục mọi mô phỏng gốc.
- Chỉ tài liệu; không code, schema, backend, build/deploy. Chưa chạy kiểm thử game.

## 2026-12-05 — Đồng bộ từng phần D11
- Thêm đặc tả D11.01–47 và sổ truy vết 47 ID; tổng GitHub 317 ID. D11.48–50 chưa chọn.
- D11.36 F theo ý người dùng, D11.37–39: nhập toàn bộ vượt sức chứa, sức chứa là ngưỡng bảo vệ tuyệt đối; không kho phụ/giữ rồng, phần vượt có nguy cơ bị cướp. D11.45 không chuyển đổi trực tiếp, D11.46 cân bằng theo phiên bản, D11.47 HUD đơn giản.
- D01/D08/D09/D10 mở rộng chưa đồng bộ trong đợt này. Các checkpoint lịch sử giữ nguyên. Không cập nhật code, schema, backend, build hoặc deploy; kiểm thử là đề xuất.

## 2026-12-04 — Đặc tả mở rộng
- Giữ checkpoint lịch sử 267 quyết định (PR #240), bổ sung D08.15 E, D08.16 E, D08.17 A: tổng 270.
- D01–D08 có tài liệu gameplay riêng với luồng, luật, UI, dữ liệu logic, ngoại lệ và test đề xuất; D08.18 chưa chọn.
- Thêm MASTER_GDD, sổ truy vết, phụ lục mô phỏng. Các mockup là tái dựng minh họa; chưa đầy đủ toàn bộ mô phỏng cũ.
- Tôn trọng lựa chọn sửa D08.11 D và D08.13 A; D08.17 A ưu tiên khi rà soát các nội dung kỹ năng cũ.
- Chỉ thay tài liệu, không đổi gameplay, schema, backend, build hoặc deploy.

## Cập nhật P1

D10 dùng chi phí sách cố định và hai mẫu ô thủ công. D23 nhận phần schema H02, xử lý thao tác đảo theo mục và tách định danh phục vụ xóa tài khoản. LiveOps ưu tiên lịch tự động. [Luật hiện hành](../CURRENT.md)

## 2026-12-07 — GAMEDATA_SCHEMA_V2
Canonical research/breeding aliases, 47 mapped/5 blocked, 112 errors vi/en draft, 12 hybrid candidates experiment, 210 form content gates, schema + adapter + validator. Không đổi giá, odds, phase, production, chưa DB cutover/runtime. [Đặc tả](00-Product/GAMEDATA-SCHEMA-V2.md).

## 2026-12-07 — SYSTEM_REVIEW_V2
312 asset phase/bindings, offline plan & validator; 25 daily reward/41 craft/27 academy candidate tables, market/chat/shop/expedition/CDN/support, budget sensitivity. [Đặc tả](00-Product/SYSTEM-REVIEW-V2.md). No production or gameplay activation.
