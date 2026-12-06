# D07 — Di truyền, lai tạo, huyết thống và trứng

**Cập nhật ưu tiên 2026-12-05:** [D09.08](D09-Elements.md) bỏ nguyên tố ẩn (mọi nguyên tố sở hữu đều biểu hiện), không bỏ gen ẩn phi nguyên tố; tối đa 3 nguyên tố (DIR.06), thêm sau sinh qua tiến hóa/đột biến hợp lệ, không ảnh hưởng sinh học hoặc lao động. [D10.12/24](D10-Skills.md) kỹ năng di truyền Lv1, không thừa hưởng cấp/pity, không EXP kỹ năng; không điều kiện nguyên tố cho học/dùng skill. [D08.22/45](D08-Evolution.md) chỉ di truyền tiềm năng tiến hóa tự nhiên, không truyền lượt đã mở rộng/đã dùng hoặc cấp đạt. Nội dung cũ mâu thuẫn không còn hiệu lực.


**Đặc tả gameplay đang xây dựng | 2026-12-04.** Nguồn: [checkpoint quyết định](../CHECKPOINT_2026-12-04.md), với các quyết định mới D08 được tham chiếu khi liên quan. Nội dung diễn giải từ quyết định đã chốt; các UI, mô hình dữ liệu, kiểm thử và chi tiết ghi là đề xuất chưa được duyệt riêng. Không phải bản chép nguyên văn hội thoại. **Đặc tả chi tiết và số liệu:** [D07-Genetics-Detail.md](D07-Genetics-Detail.md).

## 1. Mục tiêu thiết kế (D07.01–05)
Di truyền tạo sự khác biệt lâu dài giữa cá thể, cho phép người chơi phát triển dòng rồng riêng qua nhiều thế hệ. Không biến lai tạo thành cơ chế luôn tăng rarity hoặc tăng sức mạnh vô hạn. Mô hình kết hợp Mendel, đa gen, tái tổ hợp, đột biến và huyết thống ở mức đơn giản hóa phù hợp game. Genome mô-đun gồm nền loài, biến thể cá thể, gen ẩn, gen đặc biệt; số locus linh hoạt, không chốt 64. Biểu hiện có thể trội/lặn/đồng trội/trội không hoàn toàn/đa gen/có điều kiện. Hai bố mẹ đóng góp các locus tương thích; không sao chép trực tiếp EXP, cấp, trang bị hay thành thạo.

## 2. Tương thích, hình thái và nguyên tố (D07.06–11)
Khả năng lai phụ thuộc loài, họ hình thái, cấu trúc gen và điều kiện đặc biệt. Không mặc định mọi loài hoặc cùng nguyên tố đều lai được. Một số tổ hợp hiếm có thể tạo giống lai được công nhận, có body plan phù hợp. Xác định loài con dựa trên gen/bố mẹ/hình thái và bộ quy tắc giống lai; không lắp ghép bộ phận không tương thích rig. Ngoại hình phân tầng màu chính/phụ, mắt, hoa văn, vảy, hiệu ứng; thẩm mỹ hiếm không đồng nghĩa mạnh. Nguyên tố gồm một chủ đạo và tối đa năm phụ (D09.05), độ tương thích và điều kiện kích hoạt bổ trợ chiến đấu; **không có nguyên tố ẩn** (D09.08), mọi nguyên tố sở hữu đều biểu hiện; gen ẩn phi nguyên tố vẫn hợp lệ. Chín nguyên tố cố định, không có nguyên tố thứ mười hay nguyên tố lai mới (D09.02). Rarity tính từ nền loài, gen, huyết thống, tái tổ hợp, đột biến; không bảo đảm tăng mỗi thế hệ.

## 3. Ngân sách tiềm năng (D07.12–19)
Tiềm năng là khả năng bẩm sinh, tách chỉ số đang có, EXP và trang bị. Phân bổ nhiều nhóm năng lực tạo ưu và nhược điểm; giới hạn theo loài/hiếm/gen/huyết thống và ngoại lệ đột biến dưới trần toàn hệ thống. D07.14 chọn ngân sách thích ứng đa tầng, D07.15 phân bổ theo loài, bố mẹ, tái tổ hợp, huyết thống, đột biến. Không có cá thể vượt trội mọi nhóm chỉ bằng stacking gen. Ví dụ ngân sách 100 điểm từng dùng không phải số chính thức.

Kế thừa kỹ năng bẩm sinh, khả năng học, gen ẩn/tổ hợp đặc biệt, không truyền cấp kỹ năng hoặc thành thạo của bố mẹ. Sinh học đa gen ảnh hưởng tăng trưởng, hiệu quả thức ăn, ngủ, năng lượng, hồi phục, thích ứng; không truyền trạng thái sinh học hiện tại, không bệnh/chết. Tính cách di truyền/thích ứng chỉ tác động hành vi, không sức mạnh. Giới tính theo loài/gen, đa số đực/cái, ngoại lệ giả tưởng; không tạo chênh sức mạnh mặc định.

## 4. Quy trình sinh sản (D07.20–28)
### Điều kiện
Bố mẹ trưởng thành, đủ sức khỏe, năng lượng, dinh dưỡng, hồi phục, phù hợp loài/họ/gen/điều kiện, không cận huyết bị cấm. Người chơi xác nhận thủ công, hệ thống không tự sinh sản vì đề xuất tốt. Không giới hạn số lần sinh sản trọn đời; vẫn có cooldown, tài nguyên, sức chứa và điều kiện. Độ sâu cấm cận huyết chưa chốt; bố mẹ–con, anh chị em, ông bà là ví dụ đề xuất cần xác nhận. Quan hệ xa kiểm tra tương đồng gen; không mô phỏng bệnh/dị tật.

### Trình tự
1. Mở giao diện lai tạo tập trung, chọn mục tiêu hoặc cặp bố mẹ.
2. Lọc cặp không hợp lệ, kiểm tra tương thích, phả hệ và trạng thái hiện tại.
3. Hiển thị dự báo dựa gen đã khám phá, giá vàng/thức ăn/vật phẩm nếu có, thời gian sinh sản và điều kiện; không bắt buộc kim cương.
4. Người chơi xác nhận. Máy chủ xác thực lại và ghi giao dịch.
5. Sinh sản chạy theo thời gian thích ứng loài/hiếm/tương thích/sinh học/độ phức tạp; tiếp tục khi không đăng nhập.
6. Mỗi lần sinh sản hợp lệ hoàn thành **100% thành công, đúng một trứng**. Đặc điểm con có ngẫu nhiên; không random thất bại sinh sản.
7. Bố mẹ vào hồi phục thích ứng, không lai lại trước khi đủ điều kiện. Trứng vào tổ ấp hoặc kho/hàng chờ.

Không đồng nhất thời gian sinh sản, ấp và trưởng thành. Thời gian/chi phí hiển thị trước xác nhận; không tiết lộ chính xác gen ẩn chỉ qua thời lượng. Thời điểm khóa genome, giữ chỗ trứng khi bắt đầu, chính sách hủy và mức tài nguyên chưa duyệt chi tiết. Đề xuất giao dịch nguyên tử, chống gọi lặp tạo nhiều trứng.

**ROSTER_V1:** lai không giới hạn trọn đời, bố mẹ phải active, giữ chi phí/cooldown/egg slot. Active full không chặn lai hoặc ấp; reserve owned slot rồi nở vào active nếu còn chỗ hoặc preserved. Owned full chỉ chặn hatch mới, trứng giữ an toàn. Thả tự nguyện, phả hệ giữ mọi thế hệ. [Chi tiết](D05-Dragon-Roster-Preservation.md).

## 5. Phả hệ và huyết thống (D07.29–33)
Phả hệ lưu mọi thế hệ qua ID bố mẹ, tải nhánh khi cần, tách nguồn gốc khỏi sở hữu hiện tại. Huyết thống có thể ảnh hưởng lai, sưu tầm, tiềm năng hiếm, đột biến và nhánh đặc biệt nhưng không buff cộng dồn vô hạn. Có dòng cổ thiết kế sẵn và dòng do người chơi phát triển/đặt tên theo tiêu chí ổn định/ghi nhận thành tựu. Tiêu chí số thế hệ, quyền tên và công nhận dòng chưa chốt.

Một cá thể có thể mang huyết thống chính/phụ/ẩn/tổ tiên; biểu hiện do genotype, không đếm toàn bộ tổ tiên thành điểm sức mạnh. Tái tổ hợp có thể làm đặc điểm mạnh hơn, ẩn hoặc không truyền; không mặc định giữ nguyên hay suy giảm theo số thế hệ. Theo dõi thành quả chọn lọc thay vì bảo đảm mỗi lần lai tốt hơn.

## 6. Đột biến (D07.34–40)
Nguồn: lai tạo, tăng trưởng, tiến hóa, sự kiện đặc biệt; xử lý theo sự kiện, không polling ngẫu nhiên liên tục. Nhóm ngoại hình/hình thái/nguyên tố/sinh học/năng lực/kỹ năng/tiến hóa, giới hạn theo tương thích và ngân sách. Xác suất thích ứng loài/gen/huyết thống/nguồn/điều kiện; không reroll kết quả. Đột biến thẩm mỹ linh hoạt hơn nhưng năng lực vẫn trong ngân sách chung. Không bệnh/chết.

Đột biến có thể di truyền biểu hiện, ẩn hoặc không truyền tùy nguồn/loại/huyết thống/tương thích. Kích hoạt thông qua nghiên cứu/vật phẩm/môi trường/huyết thống/tiến hóa có thể tăng cơ hội nhưng không chọn chính xác kết quả. Bảo tồn dài hạn, biểu hiện có thể thay đổi; chuyển đổi tương thích có xác nhận, không mất vì đói, không đăng nhập hay đổi sở hữu. D08.17 không cho tiến hóa hình thái tự động đổi kỹ năng; các đột biến liên quan kỹ năng phải tuân thủ quyết định mới và cơ chế D10 chưa chốt.

## 7. Khám phá, dự báo và hoạch định (D07.41–44)
Hồ sơ gen mở thông tin dần qua trưởng thành, nghiên cứu, phân tích; phân tích không thay genome. Dự báo trước lai chỉ dựa dữ liệu biết được, thể hiện xác suất, không bảo đảm con mang mọi đặc điểm. Gợi ý đa mục tiêu lọc cặp hợp lệ trước, xếp theo loài/element/tiềm năng/huyết thống/đột biến/chi phí/thời gian và mục tiêu người chơi. Đề xuất không tự thực hiện.

Dự án huyết thống nhiều thế hệ: đặt đặc điểm mục tiêu → đề xuất cặp hiện có → người chơi chọn → nhận kết quả thật → cập nhật đặc điểm đạt được → đề xuất bước tiếp theo. Cho phép nhiều dự án, theo dõi và đánh dấu cá thể có giá trị. Không mô phỏng hàng triệu genome hoặc thế hệ chưa tồn tại. Ví dụ minh họa Thánh Mộc Long muốn Mộc + Ánh sáng, khả năng hồi phục, vảy tinh thể và dấu ấn kỹ năng; lộ trình F0/F1/F2/... là giả định, không cam kết số thế hệ hay kỹ năng.

## 8. Lai giữa người chơi (D07.45)
Hỗ trợ nội bộ, bạn bè, liên minh, thị trường dịch vụ. Bố mẹ vẫn thuộc chủ cũ; quyền sở hữu trứng và phí được xác định trước, hai bên xác nhận. Máy chủ kiểm tra cặp/di truyền/phả hệ/điều kiện và xác thực giao dịch. Áp dụng hồi phục cho cá thể đã sinh sản. Quyền xem gen của bên khác, phí sàn/thuế, đồng tiền giao dịch, hủy hợp đồng và bảo vệ khi mất kết nối chưa chốt, cần phối hợp D17. Không chuyển quyền bố mẹ chỉ vì ký dịch vụ.

## 9. Ấp, hàng chờ và bảo quản (D07.46–49)
Tổ rồng hiện có đảm nhiệm ấp, không cần nhiều công trình ấp hoặc kho trứng riêng. Thời gian ấp thích ứng loài/hiếm/gen/sinh học/nghiên cứu/tổ, chạy khi không đăng nhập. Trứng đầu tân thủ 7 giây là ngoại lệ. Năng lực ấp nhiều slot theo cấp tổ/nghiên cứu/tiến trình; số slot chưa chốt. Trứng chưa ấp lưu kho hoặc hàng chờ, người chơi đặt ưu tiên. Kho trứng thích ứng theo tiến trình, phân loại theo thông tin đã khám phá, đánh dấu bảo tồn, không hư do lưu lâu/vắng mặt, giữ genome; trứng đặc biệt có điều kiện bảo quản/kích hoạt riêng chưa xác định. Không mặc định mọi trứng có chi phí bảo quản hay hết hạn.

### Luồng trạng thái đề xuất
~~~mermaid
flowchart TD
 A[Đủ điều kiện lai] --> B[Xác nhận sinh sản]
 B --> C[Đang sinh sản]
 C --> D[Đúng một trứng]
 D --> E[Kho / bảo tồn]
 E --> F[Hàng chờ]
 D --> G[Đang ấp]
 F --> G
 G --> H[Hoàn thành ấp]
 H --> I[Rồng non]
 C --> J[Bố mẹ hồi phục]
~~~
Cần chốt tỷ lệ nở riêng (100% là đề xuất trước đây, không đồng nhất 100% sinh sản), quy tắc kho/đảo đầy, quyền tự ấp, có cần người chơi nhận trứng nở hay không, sức chứa kho/hàng chờ và thời gian trứng đặc biệt.

## 10. Kiến trúc (D07.50) và kiểm thử — chi tiết triển khai đề xuất
Máy chủ quyết định genome và kết quả, quyền, điều kiện, RNG, thời gian, hợp đồng; Unity hiển thị ngoại hình, phả hệ, hiệu ứng, mô phỏng tham khảo và tiến độ. Dữ liệu logic: Genome/GenomeModule, SpeciesCompatibility, PedigreeEdge, BloodlineMembership, MutationEvent, BreedingJob, BreedingContract, Egg, IncubationSlot, BreedingProject. Đề xuất lưu version công thức, ID sự kiện và trạng thái, cache phả hệ/dự báo theo yêu cầu, không trả gen ẩn ngoài quyền; giao dịch giữ chỗ và trả kết quả idempotent. Chưa phải schema, chưa kiểm thử tải.

| Kiểm thử | Kết quả mong đợi |
|---|---|
| Cặp không tương thích/cận huyết cấm | Không bắt đầu lai, giải thích điều kiện |
| Hoàn thành một lần lai hợp lệ | Chính xác một trứng, không thất bại ngẫu nhiên |
| Retry/reconnect đồng thời | Không tạo trứng hoặc chi phí hai lần |
| Cặp sinh sản nhiều lần | Không cap trọn đời, vẫn kiểm tra hồi phục/chi phí |
| Dự báo ẩn gen | Không lộ đặc điểm chưa được phép biết |
| Đổi sở hữu | Phả hệ và đột biến được giữ |
| Hợp đồng khác chủ | Không đổi chủ bố mẹ, trứng/phí đúng thỏa thuận |
| Trứng lưu lâu/vắng mặt | Không hỏng do thời gian |
| Tái tiến hóa/hoàn nguyên | Không farm đột biến hoặc phần thưởng |
| Chỉ số gen/đột biến | Không vượt trần tổng đã định |

## Phụ lục — truy vết quyết định
| ID | Chọn | Nội dung đã ghi nhận |
|---|---|---|
|D07.01|E|Di truyền thông minh đa tầng: Mendel, đa gen, tái tổ hợp, đột biến, huyết thống ở mức đơn giản hóa.|
|D07.02|E|Bộ gen mô-đun đa tầng: loài/cá thể/ẩn/đặc biệt.|
|D07.03|E|Số locus linh hoạt theo mô-đun; không chốt số 64.|
|D07.04|E|Biểu hiện đa cơ chế: trội/lặn/đồng trội/trội không hoàn toàn/đa gen/có điều kiện.|
|D07.05|E|Kế thừa cân bằng và tái tổ hợp từ hai bố mẹ ở locus tương thích, không truyền trực tiếp EXP/trang bị.|
|D07.06|E|Lai tạo tương thích đa tầng theo loài/họ/gen/điều kiện đặc biệt; tổ hợp hiếm có thể tạo giống lai mới; đã chốt bổ sung sau D07.50.|
|D07.07|E|Xác định chủng loài thông minh theo gen/bố mẹ/hình thái/giống lai được công nhận.|
|D07.08|E|Hình thái tương thích: body plan theo loài, biến thể bộ phận hợp lệ, dùng chung model.|
|D07.09|E|Ngoại hình đa tầng: màu chính/phụ/mắt/hoa văn/vảy/hiệu ứng, hiếm thẩm mỹ không đồng nghĩa sức mạnh.|
|D07.10|E|Nguyên tố đa tầng: chính/ẩn/tương thích/kích hoạt; chưa chốt nguyên tố lai mới.|
|D07.11|E|Độ hiếm theo nền loài/gen/huyết thống/tái tổ hợp/đột biến, không tự tăng qua mọi lần lai.|
|D07.12|E|Tiềm năng đa gen, không phải chỉ số hiện tại/EXP/trang bị; có mạnh/yếu.|
|D07.13|E|Giới hạn tiềm năng đa tầng theo loài/hiếm/gen/huyết thống/đột biến, trần toàn hệ thống.|
|D07.14|E tùy chỉnh|Ngân sách tiềm năng thích ứng đa tầng, phân bổ giữa nhóm năng lực, không vượt trội mọi mặt.|
|D07.15|E|Phân bổ ngân sách thích ứng theo loài/bố mẹ/tái tổ hợp/huyết thống/đột biến.|
|D07.16|E|Di truyền kỹ năng bẩm sinh/tiềm năng học/gen ẩn/huyết thống/tổ hợp đặc biệt, không trực tiếp cấp kỹ năng/thành thạo.|
|D07.17|E|Sinh học đa gen: lớn lên, hiệu quả thức ăn, ngủ, năng lượng, hồi phục, thích ứng; không truyền trạng thái hiện tại, không bệnh/chết.|
|D07.18|E|Tính cách di truyền thích ứng, chỉ hành vi, không sức mạnh/sản xuất.|
|D07.19|E|Giới tính thích ứng theo loài/gen, đa số đực/cái, ngoại lệ giả tưởng, không thiên lệch sức mạnh.|
|D07.20|E|Điều kiện sinh sản: trưởng thành/sức khỏe/năng lượng/dinh dưỡng/tương thích/hồi phục/loài, xác nhận thủ công.|
|D07.21|E|Giao diện lai tập trung, dùng tổ hiện có để ấp, không công trình lai riêng, máy chủ xác thực.|
|D07.22|E|Thời gian sinh sản thích ứng theo loài/hiếm/tương thích/sinh học/độ phức tạp, hiện trước, tiếp tục khi không đăng nhập.|
|D07.23|A|Mỗi lần sinh sản thành công đúng 1 trứng.|
|D07.24|A|Sinh sản hợp lệ hoàn thành thành công 100%, ngẫu nhiên ở đặc điểm con, không thất bại sinh sản.|
|D07.25|E|Chi phí lai theo loài/hiếm/cặp, thức ăn/vàng/vật phẩm đặc biệt; không bắt buộc kim cương, báo trước.|
|D07.26|E|Hồi phục thích ứng theo loài/gen/sinh học; không lai trước khi hồi phục, tiến trình khi không đăng nhập.|
|D07.27|A|Không giới hạn số lần sinh sản trọn đời; vẫn chịu cooldown/điều kiện/tài nguyên/sức chứa.|
|D07.28|E|Kiểm soát cận huyết đa tầng, cấm họ hàng gần, kiểm tra tương đồng di truyền xa; độ sâu chưa chốt, không bệnh/dị tật.|
|D07.29|E|Phả hệ mọi thế hệ qua ID bố mẹ, tải nhánh theo yêu cầu, tách quyền sở hữu.|
|D07.30|E|Huyết thống đa tầng tác động có kiểm soát đến lai/collection/tiềm năng/đột biến/nhánh đặc biệt, không cộng vô hạn.|
|D07.31|E|Huyết thống cổ có sẵn và do người chơi phát triển/đặt tên theo đặc điểm ổn định/thành tựu.|
|D07.32|E|Nhiều huyết thống chính/phụ/ẩn/tổ tiên, biểu hiện do genotype, không stack vô hạn.|
|D07.33|E|Ổn định huyết thống thích ứng theo chọn lọc/tái tổ hợp, có thể mạnh/ẩn/không truyền, không bảo đảm.|
|D07.34|E|Đột biến đa nguồn tại lai/growth/tiến hóa/sự kiện, không polling liên tục, không bệnh/chết.|
|D07.35|E|Đột biến phân tầng có kiểm soát: ngoại hình/hình thái/nguyên tố/sinh học/năng lực/kỹ năng/tiến hóa.|
|D07.36|E|Xác suất thích ứng theo loài/gen/huyết thống/nguồn/điều kiện, không reroll.|
|D07.37|E|Ngân sách đột biến thích ứng theo loài/tương thích/nhóm, nằm trong ngân sách gen, thẩm mỹ linh hoạt hơn.|
|D07.38|E|Di truyền đột biến tùy loại/nguồn/huyết thống/tương thích: biểu hiện/ẩn/không truyền.|
|D07.39|E|Kích hoạt qua nghiên cứu/vật phẩm/môi trường/huyết thống/tiến hóa; tác động nhưng không chọn chính xác kết quả.|
|D07.40|E|Bảo tồn đột biến lâu dài, biểu hiện có thể đổi; chuyển đổi tương thích có xác nhận, không mất vì đói/vắng mặt/chuyển sở hữu.|
|D07.41|E|Khám phá gen dần qua trưởng thành/nghiên cứu/phân tích; phân tích không đổi genome.|
|D07.42|E|Dự báo trước lai theo gen đã biết: loài/nguyên tố/hiếm/tiềm năng/huyết thống/đột biến; xác suất không bảo đảm.|
|D07.43|E|Đề xuất cặp lai đa mục tiêu, lọc cặp hợp lệ, xếp theo gen/huyết thống/nguyên tố/tiềm năng/đột biến/chi phí/thời gian; xác nhận thủ công.|
|D07.44|E|Hoạch định di truyền nhiều thế hệ, dự án/mục tiêu/lộ trình thích ứng theo kết quả thực, không mô phỏng vô hạn thế hệ chưa tồn tại.|
|D07.45|E|Lai giữa người chơi: nội bộ/bạn bè/liên minh/thị trường dịch vụ, bảo toàn sở hữu bố mẹ, thỏa thuận chủ trứng/phí và hai bên xác nhận.|
|D07.46|E|Ấp thích ứng theo loài/hiếm/gen/sinh học/nghiên cứu/tổ, tiến trình khi không đăng nhập, trứng tân thủ 7 giây.|
|D07.47|E|Năng lực ấp thích ứng theo cấp tổ/nghiên cứu/tiến trình, nhiều slot, hàng chờ/kho, không cần nhiều công trình ấp riêng.|
|D07.48|E|Kho trứng thích ứng theo tổ/nghiên cứu/tiến trình, phân loại, bảo tồn, hàng chờ/ưu tiên, không công trình kho riêng.|
|D07.49|E|Bảo quản thích ứng lâu dài, không hư do thời gian/vắng mặt, giữ gen, khóa bảo vệ, điều kiện riêng nhóm trứng đặc biệt; chi tiết chi phí/chế độ chưa chốt.|
|D07.50|E|Máy chủ xử lý gen/kết quả/sở hữu theo sự kiện, Unity hiển thị/mô phỏng tham khảo; cache, mô-đun, phả hệ theo yêu cầu.|
