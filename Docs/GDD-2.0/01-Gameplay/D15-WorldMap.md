# D15 — Bản đồ thế giới

**Đặc tả bottom-up 2026-12-05 | 50 quyết định được ủy quyền.** Giữ 547 quyết định trước đó trên main. Số liệu mới là baseline thử nghiệm D24; chưa triển khai, chưa kiểm thử runtime.

## Luồng, phụ thuộc và ngoại lệ

Bản đồ logic: WorldRegion → Chunk → PointOfInterest → RouteEdge; Mission lưu origin/destination/path_version/arrival_at/state, Cargo lưu từng loại. Ví dụ đoàn A đến node gỗ trước thì nhận lock; đoàn B đến sau được lý do và về; không mất rồng, không tự reroute. Công thức travel = sum(distance/speed), baseline D24. Test không thể ghi stock âm hoặc claim hai lần. 

## Truy vết luật gameplay và kỹ thuật
|ID|Chọn|Quyết định|
|---|---|---|
|D15.01|Ủy quyền|Thế giới là quần đảo có đảo nhà, đảo NPC, điểm tài nguyên và điểm gặp; mở từ đảo qua nút bản đồ.|
|D15.02|Ủy quyền|Bản đồ logic chia vùng/chunk theo tọa độ, ID điểm ổn định; không tải toàn thế giới 3D vào máy.|
|D15.03|Ủy quyền|Đảo nhà có vị trí thế giới nhưng không di chuyển tự do để né PvP; chuyển vùng có quy trình riêng khi mở rộng.|
|D15.04|Ủy quyền|Vùng đầu an toàn, cung cấp đủ tài nguyên cơ bản và PvE; PvP chỉ qua điều kiện D14.|
|D15.05|Ủy quyền|Bản đồ 2.5D/stylized nhẹ, biểu tượng/đường tuyến theo zoom; không hiển thị mọi rồng của mọi người chơi.|
|D15.06|Ủy quyền|Fog of war theo khám phá tài khoản; khu đã mở giữ trạng thái, không reset theo ngày/mùa.|
|D15.07|Ủy quyền|Đảo NPC và di tích có cấp/thời đại, nội dung lần đầu và lặp theo cap; không phát sinh nhiệm vụ vô hạn bắt buộc.|
|D15.08|Ủy quyền|Điểm tài nguyên hữu hạn D11.26–28, có loại, tier, stock, regen/respawn và quyền; không mỏ kim cương thông thường.|
|D15.09|Ủy quyền|Cụm tài nguyên có đường cơ bản F2P gần đảo, tier cao xa hơn và yêu cầu công nghệ phù hợp.|
|D15.10|Ủy quyền|Vùng sự kiện là lớp cấu hình có thời hạn; hết hạn giữ quyền tài sản/reward đã kiếm, không mắc kẹt đoàn.|
|D15.11|Người dùng 2026-12-09|Mọi rồng đều bay trên bản đồ thế giới, cả chặng biển lẫn chặng đất, cùng tốc độ bay; không có bơi, đi bộ hay vận chuyển NPC khi đi xa. Hình thái chỉ ảnh hưởng hoạt cảnh. [Đặc tả](D15-Sea-Travel.md).|
|D15.12|Người dùng 2026-12-09|Không có tàu, đò, công trình hay vé phải mua để qua biển; không vật phẩm hay kim cương tăng tốc bay.|
|D15.13|Ủy quyền|Tuyến được xác định bởi graph nối vùng/điểm; server tính quãng đường và ETA từ version/map, client hiển thị spline.|
|D15.14|Người dùng 2026-12-09|Cả đoàn bay cùng tốc độ cấu hình; biển, địa hình và thời tiết không đổi tốc độ; hiệu quả chuyên môn/tech có cap.|
|D15.15|Ủy quyền|Nguyên tố không tăng tốc hành trình, khai thác hay khám phá theo D09.34; hình thái và năng lực di chuyển độc lập.|
|D15.16|Ủy quyền|Chọn đích, đội, đường, chi phí nếu có, ETA và điều kiện trước xuất phát; không tự tiêu kim cương.|
|D15.17|Ủy quyền|Mỗi tài khoản một đoàn chiến đấu tối đa 5 rồng D01; 5 đoàn khai thác tối đa D11, không dùng chung rồng.|
|D15.18|Ủy quyền|Đoàn khai thác tối đa 3 rồng baseline, mở theo tier/tech và tải; không làm đội chiến đấu thứ hai.|
|D15.19|Ủy quyền|Một nhiệm vụ thám sát đồng thời, một rồng; chỉ mở thông tin, không loot/đánh; không yêu cầu thủ lĩnh.|
|D15.20|Ủy quyền|Một đoàn vận chuyển dịch vụ liên minh/giao thương khi vùng cho phép, tối đa 3 rồng; không tạo đội chiến đấu.|
|D15.21|Ủy quyền|Mọi rồng đi xa được ẩn khỏi scene đảo, tính vào cap sở hữu; khóa nhiệm vụ nhất quán D05.15.|
|D15.22|Ủy quyền|State chuyến: preparing, outbound, arrived, working/encounter, returning, completed/cancelled; chỉ chuyển trạng thái hợp lệ.|
|D15.23|Ủy quyền|Chuyến khai thác bắt đầu khi đến điểm; điểm thường cấp quyền người đến trước nguyên tử; nếu hết quyền tự về hoặc chọn đích khác thủ công.|
|D15.24|Ủy quyền|Điểm cộng đồng/liên minh cấp lượng theo giao dịch nguyên tử, không âm stock; không tranh bằng PvP mặc định.|
|D15.25|Ủy quyền|Khai thác tính theo tốc độ, stock, cargo, năng lượng và timestamp; cập nhật tại event, không tick từng đơn vị tài nguyên.|
|D15.26|Ủy quyền|Đầy cargo/hết năng lượng/cạn nguồn/mất quyền tự về; không tự mở chuyến mới hoặc nhảy mỏ.|
|D15.27|Ủy quyền|Khai thác thu hồi thủ công giữ hàng đã lấy, tính thời gian về từ vị trí tiến trình; không teleport tài nguyên.|
|D15.28|Ủy quyền|Khi về, nhập toàn bộ cargo vào kho dù vượt bảo vệ, giải phóng mọi rồng cùng transaction D11.34–38.|
|D15.29|Ủy quyền|Viễn chinh thắng được chọn nhiệm vụ kế khi còn đủ điều kiện, không ép quay về; toàn đội gục về ngay.|
|D15.30|Ủy quyền|Trận chiến không xảy ra tự động chỉ vì đoàn đi qua người khác; điểm gặp phải có mục tiêu/đồng ý hợp lệ.|
|D15.31|Ủy quyền|Bản đồ thám hiểm mở tile/POI khi tới hoặc scout thành công; không bán bản đồ toàn vùng bằng tiền độc quyền.|
|D15.32|Ủy quyền|Khám phá lần đầu cấp thưởng một lần theo point_id/mốc, không farm bằng reset cache hay đổi server.|
|D15.33|Ủy quyền|Mỗi loại POI có TTL/resupply cấu hình; server lưu only changed node stock và next_at, không update tất cả chunk mỗi giây.|
|D15.34|Ủy quyền|Đoàn tiếp tục hành trình/khai thác hợp lệ lúc logout; không tự chọn PvE/PvP mới khi vắng mặt.|
|D15.35|Ủy quyền|Mạng mất client chỉ hiện dữ liệu cũ/read-only, không gửi lệnh tích lũy để tự phát khi kết nối.|
|D15.36|Ủy quyền|Đổi hướng chuyến đang đi chỉ khi chọn đích hợp lệ và trả/giữ quyền cũ đúng; alpha chỉ cho recall để đơn giản.|
|D15.37|Ủy quyền|Địa hình/thời tiết chủ yếu hình ảnh; nguy hiểm gameplay chỉ POI rõ ràng, không random mất rồng.|
|D15.38|Ủy quyền|Ngày đêm toàn cầu theo D06.48–49; không đổi điều kiện loot hoặc ép thời gian chơi ban đêm.|
|D15.39|Ủy quyền|Người chơi thấy đảo liên minh/bạn khi quyền cho phép; không công khai tọa độ chính xác tài khoản riêng ngoài nhu cầu gameplay.|
|D15.40|Ủy quyền|Tìm kiếm POI theo loại/tier/phạm vi; lọc điểm đang hết hoặc khóa, không tự gợi ý tối ưu tài nguyên.|
|D15.41|Ủy quyền|Panel đoàn hiển thị rồng, ETA, cargo hiện tại, recall và trạng thái; không dự báo kinh tế dài hạn.|
|D15.42|Ủy quyền|Lựa chọn điểm trên map hiện ID ổn định, stock gần nhất và lý do khóa; server kiểm tra lại lúc đến.|
|D15.43|Ủy quyền|Camera map pan/zoom, chuyển chunk theo viewport, pooling marker và giảm tần suất cập nhật ngoài khung.|
|D15.44|Ủy quyền|Không chat toàn thế giới trên map alpha; liên minh và giao thương vào panel D16/D17.|
|D15.45|Ủy quyền|Vùng hạn chế giao thương/PvP chỉ ẩn chức năng tương ứng; NPC/PvE vẫn mở lộ trình nghiên cứu.|
|D15.46|Ủy quyền|Server spatial index theo region/chunk, phân trang cursor; không stream toàn bộ user locations.|
|D15.47|Ủy quyền|Timestamps travel/work, khóa rồng, ownership cargo và point reservation gắn mission_id; commit nguyên tử theo D23.|
|D15.48|Ủy quyền|Thay version map không xóa đoàn đang đi; route cũ hoàn thành hoặc server recall miễn phí an toàn, không mất cargo.|
|D15.49|Ủy quyền|Test đồng thời đến mỏ, mỏ cạn, logout 3 ngày, mất quyền, đảo đầy kho, rồng bận, route thay version, giới hạn 5 đoàn.|
|D15.50|Ủy quyền|Alpha dùng một vùng nhỏ có 12–24 POI theo seed; mở vùng theo tải và nội dung, không tạo thế giới vô hạn trước khi đo.|
|D15.51|Duy Anh chốt 2026-12-21|Điểm tài nguyên dùng chung đã khai thác dở tự biến mất khi còn dưới 10% sản lượng hoặc 30 phút không có đoàn nào khai thác, rồi trả chỗ cho vòng sinh mới; đoàn đang khai thác về với hàng đã lấy theo D15.27, không mất cargo. Chống chừa 1% để giữ mỏ ([đợt 8](../05-Production/RISK-BATCH-8-BACKLOG.md)).|

## EXPEDITION_FALLBACK_V1 (ứng viên P3)
Preconfirm one alternate or wait 15min or return, one reroute extra≤30min, return energy reserved, no mint/no auto new expedition. P2 stock per UID remains. [SYSTEM_REVIEW_V2](../00-Product/SYSTEM-REVIEW-V2.md).
