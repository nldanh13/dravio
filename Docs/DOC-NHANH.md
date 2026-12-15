# Đọc nhanh Dravio

Trang này kể lại dự án bằng lời thường cho người mới, khoảng 5 phút đọc. Nó chỉ là bản tóm tắt: mọi luật chính thức vẫn nằm trong [CURRENT.md](CURRENT.md) và [manifest](../GameData/implementation-profile.json). Khi trang này khác CURRENT, CURRENT đúng.

## 1. Dravio là gì

Game nuôi rồng và xây đảo trên Android, màn hình ngang. Người chơi đánh thức trứng rồng cổ trên một hòn đảo hoang, nuôi lớn, lai tạo qua nhiều thế hệ rồi dựng lại vương quốc rồng. Mỗi con rồng là một cá thể riêng, có gen, tuổi và cây phả hệ, và rồng không bao giờ chết. Một phiên chơi dài 5 đến 10 phút, mỗi ngày 2 đến 4 phiên. Máy chủ quyết định mọi kết quả, nên game phải có mạng mới chơi được. Xem thêm [Tóm tắt một trang](GDD-2.0/00-Product/ONE_PAGER.md).

## 2. Dự án đang ở đâu

- **Đã có:** GDD, GameData JSON, mã Unity trong `Client/`, backend và kiểm thử cục bộ trong `Backend/`.
- **Unity có hai chế độ.** Chế độ *local authoritative* nối qua Editor Bridge tới Auth/HTTP/PostgreSQL chạy trên máy, có giao diện Canvas riêng: tutorial 11 bước và năm thao tác sau tutorial (thu hoạch, xây, nâng cấp, nhận nhiệm vụ, cho một rồng ăn thủ công). Chế độ *Explicit Fake Demo* chạy các màn còn lại (PvE, ấp, lai, kỹ năng, trang bị, chế tạo...) trên máy chủ giả `FakeServer`, nên các màn này chưa phải luật thật. Xem [Client README](../Client/README.md).
- **Backend:** giao dịch tutorial, xây, túi đồ, cho ăn thủ công và quyết toán PvE riêng tư chạy trong fixture disposable. Trận đấu qua HTTP mới chỉ có vòng đời hủy (`engine:false`): engine trận thật còn chờ chốt luật, xem [integration gaps](../Backend/vs2/INTEGRATION_GAPS.md).
- **Chưa có:** bản game Alpha nối Unity với backend thật trên Android (APK chưa có transport được duyệt); sinh học tổng quát ngoài lịch sử hẹp của rồng founder; chưa có bằng chứng playtest đầu-cuối hoặc bộ art đã duyệt (rồng và công trình vẫn là khối màu). Test Unity chạy tay trên Windows, chưa có trong CI. Mã và kiểm thử fixture không đồng nghĩa với sản phẩm đã sẵn sàng.
- **Giai đoạn hiện tại:** phạm vi bản đầu tiên (P0 và P1) đã chốt ngày 07/12/2026. Việc cần làm tiếp theo là làm ra một bản chơi được nhỏ cho P1, không phải viết thêm thiết kế.

## 3. Bản đầu tiên có gì (P1)

**Có:**
- Hướng dẫn tân thủ, hòn đảo, xây và thu hoạch công trình, mở rộng đất.
- Nuôi rồng: cho ăn, sức khỏe, lớn lên, ấp trứng, lai tạo.
- Kỹ năng và trang bị cơ bản cho rồng, túi đồ, nhiệm vụ, thành tựu.
- 20 màn đánh quái (PvE) quanh đảo. Trận đấu do máy chủ tính rồi máy khách chiếu lại.
- Nhà chính (HQ) từ cấp 1 đến 25, lên cấp tối đa mất khoảng 180 ngày nếu không trả tiền.

**Không có, dù đã có tài liệu:**
- Không bán gì bằng tiền thật, không dùng kim cương để xây xong ngay.
- Không có Tháp Thử thách (màn đánh vô hạn).
- Không có tiến hóa rồng (mọi bậc đang tắt), không rồng lai (hybrid), không rồng nguyên thủy.
- Không có gì liên quan tới người chơi khác: chat, bạn bè, liên minh, chợ, đánh người chơi khác, bảng xếp hạng.
- Không nghiên cứu công nghệ, không bản đồ thế giới.

## 4. Đang tạm dừng

Các phần dưới đây đã có tài liệu nhưng thuộc giai đoạn sau. **Không viết thêm hay mở rộng tài liệu cho các phần này cho tới khi bản chơi được của P1 có người chơi thử.** Chỉ sửa khi cần giữ cho tài liệu không mâu thuẫn với phần đang làm.

| Phần | Giai đoạn | Tài liệu |
|---|---|---|
| Nghiên cứu công nghệ | P2 | [D12](GDD-2.0/01-Gameplay/D12-Research.md) |
| Bản đồ thế giới, khám phá | P2 | [D15](GDD-2.0/01-Gameplay/D15-WorldMap.md) |
| Phòng thủ, bị người khác tấn công | P3 | [D14](GDD-2.0/01-Gameplay/D14-Defense.md) |
| Liên minh và boss liên minh | P3 | [D16](GDD-2.0/01-Gameplay/D16-Alliance.md), [boss](GDD-2.0/01-Gameplay/D16-Alliance-Boss-Contract.md) |
| Chợ, giao thương | P3 | [D17](GDD-2.0/01-Gameplay/D17-Trade.md) |
| Chat và bạn bè | P3 | [08-Chat](GDD-2.0/08-Chat/README.md) |
| Giải xếp hạng (League) | P3 | [League](GDD-2.0/04-Business-LiveOps/DRAVIO-LEAGUE-V1.md) |
| Trang trí đảo (Island Skin), sự kiện lớn | P4 | [D18](GDD-2.0/01-Gameplay/D18-IslandSkin.md), [LiveOps](GDD-2.0/04-Business-LiveOps/LIVEOPS.md). Ngoại lệ 2026-12-08: được viết vòng 4 sự kiện 28 ngày, lễ hội mùa, ngày lễ theo lịch và chào mừng trở lại, chỉ thưởng mỹ phẩm |
| Bán hàng bằng tiền thật | Sau soft launch | [Kinh doanh](GDD-2.0/04-Business-LiveOps/MONETIZATION-SOCIAL-ROADMAP.md) |

## 5. Muốn làm việc gì thì đọc gì

| Bạn định làm | Đọc trước | Sau đó |
|---|---|---|
| Hiểu toàn bộ game | Trang này, [ONE_PAGER](GDD-2.0/00-Product/ONE_PAGER.md) | [MASTER_GDD](GDD-2.0/MASTER_GDD.md) |
| Lập trình hoặc kiểm thử P1 | [CURRENT](CURRENT.md) mục 2 đến 4 | Đặc tả nhóm D tương ứng, lấy số liệu qua resolver |
| Thiết kế giao diện, art | [UX/UI](GDD-2.0/06-UX-UI/README.md), [Phần thưởng cảm xúc](GDD-2.0/06-UX-UI/EMOTIONAL-REWARD-P1.md) | [Hiển thị rồng](GDD-2.0/06-UX-UI/DRAGON-DISCLOSURE-P1.md), [Animation](GDD-2.0/07-Animation/README.md) |
| Sửa số liệu cân bằng | [CURRENT](CURRENT.md) mục 3 và 5 | [GCD](GCD-1.0/README.md), [GBD](GBD-1.0/README.md) |
| Tra một từ lạ | Mục 6 bên dưới | [Bảng thuật ngữ](GDD-2.0/00-Product/GLOSSARY.md) |

Lệnh kiểm tra trước khi gửi thay đổi: `node GameData/check-all.mjs`.

## 6. Giải thích viết tắt

| Viết tắt | Nghĩa |
|---|---|
| GDD | Game Design Document, tài liệu thiết kế game (thư mục `GDD-2.0`) |
| GCD | Danh mục nội dung, giá và cân bằng (thư mục `GCD-1.0`) |
| GSD | Đặc tả hệ thống cho lập trình (thư mục `GSD-1.0`) |
| GBD | Kết quả mô phỏng và kiểm chứng số liệu (thư mục `GBD-1.0`) |
| P0, P1, P2, P3, P4 | Các giai đoạn phát hành. P0 nền tảng, P1 chơi một mình, P2 nghiên cứu và bản đồ, P3 tương tác giữa người chơi, P4 sự kiện lớn |
| D01 đến D24 | Mã 24 nhóm thiết kế, ví dụ D05 là Rồng, D13 là Chiến đấu (danh sách ở [CURRENT](CURRENT.md) mục 4) |
| D05.12 | Quyết định số 12 trong nhóm D05 |
| DIR | Định hướng sản phẩm người dùng chốt ngày 06/12/2026 ([DIR](GDD-2.0/00-Product/DIR-2026-12-06-Direction.md)) |
| CA, IMP | Đợt rà soát nhất quán và đợt cải tiến, nay chỉ dùng để truy vết lịch sử |
| HQ | Nhà chính, công trình trung tâm cấp 1 đến 25 |
| UID | Tài khoản một người chơi |
| PvE | Đánh với quái do máy điều khiển |
| PvP | Đánh với người chơi khác (tắt tới P3) |
| IAP, SKU | Mua bằng tiền thật, và mã một gói hàng bán |
| E1, E2, E3, EX | Các bậc tiến hóa của rồng, hiện đều tắt |
| Freeze, freeze lock | Chốt phạm vi P1. File [p1-freeze.json](../GameData/p1-freeze.json) lưu dấu của các tài liệu đã chốt, nên sửa chúng phải qua PR và cập nhật dấu |
| Manifest, profile | File cấu hình duy nhất cho biết dùng bảng số liệu nào. Profile `release_candidate` là bộ số liệu cho lập trình và kiểm thử |
| Resolver | Script tra số liệu đúng theo manifest, dùng thay cho việc tự mở file JSON |
| Alias release | Tên chung trỏ tới bảng số liệu đang dùng cho bản phát hành |
| Flag, gate | Công tắc bật tắt một tính năng, và điều kiện phải đạt trước khi được bật |
| Contract | Đặc tả dữ liệu gửi qua lại giữa máy khách và máy chủ |
| Experiment, candidate | Phương án thử nghiệm hoặc đề xuất, chưa dùng |
| Alpha | Bản thử đầu tiên với người chơi thật, chưa đạt |
| LQA | Kiểm tra chất lượng bản dịch bởi người bản xứ |
