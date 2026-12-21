# D21 — Giao diện và trải nghiệm

**Đặc tả bottom-up 2026-12-05 | 50 quyết định được ủy quyền.** Giữ 547 quyết định trước đó trên main. Số liệu mới là baseline thử nghiệm D24; chưa triển khai, chưa kiểm thử runtime. **Thông số chi tiết (vùng chạm, chữ, tương phản, thời gian phản hồi, hiệu năng):** [D21-Interface-Detail.md](D21-Interface-Detail.md). **Cách đo:** [D21-Interface-Measurement.md](D21-Interface-Measurement.md).

## Luồng, phụ thuộc và ngoại lệ

Luồng UI chuẩn: mở panel → chọn hành động → hiển thị điều kiện/chi phí → confirm nếu cần → pending → receipt hoặc lý do lỗi → đồng bộ delta. Thiết kế mobile landscape theo hierarchy: HUD gọn + panel ngữ cảnh + màn quản lý toàn màn; không hiển thị 40 thanh HP trên đảo. Tắt animation không làm mất telegraph. 

## Truy vết luật gameplay và kỹ thuật
|ID|Chọn|Quyết định|
|---|---|---|
|D21.01|Ủy quyền|Unity Android landscape, camera góc cố định trên đảo, pan/pinch; không biến game thành điều khiển joystick bắt buộc.|
|D21.02|Ủy quyền|HUD tài nguyên chỉ sáu số dư D11.47, không biểu đồ/dự báo; số bảo vệ xem trong kho.|
|D21.03|Ủy quyền|Góc avatar mở hồ sơ thủ lĩnh D01.47; thanh thợ và lối vào bản đồ/nhiệm vụ tách khỏi thanh tài nguyên.|
|D21.04|Ủy quyền|Bố cục HUD theo safe area, không che camera/notch, hỗ trợ màn 16:9 và tỷ lệ dài hơn.|
|D21.05|Ủy quyền|Chạm công trình/rồng để chọn, hiện panel ngữ cảnh với việc chính; chạm nền đóng panel.|
|D21.06|Ủy quyền|Một nút hành động chính rõ ràng cho đối tượng, nút phụ gom menu; không chồng quá nhiều modal.|
|D21.07|Ủy quyền|Camera tap-to-focus từ danh sách/quest, không zoom giật; người chơi vẫn được pan sau focus.|
|D21.08|Ủy quyền|Chế độ sửa đảo riêng với lưới, snap ô, drag, xoay hợp lệ, preview đỏ/xanh kèm chữ lý do.|
|D21.09|Ủy quyền|Cất tạm chỉ trong bản nháp layout; lưu active xác thực đủ công trình và vị trí theo D14.|
|D21.10|Ủy quyền|Layout lưu 5 slot theo D14, cooldown đổi 24h hiện rõ; không nút mua slot.|
|D21.11|Ủy quyền|Chọn công trình hiển thị cấp, hiệu ứng hiện/tương lai, chi phí, thợ, job, thu hoạch nếu có.|
|D21.12|Ủy quyền|Thu hoạch từng nhà hoặc tất cả D11.08, nhập toàn bộ; cảnh báo phần vượt bảo vệ ở thao tác phù hợp, không popup mỗi lần.|
|D21.13|Ủy quyền|Hồ sơ rồng có tổng quan, sinh học, gen/huyết thống, tiến hóa, nguyên tố, kỹ năng, gear, nhiệm vụ.|
|D21.14|Ủy quyền|Sinh học chỉ 3 trạng thái có hậu quả và tuổi; không thanh trạng thái nổi liên tục trên mọi rồng khỏe.|
|D21.15|Ủy quyền|Hiển thị no/năng lượng/sức khỏe hiện tại, lý do chặn; không dự báo tiêu hao/tăng trưởng dài hạn D06.41.|
|D21.16|Ủy quyền|Chăm sóc đàn cho ăn tay/batch/auto theo quyền, không yêu cầu vuốt ve thủ lĩnh để lấy buff.|
|D21.17|Ủy quyền|Lai tạo xem cặp đủ điều kiện, dự báo từ gen đã biết và xác suất; không hứa kết quả; hai bên xác nhận khi hợp đồng.|
|D21.18|Ủy quyền|Phả hệ tải nhánh theo yêu cầu, hiển thị cá thể đã thả, không tải toàn bộ cây nhiều thế hệ.|
|D21.19|Ủy quyền|Ấp hiện slot, kho trứng, cap rồng, trạng thái; khi đầy giữ trứng, nút khóa có lý do.|
|D21.20|Ủy quyền|Tiến hóa preview nhánh, yêu cầu, thời gian, giá, xác suất, lượt còn, giữ kỹ năng/size; có xác nhận.|
|D21.21|Ủy quyền|Kỹ năng danh sách học/equip, 5 cấp, sách/pity, so sánh khách quan; không đề xuất hoặc tự equip.|
|D21.22|Ủy quyền|Gear compare, preset riêng theo D05.39; không làm preset skill thay đổi; xem tương thích trước equip.|
|D21.23|Ủy quyền|Nguyên tố trong hồ sơ hiện chủ/phụ, affinity/thành thạo/kháng và ký ức; không lịch sử/thông báo riêng.|
|D21.24|Ủy quyền|Học viện 5 thời đại, 4 nhánh, nút U/S rõ; hiện cấp/tiền đề/giá/time, 1 đặt trước/slot, preview mờ thời đại kế tiếp, trang tổng hợp chỉ số/trần; không auto gợi ý.|
|D21.25|Ủy quyền|Hàng chờ dùng pattern thống nhất: đang chạy, chờ, blocked, hoàn thành; hiển thị lý do và thao tác hợp lệ.|
|D21.26|Ủy quyền|Màn bản đồ pan/zoom, lọc POI, panel đoàn và ETA; không đưa toàn bộ marker ngoài viewport vào scene.|
|D21.27|Ủy quyền|Chuẩn bị trận hiện 5 rồng tối đa, khóa nhiệm vụ, HP, mục tiêu, loot/thưởng, nút xuất phát.|
|D21.28|Tùy chỉnh|Màn phát lại trận: 5 thẻ rồng, HP, kỹ năng đang thi triển, mục tiêu, giờ, tốc độ 1×/2×/4× và bỏ qua; không nút lệnh, không avatar thủ lĩnh như skill. Định hướng 2026-12-06 (DIR.01), thay Ủy quyền.|
|D21.29|Ủy quyền|Tín hiệu combat dùng hình + màu + chữ khi cần; không chỉ dựa đỏ/xanh, telegraph rõ ở chất lượng thấp.|
|D21.30|Ủy quyền|Panel phòng thủ hiện bố cục, phạm vi tháp, khiên, giới hạn loot và report; không dự báo người sắp đánh.|
|D21.31|Ủy quyền|Liên minh, market, skin, inventory, quest và cài đặt qua menu gọn; feature off không để nút chết.|
|D21.32|Ủy quyền|Skin gallery preview/fallback, shop giá rõ, không hộp quà ngẫu nhiên trả tiền; không popup quảng cáo ép.|
|D21.33|Ủy quyền|Hộp thư nhóm thưởng/report/notification; claim batch chỉ khi an toàn, không spam từng job.|
|D21.34|Ủy quyền|Thông báo quan trọng theo ngữ cảnh, gom nhóm, có toggle; nghiên cứu hoàn thành opt-in riêng D12.24, mặc định tắt; không gợi ý kỹ năng/nguyên tố trái luật.|
|D21.35|Ủy quyền|Mỗi thao tác có server pending, disable double tap, timeout/retry idempotent; không hiển thị thành công trước commit.|
|D21.36|Ủy quyền|Mất mạng hiện banner và giữ màn đọc cũ, khóa mutation, reconnect đồng bộ revision; không chơi offline.|
|D21.37|Ủy quyền|Một phiên thiết bị active; takeover thông báo phiên cũ và khóa thao tác, không làm mất job.|
|D21.38|Ủy quyền|Thao tác không hoàn tác như thả rồng, mua, hủy active, rút trận có review giá/hệ quả và xác nhận.|
|D21.39|Ủy quyền|Không dùng xác nhận thừa với thao tác đảo ngược được; nút đóng luôn thấy, không dark pattern.|
|D21.40|Tùy chỉnh|Vùng chạm tối thiểu 48 dp, cách nhau ≥ 8 dp; nút hành động chính 64 dp đặt trong vùng ngón cái góc dưới; thông số D21-Interface-Detail §2. Cập nhật 2026-12-06, thay Ủy quyền.|
|D21.41|Ủy quyền|Text Việt/Anh từ localization key, hỗ trợ mở rộng chữ, số nhóm hàng nghìn, thời gian theo locale.|
|D21.42|Ủy quyền|Hiển thị số tài nguyên rút gọn trên HUD, tap xem số nguyên chính xác; không làm tròn để thanh toán.|
|D21.43|Ủy quyền|Tùy chỉnh âm thanh, chất lượng, giảm chuyển động, rung, tương phản và thông báo; lưu local cho cài đặt visual.|
|D21.44|Ủy quyền|UI pool/reuse list row, virtualization cho roster/chat/catalog; không instantiate toàn bộ dữ liệu.|
|D21.45|Ủy quyền|Update countdown hiển thị theo giây client, event-driven data binding; không poll backend từng frame.|
|D21.46|Ủy quyền|Scene UI tải theo màn, giữ tối thiểu HUD; texture atlas và font fallback giới hạn; không shader nặng chỉ vì menu.|
|D21.47|Ủy quyền|Test 16:9/20:9, notch, chữ dài, font Việt, mất mạng, thao tác nhanh, pin thấp, màu mù, touch.|
|D21.48|Ủy quyền|Đo thao tác lõi: thu hoạch 1–2 chạm, cho ăn batch ≤3, job mới ≤4 sau vào panel; baseline UX.|
|D21.49|Ủy quyền|Alpha ưu tiên tân thủ, đảo, hồ sơ rồng, xây, kho, Học viện, map, PvE; màn online xã hội theo flag.|
|D21.50|Ủy quyền|Mockup và kích thước là thiết kế thử nghiệm, không thay art asset/Unity scene cho đến khi triển khai có đo.|
|D21.51|Tùy chỉnh|Phản hồi tức thì (2026-12-21): thu hoạch một nhà và Thu hoạch tất cả phát hiệu ứng chạm, âm thanh và icon bay ngay khi bấm, không chờ server; kho không bao giờ đầy nên lệnh gần như không bị từ chối. Số dư, kho và nút chỉ đổi theo receipt; lỗi thì icon tan, hiện toast, không trừ lại số đã hiện. Thao tác tốn tài nguyên, không hoàn tác được hoặc tiền trả phí (ấp, nâng cấp, trận, sau này gacha/IAP) vẫn khóa chờ receipt như D21.36.|

## DRAGON_DISCLOSURE_V1 (bổ trợ D21.13–18, D21.23)
Ba lớp: thẻ/đảo tối giản, hồ sơ đơn giản 3 nhóm, 5 tab chi tiết hiện có. Không mất thông tin cần quyết định: giá, odds, điều kiện và hậu quả luôn đầy đủ trước confirm. Tip theo ngữ cảnh, tối đa 2/phiên, không auto equip/spend. [Đặc tả](../06-UX-UI/DRAGON-DISCLOSURE-P1.md).
