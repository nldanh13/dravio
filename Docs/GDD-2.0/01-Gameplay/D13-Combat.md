# D13 — Chiến đấu

**Đặc tả bottom-up 2026-12-05 | 50 quyết định được ủy quyền.** Giữ 547 quyết định trước đó trên main. Số liệu mới là baseline thử nghiệm D24; chưa triển khai, chưa kiểm thử runtime.

## Luồng, phụ thuộc và ngoại lệ

Luồng: chuẩn bị ở đảo → xuất phát (D15) → khóa encounter → snapshot → lệnh/AI → kết quả → thưởng một lần → tiếp tục hoặc về. PvP mục tiêu 60% tính theo tổng trọng số công trình chức năng, mỗi công trình chỉ tính một lần, không tính đường/trang trí; nhà chính đủ điều kiện thắng độc lập. Cơ chế phòng thủ chi tiết D14. Alpha triển khai PvE trước, PvP chỉ mở sau kiểm thử máy chủ.
Kiểm thử: 5 rồng, rồng bận bị từ chối, lệnh sai không tiêu cooldown, không hồi sinh qua reconnect, xung đột claim, kết quả không phụ thuộc FPS. Trường hợp snapshot version cũ phải chạy hết hoặc hủy an toàn không loot nếu lỗi hệ thống. Baseline số ở D24 chưa đo. 

## Truy vết luật gameplay và kỹ thuật
|ID|Chọn|Quyết định|
|---|---|---|
|D13.01|Ủy quyền|Trận chiến dùng một engine cho PvE, boss và PvP; mỗi chế độ dùng cấu hình riêng nhưng cùng ID/chỉ số kỹ năng.|
|D13.02|Ủy quyền|Mỗi tài khoản chỉ có một viễn chinh chiến đấu, tối đa 5 rồng, thủ lĩnh không bắt buộc và không thêm đơn vị sức mạnh.|
|D13.03|Ủy quyền|Chọn rồng đủ tuổi/điều kiện sinh học, không bận nhiệm vụ khác; mỗi rồng được khóa nhiệm vụ nguyên tử khi xuất phát.|
|D13.04|Ủy quyền|Đội hình lưu 5 vị trí chiến thuật, vai trò hàng trước/hàng sau chỉ là bố trí, không nhân sức mạnh mặc định.|
|D13.05|Ủy quyền|PvE là điểm gặp trên bản đồ hoặc nhiệm vụ; xem độ khó và thưởng trước, không bắt buộc PvP để tiến triển lõi.|
|D13.06|Ủy quyền|PvP yêu cầu tài khoản liên kết và mở nhà chính 5; chỉ đánh qua đối thủ hợp lệ D14, không chọn người tùy ý ngoài luật.|
|D13.07|Ủy quyền|Trận tách khỏi scene đảo đang sống bằng snapshot; không làm gián đoạn sản xuất, xây hay nghiên cứu của cả hai bên.|
|D13.08|Ủy quyền|Snapshot chốt cấp, chỉ số, skill đang trang bị, gear, nguyên tố, vị trí và version; kết quả không bị thay bởi nâng cấp giữa trận.|
|D13.09|Ủy quyền|HP chiến đấu độc lập sức khỏe sinh học, không bệnh/chết; sức khỏe chỉ kiểm tra điều kiện nhiệm vụ theo D06.|
|D13.10|Ủy quyền|Rồng mất HP về 0 bị loại khỏi trận hiện tại, không chết, không mất trang bị hoặc kỹ năng.|
|D13.11|Ủy quyền|Người chơi chọn cả đội, từng rồng hoặc nhóm chiến thuật; lệnh tay có ưu tiên trong phạm vi hợp lệ.|
|D13.12|Ủy quyền|Lệnh di chuyển, tấn công mục tiêu, giữ vị trí, dùng skill và rút lui; không skill/buff riêng thủ lĩnh.|
|D13.13|Ủy quyền|AI cơ bản tự tìm đường, đánh mục tiêu hợp lệ gần, theo lệnh; không thuật toán học máy hoặc chiến thuật trả phí.|
|D13.14|Ủy quyền|Có thể bật tự chiến đấu từng rồng/nhóm; chỉ dùng skill đang trang bị, không tự đổi loadout hoặc tiêu vật phẩm.|
|D13.15|Ủy quyền|Đội hình va chạm nhẹ, rồng không chặn vô hạn đường; vị trí hiển thị phải nhất quán vùng va chạm gameplay.|
|D13.16|Ủy quyền|Rồng bay/đi bộ/bơi theo hình thái; trong trận dùng đường đi và vùng mục tiêu hợp lệ, không lợi thế chỉ vì kích thước visual.|
|D13.17|Ủy quyền|Tầm đánh, hướng, vùng tác dụng, tốc độ, mục tiêu và thời gian thi triển do cấu hình skill; đòn thường không chiếm ô skill.|
|D13.18|Ủy quyền|Lệnh không hợp lệ trả lý do, không mất cooldown; skill đang thực thi theo pha/gián đoạn D10.|
|D13.19|Ủy quyền|Đòn đánh có windup, commit, recovery; đòn đã commit không rollback vì người dùng đổi mục tiêu.|
|D13.20|Ủy quyền|Hiệu ứng chủ động, bị động, điều kiện chỉ dùng theo D10; không mana và không trừ năng lượng sinh học mỗi lần cast.|
|D13.21|Ủy quyền|Sát thương nền tính từ attack, hệ số kỹ năng, giáp/kháng và ngữ cảnh D24; không tự nhân thêm rarity hoặc cấp nguyên tố.|
|D13.22|Ủy quyền|Phần nguyên tố chỉ phát sinh từ năng lực rồng hợp lệ; phần trung tính độc lập, không gắn nguyên tố bắt buộc vào skill.|
|D13.23|Ủy quyền|Chí mạng có trần xác suất/hệ số, RNG máy chủ seed theo trận; không cấp chí mạng giả cho người nạp tiền.|
|D13.24|Ủy quyền|Hồi máu không vượt HP tối đa; không hồi sinh rồng đã bị loại giữa trận trừ khi phiên bản sau có quyết định riêng.|
|D13.25|Ủy quyền|Khiên hấp thụ trước HP, có cap và hết hạn; không mặc định miễn nhiễm, không cộng vô hạn.|
|D13.26|Ủy quyền|Khống chế có thời lượng, kháng và cửa sổ chống khóa liên tục; hiệu ứng mạnh có telegraph dễ đọc.|
|D13.27|Ủy quyền|Debuff/buff dùng quy tắc làm mới, mạnh nhất hoặc stack có cap theo D09/D10; không engine riêng mỗi skill.|
|D13.28|Ủy quyền|Liên kết phản ứng tối đa sâu 3 và 32 sự kiện con/tick/trận làm baseline; dừng chuỗi mới khi vượt ngân sách.|
|D13.29|Ủy quyền|Mục tiêu AoE kiểm tra vùng tại thời điểm commit; giới hạn mục tiêu theo skill, không đếm cùng mục tiêu hai lần.|
|D13.30|Ủy quyền|Friendly fire mặc định tắt; hiệu ứng hỗ trợ chỉ tác động mục tiêu đủ điều kiện cùng phe.|
|D13.31|Ủy quyền|PvE thông thường thắng khi hoàn thành mục tiêu, không cần diệt tất cả nếu mục tiêu khác; có giới hạn thời lượng.|
|D13.32|Ủy quyền|PvP cướp tài nguyên chỉ khi thắng D14; không cấp loot riêng từ sát thương chưa đủ điều kiện.|
|D13.33|Ủy quyền|PvP mục tiêu thắng: hạ nhà chính hoặc đạt ít nhất 60% điểm mục tiêu chức năng trong 180 giây; nếu hết giờ chưa đạt thì thua.|
|D13.34|Ủy quyền|Boss có pha và tín hiệu né, không bắt buộc chiêu nguyên tố riêng; solo có thể hoàn thành nội dung lõi theo tiến trình.|
|D13.35|Ủy quyền|Rút lui thủ công có xác nhận một bước, dừng lệnh mới và xử lý đòn đã commit; không loot nếu chưa thắng.|
|D13.36|Ủy quyền|Hết HP toàn đội tự về ngay theo D01.15/30, không mất cá thể, không cần chọn xác nhận.|
|D13.37|Ủy quyền|Trận PvE thắng có thể tiếp tục mục tiêu kế nếu đội còn điều kiện; không tự mở chuyến mới ngoài quyền.|
|D13.38|Ủy quyền|HP còn lại theo chuyến, hồi ngoài trận theo thời gian; khi về đảo rồng phục hồi chiến đấu tự nhiên, không cần thuốc.|
|D13.39|Ủy quyền|Mất kết nối giữ AI cơ bản trong trận đang chạy tối đa thời hạn trận; không khởi tạo trận kế, không chơi offline.|
|D13.40|Ủy quyền|Kết quả tính một lần theo battle_id; server xác nhận thắng/thua/rút lui và giải phóng đúng khóa nhiệm vụ.|
|D13.41|Ủy quyền|Thưởng PvE gồm EXP rồng/tài nguyên/vật phẩm có bảng lần đầu và trần lặp; thủ lĩnh chỉ EXP qua nhiệm vụ.|
|D13.42|Ủy quyền|Thưởng PvP chuyển giao tài nguyên thực theo D11/D14, điểm xếp hạng không quy đổi tiền; không thưởng khi cố tình lặp đối thủ.|
|D13.43|Ủy quyền|Tổn hao chiến đấu chỉ là HP tạm thời, thời gian và năng lượng nhiệm vụ theo D06; không tước rồng/trang bị.|
|D13.44|Ủy quyền|Báo cáo trận lưu kết quả, mục tiêu, đội, loot, các mốc nổi bật; không log từng đòn cho UI.|
|D13.45|Ủy quyền|Replay chỉ dữ liệu compact seed/lệnh/checkpoint của phiên bản tương thích, không bắt buộc ở alpha.|
|D13.46|Ủy quyền|Màn chuẩn bị hiện đội hình, HP, nhiệm vụ, giới hạn, chi phí; không cho đổi skill khi đang ở ngoài đảo.|
|D13.47|Ủy quyền|HUD trận landscape: 5 thẻ rồng, HP, nút skill đang dùng, mục tiêu, giờ, rút lui; telegraph không che HUD.|
|D13.48|Ủy quyền|Server mô phỏng bước cố định baseline 10 Hz hoặc theo sự kiện tương đương; Unity nội suy, không gửi vị trí mỗi frame.|
|D13.49|Ủy quyền|Chống cheat kiểm tra session, quyền sở hữu, khoảng cách, cooldown, mục tiêu và thứ tự lệnh; không tin client báo sát thương.|
|D13.50|Ủy quyền|Test đối chiếu xác định cùng seed/lệnh/version, timeout, disconnect, toàn đội gục, loot retry, cooldown và trần hiệu ứng trước khi bật PvP.|
