# Wings to Light — GDD 2.0 | Checkpoint 2026-12-04

**Trạng thái: bản thiết kế đang xây dựng, chưa phải GDD phát hành.**
267 quyết định đã chốt theo sổ theo dõi hội thoại: D01–D07 hoàn thành (253), D08.01–D08.14 (14). D08.15 đang chờ lựa chọn. 7/24 nhóm hoàn thành (29,17% theo nhóm, không phải theo tổng số câu). Bản này là bản tóm lược khôi phục từ nội dung hội thoại hiện có, không phải bản chép nguyên văn toàn bộ câu hỏi cũ. Các số liệu ví dụ, tên nhánh, hệ số, ngưỡng, biểu đồ minh họa không được coi là đã duyệt. Các lựa chọn mới nhất thay thế lựa chọn cũ. Chưa đối chiếu đầy đủ với mã nguồn, chưa triển khai hay kiểm thử.

## Định hướng chung (GDD 1.0, nền tảng; GDD 2.0 ưu tiên khi có xung đột)
- Game chiến thuật nuôi rồng, xây đảo, khám phá quần đảo chung, giao thương và liên minh. Thủ lĩnh vương quốc, khởi đầu trên đảo hoang với trứng cổ. Đảo nhà yên bình, thế giới bên ngoài có phiêu lưu và chiến đấu.
- Rồng là trung tâm của kinh tế, chiến đấu, hỗ trợ, khám phá; chiến đấu bán tự động với điều khiển mục tiêu, kỹ năng, rút lui; không mất rồng/công trình vĩnh viễn do chiến đấu. Công trình tự phục hồi sau trận, mất tài nguyên có giới hạn, có kho an toàn và khiên.
- Unity Android, landscape, camera cố định hướng, pan/pinch, HUD tối giản; phong cách 3D stylized nhỏ gọn; ưu tiên ngày/đêm và sóng biển, tối ưu thiết bị yếu. Kích thước vật lý tile chờ kiểm thử Android.
- Không có chế độ chơi mất mạng; bắt buộc online. Khi không đăng nhập, máy chủ vẫn xử lý tiến trình hợp lệ theo timestamp, giới hạn tài nguyên. Một phiên hoạt động mỗi tài khoản; xác minh thiết bị, quản lý thu hồi phiên.
- 9 nguyên tố thiết kế từ đầu, mở dần: Lửa, Nước, Mộc, Đất, Gió, Sét, Băng, Ánh sáng, Bóng tối. Tài nguyên vàng, thức ăn, gỗ, đá, tinh thể nguyên tố; kim cương premium. Island Skin thay hình dạng cảnh quan nhưng giữ vùng xây và đường, có thể có thuộc tính; cân bằng, không bắt buộc trả tiền.
- Tiến trình online theo giai đoạn: tài khoản/save/xây/nuôi → PvE, PvP bất đồng bộ → bản đồ chung, viễn chinh → liên minh/giao thương/PvP thời gian thực; kiểm thử mỗi giai đoạn. APK Android thủ công sau khi đạt tiêu chí và được duyệt, không tự động build hoặc phát sinh phí. Supabase Seoul hiện là định hướng môi trường miễn phí; không tạo môi trường trả phí nếu chưa duyệt. Định hướng này không xác nhận tình trạng dịch vụ hiện tại.

## D01 — Tài khoản (5/5)
| ID | Chọn | Quyết định |
|---|---|---|
|D01.01|A|Khách online, ID/save máy chủ, liên kết sau.|
|D01.02|E|Bắt buộc liên kết tài khoản trước PvP/liên minh/giao thương, thưởng liên kết một lần/tài khoản.|
|D01.03|D|Hồ sơ thủ lĩnh: tên, vương quốc, huy hiệu, danh hiệu, thành tựu, avatar, UID ổn định.|
|D01.04|Tùy chỉnh|Sức mạnh gồm rồng, công trình, công nghệ, năng lực thủ lĩnh; không tính kinh tế riêng.|
|D01.05|E|Thủ lĩnh có EXP/cấp độ, thiên phú, trang bị/di vật, chuyên môn.|

## D02 — Tân thủ (18/18)
| ID | Chọn | Quyết định |
|---|---|---|
|D02.01|Tùy chỉnh|Thuyền đưa thủ lĩnh tới đảo hoang, tìm thấy trứng cổ.|
|D02.02|C|Rồng đầu tiên hướng dẫn sau khi nở; trước đó chỉ gợi ý trực quan.|
|D02.03|A|Rồng đầu tiên cố định là Rồng Mộc.|
|D02.04|B|Mang trứng về tổ rồng có sẵn để ấp.|
|D02.05|Tùy chỉnh|Trứng đầu tiên ấp 7 giây, ngoại lệ tân thủ.|
|D02.06|D|Rồng dẫn thủ lĩnh khám phá/xây dựng, không bắt buộc đặt tên/vuốt ve/cho ăn ngay.|
|D02.07|A|Công trình đầu tiên là nông trại.|
|D02.08|A|Vị trí xây đầu tiên hướng dẫn cố định, sau đó di chuyển được.|
|D02.09|D|Thủ lĩnh và Rồng Mộc xây nông trại đầu tiên.|
|D02.10|A|Nông trại đầu tiên miễn phí.|
|D02.11|A|Xây đầu tiên tức thời.|
|D02.12|A|Nông trại tự sản xuất, không cần rồng/gieo hạt; có giới hạn, tiếp tục khi không đăng nhập.|
|D02.13|E|Thu hoạch riêng và hàng loạt; xử lý tràn kho cần chi tiết hóa.|
|D02.14|B|Cho rồng ăn sau lần thu hoạch đầu.|
|D02.15|E|Cho ăn thủ công và tự động.|
|D02.16|B|Lần cho ăn đầu tăng cấp 1→2, không đổi tuổi sinh học.|
|D02.17|E|Kết thúc hướng dẫn bắt buộc sau đó, tự do phát triển.|
|D02.18|A|Hoàn toàn tự do, nhiệm vụ tùy chọn vẫn có.|

## D03 — Hòn đảo (30/30)
| ID | Chọn | Quyết định |
|---|---|---|
|D03.01|D|Trung tâm phẳng, xung quanh thiên nhiên/bãi biển/cây/đá/thác.|
|D03.02|A|Vùng xây chung, không chia khu bắt buộc.|
|D03.03|E|Mở rộng bằng cấp nhà chính và tài nguyên.|
|D03.04|A|Mở rộng đối xứng bốn phía, giữ tọa độ tâm.|
|D03.05|B|32×32 ban đầu, tối đa 64×64.|
|D03.06|B|Bốn lần mở rộng: 32,40,48,56,64 ô mỗi chiều; thêm 4 ô mỗi phía/lần.|
|D03.07|E|Mốc cấp nhà chính, chốt tại D04.03.|
|D03.08|E|Chướng ngại ban đầu và tái xuất hiện có kiểm soát.|
|D03.09|B|Chướng ngại chiếm tối đa 3% diện tích lưới (làm tròn xuống).|
|D03.10|D|Tái xuất hiện ngẫu nhiên 12–48h ở ô trống hợp lệ, theo giới hạn.|
|D03.11|Tùy chỉnh|Chọn vật cản rồi bấm Dọn dẹp.|
|D03.12|E|Thời gian dọn theo kích thước, số giây chưa chốt.|
|D03.13|B|Tốn vàng, nhận tài nguyên tương ứng.|
|D03.14|D|Dọn đồng thời không giới hạn, không dùng thợ xây.|
|D03.15|E|Tìm đường ưu tiên đường lát, không bắt buộc.|
|D03.16|Tùy chỉnh|Đường 1×1, tự do hình dạng/chiều rộng/dài trong vùng hợp lệ.|
|D03.17|B|Kéo tay để lát đường.|
|D03.18|E|Vật liệu đường theo nhà chính/nguyên tố/skin.|
|D03.19|B|Chi phí vàng mỗi ô.|
|D03.20|E|Di chuyển/thu hồi đường để tái sử dụng, không mua lại.|
|D03.21|A|Không tường/rào phòng thủ; dùng rồng và công trình.|
|D03.22|D|Di chuyển trực tiếp và chế độ chỉnh sửa toàn đảo.|
|D03.23|D|Tạm cất công trình riêng/toàn bộ khi bố trí lại; giữ cấp và tiến trình.|
|D03.24|Tùy chỉnh|Tối đa 5 bố cục lưu, 2 miễn phí, 1 hoạt động, dùng chung tài sản.|
|D03.25|B|3 slot bố cục thêm mở bằng kim cương.|
|D03.26|D|Cooldown đổi bố cục 24h.|
|D03.27|A|Trang trí chỉ thẩm mỹ.|
|D03.28|E|Trang trí từ vàng/kim cương/cấp nhà chính/nhiệm vụ/thành tựu/sự kiện/khám phá.|
|D03.29|A|Không giới hạn số trang trí riêng, vẫn chịu diện tích/sở hữu/hiệu suất.|
|D03.30|D|Cảnh quan ngoài vùng xây chỉ đổi qua Island Skin, giữ diện tích/bố cục.|

## D04 — Công trình (50/50)
| ID | Chọn | Quyết định |
|---|---|---|
|D04.01|E|Kiến trúc tiến triển theo thời đại và nguyên tố.|
|D04.02|C|Nhà chính tối đa cấp 25.|
|D04.03|D|Mở rộng đảo ở cấp 5,10,18,25.|
|D04.04|E|Nhà chính footprint cố định 5×5, kiến trúc thay đổi.|
|D04.05|E|Biến đổi nhỏ mỗi cấp, lớn theo thời đại, tùy biến nguyên tố.|
|D04.06|E|Ngoại hình nguyên tố nhà chính qua nghiên cứu/skin/sự kiện/thành tựu, không phụ thuộc rồng đại diện; thay C.|
|D04.07|A|Ngoại hình nguyên tố nhà chính chỉ thẩm mỹ, khác Island Skin.|
|D04.08|E|Nhóm công trình quản lý, kinh tế, rồng, nghiên cứu, phòng thủ, khám phá, xã hội/giao thương, chế tạo, trang trí; danh sách cụ thể chưa chốt.|
|D04.09|E|Footprint theo chức năng và ngoại lệ, cố định khi nâng cấp; chỉ nhà chính 5×5 và đường 1×1 đã chốt.|
|D04.10|E|Giới hạn cấp theo loại và không vượt nhà chính.|
|D04.11|E|Số lượng theo cấp nhà chính, đường/trang trí ngoại lệ.|
|D04.12|E|Thủ lĩnh chỉ huy/thiên phú, thợ xây thực hiện, rồng hỗ trợ.|
|D04.13|B|Tối đa 5 thợ xây.|
|D04.14|B|2 miễn phí, 3 mở bằng kim cương.|
|D04.15|B|Nhà thợ xây dùng chung.|
|D04.16|E|Nhà thợ xây không có cấp; hiệu suất qua công nghệ/thiên phú/rồng.|
|D04.17|D|Tự do phân bổ cả 5 thợ vào cùng hoặc nhiều dự án.|
|D04.18|C|Hiệu suất biên giảm dần khi thêm thợ.|
|D04.19|D|Tự do điều chuyển; rút hết thì tạm dừng, giữ tiến trình; có thợ thì tiếp tục khi không đăng nhập.|
|D04.20|E|Hỗ trợ rồng thủ công/tự động.|
|D04.21|A|Tối đa 1 rồng mỗi dự án.|
|D04.22|B|Tiêu năng lượng theo thời gian; hết năng lượng rồng dừng, thợ tiếp tục.|
|D04.23|E|Luân chuyển rồng thủ công/tự động, nghỉ khi mệt.|
|D04.24|B|Nâng nhà chính cần tài nguyên, công trình tiên quyết, thợ rảnh; không trực tiếp yêu cầu cấp rồng/nghiên cứu.|
|D04.25|E|Nâng công trình thường cần tài nguyên/nhà chính/thợ; loại đặc biệt có tiên quyết riêng.|
|D04.26|B|Công trình hoạt động đầy đủ ở cấp cũ trong lúc nâng.|
|D04.27|B|Hủy xây/nâng hoàn 50%, giữ cấp cũ; tạm dừng giữ tiến trình.|
|D04.28|E|Tăng tốc bằng vật phẩm/kim cương, ngưỡng hoàn thành miễn phí.|
|D04.29|E|Ngưỡng miễn phí tăng theo cấp nhà chính.|
|D04.30|A|Không phá hủy công trình chức năng; cất tạm để bố trí, ngoại lệ đường/trang trí.|
|D04.31|E|Chuyên môn hóa phân nhánh/nguyên tố chức năng/nghiên cứu.|
|D04.32|E|Đổi chuyên môn có tài nguyên và thời gian.|
|D04.33|B|Chuyên môn cũ hoạt động đến khi chuyển xong.|
|D04.34|E|Hàng chờ xây chung, tăng sức chứa bằng nghiên cứu.|
|D04.35|D|Giữ chỗ tài nguyên khi xếp hàng, trừ khi bắt đầu; hủy trước bắt đầu giải phóng toàn bộ, sau bắt đầu hoàn 50%.|
|D04.36|E|Gán thợ thủ công/tự động cho hàng chờ.|
|D04.37|E|Người chơi đặt ưu tiên công việc.|
|D04.38|E|Hỗ trợ liên minh theo công nghệ liên minh.|
|D04.39|E|Chọn cấp mục tiêu, xếp nâng tuần tự và kiểm tra tiên quyết/tài nguyên/sức chứa.|
|D04.40|E|Chi phí/thời gian kết hợp công thức theo nhóm/thời đại và cân chỉnh mốc.|
|D04.41|E|Sức mạnh công trình theo cấp/loại/chuyên môn; không đếm trùng công nghệ, ngoại hình không sức mạnh.|
|D04.42|E|Kết hợp công trình chuyên dụng và đa chức năng.|
|D04.43|E|Không giới hạn tổng cố định; theo từng loại/đất/kiểm thử.|
|D04.44|E|Mở công trình thường theo nhà chính, chuyên biệt theo công nghệ/nhiệm vụ/bản thiết kế.|
|D04.45|E|Vị trí ảnh hưởng theo chức năng; sản xuất/kho thường không, phòng thủ/hỗ trợ có phạm vi.|
|D04.46|E|Hiệu ứng chồng lấp theo loại, giới hạn/giảm dần/mạnh nhất; khác loại tương thích.|
|D04.47|E|Tương tác trực tiếp, quản lý tập trung, lọc, đề xuất.|
|D04.48|E|Hiển thị thông minh theo zoom/độ quan trọng/tùy chỉnh.|
|D04.49|E|Thông báo thông minh tùy chỉnh và gom nhóm.|
|D04.50|E|Ngoại hình theo cấp/thời đại/chuyên môn; footprint cố định, mô-đun/LOD ưu tiên.|

## D05 — Rồng (50/50)
| ID | Chọn | Quyết định |
|---|---|---|
|D05.01|E|Nhiều họ rồng và hệ sinh thái; họ, loài, nguyên tố độc lập.|
|D05.02|E|Danh tính cá thể gồm họ/loài/nguyên tố/độ hiếm/vai trò/tính cách/tuổi/chuyên môn.|
|D05.03|E|7 độ hiếm: Common, Uncommon, Rare, Epic, Legendary, Mythic, Primordial.|
|D05.04|E|Độ hiếm ảnh hưởng tiềm năng/năng lực đặc biệt, không quyết định tuyệt đối sức mạnh.|
|D05.05|E|Độ hiếm thay đổi qua tiến hóa/di truyền/điều kiện đặc biệt, có trần loài và ngoại lệ hiếm.|
|D05.06|E|Số nguyên tố linh hoạt theo loài/gen/tiến hóa, chưa chốt trần.|
|D05.07|E|Tương thích từng nguyên tố độc lập; cao nhất là nguyên tố chủ đạo.|
|D05.08|E|Tương thích từ bẩm sinh/huấn luyện/môi trường/tiến hóa.|
|D05.09|E|Trần cấp cá thể theo tiềm năng/gen/độ hiếm/tiến hóa.|
|D05.10|E|EXP từ chăm sóc, chiến đấu, huấn luyện, khám phá, xây dựng, sản xuất, tương tác; hiệu suất theo vai trò.|
|D05.11|E|Chỉ số đa tầng: chiến đấu, sinh học, nguyên tố, kinh tế/hỗ trợ, gen, liên kết thủ lĩnh.|
|D05.12|E|Tăng trưởng tự động, di truyền, hoạt động, điểm phát triển phân bổ.|
|D05.13|E|Reset điểm phân bổ thủ công lần đầu miễn phí, sau dùng tài nguyên/vật phẩm/kim cương; không mất tiến trình khác.|
|D05.14|E|Thiên hướng bẩm sinh + chuyên môn linh hoạt, một vai trò chính và vai trò phụ.|
|D05.15|E|Một nhiệm vụ chủ động mỗi lúc, hiệu ứng thụ động đủ điều kiện.|
|D05.16|E|Hành vi tự chủ khi rảnh theo sinh học/tính cách/môi trường/xã hội.|
|D05.17|E|Có thể từ chối/tạm dừng nhiệm vụ theo điều kiện; D06.16 giới hạn tính cách chỉ tác động hành vi.|
|D05.18|E|Giới hạn sở hữu theo nơi ở/tiến trình, phân biệt sở hữu/hoạt động/hiển thị.|
|D05.19|F tùy chỉnh|Tất cả rồng đang ở đảo được hiện 3D, không giảm số theo thiết bị; rồng đi xa không hiện; dùng LOD/culling.|
|D05.20|E|Sức chứa đảo theo nhà chính/diện tích/nơi ở/loài/kích thước.|
|D05.21|E|Kích thước theo loài/gen/tuổi; lớn không đồng nghĩa mạnh; D08.13 loại bỏ thay đổi kích thước do tiến hóa.|
|D05.22|E|Phân biệt kích thước sinh học và tỷ lệ hiển thị theo bối cảnh, không đổi lợi thế gameplay.|
|D05.23|E|3D stylized nhất quán, non dễ thương, trưởng thành mạnh mẽ, tiến hóa ấn tượng.|
|D05.24|E|Ngoại hình đa dạng qua màu/hoa văn/bộ phận/gen/đột biến/tiến hóa, dùng chung rig tương thích.|
|D05.25|E|Đa số đực/cái, ngoại lệ sinh sản giả tưởng theo loài/cá thể.|
|D05.26|E|Khác biệt giới theo loài/ngoại hình/sinh học/hành vi; không giới nào mạnh mặc định.|
|D05.27|E|Di chuyển theo hình thái/nguyên tố/tiến hóa; nhiều phương thức, cần hòa giải với bay bản đồ.|
|D05.28|E|Tự chủ và điều khiển linh hoạt: gọi, theo, chỉ vị trí, chế độ trực tiếp.|
|D05.29|E|Một rồng đại diện chính và nhóm đồng hành mở rộng theo cấp/thiên phú thủ lĩnh.|
|D05.30|E|Rồng đại diện có lợi ích hồ sơ/liên kết/EXP/phối hợp.|
|D05.31|E|Đổi đại diện có liên kết tối thiểu/cooldown, giữ tiến trình cũ.|
|D05.32|E|Trang bị đa dạng theo giải phẫu và vai trò.|
|D05.33|E|Yêu cầu trang bị theo loài/cấp/nguyên tố/vai trò/kích thước/tiến hóa/tương thích.|
|D05.34|E|Cường hóa, nâng độ hiếm, khảm, chuyên môn trang bị.|
|D05.35|E|Cường hóa cơ bản luôn thành công; nâng cao có thể thất bại, bảo hộ/tích lũy.|
|D05.36|A|Không độ bền, không sửa chữa định kỳ.|
|D05.37|E|Chuyển trang bị theo loại, giữ tiến trình cường hóa/khảm, kiểm tra điều kiện.|
|D05.38|A|Trang bị không hiện trên mô hình 3D, chỉ chỉ số/giao diện.|
|D05.39|E|Preset trang bị thông minh theo chuyên môn.|
|D05.40|E|Đổi preset thủ công/tự động có thiết lập; một bộ hoạt động, một vật phẩm không dùng trùng.|
|D05.41|E|Kỹ năng bẩm sinh/loài/nguyên tố/huấn luyện/gen/tiến hóa/liên kết.|
|D05.42|E|Phân biệt kỹ năng đã học/đang kích hoạt, giới hạn theo chuyên môn/nhiệm vụ/tiến hóa.|
|D05.43|E|Phát triển kỹ năng qua cấp/EXP sử dụng/thành thạo/tài nguyên/huấn luyện/tiến hóa.|
|D05.44|E|Trần kỹ năng theo độ hiếm/gen/cấp/tiến hóa/tiềm năng.|
|D05.45|E|Tiến hóa kỹ năng phân nhánh, hợp nhất tương thích.|
|D05.46|E|Bảo tồn linh hoạt sau tiến hóa/hợp nhất; nhánh đặc biệt có quy tắc riêng.|
|D05.47|E|Bộ kỹ năng tùy chỉnh thông minh thủ công/tự động, có thể đồng bộ preset trang bị.|
|D05.48|E|Danh hiệu đa dạng, một số có lợi ích; thay A.|
|D05.49|E|Lịch sử mốc quan trọng, thống kê tổng hợp, phả hệ/ký ức có giới hạn.|
|D05.50|E|Hồ sơ rồng thông minh đa tầng, tổng quan/chi tiết/nhiệm vụ/đề xuất.|

## D06 — Sinh học (50/50)
| ID | Chọn | Quyết định |
|---|---|---|
|D06.01|E|Sinh học thông minh đa tầng, tự chăm sóc, tối ưu máy chủ.|
|D06.02|E|Nhu cầu chung và riêng theo loài/nguyên tố/tuổi/gen/tính cách.|
|D06.03|E|Tiêu hao thích ứng theo thời gian/hoạt động/loài/tuổi/kích thước/gen/môi trường; tính cách chỉ hành vi theo D06.16.|
|D06.04|A|Một tài nguyên thức ăn chung cho mọi rồng, không phân loại thức ăn.|
|D06.05|E|Cho ăn tự động theo ngưỡng, thủ công riêng/hàng loạt, dự trữ tối thiểu, hoạt động khi không đăng nhập nếu đủ tài nguyên.|
|D06.06|E|Đói phân tầng, giảm hiệu quả/tâm trạng/sức khỏe, có thể từ chối, bảo tồn khi đói nặng; không chết đói.|
|D06.07|E|Ngủ thích ứng theo ngày đêm/năng lượng/tuổi/loài/môi trường/nhiệm vụ.|
|D06.08|E|Nghỉ ở nơi phù hợp, ưu tiên habitat, không công trình ngủ riêng.|
|D06.09|E|Đánh thức thủ công/tự động lúc khẩn cấp, phản ứng theo trạng thái.|
|D06.10|E|Năng lượng thích ứng, tiêu hao/hồi phục theo loài/gen/cấp/tuổi/huấn luyện/tiến hóa/sức khỏe/nghỉ.|
|D06.11|B|Sức khỏe sinh học và HP chiến đấu độc lập, không tác động trực tiếp.|
|D06.12|A|Không bệnh/nhiễm trùng/bệnh di truyền, không thuốc bệnh.|
|D06.13|E|Hồi phục sức khỏe tự nhiên qua thức ăn/ngủ/nghỉ/môi trường, kể cả không đăng nhập.|
|D06.14|B|Tâm trạng chỉ ảnh hưởng ngoại hình/hành vi, không tác động trực tiếp chỉ số/công việc/chiến đấu.|
|D06.15|E|Tính cách đa tầng bẩm sinh/gen/loài/nuôi dưỡng/trải nghiệm.|
|D06.16|B|Tính cách chỉ tác động hành vi tự chủ, không chỉ số hoặc hạn chế vai trò.|
|D06.17|E|Tính cách phát triển tự nhiên, giữ nền bẩm sinh, không ảnh hưởng sức mạnh.|
|D06.18|E|Liên kết thủ lĩnh qua thời gian/chăm sóc/tương tác/trải nghiệm/mốc.|
|D06.19|E|Liên kết ảnh hưởng tương tác/phối hợp/kỹ năng liên kết/mở khóa đặc biệt, sức mạnh giới hạn.|
|D06.20|E|Không giảm liên kết do không đăng nhập; tương tác tiêu cực có thể giảm nhẹ, có mốc bảo vệ/hồi phục.|
|D06.21|E|Tương tác xã hội thông minh: gia đình/bạn bè/chơi/giao tiếp/di chuyển/nghỉ.|
|D06.22|E|Quan hệ xã hội có ý nghĩa và giới hạn, tách phả hệ, không ghi từng tương tác.|
|D06.23|B|Quan hệ xã hội chỉ ảnh hưởng hành vi, không buff sức mạnh/sản xuất/kỹ năng chiến đấu.|
|D06.24|E|Thích ứng môi trường đa tầng, ảnh hưởng hành vi/nhu cầu/hồi phục/phát triển đặc biệt.|
|D06.25|E|Mọi rồng có thể sống môi trường khác nhau, thích ứng dần, giới hạn tiêu hao/hồi phục, không bệnh/chết.|
|D06.26|E|Già đi không chết; tuổi tiếp tục sau trưởng thành.|
|D06.27|E|Tuổi ảnh hưởng ngoại hình/kích thước/hành vi/nhu cầu/điều kiện sinh sản-tiến hóa; không mất cấp/kỹ năng/sức mạnh vì già.|
|D06.28|E|Tăng trưởng theo thời gian/loài/gen/dinh dưỡng/sức khỏe/môi trường, độc lập cấp độ.|
|D06.29|B|Đúng 4 giai đoạn: trứng, non, thiếu niên, trưởng thành; không giai đoạn già riêng.|
|D06.30|E|Thời gian tăng trưởng theo loài/gen/dinh dưỡng/sức khỏe/môi trường.|
|D06.31|E|Mở hoạt động theo tuổi; non hoạt động nhẹ, thiếu niên nhiều hơn, trưởng thành đủ điều kiện.|
|D06.32|E|Tăng tốc lớn lên có giới hạn qua chăm sóc/nghiên cứu/habitat/vật phẩm, không bỏ qua giai đoạn.|
|D06.33|E|Ngoại hình tăng trưởng liên tục về tỷ lệ/kích thước, tái sử dụng rig/material/LOD.|
|D06.34|E|Hồ sơ tăng trưởng thông minh: giai đoạn/tiến độ/ước tính/điều kiện.|
|D06.35|E|Tương tác trực tiếp cho ăn/vuốt ve/chơi/gọi/theo/giao tiếp/điều khiển/khám phá thích ứng.|
|D06.36|E|Chơi tự chủ thông minh, không bắt buộc, không tăng sức mạnh trực tiếp.|
|D06.37|E|Ưu tiên hành vi thông minh theo sinh học/nhiệm vụ/khẩn cấp/tính cách/môi trường.|
|D06.38|E|Phối hợp nhiệm vụ, giữ tiến trình, tự chăm sóc/tiếp tục/thay thế theo loại và thiết lập.|
|D06.39|E|Quản lý sinh học tập trung theo đàn/nhóm/habitat/cá thể, auto care, cảnh báo, ưu tiên.|
|D06.40|E|Phân bổ thức ăn khi thiếu theo đói/sức khỏe/tuổi/nhiệm vụ/ưu tiên người chơi.|
|D06.41|E|Dự báo tiêu hao/sản xuất/cạn kho/tăng trưởng và đề xuất.|
|D06.42|E|Sinh học tiếp tục khi không đăng nhập theo timestamp/sự kiện, bảo tồn khi thiếu thức ăn, không chết.|
|D06.43|E|Tự động hóa có quyền; chăm sóc/phối hợp nhiệm vụ, các quyết định quan trọng phải xác nhận.|
|D06.44|E|Cảnh báo đa tầng, gom nhóm theo mức độ/dự báo/tùy chỉnh.|
|D06.45|E|Trạng thái hiển thị theo ngữ cảnh, không thanh trạng thái liên tục khi khỏe.|
|D06.46|A|Không công trình hỗ trợ sinh học riêng (ngủ/chơi/hồi phục), dùng habitat/môi trường.|
|D06.47|E|Ngày đêm ảnh hưởng giới hạn hành vi/ngủ; thời tiết chủ yếu hình ảnh, không gián đoạn chiến đấu/sản xuất trực tiếp.|
|D06.48|C|Chu kỳ ngày đêm 120 phút, 12 chu kỳ/ngày thực.|
|D06.49|A|Đồng bộ ngày đêm toàn cầu theo giờ máy chủ, thiết bị tính hình ảnh.|
|D06.50|E|Máy chủ timestamp/sự kiện có thẩm quyền; Unity xử lý chuyển động/animation/ánh sáng, không mô phỏng server từng frame.|

## D07 — Di truyền, lai tạo và đột biến (50/50)
| ID | Chọn | Quyết định |
|---|---|---|
|D07.01|E|Di truyền thông minh đa tầng: Mendel, đa gen, tái tổ hợp, đột biến, huyết thống ở mức đơn giản hóa.|
|D07.02|E|Bộ gen mô-đun đa tầng: loài/cá thể/ẩn/đặc biệt.|
|D07.03|E|Số locus linh hoạt theo mô-đun; không chốt số 64.|
|D07.04|E|Biểu hiện đa cơ chế: trội/lặn/đồng trội/trội không hoàn toàn/đa gen/có điều kiện.|
|D07.05|E|Kế thừa cân bằng và tái tổ hợp từ hai bố mẹ ở locus tương thích, không truyền trực tiếp EXP/trang bị.|
|D07.06|E|Lai tạo tương thích đa tầng theo loài/họ/gen/điều kiện đặc biệt; tổ hợp hiếm có thể tạo giống lai mới; đã chốt bổ sung sau D07.50.|
|D07.07|E|Xác định chủng loài thông minh theo gen/bố mẹ/hình thái/giống lai được công nhận.|
|D07.08|E|Hình thái tương thích: body plan theo loài, biến thể bộ phận hợp lệ, dùng chung model.|
|D07.09|E|Ngoại hình đa tầng: màu chính/phụ/mắt/hoa văn/vảy/hiệu ứng, hiếm thẩm mỹ không đồng nghĩa sức mạnh.|
|D07.10|E|Nguyên tố đa tầng: chính/ẩn/tương thích/kích hoạt; chưa chốt nguyên tố lai mới.|
|D07.11|E|Độ hiếm theo nền loài/gen/huyết thống/tái tổ hợp/đột biến, không tự tăng qua mọi lần lai.|
|D07.12|E|Tiềm năng đa gen, không phải chỉ số hiện tại/EXP/trang bị; có mạnh/yếu.|
|D07.13|E|Giới hạn tiềm năng đa tầng theo loài/hiếm/gen/huyết thống/đột biến, trần toàn hệ thống.|
|D07.14|E tùy chỉnh|Ngân sách tiềm năng thích ứng đa tầng, phân bổ giữa nhóm năng lực, không vượt trội mọi mặt.|
|D07.15|E|Phân bổ ngân sách thích ứng theo loài/bố mẹ/tái tổ hợp/huyết thống/đột biến.|
|D07.16|E|Di truyền kỹ năng bẩm sinh/tiềm năng học/gen ẩn/huyết thống/tổ hợp đặc biệt, không trực tiếp cấp kỹ năng/thành thạo.|
|D07.17|E|Sinh học đa gen: lớn lên, hiệu quả thức ăn, ngủ, năng lượng, hồi phục, thích ứng; không truyền trạng thái hiện tại, không bệnh/chết.|
|D07.18|E|Tính cách di truyền thích ứng, chỉ hành vi, không sức mạnh/sản xuất.|
|D07.19|E|Giới tính thích ứng theo loài/gen, đa số đực/cái, ngoại lệ giả tưởng, không thiên lệch sức mạnh.|
|D07.20|E|Điều kiện sinh sản: trưởng thành/sức khỏe/năng lượng/dinh dưỡng/tương thích/hồi phục/loài, xác nhận thủ công.|
|D07.21|E|Giao diện lai tập trung, dùng tổ hiện có để ấp, không công trình lai riêng, máy chủ xác thực.|
|D07.22|E|Thời gian sinh sản thích ứng theo loài/hiếm/tương thích/sinh học/độ phức tạp, hiện trước, tiếp tục khi không đăng nhập.|
|D07.23|A|Mỗi lần sinh sản thành công đúng 1 trứng.|
|D07.24|A|Sinh sản hợp lệ hoàn thành thành công 100%, ngẫu nhiên ở đặc điểm con, không thất bại sinh sản.|
|D07.25|E|Chi phí lai theo loài/hiếm/cặp, thức ăn/vàng/vật phẩm đặc biệt; không bắt buộc kim cương, báo trước.|
|D07.26|E|Hồi phục thích ứng theo loài/gen/sinh học; không lai trước khi hồi phục, tiến trình khi không đăng nhập.|
|D07.27|A|Không giới hạn số lần sinh sản trọn đời; vẫn chịu cooldown/điều kiện/tài nguyên/sức chứa.|
|D07.28|E|Kiểm soát cận huyết đa tầng, cấm họ hàng gần, kiểm tra tương đồng di truyền xa; độ sâu chưa chốt, không bệnh/dị tật.|
|D07.29|E|Phả hệ mọi thế hệ qua ID bố mẹ, tải nhánh theo yêu cầu, tách quyền sở hữu.|
|D07.30|E|Huyết thống đa tầng tác động có kiểm soát đến lai/collection/tiềm năng/đột biến/nhánh đặc biệt, không cộng vô hạn.|
|D07.31|E|Huyết thống cổ có sẵn và do người chơi phát triển/đặt tên theo đặc điểm ổn định/thành tựu.|
|D07.32|E|Nhiều huyết thống chính/phụ/ẩn/tổ tiên, biểu hiện do genotype, không stack vô hạn.|
|D07.33|E|Ổn định huyết thống thích ứng theo chọn lọc/tái tổ hợp, có thể mạnh/ẩn/không truyền, không bảo đảm.|
|D07.34|E|Đột biến đa nguồn tại lai/growth/tiến hóa/sự kiện, không polling liên tục, không bệnh/chết.|
|D07.35|E|Đột biến phân tầng có kiểm soát: ngoại hình/hình thái/nguyên tố/sinh học/năng lực/kỹ năng/tiến hóa.|
|D07.36|E|Xác suất thích ứng theo loài/gen/huyết thống/nguồn/điều kiện, không reroll.|
|D07.37|E|Ngân sách đột biến thích ứng theo loài/tương thích/nhóm, nằm trong ngân sách gen, thẩm mỹ linh hoạt hơn.|
|D07.38|E|Di truyền đột biến tùy loại/nguồn/huyết thống/tương thích: biểu hiện/ẩn/không truyền.|
|D07.39|E|Kích hoạt qua nghiên cứu/vật phẩm/môi trường/huyết thống/tiến hóa; tác động nhưng không chọn chính xác kết quả.|
|D07.40|E|Bảo tồn đột biến lâu dài, biểu hiện có thể đổi; chuyển đổi tương thích có xác nhận, không mất vì đói/vắng mặt/chuyển sở hữu.|
|D07.41|E|Khám phá gen dần qua trưởng thành/nghiên cứu/phân tích; phân tích không đổi genome.|
|D07.42|E|Dự báo trước lai theo gen đã biết: loài/nguyên tố/hiếm/tiềm năng/huyết thống/đột biến; xác suất không bảo đảm.|
|D07.43|E|Đề xuất cặp lai đa mục tiêu, lọc cặp hợp lệ, xếp theo gen/huyết thống/nguyên tố/tiềm năng/đột biến/chi phí/thời gian; xác nhận thủ công.|
|D07.44|E|Hoạch định di truyền nhiều thế hệ, dự án/mục tiêu/lộ trình thích ứng theo kết quả thực, không mô phỏng vô hạn thế hệ chưa tồn tại.|
|D07.45|E|Lai giữa người chơi: nội bộ/bạn bè/liên minh/thị trường dịch vụ, bảo toàn sở hữu bố mẹ, thỏa thuận chủ trứng/phí và hai bên xác nhận.|
|D07.46|E|Ấp thích ứng theo loài/hiếm/gen/sinh học/nghiên cứu/tổ, tiến trình khi không đăng nhập, trứng tân thủ 7 giây.|
|D07.47|E|Năng lực ấp thích ứng theo cấp tổ/nghiên cứu/tiến trình, nhiều slot, hàng chờ/kho, không cần nhiều công trình ấp riêng.|
|D07.48|E|Kho trứng thích ứng theo tổ/nghiên cứu/tiến trình, phân loại, bảo tồn, hàng chờ/ưu tiên, không công trình kho riêng.|
|D07.49|E|Bảo quản thích ứng lâu dài, không hư do thời gian/vắng mặt, giữ gen, khóa bảo vệ, điều kiện riêng nhóm trứng đặc biệt; chi tiết chi phí/chế độ chưa chốt.|
|D07.50|E|Máy chủ xử lý gen/kết quả/sở hữu theo sự kiện, Unity hiển thị/mô phỏng tham khảo; cache, mô-đun, phả hệ theo yêu cầu.|

## D08 — Tiến hóa (14/50, đang thiết kế)
| ID | Chọn | Quyết định |
|---|---|---|
|D08.01|E|Tiến hóa thích ứng thông minh đa tầng: loài/gen/huyết thống/nguyên tố/chuyên môn/phát triển/điều kiện đặc biệt; độc lập cấp độ và tuổi.|
|D08.02|E|Cấp bậc thích ứng: giới hạn theo loài/gen/hiếm/huyết thống/đột biến/tiềm năng, ngoại lệ đặc biệt, không cùng trần cho mọi rồng.|
|D08.03|E|Cây tiến hóa nền theo loài, nhánh chuyên môn/nguyên tố/gen/huyết thống/đột biến; dùng cấu trúc chung mở khóa theo cá thể.|
|D08.04|E|Điều kiện theo nhánh: cấp/tuổi/gen/nguyên tố/huyết thống/kỹ năng/nghiên cứu/tài nguyên/đặc biệt, không phải mọi nhánh đều cần tất cả, người chơi xác nhận.|
|D08.05|E|Thời điểm mở khóa thích ứng theo loài/tuổi/gen/nhánh, cấp cao thường cần trưởng thành; không ép tiến hóa, có thể trì hoãn; không bỏ giai đoạn sinh học.|
|D08.06|E|Thời gian thích ứng theo cấp/loài/gen/hình thái/nguyên tố/nghiên cứu/đặc biệt; báo trước và timestamp máy chủ.|
|D08.07|E|Chi phí thích ứng vàng/thức ăn/tinh thể/vật phẩm theo nhánh, không bắt buộc kim cương, công khai trước.|
|D08.08|E|Tiến hóa thường 100% (nội dung phương án E gốc); đặc biệt có xác suất theo gen/huyết thống/nghiên cứu/xúc tác, hiện trước.|
|D08.09|E|Bảo hộ khi thất bại: giữ cá thể/cấp/gen/năng lực/hình thái, hoàn tài nguyên theo nhánh, tích lũy bảo đảm, không thất bại vô hạn.|
|D08.10|E|Chuyển nhánh tương thích, bảo tồn thành quả, chi phí/thời gian/hồi phục/điều kiện riêng, có hình thái không chuyển được.|
|D08.11|D|Hoàn nguyên có điều kiện: tài nguyên/vật phẩm/thời gian hồi phục, xác nhận; thay thế E. Bảo tồn cấp/EXP/gen/huyết thống là đề xuất tiếp theo, chưa chốt chi tiết.|
|D08.12|E|Biến đổi hình thái thích ứng theo loài/gen/nguyên tố/huyết thống/đột biến/nhánh, giữ đặc điểm nhận diện, mô-đun/rig/animation dùng chung khi tương thích.|
|D08.13|A|Giữ nguyên kích thước khi tiến hóa; vẫn tăng trưởng theo tuổi, ngoại hình có thể đổi, không đổi sức chứa chỉ do tiến hóa.|
|D08.14|E|Độ hiếm tiến hóa thích ứng, có thể xác định lại theo loài/gen/huyết thống/đột biến/hình thái, không tự tăng mỗi lần, độc lập cấp/tiến hóa/sức mạnh.|

### Điểm tiếp tục: D08.15 — Ảnh hưởng của tiến hóa đến chỉ số và vai trò (CHƯA CHỐT)
A. Chỉ tăng chỉ số cố định.
B. Tăng chỉ số theo nhánh tiến hóa.
C. Thay đổi chỉ số nhưng giữ nguyên vai trò chính.
D. Tái phân bổ chỉ số mạnh theo hình thái mới.
E. Chỉ số và vai trò tiến hóa thích ứng đa tầng: nhánh/gen/nguyên tố/huyết thống/đột biến/chuyên môn, trong ngân sách tiềm năng và cân bằng tổng. E là đề xuất, chưa được người chơi chọn.

## Các nhóm còn lại
D09 Nguyên tố; D10 Kỹ năng; D11 Kinh tế; D12 Nghiên cứu; D13 Chiến đấu; D14 Phòng thủ; D15 Bản đồ; D16 Liên minh; D17 Giao thương; D18 Island Skin; D19 Vật phẩm; D20 Tiến trình; D21 Giao diện; D22 Âm thanh; D23 Máy chủ; D24 Cân bằng. Chưa hoàn thành thiết kế chi tiết các nhóm này.

## Các điểm cần rà soát khi hoàn thiện
- D02.09 rồng non hỗ trợ xây nông trại đầu tiên: phải giữ ngoại lệ tân thủ khi lập ma trận hoạt động D06.31.
- D05.21 và D08.13: quy tắc mới nhất là tiến hóa không đổi kích thước; kích thước do sinh học/loài/gen; tỷ lệ hiển thị không đổi gameplay.
- D05.17 và D06.16: tính cách chỉ ảnh hưởng hành vi tự chủ, không trực tiếp chỉ số hoặc hạn chế vai trò; điều kiện sinh học vẫn độc lập.
- D06.21–23: quan hệ xã hội không tăng sức mạnh/sản xuất. D07 không mặc định yêu cầu quan hệ thân thiết để sinh sản.
- D05.27 đa dạng di chuyển cần tương thích hệ thống bay/viễn chinh bản đồ.
- D07.24 tỷ lệ sinh sản 100% khác với D08.08 tiến hóa đặc biệt có xác suất; tỷ lệ nở trứng 100% từng được đề xuất nhưng chưa có câu riêng chốt rõ.
- D07.49 bảo quản lâu dài, chi tiết điều kiện kích hoạt trứng đặc biệt và tài nguyên bảo quản chưa chốt.
- D08.11 D thay E: cần xác định những dữ liệu bảo tồn, chi phí, thời gian, hình thái có thể hoàn nguyên; không mặc nhiên hoàn nguyên tự do. D08.14 chưa chốt độ hiếm khi hoàn nguyên.
- Tránh đếm trùng ngân sách tiềm năng/đột biến/sức mạnh/công nghệ. Không cho đổi nhánh/hoàn nguyên lặp để farm thưởng hoặc reroll gen.
- Các ví dụ số lượng slot, chi phí, hệ số, tỷ lệ đột biến, cap level, danh sách họ, tên tiến hóa E0–EX, thời lượng (trừ 7 giây tân thủ, cooldown bố cục 24h, respawn 12–48h, chu kỳ 120 phút) chưa phải thông số cân bằng chính thức.
- Kiến trúc đề xuất: máy chủ có thẩm quyền, giao dịch nguyên tử/idempotent, timestamps/event-driven, dữ liệu mô-đun, cache, kiểm tra theo yêu cầu; Unity hiển thị. Chi tiết schema, bảo mật, tải, kiểm thử Android chưa xác nhận.

## Yêu cầu bàn giao đã ghi nhận
Người dùng yêu cầu lưu tiến độ lên GitHub ngay để tránh mất nội dung; sau khi hoàn thành 24 nhóm, biên soạn bộ GDD 2.0 hoàn chỉnh và merge GitHub. Dự kiến thư mục GDD-2.0 trong Docs (theo convention repo), README, MASTER_GDD, DESIGN_DECISIONS, CHANGELOG, 24 tài liệu D01–D24, kiến trúc, schema, performance, roadmap, backlog, test plan, release criteria. Bản Markdown trên GitHub, Word/PDF tổng hợp khi hoàn thiện. Cấu trúc tên file và phạm vi phụ lục là đề xuất, không phải đã duyệt từng tên. Cần ghi quyết định mới nhất, đối chiếu mâu thuẫn, phân biệt thông số minh họa và chính thức, đối chiếu code, PR và merge sau kiểm tra. Bản checkpoint chỉ lưu thiết kế, không thay đổi mã game, không chạy build/deploy.

### Quy trình tiếp tục
Đọc checkpoint này trước khi tiếp tục hội thoại thiết kế, bắt đầu tại D08.15. Ghi lựa chọn mới theo ID, cập nhật lựa chọn cũ nếu người dùng đổi, không tăng đếm khi sửa lựa chọn, ghi rõ mọi điều chưa chốt. Lưu checkpoint định kỳ vào GitHub khi người dùng yêu cầu; không giả định công việc tự động chạy nền.
