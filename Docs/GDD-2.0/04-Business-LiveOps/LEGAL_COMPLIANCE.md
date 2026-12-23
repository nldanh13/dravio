# Pháp lý và tuân thủ

**Trạng thái:** đề xuất, cần luật sư xác nhận trước khi nộp hồ sơ hoặc phát hành. Thông tin tham khảo; đối chiếu [NĐ 147](https://vanban.chinhphu.vn/?classid=1&docid=211654&pageid=27160&typegroupid=4) và [NĐ 116/2026](https://vanban.chinhphu.vn/?docid=217549&pageid=27160), thủ tục hiện hành trước rollout. Bổ sung cho mô-đun tuân thủ theo khu vực ([MASTER §6a](../MASTER_GDD.md)) và D23.36–37.

## 1. Việt Nam — Nghị định 147/2024/NĐ-CP

### 1.1 Phân loại
| Loại | Định nghĩa | Thủ tục | Wings to Light |
|---|---|---|---|
| G1 | Nhiều người chơi tương tác với nhau qua máy chủ | Giấy phép G1 và quyết định phát hành từng game | Có thể khi bật tương tác liên UID (kể cả cấu trúc/gián tiếp); cần phân loại theo chức năng thực tế |
| G2 | Người chơi chỉ tương tác với máy chủ | Giấy chứng nhận và thông báo phát hành | Ứng viên P0–P2 nếu chỉ tương tác với server; cần xác nhận, không miễn thủ tục |

Nguồn: [LuatVietnam](https://luatvietnam.vn/linh-vuc-khac/kinh-doanh-tro-choi-dien-tu-tren-mang-883-100134-article.html).

### 1.2 Điều kiện G1 ảnh hưởng thiết kế
Nguồn: [Điều 39](https://thuviennhadat.vn/phap-luat/de-duoc-cap-giay-phep-tro-choi-dien-tu-g1-can-dap-ung-dieu-kien-gi-605366.html).

| Điều kiện | Ảnh hưởng | Thay đổi đề xuất |
|---|---|---|
| Doanh nghiệp Việt Nam có ngành nghề trò chơi, có tên miền | Pháp nhân | Lập công ty trước khi phát hành tại Việt Nam |
| Lưu tại Việt Nam họ tên, ngày sinh, số điện thoại Việt Nam của người chơi; xác thực bằng số điện thoại Việt Nam | Xung đột với đăng nhập khách (D01) và Supabase Seoul (DIR.08) | Hồ sơ `vn`: bắt buộc xác thực số điện thoại trước khi chơi (TUT_001 đã có); tách bảng định danh người chơi Việt Nam sang máy chủ/CSDL đặt tại Việt Nam, bảng gameplay chỉ giữ UID |
| Dưới 16 tuổi do cha mẹ đăng ký | Luồng tân thủ | Thêm bước phụ huynh xác nhận (TUT_001 đã ghi) |
| Dưới 18 tuổi tối đa 60 phút/game và 180 phút/ngày | Giới hạn phiên | Máy chủ đếm thời gian online theo ngày (giờ Việt Nam); hết giờ thì đăng xuất mềm, tiến trình nền vẫn chạy |
| Hiển thị xếp hạng tuổi liên tục và cảnh báo sức khỏe khi quá 180 phút | UI | Thêm nhãn tuổi cố định ở HUD và quảng cáo; cảnh báo định kỳ |
| Quản lý nội dung chat, diễn đàn | D16 chat | Lọc, báo cáo, đội kiểm duyệt ([hỗ trợ](SUPPORT_COMMUNITY.md)) |
| Thanh toán qua tổ chức được cấp phép, người chơi tra cứu được | Khi bán (DIR.07) | Lịch sử mua trong game |
| An ninh, sao lưu, dự phòng | D23 | Bổ sung kế hoạch sao lưu và khôi phục |

### 1.3 Xếp hạng tuổi Việt Nam
Tự phân loại 00+, 12+, 16+, 18+ và ghi trong hồ sơ. Với giọng văn và phong cách đề xuất ([cốt truyện](../02-World-Art-Audio/LORE.md)), Wings to Light nhắm **12+**: chiến đấu kiểu hoạt hình, không máu, tiếng va chạm nhẹ.

### 1.4 Theo dõi
- Dự thảo sửa Nghị định 147 (13/07/2026) bỏ giấy phép kép nhưng giữ yêu cầu doanh nghiệp trong nước; tài liệu vận động của CCIA cho biết dự thảo còn yêu cầu máy chủ G1 đặt tại Việt Nam ([CCIA](https://ccianet.org/wp-content/uploads/securepdfs/2026/07/2026-07-30-Vietnams-Online-Services-Reforms-Leave-Gaming-Barriers-Unresolved.pdf)). Cần đối chiếu văn bản gốc.
- Vốn nước ngoài trong ngành giới hạn 49%.

### 1.5 Dữ liệu cá nhân
Luật Bảo vệ dữ liệu cá nhân 91/2025/QH15, hiệu lực 01/01/2026 ([VnEconomy](https://vneconomy.vn/nhung-diem-moi-trong-luat-bao-ve-du-lieu-ca-nhan-tu-112026.htm)):
- Báo cáo sự cố lộ dữ liệu trong 72 giờ.
- Đáp ứng yêu cầu xem, sửa, xóa dữ liệu.
- Mức phạt có thể tới 5% doanh thu năm trước.

## 2. Google Play
| Yêu cầu | Việc cần làm | Nguồn |
|---|---|---|
| Xóa tài khoản | Lối xóa trong app **và** trang web xóa riêng; xóa cả dữ liệu ở bên cung cấp dịch vụ | [Google](https://support.google.com/googleplay/android-developer/answer/13327111?hl=en) |
| Data safety | Khai mọi dữ liệu thu thập, kể cả SDK; kèm link xóa | Như trên |
| Target API | Android 16 (API 36) cho app mới/cập nhật từ 31/08/2026 | [Android](https://developer.android.com/google/play/requirements/target-sdk) |
| Thử kín cho tài khoản cá nhân | 12 người × 14 ngày liên tục | [Google](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en) |
| Xếp hạng IARC | Điền bảng câu hỏi trong Play Console | Play Console |
| Chính sách gia đình | Tránh bằng cách chọn đối tượng 13+ | Play Console |

## 3. Tài liệu pháp lý cần viết
### 3.1 Chính sách quyền riêng tư (đề cương)
1. Ai là bên kiểm soát dữ liệu, liên hệ.
2. Dữ liệu thu thập: định danh tài khoản (UID, email/token liên kết), dữ liệu gameplay, dữ liệu thiết bị và hiệu năng (D21 §9), dữ liệu hồ sơ `vn` (họ tên, ngày sinh, số điện thoại).
3. Mục đích: vận hành game, chống gian lận, cải thiện game, tuân thủ luật.
4. Lưu ở đâu: Supabase (khu vực), dữ liệu người chơi Việt Nam tại Việt Nam.
5. Thời gian lưu: theo D23.38 (receipt 30 ngày, chat nếu triển khai: hiện 30 ngày, lưu 24 tháng theo quyết định thiết kế có điều kiện, căn cứ pháp lý cần xác nhận, log thô 14 ngày; ledger theo yêu cầu kiểm toán). Chi tiết ở [08-Chat CH03 §8](../08-Chat/CH03-Safety-Moderation.md#8-lưu-trữ-dữ-liệu-cá-nhân-và-khu-vực).
6. Chia sẻ với bên thứ ba: nhà cung cấp hạ tầng, analytics, crash; không bán dữ liệu.
7. Quyền của người chơi: xem, sửa, xóa, rút đồng ý; cách thực hiện.
8. Trẻ em: độ tuổi tối thiểu, đồng ý của phụ huynh.
9. Thay đổi chính sách và ngày hiệu lực.

### 3.2 Điều khoản sử dụng (đề cương)
1. Chấp nhận điều khoản, độ tuổi.
2. Tài khoản: một người một tài khoản chính, bảo mật, liên kết.
3. Tài sản ảo: người chơi có quyền sử dụng, không sở hữu; không có giá trị tiền mặt; không mua bán ngoài game.
4. Hành vi bị cấm: gian lận, bot, khai thác lỗi, mua bán tài khoản, quấy rối ([chống gian lận](../03-Tech/ANTI_CHEAT.md)).
5. Xử lý vi phạm và khiếu nại.
6. Mua hàng và hoàn tiền (khi có).
7. Thay đổi, ngừng dịch vụ (báo trước tối thiểu 30 ngày).
8. Giới hạn trách nhiệm, luật áp dụng, giải quyết tranh chấp.

## 4. Doanh nghiệp và thuế
- Lập công ty TNHH (đề xuất) có ngành nghề phần mềm và trò chơi điện tử trên mạng.
- Cần kế toán cho thuế giá trị gia tăng, thuế thu nhập doanh nghiệp, và khoản thuế Google khấu trừ/kê khai thay. Chưa nghiên cứu sâu; hỏi kế toán.
- Sổ giấy phép cho mọi asset, font, nhạc mua hoặc tải về; nếu sau này có cộng tác viên thì cần hợp đồng chuyển giao quyền tác giả.
- Nhãn hiệu "Wings to Light": nộp ở nhóm 9 và 41; xử lý khoảng 12–18 tháng, hiệu lực 10 năm ([Luật Việt An](https://luatvietan.vn/thoi-han-xu-ly-don-dang-ky-nhan-hieu.html)).

## 5. Danh sách việc
- [ ] Chọn thị trường đầu tiên ([kế hoạch phát hành](LAUNCH_PLAN.md)).
- [ ] Hỏi luật sư: bản đầu là G1 hay G2; yêu cầu máy chủ trong nước.
- [ ] Nộp đơn nhãn hiệu.
- [ ] Viết chính sách quyền riêng tư và điều khoản theo đề cương.
- [ ] Thêm lối xóa tài khoản trong app và trang web xóa (D01, D23).
- [ ] Thiết kế tách dữ liệu định danh hồ sơ `vn` (D23).
- [ ] Thêm giới hạn giờ chơi dưới 18 và nhãn tuổi vào hồ sơ `vn` (D21, D23).


## 6. Gate tối giản xã hội và IAP

Theo [BUS 1.0](MONETIZATION-SOCIAL-ROADMAP.md), P0–P2 không chat hoặc tương tác liên UID; không tạo dữ liệu chat. Giữ đầy đủ nghĩa vụ định danh, tuổi, dữ liệu gameplay, lưu giữ và xóa theo luật áp dụng; không khẳng định G2 hay miễn lưu trữ trong nước. Chưa được phép phát hành VN cho tới xác nhận phân loại, hồ sơ, hạ tầng và quyền dữ liệu. Khi mở IAP phải xác nhận thanh toán, thuế, refund, lịch sử mua và bảo vệ trẻ em. P3 structured và chat tự do có gate riêng; 24 tháng là quyết định thiết kế tương lai, không tự nhận đó là nghĩa vụ cho mọi nội dung chat. Các thông tin pháp lý cũ cần rà soát văn bản hợp nhất và luật sư trước sử dụng.

## Xóa tài khoản và toàn vẹn dữ liệu

Trong ứng dụng và trang web hỗ trợ, cung cấp đường yêu cầu xóa, xác minh chủ tài khoản và thông báo phạm vi, thời hạn xử lý cùng ngoại lệ lưu giữ. Lưu liên kết nhà cung cấp đăng nhập, email và token trong miền định danh riêng. Ledger dùng khóa chủ thể nội bộ; cạnh phả hệ dùng ID cá thể và ID cha mẹ. Tránh FK cascade từ tài khoản đăng nhập xuống ledger hoặc tổ tiên dùng chung.

Xử lý yêu cầu theo job có thể chạy lại. Khóa ghi mới, thu hồi phiên, xử lý giao dịch đang chờ, xóa liên kết định danh, tên tự đặt, push token và dữ liệu cá nhân ở các hệ thống liên quan. Giữ cạnh tổ tiên tối thiểu cần thiết, gỡ chủ sở hữu và dữ liệu nhận diện. Đối soát tổng ledger trước/sau. UID thay bằng mã nội bộ vẫn là dữ liệu giả danh nếu có thể liên kết lại. Với bản ghi còn nhận diện được, chỉ giữ phần có căn cứ, mục đích và hạn lưu đã duyệt, hạn chế truy cập rồi xóa khi đến hạn. Đánh giá cả log, analytics, nhà xử lý và bản sao lưu; khi restore phải áp lại yêu cầu xóa trước khi mở dịch vụ.

Kiểm thử xóa hai lần, lỗi giữa các bước, giao dịch đồng thời và trường hợp con của tài khoản khác còn tham chiếu tổ tiên. Xác minh tài khoản cũ mất quyền truy cập, phả hệ còn truy được trong quyền cho phép và số dư tổng hợp vẫn đối soát được. Đối chiếu [chính sách Google Play](https://support.google.com/googleplay/android-developer/answer/10144311) và [Luật 91/2025/QH15](https://vanban.chinhphu.vn/?pageid=27160&docid=214590) khi duyệt chính sách lưu giữ cho từng thị trường.

## PRIVACY_RETENTION_V1 — gate V3
[Gate V3](../00-Product/DRAVIO-READINESS-V3.md): phân loại G1/G2 và hồ sơ quốc gia theo chức năng thực tế, giữ VN chưa duyệt. Không coi 24 tháng là nghĩa vụ toàn cầu; xác nhận purpose/legal basis/expiry/legal hold theo từng khu vực và loại dữ liệu. Tách định danh không tự tạo dữ liệu ẩn danh, cần xét nội dung tự nhận diện và backup. Chat P3+ chưa có schema/runtime. Clearance Wings to Light ở thị trường mục tiêu trước công bố lớn; chưa tra cứu hoặc nộp đơn.
