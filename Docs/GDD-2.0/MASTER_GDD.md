# Wings to Light — Game Design Document 2.0 (baseline 24/24 nhóm)

**2026-12-05:** giữ 547 quyết định có sẵn trên main; bổ sung 603 quyết định theo ủy quyền, tổng 1.150 mục. Baseline thiết kế thử nghiệm, chưa triển khai hoặc kiểm thử runtime.

## 0. Định hướng 2026-12-06 (ưu tiên cao nhất)
Người dùng chốt 8 định hướng, thắng mọi đặc tả khác khi mâu thuẫn. Chi tiết: [DIR-2026-12-06-Direction.md](00-Product/DIR-2026-12-06-Direction.md).
- **Chiến đấu:** server tính trọn trận trong một lần gọi từ đội hình và chiến thuật đặt trước; client phát lại, không lệnh tay trong trận.
- **PvP:** giữ luật cướp phần vượt ngưỡng bảo vệ (D14).
- **Phiên chơi:** 5–10 phút, 2–4 lần mỗi ngày.
- **Bản phát hành đầu:** P0 + P1, thêm chuỗi PvE đơn giản quanh đảo; P2–P4 tắt bằng cờ.
- **Nhịp dài hạn:** nhà chính 25 sau khoảng 6 tháng (sàn thời gian nâng khoảng 180 ngày).
- **Nguyên tố:** tối đa 3 mỗi rồng (1 chủ đạo, 2 phụ).
- **Kiếm tiền:** quyết định sau; bản đầu không bán bằng tiền thật.
- **Máy chủ:** Supabase miễn phí đến alpha; từ beta được dùng gói Pro khoảng 25 USD/tháng có spend cap.
- **Vòng 2:** mỗi cấp công trình 2 bậc, thời gian gắn với nhà chính (thợ luôn có việc); giá nhà chính cuối game gắn với thu nhập (giảm tài nguyên dư); kim cương chỉ xong ngay khi còn ≤ 48 giờ; Tháp Thử thách PvE lặp có trần 5 trận thưởng/ngày.

## 1. Tầm nhìn sản phẩm
Wings to Light là game chiến thuật nuôi rồng, xây dựng hòn đảo và phát triển vương quốc trên quần đảo chung. Người chơi trực tiếp điều khiển vương quốc; thủ lĩnh là hình ảnh đại diện, bắt đầu từ đảo hoang với trứng cổ; Rồng Mộc dẫn dắt vòng lặp đầu tiên. Hòn đảo mang cảm giác sinh sống, chăm sóc và phát triển lâu dài. Thế giới bên ngoài có khám phá, chiến đấu, liên minh, giao thương. Rồng là cá thể có danh tính, sinh học, gen, huyết thống, tiến hóa và vai trò, không phải quân tiêu hao.

### Trụ cột đã ghi nhận
1. Xây dựng tự do trong lưới mở dần, không tường/rào phòng thủ, cảnh quan 3D stylized gọn gàng.
2. Phát triển rồng đa chiều, không đồng nhất rarity, tuổi, cấp độ, tiến hóa và sức mạnh.
3. Nuôi dưỡng dài hạn, không chết do tuổi/đói/bệnh; tự chăm sóc và tiến trình khi không đăng nhập.
4. Lai tạo chiến lược nhiều thế hệ, giữ phả hệ, huyết thống, ngân sách tiềm năng; sinh sản hợp lệ luôn tạo một trứng.
5. Tiến hóa phân nhánh, bảo toàn thành quả, thông thường 100%, đặc biệt có xác suất và bảo hộ; kích thước và kỹ năng không tự đổi.
6. Android online bắt buộc, tối ưu thiết bị yếu, tất cả rồng có mặt trên đảo tồn tại trong 3D. Máy chủ có thẩm quyền; client xử lý hình ảnh.

## 2. Vòng lặp người chơi
~~~mermaid
flowchart LR
 A[Khởi đầu / đăng nhập] --> B[Quản lý đảo và tài nguyên]
 B --> C[Chăm sóc / phát triển rồng]
 C --> D[Xây / nghiên cứu / chuyên môn]
 D --> E[Lai tạo / ấp / tiến hóa]
 E --> C
 C --> F[Khám phá / chiến đấu]
 F --> B
 F --> G[Liên minh / giao thương]
 G --> B
~~~
D01–D24 có đặc tả baseline. Chiến đấu/liên minh/giao thương theo D13–17, có cờ tính năng và gate.

### Vòng lặp ngắn
Đăng nhập, nhận trạng thái tiến trình từ máy chủ, kiểm tra tài nguyên và nhu cầu, thu hoạch, chăm sóc, giao nhiệm vụ, xây/nâng, xem hàng chờ. Thao tác quan trọng có giá/điều kiện và xác nhận. Người chơi có thể rời game, tiến trình hợp lệ vẫn chạy có giới hạn; không chơi khi mất internet.

### Vòng lặp dài
Nâng nhà chính → mở rộng đất/sức chứa → phát triển đội rồng, nghiên cứu và khả năng lai → tạo các chuyên môn/nhánh tiến hóa khác nhau → khám phá, chiến đấu và phát triển huyết thống. D01–D24 đã cụ thể hóa phạm vi luật gameplay; PvP, thưởng và mùa giải theo D13/14/20, chỉ mở sau gate.

## 3. Bản đồ hệ thống
| Hệ thống | Đầu vào / phụ thuộc | Kết quả / ràng buộc |
|---|---|---|
| D01 Tài khoản | Kết nối/phiên | UID, hồ sơ; thủ lĩnh mỹ phẩm, một đội chiến đấu tối đa 5 rồng |
| D02 Tân thủ | Khách online | Một Rồng Mộc, nông trại đầu miễn phí, cấp 2 sau cho ăn |
| D03 Đảo | Nhà chính/tài nguyên/sở hữu | 32–64 lưới, 5 bố cục, 24h đổi |
| D04 Công trình | Đất, tài nguyên, thợ | Nâng cấp, sản xuất, chuyên môn; 5 thợ tối đa |
| D05 Rồng | Loài/gen/tuổi/EXP | Cá thể, vai trò, trang bị/kỹ năng riêng |
| D06 Sinh học | Thức ăn, thời gian, nhiệm vụ | Trạng thái sống và tăng trưởng; không chết |
| D07 Di truyền | Hai bố mẹ hợp lệ, tài nguyên | Một trứng, phả hệ, gen; ấp/kho |
| D08 Tiến hóa | Nhánh tương thích, điều kiện, tài nguyên | Hình thái/năng lực, bảo hộ, giữ kích thước/kỹ năng |
| D09 Nguyên tố | Cá thể/gen/tiến hóa | 9 loại, tối đa 3/rồng; chỉ bổ trợ chiến đấu của rồng |
| D10 Kỹ năng | Sở hữu/điều kiện/vật phẩm | Tối đa Lv5, không EXP/rarity, một loadout, ô chung |
| D11 Kinh tế | Sản xuất, khai thác, kho, giao dịch | Sáu tài nguyên, 5 loại công trình sản xuất (thêm farm/mỏ vàng thứ hai theo tiến trình), 2 kho, tối đa 5 chuyến; ngưỡng bảo vệ tuyệt đối, tích trữ vượt ngưỡng |
| D12 Nghiên cứu | Nhà chính/Học viện/tài nguyên | 5 thời đại, 4 nhánh, 2 slot; DAG, mỗi slot đặt trước 1 |
| D13 Chiến đấu | Snapshot đội, chỉ số, lệnh | PvE/PvP server authoritative, không mất rồng |
| D14 Phòng thủ | Layout, rồng, kho | Raid snapshot, loot chỉ phần vượt, khiên, 5 layout F2P |
| D15 Bản đồ | Vùng/điểm/đội | Chuyến đi và khai thác timestamp, 5 gather, 1 combat |
| D16 Liên minh | Thành viên/role | Trợ giúp giới hạn, dự án/boss, không bắt buộc |
| D17 Giao thương | Người mua/bán, số dư | Transfer nguyên tử, không tạo tài nguyên; hợp đồng lai |
| D18 Island Skin | Entitlement/asset | Chỉ hình ảnh, giữ lưới/collision |
| D19 Vật phẩm | Catalog/loot/recipe | Inventory/gear, pity hữu hạn, không loot box trả tiền |
| D20 Tiến trình | Event đã commit | Quest/codex/title/mùa, claim một lần |
| D21 UI | Read model và receipt | HUD gọn, panel ngữ cảnh, accessibility |
| D22 Audio | Event hình ảnh/gameplay | Mixer/pool/cue, không ảnh hưởng kết quả |
| D23 Máy chủ | Auth/config/ledger/job | Modular monolith, session, RLS, idempotency |
| D24 Cân bằng | Dữ liệu mô phỏng/playtest | Baseline, P0–P4, release gates |

## 4. Hệ thống tiến trình và cân bằng
Phân biệt tuổi (4 giai đoạn), cấp độ (EXP), độ hiếm (7 bậc), nguyên tố (9 loại nền), tiềm năng (gen có ngân sách), tiến hóa (hình thái/năng lực), kỹ năng (hệ riêng) và trang bị (không hiện 3D). Không chuyển EXP/trang bị từ bố mẹ sang con. Không mặc định tăng rarity qua mỗi lần lai/tiến hóa. Sức mạnh tổng gồm rồng, công trình, công nghệ; thủ lĩnh không có sức mạnh riêng (D01.26–37), không thêm kinh tế độc lập. Đồ trang trí và ngoại hình nguyên tố nhà chính không cộng chỉ số. Không đếm trùng công nghệ, gen, đột biến hoặc lợi ích hình thái.

Thông số đã chốt gồm lưới 32/40/48/56/64, mở nhà chính 5/10/18/25, trần nhà chính 25, footprint nhà chính 5×5 và đường 1×1, 3% ô chướng ngại, respawn 12–48h, 5 bố cục miễn phí, 2 đầu và 3 mở theo nhà chính 10/18/25 (D14.35) và cooldown 24h, 5 thợ (2 miễn phí, 1 qua chuỗi nhiệm vụ đầu, 2 kim cương), một rồng hỗ trợ mỗi dự án, hoàn 50% khi hủy xây sau bắt đầu, trứng đầu 7 giây, chu kỳ ngày đêm 120 phút, một thức ăn chung, một trứng mỗi lần sinh sản hợp lệ. Hệ số chi phí/XP/thời lượng/cap rồng/xác suất mới trong D24 là baseline thử nghiệm, không phải số live đã kiểm chứng; danh mục chi tiết theo backlog.

## 5. UI/UX và hình ảnh — định hướng và đề xuất
Landscape, camera hướng cố định, pan/pinch, HUD tối giản. Quản lý trực tiếp từ đảo và bảng tập trung; thông tin theo ngữ cảnh/zoom, cảnh báo gom nhóm. UI đề xuất: màn hình tài khoản, tân thủ, xây dựng/bố cục, thợ/hàng chờ, hồ sơ rồng, chăm sóc, phả hệ/dự báo, trung tâm lai/ấp, cây tiến hóa và preview. Các sơ đồ/mô phỏng giúp hiểu thao tác; không coi chúng là tài sản cuối hoặc kích thước pixel chính thức.

Phong cách 3D stylized, gọn như bố cục game chiến thuật di động, không cho rồng tiến hóa lớn hơn chỉ vì tiến hóa. Mọi cá thể có mặt tồn tại trong scene; LOD/culling, chia sẻ rig/material, animation theo chất lượng. Ưu tiên ngày/đêm và sóng biển; không thêm weather nặng ngoài phạm vi được duyệt.

## 6. Kiến trúc kỹ thuật — nguyên tắc đã chốt và đề xuất
Client Godot 4 là client duy nhất ([ADR 0014](../adr/0014-client-godot-4-standard.md)). Máy chủ quản lý quyền sở hữu, tài nguyên, kết quả RNG, tiến trình, xác thực session và giao dịch; không cho client tự quyết định kết quả. Tính thời gian dựa timestamp và sự kiện, không mô phỏng tất cả rồng mỗi frame. Client hiển thị trạng thái, animation, ánh sáng, camera, preview. Đề xuất giao dịch nguyên tử, idempotency key, khóa phiên bản công thức, cache có hiệu lực khi dữ liệu nguồn đổi, không lộ gen ẩn; cần kiểm thử tải và thiết kế schema chính thức D23. Môi trường Seoul: gói miễn phí đến alpha, Pro từ beta (DIR.08); chi phí khác phải duyệt. Chiến đấu tính trọn một lần gọi (DIR.01).

## 6a. Tuân thủ pháp luật theo khu vực — GEN-REGION-COMPLIANCE (đã chốt)
Luật từng nước được thiết kế **riêng thành mô-đun tuân thủ theo khu vực**: nước nào yêu cầu gì thì bật hoặc bổ sung tính năng cho khu vực đó. Lõi gameplay D01–D24 thiết kế cho bản toàn cầu và **không phụ thuộc luật của một nước**.
- **Hồ sơ khu vực** (đề xuất): máy chủ gán mỗi tài khoản một hồ sơ (ví dụ `global`, `vn`, `kr`) theo quốc gia cửa hàng/khai báo; hồ sơ là cấu hình phiên bản, không phải nhánh code.
- **Cờ tính năng theo hồ sơ**: tắt hoặc thay thế các tính năng bị hạn chế (ví dụ trao đổi vật phẩm giữa người chơi), bật tính năng bắt buộc (xác minh tuổi, giới hạn giờ chơi trẻ vị thành niên, cảnh báo định kỳ, trang công bố xác suất).
- **Ràng buộc thiết kế cho các nhóm sau:** mọi tính năng có thể bị luật hạn chế (D07.45 lai giữa người chơi, D16 hỗ trợ liên minh, D17 giao thương, vật phẩm ngẫu nhiên D19) phải là **mô-đun tắt được** mà vòng chơi chính vẫn trọn vẹn; mỗi tính năng như vậy ghi rõ phương án thay thế khi bị tắt.
- Danh sách yêu cầu từng nước xem [Nghiên cứu tham khảo](Research/RESEARCH_2026-12-05.md); cần luật sư xác nhận trước khi phát hành ở từng khu vực. Chi tiết kỹ thuật ở D23.

## 7. Phụ thuộc và các quyết định ưu tiên
- D01.18–20: thủ lĩnh tự giao lưu rồng, thuần hình ảnh, không bond/EXP/tâm trạng/buff. Thay D06.18–20/35–36 về thủ lĩnh; quan hệ giữa rồng vẫn tồn tại.
- D01.23: EXP thủ lĩnh chỉ nhiệm vụ/thành tựu, không thưởng trực tiếp từ tiến hóa D08.46 hoặc hành động khác. Cấp thủ lĩnh độc lập, không thuộc tính sức mạnh, kỹ năng hoặc năng lực chỉ huy theo cấp.
- D01.26–40: người chơi trực tiếp điều khiển; một đội chiến đấu tối đa 5 rồng, không cần thủ lĩnh. Cưỡi rồng chỉ khi trang bị mỹ phẩm đặc biệt đang mang, VFX/cưỡi không buff, hai ô độc lập. Thay diễn giải chỉ huy, thiên phú, buff và RPG cũ; thủ lĩnh giúp xây chỉ là hình ảnh.
- D08.13 A: kích thước không đổi do tiến hóa; tuổi độc lập. D08.17 A và D10.25: giữ skill ID/cấp/pity, không tự học/nâng/đổi, chỉ khóa dùng tạm khi hình thái không phù hợp. D08.28–32: dừng nhiệm vụ, đóng băng sinh học không catchup, hủy hoàn 50%, không tăng tốc, một job active/tài khoản.
- D09.08: không nguyên tố ẩn; gen ẩn phi nguyên tố vẫn hợp lệ. D09.05: tối đa 3 (1 chủ đạo, 2 phụ; DIR.06). D09.31–35: không ảnh hưởng môi trường/sản xuất/xây dựng/khám phá/sinh học. D09.40: nguyên tố bổ trợ rồng trong chiến đấu, không định nghĩa hoặc khóa học/dùng kỹ năng. D09.36–39 lịch sử phải đọc theo luật mới. D09.17 bản cải tiến: mất nguyên tố lưu ký ức 50% thành thạo, nhận lại đúng loại khôi phục ký ức, không mất skill.
- D10.12 F: chỉ nâng kỹ năng bằng vật phẩm tăng cấp chung, không EXP kỹ năng. D10.11 trần Lv5; D10.22 không chức năng/nhánh mới khi nâng; D10.42 không rarity kỹ năng (rarity rồng vẫn 7 bậc). Học 100% hợp lệ, nâng có xác suất/bảo hộ hữu hạn; kế thừa Lv1.
- D10.26–30: thao tác trang bị thủ công, miễn phí, chỉ tại vương quốc, một loadout và ô chung, không tự gợi ý/đổi. D10.31 không mana/điểm kích hoạt, sinh học vẫn D06. D10.50 kiến trúc đơn giản, logic từng skill và tái dùng engine hiệu ứng.
- D06.14/16/23: tâm trạng, tính cách, quan hệ giữa rồng chỉ hành vi; không buff sức mạnh/sản lượng. D02.09 ngoại lệ rồng non hỗ trợ xây đầu tiên; thủ lĩnh đại diện hình ảnh.
- D07.24 sinh sản 100% khác D08.08 tiến hóa đặc biệt có xác suất. D05.27 di chuyển hình thái cần thống nhất D15; không buộc mọi rồng bay.
- D11.36–39: kho là ngưỡng bảo vệ tuyệt đối, không trần số dư thu hoạch/khai thác; không kho phụ hoặc giữ đội hình khi về. D11.42–43: đặt trước không tăng bảo vệ, giữ job thiếu và khôi phục. D11.45 không chuyển đổi trực tiếp, D11.47 HUD chỉ sáu số dư.

## 7b. Cải tiến 2026-12-05 (người dùng duyệt)
Mục tiêu: logic, tối ưu, không gây khó chịu. Tóm tắt trong từng đặc tả (đánh dấu "Cải tiến 2026-12-05"); **đặc tả chi tiết (luồng, bảng số đề xuất, UI, ngoại lệ, kiểm thử) ở [IMP-2026-12-05-Improvements.md](01-Gameplay/IMP-2026-12-05-Improvements.md)**.
- F2P công bằng: thợ thứ ba mở bằng chuỗi nhiệm vụ đầu (D04.14); 3 slot bố cục thêm mở miễn phí theo nhà chính (D14.35 giải quyết D03.25); lượt tiến hóa thêm có nguồn F2P định kỳ và giới hạn mua mỗi rồng (D08.43–44); sách kỹ năng có nguồn F2P ngày/tuần, shop giới hạn mỗi ngày (D10.23).
- Lỗ hổng: thả rồng về tự nhiên, giữ codex/phả hệ (D05.18); ROSTER_V1: trần hoạt động 4–40, sở hữu 12–1.000, khu bảo tồn; active đầy vẫn ấp nếu còn owned slot (D05.20); nông trại/mỏ vàng thứ hai (D11.25); chuỗi gợi ý "Hành trình đầu tiên" (D02.18).
- Giảm độ nặng: máy chủ chỉ lưu no/năng lượng/sức khỏe, tâm trạng do client suy ra (D06.01–02); ký ức nguyên tố 50% khi mất (D09.17); nhắc liên kết nhẹ và chọn bản giữ khi trùng dữ liệu (D01.02).

## 7a. D11 — Quy tắc kinh tế ưu tiên (50/50)
Xem [D11-Economy.md](01-Gameplay/D11-Economy.md). Chỉ sáu tài nguyên; một công trình sản xuất mỗi loại trừ kim cương (thêm nông trại thứ hai ở nhà chính 10, mỏ vàng thứ hai ở 18), hai kho. Sản xuất có đệm nội bộ hữu hạn, thu hoạch thủ công không trần kho chính; khai thác tối đa năm chuyến, trở về tự động nhập toàn bộ và giải phóng đội. Kho chính là ngưỡng bảo vệ tuyệt đối, không phải trần số dư; phần vượt có nguy cơ bị cướp theo D11.40, không kho phụ. Kim cương không bị cướp. Đặt trước không tăng ngưỡng bảo vệ; giữ nhiệm vụ thiếu chi phí và khôi phục theo quyền. Không chuyển đổi trực tiếp tài nguyên, cân bằng qua phiên bản, HUD chỉ sáu số dư. Các lựa chọn này ưu tiên hơn diễn giải tràn kho cũ trong D02/D04. Số liệu baseline D24; D11.48–50 đã chốt.

D11.48 D: lịch sử chỉ sự kiện lớn (bị cướp, hoàn trả, mua kim cương). D11.49 D: chỉ thông báo bị cướp và đệm đầy, tối đa một thông báo đẩy mỗi ngày, tắt được. D11.50 A: kiến trúc đơn giản, một bảng số dư và một sổ giao dịch.

## 7c. D12 — Nghiên cứu (50/50)
Một Học viện, 5 thời đại theo nhà chính, 4 nhánh (kinh tế, rồng, chiến đấu, khám phá); tối đa 2 slot, slot thứ 2 mở qua tiến trình, không bán. Số nút/cấp linh hoạt, điều kiện đa tầng theo công nghệ, liên kết chéo không chu trình, không loại trừ vĩnh viễn. Chi phí cấu hình chung theo thời đại/cấp/chức năng/giá trị, không bắt buộc kim cương; giữ tăng tốc D12.05, không phân công rồng, nâng Học viện không gián đoạn nghiên cứu đang chạy, không gợi ý tự động. D12.18–47: tối đa 48 giờ/cấp, độc lập thợ xây, đặt trước 1 nút/slot, slot 2 ở Kinh tế thời đại III, thưởng thời đại là trang trí, giảm thời gian thời đại cũ, trần theo từng loại chỉ số, cây liên minh riêng, máy chủ tính lười theo giờ máy chủ, chiến đấu không ảnh hưởng nghiên cứu, không công nghệ ẩn. D12.48–50 theo ủy quyền: config version, baseline nhà chính 1/5/10/18/25, Học viện 3×3 từ nhà chính 3, slot 2 qua nút Kinh tế III, mỗi slot đặt trước một nút; thời gian gốc tối đa 48h; danh mục và thông số thử nghiệm D12/D24. [Đặc tả](01-Gameplay/D12-Research.md).

## 8. Thiết kế hoàn chỉnh theo phạm vi quyết định và ưu tiên bottom-up
D12.48–50 và D13–D24 đã có đặc tả theo ủy quyền; giữ nguyên 47 lựa chọn nghiên cứu mới nhất trên main. Các domain dùng chung account/session, condition/effect, ledger/reservation, job/event, ownership/reward và version config. Trước hết triển khai nền dữ liệu và bất biến, sau đó cơ chế đơn lẻ, rồi kết nối các hệ thống; không làm toàn bộ feature song song.

- D14.35 giải quyết D03.25: slot 3–5 mở bằng tiến trình miễn phí; active layout đủ công trình, draft có thể cất tạm. Raid chỉ snapshot, không phá nhà thật hoặc giảm ngưỡng bảo vệ.
- D13–15 tách rồng đi xa/đang làm việc, một đội combat tối đa 5 và tối đa 5 chuyến khai thác; rồng đi xa vẫn tính active cap và owned count. Di chuyển theo hình thái, có phương tiện NPC khi vượt biển; nguyên tố không buff phi chiến đấu.
- D16–17 xã hội/giao thương không bắt buộc lõi; trade tài nguyên là transfer thực, không chuyển đổi với hệ thống. Hợp đồng lai giữ sở hữu bố mẹ, cả hai xác nhận, một trứng; tắt được theo vùng.
- D18–22 skin/mỹ phẩm chỉ visual, gear không hiện 3D, UI tối giản, không dự báo kinh tế/gợi ý skill/tech tự động; âm thanh không quyết định gameplay. Thông báo nghiên cứu hoàn thành opt-in riêng D12.24, không đổi giới hạn thông báo kinh tế D11.49.
- D23–24: kiến trúc logic, API, schema, baseline số, backlog theo phụ thuộc, kiểm thử, release gates. Giữ Supabase Seoul; gói miễn phí đến alpha, Pro khoảng 25 USD/tháng từ beta (DIR.08); không phát hành tự động. PvP/market/realtime giữ tắt đến khi có kiểm thử bảo mật, tải, công bằng và pháp lý phù hợp.

## 9. Việc cần làm sau GDD
Rà soát code client và schema thật so với đặc tả, tạo migration/test trên môi trường an toàn; dựng simulator nguồn/sink, stat, time-to-unlock và test thiết bị thấp; bổ sung catalog nội dung/gen/skill/asset cụ thể theo từng milestone. Tài liệu chưa chứng minh performance, pháp lý hoặc cân bằng live. Xem [D24](01-Gameplay/D24-Balance.md) và [D23](03-Tech/D23-Server.md).
