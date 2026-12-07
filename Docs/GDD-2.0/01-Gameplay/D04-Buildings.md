# D04 — Công trình, thợ xây và nâng cấp

**Cập nhật ưu tiên 2026-12-05:** [D01](D01-Account.md) thủ lĩnh chỉ hiện diện hình ảnh, không phải đơn vị lao động có chỉ số; thợ xây và rồng hỗ trợ theo D04. [D09.32–33](D09-Elements.md) nguyên tố không ảnh hưởng sản xuất/xây dựng. [D11](D11-Economy.md) một công trình mỗi loại tài nguyên sản xuất được, hai kho, sức chứa kho là ngưỡng bảo vệ tuyệt đối; thu hoạch và hàng khai thác nhập toàn bộ, không giữ hàng dư ngoài kho. Đặt trước không tăng bảo vệ, thiếu do cướp xử lý D11.42–43. Các mô tả cũ mâu thuẫn được thay bằng luật mới.


**Đặc tả gameplay đang xây dựng | 2026-12-04.** Nguồn: [checkpoint quyết định](../CHECKPOINT_2026-12-04.md). Phần diễn giải và luồng được phát triển từ lựa chọn đã chốt; mọi UI, mô hình dữ liệu, kiểm thử và quy tắc ghi là đề xuất chưa được duyệt riêng. Không phải bản chép nguyên văn hội thoại. **Đặc tả chi tiết và số liệu:** [D04-Buildings-Detail.md](D04-Buildings-Detail.md).

## 1. Kiến trúc và phân loại (D04.01–11, 42–44, 50)
Nhà chính là trục tiến trình, tối đa cấp 25, footprint 5×5 không đổi qua nâng cấp. Kiến trúc phát triển theo thời đại, có biến đổi nhỏ từng cấp và lớn ở mốc. Ngoại hình nguyên tố nhà chính mở bằng nghiên cứu/skin/sự kiện/thành tựu, không phụ thuộc rồng đại diện, chỉ thẩm mỹ. Island Skin là hệ thống khác. Công trình chia nhóm quản lý, kinh tế, rồng, nghiên cứu, phòng thủ, khám phá, xã hội/giao thương, chế tạo, trang trí. Kết hợp chuyên dụng và đa chức năng; không mặc định mỗi tính năng cần một tòa nhà.

Cấp và số lượng công trình phụ thuộc loại và nhà chính; cấp công trình không vượt cấp nhà chính. Ngoại lệ đã chốt ở D11.09–15: bảy công trình kinh tế (mỏ vàng, nông trại, xưởng gỗ, mỏ đá, công trình tinh thể, kho cơ bản, kho tinh thể) mỗi loại tối đa một, không nhân bản theo cấp nhà chính; ngoại lệ cải tiến 2026-12-05: nông trại thứ hai ở nhà chính 10, mỏ vàng thứ hai ở nhà chính 18. Mở công trình thường qua nhà chính, loại đặc biệt qua nghiên cứu/nhiệm vụ/bản thiết kế. Không áp một tổng cap chung khi chưa thử nghiệm; kiểm soát từng loại, đất và hiệu suất. Footprint cố định khi nâng cấp; kích thước ngoài nhà chính và đường chưa duyệt. Tổ rồng dùng chung chức năng ấp/kho, không thêm công trình lai riêng (D07); không công trình chăm sóc sinh học riêng (D06).

## 2. Nguồn lực xây dựng (D04.12–23)
Thủ lĩnh chỉ huy, thợ xây thực hiện, rồng hỗ trợ. Tối đa 5 thợ, 2 miễn phí và 3 mua bằng kim cương. Nhà thợ xây dùng chung, không có cấp; hiệu suất phát triển bằng nghiên cứu, thiên phú và rồng. Người chơi phân bổ từ một đến toàn bộ thợ vào một dự án hoặc chia nhiều dự án. Hiệu suất biên giảm dần: thợ thứ hai có đóng góp thêm nhưng không mặc nhiên nhân đôi tốc độ. Hệ số cụ thể chưa duyệt.

Thợ được điều chuyển tự do. Dự án còn ít nhất một thợ tiếp tục, kể cả không đăng nhập; rút hết thợ thì tạm dừng, bảo tồn tiến độ. Mỗi dự án có tối đa một rồng hỗ trợ, gán thủ công hoặc tự động theo thiết lập. Rồng tiêu năng lượng theo thời gian; hết năng lượng thì ngừng hỗ trợ, thợ vẫn làm. Có thể luân chuyển rồng phù hợp; không cho một rồng thực hiện hai nhiệm vụ chủ động đồng thời (D05.15). Dọn chướng ngại không chiếm thợ theo D03.14.

**Cải tiến 2026-12-05 (D04.14):** thợ xây gồm **2 miễn phí, 1 mở miễn phí khi hoàn thành chuỗi "Hành trình đầu tiên" (D02.18), 2 mở bằng kim cương**; trần vẫn 5. Người chơi F2P có 3 thợ, đủ để luôn có hai dự án dài và một dự án ngắn chạy song song.

Chi tiết: [Cải tiến 2026-12-05 §1, §7](IMP-2026-12-05-Improvements.md).

## 3. Luồng xây/nâng (D04.24–30)
Nhà chính cần tài nguyên, công trình tiên quyết và thợ rảnh; không có yêu cầu trực tiếp cấp rồng/nghiên cứu. Công trình thường cần tài nguyên, cấp nhà chính, thợ; công trình đặc biệt có tiên quyết riêng. Trong nâng cấp, công trình vận hành đầy đủ theo cấp cũ đến khi hoàn thành. Không phá hủy công trình chức năng; chỉ tạm cất khi bố trí lại. Đường/trang trí ngoại lệ.

| Trạng thái | Hành vi đã chốt |
|---|---|
| Chờ bắt đầu | Giữ chỗ tài nguyên |
| Đang xây/nâng | Trừ tài nguyên khi bắt đầu, dùng thợ |
| Tạm dừng do rút hết thợ | Giữ tiến độ và tài nguyên đã đầu tư |
| Hủy trước bắt đầu | Giải phóng toàn bộ tài nguyên giữ chỗ |
| Hủy sau bắt đầu | Hoàn 50%, không phụ thuộc tiến độ |
| Hoàn thành nâng cấp | Áp cấp mới, chuyển hiệu quả sang cấp mới |

P1 có tăng tốc bằng vật phẩm hợp lệ và hoàn thành miễn phí theo ngưỡng HQ trong builder_rules; xong ngay bằng kim cương chỉ thử nghiệm DIR11, hiện OFF. Hủy job đang chạy hoàn floor 50% chi phí gốc đã trả, job chưa chạy giải phóng khoản đặt trước theo builder_rules. Tạm dừng không phải hủy; khi hủy nâng cấp giữ công trình cấp cũ, mất tiến trình nâng.

## 4. Chuyên môn và hàng chờ (D04.31–39)
Chuyên môn công trình có nhánh, nguyên tố chức năng và nghiên cứu. Đổi chuyên môn cần tài nguyên và thời gian; hiệu quả cũ vẫn hoạt động đầy đủ đến lúc hoàn thành. Không mặc định việc đổi chuyên môn của nhà chính làm thay đổi thuộc tính vì ngoại hình nhà chính chỉ thẩm mỹ.

Hàng chờ xây chung mở rộng qua nghiên cứu. Người chơi đặt ưu tiên, gán thợ thủ công/tự động. Có thể chọn cấp mục tiêu và xếp từng cấp tuần tự, không nhảy cấp, kiểm tra tài nguyên, tiên quyết và sức chứa. Tài nguyên giữ chỗ khi xếp, chỉ tiêu khi bắt đầu. Hủy mục chưa chạy giải phóng, hủy mục đã chạy hoàn 50%. Liên minh có thể giúp giảm thời gian theo công nghệ liên minh. Chưa chốt số lượt giúp, công thức giảm, số ô queue và tương tác giữa giữ chỗ với cướp tài nguyên.

~~~mermaid
flowchart TD
 Q[Chọn công trình / cấp mục tiêu] --> V[Kiểm tra điều kiện và giữ chỗ tài nguyên]
 V --> W[Hàng chờ]
 W --> R[Gán thợ, bắt đầu và tiêu tài nguyên]
 W --> C[Hủy trước bắt đầu: giải phóng toàn bộ]
 R --> P[Tạm dừng: rút hết thợ, giữ tiến độ]
 P --> R
 R --> X[Hủy sau bắt đầu: hoàn 50%]
 R --> F[Hoàn thành: áp cấp mới]
~~~

## 5. Cân bằng công trình và vị trí (D04.40–41, 45–46)
Chi phí/thời gian dùng mô hình kết hợp công thức theo nhóm/thời đại và cân chỉnh mốc quan trọng. Sức mạnh phụ thuộc cấp/loại/chuyên môn, tránh đếm trùng công nghệ, thẩm mỹ không cộng sức mạnh. Vị trí sản xuất/kho thông thường không tạo bonus trực tiếp; phòng thủ/hỗ trợ có vùng ảnh hưởng theo chức năng. Khi vùng chồng nhau, áp giới hạn/giảm dần/mạnh nhất tùy loại, khác loại có thể tương thích. Công thức và phạm vi chưa chốt.

## 6. Giao diện và vận hành (D04.47–49)
Tương tác trực tiếp bằng chọn công trình và bảng quản lý tập trung lọc theo loại/trạng thái, đề xuất nâng cấp. Hiện thông tin theo zoom, mức quan trọng và tùy chỉnh; không phủ đảo bằng mọi nhãn. Thông báo gom nhóm theo ưu tiên. UI đề xuất: thanh thợ 2/5, hàng chờ, tài nguyên giữ chỗ, thời gian dự kiến, nút gán/rút thợ, gán rồng, tạm dừng, tăng tốc, xác nhận hủy kèm mức hoàn.

## 7. Triển khai và kiểm thử đề xuất
Dữ liệu logic: BuildingDefinition/Instance, Builder, BuildJob, ResourceReservation, Assignment, Specialization, SupportEffect. Máy chủ giữ sổ chi/hoàn, tiến độ tại thời điểm đổi tốc độ, nhiệm vụ/hàng chờ, giao dịch hoàn thành đúng một lần. Unity hiển thị timer, animation và footprint. Công trình đang nâng đọc chỉ số cấp cũ; khi nâng hoặc đổi chuyên môn xong cập nhật dữ liệu liên quan.

Kiểm thử: 5 thợ có thể cùng một dự án; thợ tăng tốc theo biên giảm dần; rút hết giữ tiến độ; hết năng lượng rồng không dừng thợ; không quá 1 rồng/dự án; hủy trước/sau bắt đầu trả đúng quy tắc; cấp cũ sản xuất liên tục; nâng nhiều cấp không nhảy; không công trình vượt nhà chính; đổi ngoại hình không đổi sức mạnh; hiệu ứng vùng không cộng vô hạn. Các ngưỡng số chưa duyệt cần thiết kế D11/D12/D24.

## Phụ lục — truy vết quyết định
| ID | Chọn | Nội dung đã ghi nhận |
|---|---|---|
|D04.01|E|Kiến trúc tiến triển theo thời đại và nguyên tố.|
|D04.02|C|Nhà chính tối đa cấp 25.|
|D04.03|D|Mở rộng đảo ở cấp 5,10,18,25.|
|D04.04|E|Nhà chính footprint cố định 5×5, kiến trúc thay đổi.|
|D04.05|E|Biến đổi nhỏ mỗi cấp, lớn theo thời đại, tùy biến nguyên tố.|
|D04.06|E|Ngoại hình nguyên tố nhà chính qua nghiên cứu/skin/sự kiện/thành tựu, không phụ thuộc rồng đại diện; thay C.|
|D04.07|A|Ngoại hình nguyên tố nhà chính chỉ thẩm mỹ, khác Island Skin.|
|D04.08|E|Nhóm công trình quản lý, kinh tế, rồng, nghiên cứu, phòng thủ, khám phá, xã hội/giao thương, chế tạo, trang trí; danh sách cụ thể chưa chốt.|
|D04.09|E|Footprint theo chức năng và ngoại lệ, cố định khi nâng cấp; chỉ nhà chính 5×5 và đường 1×1 đã chốt.|
|D04.10|E|Giới hạn cấp theo loại và không vượt nhà chính.|
|D04.11|Tùy chỉnh|Số lượng theo cấp nhà chính, đường/trang trí ngoại lệ; công trình kinh tế theo D11.25 cập nhật. Cập nhật Cải tiến 2026-12-05.|
|D04.12|E|Thủ lĩnh chỉ huy/thiên phú, thợ xây thực hiện, rồng hỗ trợ.|
|D04.13|B|Tối đa 5 thợ xây.|
|D04.14|Tùy chỉnh|2 thợ miễn phí, 1 mở bằng chuỗi 'Hành trình đầu tiên', 2 mở bằng kim cương; tổng tối đa 5. Cập nhật Cải tiến 2026-12-05, thay B.|
|D04.15|B|Nhà thợ xây dùng chung.|
|D04.16|E|Nhà thợ xây không có cấp; hiệu suất qua công nghệ/thiên phú/rồng.|
|D04.17|D|Tự do phân bổ cả 5 thợ vào cùng hoặc nhiều dự án.|
|D04.18|C|Hiệu suất biên giảm dần khi thêm thợ.|
|D04.19|D|Tự do điều chuyển; rút hết thì tạm dừng, giữ tiến trình; có thợ thì tiếp tục khi không đăng nhập.|
|D04.20|E|Hỗ trợ rồng thủ công/tự động.|
|D04.21|A|Tối đa 1 rồng mỗi dự án.|
|D04.22|B|Tiêu năng lượng theo thời gian; hết năng lượng rồng dừng, thợ tiếp tục.|
|D04.23|E|Luân chuyển rồng thủ công/tự động, nghỉ khi mệt.|
|D04.24|B|Nâng nhà chính cần tài nguyên, công trình tiên quyết, thợ rảnh; không trực tiếp yêu cầu cấp rồng/nghiên cứu.|
|D04.25|E|Nâng công trình thường cần tài nguyên/nhà chính/thợ; loại đặc biệt có tiên quyết riêng.|
|D04.26|B|Công trình hoạt động đầy đủ ở cấp cũ trong lúc nâng.|
|D04.27|B|Hủy xây/nâng hoàn 50%, giữ cấp cũ; tạm dừng giữ tiến trình.|
|D04.28|P1 freeze|Tăng tốc vật phẩm đủ điều kiện và hoàn thành miễn phí theo builder_rules. Xong ngay bằng kim cương yêu cầu DIR11, false trong release_candidate, nên chưa triển khai. Giới hạn 48h chỉ experiment_round2, không tự quote.|
|D04.29|E|Ngưỡng miễn phí tăng theo cấp nhà chính.|
|D04.30|A|Không phá hủy công trình chức năng; cất tạm để bố trí, ngoại lệ đường/trang trí.|
|D04.31|E|Chuyên môn hóa phân nhánh/nguyên tố chức năng/nghiên cứu.|
|D04.32|E|Đổi chuyên môn có tài nguyên và thời gian.|
|D04.33|B|Chuyên môn cũ hoạt động đến khi chuyển xong.|
|D04.34|E|Hàng chờ xây chung, tăng sức chứa bằng nghiên cứu.|
|D04.35|D|Giữ chỗ tài nguyên khi xếp hàng, trừ khi bắt đầu; hủy trước bắt đầu giải phóng toàn bộ, sau bắt đầu hoàn 50%.|
|D04.36|E|Gán thợ thủ công/tự động cho hàng chờ.|
|D04.37|E|Người chơi đặt ưu tiên công việc.|
|D04.38|E|Hỗ trợ liên minh theo công nghệ liên minh.|
|D04.39|E|Chọn cấp mục tiêu, xếp nâng tuần tự và kiểm tra tiên quyết/tài nguyên/sức chứa.|
|D04.40|E|Chi phí/thời gian kết hợp công thức theo nhóm/thời đại và cân chỉnh mốc.|
|D04.41|E|Sức mạnh công trình theo cấp/loại/chuyên môn; không đếm trùng công nghệ, ngoại hình không sức mạnh.|
|D04.42|E|Kết hợp công trình chuyên dụng và đa chức năng.|
|D04.43|E|Không giới hạn tổng cố định; theo từng loại/đất/kiểm thử.|
|D04.44|E|Mở công trình thường theo nhà chính, chuyên biệt theo công nghệ/nhiệm vụ/bản thiết kế.|
|D04.45|E|Vị trí ảnh hưởng theo chức năng; sản xuất/kho thường không, phòng thủ/hỗ trợ có phạm vi.|
|D04.46|E|Hiệu ứng chồng lấp theo loại, giới hạn/giảm dần/mạnh nhất; khác loại tương thích.|
|D04.47|E|Tương tác trực tiếp, quản lý tập trung, lọc, đề xuất.|
|D04.48|E|Hiển thị thông minh theo zoom/độ quan trọng/tùy chỉnh.|
|D04.49|E|Thông báo thông minh tùy chỉnh và gom nhóm.|
|D04.50|E|Ngoại hình theo cấp/thời đại/chuyên môn; footprint cố định, mô-đun/LOD ưu tiên.|
