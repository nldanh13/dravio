# D02 — Tân thủ và hành trình người chơi

**Cập nhật ưu tiên 2026-12-05:** [D01](D01-Account.md) thủ lĩnh là hình ảnh đại diện, người chơi điều khiển trực tiếp; cảnh xây đầu tiên cùng Rồng Mộc giữ như trình bày, không tạo hệ chỉ số lao động của thủ lĩnh. [D11.07–08/17–18/38–39](D11-Economy.md) nông trại tự sản xuất có đệm hữu hạn, kể cả khi đăng xuất; thu hoạch thủ công nhập toàn bộ, phần vượt ngưỡng có nguy cơ bị cướp, phần trong ngưỡng bảo vệ tuyệt đối. [D09](D09-Elements.md) Mộc không tạo buff sản xuất hay sinh học.


**Đặc tả gameplay đang xây dựng | 2026-12-04.** Nguồn: [checkpoint quyết định](../CHECKPOINT_2026-12-04.md). Phần diễn giải và luồng được phát triển từ lựa chọn đã chốt; mọi UI, mô hình dữ liệu, kiểm thử và quy tắc ghi là đề xuất chưa được duyệt riêng. Không phải bản chép nguyên văn hội thoại. **Đặc tả chi tiết và số liệu:** [D02-Tutorial-Detail.md](D02-Tutorial-Detail.md).

## 1. Mục tiêu
Giới thiệu đảo hoang, rồng và vòng lặp kinh tế bằng một hành trình có ý nghĩa thay vì nhiều màn hướng dẫn bắt buộc. Rồng Mộc là người bạn đồng hành đầu tiên; sau khi hoàn thành vòng xây–thu hoạch–cho ăn, người chơi tự do phát triển. Nhà chính và tổ rồng đã có sẵn theo GDD 1.0; lý do hai công trình có sẵn trên đảo hoang là bí ẩn dẫn truyện, giải ở [cốt truyện §2](../02-World-Art-Audio/LORE.md#2-bối-cảnh). Tân thủ chỉ để người chơi thấy điều lạ, không giải thích.

## 2. Kịch bản bắt buộc (D02.01–18)
| Giai đoạn | Trải nghiệm, thao tác và phản hồi | Quyết định |
|---|---|---|
| Đến đảo | Thuyền đưa thủ lĩnh đến đảo hoang; người chơi khám phá và phát hiện trứng cổ. Trước khi nở chỉ dùng gợi ý trực quan. | 01–02 |
| Trứng cổ | Trứng đầu tiên cố định là Rồng Mộc, không xổ ngẫu nhiên loài khác. Mang về tổ hiện có. | 03–04 |
| Ấp | Thời gian chính xác 7 giây, là ngoại lệ tân thủ, không áp dụng cho toàn hệ thống ấp. Hiện tiến trình. | 05 |
| Đồng hành | Rồng Mộc nở và hướng dẫn khám phá/xây dựng. Không chặn luồng bằng yêu cầu đặt tên, vuốt ve hay cho ăn tức thì. | 06 |
| Xây | Công trình đầu tiên là nông trại. Chỉ vị trí cố định được hướng dẫn trong bước này; sau đó được di chuyển. Thủ lĩnh và Rồng Mộc xây cùng nhau. | 07–09 |
| Hoàn thành | Nông trại đầu tiên miễn phí và hoàn thành ngay. Các công trình sau theo D04. | 10–11 |
| Sản xuất | Nông trại tự sản xuất có giới hạn, không cần gieo hạt hay gán rồng, vẫn tiến triển khi không đăng nhập. | 12 |
| Thu hoạch | Cho phép thu hoạch riêng và hàng loạt; hướng dẫn lần đầu. Xử lý phần vượt kho chưa chốt. | 13 |
| Chăm sóc | Sau lần thu hoạch đầu, hướng dẫn dùng thức ăn cho rồng. Có thủ công và tự động trong hệ thống chung. | 14–15 |
| Mốc đầu | Lần cho ăn hướng dẫn đưa rồng từ cấp 1 lên cấp 2 ngay; không đổi tuổi sinh học. | 16 |
| Tự do | Kết thúc mọi hướng dẫn bắt buộc; nhiệm vụ và gợi ý tùy chọn vẫn khả dụng. | 17–18 |

### Luồng minh họa
~~~mermaid
flowchart TD
 A[Thuyền cập đảo] --> B[Khám phá trứng cổ]
 B --> C[Tổ rồng có sẵn]
 C --> D[Ấp 7 giây]
 D --> E[Rồng Mộc hướng dẫn]
 E --> F[Xây nông trại miễn phí tức thời]
 F --> G[Tự sản xuất thức ăn]
 G --> H[Thu hoạch]
 H --> I[Cho ăn: Lv1 → Lv2]
 I --> J[Tự do phát triển]
~~~

### Cải tiến 2026-12-05 — Hành trình đầu tiên (D02.18)
Sau mốc cấp 2, mở chuỗi khoảng 8–10 nhiệm vụ gợi ý cho 30–60 phút đầu, **không bắt buộc**: thu hoạch lần hai, lát đường, dọn một chướng ngại, xây công trình kinh tế tiếp theo, nâng nhà chính lên cấp 2, ấp quả trứng thứ hai, cho rồng hỗ trợ xây. Luôn chỉ hiện **một mục tiêu kế tiếp** ở góc màn hình, có nút ẩn; không mũi tên ép, không khóa menu, không hộp thoại dài. Mỗi bước thưởng nhỏ đủ để bước sau làm được ngay, nên người chơi không bị kẹt thiếu tài nguyên. Hoàn thành chuỗi mở thợ xây thứ ba (xem D04.14). Danh sách bước và phần thưởng là đề xuất.

Chi tiết: [Cải tiến 2026-12-05 §8](IMP-2026-12-05-Improvements.md).

## 3. Hành vi giao diện — đề xuất
Chỉ làm nổi bật mục tiêu hiện tại. Khi trứng đang ấp, người chơi nhìn thấy tiến độ; sau nở, camera tập trung rồng và chỉ dẫn đến nông trại. Khi thu hoạch thành công, số thức ăn hiển thị thay đổi. Mốc lên cấp là phần thưởng hiểu vòng lặp chăm sóc, không phải biến đổi mô hình trưởng thành. Không bắt buộc kéo dài tutorial để giới thiệu mọi menu.

## 4. Trạng thái và phục hồi — đề xuất kỹ thuật
Lưu bước tân thủ và cờ hoàn thành giao dịch trên máy chủ. Nếu đóng ứng dụng giữa lúc ấp, khi quay lại đọc mốc hoàn thành; nếu đã tạo rồng thì không tạo thêm. Nông trại đầu tiên, phần thưởng cấp 2 và các hành động khởi tạo cần idempotent để không nhân đôi khi mất mạng. Không buộc làm lại các bước đã hoàn thành. Đây là giải pháp triển khai đề xuất, không phải giao thức đã duyệt.

## 5. Các ngoại lệ và kiểm thử
- Rồng non được hỗ trợ xây nông trại đầu tiên (D02.09); ma trận tuổi D06.31 không được xóa ngoại lệ này.
- Sau tân thủ, nông trại được di chuyển theo D03; xây dựng tiếp theo dùng D04.
- Tách rõ cấp độ, tuổi sinh học và tiến hóa.
- Kiểm thử: trứng nở sau 7 giây; nhận đúng một Rồng Mộc; công trình đầu không trừ tài nguyên; lần cho ăn đầu chỉ tăng cấp một lần; reconnect ở từng bước; sau cấp 2 không còn chặn người chơi bằng tutorial.
- Cần chốt sản lượng lần đầu, thời gian tạo thức ăn, lượng thức ăn cho mốc cấp 2, lời thoại, đoạn phim và chỉ dẫn.

## Phụ lục — truy vết quyết định
| ID | Chọn | Nội dung đã ghi nhận |
|---|---|---|
|D02.01|Tùy chỉnh|Thuyền đưa thủ lĩnh tới đảo hoang, tìm thấy trứng cổ.|
|D02.02|C|Rồng đầu tiên hướng dẫn sau khi nở; trước đó chỉ gợi ý trực quan.|
|D02.03|A|Rồng đầu tiên cố định là Rồng Mộc.|
|D02.04|B|Mang trứng về tổ rồng có sẵn để ấp.|
|D02.05|Tùy chỉnh|Trứng đầu tiên ấp 7 giây, ngoại lệ tân thủ.|
|D02.06|D|Rồng dẫn thủ lĩnh khám phá/xây dựng, không bắt buộc đặt tên/vuốt ve/cho ăn ngay.|
|D02.07|A|Công trình đầu tiên là nông trại.|
|D02.08|A|Vị trí xây đầu tiên hướng dẫn cố định, sau đó di chuyển được.|
|D02.09|D|Thủ lĩnh và Rồng Mộc xây nông trại đầu tiên.|
|D02.10|A|Nông trại đầu tiên miễn phí.|
|D02.11|A|Xây đầu tiên tức thời.|
|D02.12|A|Nông trại tự sản xuất, không cần rồng/gieo hạt; có giới hạn, tiếp tục khi không đăng nhập.|
|D02.13|E|Thu hoạch riêng và hàng loạt; xử lý tràn kho cần chi tiết hóa.|
|D02.14|B|Cho rồng ăn sau lần thu hoạch đầu.|
|D02.15|E|Cho ăn thủ công và tự động.|
|D02.16|B|Lần cho ăn đầu tăng cấp 1→2, không đổi tuổi sinh học.|
|D02.17|E|Kết thúc hướng dẫn bắt buộc sau đó, tự do phát triển.|
|D02.18|Tùy chỉnh|Tự do sau hướng dẫn; thêm chuỗi gợi ý không bắt buộc 'Hành trình đầu tiên' cho 30–60 phút đầu. Cập nhật Cải tiến 2026-12-05, thay A.|

## DRAGON_DISCLOSURE_V1 — tân thủ không quá tải
Giữ TUT_001–011 và Journey nguyên trạng; nở → chăm sóc → first_feed Lv2, không dạy 7 trục cùng lúc. Sau tutorial, mốc hành động kích hoạt trợ giúp ngắn, tối đa 1 concept/context và 2 tip/phiên; skip giải thích, không skip mutation bắt buộc. [Đặc tả](../06-UX-UI/DRAGON-DISCLOSURE-P1.md). Không khóa gameplay theo ngày/seen flags.

### Đọc tutorial_steps theo sự kiện

Lọc theo phase đang bật và section. Với phần bắt buộc, sự kiện đã commit dẫn tới bước có structured.previous_event tương ứng. Sự kiện tutorial_done tại TUT_011 kết thúc hướng dẫn. First Journey là chuỗi tùy chọn, P1 có chín bước. TUT_026 chờ P2; khi P2 tắt, thợ thứ ba vẫn có đường mở theo HQ4. Giữ nguyên ID trong dữ liệu lưu và receipt. Số bản ghi, thứ tự lưu JSON và khoảng trống TUT_012–016 không tham gia tính hoàn thành.
