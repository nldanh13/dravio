# D11 — Kinh tế và tài nguyên

**Đặc tả đang xây dựng | 2026-12-05 | 50/50 đã chốt.** D11.01–08 khôi phục từ tóm tắt; các lượt còn lại diễn giải từ hội thoại, không phải bản chép nguyên văn. Thông số minh họa và schema/thuật toán đề xuất chưa phải luật. D11.48–50 chốt 2026-12-05. D11.36–39 ưu tiên hơn quy tắc tràn kho cũ. **Đặc tả chi tiết và số liệu:** [D11-Economy-Detail.md](D11-Economy-Detail.md).

## 1. Mô hình tài nguyên (01–06)
Sáu tài nguyên có giá trị độc lập: vàng, thức ăn, gỗ, đá (cơ bản), tinh thể (nâng cao), kim cương (cao cấp). Vật phẩm đặc biệt nằm trong túi đồ. Không bắt buộc kim cương để lấy tinh thể; nguồn tinh thể gồm sản xuất chậm, khai thác, viễn chinh, nhiệm vụ, liên minh, sự kiện, giao thương. Kim cương đến từ shop, nhiệm vụ, thành tựu, khám phá, sự kiện và tiến trình, không tự sản xuất; nguồn miễn phí có kiểm soát. Monetization sau alpha theo định hướng dự án. Đề xuất phân biệt nguồn kim cương mua/miễn phí nội bộ nhưng HUD một số dư. Không tạo tài nguyên khi giao thương/cướp; chỉ đổi quyền sở hữu.

## 2. Công trình và ngưỡng bảo vệ (09–15,25,36–39)
| Công trình | Số lượng tối đa | Chức năng |
|---|---:|---|
| Mỏ vàng |1|Sản xuất vàng|
| Nông trại |1|Sản xuất thức ăn|
| Xưởng gỗ |1|Sản xuất gỗ|
| Mỏ đá |1|Sản xuất đá|
| Công trình tinh thể |1|Sản xuất tinh thể|
| Kho cơ bản |1|Ngưỡng bảo vệ riêng vàng/thức ăn/gỗ/đá|
| Kho tinh thể |1|Ngưỡng bảo vệ tinh thể|
Tổng 7 công trình kinh tế khi mở khóa đủ (9 sau cải tiến 2026-12-05: thêm nông trại và mỏ vàng thứ hai); tên và footprint chưa chốt. Nhà chính cung cấp sức chứa cơ sở, tăng theo cấp/nghiên cứu/tiến trình; cộng ngưỡng kho riêng từng loại, không chia sẻ dung lượng. Kim cương ví độc lập. Không nhân bản công trình theo cấp nhà chính.

**Luật cuối:** sức chứa kho là ngưỡng bảo vệ tuyệt đối, không phải trần số dư. Thu hoạch và hàng khai thác nhập toàn bộ, vượt ngưỡng không giới hạn, dùng bình thường, không hết hạn chỉ vì vượt mức. Không kho phụ. Ví dụ số dư 150.000, ngưỡng 100.000: 100.000 an toàn, 50.000 có rủi ro. Thu thêm 20.000 thì rủi ro 70.000; chi 80.000 còn 90.000 an toàn. Nâng ngưỡng làm giảm phần rủi ro. Các số là minh họa.

**Cải tiến 2026-12-05 (D11.25):** thêm **nông trại thứ hai ở nhà chính cấp 10** (đàn rồng lớn cần nhiều thức ăn hơn) và **mỏ vàng thứ hai ở cấp 18** (chi phí nâng cấp cuối game). Tối đa 9 công trình kinh tế; kho vẫn một mỗi loại. Công trình thứ hai có cấp, đệm nội bộ và một rồng hỗ trợ riêng; thu hoạch hàng loạt gom cả hai. Gỗ, đá, tinh thể giữ một công trình vì nguồn bổ sung đến từ khai thác thế giới.

Chi tiết: [Cải tiến 2026-12-05 §7](IMP-2026-12-05-Improvements.md).

## 3. Sản xuất và lao động (07–08,16–24,38)
Sản xuất cơ sở tự động, cả khi đăng xuất, không cần rồng. Cấp công trình, nghiên cứu, chuyên môn, thuộc tính và kỹ năng phù hợp bổ trợ trong giới hạn. Nguyên tố không ảnh hưởng kinh tế. Công trình nâng cấp dùng cấp cũ đến hoàn thành theo D04.26. Sức chứa nội bộ hữu hạn, theo cấp/loại/năng suất cơ sở/thời gian tích lũy/nghiên cứu. Đầy thì dừng, thu hoạch thì tiếp tục. Không thêm giới hạn thời gian đăng xuất. Thu hoạch thủ công từng công trình hoặc tất cả; chuyển toàn bộ số đã tích lũy vào kho, không tự thu hoạch khi đăng xuất. Nông trại tân thủ tự sản xuất, không cần gieo hạt. Ví dụ giả định 1.000/giờ, đệm 24.000: 8h có 8.000, 24h và 72h đều 24.000.

Mỗi công trình tối đa một rồng; mỗi rồng một nhiệm vụ. Hiệu quả theo thuộc tính tổng hợp, loài/gen/cấp/chuyên môn/kỹ năng/sinh học; không cộng trùng chỉ số hoặc dùng rarity làm hệ số trực tiếp. Năng lượng dùng chung D06, không tạo mana lao động. Hết năng lượng thì rồng nghỉ, sản xuất cơ sở vẫn chạy. Tự luân phiên bằng rồng rảnh hợp lệ, không cần danh sách dự phòng, không kéo rồng đang làm nhiệm vụ khác. Chọn khi vị trí cần bổ sung, không liên tục đổi rồng tối ưu hơn. Giới hạn từng nguồn, giảm dần khi cần, trần tổng theo công trình/giai đoạn. Đề xuất ngừng tiêu hao do lao động khi đệm đầy; ngưỡng nghỉ, trọng số lựa chọn và caps chưa chốt. Ví dụ A +50%, 40 năng lượng, hao 10/h; B +40%, 85 năng lượng, hao 5/h: ở tốc độ cơ sở 1.000/h thì A bổ sung 2.000 trong 4h, B 6.800 trong 17h nếu chưa đầy.

## 4. Khai thác thế giới (26–33)
Nguồn hữu hạn, cấp/loại/trữ lượng/khu vực/điều kiện/tái tạo hoặc tái xuất hiện theo cấu hình. Không mỏ kim cương thông thường. Nguồn thường ưu tiên người đến trước; cá nhân trữ lượng độc lập; cộng đồng cùng khai thác; liên minh chia sẻ thành viên hợp lệ; nguồn đặc biệt/sự kiện theo cấu hình. Không mặc định PvP khi cạnh tranh. Máy chủ xác thực quyền và trữ lượng, không âm khi nhiều yêu cầu đồng thời.

Tối đa 5 chuyến mỗi tài khoản, độc lập đội chiến đấu, không cần thủ lĩnh. Số rồng/chuyến thích ứng theo điều kiện nguồn, tiến trình, nghiên cứu, sức tải; baseline tối đa 3 rồng/chuyến theo D15.18, điều chỉnh qua thử nghiệm D24. Sức tải, tốc độ khai thác, di chuyển và hiệu suất năng lượng là năng lực riêng. Thuộc tính tổng hợp, giống loài, thể hình, cấp, gen, chuyên môn, kỹ năng, nghiên cứu và điều kiện nguồn ảnh hưởng theo cấu hình; không nguyên tố. Không mặc định rồng lớn/cấp cao là tốt nhất. Công thức cộng dồn và đơn vị sức tải chưa chốt.

~~~mermaid
flowchart TD
 A[Chọn nguồn và đội hình] --> B[Kiểm tra rồng, quyền, slot]
 B --> C[Di chuyển]
 C --> D[Xác thực quyền tại nguồn]
 D --> E[Khai thác]
 E --> F{Đầy tải, hết năng lượng, cạn nguồn, mất quyền hoặc thu hồi}
 F -->|Chưa| E
 F -->|Có| G[Trở về]
 G --> H[Nhập toàn bộ hàng]
 H --> I[Giải phóng đội hình và slot]
~~~
Không tự chuyển nguồn hoặc mở chuyến mới. Tiến trình hợp lệ tiếp tục khi đăng xuất. Thời gian đi/về và năng lượng hành trình cần thống nhất D15; không mặc định dịch chuyển tức thời. Đề xuất slot giữ từ xuất phát tới nhập hàng thành công.

## 5. Tràn kho và nguồn khác (11–12,34–39)
D11.34 nhập tự động, D11.35 giải phóng toàn bộ đội. D11.36 F theo lời người chơi: “Hàng dư vẫn để kho nhưng sẽ dễ bị người cướp”. D11.37 không giới hạn hàng khai thác, D11.38 áp thu hoạch nội bộ, D11.39 bảo vệ tuyệt đối trong sức chứa. Vì vậy không giữ hàng dư ở rồng, không khóa rồng, không tạo kho phụ/hàng chờ hoặc dự trữ sức chứa tiếp nhận chuyến khai thác. Nhập hàng một lần và giải phóng cả đội. Nhiệm vụ tiếp theo vẫn kiểm tra điều kiện sinh học.

D11.11–12 vẫn áp nguồn khác: thưởng có thể chờ nhận/hộp thư, hoàn trả bảo toàn quyền sở hữu, giao thương theo điều kiện D17. **Hộp thư không phải kho phụ (chốt 2026-12-21):** tối đa 100 thư; thư có tài nguyên hết hạn sau 14 ngày và khi đó tự nhập kho, không mất tài sản; phần vượt sức chứa theo D11.36, tức không được bảo vệ. Kho đầy không đẩy tài nguyên vào hộp thư: thưởng tài nguyên nhập thẳng như D11.34. Chỉ vật phẩm không cướp được mới vào hộp thư khi túi đầy. Mục đích: không ai giữ tài nguyên trong hộp thư để né ngưỡng bảo vệ khi PvP mở. Chi tiết ở [D11-Detail §6.1](D11-Economy-Detail.md).

## 6. Cướp tài nguyên (39–40)
Chỉ phần vượt ngưỡng có thể bị cướp. Kết quả trận, sức tải, phòng thủ, lá chắn và giới hạn thiệt hại kiểm soát thực nhận. Kim cương không bị cướp; không mất phần trong ngưỡng kể cả phòng thủ thất bại. Cướp là chuyển giao, không mint. Đề xuất giới hạn loot <= min(phần vượt, tải khả dụng, giới hạn trận, giới hạn thiệt hại), tổng nhiều loại không vượt tải. Kiểm tra lại quyền, lá chắn và số dư khi giao dịch. Tỷ lệ và công thức chính thức, bảo vệ khi bị đánh liên tục, thời điểm chốt loot phụ thuộc D13–14. Không áp tỷ lệ minh họa cũ vào game.

## 7. Thanh toán, đặt trước và khôi phục (41–44)
Xây/nghiên cứu/sinh sản/tiến hóa trừ khi bắt đầu; hàng chờ xây/tiến hóa đặt trước 100%; học kỹ năng/mua vật phẩm tức thời khi xác nhận; nâng kỹ năng chỉ vật phẩm tăng cấp theo D10; sinh học theo nhu cầu; giao thương khi xác nhận hợp lệ. Không tự chi kim cương.

Đặt trước vẫn thuộc số dư, chỉ khóa quyền chi tiêu, không tăng ngưỡng bảo vệ. Phần vượt dù đặt trước vẫn có rủi ro; ưu tiên bảo vệ tùy trạng thái/nhiệm vụ nhưng tổng lượng an toàn không đổi. Chi phí đã trừ lúc bắt đầu không bị cướp. Nếu khoản đặt trước thiếu sau cướp: giữ nhiệm vụ, tạm dừng, bổ sung thủ công hoặc tự động có quyền; nhiệm vụ hợp lệ có thể đi trước, ưu tiên lệnh người chơi; hủy nhiệm vụ chờ giải phóng phần còn. Không số dư âm hoặc tự hủy chỉ vì bị cướp. Nhiệm vụ đang chạy không ảnh hưởng do thiếu khoản đặt trước. Không tự lấy khoản đặt trước nhiệm vụ khác. Lệnh trực tiếp hợp lệ, sinh học trong hoạt động tự động, hàng chờ, khẩn cấp và quyền tự động điều phối thứ tự.

Ví dụ tổng 200.000, đặt trước 120.000, ngưỡng 100.000: khả dụng 80.000, rủi ro 100.000. Bị cướp 90.000 còn 110.000; ít nhất 10.000 đặt trước thiếu. Giảm khoản đặt trước hợp lệ và đánh dấu thiếu; không để reserved > balance. Thứ tự phân bổ tổn thất giữa các nhiệm vụ chưa chốt. Hoàn trả theo từng hệ thống, ví dụ xây/tiến hóa đang chạy hoàn 50% theo quyết định trước.

## 8. Cân bằng và giao diện (45–47)

D14.21–30 cụ thể hóa loot chỉ phần vượt ngưỡng, baseline cap 10% phần vượt và giới hạn tải; D17 giao thương là chuyển giao thực giữa người chơi, không đổi tài nguyên với hệ thống. D24 cung cấp baseline kinh tế để mô phỏng, chưa cân chỉnh bằng playtest.
D11.45 A là nội dung tùy chỉnh người chơi, không chuyển đổi trực tiếp tài nguyên, không công trình đổi, không tự đổi khi thiếu. Giao thương D17 riêng. D11.46 D cân bằng theo phiên bản, không AI thời gian thực, không điều chỉnh bí mật theo tài khoản, không tự xóa số dư để cân bằng. Phân biệt nguồn tạo, chuyển giao, tiêu thụ; phân tích mỗi tài nguyên riêng, không đếm trùng lúc chuyển vào kho. Đề xuất tổng hợp chu kỳ theo phiên bản và giai đoạn; thặng dư không tự chứng minh lạm phát giá. Chính sách chuyển tiếp job đang chạy cần chốt.

D11.47 A: HUD chỉ sáu số dư. Không bảng quản lý kinh tế tập trung, biểu đồ/dự báo riêng; giữ thao tác thu hoạch và giao diện chức năng đã chốt. Không tự thêm hiển thị phần vượt/đặt trước hoặc cảnh báo vào HUD. Bố cục, vị trí và rút gọn số theo D21.02/03/42; giữ HUD chỉ sáu số dư. Mẫu số dư minh họa: vàng 145.000, thức ăn 62.000, gỗ 74.000, đá 32.000, tinh thể 8.500, kim cương 1.250.

## 8b. Lịch sử và thông báo (48–49)
**D11.48 D:** người chơi chỉ thấy lịch sử các **sự kiện kinh tế lớn**: bị cướp (ai, khi nào, mất bao nhiêu mỗi loại, phần trong ngưỡng được bảo vệ), hoàn trả (hủy xây/tiến hóa, hệ thống bồi thường) và mua kim cương (biên nhận). Thu hoạch, chi tiêu, sản xuất thường ngày không ghi riêng vì gây rối và tốn lưu trữ. Đề xuất giữ 30 ngày gần nhất, xem trong hồ sơ người chơi; máy chủ vẫn giữ log giao dịch đầy đủ cho hỗ trợ và chống gian lận.

**D11.49 D:** chỉ hai loại thông báo kinh tế: **bị cướp** và **đệm sản xuất đầy** (nông trại, mỏ vàng, xưởng gỗ, mỏ đá, công trình tinh thể). Khi offline, gom thành **tối đa một thông báo đẩy mỗi ngày** (ví dụ "Nông trại và mỏ vàng đã đầy · Bạn bị cướp 1 lần"); tắt được riêng từng loại trong Cài đặt. Không gửi trong giờ ngủ theo múi giờ thiết bị (đề xuất 22:00–8:00). Trong game không có cảnh báo trên HUD (D11.47); kết quả bị cướp hiện một lần ở thẻ tin khi đăng nhập.

## 9. Kỹ thuật và kiểm thử đề xuất (D11.50 A)
**D11.50 A — kiến trúc đơn giản:** một bảng số dư mỗi người chơi, một sổ giao dịch (transaction_receipts) cho mọi thay đổi, khoản đặt trước gắn với job; máy chủ có thẩm quyền, tính theo timestamp và sự kiện, không tick theo giây; không dịch vụ riêng mỗi tài nguyên, không event sourcing dựng lại số dư từ log. Lịch sử D11.48 là một bộ lọc trên sổ giao dịch, không phải bảng riêng.
Dùng transaction chung, máy chủ có thẩm quyền, Unity gửi ý định và hiển thị trạng thái. Timestamp và sự kiện thay đổi, không polling/tick mỗi giây. Chốt sản lượng khoảng cũ trước khi đổi năng suất; xử lý đầy đệm, cạn năng lượng, luân phiên, khai thác/di chuyển theo mốc. Dữ liệu logic đề xuất: resource_definitions, economy_config_versions, player_resource_balances, resource_reservations (liên kết job), production_state, world_resource_nodes, gathering_jobs, transaction_receipts. Tái sử dụng bảng/hệ thống hiện tại khi phù hợp; không schema chính thức. Số dư an toàn = min(balance, protected_capacity); phần rủi ro = max(0,balance-protected_capacity); khả dụng = balance-reserved. Bảo đảm số nguyên, không âm, idempotency, khóa giao dịch, kiểm tra phiên. “Không giới hạn” là không trần gameplay cho hai nguồn đã chốt, vẫn cần kiểu dữ liệu/kiểm tra tràn số. Không tạo dịch vụ trả phí.

Kiểm thử đề xuất:
- Thu hoạch tràn kho 2 lần cùng request chỉ nhận một lần; đệm hữu hạn, sản xuất tiếp khi trống.
- Hàng về nhập đủ, giải phóng rồng kể cả kho đầy, không vượt 5 chuyến, không tự khởi hành lại.
- Hai người khai thác chung không âm trữ lượng; điều kiện quyền theo nguồn.
- Bảo vệ tuyệt đối phần trong ngưỡng, kim cương; hai raid đồng thời không cướp trùng.
- Đặt trước không tăng bảo vệ; cướp gây thiếu phải giữ job, không số dư âm; hủy giải phóng đúng khoản còn.
- Đăng xuất dài không tích lũy vượt đệm; reconnect đúng mốc năng lượng/luân phiên.
- Không chuyển đổi trực tiếp, không nguyên tố tác động kinh tế; HUD chỉ số dư.
- Tải máy chủ/Android chưa đo; không coi thiết kế là implementation.

## 10. Truy vết quyết định
|ID|Chọn|Nội dung|
|---|---|---|
|D11.01|E|Kinh tế đa tầng: sản xuất, lao động, khai thác, lưu trữ, tiêu thụ, chuyển giao, cân bằng; không AI kinh tế thời gian thực.|
|D11.02|D|Sáu tài nguyên cố định: vàng, thức ăn, gỗ, đá, tinh thể, kim cương; vật phẩm đặc biệt thuộc túi đồ.|
|D11.03|C|Ba nhóm: cơ bản (vàng/thức ăn/gỗ/đá), nâng cao (tinh thể), cao cấp (kim cương).|
|D11.04|E|Nguồn cung theo tài nguyên: sản xuất, rồng hỗ trợ, khai thác, viễn chinh, nhiệm vụ, thành tựu, liên minh, sự kiện, giao thương.|
|D11.05|E|Tinh thể từ sản xuất chậm, khai thác, viễn chinh, nhiệm vụ, liên minh, sự kiện, giao thương; đường F2P, không bắt buộc kim cương.|
|D11.06|E|Kim cương từ shop, nhiệm vụ, thành tựu, khám phá, sự kiện, tiến trình; nguồn miễn phí có kiểm soát, không tự sản xuất.|
|D11.07|E|Sản xuất tự động theo cấp công trình, rồng, kỹ năng, nghiên cứu, chuyên môn, sinh học và giới hạn; không nguyên tố.|
|D11.08|D|Thu hoạch thủ công từng công trình hoặc toàn bộ; tích lũy tại công trình khi đăng xuất; tràn kho theo D11.38.|
|D11.09|D|Kho theo nhóm: kho cơ bản, kho tinh thể, ví kim cương độc lập.|
|D11.10|C|Sức chứa riêng theo từng tài nguyên; từ D11.39 là ngưỡng bảo vệ.|
|D11.11|E|Xử lý vượt sức chứa theo nguồn; D11.36–38 thay quy tắc giữ hàng sản xuất/khai thác tại nguồn; thưởng/hoàn trả/giao thương xử lý riêng.|
|D11.12|E|Lưu trữ tạm theo nguồn, thời hạn, sức chứa, quyền sở hữu; từ D11.36 không còn hàng khai thác chờ nhập kho. Hộp thư tối đa 100 thư, thư tài nguyên hết hạn 14 ngày thì tự nhập kho; tài nguyên không bao giờ tràn vào hộp thư (chốt 2026-12-21).|
|D11.13|E|Sức chứa cơ sở theo nhà chính, nghiên cứu, tiến trình và loại tài nguyên; cộng sức chứa kho.|
|D11.14|A|Tối đa một kho cơ bản và một kho tinh thể; không kho kim cương.|
|D11.15|E|Sức chứa tăng theo cấp, nhu cầu, tiến trình, nghiên cứu và cân bằng.|
|D11.16|E|Năng suất tăng theo cấp, loại tài nguyên, nhu cầu, tiến trình, nghiên cứu, giới hạn.|
|D11.17|E|Sức chứa nội bộ theo cấp, năng suất cơ sở, loại tài nguyên, thời gian tích lũy, nghiên cứu và cân bằng.|
|D11.18|A|Không giới hạn thời gian sản xuất khi đăng xuất; dừng khi đầy đệm nội bộ.|
|D11.19|A|Tối đa một rồng hỗ trợ mỗi công trình sản xuất; không rồng vẫn chạy cơ sở.|
|D11.20|E|Hiệu quả lao động theo loài, gen/tiềm năng, cấp, thuộc tính, chuyên môn, kỹ năng, sinh học; không trực tiếp theo rarity/nguyên tố.|
|D11.21|E|Tiêu hao năng lượng sinh học theo công việc, cường độ, thể chất, chuyên môn, kỹ năng và trạng thái; không năng lượng lao động riêng.|
|D11.22|C|Tự động luân phiên; chọn rồng rảnh hợp lệ, không lấy rồng đang làm nhiệm vụ khác.|
|D11.23|E|Chọn lao động theo khả dụng, năng lượng, năng suất, chuyên môn, kỹ năng và hiệu suất; chỉ chọn khi cần bổ sung.|
|D11.24|E|Giới hạn từng nguồn bổ trợ, tránh trùng, giảm dần khi cần, trần theo công trình/giai đoạn.|
|D11.25|Tùy chỉnh|Mỗi tài nguyên sản xuất một công trình; ngoại lệ nông trại thứ hai ở nhà chính cấp 10 và mỏ vàng thứ hai ở cấp 18; hai kho giữ một mỗi loại; tối đa 9 công trình kinh tế. Cập nhật Cải tiến 2026-12-05, thay A.|
|D11.26|E|Nguồn khai thác hữu hạn theo loại, khu vực, cấp, tái tạo/tái xuất hiện; không mỏ kim cương thông thường.|
|D11.27|E|Phân cấp điểm theo loại, cấp, trữ lượng, khu vực, điều kiện, tiến trình thế giới.|
|D11.28|E|Quyền khai thác theo nguồn: thường người đến trước, cá nhân độc lập, cộng đồng đồng thời, liên minh chia sẻ, đặc biệt/sự kiện cấu hình; không mặc định PvP.|
|D11.29|E|Quy mô đội khai thác theo nguồn, điều kiện, sức tải, nghiên cứu, tiến trình; độc lập viễn chinh, không cần thủ lĩnh.|
|D11.30|C|Tối đa năm chuyến khai thác đồng thời mỗi tài khoản.|
|D11.31|E|Sức tải theo loài, thể hình, gen, cấp/thuộc tính, chuyên môn, kỹ năng, nghiên cứu, giới hạn; độc lập tốc độ, không nguyên tố.|
|D11.32|E|Tốc độ khai thác theo cá thể, đội hình, nguồn, nghiên cứu, sinh học, giới hạn; không nguyên tố.|
|D11.33|A|Tự động về khi đầy tải, hết năng lượng, cạn nguồn hoặc mất quyền; thu hồi theo lệnh; không tự chuyển nguồn hoặc mở chuyến mới.|
|D11.34|A|Tự động nhập kho khi trở về; nhập toàn bộ kể cả vượt ngưỡng theo D11.36–37; không công trình nhận hàng riêng.|
|D11.35|B|Giải phóng toàn bộ đội hình khi về; hàng dư vào kho theo D11.36.|
|D11.36|F|Tùy chỉnh: hàng dư vẫn để kho nhưng dễ bị cướp; không kho phụ/số dư hàng chờ riêng; dùng bình thường.|
|D11.37|A|Không giới hạn lượng hàng khai thác vượt sức chứa; không hết hạn vì vượt mức.|
|D11.38|B|Thu hoạch toàn bộ tài nguyên sản xuất không giới hạn theo kho chính; đệm công trình vẫn hữu hạn.|
|D11.39|A|Bảo vệ tuyệt đối trong sức chứa; chỉ phần vượt ngưỡng có thể bị cướp; kim cương không bị cướp.|
|D11.40|E|Cướp theo phần vượt ngưỡng, kết quả trận, sức tải, phòng thủ, lá chắn, giới hạn thiệt hại; chuyển giao, không tạo mới.|
|D11.41|E|Thanh toán theo hoạt động: có thời gian khấu trừ lúc bắt đầu, hàng chờ xây/tiến hóa đặt trước 100%, tức thời khi xác nhận, sinh học theo nhu cầu; nâng kỹ năng bằng vật phẩm.|
|D11.42|E|Đặt trước vẫn thuộc số dư, không tăng bảo vệ; phần vượt ngưỡng có thể bị cướp, ưu tiên theo trạng thái/nhiệm vụ; chi phí đã trừ không bị cướp.|
|D11.43|E|Khôi phục hàng chờ thích ứng: giữ nhiệm vụ thiếu, tạm dừng, bổ sung có quyền, cho nhiệm vụ hợp lệ đi trước, ưu tiên người chơi, hủy giải phóng phần còn.|
|D11.44|E|Ưu tiên tài nguyên theo quyền sử dụng, lệnh hợp lệ, sinh học, hàng chờ, khẩn cấp, quyền tự động; không tự tiêu kim cương hay khoản đặt trước khác.|
|D11.45|A|Tùy chỉnh theo lời người chơi: không chuyển đổi trực tiếp giữa sáu tài nguyên, không công trình chuyển đổi, không tự bù thiếu; giao thương D17 riêng.|
|D11.46|D|Cân bằng theo phiên bản: tổng hợp định kỳ, cấu hình chung, không AI/điều chỉnh bí mật từng tài khoản, không tự xóa số dư.|
|D11.47|A|Thanh tài nguyên đơn giản chỉ hiển thị số dư sáu loại; không bảng kinh tế tập trung, biểu đồ/dự báo riêng; giữ thao tác thu hoạch.|
|D11.48|D|Chỉ ghi lịch sử sự kiện kinh tế lớn cho người chơi: bị cướp, hoàn trả, mua kim cương; thu hoạch/chi tiêu thường không ghi riêng; máy chủ giữ log giao dịch.|
|D11.49|D|Chỉ thông báo khi bị cướp hoặc đệm sản xuất đầy; gom tối đa một thông báo đẩy mỗi ngày, tắt được; không cảnh báo trên HUD.|
|D11.50|A|Kiến trúc đơn giản: một bảng số dư, một sổ giao dịch, đặt trước gắn job; máy chủ có thẩm quyền, timestamp/sự kiện, không tick theo giây, không dịch vụ riêng mỗi tài nguyên.|

## 11. Chưa chốt
Tên/footprint và bảng số từng cấp, ngưỡng/tỷ lệ loot, các nguồn thưởng/giao thương, công thức sức tải, tốc độ, tiêu hao, ưu tiên đặt trước, khung giờ không gửi thông báo. Không tự chọn.


## Phụ lục thử nghiệm chống lạm phát

[D11-ANTI-INFLATION.md](D11-ANTI-INFLATION.md) bổ trợ D11.46/50, D17 và D24; chưa phải luật đã chốt, module P4 tắt, không thay đổi quyết định hiện hành.
