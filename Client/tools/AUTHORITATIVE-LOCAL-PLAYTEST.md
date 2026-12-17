# Nghiệm thu giao diện local với server

Kịch bản cho Unity **6000.6.10f1 trên Windows**, backend Auth/HTTP/PostgreSQL disposable và các thao tác đã có trong Editor Bridge. Đây là hướng dẫn chạy; chưa phải bằng chứng đã đạt. Nhóm `gameplay` của runner dùng mock và phải được ghi riêng với lượt chơi HTTP thật dưới đây.

Đã có [bằng chứng tự động Windows ngày 15/12/2026](UNITY-WINDOWS-VALIDATION.md) trên checkout ghi `7132be48`: **322/322 kết quả NUnit PASS**, gồm 19 Gameplay và 11 LQA đã chọn, cả regression camera và tạo thủ lĩnh. ZIP ghi `dirty_at_start: true`; đây chưa phải kết quả tree sạch, HTTP thật hay DPAPI + HTTP. Bước tiếp theo là thực hiện các mục 2–5 dưới đây và ghi bằng chứng của lượt chơi server local.

## 1. Cập nhật và lấy kết quả tự động

Đóng Unity của project trước khi cập nhật. Tại máy đang dùng Dravio:

```powershell
Set-Location 'B:\Dravio\Dravio'
git status --short --branch
git pull --ff-only
node .\Client\tools\prepare-editor-bridge.mjs
powershell -NoProfile -File .\Client\tools\run-unity-validation.ps1 -UnityPath 'B:\Dravio\6000.6.10f1\Editor\Unity.exe'
```

Giữ các thay đổi ProjectSettings local và ghi lại `git status`; không xóa chúng để làm báo cáo thành checkout sạch. Nếu Git báo xung đột, giữ nguyên và xử lý đúng file bị chặn trước khi chạy tiếp. Bridge cần Node 22 và .NET 8 SDK như [hướng dẫn hiện có](EditorBridge/README.md).

Runner tạo thư mục mới và ZIP trong `B:\Dravio\Dravio-evidence`, gồm `manifest.json`, `plan.json`, log và NUnit XML cho `editmode`, `startup`, `gameplay`, `lqa`. `manifest.status=passed` chỉ xác nhận các suite tự động đã được chạy đủ và đạt. Xem [mô tả runner](UNITY-WINDOWS-VALIDATION.md) khi cần chẩn đoán một suite thiếu hoặc bị lỗi.

Để tìm ZIP vừa tạo:

```powershell
Get-ChildItem 'B:\Dravio\Dravio-evidence' -Filter '*.zip' |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1 FullName, Length, LastWriteTime
```

## 2. Mở đúng luồng server local

Chuẩn bị backend và giữ terminal `--serve` đang chạy theo [Editor Bridge](EditorBridge/README.md#run-on-the-disposable-developer-machine). Dùng đường dẫn descriptor được runner đó in ra, chọn **Dravio → Local Tutorial Bridge** trong Edit Mode. Đóng/ngắt cửa sổ chẩn đoán trước khi bấm Play. Descriptor chứa thông tin truy cập thử nghiệm; chỉ chọn đường dẫn trên máy, không đưa nội dung vào log/ZIP/chat.

Mở scene Boot và Play ở Game view ngang. Boot phải đi tới đảo khi đã có dữ liệu sẵn sàng. Mất cấu hình vẫn phải báo lỗi local. HUD và các bảng chơi là Canvas; bảng kỹ thuật **Chẩn đoán kết nối** chỉ mở khi chủ động chọn.

HUD đảo dùng cùng renderer với Demo: avatar trên trái, chip tài nguyên phía trên, thẻ job có thật ở trái và nút hành động bên phải. Sau tutorial và khi phiên sẵn sàng, bảng tổng quan không tự che đảo. Chạm avatar để mở danh sách công trình; chạm chip tài nguyên để xem số đầy đủ và phần giữ chỗ. **Xây**, **Rồng**, **Công việc**, **Nhiệm vụ** mở bảng tương ứng; **Về đảo** hoặc Back đóng bảng và trả lại nút dưới cùng. Bấm biểu tượng bánh răng để đổi VI/EN, cỡ chữ/giao diện, tương phản và giảm chuyển động. **Đồng bộ** và **Chẩn đoán kết nối** ở cuối mỗi bảng.

Đối chiếu cùng bố cục khi chủ động chuyển sang Explicit Fake Demo, nhưng không yêu cầu số liệu/tính năng hai nguồn giống nhau. Local phải giữ số dư server; không có vòng XP/cấp thủ lĩnh giả, thợ rảnh/khóa giả hoặc thanh phần trăm job thiếu thời điểm bắt đầu. Tinh thể chưa tới cấp mở được ẩn ở HUD nhưng vẫn đọc được trong bảng tài nguyên nếu snapshot có dòng đó. Nhận read mới khi một nút cũ còn tồn tại không được mở bảng từ checkpoint cũ; modal/đổi phiên vẫn sở hữu input.

Với tài khoản mới, hoàn tất 11 bước tutorial bằng nút hướng dẫn trên đảo. Chọn đúng đối tượng được yêu cầu; giữ các thời gian chờ server của cảnh cập đảo và ấp trứng. Nếu cần bước chi tiết hoặc tài khoản đang có pending, dùng [protocol bridge](EditorBridge/README.md#manual-editor-evidence-protocol-requires-unity-and-windows). Không xóa pending để bắt đầu lại.

## 3. Kiểm tra thao tác qua giao diện

| Thao tác | Cách kiểm | Kết quả cần ghi |
|---|---|---|
| Thu hoạch | Chạm số lượng trên mái công trình có sản lượng hai lần liên tiếp. Thử thu qua **Công việc** ở lần sau. Kiểm tra cả Nhà chính. | Một lệnh cho đúng công trình. Ví theo lần đọc mới. Lối tắt biến mất khi lượng chờ thu về 0. Nhà chính không hiện nút thu hoặc dòng `res.`. |
| Thu hoạch toàn đảo | Với phiên mới, sau bước 11, chờ ít nhất hai công trình có sản lượng rồi bấm **Đồng bộ**. Chọn **Công việc → Thu hoạch tất cả** hai lần liên tiếp. | Chỉ gửi một lệnh. Hộp thưởng hiển thị số công trình đã thu và tổng từng tài nguyên. Đóng rồi đồng bộ lại, kiểm tra số dư và không hiện lại thưởng. Với phiên cũ, chỉ có các nút thu riêng. |
| Xây | Mở **Xây**, chọn công trình, kéo trên đảo và kiểm tra X/Y. Đổi qua **Di chuyển bản đồ**, quay lại **Tiếp tục đặt**. Nhập X/Y và xoay. Hủy một lần trước khi xem lại và xác nhận. | Lưới chỉ hiện khi đặt. Công trình hoàn thành khớp vị trí xem trước, kể cả khi đã xoay. Chỉ khi xác nhận mới gửi lệnh để máy chủ duyệt. Công trình chưa hoàn thành chỉ có thẻ việc. Ô bận hoặc thiếu tài nguyên hiện lỗi thật. |
| Nâng cấp | Khi không có việc và đủ tiền, chạm gợi ý nâng Nhà chính. Kiểm tra đúng công trình, cấp kế và chi phí. Thử Hủy/Back, sau đó xem lại và xác nhận. | Chạm gợi ý và hủy đều không gửi lệnh. Khi máy chủ ghi nhận nâng cấp, thợ đến làm việc. Cấp chỉ thay đổi và thợ chỉ rời đi sau khi đọc kết quả hoàn thành. |
| Nhiệm vụ | Mở **Nhiệm vụ**, chọn mục server báo có thể nhận. | Nhận đúng nhiệm vụ/kỳ; bấm lặp và đọc lại không mở thưởng hoặc cấp tài nguyên thêm lần nữa. |
| Chăm rồng | Chạm rồng rảnh gần Nhà chính, kiểm tra ba chỉ số và nhập lượng nhỏ như `1`, bấm **Xem lại lượng cho ăn**, xác nhận. | Rồng trên đảo có một mô hình duy nhất. Tim hiện một lần sau khi xác nhận thành công, tắt khi giảm chuyển động. Kiểm tra thức ăn đã dùng, XP và độ no trước/sau. Cấp và độ no hiện tại lấy từ server. Sai lượng, thiếu thức ăn, rồng bận hoặc checkpoint cũ không được gửi mới. |

**Kiểm tra thẻ công trình, khẩu phần và phần thưởng**

1. Sau hướng dẫn, mở **Xây**. Đối chiếu ảnh Xưởng gỗ, giá và thời gian với màn hình chọn vị trí. Thử xem vị trí khi thiếu tài nguyên rồi hủy. Khi đã đủ số lượng, thử mở công trình hiện có ngay trên thẻ. Thử chọn một công trình còn khóa để xem Nhà chính. Kiểm tra số dư sau mỗi lần quay lại.
2. Mở **Rồng** rồi chọn Rồng Mộc. Lần lượt chọn 1, 10, 50 và nhập 0. Đối chiếu số thức ăn khả dụng với số dư trừ phần giữ chỗ. Chọn **Xem lại lượng cho ăn** rồi hủy. Nếu thiếu thức ăn và nông trại có sẵn sản lượng, đi theo lối tắt tới đó. Kiểm tra chưa có lệnh cho ăn hay thu hoạch.
3. Nhận thưởng nhiệm vụ. Đối chiếu tên, số lượng và từng biểu tượng với kết quả máy chủ. Chuyển VI/EN và thử cỡ chữ 200%. Bấm **Đóng** hai lần liên tiếp, kiểm tra số dư và nhiệm vụ kế tiếp. Với biên nhận có nhiều dòng, kiểm tra cả các dòng trùng loại tài nguyên.
4. Khi bật cảnh quan, kiểm tra bướm ở bãi hoa. Bật giảm chuyển động để ẩn bướm và bỏ hiệu ứng biểu tượng thưởng. Tắt cảnh quan rồi bật lại, kiểm tra vị trí hoa và việc chạm chọn công trình.

**Kiểm tra bảng chi tiết và cảnh quan**

- Ở Nhà chính cấp 1, chọn Nông trại cấp 1 rồi bấm **Xem Nhà chính**. Kiểm tra camera và bảng thông tin cùng chuyển đến Nhà chính, số dư vẫn giữ nguyên. Sau khi nâng Nhà chính và đồng bộ, kiểm tra bảng Nông trại dự kiến 180 → 212 thức ăn/giờ, sức chứa 1.440 → 1.780, 264 vàng và 2 phút 30 giây. Thử **Hủy** ở bước xác nhận.
- Đổi VI/EN và tăng cỡ chữ lên 200%. Kiểm tra thứ tự các nhóm nhiệm vụ, kỳ nhận, số đã đạt và phần thưởng. Bấm nhận hai lần liên tiếp. Chỉ đúng kỳ đã chọn được gửi một lần. Đồng bộ rồi kiểm tra biên nhận và số dư.
- Trong **Cài đặt**, tắt rồi bật **Cảnh quan đảo trên máy này**. Kiểm tra lối đá, cây, hoa và khả năng chạm công trình. Vào **Xây** hoặc chọn chỗ nghỉ để xác nhận cảnh quan ẩn đi. Quay về đảo, kiểm tra cảnh quan xuất hiện lại khi đã đủ dữ liệu.
- Mở hồ sơ rồng và cho ăn. Khi rồng khỏe và chuyển động được bật, kiểm tra bong bóng ăn rồi vui sau khi nhận biên nhận. Lặp lại đồng bộ cùng biên nhận để kiểm tra phản ứng chỉ phát một lần. Khi nhiều cảnh báo cùng xuất hiện, ưu tiên sức khỏe rồi đến đói và kiệt sức.

**Theo dõi một mốc trên đảo**

1. Dùng VS1 mới hoặc đảo đã có `quest_progress: visible`. Ngay sau hướng dẫn, kiểm tra mốc cho ăn 50/100, mốc Nhà chính 1/2, thu gỗ 0/100 và quyền nhận mốc thu thức ăn đầu tiên. Chỉ mốc có quyền nhận mới tăng huy hiệu.
2. Chọn **Đi tới Rồng Mộc** từ mốc cho ăn rồi về đảo. Xem thẻ theo dõi cùng thanh tiến độ khi bật tiếng Việt, tiếng Anh và cỡ chữ 200%. Chạm thẻ hoặc biểu tượng cuộn giấy nếu hiện cạnh rồng. Kiểm tra chưa có giao dịch trước khi đích thân xác nhận. Sau khi cho ăn đủ, đồng bộ rồi chạm **Xem phần thưởng**. Chỉ nút **Nhận** mới gửi lệnh. Xem lịch sử, đổi tài khoản và kiểm tra thẻ cũ biến mất.
3. Với đảo chưa có Xưởng gỗ, đủ chi phí và đất trống, chọn mốc thu gỗ để mở bản xem trước. Thử các nút −/+ theo từng trục, **Tìm ô gần**, **Ô khác**, **Về ô cũ** rồi hủy. Không có việc mới hoặc thay đổi ví. Thử chuyển sang công việc đang xây và **Bỏ theo dõi**.
4. Với đảo cũ chỉ có mốc đã đạt, kiểm tra mục gợi ý không hiện số liệu giả. Thu hoạch trực tiếp trên bản đồ khi có rồng khỏe đang rảnh ở gần. Rồng chỉ phản ứng một lần sau xác nhận. Khi giảm chuyển động hoặc rồng đang ăn, hiệu ứng này phải nhường chỗ.

**Kiểm tra rồng hỗ trợ sản xuất trong Editor**

1. Sau hướng dẫn, mở **Rồng → Rồng Mộc → Giao việc cho rồng**. Chạm **Chọn** trên Nông trại hoặc bấm tên công trình trong danh sách. Với rồng thiếu niên, kiểm tra 3/5 sao và mức mẫu +22,5%. Nông trại cấp 1 vẫn hiện 180 thức ăn/giờ. Thử cả tiếng Anh, cỡ chữ 200% và hai trạng thái của cảnh quan.
2. Khi rồng rảnh, độ no từ 25%, năng lượng từ 20% và kho chưa đầy, bấm **Xem rồng làm thử**. Quan sát đường đi, động tác tại đích và đường về. Kiểm tra **Dừng xem thử**, Back, đổi bảng, kéo camera và tự thu phóng trong lúc xem. Bật giảm chuyển động để xem tư thế đứng tại đích trong ba giây. Khi máy chủ gửi trạng thái mới, chuyến đi phải dừng.
3. Chọn một Nông trại hoặc Xưởng gỗ trên đảo rồi mở cùng nút và chọn rồng. Với kho đầy, công trình đang nâng cấp, rồng đói hoặc thiếu năng lượng, kiểm tra thông báo phù hợp. **Chăm sóc rồng** chỉ mở hồ sơ. Xem thử không gửi lệnh, phát thưởng, ghi phân công hoặc thay đổi chỉ số.
4. Khi có tài nguyên, bấm riêng **Thu hoạch** hai lần liên tiếp. Đối chiếu một lệnh `building.collect` đúng công trình và kết quả thực tế từ máy chủ. Nếu có hai công trình cùng loại, kiểm tra vị trí và ID từng công trình. Bấm lại nút cũ sau khi đổi phiên hoặc đồng bộ không được gửi lệnh mới.
5. Chọn Rồng Mộc rồi chạm **Nhờ rồng thu** trên Nông trại có sẵn thức ăn. Bấm **Cổ vũ tăng tốc** rồi **Gọi về** trước khi thu. Kiểm tra đường đi, giỏ và nút biến mất, ví giữ nguyên.
6. Gửi lại qua **Công việc → Nhờ rồng thu hoạch**. Để rồng đến nơi, kiểm tra một lệnh thu hoạch và giỏ chỉ có thức ăn sau khi máy chủ xác nhận. Cổ vũ lúc về rồi chọn **Chăm sóc rồng**. Đối chiếu số dư, không tự cho ăn. Khi kho trống, về đảo và chờ lần đồng bộ sản lượng tiếp theo. Lặp lại với giảm chuyển động và kiểm tra ví chỉ tăng một lần.

**Kiểm tra chuyển động trên đảo**

- Bật chuyển động, thu ở nông trại rồi đồng bộ. Số cộng phải khớp biên nhận và chỉ bay về ô thức ăn một lần. Lặp lại khi bật giảm chuyển động, kiểm tra hộp thưởng. Nhận thưởng nhiệm vụ vẫn dùng hộp riêng.
- Nâng cấp một nông trại đang có sản lượng. Khi có đường đi, quan sát thợ di chuyển từ Nhà thợ xây rồi gõ búa. Thử kéo bản đồ, đổi mức thu phóng và chạm đồng hồ. Nút thu và đồng hồ cần tách nhau. Khi thiếu chỗ, mở **Công việc** để xem chi tiết.
- Khi có biên nhận đúng công việc, thanh thời gian đo từ lúc xác nhận đến hạn dự kiến. Đổi phiên để kiểm tra đồng hồ vẫn đếm khi có giờ máy chủ và thanh thời gian cũ biến mất. Kiểm tra trường hợp hết giờ nhưng chưa có dữ liệu hoàn thành.
- Quan sát rồng khỏe, rồng đói và rồng cần nghỉ khi có dữ liệu tương ứng. Thử hủy trước khi cho ăn, rồi xác nhận một lần và đồng bộ lại. Chỉ giao dịch thành công mới có động tác nhai. Bật giảm chuyển động giữa hoạt ảnh để kiểm tra tư thế tĩnh.

**Kiểm tra vị trí trên dữ liệu khởi đầu**

- Chọn Xưởng gỗ 3×3. Thử X = 0, Y = 0 tại Nhà thợ xây. Thử X = 14, Y = 0 ở mép phải. Cả hai lần, khung đỏ và lý do phải hiện, nút xem lại bị khóa. Bấm **Tìm ô gần** để chọn vị trí khác. Ví giữ nguyên cho tới khi xác nhận và máy chủ trả kết quả.
- Chọn rồng rảnh và bấm **Chọn chỗ nghỉ**. Thử cạnh Nhà chính rồi chạm một bãi cỏ trống và bấm **Đặt chỗ nghỉ**. Mở lại Play Mode với cùng tài khoản. Rồng phải về chỗ đã lưu nếu còn trống. Thử **Đổi chỗ nghỉ → Tự chọn gần Nhà chính**. Kiểm tra khi chỉ chạm rồi hủy thì vị trí cũ, XP và thức ăn giữ nguyên.
- Kiểm tra thanh sức chứa ở nông trại cấp 1 với lượng chờ thu trong lần đồng bộ cuối. Chi tiết phải ghi sản lượng cơ bản 180 mỗi giờ và sức chứa 1.440. Khi đã đầy, thẻ hiện **Đầy**. Đổi VI/EN rồi thử lại ở cỡ chữ lớn.

Sau tutorial, để mở đảo hoặc **Công việc** cho đến khi việc xây hoặc nâng cấp hết giờ. Game tự đọc lại một lần cho các việc cùng đến hạn. Cấp và công trình chỉ thay đổi theo dữ liệu máy chủ. Thử giữ hộp xác nhận hoặc nhập lượng thức ăn qua thời điểm này. Đóng bảng để tiếp tục đồng bộ, kiểm tra không có lệnh chi tài nguyên tự gửi. Nếu máy chủ vẫn trả cùng công việc, dùng **Đồng bộ** để kiểm tra lại. Việc ấp trứng vẫn theo bước tutorial.

Lối tắt thu hoạch hiển thị số lượng trong lần đọc gần nhất. Vẫn có thể thu từ trang chi tiết của công trình sản xuất vì máy chủ tính thêm sản lượng đến lúc thu. Nếu dữ liệu thiếu định nghĩa công trình hoặc báo giá, ghi rõ trạng thái bị khóa.

## 4. Mất phản hồi, khôi phục và ưu tiên giao diện

1. Thử Hủy/Back ở hộp xác nhận, đồng bộ rồi mở lại để kiểm giá và đối tượng mới. Nếu một lần đọc server về khi hộp cũ còn mở, xác nhận cũ phải bị từ chối cho tới khi xem lại. Suite `gameplay` chủ động tái hiện cả lần đọc mới và nút cũ được gọi trong cùng frame; không cần bấm xuyên hộp hoặc thay dữ liệu server để làm lại ca này bằng tay.
2. Khi mất kết nối, giao diện giữ trạng thái đã đọc và nói rõ đang chờ/không thể ghi. **Kết nối lại** và **Thử lại** dùng cơ chế đang có; không tạo một thao tác thay thế cho lệnh đang chờ.
3. Để tái hiện mất biên nhận sau commit, dùng probe **Thử mất biên nhận: chuẩn bị cho lần cho ăn kế tiếp** trong chẩn đoán, rồi quay về đảo và tự xác nhận lần ăn. Probe không mô phỏng mất mạng trước khi server nhận lệnh.
4. Dừng/mở lại Editor, chọn cùng descriptor, xác nhận đổi phiên nếu bị hỏi, đồng bộ rồi thử lại lệnh đã lưu. Ghi lại cùng request và một lần trừ thức ăn/XP bằng bằng chứng backend. Hình chụp ví một mình không chứng minh ledger đúng.
5. Mở hộp thưởng hoặc hộp thoát: chạm nút phải thao tác đúng hộp; chạm vùng che không được chọn công trình phía dưới. Back đóng lớp đang có quyền ưu tiên. Thử thách đổi phiên phải che mọi hộp đang chờ, và Back chỉ hủy bước xác nhận đổi phiên.
6. Kiểm VI/EN, chữ 100–200%, hai kích thước ngang 1920 × 1080 và 2400 × 1080. Ghi rõ viewport thực tế, UI scale, vùng an toàn; bảng dài phải cuộn được, chữ không chồng và nút không nhỏ hơn 48 × 48 dp.

Phạm vi cho ăn vẫn là lịch sử DRG_001 đã được backend hỗ trợ. Fixture hết enrollment hoặc lịch sử không được hỗ trợ phải giữ lỗi tương ứng. Không gia hạn timer, cấp thức ăn/XP hay thay tuổi để làm ca kiểm đạt.

## 5. Gửi bằng chứng

Gửi ZIP tự động cùng ghi chú ngắn của lượt HTTP: commit, `git status --short --branch`, thời điểm, viewport/UI scale, đã hoàn tất tutorial hay chưa, năm thao tác nào đạt/lỗi, các bước tái hiện và ảnh giao diện khi có lỗi. Dùng log đã loại credential theo quy trình bridge. Ghi riêng trường hợp bị chặn do fixture hết hạn, thiếu dữ liệu được công bố hoặc server từ chối hợp lệ.

Kết quả tự động, HTTP/DPAPI trên Windows, LQA bản xứ và kiểm thiết bị là các bằng chứng khác nhau. Không đổi trạng thái Android, runtime/production hoặc nội dung đang tắt từ kết quả của kịch bản này.
