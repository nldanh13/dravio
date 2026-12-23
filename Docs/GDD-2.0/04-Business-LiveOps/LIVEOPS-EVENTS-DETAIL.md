# Wings to Light — Đặc tả chi tiết từng sự kiện

Ngày 2026-12-08. Trang này là bản chi tiết của [LIVEOPS](LIVEOPS.md). Mọi sự kiện ở đây là **ứng viên P4, cờ tắt, chưa có runtime**. Luật, cách tính điểm và lịch nằm ở LIVEOPS và [liveops-28d-v1.json](../../../GameData/design/liveops-28d-v1.json). Nếu trang này khác LIVEOPS thì làm theo LIVEOPS.

Tên phần thưởng là tên thiết kế, chưa có asset. Mọi phần thưởng là mỹ phẩm, giữ nhận diện loài, nguyên tố và tín hiệu chiến đấu ([MONETIZATION-V2](MONETIZATION-V2.md) §1).

## 0. Cách tổ chức chung

**Lối vào.** Nút "Sự kiện" trên HUD đảo. Nút chỉ có chấm báo khi có thưởng chờ nhận. Bố cục đầy đủ ở §6; các nhóm sự kiện chính:
1. **Tuần này:** sự kiện tuần, thanh 7 ô ngày, 3 mốc.
2. **Lễ:** hiện khi có ngày lễ hoặc vòng lễ hội.
3. **Trở lại:** chỉ hiện với người chơi đang có Chào mừng trở lại.

**Thông báo.** Không có thông báo đẩy cho sự kiện; D11.49 chỉ cho 2 loại thông báo kinh tế. Trong game, khi sự kiện mới bắt đầu, hiện một thẻ giới thiệu ở lần đăng nhập đầu tiên. Thẻ này tính vào giới hạn 2 gợi ý mỗi phiên (CURRENT §3 UX) và không xuất hiện giữa trận hay trong tutorial.

**Tính điểm.** Mỗi ngày UTC có ít nhất một hành động hợp lệ thì sáng 1 ô. Làm nhiều hơn trong ngày không thêm điểm. Chỉ tính hành động phát sinh trong khung sự kiện, không tính việc đã làm trước đó.

**Nhận thưởng.** Đạt mốc thì nút Nhận sáng lên. Hết khung mà chưa bấm thì thưởng tự vào túi ở lần đăng nhập sau, kèm một dòng trong thẻ tin. Mỗi mốc chỉ nhận một lần mỗi kỳ.

**Cửa hàng.** Màn sự kiện có thể hiện món mỹ phẩm bán lẻ của mùa, nhưng không có đồng hồ đếm ngược, không bật popup, và không gợi ý mua khi người chơi thua trận, rồng đói hay đang chờ.

**Dùng chung cho mọi sự kiện:** không phát tài nguyên, kim cương, sách, thức ăn hay tăng tốc. Không có bảng xếp hạng, không tương tác giữa người chơi.

---

## 1. Sự kiện tuần xoay vòng

Chạy tự động mỗi tuần, từ 00:00 UTC thứ Hai tới 00:00 UTC thứ Hai tuần sau. Mọi người chơi đã qua tutorial đều tham gia. Mốc ở 2, 4 và 5 ngày.

### EVT_BUILD_FESTIVAL — Lễ hội Kiến Thiết (tuần 1)

| Mục | Nội dung |
|---|---|
| Thời gian | Ngày 1–7 của mỗi vòng 28 ngày |
| Ý nghĩa | Mở màn mùa mới: thợ xây đội mũ lễ hội, đảo treo cờ màu của mùa |
| Hoạt động tính | Hoàn thành một bậc nâng cấp công trình (`build_steps`) hoặc thu hoạch bất kỳ tài nguyên nào (`collect_gold/food/wood/stone`) |
| Tổ chức | Thẻ giới thiệu ra mắt chủ đề mùa và bộ sưu tập mới. Thanh 7 ô ngày trên thẻ "Tuần này" |
| Mốc 2 ngày | Huy hiệu "Viên Gạch Đầu Mùa" |
| Mốc 4 ngày | Khung Showcase "Giàn Giáo" theo màu mùa |
| Mốc 5 ngày | Huy hiệu "Thợ Cả Kiến Thiết" |
| Không làm | Không giảm thời gian xây, không thưởng vật liệu |

### EVT_NURTURE_SEASON — Mùa Sinh Sôi (tuần 2)

| Mục | Nội dung |
|---|---|
| Thời gian | Ngày 8–14 của mỗi vòng |
| Ý nghĩa | Tuần chăm rồng: tổ ấp phát sáng nhẹ, rồng con chạy quanh đảo nhiều hơn (chỉ là hình ảnh) |
| Hoạt động tính | Cho rồng ăn thủ công để lên cấp (`feed_food`, không tính cho ăn tự động), nở trứng (`hatch_eggs`), nhận trứng lai (`breed_eggs`) |
| Tổ chức | Thẻ giới thiệu nhắc người chơi xem tổ ấp và bảng chăm sóc. Thanh 7 ô ngày |
| Mốc 2 ngày | Huy hiệu "Bàn Tay Ấm" |
| Mốc 4 ngày | Huy hiệu "Tổ Ấm Mùa" |
| Mốc 5 ngày | **Món bộ sưu tập miễn phí thứ nhất** của mùa |
| Không làm | Không tính tiến hóa (đang tắt), không thưởng thức ăn hay sách |

### EVT_FAMILY_TRIAL — Thử Thách Họ Rồng (tuần 3)

| Mục | Nội dung |
|---|---|
| Thời gian | Ngày 15–21 của mỗi vòng |
| Ý nghĩa | Hai họ rồng được "vinh danh" trong mùa (xoay theo vòng, từ 6 họ trong `families.json`) |
| Hoạt động tính | Thắng một màn PvE có thưởng với đội có ít nhất một rồng thuộc hai họ được vinh danh (`rewarded_pve_wins_with_family`, cần thêm luật tiến độ trước runtime) |
| Tổ chức | Thẻ giới thiệu hiện chân dung hai họ. Ở màn chọn đội, rồng thuộc họ được vinh danh có viền nhỏ. Thanh 7 ô ngày |
| Mốc 2 ngày | Huy hiệu họ thứ nhất |
| Mốc 4 ngày | Huy hiệu họ thứ hai |
| Mốc 5 ngày | Huy hiệu "Người Hiểu Rồng" của mùa |
| Không làm | Không tăng chỉ số cho họ được vinh danh, không thêm màn mới, không thêm lượt thưởng PvE |

### EVT_SEASON_FAIR — Hội Chợ Mùa (tuần 4)

| Mục | Nội dung |
|---|---|
| Thời gian | Ngày 22–28 của mỗi vòng. Trong vòng lễ hội, tuần này đổi tên và huy hiệu theo lễ hội (§2) |
| Ý nghĩa | Khép mùa: chợ nhỏ NPC trên đảo bày đồ trang trí của mùa (cảnh nền, không mua bán) |
| Hoạt động tính | Hoàn thành nhiệm vụ ngày (`daily_complete`, cần thêm luật tiến độ trước runtime) hoặc thu hoạch bất kỳ tài nguyên nào |
| Tổ chức | Thẻ giới thiệu nhắc Sổ Hành Trình sắp đóng và bộ sưu tập còn thiếu món nào, lấy ở đâu |
| Mốc 2 ngày | Huy hiệu "Khách Hội Chợ" |
| Mốc 4 ngày | Huy hiệu "Chủ Sạp" |
| Mốc 5 ngày | **Món bộ sưu tập miễn phí thứ hai** của mùa |
| Không làm | Không đổi vàng lấy đồ, không thăm đảo, không thả tim |

---

## 2. Lễ hội mùa

Mỗi năm có 4 lễ hội, ở vòng 1, 6, 9 và 12. Vòng lễ hội vẫn chạy đủ 4 sự kiện tuần ở §1. Khác biệt duy nhất: chủ đề của Sổ Hành Trình và bộ sưu tập theo lễ hội, đảo có trang trí nhẹ theo chủ đề (phần trang trí đảo chờ mở D18), và tuần 4 đổi tên cùng huy hiệu như dưới đây. Khi lễ hội quay lại năm sau, món miễn phí cũ nhận lại được, món trả phí cũ về cửa hàng, và bộ có thêm 1 món mới.

### FEST_SPRING_DRAGON — Lễ hội Xuân Rồng (vòng 1)

| Mục | Nội dung |
|---|---|
| Thời gian | Vòng 1, ví dụ 25/01–21/02/2027. Chứa Tết Nguyên Đán (§3) |
| Chủ đề | Hoa đào, hoa mai, đèn lồng đỏ, rồng múa |
| Sổ Hành Trình | Ngoại hình rồng "Rồng Mai Vàng", VFX kỹ năng "Pháo Hoa Xuân", trang phục thủ lĩnh "Áo Gấm Xuân", khung "Câu Đối" |
| Bộ sưu tập (4 món) | 2 miễn phí: huy hiệu-khung "Bao Lì Xì", trang phục thủ lĩnh "Khăn Xuân"; 1 trong Sổ: "Rồng Mai Vàng"; 1 bán lẻ: VFX "Pháo Hoa Xuân" |
| Thưởng đủ bộ | Nhạc nền đảo "Xuân Trên Đảo Rồng" |
| Tuần 4 | "Chợ Hoa Xuân", huy hiệu "Người Đi Chợ Hoa" |

### FEST_SUMMER_CORAL — Hè San Hô (vòng 6)

| Mục | Nội dung |
|---|---|
| Thời gian | Vòng 6, ví dụ 14/06–11/07/2027 |
| Chủ đề | Biển, san hô, sóng, cá phát sáng |
| Sổ Hành Trình | Ngoại hình rồng "Rồng Vảy San Hô", VFX "Bọt Sóng", trang phục thủ lĩnh "Áo Thủy Thủ", khung "Rạn San Hô" |
| Bộ sưu tập | 2 miễn phí: khung "Vỏ Ốc", trang phục "Mũ Rơm"; 1 trong Sổ: "Rồng Vảy San Hô"; 1 bán lẻ: VFX "Bọt Sóng" |
| Thưởng đủ bộ | Nhạc nền đảo "Sóng Hè" |
| Tuần 4 | "Hội Biển", huy hiệu "Thợ Lặn" |

### FEST_AUTUMN_MOON — Đêm Trăng Thu (vòng 9)

| Mục | Nội dung |
|---|---|
| Thời gian | Vòng 9, ví dụ 06/09–03/10/2027. Chứa Trung Thu (§3) |
| Chủ đề | Trăng tròn, đèn ông sao, đèn kéo quân |
| Sổ Hành Trình | Ngoại hình rồng "Rồng Đèn Lồng", VFX "Ánh Trăng", trang phục "Áo Rước Đèn", khung "Đèn Kéo Quân" |
| Bộ sưu tập | 2 miễn phí: khung "Đèn Ông Sao", huy hiệu "Bánh Trung Thu"; 1 trong Sổ: "Rồng Đèn Lồng"; 1 bán lẻ: VFX "Ánh Trăng" |
| Thưởng đủ bộ | Nhạc nền đảo "Đêm Rước Đèn" |
| Tuần 4 | "Đêm Hội Trăng", huy hiệu "Người Rước Đèn" |

### FEST_WINTER_AURORA — Đông Cực Quang (vòng 12)

| Mục | Nội dung |
|---|---|
| Thời gian | Vòng 12, ví dụ 29/11–26/12/2027. Chứa Giáng Sinh (§3) |
| Chủ đề | Cực quang, băng, sao đêm |
| Sổ Hành Trình | Ngoại hình rồng "Rồng Cực Quang", VFX "Tinh Thể Băng", trang phục "Áo Choàng Lông", khung "Bầu Trời Cực Quang" |
| Bộ sưu tập | 2 miễn phí: khung "Bông Tuyết", trang phục "Khăn Len"; 1 trong Sổ: "Rồng Cực Quang"; 1 bán lẻ: VFX "Tinh Thể Băng" |
| Thưởng đủ bộ | Nhạc nền đảo "Đêm Cực Quang" |
| Tuần 4 | "Hội Đông", huy hiệu "Người Ngắm Cực Quang" |
| Ghi chú | Skin Đảo "Tuyết nhẹ" (`SKIN_005`, của `EVT_WINTER` cũ) chờ mở D18 |

---

## 3. Ngày lễ theo lịch

Chạy song song với sự kiện tuần, không đổi cách tính điểm tuần. Khung tính theo UTC, mở sớm và đóng muộn 1 ngày so với số ngày ghi dưới đây. Vào game ở nửa số ngày của dịp lễ (làm tròn lên) thì nhận cả hai phần thưởng. Cửa hàng có tối đa 1 món của dịp lễ, năm sau quay lại.

| Mã | Tên | Ngày (chưa tính đệm) | Hoạt động | Tổ chức | Phần thưởng | Món ở cửa hàng |
|---|---|---|---|---|---|---|
| HOL_NEW_YEAR | Năm Mới | 31/12–02/01 (3 ngày) | Vào game và có ít nhất một hành động hợp lệ | Bầu trời đảo có pháo hoa lúc 00:00 giờ máy (hình ảnh cục bộ) | Huy hiệu "Năm Mới [năm]", khung "Đêm Giao Thừa" | VFX "Pháo Hoa Năm Mới" |
| HOL_TET | Tết Nguyên Đán | 2 ngày trước mùng 1 tới mùng 4 âm lịch (6 ngày) | Như trên | Thủ lĩnh mặc áo Tết, rồng đội mũ lân khi đứng yên. Thẻ "Chúc Tết" có câu chúc chọn sẵn (không tự nhập), lưu ảnh qua Showcase nếu Showcase đã bật | Huy hiệu "Tết [năm con giáp]", trang phục thủ lĩnh "Áo Dài Tết" | Ngoại hình rồng "Rồng Lân" |
| HOL_VALENTINE | Rồng Đôi | 13–15/02 (3 ngày) | Như trên; gợi ý (không bắt buộc) ghé tổ ấp | Hai rồng ở gần nhau thỉnh thoảng có hiệu ứng trái tim (chỉ hình ảnh, không đổi lai tạo) | Huy hiệu "Rồng Đôi", khung "Trái Tim Vảy" | VFX "Cánh Hoa Hồng" |
| HOL_MID_AUTUMN | Trung Thu | 13–17/8 âm lịch (5 ngày) | Như trên | Rồng con cầm đèn ông sao đi quanh đảo buổi tối | Huy hiệu "Trăng Rằm", khung "Chị Hằng" | Ngoại hình rồng "Rồng Đèn Cá Chép" |
| HOL_HALLOWEEN | Đêm Hội Ma Rồng | 27/10–02/11 (7 ngày) | Như trên | Bí ngô phát sáng quanh nhà chính, rồng đeo mặt nạ khi ngủ | Huy hiệu "Bí Ngô Rồng", trang phục thủ lĩnh "Áo Choàng Phù Thủy" | VFX "Lửa Ma Trơi" |
| HOL_CHRISTMAS | Giáng Sinh | 22–28/12 (7 ngày) | Như trên | Cây thông nhỏ cạnh nhà chính, tuyết rơi nhẹ ở đảo (phần đổi môi trường đảo chờ D18) | Huy hiệu "Đêm Thánh", trang phục "Mũ Ông Già Tuyết" | Ngoại hình rồng "Rồng Tuần Lộc" |
| HOL_ANNIVERSARY | Sinh nhật Wings to Light | Ngày ra mắt ±3 (7 ngày) | Như trên | Thẻ cảm ơn của nhà phát triển, số ngày người chơi đã ở trên đảo | Huy hiệu "Sinh nhật [số năm]", khung "Bánh Kem Rồng" | Gói Đỡ Đầu của phiên bản (không giảm giá giả) |

Ngày âm lịch lấy từ bảng `lunar_table` trong dữ liệu. Không làm ngày lễ chính trị, quốc gia, và không làm Quốc tế Thiếu nhi.

---

## 4. Sự kiện cá nhân

### WELCOME_BACK_V1 — Chào mừng trở lại

| Mục | Nội dung |
|---|---|
| Ai được nhận | Đã qua tutorial, vắng ít nhất 30 ngày. Lần kích hoạt sau phải cách lần trước ít nhất 90 ngày |
| Thời gian | 7 ngày tính từ lần đăng nhập quay lại |
| Tổ chức | Bước 1: thẻ "Đảo của bạn trong lúc vắng" liệt kê rồng (kể cả rồng bảo tồn), đệm sản xuất, việc đã xong, thưởng đủ điều kiện; tắt được. Bước 2: thẻ "Trở lại" trên màn Sự kiện với thanh 7 ô ngày |
| Hoạt động tính | Bất kỳ hành động hợp lệ nào trong ngày |
| Mốc 1 ngày | Huy hiệu "Trở Về Đảo" |
| Mốc 3 ngày | 1 món bộ sưu tập miễn phí của mùa đã lỡ (mới nhất trước) |
| Mốc 5 ngày | Thêm 1 món bộ sưu tập miễn phí đã lỡ |
| Không làm | Không bù tài nguyên, không tăng tốc, không mời mua, không đếm ngược, không thông báo đẩy kéo về |

---

## 5. Sự kiện không xếp lịch

| Mã | Tên | Lý do |
|---|---|---|
| EVT_HARVEST | Mùa thu hoạch | Sự kiện thủ công cũ trong `event_catalog`, đã thay bằng Lễ hội Kiến Thiết |
| EVT_CARE | Tuần chăm rồng | Đã thay bằng Mùa Sinh Sôi |
| EVT_WINTER | Đảo tuyết | Đã thay bằng Đông Cực Quang; Skin Đảo `SKIN_005` chờ D18 |
| EVT_RESEARCH_WEEKEND | Cuối tuần nghiên cứu | P2, tạm dừng |
| Mùa giải League, boss liên minh | — | P3, tạm dừng |

## 6. Giao diện: màn Sự kiện và lịch trình

Người dùng gửi ảnh tham khảo bố cục màn sự kiện và lịch sự kiện của một game chiến thuật khác (2026-12-08). Wings to Light dùng **cùng kiểu bố cục** (danh sách bên trái, bảng chi tiết bên phải, lịch dạng thanh theo tuần) nhưng nội dung, tên, hình và cơ chế là của Wings to Light, theo luật ở §0.

### 6.1 Bố cục màn Sự kiện (thay cho 3 thẻ ở §0)

| Vùng | Nội dung |
|---|---|
| Cột trái | Mục đầu tiên luôn là **Lịch trình sự kiện**. Ngay dưới là nhóm "Có quà chờ nhận", gồm các sự kiện có mốc chưa bấm nhận. Sau đó là các sự kiện đang chạy, xếp theo giờ kết thúc gần nhất. Mỗi mục có biểu tượng riêng và tên ngắn |
| Đầu bảng phải | Tên sự kiện, khung UTC (ví dụ "UTC 03/02/2027 – 10/02/2027"), **giờ kết thúc thật và thời gian còn lại**. Thời gian còn lại chỉ để thông tin, không nhấp nháy. Không dùng đếm ngược cho món bán |
| Thân bảng | Tranh minh họa sự kiện; thanh 7 ô ngày (hoặc theo độ dài sự kiện) với 3 mốc; dòng "Hôm nay đã tính: Có/Chưa" và một câu gợi ý hành động hợp lệ |
| Hàng thưởng | Biểu tượng từng phần thưởng của các mốc; chạm để xem trước miễn phí trên rồng hoặc thủ lĩnh |
| Nút | **Nhận** khi đạt mốc. Nút (i) mở luật: hành động tính, khung giờ, việc không hồi tố |
| Tab | Chỉ có tab "Cá nhân". Tab liên minh để dành cho P3, không hiện trước khi mở |

### 6.2 Lịch trình sự kiện

Màn lịch hiện 4 tuần của vòng hiện tại, mỗi tuần một hàng 7 ngày (thứ Hai tới Chủ nhật), mỗi sự kiện là một thanh màu kéo dài đúng số ngày. Chạm thanh để mở sự kiện đó. Sự kiện tương lai hiện tên và ngày nhưng chưa hiện phần thưởng chưa công bố. Lớp hiển thị, từ trên xuống: Sổ Hành Trình, lễ hội mùa, sự kiện tuần, ngày lễ, Chào mừng trở lại (chỉ người được nhận mới thấy). Tối đa 5 lớp cùng lúc.

Ví dụ vòng 1 (Lễ hội Xuân Rồng, 2027), sinh từ [liveops-28d-v1.json](../../../GameData/design/liveops-28d-v1.json):

![Lịch sự kiện ví dụ vòng 1](img/liveops-calendar-example.svg)

### 6.3 Đối chiếu với các kiểu sự kiện trong ảnh tham khảo

| Kiểu trong ảnh | Wings to Light | Lý do |
|---|---|---|
| Lịch dạng thanh theo tuần, nhiều sự kiện chồng nhau | **Dùng** (§6.2) | Người chơi thấy trước cả vòng, không bỏ lỡ |
| Danh sách sự kiện bên trái, mục "đáng chú ý" | **Dùng**, đổi thành "Có quà chờ nhận" | Chỉ báo khi có việc thật cần làm |
| Hiện khung UTC và thời gian còn lại | **Dùng**, chỉ để thông tin | Luật cấm đếm ngược áp cho món bán, không cho giờ sự kiện |
| Thử thách boss tốn điểm thể lực, rương bí ẩn khi kết thúc | **Không** | Wings to Light không có thể lực; rương ngẫu nhiên trái luật không thưởng ngẫu nhiên. Màn PvE mới hay Tháp Thử thách đang tắt (DIR12) |
| Tab và sự kiện liên minh, tổng động viên | **Để P3** | Liên minh đang tạm dừng |
| Bảng xếp hạng người mạnh nhất | **Không** | Cạnh tranh giữa người chơi theo sức mạnh, trái định hướng 0 P2W và luật solo tới hết P2 |
| Ưu đãi "bây giờ hoặc không bao giờ" | **Không** | Khan hiếm giả |
| Rương quay thưởng theo chủ đề | **Không** | Vật phẩm ngẫu nhiên, nhất là khi trả tiền, bị cấm |
| Sự kiện chỉ mở cho một số máy chủ | **Không** | Wings to Light không chia máy chủ cạnh tranh |
| Thưởng tài nguyên, tăng tốc, vật phẩm sức mạnh | **Không** | Sự kiện chỉ thưởng mỹ phẩm |

## 7. Việc cần làm trước khi chạy

- Thêm luật tiến độ `rewarded_pve_wins_with_family` và `daily_complete` vào `progress_event_rules`.
- Thêm ngày âm lịch Tết từ 2029 vào `lunar_table`.
- Làm asset cho các phần thưởng đặt tên ở trên; tên hiện chỉ là tên thiết kế.
- Đặc tả màn Sự kiện và Lịch trình (§6) theo bộ UX H-series, chuỗi văn bản vi/en, biểu tượng từng sự kiện.
- Thử ranh giới tuần, ranh giới dịp lễ, kết nối lại, nhận thưởng lặp trên staging.
