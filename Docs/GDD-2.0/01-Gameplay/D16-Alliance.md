# D16 — Liên minh

**Đặc tả bottom-up 2026-12-05 | 50 quyết định được ủy quyền, 1 quyết định Duy Anh chốt 2026-12-21.** Giữ 547 quyết định trước đó trên main. Số liệu mới là baseline thử nghiệm D24; chưa triển khai, chưa kiểm thử runtime.

## Luồng, phụ thuộc và ngoại lệ

Luồng: liên kết → tạo/gia nhập → yêu cầu trợ giúp → thành viên hỗ trợ → cập nhật end_at của job đúng một lần. Đóng góp dự án là sink, không ví liên minh; boss bất đồng bộ dùng một engine PvE, ghi đóng góp thực. Đánh giá cap trợ giúp theo thời lượng gốc và thời gian còn lại. Không tặng tài sản cá nhân tự do để tránh lách luật/cướp. 

## Truy vết luật gameplay và kỹ thuật
|ID|Chọn|Quyết định|
|---|---|---|
|D16.01|Ủy quyền|Liên minh là nhóm hợp tác, không bắt buộc để tiến triển lõi; yêu cầu liên kết tài khoản và nhà chính 5.|
|D16.02|Ủy quyền|Mỗi người chỉ thuộc một liên minh; gia nhập, rời, giải tán đều là giao dịch xác thực.|
|D16.03|Ủy quyền|Tạo liên minh dùng vàng với phí cố định theo D24; tên/tag duy nhất, không bán quyền lãnh đạo.|
|D16.04|Ủy quyền|Trần thành viên 30 baseline, không tăng bằng tiền; xem lại theo tải thực.|
|D16.05|Ủy quyền|Chế độ mở, duyệt đơn, chỉ mời; giới hạn lời mời/đơn và chống spam.|
|D16.06|Ủy quyền|Vai trò gồm trưởng, phó, điều phối, thành viên; quyền tách mời/duyệt/loại/đổi thông tin/quản lý dự án.|
|D16.07|Ủy quyền|Chuyển trưởng cần xác nhận hai bên; không tự chuyển vì vắng vài ngày.|
|D16.08|Ủy quyền|Trưởng vắng 30 ngày có thủ tục kế nhiệm theo hoạt động/phiếu, không trao quyền cho tài khoản mới gia nhập.|
|D16.09|Ủy quyền|Rời liên minh không mất tài sản cá nhân, tech cá nhân, rồng; buff liên minh ngừng từ thời điểm rời.|
|D16.10|Ủy quyền|Cooldown đổi liên minh 24h sau tự rời hoặc bị loại; không mất quyền nhận reward đã kiếm.|
|D16.11|Ủy quyền|Liên minh có hồ sơ tên, tag, huy hiệu, mô tả, ngôn ngữ, điều kiện; không biểu tượng người dùng tùy tải lên alpha.|
|D16.12|Ủy quyền|Danh sách thành viên hiển thị vai trò, tiến trình, đóng góp tổng và trạng thái hoạt động thô; không lộ địa chỉ/IP.|
|D16.13|Ủy quyền|Chat nội bộ dạng text, lọc, report, mute, block; không chat thoại, hình, file hoặc chat toàn cầu alpha.|
|D16.14|Ủy quyền|Tin nhắn có rate limit, retention D23 và quyền moderator; trẻ em theo profile khu vực.|
|D16.15|Ủy quyền|Hỗ trợ xây/nghiên cứu qua yêu cầu từ job active, không tạo thêm thợ, không dùng rồng của người khác.|
|D16.16|Ủy quyền|Mỗi thành viên hỗ trợ một lần/job, giảm 1% thời gian gốc hoặc tối thiểu 30 giây, tổng tối đa 10% baseline.|
|D16.17|Ủy quyền|Số lượt hỗ trợ/job tối đa 5, mỗi ngày 20 lượt/người baseline; không rút thời gian âm.|
|D16.18|Ủy quyền|Job đã hoàn thành hoặc hủy không nhận trợ giúp; retry không trừ hai lần, không reset limit khi đổi liên minh.|
|D16.19|Ủy quyền|Hỗ trợ không áp tiến hóa D08.31, lai, ấp hoặc sinh học nếu luật tương ứng không cho.|
|D16.20|Ủy quyền|Công nghệ liên minh là cây riêng nhỏ theo D12.31, dùng chung catalog/job engine; mở năng lực trợ giúp và hoạt động nhóm.|
|D16.21|Ủy quyền|Thành viên tự nguyện đóng góp tài nguyên cơ bản từ số dư dùng được; khấu trừ và tăng điểm dự án nguyên tử.|
|D16.22|Ủy quyền|Đóng góp là tiêu hao để hoàn thành dự án, không kho tài sản cá nhân, không thể rút hoặc chuyển cho lãnh đạo.|
|D16.23|Ủy quyền|Trần đóng góp mỗi ngày theo cấp nhà chính/loại, không nhận kim cương và không bán điểm đóng góp.|
|D16.24|Ủy quyền|Dự án hợp tác mở theo cấp liên minh/tiến trình đóng góp; tác dụng công bố trước, tất cả thành viên đủ điều kiện dùng.|
|D16.25|Ủy quyền|Công nghệ liên minh không bắt buộc để mở công nghệ cá nhân; lợi ích kinh tế/chiến đấu nhỏ và có cap D24.|
|D16.26|Ủy quyền|Không tạo buff chiến đấu độc quyền trả phí; PvP ghép theo sức mạnh đã bao gồm buff nếu hợp lệ.|
|D16.27|Ủy quyền|Phần thưởng dự án dựa mốc hợp tác và đóng góp tối thiểu; không phát cho tài khoản tham gia sau khi hoàn thành.|
|D16.28|Ủy quyền|Hoạt động nhóm đầu tiên là boss PvE đóng góp từng trận riêng; không cần nhiều người online đồng thời.|
|D16.29|Ủy quyền|Mỗi thành viên dùng đội viễn chinh cá nhân; boss tổng tiến trình nguyên tử, không nhân bản rồng hoặc tạo đội thứ hai.|
|D16.30|Ủy quyền|Boss liên minh có mốc thưởng cá nhân/nhóm, cap theo tuần; một lần claim mỗi mốc.|
|D16.31|Ủy quyền|Điểm tài nguyên liên minh theo D11.28 chia stock; thành viên phải tự cử đội, không chia vô hạn.|
|D16.32|Ủy quyền|Không sở hữu lãnh thổ độc quyền chặn người F2P; chiến tranh liên minh không ở alpha, chỉ bổ sung qua gate sau.|
|D16.33|Ủy quyền|Liên minh không tấn công đảo thành viên cùng nhóm; không chuyển loot vòng qua nhóm để farm.|
|D16.34|Ủy quyền|Lai giữa người chơi theo D07.45 qua hợp đồng D17, không hiến rồng vĩnh viễn.|
|D16.35|Ủy quyền|Không chuyển kim cương, tài khoản, rồng, trang bị hoặc vật phẩm gắn tài khoản qua quà liên minh.|
|D16.36|Ủy quyền|Thưởng liên minh chỉ tài nguyên/vật phẩm cấp bởi hoạt động có ngân sách, không thêm loại tiền tệ thứ bảy.|
|D16.37|Ủy quyền|Mời bạn qua mã mời opt-in, thưởng một lần nếu mốc thật đạt; không thưởng spam link.|
|D16.38|Ủy quyền|Quyền lãnh đạo không cho xem giao dịch riêng, log bảo mật, địa chỉ email hoặc thiết bị thành viên.|
|D16.39|Ủy quyền|Lịch hoạt động hiển thị giờ máy chủ và địa phương, không bắt người chơi online giờ cố định.|
|D16.40|Ủy quyền|Hộp thư thông báo liên minh gom theo mốc, tùy tắt; không push mỗi chat/help.|
|D16.41|Ủy quyền|Giao diện gồm tổng quan, thành viên, chat, trợ giúp, dự án, boss; không cần công trình riêng trong alpha.|
|D16.42|Ủy quyền|Bảng đóng góp hiển thị công khai tổng điểm hợp tác, không xếp hạng chi tiêu thật.|
|D16.43|Ủy quyền|Khi giải tán, yêu cầu xác nhận trưởng và thông báo 24h; dừng dự án chưa xong, không thu hồi phần đã cấp.|
|D16.44|Ủy quyền|Không hoàn lại tài nguyên đóng góp đã tiêu; UI nói rõ trước xác nhận, không tạo kho escrow để né cướp.|
|D16.45|Ủy quyền|Tắt theo khu vực: vẫn cho PvE cá nhân, trợ giúp NPC theo ngân sách cơ bản, không điều kiện tiến trình chết.|
|D16.46|Ủy quyền|Server membership unique, role ACL, project ledger, help receipt, reward claim; mọi quyền kiểm tra server.|
|D16.47|Ủy quyền|Phân trang chat/member/requests, không poll liên tục; realtime chỉ kênh đang mở có rate limit.|
|D16.48|Ủy quyền|Moderation có báo cáo, ẩn nội dung, cảnh báo/đình chỉ có lý do và quy trình khiếu nại; không tự cấm vĩnh viễn chỉ từ keyword.|
|D16.49|Ủy quyền|Kiểm thử race gia nhập/rời, quyền phó, chuyển trưởng, help retry, project cap, boss kill trùng, vùng hạn chế.|
|D16.50|Ủy quyền|Bật alpha chỉ hồ sơ/thành viên/trợ giúp nếu đạt tải và moderation; boss/chat/market rollout riêng qua flag.|
|D16.51|Duy Anh chốt 2026-12-21|Đồn trú tiếp viện (khi D14 mở): cả đội đồn trú trên một đảo dùng chỉ số công nghệ và trang bị của người chơi mạnh nhất đang đồn trú làm đội trưởng, không lấy chỉ số chủ đảo. Số đội tiếp viện tối đa theo cấp công trình liên minh trên đảo. Rồng vẫn thuộc chủ cũ, rút về thì trả đúng trạng thái.|
|D16.52|Duy Anh chốt 2026-12-21|Chỉ việc có thời lượng gốc từ 5 phút trở lên mới được xin trợ giúp. Nếu sau này có phần thưởng cho người trợ giúp, trần thưởng mỗi ngày tính theo player_id, không đặt lại khi đổi liên minh (cùng D16.17–18). Chống hai tài khoản xây rồi hủy để cày ([đợt 8](../05-Production/RISK-BATCH-8-BACKLOG.md)).|

## Thử nghiệm giá trị hợp tác khi mở liên minh

Một job 10–20 giờ tiết kiệm 6–12 phút mỗi lượt giúp hợp lệ, hoặc 30–60 phút sau năm người giúp nếu vẫn còn đủ thời gian. Trong hàng chờ, hiển thị thời điểm hoàn thành đã cập nhật, số phút thực giảm và tổng số thành viên đã giúp. Phản hồi chỉ xuất hiện sau biên nhận. Một lượt retry hoặc một job vừa hoàn tất không tăng bộ đếm.

Khi dự án hoặc boss được bật qua gate riêng, tổng quan nhóm hiển thị mục tiêu chung hiện tại, tiến độ tới mốc kế và đóng góp vừa được ghi nhận của người chơi. Thành viên có thể tham gia ở các giờ khác nhau. Đợt thử đầu giữ cap và quy tắc claim hiện hành. So các nhóm hoạt động tương đương về quy mô và tuổi nhóm: tỷ lệ yêu cầu được người khác đáp lại, số người đóng góp khác nhau mỗi tuần, mức tập trung vào một cặp tài khoản, lý do quay lại hoặc rời nhóm. Theo dõi D30 và các mốc xa hơn khi đủ thời gian quan sát; tránh suy ra hiệu quả giữ chân từ số lượt bấm giúp.
