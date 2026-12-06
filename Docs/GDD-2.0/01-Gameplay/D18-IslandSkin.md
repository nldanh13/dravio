# D18 — Island Skin

**Đặc tả bottom-up 2026-12-05 | 50 quyết định được ủy quyền.** Giữ 547 quyết định trước đó trên main. Số liệu mới là baseline thử nghiệm D24; chưa triển khai, chưa kiểm thử runtime.

## Luồng, phụ thuộc và ngoại lệ

Luồng: gallery → preview trên layout read-only → kiểm tra quyền/asset → tải và hash → áp dụng ID → render. Khi thiếu bộ nhớ, fallback visual mặc định, không thay tọa độ, skin ownership hoặc layout revision. D03.30 và D04.07 vẫn ưu tiên. Không kết nối dữ liệu sinh học với skin cảnh quan. 

## Truy vết luật gameplay và kỹ thuật
|ID|Chọn|Quyết định|
|---|---|---|
|D18.01|Ủy quyền|Island Skin là ngoại hình cảnh quan của hòn đảo, không phải đảo mới hoặc mở rộng đất.|
|D18.02|Ủy quyền|Mỗi tài khoản có một skin active; đổi từ danh mục đã sở hữu.|
|D18.03|Ủy quyền|Skin mặc định miễn phí từ tân thủ, phong cách đảo xanh 3D stylized hiện hành.|
|D18.04|Ủy quyền|Skin thay bờ biển, nền, nước, cỏ, đá cảnh, ánh sáng phụ và decor ngoài vùng xây theo catalog.|
|D18.05|Ủy quyền|Giữ nguyên kích thước lưới, tọa độ ô, cao độ gameplay, vị trí spawn và diện tích sử dụng D03.|
|D18.06|Ủy quyền|Không đổi footprint/collision công trình, đường đi logic, điểm nhập/xuất hoặc vị trí POI bản đồ.|
|D18.07|Ủy quyền|Không thêm vùng xây, kho, trần rồng, tài nguyên, sản lượng, tốc độ hoặc hiệu ứng nguyên tố.|
|D18.08|Ủy quyền|Không đổi ma trận khắc chế, tầm tháp, HP, visibility mục tiêu hoặc khả năng phòng thủ.|
|D18.09|Ủy quyền|Bố cục đảo và skin là hai tài sản độc lập; đổi skin không kích hoạt cooldown layout 24h.|
|D18.10|Ủy quyền|Năm thời đại có thay đổi hình ảnh công trình riêng, skin không tự đổi cấp hoặc thay skin nhà chính D04.|
|D18.11|Ủy quyền|Môi trường skin không thay điều kiện sinh học hoặc thích nghi thật D06.24; chỉ skin mỹ phẩm.|
|D18.12|Ủy quyền|Ngày đêm 120 phút đồng bộ toàn cầu; skin chỉ thay màu/ánh sáng trong giới hạn đọc được gameplay.|
|D18.13|Ủy quyền|Weather skin chỉ hình ảnh, có mức tắt/giảm; không thay combat, sản xuất hoặc đường đi.|
|D18.14|Ủy quyền|Không vật thể trang trí skin lấn vùng xây hoặc che UI/điểm chạm; tắt layer che khi camera gần.|
|D18.15|Ủy quyền|Skin chủ đề cơ sở: đảo xanh, bờ đá, rừng sương, bãi cát, tuyết nhẹ; không bắt buộc đủ cả khi alpha.|
|D18.16|Ủy quyền|Mỗi skin có thumbnail, preview 3D nhẹ, mô tả, trạng thái sở hữu và kích thước tải.|
|D18.17|Ủy quyền|Preview không đổi tài sản, không ghi active, không bắt buộc tải cả asset trước khi xem thumbnail.|
|D18.18|Ủy quyền|Thử skin trên layout hiện tại ở client bằng overlay preview, không ghi vị trí hoặc thời gian job.|
|D18.19|Ủy quyền|Đổi skin đã sở hữu miễn phí, không cooldown gameplay; rate limit thao tác để tránh tải lặp.|
|D18.20|Ủy quyền|Chỉ confirm khi asset sẵn sàng và server sở hữu hợp lệ; lỗi tải giữ skin cũ, không mất tiền.|
|D18.21|Ủy quyền|Skin mở từ nhiệm vụ, thành tựu, khám phá, sự kiện hoặc shop mỹ phẩm khi được phép.|
|D18.22|Ủy quyền|Mỗi skin shop hiển thị giá trực tiếp, không random hộp skin, không độc quyền buff.|
|D18.23|Ủy quyền|Mua kim cương chỉ khi xác nhận, receipt nguyên tử; skin sở hữu vĩnh viễn.|
|D18.24|Ủy quyền|Skin sự kiện có thể giới hạn thời gian nhận nhưng khi đã sở hữu không hết hạn.|
|D18.25|Ủy quyền|Không đổi skin lấy tài nguyên, không giao dịch, không bán lại hoặc chuyển sang tài khoản khác.|
|D18.26|Ủy quyền|Skin chỉ một ID ownership mỗi tài khoản; mua trùng bị từ chối, không tự cấp bồi thường tùy ý.|
|D18.27|Ủy quyền|Skin mặc định và asset nền nằm trong build; skin phụ tải theo nhu cầu từ nội dung versioned.|
|D18.28|Ủy quyền|Asset tải có manifest, hash, version, size; lỗi/hết dung lượng dùng mặc định không đổi ownership.|
|D18.29|Ủy quyền|Không tự tải toàn bộ skin, ưu tiên wifi theo cài đặt; cho xóa cache tải lại miễn phí.|
|D18.30|Ủy quyền|Chia sẻ mesh/material/texture giữa skin, atlas, pooling và LOD; không thêm hệ shader riêng mỗi chủ đề.|
|D18.31|Ủy quyền|Mức đồ họa thấp giảm shadow, particles, nước phản chiếu, post-processing; giữ gameplay silhouette.|
|D18.32|Ủy quyền|Rồng ở đảo vẫn tồn tại 3D theo D05.19; skin không cắt giảm số rồng, chỉ chất lượng LOD/culling.|
|D18.33|Ủy quyền|Camera hướng cố định, pan/pinch và giới hạn zoom nhất quán giữa skin; không skin cho nhìn xa hơn.|
|D18.34|Ủy quyền|Tỷ lệ vật thể giữ chuẩn tile; công trình nhỏ gọn, khoảng trống lối đi, không clutter ngoài biên.|
|D18.35|Ủy quyền|VFX mưa phùn mảnh, alpha thấp, giảm theo tier; đá/cỏ không lặp đều, random visual seed ổn định.|
|D18.36|Ủy quyền|Trong trận snapshot PvP dùng nền chiến đấu chuẩn hoặc skin đã kiểm tra tương phản; không cho skin ảnh hưởng khả năng đọc.|
|D18.37|Ủy quyền|Replay lưu skin ID nếu tương thích, fallback mặc định; không đổi kết quả khi thiếu asset.|
|D18.38|Ủy quyền|Người xem đảo người khác có thể dùng fallback skin do thiết bị yếu, chủ đảo không đổi sở hữu.|
|D18.39|Ủy quyền|Giao diện gallery lọc đã sở hữu/chưa, preview, nguồn mở, tải và áp dụng; không push riêng.|
|D18.40|Ủy quyền|Skin không cấp điểm sức mạnh, EXP thủ lĩnh hoặc achievement lặp khi đổi; mốc sưu tập một lần được phép.|
|D18.41|Ủy quyền|Decor người chơi thuộc sở hữu riêng và có thể đặt trong mọi skin tương thích, không bị mất khi đổi.|
|D18.42|Ủy quyền|Chướng ngại gameplay D03 giữ ID/ô/timer, chỉ mẫu hình ảnh thay thế nếu tương thích, không reset respawn.|
|D18.43|Ủy quyền|Không biến skin thành bản đồ chiến đấu khác hoặc đường tắt vận chuyển.|
|D18.44|Ủy quyền|Server lưu active_skin_id, owned ids, acquisition receipt; client lưu cache/download và chất lượng.|
|D18.45|Ủy quyền|Cấu hình region có thể ẩn shop skin nhưng giữ skin đã mua và skin miễn phí.|
|D18.46|Ủy quyền|Test đổi skin giữa xây/ấp/tiến hóa, crash tải, hết bộ nhớ, cache hỏng, mua lặp, layout và collision không đổi.|
|D18.47|Ủy quyền|Kiểm thử screenshot trên thấp/trung/cao, day/night, khả năng đọc HUD và tầm tháp; so FPS với mặc định.|
|D18.48|Ủy quyền|Alpha giữ skin mặc định và tối đa một skin miễn phí để chứng minh pipeline; chưa bán skin.|
|D18.49|Ủy quyền|Mọi chủ đề mới phải vượt gate nghệ thuật/hiệu năng, không thêm asset nếu không có giá trị thẩm mỹ rõ.|
|D18.50|Ủy quyền|Không yêu cầu online stream mọi vật thể skin mỗi frame; server chỉ sync ID và quyền, Unity tự render.|

## ASSET_CDN_V1 (ứng viên)
R2/custom CDN static content, SHA256 version, 12MB ordinary, 20MB exception, cache256MB, 2 concurrent downloads, no personal data. Supabase owns entitlements. No bucket or spend approval. [SYSTEM_REVIEW_V2](../00-Product/SYSTEM-REVIEW-V2.md).
