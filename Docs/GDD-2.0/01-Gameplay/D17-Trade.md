# D17 — Giao thương

**Đặc tả bottom-up 2026-12-05 | 50 quyết định được ủy quyền.** Giữ 547 quyết định trước đó trên main. Số liệu mới là baseline thử nghiệm D24; chưa triển khai, chưa kiểm thử runtime.

## Luồng, phụ thuộc và ngoại lệ

Ví dụ: A bán 1.000 gỗ giá 2 vàng/đơn vị, B mua 500 gỗ; B trả 1.000 vàng, A nhận 950 vàng, 50 vàng sink (5%). Tổng gỗ hai người không đổi. Nếu listing bị loot thiếu, commit thất bại không mất tiền buyer. Không NPC tự mua gỗ hoặc đổi 1.000 gỗ thành vàng. Tách D07.45 thành hợp đồng hai phía, seed kết quả chốt một lần.

## Truy vết luật gameplay và kỹ thuật
|ID|Chọn|Quyết định|
|---|---|---|
|D17.01|Ủy quyền|Giao thương là chuyển giao tài sản giữa tài khoản hợp lệ; không đổi trực tiếp tài nguyên với hệ thống theo D11.45.|
|D17.02|Ủy quyền|Mở giao thương khi liên kết tài khoản, nhà chính 10, hoàn thành hướng dẫn và profile khu vực cho phép.|
|D17.03|Ủy quyền|Không bắt buộc giao thương để lên nhà chính, nghiên cứu, lai hoặc tiến hóa; có nguồn PvE/sản xuất thay thế.|
|D17.04|Ủy quyền|Giao diện chợ chung trong bản đồ/menu, không bắt buộc xây thêm công trình; alpha mặc định tắt market thực.|
|D17.05|Ủy quyền|Hàng được bán ban đầu chỉ gỗ, đá, thức ăn, tinh thể với vàng làm phương tiện thanh toán giữa người chơi.|
|D17.06|Ủy quyền|Không giao dịch kim cương, rồng, trứng, trang bị, Tinh hoa, sách kỹ năng hoặc vật phẩm gắn tài khoản trong market đầu.|
|D17.07|Ủy quyền|Vàng thanh toán từ tài khoản người mua, không hệ thống tạo vàng từ tài nguyên; phí là sink.|
|D17.08|Ủy quyền|Đăng bán theo loại, lượng, đơn giá, tổng tiền và hết hạn; chỉ các đơn giá trong biên cấu hình theo phiên bản.|
|D17.09|Ủy quyền|Giá theo bảng biên công khai theo tier/version, không định giá cá nhân/AI thời gian thực.|
|D17.10|Ủy quyền|Mỗi tài khoản tối đa 5 listing hoạt động và 10 giao dịch thành công/ngày baseline; cap tổng giá trị theo nhà chính.|
|D17.11|Ủy quyền|Lô nhỏ tối thiểu và bước lượng theo tài nguyên, không flood hàng 1 đơn vị.|
|D17.12|Ủy quyền|Listing đặt trước hàng trong cùng số dư, không kho riêng/escrow bảo vệ; hàng vượt vẫn có thể bị loot D11.42.|
|D17.13|Ủy quyền|Đăng chỉ khi số dư khả dụng đủ, không dùng phần giữ chỗ của job khác hoặc tiền premium.|
|D17.14|Ủy quyền|Khi bị cướp làm thiếu lượng đặt, listing chuyển blocked/giảm phần hợp lệ có xác nhận cấu hình; không bán lượng không có.|
|D17.15|Ủy quyền|Hủy listing giải phóng phần còn lại ngay, không mất tài sản; listing hết hạn sau 24h tự giải phóng.|
|D17.16|Ủy quyền|Phí đăng bằng vàng nhỏ và hiển thị trước, không hoàn khi tự hủy; không phí nếu lỗi hệ thống chưa tạo listing.|
|D17.17|Ủy quyền|Phí giao dịch 5% vàng người bán nhận baseline, làm tròn nhất quán; không nhận phí bằng kim cương.|
|D17.18|Ủy quyền|Mua hiển thị giá tổng, lượng và phí trước xác nhận; không tự mua khi giá thay đổi.|
|D17.19|Ủy quyền|Có thể mua một phần lô theo bước lượng, giá đơn không đổi; giao dịch đồng thời không bán vượt stock.|
|D17.20|Ủy quyền|Matching bằng ID listing và revision; khóa người bán/người mua theo thứ tự để tránh deadlock.|
|D17.21|Ủy quyền|Commit chuyển hàng/vàng và phí nguyên tử, kiểm tra profile/ownership/limits/revision, không tin giá từ client.|
|D17.22|Ủy quyền|Nhận hàng ngay vào kho chính kể cả vượt bảo vệ, UI cảnh báo trước; không có chuyến chờ hàng để né loot.|
|D17.23|Ủy quyền|Không cần đoàn vận chuyển cho giao dịch thị trường chuẩn; vận chuyển dịch vụ D15 chỉ nếu module đặc biệt được mở sau.|
|D17.24|Ủy quyền|Mỗi giao dịch có receipt ID duy nhất; retry trả lại kết quả, không double debit/credit.|
|D17.25|Ủy quyền|Không giao dịch với chính mình hoặc tài khoản cùng chủ xác định; cấm chuyển vòng để farm phí/reward.|
|D17.26|Ủy quyền|Không có đấu giá, tiền thật, cash-out, nợ, margin, vay, cược hoặc NFT; chỉ tài sản trong game.|
|D17.27|Ủy quyền|Không quà tặng tài nguyên tự do hoặc giao dịch ngoài biên giá, không chat để thỏa thuận tiền ngoài game.|
|D17.28|Ủy quyền|Không API tìm theo tài khoản người bán trong chợ công khai alpha; phân trang theo giá/thời gian, ID seller hạn chế.|
|D17.29|Ủy quyền|Chợ giới hạn vùng/shard tương thích chính sách; không lách vùng bằng thay ngôn ngữ hoặc IP.|
|D17.30|Ủy quyền|Lịch sử giao thương tối giản receipt gần đây, phục vụ khiếu nại, không biểu đồ kinh tế riêng D11.47–48.|
|D17.31|Ủy quyền|Lai giữa người chơi là hợp đồng dịch vụ riêng D07.45, không mua/bán cá thể bố mẹ.|
|D17.32|Ủy quyền|Chủ hợp đồng chọn một rồng hợp lệ mỗi bên, chủ trứng, phí vàng nếu có và điều kiện xem trước.|
|D17.33|Ủy quyền|Chỉ chủ trứng được nhận đúng một trứng, bố mẹ giữ nguyên chủ; phí không mua được gen chính xác.|
|D17.34|Ủy quyền|Cả hai xác nhận cùng revision/chi phí/điều kiện, hệ thống khóa hai rồng nguyên tử trước job.|
|D17.35|Ủy quyền|Hợp đồng chờ xác nhận 24h, một bên rút được trước khi start; không giữ rồng vĩnh viễn khi bên kia vắng.|
|D17.36|Ủy quyền|Khi bắt đầu, thanh toán phí và chi phí lai theo snapshot, thành công hợp lệ 100% ra một trứng, RNG chỉ đặc điểm.|
|D17.37|Ủy quyền|Chủ trứng hết chỗ đảo vẫn nhận trứng vào kho D07/D05; không nở vượt cap, không mất trứng.|
|D17.38|Ủy quyền|Cả hai xem kết quả được phép theo D07, không lộ gen chưa khám phá hoặc thông tin riêng chủ kia.|
|D17.39|Ủy quyền|Job lai lỗi hệ thống hoàn chi phí và mở khóa đúng hai rồng; không tạo trứng hai lần, không reroll khi đã commit.|
|D17.40|Ủy quyền|Không bán xác suất/đột biến bảo đảm bằng tiền, không chọn kết quả chính xác, không chuyển quyền sở hữu rồng.|
|D17.41|Ủy quyền|Dịch vụ lai chỉ khi cả hai profile cho phép; giới hạn 1 hợp đồng active/account và cooldown theo D07.|
|D17.42|Ủy quyền|UI market gồm danh sách, lọc, bán, receipt, báo lỗi; contract lai ở trung tâm lai, không lẫn với chợ.|
|D17.43|Ủy quyền|Rate limit request và giới hạn listing, server price bounds; không poll toàn thị trường.|
|D17.44|Ủy quyền|Log kỹ thuật phát hiện giao dịch vòng, tài khoản liên quan, hành vi bất thường; flag để review, không auto tịch thu tùy tiện.|
|D17.45|Ủy quyền|Khi market tạm tắt, hủy listing và giải phóng phần giữ chỗ; hợp đồng đã start hoàn thành an toàn hoặc refund.|
|D17.46|Ủy quyền|Region feature off: nút ẩn hoặc ghi lý do, mọi nguyên liệu và chức năng lõi có tuyến NPC/PvE không yêu cầu mua.|
|D17.47|Ủy quyền|Schema listing/reservation/receipt/contract với khóa uniqueness; chỉ service RPC được mutation.|
|D17.48|Ủy quyền|Test race 2 buyer, loot khi listing, expiry, rounding fee, retry, cap, vùng, tự mua và contract hai bên xác nhận.|
|D17.49|Ủy quyền|Beta mở market tài nguyên cơ bản trước, tinh thể/lai sau kiểm tra chống lạm dụng; không bật tiền thật.|
|D17.50|Ủy quyền|Mọi giới hạn/biên giá là cấu hình D24; pháp lý từng vùng phải được xác nhận trước rollout.|

## MARKET_LIQUIDITY_V1 / BREEDING_MARKET_V1 (ứng viên)
[Đặc tả](../00-Product/SYSTEM-REVIEW-V2.md): HQ10 chuyên môn hóa tự nguyện, buy order giữ chỗ, thử thanh khoản, bảng tìm đối tác lai chỉ dữ liệu đã khám phá. P3 tắt; luật hiện hành không đổi.
