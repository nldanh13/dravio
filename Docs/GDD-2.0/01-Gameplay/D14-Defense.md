# D14 — Phòng thủ

**Đặc tả bottom-up 2026-12-05 | 50 quyết định được ủy quyền.** Giữ 547 quyết định trước đó trên main. Số liệu mới là baseline thử nghiệm D24; chưa triển khai, chưa kiểm thử runtime.

## Luồng, phụ thuộc và ngoại lệ

Luồng phòng thủ: lưu bố cục hợp lệ → đăng ký matchmaking → chọn snapshot → raid khóa duy nhất → xác nhận kết quả → quyết toán loot → khiên/report. Ví dụ số dư vàng 120.000, bảo vệ 100.000, phần vượt 20.000: cap 10% = 2.000 trước các trần khác; nếu số dư tại commit 100.500 thì tối đa 500. Kim cương luôn 0. D03.25 được giải quyết bởi D14.35 mà không sửa hàng lịch sử. Mọi baseline tỷ lệ/thời lượng kiểm thử D24. Không giảm kho để raid.


## Truy vết luật gameplay và kỹ thuật
|ID|Chọn|Quyết định|
|---|---|---|
|D14.01|Ủy quyền|Đảo là nơi ở hòa bình; PvP là cuộc đột kích snapshot, không chiếm đảo hoặc giết rồng vĩnh viễn.|
|D14.02|Ủy quyền|Phòng thủ dùng công trình và rồng, không tường/rào theo D03.21; đường/trang trí không thành chướng ngại chiến đấu.|
|D14.03|Ủy quyền|Người chơi đặt tối đa 5 rồng phòng thủ hợp lệ; độc lập đội viễn chinh nhưng một rồng chỉ một nhiệm vụ chủ động.|
|D14.04|Ủy quyền|Rồng được gán phòng thủ chiếm nhiệm vụ, nếu đưa đi việc khác phải bỏ gán; không nhân bản rồng bảo vệ.|
|D14.05|Ủy quyền|Phòng thủ snapshot lấy rồng đang ở đảo và đủ điều kiện lúc bắt đầu; không trừ HP sinh học hoặc khóa rồng ngoài đời thực vì snapshot.|
|D14.06|Ủy quyền|Nhà chính là mục tiêu quan trọng; công trình chức năng có HP chiến đấu riêng theo cấp, không phá cấp hoặc đệm sản xuất thật.|
|D14.07|Ủy quyền|Công trình phòng thủ cơ sở: tháp canh, tháp hộ vệ, trạm hỗ trợ; loại/mốc theo D24, không tạo tường.|
|D14.08|Ủy quyền|Mỗi loại có giới hạn riêng theo nhà chính/tech, footprint cố định và vùng tác dụng; không số lượng vô hạn thực tế.|
|D14.09|Ủy quyền|Phòng thủ tấn công tự động theo phạm vi và ưu tiên cấu hình; người bị đánh không cần online.|
|D14.10|Ủy quyền|Vị trí công trình ảnh hưởng phạm vi chiến đấu; vị trí kho/sản xuất không đổi thu nhập.|
|D14.11|Ủy quyền|Công trình hỗ trợ chồng lấp theo D04.46, cùng nhóm lấy mạnh nhất hoặc cap; không buff vô hạn.|
|D14.12|Ủy quyền|Trận dùng AI bên phòng thủ, không điều khiển trực tiếp trong snapshot để online không có lợi thế phòng thủ.|
|D14.13|Ủy quyền|Chỉ một snapshot raid đang hoạt động trên mỗi đảo; không xếp chồng nhiều raid gây mất tài nguyên liên tiếp.|
|D14.14|Ủy quyền|Bắt đầu raid cần liên kết tài khoản, nhà chính từ 5 và hoàn tất hướng dẫn phòng thủ; vùng cấm có PvE thay thế.|
|D14.15|Ủy quyền|Đối thủ chọn qua matchmaking theo nhà chính, sức mạnh phòng thủ và điểm kỹ năng; không bán quyền chọn nạn nhân yếu.|
|D14.16|Ủy quyền|Tìm trận ưu tiên chênh nhà chính ±2, mở rộng có giới hạn nếu thiếu; không ghép với tài khoản chưa mở PvP.|
|D14.17|Ủy quyền|Hiển thị snapshot bố cục, độ khó, số loot tối đa trước khi xác nhận; không tiết lộ số dư bảo vệ hay thông tin tài khoản nhạy cảm.|
|D14.18|Ủy quyền|Lá chắn tân thủ 72 giờ kể từ mở PvP; chủ động tấn công kết thúc khiên tân thủ sau cảnh báo.|
|D14.19|Ủy quyền|Sau raid hợp lệ bị thiệt hại, khiên 12 giờ; nếu thua và mất loot thì 24 giờ, lấy mốc dài nhất, không cộng dồn vô hạn.|
|D14.20|Ủy quyền|Khiên không bán trong bản đầu; không cho tấn công đảo đang được bảo vệ; hành vi tấn công chủ động kết thúc khiên cá nhân có xác nhận.|
|D14.21|Ủy quyền|Kho bảo vệ tuyệt đối min(số dư,ngưỡng) từng tài nguyên, kim cương luôn miễn nhiễm; không giảm bảo vệ do công trình bị phá trong snapshot.|
|D14.22|Duy Anh chốt 2026-12-21|Chỉ loot vàng/thức ăn/gỗ/đá/tinh thể vượt ngưỡng. Không bao giờ loot item (gồm nguyên liệu nâng sao, đá và nguyên liệu tiến hóa), trứng, rồng, gear, tiền premium: các loại này được bảo vệ 100%.|
|D14.23|Ủy quyền|Trần loot từng loại = min(phần vượt tại snapshot, phần vượt hiện tại, 10% phần vượt snapshot, trần thời đại và tải đội); làm tròn xuống.|
|D14.24|Ủy quyền|Tải chung dùng đơn vị cargo có trọng số; server phân bổ theo tỷ trọng loot hiển thị, không vượt từng trần.|
|D14.25|Ủy quyền|Tài nguyên đặt trước vẫn thuộc số dư và có thể bị cướp phần vượt; phần chi phí đã trừ không bị cướp.|
|D14.26|Ủy quyền|Nếu raid thắng nhưng số dư đã chi, chỉ chuyển phần vượt còn lại tại commit; không nợ, không rollback chi hợp lệ.|
|D14.27|Ủy quyền|Loot ghi debit/credit nguyên tử cùng battle_id; attacker không nhận nếu transaction không commit, retry trả receipt cũ.|
|D14.28|Ủy quyền|Tài nguyên loot về kho khi đội về; ledger có quyền sở hữu transit, không nhân đôi hàng và không mất nếu rút khỏi phiên.|
|D14.29|Ủy quyền|Thua/rút lui không loot; PvP không mint tài nguyên theo kết quả, thưởng sự kiện riêng có cap rõ.|
|D14.30|Ủy quyền|Không cướp cùng đối thủ trong 24h, giảm/loại thưởng tài khoản liên quan, giới hạn 3 raid có loot/ngày/account baseline.|
|D14.31|Ủy quyền|Nhà bị raid tự phục hồi hình ảnh khi trận kết thúc; không tốn thợ, tài nguyên, không ngắt job đang chạy.|
|D14.32|Ủy quyền|Điểm hư hại trên report tính theo snapshot; không làm giảm sức chứa bảo vệ, không cần sửa công trình.|
|D14.33|Ủy quyền|Rồng phòng thủ bị gục snapshot không mất HP/sức khỏe thật, không làm mất cá thể hoặc ngắt công việc mới.|
|D14.34|Ủy quyền|Bố cục active phải đủ tất cả công trình chức năng sở hữu, không chồng ô, không cất để né phòng thủ; bản nháp có thể thiếu.|
|D14.35|Ủy quyền|Lưu tối đa 5 layout chia sẻ tài sản; 2 miễn phí, slot 3 mở nhà chính 10, slot 4 nhà chính 18, slot 5 nhà chính 25, tất cả miễn phí.|
|D14.36|Ủy quyền|Đổi active layout cooldown 24 giờ D03.26; chỉnh vị trí bình thường giữ quy tắc xác thực, không reset cooldown.|
|D14.37|Ủy quyền|Trong raid đang active, thay layout chỉ có hiệu lực cho snapshot sau; không thay trận hiện tại.|
|D14.38|Ủy quyền|Layout cũ thiếu công trình mới phải đặt bổ sung trước kích hoạt; không mua lại công trình/trang trí đã sở hữu.|
|D14.39|Ủy quyền|Không thu phí bố cục, không mua lợi thế phòng thủ; slot được giữ nếu cấu hình cap thay đổi.|
|D14.40|Ủy quyền|Chế độ thử phòng thủ offline chỉ là preview không reward/không kết quả gameplay; alpha cho thử qua mô phỏng server PvE không loot.|
|D14.41|Ủy quyền|Báo cáo phòng thủ cho biết thắng/thua, tài nguyên mất, đội đối phương, mức thiệt hại; không hiển thị dữ liệu riêng người khác.|
|D14.42|Ủy quyền|Thông báo bị cướp dùng D11.49, gom tối đa một push/ngày và tắt được; hộp thư kết quả không spam.|
|D14.43|Ủy quyền|Màn phòng thủ hiển thị ngưỡng bảo vệ, vùng phủ, rồng gán, cooldown layout/khiên; HUD chính vẫn sáu số dư.|
|D14.44|Ủy quyền|Khi báo lỗi raid hệ thống, hủy an toàn không loot, trả đội đúng trạng thái trước trận; không thưởng bồi thường lặp.|
|D14.45|Ủy quyền|Không raid tài khoản bị khóa/xóa, tài khoản khách, đảo không hợp lệ hoặc cùng chủ; chống smurf bằng giám sát và giới hạn giao dịch.|
|D14.46|Ủy quyền|Điểm xếp hạng PvP không làm tăng kho/công trình tự động; ghép theo điểm và sức mạnh, thưởng chủ yếu mỹ phẩm.|
|D14.47|Ủy quyền|PvP tắt theo khu vực/flag thì layout vẫn dùng được, phòng thủ PvE có cùng cơ chế thử, không khóa nghiên cứu hay nhiệm vụ lõi.|
|D14.48|Ủy quyền|Snapshot lưu hash/version/layout, danh sách defender và reservation loot reference; không lưu bản sao toàn bộ DB đảo.|
|D14.49|Ủy quyền|Test race hai attacker, rút khiên, spend cùng loot, hàng đặt trước thiếu, không giảm bảo vệ do hư hại, layout cooldown và slot F2P.|
|D14.50|Ủy quyền|Chỉ mở PvP sau gate D23/D24; alpha đầu không raid thật và không thu phí vật phẩm PvP.|

## Tông lore P3
[LORE](../02-World-Art-Audio/LORE.md) — Accord Trials là cách trình bày tranh tài có luật. Không đổi DIR.02, số tài nguyên bị chuyển, protection/cap, điều kiện thắng hay phase. Quỹ tự nguyện chỉ nghiên cứu, cần duyệt và mô phỏng conservation riêng.

## Kiểm chứng động lực PvP trước khi mở P3

Với ví dụ ở đầu tài liệu, một lần thủ thành công giữ được tối đa 2.000 vàng nếu bên công thắng sẽ lấy hết mức trần. Chi phí của đội thủ là **sản lượng tăng thêm bị mất** khi rút rồng khỏi nhà, có tính rồng thay ca và phần đệm đã đầy. So theo cùng khoảng 24 giờ, tách từng tài nguyên và ghi cả thời gian có khiên. Khi người chơi vừa tiêu hết phần vượt ngưỡng, lợi ích kinh tế trực tiếp của thủ kho bằng 0.

Trước khi mở raid, so các đội 0/1/3/5 rồng trên cùng lịch thu hoạch, mức dư, tháp và đối thủ. Đo phần loot tránh mất, sản lượng thực thu, xác suất thắng và số giờ có khiên. Với bên công, ghi loot sau giới hạn tải, chi phí đội hình và thiệt hại kỳ vọng khi mất khiên. Ghi riêng lượt người chơi xem mục tiêu rồi hủy. Nếu đội trống thắng về kinh tế ở hầu hết hồ sơ hoặc người có khiên thường bỏ đánh, thử phương án phân công phòng thủ theo ca ngắn và mục tiêu thành tích theo mùa. Đánh giá từng phương án trước khi đổi giá trị loot, khiên hay quyền sử dụng rồng. Các số đo PvP hiện còn thiếu.
