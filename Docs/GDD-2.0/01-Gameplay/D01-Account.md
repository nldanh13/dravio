# D01 — Tài khoản và thủ lĩnh

**Đặc tả gameplay | 2026-12-05 | 50/50 câu và 1 lựa chọn thiết kế độc lập.** D01.01–05 từ checkpoint; phần mở rộng tái dựng từ tóm tắt quyết định hội thoại, không phải chép nguyên văn. Quy tắc mới nhất ưu tiên; con số ngoài quyết định, UI và dữ liệu kỹ thuật ghi đề xuất. **Đặc tả chi tiết và số liệu:** [D01-Account-Detail.md](D01-Account-Detail.md).

## 1. Tài khoản và phiên (01–05)
Bắt đầu khách online, UID và tiến trình do máy chủ quản lý. Không lưu chơi offline; chỉ tiếp tục các tác vụ hợp lệ khi đăng xuất. Liên kết bắt buộc trước PvP, liên minh, giao thương; thưởng liên kết một lần, không đổi UID/mất tiến trình. Một tài khoản một phiên thiết bị hoạt động theo định hướng dự án; cơ chế chuyển phiên D23 cần đặc tả. Hồ sơ có danh tính người chơi và thủ lĩnh. D01.04–05 là quyết định lịch sử: phần năng lực, thiên phú, trang bị RPG và sức mạnh thủ lĩnh bị thay bởi D01.26–40. Không thêm chỉ số sức mạnh riêng hoặc tính kinh tế như sức mạnh độc lập.

**Cải tiến 2026-12-05 — nhắc liên kết và xung đột dữ liệu (D01.02):**
- Nhắc liên kết lần đầu sau khoảng 24 giờ chơi hoặc khi nhà chính đạt cấp 3, tùy mốc nào đến trước. Nhắc là thẻ nhỏ không chặn thao tác, tối đa một lần mỗi ngày, có nút "Để sau 7 ngày". Không nhắc giữa trận, lúc đang ấp/tiến hóa hoặc ngay khi vừa mở game.
- Liên kết vào tài khoản đã có dữ liệu: không gộp. Hiện hai bản cạnh nhau (tên thủ lĩnh, cấp nhà chính, số rồng, lần chơi cuối) để người chơi chọn bản giữ, xác nhận hai bước. Bản không chọn được lưu ẩn 30 ngày để khôi phục nếu chọn nhầm, rồi mới xóa. Con số 24 giờ, cấp 3 và 30 ngày là đề xuất cân chỉnh.

Chi tiết: [Cải tiến 2026-12-05 §11](IMP-2026-12-05-Improvements.md).

## 2. Hình tượng và hiện diện (06–20)
Thủ lĩnh là người mang huyết thống rồng trong cốt truyện nhưng hình thể hoàn toàn người. Hai mẫu nam/nữ cố định, không lợi thế giới tính; mặt/tóc/da/mắt/trang phục mặc định không tùy chỉnh ngoài mỹ phẩm đã chốt. Có một hình ảnh đại diện, tự đi dạo và tương tác xã hội với rồng theo ngữ cảnh. Người chơi điều khiển toàn bộ vương quốc, không cần đưa thủ lĩnh đến công trình để thao tác. Thủ lĩnh không cần ăn, ngủ, năng lượng hoặc HP, không là mục tiêu, không chắn đường, không bị hiệu ứng thù địch; hình ảnh cưỡi không khiến rồng mất quyền bị nhắm mục tiêu.

D01.18–20: giao lưu thủ lĩnh–rồng tự động, thuần giải trí; không có nút vuốt ve riêng, bond, EXP, tâm trạng, chỉ số hay thưởng tài nguyên. Thay phần bond và tương tác thủ lĩnh cũ ở D06.18–20/35–36; chăm sóc rồng thủ công và quan hệ giữa các rồng vẫn tồn tại. Khi tất cả rồng viễn chinh mất khả năng chiến đấu thì đội tự trở về ngay, bao gồm hình ảnh thủ lĩnh nếu có; không mặc định tức thời cho thu hồi thường.

## 3. Tiến trình thủ lĩnh (21–27)
Cấp và EXP độc lập nhà chính/rồng. Trần cấp chung theo phiên bản, có thể mở rộng, giữ cấp; không tự tăng cấp khi mở trần. EXP chỉ từ nhiệm vụ/thành tựu cấu hình; xây, chiến đấu, sinh sản, tiến hóa, khai thác, idle, vuốt ve không trực tiếp cho EXP thủ lĩnh, nhưng có thể tiến triển nhiệm vụ. Tại trần không tích lũy dư; vẫn nhận phần thưởng khác. Đường EXP cấu hình theo phiên bản và ngân sách nhiệm vụ, không cá nhân hóa bí mật. Số cấp và đường cong chưa chốt. Không thuộc tính sức mạnh, không tăng sức chứa chỉ huy theo cấp.

## 4. Điều khiển và viễn chinh (28–35)
Một đội viễn chinh chiến đấu/tài khoản, tối đa 5 rồng. Độc lập nhiệm vụ kinh tế/phòng thủ/thám sát/vận chuyển; D11 tối đa 5 chuyến khai thác. Không phó tướng/đội chiến đấu thứ hai. Người chơi điều khiển trực tiếp cả nhóm, từng cá thể, mục tiêu, đội hình và nhóm chiến thuật; rồng tự thực thi di chuyển/đòn cơ bản, kỹ năng chủ động theo lệnh hoặc cấu hình auto hợp lệ, thụ động/kích hoạt theo điều kiện. Không kỹ năng, cây kỹ năng, điểm chỉ huy, buff hay sát thương riêng thủ lĩnh. Lệnh tay ưu tiên, auto không tự tiêu vật phẩm hoặc mở nhiệm vụ chưa được cấp quyền. Đội viễn chinh có thể chọn nhiệm vụ tiếp theo nếu trạng thái/vị trí hợp lệ; không bắt buộc về sau mỗi chiến thắng, không tự săn vô hạn khi đăng xuất. Toàn đội mất khả năng chiến đấu thì về ngay.

## 5. Mỹ phẩm cưỡi rồng (36–40)
Rồng đi viễn chinh bình thường dù thủ lĩnh không theo. Chỉ khi trang bị đặc biệt được **mang** mới hiện thủ lĩnh cưỡi rồng, không phải chỉ sở hữu. Chọn rồng theo lựa chọn người chơi và tương thích hình thái/kích thước/tuổi/trạng thái; nếu không có rồng hợp lệ, viễn chinh bình thường. Hai ô mỹ phẩm độc lập: cưỡi rồng và VFX kỹ năng. Không set bonus, cấp, EXP, nâng cấp, tiến hóa hoặc tăng tốc/sát thương/chỉ số. VFX có thể dùng khi không cưỡi. Đề xuất rồng cưỡi là thành viên trong tối đa 5, không tạo đơn vị chiến đấu thứ sáu. Giữ tín hiệu kỹ năng thực tế, không che mục tiêu; giảm hiệu ứng trên thiết bị yếu. Tên/nguồn mỹ phẩm D19.

## 6. Danh hiệu và hồ sơ (41–47)
Danh hiệu mở từ tiến trình, rồng, gen, tiến hóa, chiến đấu, khám phá, sưu tập, liên minh và sự kiện; không buff. Mở khóa tự động, dùng ngay, nhận thưởng tài nguyên/vật phẩm một lần riêng hoặc hàng loạt; tràn theo hộp thư, hạn thư cần chốt. Không cấp EXP thủ lĩnh trực tiếp ngoài nhiệm vụ/thành tựu. Sở hữu vĩnh viễn, có thể chọn tối đa một danh hiệu hiển thị hoặc ẩn. Hồ sơ tối giản tên, avatar, mẫu, cấp/EXP, danh hiệu, hai ô mỹ phẩm; thành tựu riêng. Mở qua avatar (vị trí góc trái là đề xuất).

## 7. Kiến trúc và kiểm thử (48–50)
Server giữ UID/phiên, hồ sơ, cấp, sở hữu, trang bị mỹ phẩm, danh hiệu và nhận thưởng; log giao dịch/mốc có ý nghĩa, không log từng frame/đi dạo. Unity hiển thị mô hình/VFX theo camera, LOD/cull/pool, cấu hình thiết bị. Không engine chiến đấu thủ lĩnh hay microservice riêng. Đề xuất dữ liệu player_profiles, player_sessions, leader_profiles/progression, cosmetic_item_definitions, leader_equipment_slots, title_definitions, player_titles, reward_claims; tái dùng schema hiện hữu. Seoul miễn phí; không phát sinh chi phí.

Kiểm thử đề xuất: liên kết giữ UID; thưởng một lần; không HP/bond/buff; 5 rồng và một đội chiến đấu; không trang bị vẫn đi viễn chinh; mang mỹ phẩm chỉ đổi hình ảnh; EXP chỉ nhiệm vụ/thành tựu, cap không dư; hai ô độc lập; danh hiệu không hết hạn; reconnect không nhân bản thưởng; LOD không đổi gameplay.

## 8. Truy vết
|ID|Chọn|Nội dung|
|---|---|---|
|D01.01|A|Khách online, ID/save máy chủ, liên kết sau.|
|D01.02|Tùy chỉnh|Bắt buộc liên kết trước PvP/liên minh/giao thương, thưởng liên kết một lần. Nhắc liên kết nhẹ sau ngày chơi đầu; liên kết vào tài khoản đã có dữ liệu thì người chơi chọn bản giữ. Cập nhật Cải tiến 2026-12-05, thay E.|
|D01.03|D|Hồ sơ thủ lĩnh: tên, vương quốc, huy hiệu, danh hiệu, thành tựu, avatar, UID ổn định.|
|D01.04|Tùy chỉnh|Sức mạnh gồm rồng, công trình, công nghệ, năng lực thủ lĩnh; không tính kinh tế riêng.|
|D01.05|E|Thủ lĩnh có EXP/cấp độ, thiên phú, trang bị/di vật, chuyên môn.|
|D01.06|D|Thủ lĩnh người mang huyết thống rồng theo cốt truyện, không có quyền kiểm soát tuyệt đối.|
|D01.07|A|Hình thể hoàn toàn con người; không sừng, vảy, đuôi, cánh, mắt rồng, biến hình.|
|D01.08|B|Hai mẫu nam/nữ cố định, không khác sức mạnh.|
|D01.09|A|Ngoại hình cố định theo mẫu: mặt, tóc, da, mắt.|
|D01.10|A|Trang phục mặc định cố định; ngoại lệ mỹ phẩm D01.37.|
|D01.11|E|Hiện diện thích ứng, một thủ lĩnh, quản lý từ xa; không cần hiện diện để ra lệnh.|
|D01.12|E|Điều khiển theo ngữ cảnh, tự idle, chọn điểm đến; người chơi quản lý trực tiếp.|
|D01.13|D|Vai trò chỉ huy/hỗ trợ, không trực tiếp gây sát thương; D01.31–37 thay phần buff/chỉ huy trung gian bằng hiện diện hình ảnh.|
|D01.14|A|Không là mục tiêu chiến đấu, không HP, không hiệu ứng thù địch, không chắn đường; rồng cưỡi vẫn là mục tiêu.|
|D01.15|A|Khi tất cả đội viễn chinh mất khả năng chiến đấu, tự trở về ngay; không mất cá thể vĩnh viễn.|
|D01.16|A|Không có nhu cầu sinh học thủ lĩnh.|
|D01.17|D|Hành vi tự chủ theo ngữ cảnh, đi dạo, tương tác hình ảnh với đảo/rồng.|
|D01.18|C|Tương tác xã hội thủ lĩnh–rồng tự động, không nút tương tác riêng.|
|D01.19|A|Không hệ thống liên kết tình cảm riêng thủ lĩnh–rồng.|
|D01.20|A|Tương tác chỉ giải trí, không EXP, tâm trạng, chỉ số, tài nguyên.|
|D01.21|A|Cấp thủ lĩnh và EXP độc lập cấp nhà chính/rồng.|
|D01.22|E|Trần cấp toàn game theo phiên bản, có thể mở rộng, giữ cấp hiện tại.|
|D01.23|C|EXP thủ lĩnh chỉ từ nhiệm vụ/thành tựu được cấu hình; hành động khác chỉ có thể tiến triển nhiệm vụ.|
|D01.24|E|Đường EXP thích ứng theo tiến trình và ngân sách nhiệm vụ chung, cấu hình phiên bản.|
|D01.25|A|Không tích lũy EXP dư khi đạt trần; phần thưởng khác vẫn nhận.|
|D01.26|A|Không thuộc tính sức mạnh riêng thủ lĩnh.|
|D01.27|A|Năng lực điều phối cố định, không tăng theo cấp; người chơi trực tiếp điều khiển.|
|D01.28|B|Tối đa 5 rồng trong một đội viễn chinh chiến đấu.|
|D01.29|F|Một đội viễn chinh chiến đấu mỗi tài khoản; nhiệm vụ kinh tế/phòng thủ/thám sát/vận chuyển độc lập; không bắt buộc thủ lĩnh theo D01.37.|
|D01.30|E|Viễn chinh liên tiếp nhiều nhiệm vụ hợp lệ, không bắt buộc về sau thắng; toàn đội mất khả năng chiến đấu thì về ngay.|
|D01.31|A|Chỉ lệnh cơ bản, không kỹ năng/cây kỹ năng/điểm/buff riêng thủ lĩnh; người chơi điều khiển.|
|D01.32|E|Người chơi trực tiếp điều khiển cả nhóm/cá thể/mục tiêu/đội hình/chiến thuật; rồng tự thực thi.|
|D01.33|E|Điều khiển nhóm, cá thể, nhóm chiến thuật và nhiệm vụ theo ngữ cảnh.|
|D01.34|E|Chiến đấu bán tự động: AI thực thi di chuyển/đánh cơ bản, người chơi mục tiêu/đội hình/kỹ năng; không engine thủ lĩnh.|
|D01.35|Tùy chỉnh|Trận đấu tự chạy theo đội hình và chiến thuật đặt trước; không lệnh tay trong trận, không tự tiêu vật phẩm hay mở chuyến ngoài quyền. Định hướng 2026-12-06 (DIR.01), thay E.|
|D01.36|E|Chọn rồng cưỡi thích ứng theo lựa chọn, tương thích hình thái/kích thước/tuổi/trạng thái; chỉ khi có trang bị đặc biệt đang mang.|
|D01.37|E|Thủ lĩnh cưỡi rồng và hiệu ứng kỹ năng chỉ mỹ phẩm, không tăng sức mạnh/tốc độ/chỉ số; viễn chinh không cần thủ lĩnh.|
|D01.38|B|Hai ô mỹ phẩm: cưỡi rồng và hiệu ứng kỹ năng.|
|D01.39|A|Hai ô độc lập, không set bonus; VFX có thể dùng không cưỡi.|
|D01.40|A|Mỹ phẩm không cấp, EXP, nâng cấp, tiến hóa.|
|D01.41|E|Danh hiệu đa tầng theo tiến trình, rồng, gen, tiến hóa, chiến đấu, khám phá, sưu tập, liên minh, sự kiện; người chơi chọn hiển thị.|
|D01.42|C|Danh hiệu có thưởng một lần tài nguyên/vật phẩm; EXP thủ lĩnh chỉ nhiệm vụ/thành tựu.|
|D01.43|E|Tự mở khóa danh hiệu dùng ngay; nhận thưởng riêng/lô, tràn theo hộp thư, một lần.|
|D01.44|A|Tối đa một danh hiệu hiển thị, có thể ẩn; sở hữu nhiều.|
|D01.45|A|Sở hữu vĩnh viễn, không hết hạn hay giữ hạng để duy trì.|
|D01.46|A|Hồ sơ tối giản: tên/avatar/mẫu/cấp/EXP/danh hiệu/hai ô mỹ phẩm; thành tựu riêng.|
|D01.47|A|Truy cập hồ sơ qua avatar; không cần chọn mô hình hay công trình.|
|D01.48|E|Lưu trạng thái hiện tại, sở hữu, mốc ý nghĩa, tổng hợp và log kỹ thuật/cache; không log từng frame/tương tác nhỏ.|
|D01.49|E|Hiển thị thích ứng thiết bị/camera/tải/ngữ cảnh/cài đặt, LOD/culling/pool; giữ tín hiệu gameplay.|
|D01.50|E|Kiến trúc dùng chung module, server thẩm quyền, event/cache/sync, Unity hiển thị; không engine chiến đấu riêng thủ lĩnh.|
|D01-LEADER-DESIGN|E|Lựa chọn độc lập: thiết kế thủ lĩnh thông minh đa tầng; các quyết định D01.26–40 giới hạn vai trò cuối cùng là hình ảnh đại diện.|
