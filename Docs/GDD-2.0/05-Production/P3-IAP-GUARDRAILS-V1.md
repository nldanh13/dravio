# Luật chặn trước cho P3 (PvP, liên minh, chat công cộng) và cổng IAP

**Trạng thái:** đề xuất, chưa bật. Chốt ngày 21/12/2026 từ đợt rà soát rủi ro thứ ba. P1 vẫn là chơi một mình, không PvP, không IAP, chỉ Android ([CURRENT](../../CURRENT.md) §2). Mỗi mục dưới đây là **điều kiện phải có trước khi bật** tính năng tương ứng, không phải việc làm trong P1.

| Mã | Mục | Bật cùng | Tình trạng hiện tại |
|---|---|---|---|
| G3.01 | Tập kết không được dùng làm chỗ giấu quân | PvP đánh đảo (P3) | Tập kết ở realm thử là PvE đánh Vệ Binh, chỉ lấy ảnh chụp lực chiến, không giữ rồng (`Backend/Realm/alliance.mjs`) |
| G3.02 | Liên kết tọa độ, ghim chiến thuật, bảng tập kết | Bản đồ chung (P2/P3) | Chưa có tọa độ đảo chung (`Backend/Realm/OPERATIONS.md`) |
| G3.03 | Đài Vinh Danh và cosmetic uy tín | League hoặc mùa (P3), cosmetic sau cổng soft launch | League V1 có huy hiệu mùa, chưa có Đài |
| G3.04 | Cấm ngầm (shadow-mute) ở kênh Thế giới | Kênh Thế giới (P3b) | Đã có ngưỡng Nhà chính 6 + 3 ngày tuổi ([CH01](../08-Chat/CH01-Scope-Channels.md) §3) |
| G3.05 | Đình chiến sau bảo trì | PvP đánh đảo (P3) | Chưa có cơ chế đóng băng giờ chiến tranh |
| G3.06 | Đồng bộ giá Store và Webshop | Webshop MoR | Không có IAP |
| G3.07 | Giấy phép khu vực và lọc cấm vận | Phát hành ngoài nhóm thử / Webshop | G1 đã ghi trong [RESEARCH 2026-12-05](../Research/RESEARCH_2026-12-05.md) |
| G3.08 | Phễu thanh toán 5 bước | IAP thật | Mới có `diamond_spent` ([KPI](../03-Tech/KPI_ANALYTICS.md)) |
| G3.09 | Thẻ tháng là gói tiêu hao, không gia hạn tự động | IAP thật | Không có IAP. Duy Anh chốt 21/12/2026 (đợt rủi ro 6) |
| G3.10 | Sổ SKU chỉ thêm, không xóa hay dùng lại | IAP thật | Không có catalog SKU. Duy Anh chốt 21/12/2026 |
| G3.11 | Đền bù bảo trì theo tuổi vương quốc | Vương quốc mở công khai | Chưa có cơ chế gửi đền bù idempotent ([OPERATIONS](../../../Backend/Realm/OPERATIONS.md)). Duy Anh chốt 21/12/2026 |
| G3.12 | Nhãn vai trò rồng, hệ số PvE/PvP tách riêng | PvP 5v5 hoặc chế độ PvE diện rộng mới (P3) | Duy Anh chốt 21/12/2026 (đợt rủi ro 7). Chưa có nhãn trên thẻ rồng |
| G3.13 | Lò Chuyển Hóa vật phẩm hết công dụng | Túi đồ có vật phẩm không còn dùng được (P3) | Duy Anh chốt 21/12/2026 (đợt rủi ro 7). Chưa có |

## G3.01 Tập kết không giấu quân
- Rồng đã gửi vào một cuộc tập kết **vẫn thuộc phòng thủ của đảo** cho tới lúc đoàn thật sự xuất phát. Nếu đảo bị đánh trong giờ chuẩn bị, rồng đó tham gia phòng thủ và chịu thương vong như rồng ở nhà.
- Hết giờ chuẩn bị mà chưa đủ số đội tối thiểu thì cuộc tập kết **tự hủy**, rồng về đảo ngay, không có thời gian bay về.
- Giờ chuẩn bị tối đa 10 phút với mục tiêu người chơi. Mục tiêu NPC hoặc đảo bỏ hoang không có tập kết dài.
- Không tính tập kết là "đảo trống" khi tính thiệt hại hay chiến lợi phẩm.

## G3.02 Công cụ chỉ huy bản đồ
- Liên kết tọa độ trong chat và thư dạng `[K:<vương quốc> X:<x> Y:<y>]`, máy chủ kiểm khi gửi (tọa độ có thật, cùng vương quốc), chạm để camera bay tới. Không cho liên kết ra ngoài game (vẫn theo [CH03](../08-Chat/CH03-Safety-Moderation.md) §2.3).
- Ghim chiến thuật của R4/R5: Tấn công, Phòng thủ, Tập trung; mỗi liên minh tối đa 5 ghim, có đồng hồ đếm ngược, tự gỡ khi hết giờ, ghi audit.
- Bảng tập kết toàn liên minh: danh sách cuộc đang chạy, mục tiêu, số đội, giờ xuất phát; chạm để nhảy tới.

## G3.03 Vinh danh không phá cân bằng
- Đài Vinh Danh trên bản đồ vương quốc khắc tên liên minh và thủ lĩnh vô địch mỗi mùa, giữ vĩnh viễn kể cả khi bản đồ reset.
- Cosmetic uy tín (vỏ đảo, vệt bay của đàn rồng, khung chat) **không cộng chỉ số nào**, kể cả "rất nhỏ". Lý do: [CURRENT](../../CURRENT.md) §2 cấm bán sức mạnh; chỉ số nhỏ vẫn cộng dồn và thành lý do phải nạp trong PvP.
- Phần thưởng vô địch là danh hiệu, khung, hiệu ứng; không cộng Kim cương đủ để đổi lấy sức mạnh.

## G3.04 Cấm ngầm ở kênh Thế giới
- Tài khoản bị đánh dấu spam (bộ lọc liên kết/rao bán, tốc độ, hoặc 3 báo cáo theo [CH03](../08-Chat/CH03-Safety-Moderation.md) §6.2) chuyển sang **shadow-mute**: tin của họ vẫn hiện thành công với chính họ, nhưng máy chủ không phát cho người khác.
- Chỉ áp ở kênh Thế giới và thẻ tuyển. Chat liên minh, nhóm và tin riêng dùng hình phạt công khai theo §5, vì người quen sẽ nhận ra và khiếu nại được.
- Ghi `game.chat_sanctions` với `reason_code = shadow_mute`, có audit; tự hết sau 7 ngày; đội kiểm duyệt xem lại được. Người bị nhầm có thể khiếu nại như các hình phạt khác.
- Giữ ngưỡng gửi hiện có: Nhà chính ≥ 6, tài khoản ≥ 3 ngày tuổi, đã đồng ý quy tắc.

## G3.05 Đình chiến sau bảo trì
- Mỗi lần mở lại vương quốc sau bảo trì hoặc gộp vương quốc: **Đình chiến 30 phút** (60 phút nếu bảo trì trên 60 phút). Máy chủ từ chối mọi lệnh xuất kích PvP; tập kết PvE và hoạt động trong đảo vẫn chạy.
- Đồng hồ đình chiến tính theo giờ máy chủ, hiện ở HUD và thông báo hệ thống. Lệnh PvP đã nhận trước bảo trì được hoàn rồng về đảo, không xử lý trận.
- Bật trong `ops.mjs` cùng thao tác mở lại, không phụ thuộc người trực nhớ làm tay.

## G3.06 Đồng bộ giá Store và Webshop
- Webshop MoR giữ ưu đãi mục tiêu 5–10% so với giá Store cùng gói, theo từng quốc gia.
- Mỗi tuần và mỗi khi Apple/Google công bố đổi bậc giá: chạy bảng so giá (giá Store theo quốc gia × giá Webshop), cảnh báo khi ưu đãi < 0% hoặc > 15%.
- Theo dõi riêng các nước hay đổi bậc giá: Nhật Bản, khu vực EU, Anh, Thổ Nhĩ Kỳ, Việt Nam.

## G3.07 Giấy phép khu vực và cấm vận
- Việt Nam: game trực tuyến có thanh toán cần giấy phép G1 và quyết định phê duyệt nội dung; giới hạn giờ chơi cho người dưới 18 tuổi (Nghị định 147/2024). Trung Quốc cần mã ISBN qua nhà phát hành nội địa.
- Lộ trình đề xuất: phát hành quốc tế trước, rồi phát hành bản nội địa qua đối tác có giấy phép. Không tự phát hành thẳng ở thị trường cần giấy phép.
- Webshop: bật lọc địa lý chặn các vùng trong danh sách cấm vận OFAC (và danh sách của đối tác MoR) trước khi nhận thanh toán đầu tiên. Danh sách lấy từ đối tác MoR, rà mỗi quý.

## G3.08 Phễu thanh toán
Event do client phát cho bước UI, máy chủ phát cho bước có biên nhận; trường chung theo [KPI](../03-Tech/KPI_ANALYTICS.md) §2.

| Bước | Event | Nguồn | Trường riêng |
|---|---|---|---|
| 1 | `shop_opened` | Client | `entry_point` |
| 2 | `offer_viewed` | Client | `sku`, `price_tier`, `currency`, `placement` |
| 3 | `purchase_clicked` | Client | `sku`, `channel` (store, webshop) |
| 4 | `checkout_opened` | Client | `sku`, `channel` |
| 5 | `purchase_completed` / `purchase_failed` | Máy chủ | `sku`, `channel`, `receipt_id`, `error_code` |

- Rớt nhiều ở bước 2 → 3: xem lại giá trị gói và thời điểm hiện ưu đãi.
- Rớt nhiều ở bước 3 → 5: ma sát thanh toán (lỗi thẻ, thiếu ví điện tử địa phương); cân nhắc đẩy Webshop.
- Không gửi số thẻ, email hay token thanh toán vào analytics.

## G3.09 Thẻ tháng tiêu hao
- Thẻ tháng bán dưới dạng gói tiêu hao (consumable) 30 ngày, không dùng subscription gia hạn tự động, để tránh trạng thái Grace Period, Billing Retry, Account Hold và tranh chấp trừ tiền ngầm.
- Mua thêm thì cộng dồn ngày, tối đa 180 ngày còn lại; quá mức thì không cho mua.
- Cùng một định nghĩa cấp phát cho Google Play và Webshop. Nội dung thẻ tuân theo "không bán sức mạnh": tiện ích và mỹ phẩm.

## G3.10 Sổ SKU bất biến
- Không bao giờ xóa hay dùng lại `product_id` trên Store hoặc Webshop.
- Gói ngừng bán chỉ gắn `archived` để ẩn khỏi cửa hàng; định nghĩa cấp phát trên máy chủ giữ vĩnh viễn để xử lý giao dịch treo, xác thực biên nhận cũ, hoàn tiền và đối soát tháng.
- Khi có catalog SKU: CI so với bản trước, hỏng nếu một SKU biến mất hoặc đổi nội dung cấp phát.

## G3.11 Đền bù theo tuổi vương quốc
- Quà đền bù sự cố tính theo tuổi vương quốc (số ngày từ khi mở) hoặc cấp lõi đảo, không phát cùng một lượng lớn Đá Quý cho mọi server.
- Vương quốc mới ưu tiên vật phẩm tiện ích: tăng tốc, khiên, thể lực.
- Gửi qua cơ chế đền bù idempotent có audit, một lần cho mỗi tài khoản và mỗi sự cố.

## G3.12 Nhãn vai trò rồng và hệ số theo ngữ cảnh
Duy Anh chốt 21/12/2026.
- Thẻ rồng (danh sách, chi tiết, chọn đội) hiện 1–2 nhãn vai trò: **Thủ Bão**, **Đánh Boss**, **Công Thành**, **Đồn Trú**. Nhãn suy ra từ catalog kỹ năng có sẵn (diện rộng, đơn mục tiêu, sát thương công trình, phòng thủ), không thêm chỉ số mới, không cần dữ liệu tay cho từng loài.
- Khi PvP mở: hệ số kỹ năng tách theo ngữ cảnh PvE và PvP trong catalog, để rồng mạnh ở một chế độ vẫn có chỗ dùng ở chế độ kia. Đổi hệ số là thay đổi cân bằng, phải qua hồi quy D24.
- Không bán rồng hay sức mạnh; nhãn chỉ để người chơi chọn đội.

## G3.13 Lò Chuyển Hóa
Duy Anh chốt 21/12/2026.
- Đổi vật phẩm **không còn công dụng** (nguyên liệu nâng sao của rồng đã tối đa, xu sự kiện hết hạn, bản vẽ công trình đã vượt cấp) thành bụi nâng cấp theo tỷ lệ cố định trong catalog.
- Không bao giờ nhận rồng hay trứng: rồng thừa vẫn theo luồng thả/bảo tồn [D05](../01-Gameplay/D05-Dragon-Roster-Preservation.md). Không đổi ra vé quay hay tiền premium. Không có vật phẩm nào chỉ bán được để mang vào lò.
- Ledger ghi một dòng trừ và một dòng cộng cùng `request_id`; kiểm theo audit kinh tế sáu tài nguyên trước khi bật, để lò không thành nguồn mint.
