# D10 — Kỹ năng rồng

**Đặc tả gameplay | 2026-12-05 | 50/50 đã chốt.** Tái dựng từ tóm tắt quyết định hội thoại; không phải bản chép nguyên văn. Lựa chọn F D10.06 và .12 giữ theo nội dung người chơi. D10.12, .22, .29–30, .42 và .50 ưu tiên hơn diễn giải cũ. Số lượng ô, xác suất, công thức, UI/schema chi tiết chưa chốt. **Đặc tả chi tiết và số liệu:** [D10-Skills-Detail.md](D10-Skills-Detail.md).

## 1. Kỹ năng sở hữu và trang bị (01–07,43)
Rồng có tập kỹ năng đã sở hữu và tập đang trang bị, không đồng nhất. Loài/hình thái/gen/huyết thống/tiềm năng/cấp/tuổi/trải nghiệm và điều kiện riêng quyết định khả năng sở hữu. Phân loại bằng nhiều tag trên cùng một ID: chiến đấu hoặc công việc, tấn công/phòng thủ/hồi phục/hỗ trợ/khống chế/di chuyển/sản xuất/xây dựng/khai thác/khám phá/chế tạo/vận chuyển, chủ động/thụ động/kích hoạt điều kiện, mục tiêu/vùng và tiến trình. Không gắn nguyên tố làm điều kiện skill (D09.40). Giới hạn số đã học và số ô theo cá thể, có trần chung; một skill đa chức năng vẫn chỉ một ID/ô. Nếu giới hạn giảm, giữ kỹ năng đã học, chặn học mới khi vượt trần; xử lý ô vượt trần cần thiết kế UI cụ thể.

Ba nguồn chính: bẩm sinh theo loài/gen/huyết thống; học được qua huấn luyện/giảng dạy/nghiên cứu/vật phẩm và điều kiện; thức tỉnh tiềm năng qua trải nghiệm/phát triển. Tiến hóa có thể đáp ứng điều kiện nhưng không tự cấp kỹ năng. Điều kiện từng kỹ năng không bắt buộc có tất cả các yếu tố. Học khác nâng cấp.

## 2. Học và nâng cấp (08–24,42)
Học tức thời, 100% nếu đủ điều kiện và xác nhận. Chi phí tùy kỹ năng (miễn phí/tài nguyên/vật phẩm), không công trình học riêng, không timer hoặc tự trang bị. Server xác thực và trừ chi phí/cấp sở hữu một lần; không đủ điều kiện không trừ.

**Mọi kỹ năng tối đa Lv5, không độ hiếm, không EXP kỹ năng.** Chỉ nâng bằng một loại vật phẩm tăng cấp chung (tên “Sách tăng cấp kỹ năng” là đề xuất). Số vật phẩm tăng theo cấp đích; ví dụ 1/2/4/8 chỉ minh họa. Không yêu cầu cấp rồng/tuổi/tiến hóa/nghiên cứu/EXP hoặc thêm tài nguyên để nâng khi đã sở hữu, dưới Lv5, đủ vật phẩm. Tất cả kỹ năng sở hữu đều có khả năng đạt Lv5; tiềm năng ảnh hưởng xác suất, không trần.

Nâng tức thời, xác suất theo cấp đích, tiềm năng/gen/huyết thống/bảo hộ, không rarity. Thất bại tiêu toàn bộ vật phẩm của lần thử, giữ nguyên skill và cấp, tăng bảo hộ theo cá thể+skill+cấp đích; tháo skill/đăng xuất không reset. Thành công tăng đúng một cấp, reset bảo hộ cho lần nâng đã thành công. Bảo đảm xác suất 100% sau số lần thất bại hữu hạn; tỷ lệ nền/bước tăng/ngưỡng chưa chốt. Không thêm vật phẩm bảo hộ. Không timer/queue/tăng tốc.
~~~mermaid
flowchart TD
 A[Chọn skill sở hữu dưới Lv5] --> B[Hiện giá, xác suất, bảo hộ]
 B --> C[Xác nhận và server kiểm tra]
 C --> D[Tiêu vật phẩm và RNG một lần]
 D -->|Thành công| E[Tăng cấp, reset bảo hộ]
 D -->|Thất bại| F[Giữ cấp, tăng bảo hộ]
~~~
Mỗi skill có bảng 5 cấp, cải thiện chỉ số/hiệu quả đang có (sát thương, thời gian, cooldown, phạm vi, sản lượng nếu phù hợp). Không mở chức năng mới, nhánh, kiểu kích hoạt khác hay bonus đặc biệt Lv5. Vật phẩm từ nhiệm vụ, thành tựu, PvE/boss, khám phá, chế tạo, shop/sự kiện; phải có đường F2P, giá/nguồn cụ thể chưa chốt. Kỹ năng truyền cho con bắt đầu Lv1, không cấp hoặc pity bố mẹ. Huấn luyện có thể phục vụ học/thức tỉnh chứ không nâng cấp.

**Cải tiến 2026-12-05 (D10.23):** sách tăng cấp kỹ năng có **nguồn F2P bảo đảm hằng ngày** (nhiệm vụ ngày) **và hằng tuần** (rương tuần), đủ để người chơi đều đặn nâng một kỹ năng mục tiêu lên Lv5 trong khoảng thời gian chốt ở D24. Shop chỉ bán **số lượt có giới hạn mỗi ngày**, không gói số lượng lớn. Kết hợp bảo hộ hữu hạn D10.17, người chơi không bao giờ "đập mãi không lên".

Chi tiết: [Cải tiến 2026-12-05 §4](IMP-2026-12-05-Improvements.md).

## 3. Bảo toàn và trang bị (25–30)
Tiến hóa/chuyển hình thái/hoàn nguyên giữ ID, cấp, bảo hộ, trần 5. Nếu hình thái khiến thực thi không tương thích, tạm khóa dùng, không xóa/đổi skill hay tự nâng; hiệu ứng/hình ảnh thích ứng nếu hợp lệ. Không điều kiện nguyên tố. Người chơi tự trang bị/tháo/đổi, miễn phí, chỉ tại vương quốc, không giữa trận hoặc trên viễn chinh; trên đảo đang làm nhiệm vụ vẫn đổi được (đề xuất áp hiệu quả về sau, không hồi tố). Một bộ duy nhất cho tất cả ngữ cảnh; mọi ô chung cho chủ động/thụ động/điều kiện/chiến đấu/lao động, không preset hoặc auto swap. Chỉ skill phù hợp hoạt động mới có hiệu quả, không dùng passive chưa trang bị, không cộng trùng đa chức năng. Không reset cooldown khi tháo. Ô trống được phép; đòn đánh cơ bản không tốn ô là đề xuất. Không AI gợi ý trang bị.

## 4. Kích hoạt và tương tác (31–40)
Không thanh mana/năng lượng/điểm/vật phẩm kích hoạt kỹ năng. Năng lượng sinh học của công việc/chiến đấu vẫn theo D06. Cooldown theo cấu hình nền, cấp, chỉ số/gear/hiệu ứng hợp lệ và giới hạn; passive liên tục không cần cooldown, trigger có thể có cooldown nội bộ. Mốc bắt đầu cooldown tùy pha kích hoạt/kết thúc/hiệu ứng hết; gián đoạn theo loại, pha, nguyên nhân, kháng; giữ hiệu ứng đã áp, dừng thực thi còn lại khi mất khả năng. Không reset lợi dụng.
Cho phép thực thi đồng thời khi loại/pha/hình thái/tương thích/ưu tiên/trần cho phép; phân biệt thực thi với hiệu ứng còn tồn tại. Tương tác cùng rồng hoặc đội, hiệp đồng/khắc chế/bảo vệ/gián đoạn/liên kết/xung đột theo cấu hình. Cộng dồn dùng chung D09: mạnh nhất/làm mới/thay thế/cường độ/thời gian/độc lập có trần. Xung đột không mặc định mới nhất/mạnh nhất, xét loại, cường độ, ưu tiên, thời điểm, miễn nhiễm, tương thích. Liên kết chỉ từ sự kiện hợp lệ và skill sở hữu/trang bị/đủ điều kiện/cooldown. Giới hạn độ sâu, số lần, nguồn, cooldown nội bộ, phát hiện vòng lặp, ngân sách sự kiện và ưu tiên; chặn chuỗi tiếp theo, không rollback hiệu ứng đã áp hợp lệ. Thông số chính thức D13/D24.

## 5. Cân bằng và chế độ (41–45)
Ngân sách sức mạnh nội bộ theo chức năng/cấp/cường độ/phạm vi/số mục tiêu/cooldown/thời gian/điều kiện/hiệp đồng/rủi ro; không rarity, không tài nguyên người chơi quản lý. Đề xuất tính trước khi cấu hình, không tính lại ngân sách mỗi lần cast. Trần tổng hợp theo chỉ số, cộng dồn, tần suất, hiệp đồng và ngân sách cá thể, không thêm điểm trang bị riêng (đề xuất). Một skill ID/chỉ số nền qua PvE/PvP/boss/phòng thủ/liên minh/công việc, modifier ngữ cảnh tùy cấu hình; không bản sở hữu/cấp riêng mỗi chế độ. Không nguyên tố quyết định skill.

## 6. UI và kiến trúc đơn giản (46–50)
Hồ sơ rồng và giao diện kỹ năng chung: tìm/lọc/so sánh thông tin, điều kiện học, giá, xác suất và bảo hộ nâng, ô trang bị. Không đề xuất tự tối ưu, lịch sử kỹ năng riêng, thông báo riêng hoặc công trình riêng; kết quả thao tác trực tiếp vẫn hiển thị. D10.50 A chọn kiến trúc đơn giản, không kiến trúc đa tầng phức tạp: cấu hình và logic từng skill, tái dùng xử lý hiệu ứng/sát thương/hồi phục/khiên/cooldown chung; server xác thực giao dịch/kết quả, Unity trình bày. Đề xuất tối giản dữ liệu skill_definitions, skill_level_configs, skill_eligibility_rules, skill_upgrade_rules, dragon_skills, dragon_skill_slots, skill_context_modifiers; không schema đã duyệt. Không microservice mỗi skill hoặc AI, không DB mỗi hit/frame.

## 7. Kiểm thử đề xuất
- Học hợp lệ 100%, không tự trang bị; không học sai điều kiện; retry không trừ hai lần.
- Nâng chỉ vật phẩm, không EXP; fail mất vật phẩm giữ cấp, pity tăng, cuối cùng chắc chắn thành công; Lv5 không nâng nữa.
- Không rarity/nhánh mới/bonus chức năng Lv5; tất cả skill đạt Lv5 được.
- Con Lv1, tiến hóa giữ ID/cấp/pity, mất nguyên tố không mất skill, hình thái không tương thích chỉ khóa dùng.
- Một loadout, ô chung, đổi miễn phí ở đảo, không đổi viễn chinh, passive tháo không còn hiệu lực, cooldown không reset.
- Không tiêu mana; gián đoạn/cộng dồn/linked trigger đúng giới hạn, không chain vô hạn.
- Không tự gợi ý/đổi, không lịch sử/thông báo riêng; UI phản hồi thao tác. Chưa kiểm thử Unity/backend.

## 8. Truy vết
|ID|Chọn|Nội dung|
|---|---|---|
|D10.01|E|Hệ kỹ năng đa tầng theo loài/hình thái/gen/huyết thống/tiềm năng/trải nghiệm; tách sở hữu và trang bị, chung engine.|
|D10.02|E|Phân loại theo chiến đấu/phi chiến đấu, chức năng, kích hoạt, nguồn, mục tiêu/vùng/tiến trình; một ID nhiều tag.|
|D10.03|E|Giới hạn kỹ năng học theo cá thể/loài/gen/huyết thống/tiềm năng/cấp/tiến hóa và trần chung; không theo số nguyên tố.|
|D10.04|E|Số ô trang bị theo cá thể/loài/cấp/tiềm năng/chuyên môn/tiến hóa và trần; giữ cấp khi tháo.|
|D10.05|E|Ô kỹ năng linh hoạt; D10.29–30 thay phân loại ô bằng một bộ trang bị, mọi ô chung.|
|D10.06|F|Ba nguồn: bẩm sinh, học được, thức tỉnh tiềm năng qua trải nghiệm; học khác nâng cấp.|
|D10.07|E|Điều kiện học theo kỹ năng, loài/hình thái/tuổi/cấp/gen/huyết thống/nghiên cứu/vật phẩm/tiềm năng/tiến hóa; không nguyên tố.|
|D10.08|A|Học tức thời khi đủ điều kiện và xác nhận; không queue/timer/tăng tốc.|
|D10.09|E|Chi phí học thích ứng, miễn phí hoặc tài nguyên/vật phẩm theo độ phức tạp và điều kiện; không rarity kỹ năng.|
|D10.10|A|Học hợp lệ thành công 100%, trừ chi phí và cấp sở hữu nguyên tử.|
|D10.11|B|Cấp kỹ năng tối đa 5.|
|D10.12|F|Chỉ nâng cấp bằng vật phẩm tăng cấp kỹ năng; không EXP kỹ năng, không tăng cấp qua sử dụng/huấn luyện.|
|D10.13|A|Một loại vật phẩm tăng cấp dùng chung mọi kỹ năng.|
|D10.14|B|Số vật phẩm yêu cầu tăng theo cấp đích; số cụ thể chưa chốt.|
|D10.15|E|Xác suất nâng theo cấp/tiềm năng/gen/huyết thống/bảo hộ; không rarity.|
|D10.16|D|Thất bại tiêu hết vật phẩm, không mất/giảm cấp kỹ năng; tích lũy bảo hộ cho rồng+skill+cấp đích, reset khi thành công.|
|D10.17|E|Bảo hộ theo cấp đích/xác suất nền/lần thất bại; đảm bảo 100% sau số lần hữu hạn.|
|D10.18|A|Mọi kỹ năng sở hữu đều có thể đạt Lv5; tiềm năng ảnh hưởng xác suất, không trần.|
|D10.19|A|Chỉ cần sở hữu, dưới Lv5 và đủ vật phẩm; không thêm cấp/tuổi/nghiên cứu/EXP/tài nguyên.|
|D10.20|A|Nâng tức thời; server RNG, tiêu vật phẩm và cập nhật cấp/bảo hộ nguyên tử; không queue/timer/công trình.|
|D10.21|E|Bảng phát triển riêng từng kỹ năng qua 5 cấp, tăng hiệu quả hiện có.|
|D10.22|A|Chỉ cải thiện hiệu quả hiện có, không thêm chức năng/nhánh/hiệu ứng Lv5 mới; giữ ID và kiểu kích hoạt.|
|D10.23|Tùy chỉnh|Vật phẩm tăng cấp kỹ năng từ nhiệm vụ/thành tựu/PvE/boss/khám phá/chế tạo/shop/sự kiện; có nguồn F2P bảo đảm hằng ngày và hằng tuần; shop giới hạn lượt mua mỗi ngày. Cập nhật Cải tiến 2026-12-05, thay E.|
|D10.24|A|Kỹ năng di truyền bắt đầu Lv1, không thừa hưởng cấp/bảo hộ bố mẹ.|
|D10.25|E|Tiến hóa/chuyển/hoàn nguyên giữ ID/cấp/bảo hộ; hình ảnh thích ứng, tạm khóa dùng nếu hình thái không tương thích.|
|D10.26|A|Chỉ trang bị/tháo/đổi thủ công, không tự gợi ý hoặc tự trang bị.|
|D10.27|C|Chỉ đổi kỹ năng tại vương quốc, không đổi trong viễn chinh kể cả giữa trận; nhiệm vụ trên đảo được phép.|
|D10.28|A|Trang bị/tháo/đổi miễn phí.|
|D10.29|A|Một bộ kỹ năng trang bị cho mọi ngữ cảnh, không preset/tự đổi bộ.|
|D10.30|A|Mọi ô dùng chung cho chủ động/thụ động/điều kiện/chiến đấu/công việc; mỗi skill một ô.|
|D10.31|A|Không năng lượng/mana/điểm/vật phẩm khi kích hoạt; năng lượng sinh học cho nhiệm vụ vẫn D06.|
|D10.32|E|Cooldown theo nền/cấp/chỉ số/gear/hiệu ứng hợp lệ, có trần tối thiểu; passive liên tục không cooldown, trigger có thể có nội bộ.|
|D10.33|E|Bắt đầu cooldown theo kích hoạt/kết thúc/hiệu ứng hết hạn tùy cấu hình; xử lý gián đoạn.|
|D10.34|E|Gián đoạn theo pha/loại/nguyên nhân/kháng; giữ hiệu ứng đã áp, dừng phần còn khi mất khả năng, không reset lợi dụng.|
|D10.35|E|Thực thi đồng thời theo loại/pha/hình thái/tương thích/ưu tiên/trần; hiệu ứng tồn tại khác thực thi.|
|D10.36|E|Tương tác, hiệp đồng/khắc chế/bảo vệ/gián đoạn/liên kết/xung đột giữa skill/rồng/đội có giới hạn.|
|D10.37|E|Cộng dồn theo mạnh nhất/làm mới/thay thế/cường độ/thời gian/độc lập có giới hạn, dùng chung D09.|
|D10.38|E|Xung đột theo loại/cường độ/ưu tiên/thời điểm/miễn nhiễm/tương thích, không mặc định mới nhất/mạnh nhất.|
|D10.39|E|Kích hoạt liên kết từ sự kiện/điều kiện hợp lệ, sở hữu/trang bị/cooldown/thực thi; cùng hoặc khác rồng.|
|D10.40|E|Giới hạn độ sâu/số lần/nguồn/cooldown nội bộ/vòng lặp/ngân sách sự kiện/ưu tiên; không rollback hiệu ứng hợp lệ.|
|D10.41|E|Ngân sách sức mạnh nội bộ theo chức năng/cấp/cường độ/phạm vi/mục tiêu/cooldown/thời gian/điều kiện/hiệp đồng/rủi ro; không rarity.|
|D10.42|A|Không độ hiếm kỹ năng; mọi kỹ năng tối đa Lv5, không màu rarity.|
|D10.43|E|Phạm vi sở hữu theo loài/hình thái/gen/huyết thống/tiềm năng/tiến hóa/học, không nguyên tố.|
|D10.44|E|Trần sức mạnh tổng hợp theo chỉ số/cộng dồn/tần suất/hiệp đồng/ngân sách cá thể; không cộng trùng.|
|D10.45|E|Một ID và chỉ số nền qua mọi chế độ, modifier ngữ cảnh có cấu hình nếu cần; không bản sở hữu riêng.|
|D10.46|E|Quản lý hồ sơ và giao diện kỹ năng chung, tìm/lọc/so sánh/học/nâng/xác suất/bảo hộ/trang bị; không công trình riêng.|
|D10.47|A|Không đề xuất kỹ năng/tự tối ưu; thông tin khách quan và so sánh vẫn có.|
|D10.48|A|Không lịch sử kỹ năng riêng cho người chơi; trạng thái hiện tại, bảo hộ, điều kiện và log kỹ thuật cần thiết.|
|D10.49|A|Không thông báo kỹ năng riêng; vẫn hiện kết quả thao tác trực tiếp.|
|D10.50|A|Kiến trúc đơn giản, logic cấu hình từng skill, tái dùng hiệu ứng chung; không hệ thống AI/microservice riêng.|
