# Codex · Kiểm thử, sửa lỗi và cảnh đảo

[Lộ trình chung](../LO-TRINH.md) · [Các PR đang mở](https://github.com/nldanh13/wingstolight/pulls) · [Bàn giao của Claude](Claude.md)

Codex phụ trách CL-01 đến CL-05 và CX-01 đến CX-05. Ghi kết quả tại PR của từng mốc. Bắt đầu bằng ca tái hiện lỗi, giữ ca đó làm kiểm thử hồi quy sau khi sửa.

## Một vòng phát triển

1. **Đọc thay đổi vừa vào main.** Đối chiếu với các PR của Codex và tệp Claude đang sửa theo [PHOI-HOP.md](../../PHOI-HOP.md). Nếu thư mục chung đang bận, chỉ rà soát trên GitHub.
2. **Chọn một việc.** Ưu tiên lỗi mất tài sản hoặc tiến trình, lỗi khiến người chơi không vào được game, rồi đến PR có xung đột hoặc test lỗi. Khi các luồng chơi ổn định, tiếp tục kiểm thử trên máy thật hoặc cải thiện cảnh đảo.
3. **Thiết kế ca thử.** Ghi trạng thái ban đầu, thao tác, kết quả mong đợi và cách đo. Với cờ mới, thử cả hai lối vào P1 khi tiến trình cha có cờ đó, sau đó mở lại cùng đảo. Với cảnh đảo, giữ cùng camera và độ phân giải cho ảnh so sánh.
4. **Sửa và xác minh.** Ghi lại lỗi trước sửa, thay đổi tối thiểu rồi chạy lại đúng ca đó. Chạy bộ kiểm thử liên quan và hai lệnh kiểm dữ liệu trong [lộ trình](../LO-TRINH.md). Giữ mã lỗi, nguồn và tác động nếu cần chờ quyết định.
5. **Bàn giao.** Cập nhật PR bằng mã commit, kết quả thực tế, giới hạn kiểm thử và bước tiếp theo. Dùng mục **Nhắn bên kia** khi cần Claude phối hợp. Một PR đang chờ CI hoặc thiết bị vẫn còn việc cần xác minh.

Xong một việc thì chọn ngay việc tiếp theo. Khi cần đợi CI, thiết bị hoặc Claude, chuyển sang việc độc lập khác. Nếu hết việc khả thi, giữ nguyên repo. Trước khi chạy lại một ca, đối chiếu mã commit và kết quả gần nhất trong PR. Chạy lại khi mã, dữ liệu hoặc điều kiện thử thay đổi, hay khi cần xác minh lỗi chập chờn.

## PR theo mốc

Các lệnh dưới đây dùng mã của PR tương ứng. Xem [ADR 0015](../adr/0015-pham-vi-sau-p1.md) khi có tính năng mới để cập nhật những cờ phải tắt trong P1.

| Mốc | Nhánh kiểm thử | Cách kiểm tra |
|---|---|---|
| 1 | [#426 · Tách P1](https://github.com/nldanh13/wingstolight/pull/426) | Chạy `node Client/tools/check-live.mjs --p1` rồi thêm `--ui` để thử thao tác chạm. Kiểm tra hồ sơ có nguyên tố, ẩn tính cách và tiến hóa trên đảo P1 mới. Thử cả `--room-p1` và `--island-p1` trong IslandServer.Tests. Khi có cờ mới trong ADR 0015, đối chiếu với `FEATURES`, sau đó thử phản hồi chỉ có riêng cờ đó. Bậc hai của tiến hóa phải bị phát hiện ngay cả khi phản hồi thiếu cờ tiến hóa chính. |
| 1 | [#469 · Công thức Lò rèn](https://github.com/nldanh13/wingstolight/pull/469) | Dùng `test_craft_visibility.gd` để kiểm tra đường dẫn từ túi đồ khi Lò rèn bị tắt. Lọc công thức, sau đó đổi số nguyên liệu hoặc trang bị. Chi tiết phải khớp với kết quả lọc và hộp xác nhận hết hiệu lực phải đóng. |
| 2 | [#432 · Xây và nối lại](https://github.com/nldanh13/wingstolight/pull/432) | Xem ca hủy công trình trong `FeaturePauseTests` và phần xem trước khoản hoàn trong `test_research.gd`. |
| 2 | [#496 · Viền khi thu hoạch](https://github.com/nldanh13/wingstolight/pull/496) | Trong `test_island_selection.gd`, cho nông trại tăng từ 49/100 lên 50/100. Thu nhanh lúc mất mạng khi đang xem nông trại, rồi khi đang xem Nhà chính. Viền phải ở đúng công trình có thẻ đang mở. |
| 2 | [#441 · Giờ thu hoạch](https://github.com/nldanh13/wingstolight/pull/441) | Mở lại bảng giữa kỳ sản xuất. Kiểm tra giây đầu tiên đạt nửa đệm và đầy đệm trong `test_rules.gd` và `BuildingTests`. |
| 2 | [#482 · Thư mới](https://github.com/nldanh13/wingstolight/pull/482) | Trong `test_mail_arrival.gd`, mở hộp thư trống rồi nhận thông báo khi còn mở hoặc sau khi đóng. Thử cả hai trường hợp. Dấu Mới phải xuất hiện một lần rồi hết khi mở lại. Thư có sẵn ở lần đầu trên máy mới không được gắn dấu. |
| 2 và 3 | [#468 · Đích dùng vật phẩm](https://github.com/nldanh13/wingstolight/pull/468) | Trong `test_bag_expiry.gd`, đổi trạng thái đảo khi đang xác nhận. Nếu công trình hoặc rồng đã chọn hết hiệu lực, hộp phải đóng và giữ nguyên vật phẩm. |
| 3 | [#428 · Kho trứng và nhận rồng](https://github.com/nldanh13/wingstolight/pull/428) | Đối chiếu ba thứ tự trứng trong `HatchTests` và `test_dragon_rules.gd`. Xem ca giữ chỗ và nhận lại cùng ID sau khi mở đảo trong `OfflineCatchUpTests`. |
| 3 | [#445 · Cho ăn thủ công](https://github.com/nldanh13/wingstolight/pull/445) | Thử khi thiếu một đơn vị và khi vừa đủ ở cả ba độ tuổi. Trong `test_manual_feed.gd`, tìm Đốm Mộc bằng chữ không dấu, đối chiếu nút cho ăn trên danh sách, hồ sơ và thẻ đảo. Sau khi giao việc, giảm thức ăn từ 6 xuống 5. Thẻ phải báo “Thiếu thức ăn 5/6” và vẫn cho phép gọi rồng về. Trong `DemoGrowthTests`, kiểm tra giá cũ bị từ chối nếu rồng đói thêm hoặc lớn lên trước khi lệnh tới nơi. |
| 3 | [#464 · Hình trứng trên Windows](https://github.com/nldanh13/wingstolight/pull/464) | Chạy `node --test Client/tools/tests/generate-icons.test.mjs`. Đổi xuống dòng LF sang CRLF phải giữ nguyên hình. Khi sửa nội dung SVG, công cụ phải chỉ đúng tệp sai. |
| 3 | [#476 · Biểu tượng trứng dự phòng](https://github.com/nldanh13/wingstolight/pull/476) | Lặp ca trứng DRG_999 trong `test_icons.gd` trên cùng tiến trình. Sau mỗi lượt, số nút ngoài cây phải trở về mức ban đầu. |
| 3 | [#471 · Sách rồng](https://github.com/nldanh13/wingstolight/pull/471) | Dùng `test_codex_selection.gd` để đối chiếu ô được chọn, thẻ chi tiết và nút Xem rồng khi đổi họ, nguyên tố, độ hiếm hoặc khi không còn kết quả. |
| 3 | [#480 · Chọn rồng để lai](https://github.com/nldanh13/wingstolight/pull/480) | Trong `test_breed_candidates.gd`, so số trên nút Xem với số thẻ sau lọc. Loại rồng đã chọn và rồng không tương thích. Vẫn tính thẻ hiện lý do tạm thời chưa thể lai. |
| 3 | [#486 · Nút trong hồ sơ rồng](https://github.com/nldanh13/wingstolight/pull/486) | Dùng `test_evolve_offer.gd` dựng bảng điều kiện trên dữ liệu thử, giữ cờ tắt. Với từng lối tắt PvE, Gọi về và Kỹ năng, kiểm tra chỉ có một nút hành động. Khi đóng bảng, số nút ngoài cây phải về mức ban đầu. |
| 3 | [#492 · Chọn cuộn trong túi](https://github.com/nldanh13/wingstolight/pull/492) | Trong `test_bag_places.gd`, tìm Cuộn Đi đường tắt rồi xóa từ khóa trong ô gõ. Khi nhóm cuộn đóng, chi tiết chỉ được hiện món còn thấy trong lưới. Khi nhóm mở, làm mới túi phải giữ cuộn đã chọn. |
| 3 và 4 | [#479 · Đổi ô kỹ năng](https://github.com/nldanh13/wingstolight/pull/479) | Trong `test_skill_slots.gd`, cho rồng vào trận hoặc rời đàn khi đang kéo. Thả vào ô trống không được gửi lệnh. Với rồng rảnh, đổi ô một lần rồi mở lại đảo để đối chiếu vị trí và biên nhận. |
| 4 | [#511 · Xếp đội PvE](https://github.com/nldanh13/wingstolight/pull/511) | Trong `test_pve_prep.gd`, mở rồi đóng màn hình xếp đội ba lần ở mỗi cỡ chữ 130% và 150%. Kiểm tra không còn hàng hiệu ứng nào nằm ngoài cây giao diện. |
| 4 | [#430 · PvE](https://github.com/nldanh13/wingstolight/pull/430) | Chạy `node Client/tools/check-p1-battle.mjs` để đánh và xem lại sau khi khởi động lại. |
| 5 | [#437 · Chuyển ứng dụng](https://github.com/nldanh13/wingstolight/pull/437) | Chạy `node Client/tools/check-pause-resume.mjs` để mô phỏng tạm dừng khi lệnh chưa có biên nhận. Kiểm tra cùng UID và một biên nhận sau khi quay lại. |
| 5 | [#442 · Âm thanh và rung](https://github.com/nldanh13/wingstolight/pull/442) | Dùng `test_audio.gd` để mô phỏng biên nhận và chuyển cảnh khi ứng dụng ở nền. Trong `test_near_sounds.gd`, tạm dừng giữa hai nhịp bước, mở màn con hoặc bật giảm chuyển động. Khi trở lại đảo, chỉ nhịp mới được phát. Trên điện thoại, bấm Home lúc chuyển từ đảo sang trận và ngược lại. Khi quay lại chỉ nghe âm thanh đúng cảnh, không phát lại rung cũ. |
| 5 | [#449 · Chữ lớn và tai thỏ](https://github.com/nldanh13/wingstolight/pull/449) | Kiểm tra bước đầu và cuối của hướng dẫn cùng ô chọn rồng bố mẹ. Khi thử chung với #426, chạy `node Client/tools/check-live.mjs --p1 --ui --lang en --size 1280x720 --cutout 90 --text 1.3 --stretch 0.4`. Ở 150%, thử tên rồng đại diện gồm 16 chữ W và bước 5 của Hành trình trong cả hai ngôn ngữ. Kiểm tra nút đóng hồ sơ và đọc hết mục tiêu. Ghi kích thước cửa sổ và vùng bố cục Godot đo được. |
| 5 | [#473 · Hủy cử chỉ](https://github.com/nldanh13/wingstolight/pull/473) | Dùng `test_camera_gestures.gd` để thử hủy khi kéo và ngắt giữa hai lượt chạm. Khi trở lại đảo, một lần chạm phải giữ nguyên mức zoom. Chèn một lần kéo, thu phóng hoặc chọn ô giữa hai lần chạm cùng vị trí. Chỉ hai lần chạm liên tiếp mới được tính là chạm đúp. Trên máy tính, thử lăn chuột hoặc thu phóng bằng bàn rê khi camera đang di chuyển sau chạm đúp. Camera phải giữ mức zoom vừa chọn và điểm trên mặt đất dưới con trỏ. |
| 5 | [#516 · Bộ đếm giờ của thủ lĩnh](https://github.com/nldanh13/wingstolight/pull/516) | Trong `test_people.gd`, tạo `IslandPeople` rồi đóng trước khi vào cây cảnh. Bộ đếm giờ phải được giải phóng cùng chủ. Kiểm tra lúc thoát bằng Godot với `--verbose` để phân biệt bộ đếm giờ với nút giao diện còn sót. |
| 5 | [#517 · Giảm chuyển động ngoài khung nhìn](https://github.com/nldanh13/wingstolight/pull/517) | Trong `test_still_island.gd`, bật giảm chuyển động, đưa thợ gõ búa ra ngoài khung hình trong hai nhịp cập nhật rồi quay lại. So thời điểm trong clip và góc cánh tay phải với lúc đầu. Cả hai phải giữ nguyên. Tắt giảm chuyển động và thử lại với người đang đi. Clip phải tiến thêm 0,25 giây mỗi nhịp ngoài màn hình. |
| 5 | [#431 · Android](https://github.com/nldanh13/wingstolight/pull/431) | Chạy `node --test Client/tools/tests/android-trial.test.mjs`, sau đó thử P1 trên máy thật theo [hướng dẫn](../../Client/tools/ANDROID-TRIAL-LQA.md) ở nhánh đó. Kiểm tra cả hai ảnh và phản hồi đầu tiên của phiên mới. Báo cáo chỉ giữ nhật ký của tiến trình game trong lượt thử và phải che mã mời. |

Chuẩn bị máy chủ và client theo [hướng dẫn Godot](../../Client/README.md). Chạy các bộ kiểm thử liên quan trên nhánh của từng PR.

- `dotnet test Backend/Shared.Tests -c Release` kiểm tra quy tắc dùng chung và nội dung hiển thị.
- `dotnet run --project Backend/IslandServer.Tests -c Release` kiểm tra máy chủ và bản lưu.
- `godot --headless --path Client res://tests/run_tests.tscn` kiểm tra client.

## Bằng chứng cần ghi trong PR

Ghi điều kiện đầu vào, thao tác, kết quả mong đợi và thực tế, ca thử trước và sau sửa. Với lỗi gửi lại lệnh, đối chiếu ID, số thứ tự, biên nhận, trạng thái đảo và tài sản. Với ca cần thiết bị hay công cụ chưa có, ghi phần còn thiếu và kiểm tra phần độc lập.

**Thử mất phản hồi ở mốc 2.** Lệnh bị từ chối cũng có thể tăng số thứ tự và xóa tệp chờ. Trong #426, `live_session.gd` giữ lại phản hồi đầu tiên sau khi máy chủ chấp nhận lệnh nhận thưởng rồi ngắt mạng. Sau khi kết nối lại, kiểm tra cùng UID, cùng mã yêu cầu, cùng thời điểm quyết toán, một biên nhận cuối và số vàng tăng đúng một lần theo phần thưởng trong catalog.

## Cảnh đảo

[PR #457 · Rồng Mộc](https://github.com/nldanh13/wingstolight/pull/457) dùng `DRG_001` để nghiệm thu trước khi làm các họ khác. Xem [hướng dẫn nhập rồng](https://github.com/nldanh13/wingstolight/blob/chatgpt/art-drg-001-rong-moc/Docs/NHAP-RONG-3D.md) trên nhánh mẫu. Đối chiếu chân, đầu và sáu điểm gắn hiệu ứng ở ba tuổi. Trong `test_models.gd`, kiểm tra độ cao của bàn chân lúc bước đi, nằm xuống và đứng dậy. Khi nhảy, cả bốn chân phải rời đất. Với ảnh chân dung 200 × 200, kiểm tra cả sừng thường và sừng dài. Bài `test_wood_portrait_keeps_the_whole_crown` đo lề 4 px quanh tán lá ở ba tuổi. Trong PvE, kiểm tra đòn chạm ở 0,5 giây và tư thế cuối khi thua. Ghi riêng kết quả đóng gói, thử trên Android thật, duyệt hình và quyền sử dụng nguồn.

Với lưới Rồng Mộc, đo riêng bốn chân trên ba mức chi tiết. Mỗi bàn chân phải có ít nhất ba điểm chạm đất ở dáng nghỉ. Kiểm tra màu bên trong các tam giác lớn ở mức xa để phát hiện vệt đen giữa các vùng UV. Xuất bản xem bằng `godot --headless --path Client -s res://tools/preview_dragon.gd -- res://assets/models/raw/DRG_001.glb`. Đối chiếu bảy clip, sáu điểm gắn và số đỉnh được dùng. Bản xem chỉ giữ lưới gần, GLB nguồn vẫn phải đủ ba mức.

[PR #439](https://github.com/nldanh13/wingstolight/pull/439) kiểm tra chỗ đứng và lối đi trong `test_island_life.gd`. Lấp dần các ô quanh công trình để phát hiện hai rồng đứng trùng nhau. Khi chỉ có Nhà chính, thử vuốt ve thủ lĩnh trong lúc tạm dừng động tác ngáp. Dù hết thời gian chờ, rồng phải ngáp xong mới đổi tư thế. Thử cùng điểm đầu và đích trước khi lát, sau khi lát và sau khi gỡ đường. Chặn hai lối ra ở góc đảo rồi mở lại để kiểm tra rồng con không đi xuyên vật cản và giữ khoảng cách khi theo mẹ.

Khi thử chung #439 và #457, cho hai Rồng Mộc cùng tuổi đến chào nhau. So sánh khung 24 của `nose_touch` ở cả ba tuổi. Kiểm tra hai mõm vừa chạm nhau, trán và sừng không chồng lên nhau. Khi nhập lại GLB, kiểm tra định dạng thật của albedo và ORM là ASTC 6×6 và có mipmap, kể cả khi ảnh đã bật VRAM Compressed từ trước.

Xem [PR cảnh đảo #392](https://github.com/nldanh13/wingstolight/pull/392) trước khi nhận việc. Kiểm tra độ rõ của lưới khi đặt công trình, mặt đất, biển và cây ở cùng góc máy, mức zoom và kích thước khung hình. Đăng ảnh so sánh trong PR riêng khi có thể chụp. Giữ nguyên vị trí ô xây và vùng chạm.
