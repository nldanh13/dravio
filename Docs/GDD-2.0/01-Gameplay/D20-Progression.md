# D20 — Tiến trình người chơi

**Đặc tả bottom-up 2026-12-05 | 50 quyết định được ủy quyền.** Giữ 547 quyết định trước đó trên main. Số liệu mới là baseline thử nghiệm D24; chưa triển khai, chưa kiểm thử runtime.

## Luồng, phụ thuộc và ngoại lệ

Luồng: event gameplay hợp lệ → cập nhật progress → hoàn thành → claim đúng một lần → mở mốc. Các mốc liên kết hệ thống không yêu cầu vật phẩm ngẫu nhiên hoặc người chơi khác. Nhà chính là đường lõi, thủ lĩnh là hồ sơ, điểm PvP riêng; người F2P luôn có lộ trình. 

## Truy vết luật gameplay và kỹ thuật
|ID|Chọn|Quyết định|
|---|---|---|
|D20.01|Ủy quyền|Tiến trình lõi theo nhà chính, rồng, công trình, công nghệ và khám phá; không có XP kinh tế riêng.|
|D20.02|Ủy quyền|Nhà chính tối đa 25 theo D04, mốc đảo 5/10/18/25, năm thời đại nghiên cứu theo D12.|
|D20.03|Ủy quyền|Không yêu cầu cấp rồng hoặc nghiên cứu trực tiếp để nâng nhà chính D04.24; chỉ tài nguyên/công trình/thợ hợp lệ.|
|D20.04|Ủy quyền|Trục nhà chính mở công trình, đất, sức chứa, nội dung và điều kiện phù hợp; không tự nâng mọi công nghệ.|
|D20.05|Ủy quyền|Cấp thủ lĩnh độc lập, trần baseline 50 theo phiên bản, chỉ EXP từ nhiệm vụ/thành tựu D01.23.|
|D20.06|Ủy quyền|EXP thủ lĩnh dư khi đạt cap không lưu; thưởng khác vẫn nhận, tăng cap sau không tự lên cấp.|
|D20.07|Ủy quyền|Thủ lĩnh không thuộc tính, skill hoặc buff; cấp chỉ phản ánh hành trình, mỹ phẩm/danh hiệu phù hợp.|
|D20.08|Ủy quyền|Cấp rồng phát triển từ hoạt động hợp lệ theo D05, trần cá thể theo tiềm năng; không cộng XP khi không làm việc.|
|D20.09|Ủy quyền|Rồng Mộc tân thủ nở 7 giây và lần cho ăn đầu lên Lv2 D02; không dùng ngoại lệ cho trứng khác.|
|D20.10|Ủy quyền|Tuổi, cấp, rarity, gen, nguyên tố, hình thái, skill, gear là trục riêng; không dùng một chỉ số thay tất cả.|
|D20.11|Ủy quyền|Hành trình đầu tiên giữ 10 bước IMP, thêm bước Học viện và công nghệ đầu miễn phí/tức thời theo D12.30; tùy ẩn, làm trước vẫn ghi nhận, không dời mốc thưởng thợ thứ ba ở bước 10.|
|D20.12|Ủy quyền|Thợ thứ ba mở một lần qua chuỗi hoặc nhà chính 4 theo IMP; không thưởng thêm thợ khi đạt cả hai.|
|D20.13|Ủy quyền|Nhiệm vụ chính chia theo thời đại, hướng dẫn cơ chế mới, có đường PvE không cần giao thương/liên minh/PvP.|
|D20.14|Ủy quyền|Nhiệm vụ chính không yêu cầu nạp tiền, mua item, login giờ cố định hay sở hữu rồng hiếm ngẫu nhiên.|
|D20.15|Ủy quyền|Mỗi nhiệm vụ có ID, prerequisite, progress event, reward và claim rule; không reset khi đổi ngôn ngữ.|
|D20.16|Ủy quyền|Nhiệm vụ ngày 5 mục từ nhóm cơ chế đã mở, hoàn thành 3 nhận sách theo IMP; không ép hoạt động PvP.|
|D20.17|Ủy quyền|Nhiệm vụ tuần 5 mốc đa dạng, thưởng sách/mảnh Tinh hoa theo IMP; cho hoàn thành ở bất kỳ ngày nào.|
|D20.18|Ủy quyền|Nhiệm vụ ngày/tuần theo UTC server, ghi thời điểm reset rõ, không đổi múi giờ để claim lại.|
|D20.19|Ủy quyền|Nhiệm vụ ngày không cộng dồn vô hạn; phần đã hoàn thành chưa claim chuyển inbox theo thời hạn hiển thị.|
|D20.20|Ủy quyền|Không chuỗi đăng nhập mất phần thưởng đã nhận khi bỏ ngày; sự kiện điểm tích lũy thay streak bắt buộc.|
|D20.21|Ủy quyền|Nhiệm vụ đã hoàn thành tự đánh dấu, nhận thưởng thủ công hoặc batch; mốc mở khóa chức năng cấp tự động.|
|D20.22|Ủy quyền|Progress tính từ event server đã commit, không từ animation, không credit hai lần khi retry.|
|D20.23|Ủy quyền|Thành tựu theo mốc xây/rồng/gen/tiến hóa/khám phá/chiến đấu/liên minh; phần thưởng mỗi mốc một lần.|
|D20.24|Ủy quyền|Codex lưu đã khám phá, từng sở hữu, hiện có theo D08; thả rồng không mất khám phá hay phả hệ.|
|D20.25|Ủy quyền|Danh hiệu mở tự động và sở hữu vĩnh viễn D01.43–45, một danh hiệu hiển thị, không buff thủ lĩnh.|
|D20.26|Ủy quyền|Thưởng title/achievement có tài nguyên/item; EXP thủ lĩnh chỉ ở quest/achievement được cấu hình.|
|D20.27|Ủy quyền|Sức mạnh hồ sơ cộng rồng/công trình/tech không đếm lại effect; không tính vàng/kim cương hoặc thủ lĩnh.|
|D20.28|Ủy quyền|Sức mạnh chỉ tham khảo và matchmaking kết hợp kỹ năng; không dùng làm điều kiện chặn toàn bộ nội dung.|
|D20.29|Ủy quyền|Điểm PvP là xếp hạng riêng, không cộng sức mạnh; không mất vĩnh viễn tài sản vì tụt hạng.|
|D20.30|Ủy quyền|Mùa PvP baseline 28 ngày, chỉ reset mềm điểm mùa, không reset đảo/rồng/tech/ownership.|
|D20.31|Ủy quyền|Thưởng mùa chủ yếu mỹ phẩm, title, tài nguyên giới hạn; đường nhận không trả tiền, không leaderboard theo chi tiêu.|
|D20.32|Ủy quyền|Bảng xếp hạng tùy chọn theo PvP/khám phá/hợp tác, phân vùng và phân tầng, không hiện dữ liệu nhạy cảm.|
|D20.33|Ủy quyền|Mốc first-clear PvE cấp thưởng một lần; lặp có ngân sách ngày/tuần, vẫn chơi luyện tập khi hết thưởng.|
|D20.34|Ủy quyền|Boss và di tích có tiến trình theo tài khoản hoặc nhóm, không tạo nhiệm vụ chạy liên tục khi logout.|
|D20.35|Ủy quyền|Sự kiện theo thời hạn có điều kiện công khai, thưởng cố định/có lựa chọn; baseline cuối tuần đầu mỗi tháng UTC giảm 20% thời gian nghiên cứu khi bắt đầu (D12.38), không giảm giá kim cương; không loot box tiền thật.|
|D20.36|Ủy quyền|Sự kiện hết hạn xử lý claim hoàn thành và recall đoàn an toàn; không mất tài sản đã thuộc quyền.|
|D20.37|Ủy quyền|Không thêm battle pass trả phí alpha; sau alpha chỉ mỹ phẩm/tiện ích cân bằng và cần đánh giá riêng.|
|D20.38|Ủy quyền|Nguồn kim cương miễn phí từ mốc quest/achievement/explore/event có cap; không sản xuất tự động.|
|D20.39|Ủy quyền|Shop không cấp độc quyền sức mạnh vĩnh viễn; mọi đường gameplay lõi có nguồn F2P.|
|D20.40|Ủy quyền|Mục tiêu giờ đầu dạy thu hoạch, đường, xây, gán rồng, ấp và kho; không chồng tutorial mới lên nhiệm vụ.|
|D20.41|Ủy quyền|Màn tiến trình hiện mốc kế tiếp và điều kiện khách quan, không dự báo kinh tế hay gợi ý skill/tech tự động.|
|D20.42|Ủy quyền|Nhắc liên kết theo D01/IMP, không pop-up trong trận; khách vẫn đi hết PvE lõi.|
|D20.43|Ủy quyền|Khi vùng hạn chế, nhiệm vụ liên quan chuyển sang mục tiêu PvE tương đương cùng ngân sách; không khóa thành tựu lõi.|
|D20.44|Ủy quyền|Trợ giúp quay lại sau vắng mặt chỉ hiện trạng thái công việc và phần thưởng đủ điều kiện; không thưởng khai thác giả.|
|D20.45|Ủy quyền|Không gửi push gây áp lực mất tài sản; push kinh tế theo D11.49; thông báo nghiên cứu hoàn thành opt-in riêng D12.24, mặc định tắt, gom nhóm.|
|D20.46|Ủy quyền|Server quest_state, event receipt, achievement/codex/title unlock, daily/weekly window; progress có cap nguyên tử.|
|D20.47|Ủy quyền|Version quest thay đổi không mất mốc đã claim; migration mapping ID hoặc kết thúc an toàn, không claim lặp.|
|D20.48|Ủy quyền|Test làm trước nhiệm vụ, ẩn chuỗi, reset UTC, retry claim, cap thủ lĩnh, vùng, thả rồng giữ codex.|
|D20.49|Ủy quyền|Alpha dùng hành trình đầu, quest ngày/tuần và 1 chuỗi PvE; leaderboard/mùa sau gate D23.|
|D20.50|Ủy quyền|Cân bằng nhịp mở khóa theo D24, không đưa 50 cấp thủ lĩnh thành yêu cầu sức mạnh hay công việc lặp.|

## Consistency 1.3 — entitlement

Nhiệm vụ tuần 5 mốc, mỗi mốc một entitlement `(uid, WEEKLY, utc_week_id, milestone_id)`, không có phần thưởng tổng trùng. 5 sách từ mốc ngày hoàn thành 5 lần; 3 sách thêm từ 3 trận PvE có thưởng trong tuần, entitlement độc lập; cùng 7 sách ngày thành 15 sách/tuần nếu đủ điều kiện (D10 baseline). Nhận thưởng idempotent. Không tự nhận trùng do reset UTC. [Audit](../../GCD-1.0/CONSISTENCY-1.3.md).
