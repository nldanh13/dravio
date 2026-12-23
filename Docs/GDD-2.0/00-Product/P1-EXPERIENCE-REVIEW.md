# Wings to Light — Đề xuất cải thiện trải nghiệm P1 và chuẩn bị Alpha

**Trạng thái:** đề xuất để duyệt và kiểm thử. Áp dụng theo [CURRENT](../../CURRENT.md) và [DRAGON_DISCLOSURE_V1](../06-UX-UI/DRAGON-DISCLOSURE-P1.md). Các mục dưới đây cần prototype và đo trước khi trở thành yêu cầu triển khai.

## 1. Tạo khoảnh khắc tiến hóa đáng nhớ

[D08.12–13](../01-Gameplay/D08-Evolution.md) cho phép đổi cánh, sừng, vảy, đuôi, tỷ lệ và chuyển động trong cùng giới hạn kích thước. D08.15 đã có thay đổi chỉ số/vai trò theo nhánh. Chọn một nhánh E1 của Rồng Mộc để dựng trước/sau bằng model cùng tỷ lệ, camera và ánh sáng. Ưu tiên một thay đổi đường nét nhìn được ở góc đảo, chẳng hạn dáng sừng hoặc đuôi, một tư thế riêng và một hiệu ứng ngắn. Bản giảm chuyển động dùng hai khung tĩnh. Kiểm tra dấu nhận diện cá thể, rig, va chạm với công trình và khả năng đọc hình trên Android thấp trước khi nhân rộng.

Preview hiện hình thái, các chỉ số thật sự thay đổi, chi phí, thời gian và điều kiện. Khi kết quả thành công đã được ghi, cho người chơi xem hình thái trước/sau và mở mục Codex tương ứng theo luật hiện hành. Nếu tiến hóa đặc biệt thất bại, hiện khoản hoàn, mức bảo hộ và điều kiện thử lại theo kết quả trả về. Khi kết nối lại, đọc kết quả đã lưu và cho xem lại phần trình diễn. Giữ D08.08–09, D08.13–17 và D08.28–31. Nội tại ảnh hưởng chiến đấu là quyết định cân bằng riêng nếu prototype hình ảnh vẫn thiếu sức nặng.

**Kiểm thử:** cho người mới xem hai phiên bản ở cùng tầm zoom đảo, hỏi nhận ra rồng đã biến đổi ở đâu và muốn tiến hóa tiếp vì điều gì. Ghi câu trả lời trước khi giải thích và đo frame time trên máy yếu. Thử cả kết quả thất bại để kiểm tra người chơi hiểu bảo hộ và khoản hoàn.

## 2. Cho thấy chiến đấu trong 10–15 phút đầu

[Luồng D02](../01-Gameplay/D02-Tutorial.md) kết thúc phần bắt buộc sau lần cho ăn đầu. [DRAGON_DISCLOSURE_V1](../06-UX-UI/DRAGON-DISCLOSURE-P1.md) ghi PvE001 cần tutorial_done, HQ1, rồng juvenile và sức khỏe ≥40. Vì vậy thử một mục tiêu tùy chọn sau first_feed để xem cảnh PvE dàn dựng bằng rồng NPC trưởng thành. Cảnh khoảng 30–45 giây, dùng giao diện replay hiện có nếu phù hợp. Hiện rõ đây là trận mẫu, có thể bỏ qua hoặc xem lại. **Không gọi mutation trận thật**, không thưởng và không đổi tuổi, HQ, tiến độ Journey hay điều kiện PvE001. Khi đủ điều kiện, hướng tới trận PvE thật bằng CTA đang có. Có thể thử thẻ cha mẹ → trứng → con như minh họa tĩnh trong Codex; lai thật giữ điều kiện D07.

**Kiểm thử:** thêm biến thể vào PT1. Đo thời gian từ bắt đầu đến lúc thấy cảnh mẫu, tỷ lệ chọn xem/bỏ qua và khả năng kể lại điểm hấp dẫn của chiến đấu hoặc lai tạo. Ghi mốc người chơi thực sự đủ điều kiện chơi PvE riêng. 10–15 phút là mục tiêu thiết kế của Wings to Light; dữ liệu PT1 dùng để tìm lỗi trải nghiệm.

## 3. Quy trình biên tập tiếng Anh

Nếu duyệt phát hành quốc tế trước, biên tập tiếng Anh trước cho tên loài công khai, thoại/lore, UI hướng ra người chơi và nội dung cửa hàng; biên tập tiếng Việt song song. Giữ tài liệu thiết kế và các ID hiện có. Dùng bảng thuật ngữ theo ID và đánh dấu những tên/mô tả cần viết lại tự nhiên thay vì dịch từng chữ. Thử trước với các màn trong 15 phút đầu, thẻ một họ rồng và một trang cửa hàng mẫu. Review bởi người dùng tiếng Anh thành thạo trong build thật, gồm câu có biến, số nhiều, nhãn trên ảnh, chữ bị cắt và fallback. Áp dụng quy trình [L10N](../04-Business-LiveOps/LOCALIZATION-MULTILINGUAL.md); ngôn ngữ hiển thị độc lập với quyết định thị trường.

## 4. Tuyển Alpha phù hợp năng lực vận hành

Đợt Alpha khám phá gồm 30–50 người thích game sưu tầm rồng hoặc chiến thuật xây căn cứ, chia lứa nhỏ theo sức hỗ trợ. Ghi nguồn tuyển và kinh nghiệm để nhận diện thiên lệch. Tuyển qua các nhóm phù hợp với nội quy, dùng một kênh góp ý và một mẫu báo lỗi. Chỉ đăng clip khi có gameplay dùng được. Dùng đợt nhỏ để tìm lỗi, phỏng vấn và đo khả năng hoàn thành nhiệm vụ; đánh giá gate retention khi đủ cỡ mẫu theo [KPI](../03-Tech/KPI_ANALYTICS.md). Xem [kế hoạch phát hành](../04-Business-LiveOps/LAUNCH_PLAN.md) và [kế hoạch playtest](../05-Production/PLAYTEST_PLAN.md).

## 5. Giữ chiều sâu di truyền và giới hạn truy vấn phả hệ

Tận dụng lớp đơn giản/nâng cao có sẵn. Preview lai mặc định trả lời ba câu hỏi: cặp có lai được không, vì sao bị chặn, và con có thể khác bố mẹ ở những đặc điểm đã khám phá nào. Tab Chi tiết giữ dữ liệu đã biết và các xác suất đã được duyệt để người chơi so sánh cặp theo mục tiêu khác nhau (ngoại hình, nguyên tố, huyết thống). Kiểm thử người mới chọn được một cặp hợp lệ và giải thích tính bất định; người chơi có kinh nghiệm so sánh được hai cặp phù hợp hai mục tiêu. Dùng mô phỏng nhiều seed để xem một cặp/nhánh có áp đảo qua nhiều mục tiêu hay không trước khi bàn đổi hệ số.

[D07.27](../01-Gameplay/D07-Genetics.md) cho phép lai nhiều lần theo điều kiện; D07.29 giữ phả hệ mọi thế hệ. Tiếp tục lưu cạnh cha mẹ làm dữ liệu gốc, gồm tổ tiên đã thả. Prototype UI tải mặc định 3 đời, mở sâu theo nhánh, tối đa 50 nút/phản hồi như giới hạn phân trang trong [D23](../03-Tech/D23-Server-Detail.md). Dùng cursor và giới hạn khối lượng duyệt mỗi truy vấn, gộp ID tổ tiên xuất hiện qua nhiều nhánh trong cùng phản hồi, giữ quan hệ trên từng nhánh. Tóm tắt dòng xa lấy từ dữ liệu huyết thống đã duyệt và áp dụng quyền xem hiện hành; không trả gen ẩn hoặc định danh riêng của chủ cũ. Cache hay bảng tóm tắt nếu cần là dữ liệu dẫn xuất có thể dựng lại. Quyết định cận huyết và điều kiện E3 vẫn dựa trên dữ liệu có thẩm quyền và luật riêng của chúng, độc lập độ sâu màn hình.

**Kiểm thử:** dựng dữ liệu nhiều đời có tổ tiên trùng, tổ tiên đã thả và tải gần mốc 1.000 rồng sở hữu. So kết quả điều kiện lai/E3 với bộ ca hiện hành. Đo p95, số hàng duyệt và kích thước phản hồi trước khi chốt chỉ mục, ngân sách truy vấn hay thay schema. Kiểm thử phân trang không bỏ cạnh và quyền truy cập khi thay UID.

## 6. Android trước, chuẩn bị đường sang iOS

Giữ Android cho bản thử đầu. Trong thiết kế Unity, đặt đăng nhập/liên kết tài khoản, nhận thông báo và mua/khôi phục giao dịch sau các interface của client. Phần gameplay dùng ID người chơi và quyền lợi do máy chủ quản lý. Lớp tích hợp nền tảng chịu trách nhiệm chứng thực, vòng đời token push và mã sản phẩm/receipt theo cửa hàng. Thiết kế gắn nhiều nhà cung cấp vào cùng tài khoản có kiểm chứng quyền sở hữu, giữ idempotency theo ID giao dịch nhà cung cấp và quyền lợi dùng chung theo chính sách đã duyệt. Không suy ra quyền mua từ callback phía client. Giữ gate thanh toán trong [BUS 1.0](../04-Business-LiveOps/MONETIZATION-SOCIAL-ROADMAP.md).

Ở P0, test gameplay gọi interface bằng adapter giả và xác minh chỉ lớp tích hợp import SDK nền tảng. Xem xét một build iOS thử trên máy thật sau tín hiệu soft launch và khi có tài khoản, thiết bị, ngân sách. Bài thử ưu tiên đăng nhập cùng tài khoản, thông báo khi đổi thiết bị và xác minh/khôi phục giao dịch sandbox khi đến gate.

## Trình tự kiểm chứng

1. Dựng hai prototype hẹp cho tiến hóa và cảnh PvE mẫu. Chạy PT1 trước khi mở rộng sản xuất asset.
2. Thử preview lai và benchmark phả hệ bằng dữ liệu lớn. Chốt thiết kế truy vấn cùng review server.
3. Chuẩn bị nội dung vi/en và tuyển lứa Alpha nhỏ. Quyết định thị trường và mở beta theo gate tương ứng.

## FIRST_15_MINUTES_V2 / P1_RETENTION_V1
[Gate V3](DRAVIO-READINESS-V3.md): so sánh cảnh mẫu thụ động với bài luyện tập tùy chọn có chọn đội/chiến thuật NPC, không mutation, reward, XP hay thay tuổi. Đo mốc chơi PvE thật riêng. Audit khả năng sở hữu đội ở HQ2, PVE_004 và nội dung ngày 7/14/30; E1 là gate nội dung Alpha ứng viên, vẫn tắt tới review asset và progression. Không tự sửa timer, điều kiện hoặc cap reward.
