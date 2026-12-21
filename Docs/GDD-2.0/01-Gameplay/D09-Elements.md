# D09 — Nguyên tố

**Đặc tả gameplay | 2026-12-05 | 50/50 đã chốt.** Tái dựng từ tóm tắt quyết định hội thoại, không phải bản chép nguyên văn. D09.40 là luật ưu tiên sửa cách hiểu cũ D09.36–39 và các nhóm trước. Thông số/thuật toán/UI/schema cụ thể chỉ là đề xuất. **Đặc tả chi tiết và số liệu:** [D09-Elements-Detail.md](D09-Elements-Detail.md).

## 1. Mục tiêu và phạm vi (01–10,31–40)
Nguyên tố là đặc tính bổ trợ năng lực **cá thể rồng**, không phải danh mục kỹ năng hoặc nghề. Chín loại cố định: Hỏa, Thủy, Mộc, Thổ, Phong, Lôi, Băng, Quang, Ám. Không có nguyên tố thứ mười hoặc mặc định Quang/Ám vượt trội. Mỗi cá thể tối đa ba: một chủ đạo, tối đa hai phụ ([Định hướng 2026-12-06 DIR.06](../00-Product/DIR-2026-12-06-Direction.md)). Loài/gen/huyết thống/đột biến/tiến hóa/tương thích và ngân sách quyết định tập hợp. Chủ đạo ổn định, không tự đổi theo affinity cao nhất; nguyên tố phụ độc lập. Không có nguyên tố ẩn: mọi nguyên tố đang sở hữu đều biểu hiện; gen ẩn phi nguyên tố vẫn được phép. Sau sinh chỉ thêm qua đột biến hoặc tiến hóa hợp lệ; không mua/học/lên cấp để tự thêm. Thêm/thay/mất phải xác thực điều kiện, không đổi tự do.

**Không ảnh hưởng môi trường, sản xuất, xây dựng, khám phá, sinh học.** Môi trường vẫn có thích ứng theo loài/gen D06. Khi khám phá phát sinh trận chiến, áp quy tắc chiến đấu chứ không buff khám phá. Nguyên tố không xác định kỹ năng, không yêu cầu phải sở hữu nguyên tố để học hoặc dùng kỹ năng. Thay/mất nguyên tố chỉ đổi bổ trợ rồng, giữ skill ID/cấp và khả năng dùng nếu các điều kiện khác còn hợp lệ. D09.36–39 là lựa chọn lịch sử được sửa theo D09.40; không gắn tag nguyên tố sở hữu lên skill, không giới hạn số nguyên tố mỗi skill, không chuyển nguyên tố skill.

## 2. Affinity, thành thạo, ngân sách (11–21)
Affinity là mức tương thích tự nhiên, không đồng nhất với EXP/thành thạo. Thành thạo tiến triển qua huấn luyện và sử dụng hợp lệ; EXP chỉ cho nguyên tố thực sự đóng góp hiệu ứng, không đồng loạt cộng cho cả ba. Mức nhận phụ thuộc hoạt động, độ khó, hiệu quả, affinity và giới hạn. Trần theo cá thể và toàn game; tiến hóa có thể mở trần nhưng không tự tăng thành thạo; không thừa hưởng thành thạo bố mẹ. Đạt trần không tích lũy dư. Khi mất nguyên tố, EXP/bậc/thành thạo nguyên tố đó reset; nhận lại từ đầu, không chuyển sang nguyên tố khác.
Ngân sách nguyên tố hữu hạn theo loài, gen, huyết thống, tiềm năng, rarity, đột biến, tiến hóa, chuyên môn. Phân bổ theo đặc tính/affinity/chủ đạo, không chia đều tự do; thay đổi qua quá trình hợp lệ, không đổi tức thì hoặc chuyển EXP. Tương thích kiểm tra cả cặp và toàn tập; đối nghịch có thể cùng tồn tại nếu hợp lệ, không phạt nội tại. Không cần kiểm tra gen toàn bộ mỗi hit. Trần, công thức XP và bậc chưa chốt.

**Cải tiến 2026-12-05 (D09.17):** khi mất nguyên tố, rồng giữ **"ký ức nguyên tố" bằng 50% thành thạo** của nguyên tố đó (làm tròn xuống). Nhận lại đúng nguyên tố đó thì bắt đầu từ mức ký ức thay vì 0. Ký ức = giá trị lớn nhất giữa ký ức cũ và 50% mức lúc mất, nên mất/nhận lặp lại không cộng dồn hay farm được. Không chuyển sang nguyên tố khác. Hồ sơ hiện ký ức dưới dạng mờ để người chơi biết mình không mất trắng.

Chi tiết: [Cải tiến 2026-12-05 §10](IMP-2026-12-05-Improvements.md).

## 3. Khắc chế và trạng thái (22–30)
Ma trận khắc chế chung; tính theo thành phần nguyên tố thực tế và kháng/xuyên/thành thạo/ngữ cảnh, không nhân toàn bộ sát thương với cả ba nguyên tố. Rồng có kháng với cả chín loại kể cả không sở hữu; có trần, không miễn nhiễm mặc định. Xuyên kháng áp đúng thành phần. Hiệp đồng cá thể/đội có giới hạn, không tạo nguyên tố mới. Phản ứng từ sự kiện và trạng thái hợp lệ; giới hạn thứ tự, cường độ, thời gian, tần suất/chuỗi. Dùng engine hiệu ứng chung, kiểu cộng dồn theo cấu hình (mạnh nhất, làm mới, thay thế, tăng cường độ/thời gian có giới hạn). Thanh tẩy giảm/xóa trạng thái hợp lệ, không mặc định hồi máu, không đảo ngược sát thương đã gây, không mặc định miễn nhiễm hay chỉ Quang dùng được. Chi tiết D13 và D10.32–40.

## 4. Bổ trợ rồng và tính toán (40–45)
Thuộc tính nguyên tố tổng hợp trên cá thể: đặc tính nguyên tố, giống loài, gen, huyết thống, affinity, thành thạo, tiến hóa, chuyên môn, ngân sách. Có trần từng nguồn/thuộc tính/cá thể/tổng. Hai hình thức: bổ trợ chỉ số thụ động và hiệu ứng kích hoạt theo sự kiện hợp lệ. Khi đánh thường hoặc dùng kỹ năng, engine sử dụng chỉ số đã tổng hợp và hiệu ứng nguyên tố hợp lệ của rồng. Không mặc định kích hoạt cả ba, không bắt buộc chủ đạo luôn kích hoạt trước. Ưu tiên, cooldown nội bộ, trần đồng thời/tần suất và ngân sách sự kiện giới hạn chuỗi. Không thêm thanh tài nguyên nguyên tố.
Ví dụ minh họa: một rồng có Hỏa và Thủy, kỹ năng tấn công vẫn là cùng một ID khi mất Hỏa. Chỉ phần sát thương/hiệu ứng Hỏa do rồng tạo ra mới biến mất; phần trung tính và các bổ trợ hợp lệ còn lại vẫn hoạt động. Không tự thay kỹ năng thành “kỹ năng Thủy”. Công thức và tỷ lệ cụ thể chưa chốt.
~~~mermaid
flowchart LR
 A[Thuộc tính rồng đã tổng hợp] --> C[Đòn đánh / kỹ năng hợp lệ]
 B[Bổ trợ nguyên tố của rồng] --> C
 C --> D[Hiệu ứng thực tế]
 D --> E[Kháng / khắc chế theo thành phần]
 E --> F[Giới hạn và kết quả]
~~~

## 5. Giao diện, dữ liệu, hiệu năng (46–50)
Hồ sơ hiển thị chủ đạo/phụ và thành thạo; mở rộng xem affinity, trần, nguồn, ngân sách, chỉ số thụ động và điều kiện hiệu ứng. Gợi ý khi yêu cầu, cache, không tự đổi hoặc tiêu tài nguyên. Không lịch sử nguyên tố riêng, không thông báo riêng. Sự kiện tiến hóa vẫn có thể ghi thay đổi nguyên tố trong lịch sử tiến hóa D08; log kỹ thuật chỉ phục vụ giao dịch/kiểm tra cần thiết.
Đề xuất catalog element_definitions, dragon_elements, element_compatibility_rules, element_counter_rules, element_modifier_definitions, element_reaction_rules, combat_effect_definitions. Server xác thực sở hữu, tiến hóa/đột biến, XP và kết quả trận; tính lại cache chỉ số khi dữ liệu đổi; engine chiến đấu chung không đọc DB mỗi hit/frame. Unity VFX, pooling, LOD/cull theo thiết bị; không đổi tín hiệu gameplay. Không dịch vụ riêng mỗi nguyên tố.
Kiểm thử đề xuất: rồng tối đa ba và đúng một chủ đạo; tất cả nguyên tố sở hữu hiện trong hồ sơ; mất/nhận lại reset đúng thành thạo, không mất skill; không XP dư tại trần, không XP cho nguyên tố không tham gia; không buff phi chiến đấu; khắc chế chỉ phần thực tế; không cộng trùng hoặc chain vô hạn; thay nguyên tố không đổi ID/cấp/điều kiện skill; không lịch sử/thông báo riêng. Ma trận khắc chế, caps, tỷ lệ kích hoạt, đường XP và VFX chưa chốt.

## 6. Truy vết
|ID|Chọn|Nội dung|
|---|---|---|
|D09.01|E|Hệ nguyên tố đa tầng theo cá thể; phạm vi cuối cùng chỉ bổ trợ chiến đấu theo D09.31–40.|
|D09.02|C|9 nguyên tố cố định: Hỏa, Thủy, Mộc, Thổ, Phong, Lôi, Băng, Quang, Ám.|
|D09.03|E|Phân tầng năng lực thích ứng cá thể; Quang/Ám không mặc định mạnh hơn.|
|D09.04|E|Số nguyên tố theo loài/gen/huyết thống/đột biến/tiến hóa/tương thích; không tự tăng.|
|D09.05|Tùy chỉnh|Tối đa 3 nguyên tố mỗi rồng: 1 chủ đạo và tối đa 2 phụ. Định hướng 2026-12-06 (DIR.06), thay D.|
|D09.06|E|Chủ đạo ổn định, đổi có điều kiện; không tự chọn theo affinity cao nhất.|
|D09.07|E|Nguyên tố phụ có affinity, tiềm năng, thành thạo độc lập.|
|D09.08|A|Không nguyên tố ẩn; mọi nguyên tố sở hữu đều biểu hiện.|
|D09.09|D|Sau sinh chỉ có nguyên tố mới qua tiến hóa hoặc đột biến hợp lệ.|
|D09.10|E|Thêm/thay/mất nguyên tố theo điều kiện; không đổi tự do, giữ kỹ năng.|
|D09.11|E|Affinity cá thể độc lập thành thạo, có giới hạn.|
|D09.12|E|Thành thạo qua huấn luyện/sử dụng thực tế; affinity, tiềm năng, nghiên cứu, tiến hóa và trần.|
|D09.13|E|EXP nguyên tố chỉ cho hiệu ứng thực sự tham gia, theo hoạt động/độ khó/hiệu quả/affinity/trần.|
|D09.14|E|Trần thành thạo cá thể và toàn game; tiến hóa có thể mở trần, không tự tăng thành thạo.|
|D09.15|E|Điểm/EXP thành thạo và bậc suy ra; số cụ thể chưa chốt.|
|D09.16|A|Không tích lũy EXP nguyên tố dư tại trần.|
|D09.17|Tùy chỉnh|Mất nguyên tố thì lưu 'ký ức nguyên tố' bằng 50% thành thạo; nhận lại đúng nguyên tố đó thì khôi phục phần này; không chuyển sang nguyên tố khác, không cộng dồn qua nhiều lần. Cập nhật Cải tiến 2026-12-05, thay A.|
|D09.18|E|Ngân sách nguyên tố theo loài/gen/huyết thống/tiềm năng/rarity/đột biến/tiến hóa/chuyên môn, có trần.|
|D09.19|E|Phân bổ ngân sách theo affinity/chủ đạo và đặc tính cá thể, không chia đều tự do.|
|D09.20|E|Điều chỉnh phân bổ qua huấn luyện/chuyên môn/tiến hóa/đột biến hợp lệ, không đổi tức thì hoặc chuyển EXP.|
|D09.21|Tùy chỉnh|Tương thích cặp và tập nguyên tố; đối nghịch có thể hợp lệ, tối đa 3; xác thực khi thay đổi. Định hướng 2026-12-06 (DIR.06), thay E.|
|D09.22|E|Khắc chế bằng ma trận chung, affinity/thành thạo/kháng/ngữ cảnh và giới hạn; chỉ phần nguyên tố thực tế.|
|D09.23|E|Hiệp đồng cá thể/đội chiến đấu có giới hạn, không tạo nguyên tố mới hay buff phi chiến đấu.|
|D09.24|A|Không phạt nội tại tổ hợp đối nghịch hợp lệ.|
|D09.25|E|Kháng riêng theo 9 nguyên tố, kể cả không sở hữu; có trần, không miễn nhiễm mặc định.|
|D09.26|E|Xuyên kháng theo nguyên tố thực tế, thành thạo/năng lực/gear/tiềm năng/tiến hóa/ngữ cảnh, có trần.|
|D09.27|E|Phản ứng theo hiệu ứng hợp lệ, thứ tự, trạng thái, thành thạo và giới hạn.|
|D09.28|Duy Anh chốt 2026-12-21|Trạng thái từ hành động hợp lệ, giới hạn thời gian/cường độ/điều kiện. Khống chế cứng (Trói, Đóng băng) tối đa 3 giây trong mỗi 10 giây; khi một khống chế cứng kết thúc, mục tiêu miễn nhiễm khống chế cứng 1 giây (`hard_cc_immunity_seconds`), lần áp trong cửa sổ này hiện "Kháng".|
|D09.29|Duy Anh chốt 2026-12-21|Cùng một trạng thái chỉ làm mới thời gian, không cộng mức. Nhiều hiệu ứng cùng chỉ số (khác loại hay khác nguồn, ví dụ Ướt −10% và Nặng nề −20% tốc độ) không cộng: chỉ tính buff mạnh nhất và debuff mạnh nhất của chỉ số đó (`same_stat_modifier_rule`).|
|D09.30|Duy Anh chốt 2026-12-21|Thanh tẩy xóa/giảm trạng thái/thời gian, không mặc định hồi máu/miễn nhiễm hay độc quyền Quang. Ba tầng (`dispel_tiers`): cơ bản (trạng thái nguyên tố trừ Trói, buff/debuff chỉ số) mọi thanh tẩy xóa được; khống chế cứng (Trói, Đóng băng) chỉ thanh tẩy mạnh; khóa (cơ chế boss/màn, khiên, hiệu ứng gắn cờ) không bao giờ.|
|D09.31|A|Nguyên tố không ảnh hưởng môi trường; thích ứng loài/sinh học vẫn độc lập.|
|D09.32|A|Nguyên tố không ảnh hưởng sản xuất.|
|D09.33|A|Nguyên tố không ảnh hưởng xây dựng.|
|D09.34|A|Nguyên tố không ảnh hưởng khám phá; gặp chiến đấu áp quy tắc chiến đấu.|
|D09.35|A|Nguyên tố không ảnh hưởng sinh học, đói, năng lượng, hồi phục, ngủ, phát triển, kích thước.|
|D09.36|E|Quyết định cấu trúc nguyên tố kỹ năng cũ được diễn giải lại thành bổ trợ nguyên tố của rồng theo D09.40.|
|D09.37|Tùy chỉnh|Quyết định số nguyên tố kỹ năng cũ bị thay: không gắn giới hạn nguyên tố cho kỹ năng; rồng tối đa 3. Định hướng 2026-12-06 (DIR.06), thay E.|
|D09.38|E|Điều kiện nguyên tố cũ diễn giải lại thành điều kiện kích hoạt bổ trợ của rồng, không điều kiện học/dùng kỹ năng.|
|D09.39|A|Không chuyển đổi nguyên tố kỹ năng; D09.40 bỏ nguyên tố như thuộc tính quyết định kỹ năng.|
|D09.40|E|Bổ trợ năng lực rồng thích ứng đa tầng; nguyên tố hỗ trợ rồng, không định nghĩa kỹ năng/vai trò/điều kiện học/dùng.|
|D09.41|E|Thuộc tính bổ trợ theo đặc tính nguyên tố, loài/gen/huyết thống/affinity/thành thạo/tiến hóa/chuyên môn/ngân sách.|
|D09.42|E|Trần toàn game, từng thuộc tính, cá thể, tổng và thành thạo; tránh đếm trùng.|
|D09.43|E|Chỉ số thụ động và hiệu ứng theo sự kiện hợp lệ, xác suất/cooldown/ngân sách.|
|D09.44|E|Kích hoạt nhiều nguyên tố theo điều kiện/ưu tiên/ngân sách sự kiện/trần đồng thời/tần suất; chủ đạo không bắt buộc.|
|D09.45|E|Tổng hợp chỉ số nền và bổ trợ, thành phần hiệu ứng/sát thương thực tế, kháng/khắc chế/xuyên đúng thành phần.|
|D09.46|E|Hồ sơ nguyên tố: chủ đạo/phụ, thành thạo, mở rộng affinity/trần/ngân sách/nguồn/hiệu ứng.|
|D09.47|D|Quản lý tự động thông tin, gợi ý theo yêu cầu/cache, không tự đổi hoặc tiêu tài nguyên.|
|D09.48|A|Không lịch sử nguyên tố riêng cho người chơi; trạng thái hiện tại và log kỹ thuật cần thiết.|
|D09.49|A|Không thông báo nguyên tố riêng; xem trong hồ sơ.|
|D09.50|E|Catalog chung 9 nguyên tố, event/cache và engine chỉ số/hiệu ứng/chiến đấu chung; Unity VFX/LOD, không DB mỗi hit/frame.|
