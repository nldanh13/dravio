# Wings to Light — Mở rộng thị trường quốc tế, trợ năng và thông báo (INTERNATIONAL-MARKETS-V1)

> Mã client nêu dưới đây thuộc bản Unity đã lưu ở [nhánh `archive/unity-client`](https://github.com/nldanh13/wingstolight/tree/archive/unity-client/Client). Client Godot 4 chưa làm phần này ([ADR 0014](../../adr/0014-client-godot-4-standard.md)).

**Ngày:** 2026-12-21. **Trạng thái:** đề xuất kèm nền tảng code đã có test. Không mở locale mới, phase, IAP, LiveOps hay khu vực phát hành nào. Bổ trợ [L10N 1.0](../04-Business-LiveOps/LOCALIZATION-MULTILINGUAL.md), [S55](../06-UX-UI/screens/S55-settings.md), [UX07](../06-UX-UI/UX07-Accessibility-QA.md), D11.49 và D21.29. Khi mâu thuẫn, [CURRENT](../../CURRENT.md) thắng.

Tài liệu này xử lý mục 4 trong bản đặc tả vận hành của người dùng ngày 2026-12-21: trợ năng cho người mù màu, thông báo đẩy thông minh và bản địa hóa văn hóa cho các thị trường chi tiêu lớn của dòng 4X.

## 1. Những gì đã có trong code

| Phần | Nơi | Đã làm | Còn thiếu |
|---|---|---|---|
| Hồ sơ locale | `Core/Text/Locales.cs` | Đủ 18 locale của L10N §2 với tên tự gọi, chữ viết, chiều chữ, đợt, trạng thái. Chuẩn hóa tag hệ điều hành theo L10N §5 (es-MX → es-419, zh-TW → zh-Hant, không đồng nhất pt-PT với pt-BR). `Resolve` chỉ trả vi-VN, en-US, còn lại về en-US. | Gọi `Resolve` lúc mở app khi người chơi để "Theo máy". Hiện app vẫn mặc định tiếng Việt; đổi hành vi này cần chạy lại PlayMode trên máy có Unity. |
| Định dạng số | `Fmt.Number(…, LocaleProfile)` | Ký hiệu nhóm và thập phân, cỡ nhóm (hi-IN 12,34,567), chữ số bản địa (ar ١٬٢٣٤). Hàm cũ theo `Lang` cho kết quả y hệt trước. | Quyết định LQA: ar dùng chữ số Ả Rập–Ấn hay Latin ở vùng Vịnh. |
| Giá tiền thật | `Fmt.StorePrice` | Chỉ hiện chuỗi giá nền tảng đã bản địa hóa, bọc cô lập hai chiều. Không tự tính, không đổi tỷ giá, thiếu giá thì trả null để chặn nút mua. | Chưa có shop hay IAP thật (CURRENT §2, GCD1.10). |
| Văn bản hai chiều | `Core/Text/Bidi.cs` | Cô lập tên người chơi và mã, đổi cạnh logic Start/End sang trái/phải, quy định phần nào được lật khi RTL. | Renderer: chữ UI đang dùng font dựng sẵn của Unity, chưa tạo hình chữ Ả Rập. Cần TextMeshPro, font Ả Rập có license và bộ tạo hình trước khi bật ar. Lật bố cục trong `Ui` kit theo `Bidi.Mirrors`. |
| Biểu tượng nguyên tố | `Core/Procedural/ElementGlyphs.cs`, `SpriteFactory.ElementIcon`, `Ui.ElementGlyph` | 9 hình riêng: lửa, lá, núi, tia sét, giọt nước, bông tuyết, gió, mặt trời, trăng khuyết. Luôn hiện, không phụ thuộc công tắc mù màu. Đã gắn vào chip nguyên tố, ô đội hình và danh sách rồng ở PvE, cây phả hệ, hồ sơ rồng, màn lai, ô Sách rồng chưa có chân dung. | Thẻ rồng trong bộ sưu tập có chữ tên nguyên tố nhưng chưa có hình. Dải gợi ý phản ứng ở PvE vẫn tô hai màu, đã có tiêu đề chữ. Chấm đoàn bay NPC và người chơi trên bản đồ Vương quốc chỉ khác màu. |
| Viền lãnh thổ | `TerritoryStroke` | Của mình nét liền 3 dp, đồng minh nét liền 2 dp, trung lập chấm, đối địch nét đứt 10/6 dp. | Bản đồ thế giới S72 là phase sau. Renderer phải dùng luật này, không chỉ đổi màu liên minh. |
| Thông báo đẩy | `Domain/Presenters/PushPlanner.cs` | Xem §4. Hai công tắc cảnh báo khẩn mới trong Cài đặt → Thông báo. | Lớp gửi thật (Android/iOS local notification, push từ máy chủ Vương quốc) chưa có; nó chỉ cần đặt đúng các lần gửi do planner trả về. |

## 2. Thị trường mục tiêu

Bốn nhóm chi tiêu mạnh nhất của dòng 4X là Mỹ, Nhật Bản, Hàn Quốc và Trung Đông, thêm Đài Loan nếu làm zh-Hant. Trong L10N §2, ja-JP, ko-KR, zh-Hant ở đợt C, ar ở đợt D. **Đề xuất** đưa ja-JP, ko-KR, zh-Hant lên ngay sau đợt A, và ar chỉ sau khi renderer RTL đạt gate. Đổi thứ tự đợt là sửa L10N 1.0, tài liệu đang bị khóa trong freeze lock, nên cần một PR riêng được duyệt. PR này không đổi.

Dòng 4X ở các thị trường này thường kiếm tiền hoàn toàn bằng IAP. Wings to Light hiện là F2P, không IAP thật, không bán sức mạnh, không vật phẩm ngẫu nhiên trả tiền (CURRENT §2). Phần doanh thu dưới đây chỉ dùng khi cổng soft launch và mô hình kiếm tiền được duyệt riêng.

| Thị trường | Locale | Ưu tiên văn hóa | Rủi ro và luật vùng cần duyệt riêng |
|---|---|---|---|
| Mỹ | en-US | Bản tiếng Anh có giọng văn riêng, không dịch máy từ tiếng Việt. Sự kiện theo mùa phương Tây. | COPPA nếu có người chơi dưới 13 tuổi, luật quyền riêng tư cấp bang. |
| Nhật Bản | ja-JP | Cốt truyện nhân vật rõ nét, tiểu sử từng Rồng Chúa, lồng tiếng chuẩn, sự kiện Tết dương lịch và Golden Week. | Luật hiển thị tỷ lệ và cấm kompu gacha nếu sau này có vật phẩm ngẫu nhiên. |
| Hàn Quốc | ko-KR | Như Nhật, thêm Seollal (Tết âm lịch) và Chuseok. | Luật Game Industry Promotion Act bắt buộc công bố tỷ lệ vật phẩm ngẫu nhiên, phân loại tuổi GRAC. |
| Đài Loan | zh-Hant | Tết Nguyên Đán, Tết Trung thu. | Quy định công bố tỷ lệ, phân loại tuổi. |
| Trung Đông | ar | Bố cục phải sang trái, định dạng số và tiền tệ tách riêng, sự kiện Ramadan và Eid. Không dùng biểu tượng tôn giáo trong hình rồng hay vật phẩm. | Kiểm duyệt nội dung theo từng nước, chữ số, tên hiển thị trộn chữ Ả Rập và Latin. |

## 3. Bản địa hóa văn hóa

### 3.1 Trung Đông

1. Renderer: TextMeshPro, font Ả Rập có license nhúng, tạo hình chữ và bidi theo UAX #9. Đây là gate kỹ thuật, chưa tuyên bố hỗ trợ (L10N §7).
2. Bố cục: menu, tab, chevron điều hướng, thứ tự cột đọc lật theo `Bidi.Mirrors`. Bản đồ, cảnh 3D, thanh tiến trình trận, icon hướng gameplay và con số giữ nguyên.
3. Số và tiền: `LocaleProfile` quyết định ký hiệu và chữ số, không theo bộ chữ UI. Giá tiền thật luôn là chuỗi nền tảng qua `Fmt.StorePrice`.
4. Tên người chơi và tên rồng tự đặt luôn qua `Bidi.Isolate` khi chèn vào câu.
5. Lịch sự kiện: Ramadan và Eid theo lịch Hồi giáo, ngày lệch theo việc ngắm trăng ở từng nước. Đặt ngày từ nguồn chính thức mỗi năm, không tính sẵn trong code.

### 3.2 Đông Á

1. **Tiểu sử Rồng Chúa:** mỗi loài rồng cấp cao có một trang tiểu sử ngắn (nguồn gốc, tính cách, quan hệ với loài khác) trong Sách rồng, viết theo [LORE](../02-World-Art-Audio/LORE.md) và LORE_IDENTITY_V1. Khóa `dragon.<id>.bio`, cùng luật dịch và LQA như các khóa catalog. Trang tiểu sử chỉ là nội dung, không đổi chỉ số hay điều kiện mở.
2. **Lồng tiếng:** D22.45 cho phép gói giọng bản địa là gói tùy chọn tải thêm, chữ vẫn đủ nghĩa khi không có giọng. Alpha không lồng tiếng dài. Đề xuất ưu tiên câu thoại ngắn của rồng và thủ lĩnh bằng tiếng Nhật và Hàn, thu với diễn viên bản xứ có hợp đồng quyền sử dụng rõ ràng. Không dùng giọng tạo bằng AI mô phỏng người thật.
3. **Sự kiện theo dịp lễ:** cùng một khung sự kiện, chỉ đổi chủ đề trang trí và lời dẫn. Không cấp sức mạnh hay tài nguyên khác nhau giữa các vùng, vì người chơi nhiều vùng có thể chung một Vương quốc. LiveOps lớn là P4 và đang tắt.

| Dịp | Vùng | Cách xác định ngày |
|---|---|---|
| Tết Nguyên Đán / Seollal | VN, KR, TW, cộng đồng Hoa | Âm lịch, lấy từ lịch chính thức của từng nước mỗi năm |
| Golden Week | JP | Ngày cố định 29/4 đến 5/5 |
| Chuseok / Trung thu | KR, TW, VN | Rằm tháng Tám âm lịch, Hàn Quốc nghỉ ba ngày |
| Ramadan, Eid al-Fitr, Eid al-Adha | MENA | Lịch Hồi giáo, công bố theo việc ngắm trăng |
| Halloween, Lễ Tạ ơn, Giáng sinh | US | Ngày cố định hoặc theo quy tắc lịch |

## 4. Thông báo đẩy thông minh

Bắn thông báo cho mọi việc nhỏ khiến người chơi tắt hết thông báo hoặc gỡ game. `PushPlanner` là hàm thuần dùng chung cho thông báo cục bộ và push từ máy chủ:

1. **Giờ yên tĩnh** 22:00–08:00 theo múi giờ thiết bị, tính cả giờ mùa hè. Giữ khung đã chốt ở D11.49 và S55, khớp mục đích "khoảng 23h đến 7h" của đặc tả. Tin thường rơi vào giờ yên tĩnh dời tới 08:00.
2. **Gom nhóm:** tin thường trong cùng cửa sổ 30 phút thành một lần gửi, gửi lúc việc muộn nhất trong nhóm xảy ra, nên không báo trước khi việc xong. Cả đêm chỉ có một thông báo sáng.
3. **Kinh tế** tối đa một lần mỗi ngày địa phương (D11.49). Các lần đầy kho sau trong ngày không gửi, người chơi thấy ở thẻ tin khi đăng nhập.
4. **Cảnh báo khẩn:** chỉ "Đảo của bạn đang bị tấn công" và "Liên minh vừa phát động tập kết" được gửi trong giờ yên tĩnh. Cả hai mặc định tắt, người chơi phải tự bật trong Cài đặt. Cùng loại trong 10 phút gộp một lần để không dội chuông khi bị đánh liên tục.
5. Tắt công tắc tổng thì không gửi gì. Mỗi việc có id riêng để không gửi lặp khi đặt lịch lại hay đổi ngôn ngữ (L10N L14).

Thông báo tấn công và tập kết chỉ có nghĩa khi Vương quốc (P3) được mở. Công tắc có sẵn để lớp gửi dùng đúng luật ngay khi gate mở.

## 5. Trợ năng cho người mù màu

Khoảng 8% nam giới, tệp người chơi lớn nhất của dòng 4X, khó phân biệt đỏ và xanh lá. Luật bắt buộc từ giai đoạn greybox: **không thông tin nào chỉ dựa vào màu**.

- Nguyên tố luôn có hình riêng (§1). Hỏa, Mộc, Phong vốn đỏ và hai sắc xanh nay khác nhau bằng hình lửa, lá và gió.
- Lãnh thổ ta và địch khác nhau bằng kiểu nét (§1), không chỉ màu liên minh.
- Hợp lệ hay không hợp lệ có biểu tượng và chữ, thắng hay thua có chữ (UX07 §1.4).
- Công tắc **Chế độ mù màu** giữ vai trò tăng cường (hoa văn trên thanh, ký hiệu ✓/✕ to hơn). Hình nguyên tố không chờ công tắc này.

## 6. Kiểm thử

`Tests/EditMode/InternationalTests.cs` và `PushPlannerTests.cs` chạy cả trong Unity EditMode lẫn `dotnet test Client/DotnetTests`. Các ca chính: 22 tag hệ điều hành, chỉ vi/en được phát hành, số theo de-DE, fr-FR, hi-IN, ar, giá nền tảng không bị tính lại, bidi và lật bố cục, 9 hình nguyên tố khác nhau và nằm trong lưới, nét viền lãnh thổ, giờ yên tĩnh qua nửa đêm và qua ngày đổi giờ mùa hè, gom tin, giới hạn kinh tế, cảnh báo khẩn cần tự bật.

Chưa kiểm trên thiết bị thật: hình nguyên tố trên màn Unity, chữ Ả Rập, font CJK, quyền thông báo Android 13+ và iOS. CI không phải bằng chứng runtime.
