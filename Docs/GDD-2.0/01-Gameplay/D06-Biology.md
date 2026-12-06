# D06 — Sinh học, chăm sóc và hành vi tự chủ

**Cập nhật ưu tiên 2026-12-05:** [D01.18–20](D01-Account.md) bỏ hệ thống bond thủ lĩnh–rồng và mọi buff/EXP/tâm trạng/thưởng từ giao lưu; thủ lĩnh tự tương tác hình ảnh, không nút riêng. Chăm sóc thủ công/tự động và quan hệ giữa các cá thể rồng vẫn giữ. [D09.31–35](D09-Elements.md) loại ảnh hưởng nguyên tố tới môi trường, sinh học, năng lượng, đói, hồi phục, phát triển, kích thước và công việc; thích ứng theo loài/gen/môi trường vẫn độc lập. [D08.28–29](D08-Evolution.md) dừng mọi nhiệm vụ và đóng băng sinh học khi tiến hóa, không tính bù. [D11](D11-Economy.md) bổ sung tự luân phiên rồng sản xuất, một rồng/công trình, ưu tiên sử dụng tài nguyên và không tự xâm phạm khoản đặt trước. Nội dung cũ mâu thuẫn đã bị thay thế.


**Đặc tả gameplay đang xây dựng | 2026-12-04.** Nguồn: [checkpoint quyết định](../CHECKPOINT_2026-12-04.md), với các quyết định mới D08 được tham chiếu khi liên quan. Nội dung diễn giải từ quyết định đã chốt; các UI, mô hình dữ liệu, kiểm thử và chi tiết ghi là đề xuất chưa được duyệt riêng. Không phải bản chép nguyên văn hội thoại. **Đặc tả chi tiết và số liệu:** [D06-Biology-Detail.md](D06-Biology-Detail.md).

## 1. Mục đích và mô hình trạng thái (D06.01–04)
Rồng sống và tự chăm sóc phù hợp loài/cá thể, không đòi người chơi thao tác liên tục. Nhu cầu chung gồm các chiều như no, năng lượng, sức khỏe, ngủ/nghỉ, tâm trạng, liên kết, thích ứng và xã hội; đây là danh sách khái niệm, số thanh/trường chưa chốt. Một số nhu cầu đặc thù theo loài/nguyên tố/tuổi/gen. Tiêu hao theo thời gian, hoạt động, kích thước, đặc điểm di truyền và môi trường. Tính cách chỉ quyết định hành vi tự chủ, không dùng làm hệ số chỉ số (D06.16). **Chỉ một tài nguyên thức ăn chung**, không thêm thức ăn theo loài/độ hiếm/nguyên tố.

### Cải tiến 2026-12-05 — sinh học tối giản (D06.01–02)
**Máy chủ chỉ tính và lưu ba chỉ số có hậu quả: no, năng lượng, sức khỏe** (cùng tuổi/tăng trưởng D06.26–34), theo timestamp. Đây là những gì ảnh hưởng công việc, nghỉ ngơi và hồi phục.
- **Tâm trạng** không lưu: Unity suy ra từ ba chỉ số trên và ngữ cảnh (ngày/đêm, vừa được cho ăn, đang làm việc) để chọn animation, biểu cảm, âm thanh. Đúng D06.14: không ảnh hưởng chỉ số.
- **Tính cách** là dữ liệu tĩnh của cá thể (từ gen D07.18), máy chủ lưu một lần; Unity dùng để chọn kiểu hành vi rảnh.
- **Quan hệ xã hội** là danh sách nhỏ, chỉ ghi ở sự kiện có ý nghĩa (cùng ổ, bố mẹ–con, bạn đời qua lai tạo); không mô phỏng tương tác phía máy chủ. Unity hiển thị đi cùng, chơi đùa.
- Hai thiết bị có thể thấy hành vi rảnh khác nhau; điều này chấp nhận được vì không có hậu quả gameplay.
Lợi ích: giảm tải máy chủ, giảm dữ liệu đồng bộ, người chơi chỉ cần theo dõi ba thứ. Các thanh trạng thái chỉ hiện khi có vấn đề (D06.45).

Chi tiết: [Cải tiến 2026-12-05 §9](IMP-2026-12-05-Improvements.md).

## 2. Vòng chăm sóc (D06.05–13)
Cho ăn riêng hoặc hàng loạt thủ công; tự động theo ngưỡng no nếu bật, còn thức ăn và không xâm phạm dự trữ tối thiểu. Khi thiếu thức ăn, phân tầng đói: giảm hiệu quả, thay đổi tâm trạng, sức khỏe có thể suy giảm, từ chối hoạt động và vào trạng thái bảo tồn khi rất đói; không chết đói. Mức no, ngưỡng và tốc độ tiêu hao chưa chốt. Không bệnh, nhiễm trùng, bệnh di truyền; không hệ thống thuốc trị bệnh. Sức khỏe sinh học tách HP chiến đấu, không tác động trực tiếp qua lại. Hồi phục tự nhiên qua thức ăn, ngủ, nghỉ, môi trường, kể cả khi không đăng nhập.

Ngủ thích ứng ngày/đêm, năng lượng, tuổi, loài, nhiệm vụ và môi trường. Rồng chọn nơi nghỉ phù hợp, ưu tiên habitat, không có công trình ngủ riêng. Có thể đánh thức thủ công hoặc tự động khi khẩn cấp; phản ứng theo tình trạng sinh học. Năng lượng có dung lượng, tiêu hao, hồi phục thích ứng theo cá thể. Hết năng lượng phải dừng hỗ trợ xây, thợ tiếp tục. Ngủ và nghỉ có thể được biểu diễn bằng trạng thái khác nhau, quy tắc chi tiết chưa chốt.

## 3. Tâm trạng, tính cách và liên kết (D06.14–23)
Tâm trạng chỉ tác động hình ảnh/hành vi (animation/âm thanh), không trực tiếp ảnh hưởng chỉ số, sản lượng hay chiến đấu. Tính cách có nền bẩm sinh từ gen/loài và phát triển qua tuổi, nuôi dưỡng, môi trường, trải nghiệm; chỉ ảnh hưởng hành vi tự chủ, không trực tiếp chỉ số và không cấm vai trò. Các tác động của đói hoặc năng lượng là cơ chế sinh học riêng, không phải buff/debuff tâm trạng.

**Không còn hệ thống liên kết (bond) thủ lĩnh–rồng** theo D01.18–20: thủ lĩnh tự giao lưu với rồng theo ngữ cảnh, thuần hình ảnh, không EXP, tâm trạng, chỉ số, kỹ năng liên kết hay thưởng. Nội dung D06.18–20 cũ (bond tăng qua chăm sóc, mở kỹ năng liên kết, bảo vệ mốc) là lịch sử, không triển khai.

Quan hệ xã hội giữa rồng có thể gồm gia đình, bạn bè, bạn đời, nhóm; chơi, giao tiếp, đi cùng, nghỉ. Chỉ ảnh hưởng hành vi tự chủ, không cộng sức mạnh, sản xuất hay kỹ năng chiến đấu dựa quan hệ. Lưu mối quan hệ có ý nghĩa và giới hạn, tách phả hệ; không ghi từng lần chơi. Chưa chốt số quan hệ, điều kiện hình thành. Không mặc định cần quan hệ thân thiết để lai tạo.

## 4. Thích ứng và vòng đời (D06.24–34)
Mọi rồng sống được ở nhiều môi trường; môi trường ảnh hưởng hành vi, nhu cầu và hồi phục trong giới hạn, có thể thích ứng dần và mở phát triển đặc biệt. Không bệnh/chết do môi trường. Không bắt buộc chín biome hay xây nơi ở riêng cho mọi nguyên tố.

Bốn giai đoạn cố định: trứng → rồng non → thiếu niên → trưởng thành. Tuổi tiếp tục sau trưởng thành nhưng không tạo giai đoạn già/cổ đại riêng; không chết già, không mất cấp/kỹ năng/sức mạnh vì tuổi. Tăng trưởng theo thời gian, loài/gen/dinh dưỡng/sức khỏe/môi trường, độc lập EXP. Chăm sóc, nghiên cứu, habitat và vật phẩm có thể tăng tốc trong giới hạn, không bỏ qua giai đoạn. Hoạt động mở theo tuổi: non làm nhẹ, thiếu niên nhiều hơn, trưởng thành đầy đủ nếu đủ điều kiện. **Ngoại lệ tân thủ:** rồng non hỗ trợ xây nông trại đầu tiên (D02.09). Điều kiện sinh sản cần trưởng thành (D07.20); tiến hóa theo từng nhánh và tuổi (D08.05). Không mặc nhiên tiến hóa làm trưởng thành.

Hình ảnh sinh trưởng thay đổi tỷ lệ cơ thể và kích thước dần; dùng rig/material/LOD tương thích. Tiến hóa hình thái không đổi kích thước theo D08.13. Hồ sơ tăng trưởng hiện giai đoạn, tiến độ, ước tính và điều kiện ảnh hưởng. Thời lượng từng loài và ngưỡng chuyển tuổi chưa chốt.

## 5. Tương tác, hành vi và nhiệm vụ (D06.35–38)
Người chơi có thể cho ăn, gọi, cho theo, chỉ vị trí, điều khiển và đưa rồng khám phá; phản hồi theo cá thể. Không có nút vuốt ve/giao lưu thủ lĩnh riêng: giao lưu thủ lĩnh–rồng diễn ra tự động, chỉ là hình ảnh (D01.18–20). Rồng chơi tự chủ với môi trường hoặc rồng khác, không bắt buộc, không tăng sức mạnh trực tiếp. Hành vi thông minh cân nhắc nhu cầu, công việc, khẩn cấp, tính cách và môi trường. Hệ thống phối hợp nhiệm vụ giữ tiến trình khi tạm dừng, cho rồng tự chăm sóc rồi tiếp tục hoặc thay thế khi loại nhiệm vụ cho phép. Không mặc định chuyển nhiệm vụ cá nhân như tiến hóa/sinh sản sang rồng khác. Thứ tự ưu tiên chính xác chưa chốt.

### Sơ đồ hành vi đề xuất
~~~mermaid
flowchart TD
 A[Đánh giá trạng thái] --> B{Có nhu cầu khẩn cấp?}
 B -->|Có| C[Chăm sóc hoặc bảo tồn]
 B -->|Không| D{Đủ điều kiện nhiệm vụ?}
 D -->|Có| E[Thực hiện nhiệm vụ]
 D -->|Không| F[Chờ / thay thế nếu cho phép]
 C --> A
 E --> A
 F --> G[Hành vi tự chủ nếu rảnh]
~~~
Sơ đồ là minh họa, không chốt ưu tiên giữa phòng thủ và nhu cầu sinh học.

## 6. Quản lý đàn (D06.39–45)
Bảng quản lý tập trung theo cá thể/nhóm/habitat/tất cả. Cho phép bật auto care, đặt dự trữ, ưu tiên; nếu thức ăn khan hiếm hệ thống phân bổ thích ứng theo đói, sức khỏe, tuổi, nhiệm vụ và ưu tiên người chơi. Chưa chốt thứ tự và tỷ lệ. **Không có dự báo** tiêu hao, sản lượng, cạn kho hay tăng trưởng và không có đề xuất tự động (D06.41 cập nhật 2026-12-05, khớp D11.47). Tự động hóa chỉ trong quyền đã cấp, các lựa chọn quan trọng như sinh sản, tiến hóa, chi kim cương cần xác nhận. Cảnh báo gom nhóm theo mức độ/tùy chỉnh; ngoài đảo chỉ hiện trạng thái khi cần, không phủ thanh trạng thái của rồng khỏe.

## 7. Khi không đăng nhập và ngày đêm (D06.42, 46–50)
Không chế độ chơi mất mạng; nhưng tiến trình máy chủ tiếp tục khi tài khoản không đăng nhập. Tính lại mức no, năng lượng, tuổi, công việc và hồi phục theo timestamp/sự kiện, bảo tồn nếu thiếu thức ăn, không chết. Không có công trình riêng để ngủ/chơi/hồi phục. Ngày đêm đồng bộ toàn cầu, chu kỳ đúng 120 phút (12 chu kỳ/ngày thực), thiết bị tính ánh sáng theo giờ máy chủ. Ngày đêm ảnh hưởng ngủ/hành vi có giới hạn; thời tiết chủ yếu hình ảnh, không trực tiếp gián đoạn chiến đấu/sản xuất. Ban ngày, ban đêm và sóng biển là ưu tiên đồ họa đầu tiên; chưa chốt phân đoạn bình minh/hoàng hôn.

## 8. Kiến trúc và dữ liệu đề xuất
Máy chủ quản lý trạng thái sinh học chính thức, mốc thời gian, tài nguyên và công việc. Đề xuất dùng GrowthState, BiologicalState, CarePolicy, SocialRelation, LeaderBond, TaskState, LastEvaluatedAt; không polling từng cá thể mỗi frame, chỉ xử lý khi trạng thái cần thay đổi hoặc truy vấn. Khi tài nguyên chung bị tiêu nhiều, xử lý nguyên tử theo chính sách ưu tiên để không âm kho. Unity dùng state machine cục bộ cho di chuyển/animation, không tự quyết định kết quả sản xuất/tiến hóa. Cần đo tải, độ chính xác tích lũy và mức tiêu hao máy Android.

## 9. Kiểm thử đề xuất
| Tình huống | Kết quả |
|---|---|
| Vắng mặt dài, kho hết thức ăn | Không chết, trạng thái bảo tồn; không âm kho |
| Cùng sinh học, khác tính cách/tâm trạng | Không khác chỉ số do tính cách/tâm trạng |
| Quan hệ xã hội cao | Chỉ thay hành vi |
| HP chiến đấu giảm | Không tự giảm sức khỏe sinh học trực tiếp |
| Trưởng thành lâu | Không có giai đoạn mới hoặc suy giảm vì tuổi |
| Rồng hết năng lượng khi xây | Rồng dừng, thợ tiếp tục |
| Tự động hóa | Không lai/tiến hóa/chi kim cương không xác nhận |
| Hai thiết bị/múi giờ | Cùng pha ngày đêm tại cùng thời điểm máy chủ |

## Phụ lục — truy vết quyết định
| ID | Chọn | Nội dung đã ghi nhận |
|---|---|---|
|D06.01|Tùy chỉnh|Sinh học tối giản phía máy chủ: chỉ no, năng lượng, sức khỏe (cùng tuổi/tăng trưởng) có hậu quả và được lưu; tâm trạng/hành vi do Unity trình bày. Cập nhật Cải tiến 2026-12-05, thay E.|
|D06.02|Tùy chỉnh|Nhu cầu có hậu quả gồm no, năng lượng, sức khỏe; mức tiêu hao theo loài/tuổi/gen. Tâm trạng, chơi, giao tiếp là hình ảnh. Cập nhật Cải tiến 2026-12-05, thay E.|
|D06.03|E|Tiêu hao thích ứng theo thời gian/hoạt động/loài/tuổi/kích thước/gen/môi trường; tính cách chỉ hành vi theo D06.16.|
|D06.04|A|Một tài nguyên thức ăn chung cho mọi rồng, không phân loại thức ăn.|
|D06.05|E|Cho ăn tự động theo ngưỡng, thủ công riêng/hàng loạt, dự trữ tối thiểu, hoạt động khi không đăng nhập nếu đủ tài nguyên.|
|D06.06|E|Đói phân tầng, giảm hiệu quả/tâm trạng/sức khỏe, có thể từ chối, bảo tồn khi đói nặng; không chết đói.|
|D06.07|E|Ngủ thích ứng theo ngày đêm/năng lượng/tuổi/loài/môi trường/nhiệm vụ.|
|D06.08|E|Nghỉ ở nơi phù hợp, ưu tiên habitat, không công trình ngủ riêng.|
|D06.09|E|Đánh thức thủ công/tự động lúc khẩn cấp, phản ứng theo trạng thái.|
|D06.10|E|Năng lượng thích ứng, tiêu hao/hồi phục theo loài/gen/cấp/tuổi/huấn luyện/tiến hóa/sức khỏe/nghỉ.|
|D06.11|B|Sức khỏe sinh học và HP chiến đấu độc lập, không tác động trực tiếp.|
|D06.12|A|Không bệnh/nhiễm trùng/bệnh di truyền, không thuốc bệnh.|
|D06.13|E|Hồi phục sức khỏe tự nhiên qua thức ăn/ngủ/nghỉ/môi trường, kể cả không đăng nhập.|
|D06.14|B|Tâm trạng chỉ ảnh hưởng ngoại hình/hành vi, không tác động trực tiếp chỉ số/công việc/chiến đấu.|
|D06.15|E|Tính cách đa tầng bẩm sinh/gen/loài/nuôi dưỡng/trải nghiệm.|
|D06.16|B|Tính cách chỉ tác động hành vi tự chủ, không chỉ số hoặc hạn chế vai trò.|
|D06.17|E|Tính cách phát triển tự nhiên, giữ nền bẩm sinh, không ảnh hưởng sức mạnh.|
|D06.18|E|Liên kết thủ lĩnh qua thời gian/chăm sóc/tương tác/trải nghiệm/mốc.|
|D06.19|E|Liên kết ảnh hưởng tương tác/phối hợp/kỹ năng liên kết/mở khóa đặc biệt, sức mạnh giới hạn.|
|D06.20|E|Không giảm liên kết do không đăng nhập; tương tác tiêu cực có thể giảm nhẹ, có mốc bảo vệ/hồi phục.|
|D06.21|E|Tương tác xã hội thông minh: gia đình/bạn bè/chơi/giao tiếp/di chuyển/nghỉ.|
|D06.22|E|Quan hệ xã hội có ý nghĩa và giới hạn, tách phả hệ, không ghi từng tương tác.|
|D06.23|B|Quan hệ xã hội chỉ ảnh hưởng hành vi, không buff sức mạnh/sản xuất/kỹ năng chiến đấu.|
|D06.24|E|Thích ứng môi trường đa tầng, ảnh hưởng hành vi/nhu cầu/hồi phục/phát triển đặc biệt.|
|D06.25|E|Mọi rồng có thể sống môi trường khác nhau, thích ứng dần, giới hạn tiêu hao/hồi phục, không bệnh/chết.|
|D06.26|E|Già đi không chết; tuổi tiếp tục sau trưởng thành.|
|D06.27|E|Tuổi ảnh hưởng ngoại hình/kích thước/hành vi/nhu cầu/điều kiện sinh sản-tiến hóa; không mất cấp/kỹ năng/sức mạnh vì già.|
|D06.28|E|Tăng trưởng theo thời gian/loài/gen/dinh dưỡng/sức khỏe/môi trường, độc lập cấp độ.|
|D06.29|B|Đúng 4 giai đoạn: trứng, non, thiếu niên, trưởng thành; không giai đoạn già riêng.|
|D06.30|E|Thời gian tăng trưởng theo loài/gen/dinh dưỡng/sức khỏe/môi trường.|
|D06.31|E|Mở hoạt động theo tuổi; non hoạt động nhẹ, thiếu niên nhiều hơn, trưởng thành đủ điều kiện.|
|D06.32|E|Tăng tốc lớn lên có giới hạn qua chăm sóc/nghiên cứu/habitat/vật phẩm, không bỏ qua giai đoạn.|
|D06.33|E|Ngoại hình tăng trưởng liên tục về tỷ lệ/kích thước, tái sử dụng rig/material/LOD.|
|D06.34|E|Hồ sơ tăng trưởng thông minh: giai đoạn/tiến độ/ước tính/điều kiện.|
|D06.35|E|Tương tác trực tiếp cho ăn/vuốt ve/chơi/gọi/theo/giao tiếp/điều khiển/khám phá thích ứng.|
|D06.36|E|Chơi tự chủ thông minh, không bắt buộc, không tăng sức mạnh trực tiếp.|
|D06.37|E|Ưu tiên hành vi thông minh theo sinh học/nhiệm vụ/khẩn cấp/tính cách/môi trường.|
|D06.38|E|Phối hợp nhiệm vụ, giữ tiến trình, tự chăm sóc/tiếp tục/thay thế theo loại và thiết lập.|
|D06.39|E|Quản lý sinh học tập trung theo đàn/nhóm/habitat/cá thể, auto care, cảnh báo, ưu tiên.|
|D06.40|E|Phân bổ thức ăn khi thiếu theo đói/sức khỏe/tuổi/nhiệm vụ/ưu tiên người chơi.|
|D06.41|Tùy chỉnh|Bỏ hẳn dự báo tiêu hao/sản xuất/cạn kho/tăng trưởng và đề xuất. Cập nhật 2026-12-05, thay E, khớp D11.47.|
|D06.42|E|Sinh học tiếp tục khi không đăng nhập theo timestamp/sự kiện, bảo tồn khi thiếu thức ăn, không chết.|
|D06.43|E|Tự động hóa có quyền; chăm sóc/phối hợp nhiệm vụ, các quyết định quan trọng phải xác nhận.|
|D06.44|E|Cảnh báo đa tầng, gom nhóm theo mức độ/tùy chỉnh (không theo dự báo vì D06.41 đã bỏ).|
|D06.45|E|Trạng thái hiển thị theo ngữ cảnh, không thanh trạng thái liên tục khi khỏe.|
|D06.46|A|Không công trình hỗ trợ sinh học riêng (ngủ/chơi/hồi phục), dùng habitat/môi trường.|
|D06.47|E|Ngày đêm ảnh hưởng giới hạn hành vi/ngủ; thời tiết chủ yếu hình ảnh, không gián đoạn chiến đấu/sản xuất trực tiếp.|
|D06.48|C|Chu kỳ ngày đêm 120 phút, 12 chu kỳ/ngày thực.|
|D06.49|A|Đồng bộ ngày đêm toàn cầu theo giờ máy chủ, thiết bị tính hình ảnh.|
|D06.50|E|Máy chủ timestamp/sự kiện có thẩm quyền; Unity xử lý chuyển động/animation/ánh sáng, không mô phỏng server từng frame.|


## ROSTER_V1 — sinh học khu bảo tồn

Rồng active giữ toàn bộ D06. Preserved settle tại lúc cất, đóng băng tuổi/no/năng lượng/sức khỏe; không auto feed/XP/catalyst/recovery/việc/lai/tiến hóa. Khi active lại set last_evaluated_at=now, không catch-up thời gian cất, không reset cooldown tuyệt đối. Không chết, không phí bảo tồn. [Đặc tả](D05-Dragon-Roster-Preservation.md).
