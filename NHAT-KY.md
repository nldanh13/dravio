# Wings to Light · Nhật ký phát triển

## Đang ở đâu?

**23/12/2026 · Client chuyển sang Godot 4 Standard.** Mở và chạy theo [hướng dẫn client](Client/README.md).

| Muốn làm gì | Bắt đầu từ đâu |
|---|---|
| Chơi trên máy tính với máy chủ thật | `node Client/tools/play-local.mjs`, thêm `--new` để tạo đảo mới |
| Kiểm client | `node Client/tools/check-live.mjs`, thêm `--ui <thư mục>` để chơi bằng cú chạm và chụp ảnh |
| Vận hành vương quốc kín | [Hướng dẫn máy chủ Realm](Backend/Realm/OPERATIONS.md). Client Godot chưa có chế độ này. |
| Tiếp tục phát triển | Chuyển các màn còn thiếu trong [Client/README](Client/README.md), rồi thử APK trên máy thật |

**Giới hạn hiện tại.** Đảo cá nhân P1, Học viện, thám hiểm quần đảo và bão đảo (P2). APK Android chỉ mới chạy trong CI, chưa thử trên điện thoại thật. Chưa triển khai dịch vụ Internet. Hồ sơ đảo do máy chủ lưu nên bản lưu v4 vẫn cần máy chủ mới để mở.

## 26/12/2026 · Rồng thở và bước bằng cả đùi, vai

- Ngực và bụng phồng xẹp theo hơi thở, khớp với từng động tác: ngủ thở sâu, thủ thế nín hơi, hít căng ngực rồi mới phun. Là một phép đẩy da trong shader, không thêm khớp.
- Đùi và vai của 24 loài có chân trước đây dính vào thân nên chỉ cẳng chân động đậy. Nay cả chân đi từ hông (`tools/art/free_legs.py`).
- Cánh phải DRG_009, cánh và đuôi DRG_021 theo đúng xương của mình (`tools/art/seat_wings.py`). Bàn chân họ chim không còn bị kéo thành mảng khi đi, ngồi. Mí mắt DRG_001 lúc nhắm hết bị đen.

## 26/12/2026 · Rồng há được miệng, vểnh được tai

- Cả 30 loài có hàm mở được, bên trong có khoang miệng và lưỡi. Rồng há miệng khi gầm, phun hơi, cắn, ăn, ngáp, và thở hé khi mệt.
- Tai, vây má và mào có khớp riêng: vểnh khi nghe ngóng, cụp khi sợ hoặc thủ thế, thỉnh thoảng giật một bên, và rung trễ theo đầu.
- Cánh gập ở khuỷu như quạt xếp, chót cánh trễ và cong khi vỗ. Đuôi quét rộng hơn, sóng chạy từ gốc ra chót.
- Chưa đo trên điện thoại thật.

## 26/12/2026 · Rồng thêm khớp, rồng không chân trườn và bay như rắn

- Thêm khớp eo, cổ, cổ chân và đuôi. Gối, khuỷu gập đúng chiều như thú bốn chân, chim gập cổ chân ra sau. Kiểm thử canh chiều gập này.
- Rồng không chân trườn theo đường uốn của thân, cuộn người và gập cổ chữ S khi thủ, phóng đầu ra khi mổ. Đi xa thì bay lượn, rồng con và rồng mệt vẫn trườn.
- Rồng rảnh lúc đứng, lúc ngồi, lúc nằm ườn, lúc nhấp nhổm, tùy tính cách. Trước đây phần lớn chỉ có một dáng đứng.
- Rồng có cánh khép cánh ôm hai bên sườn khi nghỉ và đi, chỉ giang ra khi mừng, đánh, dọa. Lưng cong theo khi rẽ, mắt liếc tới trước rồi đầu mới quay theo.
- Trong trận, cả sáu họ đứng thế thủ thay cho dáng nghỉ trên đảo.
- Một con lấy đà thì cả đội ngoái đầu nhìn theo. Khi phun hơi, đầu rồng giữ hướng về phía địch.
- Chưa đo trên điện thoại thật. Cách dựng lại: [Nhập rồng 3D](Docs/NHAP-RONG-3D.md).

## 26/12/2026 · Bấm vào rồng hiện nút gợi ý chơi cùng

- Chạm một con rồng thì trên đầu nó hiện các nút: Vuốt ve, Trổ tài (phà hơi theo hệ), Trêu bạn (chọc con khác hệ ở gần) và Tắm biển (chạy ra biển bơi rồi vào rũ khô). Thẻ nhanh ở dưới giữ nguyên.
- Chỉ hiện trò con rồng làm được ngay lúc đó. Rồng đang ngủ, đang làm việc hoặc khi bật Giảm chuyển động thì còn Vuốt ve. Con rồng đứng lại chờ trong lúc bạn chọn.
- Chỉ để vui, không đổi chỉ số và không gửi gì lên máy chủ. Mã ở `Client/scripts/ui/dragon_menu.gd`, bài kiểm ở `test_dragon_menu.gd`.

## 26/12/2026 · Hiệu ứng chọc phá trên đảo cùng một chất với trong trận

- Rồng phun nhau trên đảo giờ dùng đúng luồng hơi trong trận: hẹp ở miệng, dừng ở con bị trúng, mỗi hệ một dáng. Chỉnh màu trong `EFFECTS.bat` thì trên đảo đổi theo.
- Khói, hơi nước, bụi và hơi thở là cục đất sét gọn cạnh có mặt sáng mặt tối, mòn dần rồi hết, không còn đám mờ (`Client/shaders/fx/puff.gdshader`).
- Mã: `Client/scripts/world/prank_stream.gd`, `prank_fx.gd`. Chưa thử trên điện thoại thật.

## 26/12/2026 · Phòng thử hiệu ứng

- Bấm đúp `EFFECTS.bat` để mở: chọn rồng, chọn chiêu, kéo thanh chỉnh màu, cỡ, độ bung, tốc độ, viền và thấy ngay, bấm Lưu là vào game. Xem chậm được tới 0,1×.
- Bảy núm chỉnh mới cho mỗi nguyên tố nằm trong `Client/data/battle_fx.json`, không phải sửa code. Bảng "muốn đổi gì thì sửa ở đâu" nằm trong `Client/scripts/world/fx/README.md`.
- Hồi máu, khiên, dải chuyền máu, tia sét, chớp trúng đòn, lốc xoáy và vệt dưới đất cũng chuyển sang mảng phẳng cạnh gọn. Hồi máu không còn cột trắng che kín rồng.

## 26/12/2026 · Ném bóng cho rồng nhặt

- Thêm nút Ném bóng trên đầu con rồng vừa chạm. Bóng bay vòng cung rồi nảy hai cái, rồng dõi theo, chạy tới cúi ngậm, mang về chỗ cũ, nhả ra và mừng.
- Bị vướng nhà cửa thì ném gần hơn, bị quây kín thì không hiện nút. Nhấc rồng lên giữa chừng thì bóng biến mất. Chỉ để vui, không gửi gì lên máy chủ.
- Mã ở `Client/scripts/world/play_ball.gd` và `dragon_pranks.gd`, bài kiểm ở `test_dragon_menu.gd`.
- Sửa lỗi: rồng đang bị chọc mà tới lúc lai trứng thì không về tổ gặp bạn. Giờ trò chọc dừng lại, rồng đi về tổ ngay; con đang trên đường về tổ thì không bị rủ chơi.
- Sửa lỗi: một con rồng rời đảo giữa lúc đang bị chọc thì trò dừng hẳn, không còn báo lỗi script.

## 26/12/2026 · Rồng chọc phá nhau

- Lúc rảnh, một con rồng hiếu động lén tới gần con khác hệ rồi bày trò. Mỗi lúc chỉ một trò, cách nhau 22 đến 45 giây, và chỉ khi bạn đang nhìn thấy nó.
- Rồng lửa thích đốt rồng mộc nhất. Con bị cháy chạy tới rồng nước ở gần nhờ phun, không có thì lao ra biển nhảy xuống, rồi bơi vào rũ khô mình.
- Đốt trúng rồng nước thì chỉ bốc hơi, và bị phun trả ướt người. Các hệ khác: nước phun ướt, băng đóng cục, sấm giật run người, gió thổi xoay vòng, đất hất tung, bóng tối hù cho chạy, ánh sáng làm chói mắt, mộc rắc lá. Bị chọc xong thường vồ trả.
- Thả một con rồng xuống cạnh con khác hệ thì nó bày trò ngay.
- Chỉ để vui, không đổi chỉ số và không gửi gì lên máy chủ. Tắt khi bật Giảm chuyển động.
- Mã ở `Client/scripts/world/dragon_pranks.gd`, `burning.gd`, `prank_fx.gd`, bài kiểm ở `test_dragon_pranks.gd`.

## 26/12/2026 · Nắm rồng thả xuống biển

- Giữ ngón tay nửa giây lên một con rồng là nhấc được nó, kéo đi thì nó đung đưa và quẫy chân. Thả trên đất thì nó đứng xuống chỗ trống gần nhất.
- Thả ngoài biển thì nó rơi tõm, ngoi lên, bơi vào bờ, chạy lên bãi cát, rũ khô mình rồi chạy vào đảo làm tiếp việc cũ. Có tiếng nước và tiếng rũ mình. Rồng họ thủy bơi nhanh hơn.
- Chỉ để vui, không đổi chỉ số và không gửi gì lên máy chủ. Rồng đang nằm trong kén tiến hóa thì không nhấc được. Bật Giảm chuyển động thì rồng hiện thẳng trên bờ.
- Mã ở `Client/scripts/world/dragon_dip.gd` và `water_fx.gd`, bài kiểm ở `test_dragon_dip.gd`.

## 26/12/2026 · Rồng chuyển động có hồn hơn

- Viết lại dáng đứng, đi, ăn, mừng, ra đòn, trúng đòn, ngủ và gục của cả sáu họ. Thêm hít hơi rồi phun cho đòn tầm xa, gầm mở trận, giũ nước, bơi và treo mình khi bị nhấc.
- Bàn chân đứng yên trên đất khi bước, không còn trượt. Khi ngủ, rồng co chân nằm sát đất. Đầu, đuôi, cánh hết chìm sâu xuống đất.
- Rồng nhìn theo bạn, theo bạn mình và theo con đầu đàn, đuôi và cánh đung đưa trễ theo thân. Muốn đi hướng ngược lại thì xoay người trước rồi mới bước.
- Chỉ mười con gần nhất có phần nhìn theo và đung đưa. Tắt khi chọn chất lượng thấp hoặc giảm chuyển động. Cách dựng lại: [Nhập rồng 3D](Docs/NHAP-RONG-3D.md).

## 26/12/2026 · Hiệu ứng trận cùng chất đất sét với rồng

- Hơi thở, cú nổ, đạn bay, cào, quật, gầm, sóng đất đều là mảng màu phẳng, cạnh gọn, viền sẫm mỏng như rồng và sân. Không còn khói mềm viền mờ; hết chiêu thì teo và đứt mảng.
- Mỗi nguyên tố một dáng: lưỡi lửa, phiến băng, dải nước có bọt trắng, đốm mực, tia sét, tảng đá, dải lá, dải gió, chùm sáng. Tàn lửa, mảnh băng, lá... bay dọc luồng.
- Luồng hẹp ở miệng, có vòng nén bật ra rồi mới bung, dừng ngay ở ô bị đánh. Luồng, cú nổ, đá và băng nằm sau lưng địch nên luôn thấy dáng địch.
- Rồng giữ thế phun tới khi hết luồng, địch bị ép lùi và run suốt lúc đó. Đập đất và quét cánh chạy từng nấc từ chân rồng tới từng mục tiêu.
- Lúc ra chiêu sân tối nhẹ, ánh màu nguyên tố hắt xuống đất. Tắt khi bật Giảm chuyển động.

## 26/12/2026 · Hơi thở của rồng

- Trong trận, chiêu hơi thở phun ra từ đúng miệng rồng và bám theo đầu, thay cho vệt nằm bẹt dưới đất. Lửa và khói cuộn, nước và gió kéo thành sợi. Tiếng gầm, quét cánh và quật đuôi có hình riêng, không còn mượn hình hơi thở.
- Lúc ra chiêu, ánh nguyên tố chạy từ đuôi dọc thân lên miệng rồi tắt. Trúng đòn thì viền thân lóe theo màu đòn thay cho lớp trắng đục, và rồng núi lửa, rồng sét, rồng vực sâu không còn mất ánh sáng trên da sau cú trúng đầu tiên.
- Đạn bay của chín nguyên tố có chín hình: cầu lửa, lá xoay, tảng đá, tia sét, khối nước, mũi băng, lưỡi gió, ngôi sao, cầu tối. Hạt bật ra khỏi miệng lúc phóng và rơi lại dọc đường bay.
- Trúng địch thì hạt văng xuôi theo đòn. Mộc mọc dây leo, Thổ bắn đá, Băng dựng tinh thể, Thủy dựng vành nước; trước đây bốn loại này gần như chung một hình gai. Hình ở rìa sân nằm đúng trên mục tiêu.
- Tại chỗ địch còn lại vệt cháy, vũng nước, sương giá, rêu cỏ, đất nứt... trong khoảng hai giây, và ánh nguyên tố vương trên thân rồi nhạt dần.
- Trên đảo và trong hồ sơ, rồng thở ra hơi theo nguyên tố khi ngủ, ngáp, vươn vai và mừng rỡ: đốm lửa, bọt nước, hơi lạnh, lá, tia chớp nhỏ. Rồng lớn bước đi tung chút bụi. Chỉ vài con gần tâm nhìn, tắt khi bật Giảm chuyển động.

## 26/12/2026 · Bốn chỗ khó hiểu trên điện thoại

- Thẻ màn PvE báo trước khi cả đàn còn là rồng non, kèm giờ con lớn sớm nhất, thay vì để vào chuẩn bị rồi mới bị chặn.
- Dòng nâng cấp tính sản lượng bằng số nguyên nên khớp số trên thanh (115/giờ, trước đây ghi 114).
- Thẻ Nhà chính ghi "Mở khóa ở cấp 4: Màn PvE 6…" để không bị hiểu là phải thắng màn 6. Không đổi điều kiện nâng cấp.
- Màn đăng nhập: ô địa chỉ trống thì nhắc nhập địa chỉ. Khi báo lỗi, chữ đã nhập được giữ lại.

## 26/12/2026 · Rồng hết méo, mắt có hồn

- Sừng, tai và đuôi của 28 loài trước đây gắn nhầm vào ngực, cánh hoặc chân, nên cúi đầu là bị kéo dài. Nay chúng đi theo đúng đầu và đuôi (`tools/art/mend_weights.py`). Tên xương và dáng gốc giữ nguyên.
- Nhìn từ xa, rồng không còn dẹt và nhòe như tranh bị kéo. Bản ít chi tiết cũ lấy nhầm chỗ trên ảnh màu; nay Godot rút lại từ bản đầy đủ (`MADE_ERRORS` trong `dragon_import.gd`).
- Hết vết màu bụng dính trên khuỷu chân DRG_002, 003, 010 và vệt sét hồng của DRG_008 (`tools/art/clean_stains.py`).
- Mắt của 29 loài vẽ lại sắc nét, mỗi loài một màu và một kiểu con ngươi. Rồng biết liếc: đặt `DragonModel.gaze`. DRG_016 và DRG_017 nay có mí mắt.
- Vảy, sừng và chân có bóng ở kẽ, sáng ở gờ (`tools/art/deepen_skin.py`). Cả 30 loài dùng chung cách tô màu vẽ tay, trước đây chỉ sáu loài (Duy Anh duyệt mở trước khi thử trên điện thoại).

## 26/12/2026 · Bỏ tên cũ khỏi mã nguồn

- Namespace thành `WingsToLight`, biến môi trường thành `WINGS_*`, bảng và khóa máy chủ thành `wings_*`, skin thành `wings_v2`, gói Android thành `com.wingstolight.game`. Không đổi luật chơi hay số liệu.
- Android coi đây là ứng dụng mới: gỡ bản cũ rồi chạy `play-android.mjs --new`. Đảo chơi thử trên máy tính giữ nguyên.
- Trên máy tính, lần mở đầu tiên game tự chuyển cài đặt và lệnh chưa gửi sang thư mục mới.
- Sau khi cập nhật phải dựng lại máy chủ: `dotnet build -c Release Backend/IslandServer`. Secret ký thử đổi thành `WINGS_TRIAL_KEYSTORE`.

## 26/12/2026 · Lời báo và nút việc kế tiếp đọc được trọn

- Thẻ quà và dòng báo ở mép trên thay phiên nhau, không còn đè lên nhau lúc nhận thưởng nhiệm vụ. Câu báo lỗi khi vừa chạm thì hiện ngay.
- Nút việc kế tiếp trên đảo ghi trọn việc phải làm, dài thì xuống hai dòng. Bước thứ mấy của Hành trình xem trong màn Nhiệm vụ.
- Máy khựng một nhịp đúng lúc chạm thì cú chạm vẫn được nhận. Trước đây game tưởng là nhấn giữ nên bỏ qua, có lúc làm phần hướng dẫn đứng lại.

## 26/12/2026 · Bản đồ quần đảo thoáng hơn

- Nhìn **Toàn vùng**, mặt biển phủ kín khung, không còn hai dải màu trơn ở trên và dưới. Tên vùng cuối cách xa mép khung.
- La bàn và thước đo vẽ thẳng lên biển thay cho tấm nền nâu nên che ít đảo hơn. Bản đồ nhỏ bo góc như các thẻ khác.

## 26/12/2026 · Nhân vật trong trận nằm gọn trong ô

- Ô sân rộng hơn (`BattleReplay.CELL` 2,2 × 2,1 m). Mỗi con được thu theo thân thật, tính cả cánh và đuôi, rồi đặt vào giữa ô (`BattleActor._settle`). Có test cho mọi loài rồng ở ba độ tuổi và mọi quái.
- Đội ba con trở lên: con giữa hàng trước đứng sát vạch giữa sân, các con khác lùi ra sau nên không che nhau.
- Đá lát nhỏ lại, chín phiến một ô. Chỉ đổi hình, không đổi kết quả trận.

## 26/12/2026 · Cua, nhện và Nhà liên minh dùng model của Duy Anh

- Cua (ENM_004) và nhện (ENM_008) thay hai hình nặn cuối cùng, nên cả 25 quái đều là model của Duy Anh. Đoạn code nặn quái đã bỏ.
- Nhà liên minh (BLD_017) có hình riêng với mái ngói tím, bàn ghế đá và lá cờ vàng, thay cho hình kho dùng tạm. Ảnh trong menu cũng mới.

## 26/12/2026 · Bóng dưới chân trên sân đấu

- Mọi rồng và quái trên sân đấu đều có vệt bóng mờ dưới chân, không còn trông như lơ lửng. Trước đây chỉ sáu loài rồng có. Vệt bóng đi theo khi lao tới, thu nhỏ khi nhảy và biến mất cùng quái bị hạ. Cả sân chỉ tốn một lượt vẽ.

## 26/12/2026 · Bộ trang trí Sương và vật cảnh sân đấu dùng model của Duy Anh

- Sáu món Sương (DEC_025 đến DEC_030) thay hình dựng từ khối, nên cả 30 món trang trí đều là model của Duy Anh. Đoạn code dựng tạm đã bỏ.
- Năm sân đấu PvE mỗi nơi có vật cảnh riêng ở hai bên: gốc cây rêu, đá san hô, tinh thể hang, vách đá có thông và cột đổ. Nền cát, lưới ô và cọ giữ như cũ.

## 26/12/2026 · Đủ 30 loài rồng và thêm 8 quái dùng model của Duy Anh

- Rồng Tinh Vân (018), Nguyệt (019), Hắc Xà (020) và Tuyết (022) thay cho hình dựng tạm, nên cả 30 loài đều là model của Duy Anh. Ba Xà long được dựng thẳng, nay uốn theo dáng cuộn chung của họ và dùng lại toàn bộ động tác cũ.
- Tám quái PvE: bọ giáp, sói, dơi, rắn, cú, thằn lằn giáp, người đá, linh hồn (ENM_001, 002, 003, 005, 006, 009, 013, 016). Dơi và linh hồn lơ lửng trên mặt đất. Chỉ còn cua (ENM_004) và nhện (ENM_008) là hình nặn.

## 26/12/2026 · Vắng mặt không còn mất phần

- Việc xây hoặc lai xong hôm trước, lúc vắng mặt, giờ được tính vào nhiệm vụ ngày và tuần của đúng hôm đó. Trước đây mở lại vào hôm sau thì mất phần thưởng.
- Rồng về đảo từ thám hiểm, Lõi Đảo hay ổ lai trong lúc vắng mặt tự vào chỗ làm đang trống, và tới lượt trong hàng chờ tiến hóa, thay vì đợi người chơi mở lại.
- Công trình lên cấp rồi một nghiên cứu xong trong cùng lần vắng: phần thêm từ nghiên cứu và chuyên môn không còn bị hụt ở quãng giữa.
- `LateFuzzTests` thêm bài so hai bản của cùng một đảo: một bản được mở xem liên tục, một bản vắng hẳn, kết quả phải như nhau. Hẹn giờ mới tự chạy trên máy chủ thì thêm mốc vào `IslandSession.NextStart`, quên là bài này báo.

## 26/12/2026 · Cư dân trên đảo dùng model của Duy Anh

- Hai thủ lĩnh, thợ xây, Bà Mây, Cả Đẽo, Thầy Lục và Ngàn thay cho hình dựng từ khối, giữ đủ các động tác cũ. Bà Mây cầm đèn đò, Thầy Lục ôm cuộn sổ, Ngàn chống gậy.
- Trang phục Tết, Halloween và Giáng sinh nhuộm lại chính quần áo và mũ của thủ lĩnh, không gắn thêm khối. Khăn Xuân và Khăn Len quàng vừa cổ.

## 26/12/2026 · Trang trí, đồ ngày lễ và 15 quái dùng model của Duy Anh

- 24 món trang trí của bốn bộ Mộc, Sông, Núi, Gió thay cho hình dựng từ khối. Ảnh trong cửa hàng chụp từ chính model nên đổi theo. Bộ Sương (DEC_025 đến DEC_030) chưa có model, vẫn dùng hình dựng tạm.
- Sáu món ngày lễ ở góc Nhà chính và cây đổ hoang trên đảo.
- 15 kẻ địch PvE: ENM_007, 010, 011, 012, 014, 015, 017 đến 025. Mười loài còn lại vẫn là hình nặn.

## 26/12/2026 · Rồng chớp mắt đúng chỗ, đúng màu da

- Mí mắt của 23 loài được đặt lại sát da, trùng con mắt đã vẽ và lấy màu da quanh mắt (`tools/art/fit_lids.py`). Trước đó lúc nhắm mắt hiện hai lỗ đen, có loài chỉ khép một bên.
- Mí lúc mở mắt thu hẳn vào trong đầu, nên hết mảng tối trên sống mũi DRG_028 và cạnh mắt DRG_029.

## 26/12/2026 · Hiệu ứng rồng nhẹ nhàng, nhẹ máy

- Vân sét DRG_008, dung nham DRG_013 và đốm sáng DRG_030 sáng lên rồi dịu xuống chậm. Con non sáng yếu, trưởng thành rõ hơn. Mức đồ họa thấp thì bỏ lớp này.
- Lửa đuôi DRG_006 nhỏ và dịu, viền mềm, một tấm phẳng với một ảnh nhiễu nhỏ dùng chung.
- Bật Giảm chuyển động thì tất cả đứng yên.

## 26/12/2026 · Rồng lớn dần rõ hơn, rồng lửa có lửa cháy thật ở đuôi

- Cánh, sừng và vật ở chót đuôi (nấm, tia sét, vây, chùy) nhỏ lúc còn non rồi to dần theo ba tuổi, đủ 30 loài. Tính vào xương nên không thêm model nào.
- Khối lửa dính liền đuôi của DRG_006 đã được cắt khỏi model (`tools/art/cut_flame.py`), thay bằng lửa động: con non chưa có, con đang lớn có lửa nhỏ, trưởng thành lửa to hơn. Bật Giảm chuyển động thì lửa đứng yên.

## 26/12/2026 · Bản đồ PvE là bức tranh quần đảo, sân đấu là bãi biển

- Bản đồ ải dùng chính bức tranh quần đảo của chủ dự án (`map.pve.jpg`). Hai mươi ải nằm đúng trên hai mươi bệ đá trong tranh, năm trùm ở năm sân lớn. Tranh to hơn cửa sổ thì kéo để xem.
- Thẻ của ải đang chọn nổi ở phía đối diện ải đó. Mũi tên trên thẻ, hoặc một chạm ra biển, cất thẻ đi để xem cả bản đồ.
- Sân đấu 3D là bãi biển: sóng và bọt phía sau, ô cát viền nét đứt, đá lát phủ rêu, cọ, hàng rào, san hô. Năm vùng khác nhau ở màu cát và vật hai bên. Cả khung cảnh chỉ tốn hai lượt vẽ.
- Mỗi con đứng đúng giữa một ô (`BattleReplay.CELL`), ô đó viền xanh cho đội mình, viền đỏ cho địch.
- Rồng trong trận nhỏ đi khoảng một phần tư, quái nhỏ đi một chút, camera lùi ra. Chỉ đổi hình, không đổi chỉ số hay kết quả trận.
- Đổi tranh thì sửa tọa độ các bệ ở `StageMap.SPOTS`.

## 26/12/2026 · Hàng chờ xây không mất giờ, báo khi nào bắt đầu

- Sửa ở máy chủ: xếp hàng nâng Nhà chính trong lúc chăm sóc Lõi Đảo rồi thoát game thì thợ đứng không cho tới khi mở lại. Giờ việc bắt đầu đúng lúc chăm sóc xong, kể cả lúc vắng mặt.
- Màn Hàng chờ xây ghi mỗi việc còn khoảng bao lâu nữa có thợ nhận, tính theo thợ đang bận, mở đất, chăm Lõi Đảo và thứ tự các cấp. Việc chờ một công trình đang tạm dừng thì ghi rõ như vậy.
- Cùng màn: tên dài không còn mất số cấp ở cuối, nút không bị kéo cao khi chữ to.
- `BuildRules.queue_starts` theo đúng cách chia việc của `BuildQueue.Advance`: sửa bên này thì sửa cả bên kia.

## 26/12/2026 · Học viện không còn co nhỏ khi chữ to

- Ở chữ 130%, dòng giải thích thời gian nhanh hơn nhờ đâu đẩy cả màn Học viện thu còn 82%. Nay dòng đó nằm trong phần chi tiết cuộn được, cạnh nút chỉ còn thời gian.

## 26/12/2026 · Màn xếp đội PvE không còn co nhỏ khi có câu báo lỗi dài

- Ở chữ từ 115%, câu báo lỗi chen giữa hàng nút xuống tới bảy tám dòng nên cả cửa sổ bị thu, có lúc còn 76%, và không nở lại. Nay câu đó đứng riêng một hàng phía trên.

## 26/12/2026 · Giao diện gọn hơn, bản đồ có biển và bờ cát

- Hồ sơ rồng: cảnh rồng cao hết cột trái, bên phải một thẻ chỉ còn thanh XP, ba nhu cầu, bốn chỉ số và ba kỹ năng bằng ký hiệu và số. Tên chỉ số, chí mạng, kháng và nguồn chỉ số hiện khi chạm. Rồng chưa lớn thì có hàng ba tuổi kèm giờ còn lại. Con số đáng lo mới nói thành lời.
- Bản đồ PvE thành quần đảo: mỗi vùng cảnh một đảo với mốc riêng sau ải trùm, cầu gỗ nối các đảo. Bản đồ thám hiểm dùng cùng loại biển.
- `shaders/isles.gdshader` vẽ nước sâu, nước nông, bọt sóng, cát ướt và cát khô theo khoảng cách tới đường đi. `IsleChart` dựng một lần thành ảnh nên không tốn GPU mỗi khung hình.
- Trận: một nút đổi tốc độ thay ba nút, dấu nguyên tố ở đầu thanh máu. Bỏ câu mục tiêu lặp ở màn xếp đội, dòng thành thạo ở kết quả, chữ "Thợ" và "Độ no" cạnh ký hiệu.
- Đảo 3D ở màn chính không đổi, phần đó thuộc PR 392. Chỉ đổi cách trình bày: không đổi luật chơi, API hay GameData.

## 26/12/2026 · Rồng đổi được nhánh tiến hóa và mở thêm lượt, tắt sẵn trên máy chủ thật

- Rồng đã tiến hóa đổi được sang nhánh kia cùng bậc: nửa giá tài nguyên của bậc đó, 12 giờ, dùng 1 lượt, 7 ngày sau mới đổi lại được. Bậc ba không lấy Vảy cổ vì một món không chia đôi được. Chỉ số tính lại theo nhánh mới; cấp, EXP, kỹ năng và trần cấp giữ nguyên.
- Mỗi rồng có 3 lượt cả đời, thêm được tối đa 3 lượt, mỗi lượt 1 Tinh hoa tiến hóa. Chưa có mua lượt bằng kim cương và chưa có hoàn nguyên.
- Đổi nhánh không xếp hàng chờ, không tính vào thành tựu tiến hóa. Hình chưa từng có vẫn được quà lần đầu, đổi qua đổi lại thì không.
- Cờ `WINGS_EVOLUTION_BRANCH`. Bản lưu lên 44 khi có rồng đã mở lượt hoặc đổi nhánh.

## 26/12/2026 · Rồng và người trên đảo không còn che nhà

- Trên đảo, rồng còn 62% cỡ cũ và người còn khoảng 54%, nên thấp hơn hoặc ngang mái nhà. Trong trận, chân dung và các màn khác rồng giữ nguyên cỡ.
- Đá nhỏ lại một chút. Đảo mở ra ở góc nhìn xa hơn khoảng 12%; ai đã tự thu phóng thì game vẫn giữ mức cũ.
- Giàn giáo quanh Nhà chính được làm lại với nhiều chi tiết hơn, thanh gỗ không còn rách thành mảnh nhọn.

## 26/12/2026 · Thêm 10 loài rồng dùng model của chủ dự án

- 10 loài (013, 014, 015, 023, 024, 025, 027, 028, 029, 030) trước chỉ có model thô chưa có xương. Nay đã giảm lưới, gắn xương và dùng trong game với đủ động tác của họ. Tổng cộng 26 trên 30 loài dùng model của chủ dự án.
- Còn 018, 019, 020 và 022 giữ hình tự dựng vì mới có ảnh mẫu.

## 26/12/2026 · Rồng, công trình và bến thuyền dùng model của chủ dự án

- 16 loài rồng (001 đến 012, 016, 017, 021, 026) dùng model có sẵn của chủ dự án thay cho hình tự dựng, giữ đủ động tác của họ. 14 loài còn lại chưa có model nhẹ nên giữ hình cũ.
- Nhà thợ xây, Tháp canh, Tháp hộ vệ, Trạm hỗ trợ, Bến viễn chinh và Chợ có hình riêng, sẵn cho lúc mở khóa. Trước đây sáu công trình này mượn hình nhà kho.
- Quanh đảo có bến thuyền, thuyền buồm, hàng rào đèn, rương và rừng sồi, thông. Nông trại, xưởng gỗ, mỏ đá và mỏ vàng bày hàng ở góc sân khi có thể thu hoạch.
- Rồng họ Xà long có khung riêng được đổi khung bằng `tools/art/prepare_serpent.py`.

## 26/12/2026 · 25 kẻ địch có hình riêng

- Mọi kẻ địch và trùm PvE được nặn lại theo ảnh mẫu của chủ dự án: bọ, cua, nhện, sói, dơi, chim, người đá, linh hồn, rắn và thằn lằn. Trùm đội vương miện. Trước đây chúng là vài khối ghép thô. Chỉ số không đổi.
- Trong trận, kẻ địch hơi quay về phía người xem nên thấy rõ mặt.
- Cây đổ là cây sồi nằm thật, có gốc rễ. Trụ đá và cổng đá trang trí có bệ dưới chân. Miệng của người trên đảo nhỏ và nhạt hơn, không còn như bị lem.

## 26/12/2026 · Bốn màn không còn vỡ bố cục khi chữ to hoặc tên dài

- Ở chữ 150%, dòng dự báo ngoại hình của con đẩy cửa sổ Lai rộng quá màn nên cả màn bị thu còn 79%. Nay dòng đó tự xuống hàng.
- Ở chữ từ 130%, tên hình tiến hóa trong Sách rồng bị bẻ đôi giữa từ. Nay ảnh nhỏ lại để nhường chỗ cho tên.
- Tên màn dài trong trận PvE tự rút gọn thay vì đẩy nút Bỏ qua ra mép màn. Tên nghiên cứu trong các ô của Học viện luôn xuống hàng thay vì bị cắt cụt.

## 26/12/2026 · Giao diện đẹp và có chiều sâu hơn

- Mọi cửa sổ có khung gỗ vân thật, thẻ sáng nổi trên nền giấy có cành lá chìm. Trước đây khung, thẻ và nút gần như cùng một màu be phẳng.
- Nút có ánh sáng, chân nổi và bóng đổ; nút vàng chính đậm hơn hẳn các nút khác. Thanh chỉ số có rãnh và chuyển sắc.
- Thanh tiêu đề của từng màn có huy hiệu tròn riêng. Sau lưng rồng trong hồ sơ là trời, mây và đồi ngả theo nguyên tố.
- Màn khởi động có phong cảnh trời và đảo bay thay cho nền trơn.
- Chế độ tương phản cao vẫn dùng nền phẳng có viền sẫm như trước.

## 26/12/2026 · Giàn giáo, trứng và cây đá có hình 3D thật

- Công trình đang xây hoặc nâng cấp được bọc trong giàn giáo gỗ theo đúng cỡ ô đất 2×2, 3×3 hoặc 5×5, dựng từ ảnh mẫu của chủ dự án.
- Trứng đang ấp trong Tổ rồng có vỏ riêng cho từng hệ. Trứng lai chưa rõ hệ mang vỏ nhiều màu.
- Bụi rậm, cây cổ thụ, đá lớn và tảng đá khổng lồ trên đảo dùng model mới. Cây đổ giữ hình cũ vì chưa có model.

## 26/12/2026 · Quà cho lần đầu có một hình tiến hóa, tắt sẵn trên máy chủ thật

- Lần đầu đảo có một hình bậc 1, 2, 3 thì con rồng đó nhận 1.000, 3.000, 8.000 EXP và đảo nhận 2 Mảnh Tinh hoa. Hình đầu tiên của mỗi bậc thêm 1 Tinh hoa tiến hóa. Số lấy nguyên từ tài liệu tiến hóa, mỗi hình chỉ thưởng một lần.
- Quà hiện trước khi bấm tiến hóa, trong Sách rồng và trên thẻ nhận hình mới. Cờ máy chủ `WINGS_EVOLUTION_REWARDS`; bản máy chủ gửi cho client lên 43, bản lưu không đổi.
- Tinh hoa tiến hóa chưa dùng được vào việc gì cho tới khi có phần mở thêm lượt tiến hóa. Danh hiệu cho người đủ mọi hình của một loài cũng chưa làm.
- Thẻ nhận hình mới vừa màn ở mọi cỡ chữ. Túi đồ bớt một cột từ chữ 130% để tên dài không bị bẻ đôi.

## 26/12/2026 · Hộp thoại dài không còn tràn khỏi màn

- Hộp "Khác" trong hồ sơ rồng có thể cao hơn màn hình khi chữ 115% và có đủ các dòng lý do (bot tìm ra). Trước đây hộp thoại chỉ cuộn được khi chọn chữ 150%. Nay mọi hộp thoại dài hơn màn đều cuộn ở mọi cỡ chữ, hộp vừa màn giữ nguyên như cũ.

## 25/12/2026 · Màn chuẩn bị trận năm kẻ địch vừa màn

- Bảy màn có năm kẻ địch cao quá màn hình khi chữ 130%, cả cửa sổ bị thu còn 83% (bot tìm ra). Nay hình kẻ địch nhỏ và đứng sát hơn khi có năm con, cửa sổ gần như giữ nguyên cỡ.

## 25/12/2026 · Biết trước con có huyết thống bậc ba hay không

- Chọn đủ đôi ở màn Lai thì thấy ngay con chắc chắn có, có thể có hay không có huyết thống để tiến hóa lần ba. Rồng có huyết thống được ghi ở tab Di truyền. Cả hai chỉ hiện khi máy chủ mở bậc ba.
- Có lượt đi thử tự đưa một con rồng lên bậc ba bằng cú chạm với máy chủ thật, gồm dừng giữa chừng, xếp hàng và nhận hình sau một ngày: `node Client/tools/check-live.mjs --evolve`.

## 25/12/2026 · Tiến hóa bậc ba cho 60 dạng, hình tạm, tắt sẵn trên máy chủ thật

- Rồng trưởng thành cấp 42 đã qua bậc hai có thể tiến hóa lần ba từ Nhà chính 18, theo đúng số trong bảng thiết kế: 80.000 thức ăn, 50.000 vàng, 1.500 tinh thể, một Vảy cổ, 24 giờ. Dừng giữa chừng thì nhận lại một nửa tài nguyên và đủ Vảy cổ.
- Bậc ba đòi huyết thống: rồng là con hoặc cháu của con đã tiến hóa hai lần trước lúc đẻ trứng, hoặc mang gen cổ. Gen cổ hiếm khi xuất hiện, truyền cho con với tỉ lệ một nửa và không cộng sức mạnh. Trứng đẻ trước bản này không có dấu huyết thống.
- Trận thắng lại có thưởng đầu tiên mỗi ngày từ màn 15 trở lên cho thêm một Vảy cổ.
- Hình tạm của bậc ba có vương miện vàng và vây lưng viền vàng. Cờ máy chủ `WINGS_EVOLUTION_E3`, bản lưu 42.

## 25/12/2026 · Công trình trên đảo có hình 3D thật

- 8 công trình và quả trứng dùng model dựng từ ảnh mẫu của chủ dự án: Nhà chính, Tổ rồng, Nông trại, Xưởng gỗ, Mỏ đá, Mỏ vàng, Học viện, Mỏ tinh thể.
- Kho và Kho tinh thể chưa có model sẵn nên được dựng mới theo ảnh mẫu.
- Ảnh công trình trong menu chụp lại từ chính các model này, nên nhìn menu là nhận ra nhà trên đảo.

## 25/12/2026 · Bot thử máy chủ chạm đủ mọi loại lệnh

- Bot lệnh ngẫu nhiên từng không bao giờ qua được 8 loại lệnh: đặt trước, bỏ và xong sớm nghiên cứu, gọi đội về, thêm thợ, xong nhanh công trình, đẩy việc lên trước, đeo danh hiệu. Nay đảo thử có Học viện, và bot hay dừng ngay trước lúc một việc xong. Đủ 84 loại đều qua, 128.000 lệnh ở 6 lượt không hỏng bản lưu, không lệnh nào chạy hai lần. Khi còn loại nào không qua, bot in lý do máy chủ từ chối.

## 25/12/2026 · Câu báo lỗi chỉ luôn chỗ để gỡ

- Lệnh bị từ chối thì dòng báo có kèm nút mở đúng màn: hết ô ấp hoặc đầy kho trứng thì mở Ấp trứng, hết thợ thì mở Hàng chờ xây, cần nâng Nhà chính thì mở Tiến trình, rồng mệt hoặc đàn đầy thì mở danh sách rồng, màn chưa mở thì mở PvE. Đang vẽ đường hoặc sửa bố cục thì không hiện nút, vì rời đi là mất phần đang làm. Lỗi nào có nhiều chỗ để gỡ thì vẫn chỉ báo chữ.
- Rời đảo đúng lúc trời đổi buổi mà còn mở màn con thì không còn lỗi kịch bản (bot tìm ra).

## 25/12/2026 · Thẻ công trình gọn hơn, nhận thưởng nhanh hơn

- Thẻ công trình trên đảo chia rõ hai phần: tình trạng, giá và thời gian ở giữa, mọi nút bấm ở bên phải, nút dời chỗ nằm dưới hình. Thẻ rồng cũng xếp như vậy.
- "Việc cần làm" có nút nhận hết thưởng nhiệm vụ ngay tại chỗ, không phải vào từng tab.
- Nhận quà lúc đang mở cửa sổ thì quà hiện ở thanh tiêu đề, không còn che dòng đang đọc. Bảng mừng lên cấp cũng không bị che nữa.
- Hồ sơ rồng thấy đủ sáu chỉ số. Nút chuyển vào Khu bảo tồn dời vào hộp "Khác".
- Chữ nhỏ ở ô kỹ năng, trứng và túi đồ to hơn. Tên công trình không còn hiện mờ dưới thanh tài nguyên.

## 25/12/2026 · Chạm nút khóa thì nút biết trả lời

- Chạm một nút đang khóa thì nút lắc ngang kèm tiếng từ chối, và câu lý do màu đỏ gần đó nảy lên. Trước đây chạm vào không có gì xảy ra. Vuốt để cuộn ngang qua nút khóa thì không lắc. Bật Giảm chuyển động thì chỉ còn tiếng.
- Màn chuẩn bị trận: câu báo lỗi dài đứng riêng một dòng trên hàng nút. Trước đây nó bị ép vào khe hẹp, xuống bảy tám dòng làm cả cửa sổ thu nhỏ.

## 25/12/2026 · Thức ăn dư nuôi rồng lên cấp

- Tự tay cho rồng ăn thì mỗi thức ăn cho 1 EXP. Hồ sơ rồng có nút **Bồi dưỡng**: rồng no vẫn ăn thêm được để lên 1 hoặc 5 cấp, có ghi sẵn cần bao nhiêu thức ăn. Rồng tự ăn thì chỉ no, không lên EXP.
- Bảy màn PvE 011, 013, 014, 015, 017, 018, 019 có đủ 5 địch. Nâng nhà chính 10 lên 11 cần 48 tinh thể, trước là 97.
- Bot chơi 3 phiên mỗi ngày qua màn 012 ở ngày thứ 4 và màn 016 ở ngày thứ 14. Trước đây màn 012 mất khoảng 10 ngày, màn 016 quá 30 ngày.

## 25/12/2026 · Có danh hiệu mới thì thấy ngay

- Ảnh thủ lĩnh trên đảo có chấm khi có danh hiệu chưa xem. Trong hồ sơ, tab Danh hiệu ghi số danh hiệu mới và ô của nó có nhãn Mới. Xem rồi thì hết dấu.
- Nút Túi và nút Xây cũng có chấm khi có món đồ hoặc công trình mới. Mở màn đó ra là hết chấm.
- Trang Danh hiệu cho thấy danh hiệu kế tiếp của từng thành tựu, cần gì và đã được tới đâu. Chạm vào thì sang trang Thành tựu.
- Cách xếp đàn rồng và túi đồ được nhớ trên máy cho lần mở game sau.

## 25/12/2026 · Lai rồng, học kỹ năng, xem gen: thiếu gì thì biết kiếm ở đâu

- Cặp rồng đã hợp mà thiếu thức ăn hoặc vàng, rồng nhờ thầy dạy mà thiếu vàng, kỹ năng muốn nâng mà thiếu sách, gen muốn phân tích mà thiếu thức ăn: nút mờ nay đổi thành nút mở bảng thiếu bao nhiêu và kiếm ở đâu.

## 25/12/2026 · Đổi mạng giữa chừng vào lại đảo nhanh hơn

- Học viện trên màn 4:3: tên nghiên cứu xếp kế tiếp nằm dưới việc đang chạy nên không còn bị cắt.
- Chạm bong bóng thu hoạch lúc mất mạng thì bong bóng lắc và hiện "Chờ mạng", không giả vờ đã thu.
- Điện thoại đổi từ Wi-Fi sang 4G thì đường cũ đã đứt nhưng máy chủ chưa biết, nên giữ đảo thêm khoảng 8 giây. Nay khi chính người chơi xin vào lại, máy chủ hỏi ngay đường cũ. Không trả lời trong khoảng 2 giây thì nhả đảo; còn trả lời thì phiên đang chơi vẫn giữ đảo như trước.

## 25/12/2026 · Thiếu tài nguyên tiến hóa thì biết kiếm ở đâu

- Rồng đã đủ cấp, tuổi, gen và kỹ năng mà đảo còn thiếu tài nguyên: thay cho nút tiến hóa bị mờ là nút mở bảng thiếu bao nhiêu và kiếm ở đâu, như khi xây nhà và chế tạo.

## 25/12/2026 · Thả rồng đang được nghiên cứu gen

- Sửa lỗi máy chủ: thả một con rồng đang được nghiên cứu gen thì máy chủ báo lỗi và không lưu được đảo. Nay việc nghiên cứu kết thúc cùng lúc con rồng rời đảo. Bot chạy 400.000 lệnh với ba hạt giống sau khi sửa, không còn lỗi.

## 25/12/2026 · Bot chơi thật

- `node Client/tools/check-monkey.mjs --live`: client tự bấm nút ngẫu nhiên trên máy chủ thật với một đảo lớn, tìm nút đang sáng mà bấm vào bị từ chối. Không nằm trong kiểm tra tự động vì phụ thuộc giờ thật.
- Rồng đang đi xa, giữ Lõi Đảo hoặc tiến hóa thì nút đổi bộ trang bị, tháo, cường hóa, nâng độ hiếm và khảm ngọc khóa lại, kèm lý do. Trước đây nút vẫn sáng mà máy chủ từ chối.
- Chuyển rồng sang Khu bảo tồn đúng lúc đảo vừa đổi thì không còn báo "dữ liệu đã cập nhật"; client tự gửi lại một lần.
- Bot máy chủ thử thêm lệnh gửi lặp, gửi lại sau khi máy chủ khởi động lại và lệnh khác dùng lại số cũ: không việc nào chạy hai lần.

## 25/12/2026 · Nút "Chờ mạng"

- Xưởng chế tạo: thiếu nguyên liệu thì nút Chế tạo đổi thành nút xem thiếu bao nhiêu và kiếm ở đâu, gồm mọi món còn thiếu chứ không chỉ món đầu tiên.
- Mất mạng quá hai giây rưỡi thì các nút gửi lệnh (thu, xây, nhận, đánh, nghiên cứu...) khóa lại và ghi "Chờ mạng"; có mạng thì trở về như cũ. Nút chỉ để xem vẫn bấm được.

## 25/12/2026 · Bot bật tắt từng tính năng

- Bot máy chủ nay thử cả trường hợp máy chủ bật hoặc tắt từng tính năng giữa chừng. Máy chủ không có lỗi nào; client có một: xem một nghiên cứu đã xong mà tính năng của nó vừa bị tắt thì học viện báo lỗi, đã sửa.
- Tên dài không còn bị cụt ở nhà ấp nhiều ổ, hàng chờ xây, học viện, lịch sử và lịch sự kiện; thẻ trang bị của rồng không còn quá rộng khi chữ to.
- Cửa sổ phải thu nhỏ thì thu từng nấc và dừng ngay khi vừa, nên nút không nhỏ hơn mức cần.

## 25/12/2026 · Cửa sổ không còn tràn ra ngoài màn hình

- Sửa lỗi: đảo về sau có nhiều công thức, nhiều rồng thì cửa sổ Chế tạo, Chuẩn bị đội, Túi, Rồng và Thủ lĩnh có lúc rộng hơn màn hình, nút đóng bị cắt mất. Nay cửa sổ nào quá rộng thì tự thu lại cho vừa.
- Thẻ công thức hiện hai nguyên liệu, món thiếu đứng trước, còn lại ghi "+n"; phần chi tiết bên phải vẫn ghi đủ.
- `check-monkey` đo cả bố cục (nút ra ngoài màn, nút quá nhỏ, chữ bị cắt) trên mọi màn nó mở, chọn được cỡ chữ.
- Bài thử mạng chập chờn nay nhận ra cả lệnh bị cắt làm nhiều gói, nên lần chạy nào cũng gặp đủ ba kiểu trục trặc.

## 25/12/2026 · Trứng lai hiện lại trong kho ấp

- Sửa lỗi: trứng do lai rồng mà có không hiện trong danh sách ở màn Ấp trứng, vì máy chủ giấu loài và độ hiếm tới lúc nở mà client lại cần độ hiếm để vẽ thẻ. Nay thẻ hiện "Trứng lai chưa rõ loài" kèm thời gian ấp.
- Sửa lỗi: xem lại trận đấu cũ có con rồng đã được thả thì cả sân đấu trống. Nay con đó vẫn đứng trong trận như lúc đánh.
- Ô ấp còn khóa không còn kéo cao cả hàng khi đã có hai ổ.
- `node Client/tools/check-monkey.mjs`: client phát lại đảo do bot máy chủ tạo ra, vừa mở màn vừa bấm nút ngẫu nhiên, gặp lỗi kịch bản là hỏng. CI chạy 800 lệnh.

## 25/12/2026 · Bot bấm loạn cho các tính năng sau P1

- Sửa lỗi máy chủ: hủy xây một nhà mới khi nhà đó còn bước nâng cấp đang xếp hàng thì máy chủ báo lỗi và không lưu được đảo. Nay các bước đang chờ được trả lại đủ giá ngay lúc hủy, và thợ vừa rảnh làm luôn việc kế tiếp.
- Kiểm thử máy chủ có thêm bot gửi lệnh ngẫu nhiên lên một đảo lớn bật hết tính năng (84 loại lệnh): không được âm kho, lệnh bị từ chối không được đổi gì, mở lại bản lưu phải y nguyên. Chạy dài: `WINGS_FUZZ_ITERATIONS=200000 dotnet run -c Release --project Backend/IslandServer.Tests -- --fuzz`.

## 25/12/2026 · Đổi Wi-Fi sang 4G không còn bị chặn

- Sửa lỗi: đang chơi mà điện thoại đổi mạng thì game báo đảo đang mở ở nơi khác và bắt bấm Thử lại, vì máy chủ chưa biết đường cũ đã đứt. Nay game tự nối lại, trong bài thử mất khoảng 14 giây. Nếu quá 30 giây vẫn bị giữ (máy khác đang mở thật) thì mới báo.
- `check-live --rough` thử 12 lệnh qua đường truyền đứt trước lệnh, đứt sau lệnh và đổi mạng: lệnh nào cũng được làm đúng một lần. CI chạy bài này.

## 25/12/2026 · Đảo sáng và có bóng dưới chân rồng ở máy yếu

- Sửa lỗi: ở mức chất lượng Thấp, đảo ban ngày tối hơn hẳn mức Trung bình, vì Godot cộng nắng khác đi khi tắt bóng. Nay hai mức sáng như nhau, cả ban đêm.
- Rồng và người có vệt bóng mờ dưới chân ở mức Thấp (trước đây không có bóng nào). Mức Trung bình cũng dùng vệt này khi trên đảo có hơn 10 rồng, bớt được khoảng nửa số mặt phải vẽ cho bóng.

## 25/12/2026 · Rồng cất cánh và hạ cánh

- Gửi đội đi thám hiểm rồi về đảo thì thấy từng con nối đuôi nhau bay ra khơi; đội về thì bay từ khơi vào và hạ cánh đúng chỗ của mình (D15 §2.2). Trước đây rồng tự biến mất và hiện ra. Bật Giảm chuyển động thì không có cảnh này.

## 25/12/2026 · Chọn rồng hiện trên đảo

- Mỗi cá thể hiện đúng một con, hai con cùng loài vẫn đứng cạnh nhau được. Danh sách rồng có thêm màn **Rồng trên đảo**: chạm để hiện hoặc ẩn từng con, hoặc để game tự chọn (rồng đại diện, rồng yêu thích, rồng con đi trước). Hồ sơ rồng, nút Thêm, cũng ẩn hiện được.
- Số con cùng lúc theo mức chất lượng: thấp 10, trung bình 20, cao 40. Đây là đề xuất theo số đo lượt vẽ và tam giác trên máy tính, chưa đo trên điện thoại thật. Rồng bị ẩn vẫn lớn, vẫn đói, vẫn làm việc. Lựa chọn ghi trên từng máy.

## 25/12/2026 · Rồng tỏ ý đói, vui

- Rồng rảnh mà đang đói thì ngó về nông trại giậm chân đòi ăn, nhìn gần thì quay ra xin thẳng người chơi; vừa được cho ăn thì thỉnh thoảng nhảy mừng trong hai phút (IMP §9, AN12 §5).
- Hồ sơ rồng, tab Gen, mục gia đình: thêm tên dòng cổ của họ rồng và câu khắc trên di tích (LORE §3). Chỉ là chuyện kể, không cộng chỉ số.

## 25/12/2026 · Cảnh tiến hóa

- Rồng đang tiến hóa nằm trong kén ánh sáng ngay trên đảo, màu theo nguyên tố, vẫn thấy bóng rồng bên trong; tới giờ nhận hình mới thì kén nhấp nháy nhanh hơn (AN12 §2).
- Nhận hình mới có cảnh chừng ba giây: kén trắng dần rồi vỡ, rồng khoe dáng mới, sau đó là thẻ so sánh hình trước và sau cùng những chỉ số đã thật sự tăng. Chạm để tua; bật Giảm chuyển động thì vào thẳng thẻ. Hình tiến hóa vẫn là hình tạm.

## 25/12/2026 · Cảnh tiễn rồng

- Thả rồng về tự nhiên thì có cảnh tiễn chừng ba giây: rồng cúi chào bên bờ, quay lưng rồi bay ra khơi, kèm lời "… đã trở về với tự nhiên" (IMP §5). Chạm để bỏ qua; bật Giảm chuyển động thì rồng đứng yên với cùng lời đó.

## 25/12/2026 · Dấu trên nóc Học viện

- Học viện rảnh mà có thứ nghiên cứu được ngay thì treo dấu quyển sách trên nóc; nghiên cứu vừa xong thì để dấu ✓ tới khi mở xem (S70 §6). Chạm dấu là mở thẻ Học viện. Nhìn cả đảo thì dấu cất đi.
- `check-live.mjs` dừng ngay khi kịch bản kiểm không dịch được, thay vì mở mãi.

## 25/12/2026 · Soát bản tiếng Anh

- Sáu họ rồng có tên tiếng Anh (Woodland, Winged, Stone, Serpent, Sky, Sea), theo đúng chữ của sáu Ấn cổ. Trước đây bản tiếng Anh vẫn hiện "Lâm long".
- Chính tả thống nhất theo tiếng Anh Mỹ (en-US); "Main Hall" và "Sanctuary" viết hoa một kiểu. Test chặn chữ tiếng Việt và chính tả Anh lọt lại.

## 25/12/2026 · Vòng kinh nghiệm quanh ảnh thủ lĩnh

- Viền ảnh thủ lĩnh trên đảo đầy dần theo kinh nghiệm, nên biết còn bao xa tới cấp sau mà không phải mở hồ sơ (UX03 §5).

## 25/12/2026 · Xem nốt trận bỏ dở

- Tắt game giữa trận thì lần mở sau, Việc cần làm có dòng "Có trận đang xem dở" và nút Xem kết quả (S42 §5). Kết quả vốn đã ở máy chủ; dòng này hết sau một ngày hoặc khi đã xem.
- Hàng tab nhiều chữ tự chia bề ngang, không đẩy cửa sổ rộng quá màn.
- Ô phần thưởng lớn theo cỡ chữ, nên số không tràn ra ngoài khi chữ 150%.

## 25/12/2026 · Xoay công trình và trang trí

- Lúc xây, dời hoặc đặt trang trí có thêm nút Xoay: mỗi lần chạm quay một phần tư vòng (S24 §2.1, D21.08). Miễn phí, không cần thợ, việc đang xây vẫn chạy.
- Chọn chỗ xây công trình mới thì thấy luôn hình ngôi nhà trên khung, thay vì chỉ một ô màu.
- Mỗi bố cục đảo nhớ hướng riêng. Bản lưu chỉ lên v41 khi có món trang trí hoặc bố cục đã xoay.

## 25/12/2026 · Quà vừa nhận có hình

- Nhận quà ở đâu thì từng món bật ra thành thẻ có hình "+200 Vàng" ngay trên chỗ vừa chạm, đứng hơn một giây rồi bay lên. Trước đây là một dòng chữ ở mép trên (S62).
- Nhận trứng Sử thi trở lên thì có bảng mừng riêng với quả trứng to và ánh sáng theo độ hiếm.

## 25/12/2026 · Dấu trên đầu rồng

- Con nào đói, kiệt sức, yếu hoặc vừa tiến hóa xong thì trên đầu có một dấu nhỏ, nhìn đảo là biết phải chăm ai (UX05 C-21). Chạm dấu là mở thẻ của con đó.
- Rồng khỏe không có gì trên đầu. Mỗi con một dấu, cả đảo nhiều nhất 12 dấu; nhìn cả đảo từ xa thì cất hết.

## 25/12/2026 · Ngắm rồng 3D trong Sách rồng

- Loài đã từng nuôi đứng 3D trong thẻ chi tiết: kéo để xoay, chạm để rồng mừng, và xem được cả ba tuổi. Hình tiến hóa đã đạt cũng vậy.
- Loài mới chỉ thấy qua vẫn là ảnh mờ, loài chưa gặp vẫn là bóng trứng.

## 25/12/2026 · Rồng đầu tiên có cảnh nở

- Trong hướng dẫn, Rồng Mộc nở nay có cảnh nở rút gọn (S04 bước 6): bóng đen lên màu, rồng mừng một lát rồi tự về đảo để chào. Trước đây rồng chỉ hiện ra cạnh tổ.
- Tiếng nở kêu đúng lúc rồng hiện, không còn kêu sớm.

## 25/12/2026 · Trứng nở ra rồng 3D

- Lúc trứng nở, vỏ nứt rồi rồng con 3D to giữa màn hiện ra, mừng và cất tiếng, sau đó nhường chỗ sang trái cho thẻ thông tin (S36 §5).
- Loài gặp lần đầu thì hiện bóng đen trước, màu thật dâng dần từ chân lên (AN12 §8.2). Cả cảnh không quá 3 giây; chạm hoặc bấm lùi là tua tới cuối.
- Thẻ có thêm họ rồng; rồng lai thì nhắc tên cha mẹ và tối đa ba gen ngoại hình đã lộ.
- Trước đây rồng Thần thoại nở ở cỡ chữ to thì hai nút bị đẩy sát mép dưới. Nay thẻ nằm bên phải nên không còn bị.

## 25/12/2026 · Nhân vật cốt truyện ghé đảo

- Bà Mây, Cả Đẽo, Thầy Lục và Ngàn nay có hình 3D (hình tạm dựng bằng mã, theo chân dung đã có). Ai kể chương đang mở thì đứng trước Nhà chính, lâu lâu nói chuyện với thủ lĩnh (AN06 §5).
- Có thưởng cốt truyện chờ nhận thì người đó vẫy tay và trên đầu có dấu chấm than. Chạm vào là mở Hành trình đảo.
- Chương cuối chỉ có giọng nói trong sương nên không ai đứng đó. Máy chủ chưa mở cốt truyện thì không có nhân vật.

## 25/12/2026 · Mở màn không còn khựng

- Mỗi lần mở Rồng, Lai tạo, Sách rồng hay Chuẩn bị trận, game từng đọc lại từng ảnh từ bộ nhớ máy, vì đóng màn là ảnh bị bỏ. Nay ảnh đã nạp được giữ lại và chân dung được nạp sẵn sau khi vào đảo.
- Đo trên đảo 40 rồng, máy tính không GPU: màn Rồng từ 75 xuống 26 ms, Lai tạo 62 xuống 16, Chuẩn bị trận 61 xuống 17, Sách rồng 61 xuống 14 (ngưỡng D21-Detail §7.4 là 50 ms). Điện thoại thật chưa đo.

## 25/12/2026 · Rớt mạng thoáng qua thì không báo

- Mạng rớt chưa tới 2,5 giây, hoặc vừa quay lại game từ ứng dụng khác, thì game nối lại trong im lặng (UX04 F-16). Lâu hơn mới hiện "Đang kết nối lại…", và chỉ khi đó mới báo đã có mạng lại.

## 25/12/2026 · Bản tiếng Anh nói đúng số ít, số nhiều

- Hơn 60 câu từng luôn dùng số nhiều ("1 dragons hungry", "1 days", "Fed 1 dragons") nay theo đúng số. Người viết câu mới dùng `{n} {n|dragon|dragons}`; bài kiểm báo lỗi nếu quên.
- Thư trong Hộp thư gọi là "letters" thay cho "mails".

## 25/12/2026 · Mừng Nhà chính và thủ lĩnh lên cấp

- Nhà chính nâng xong thì hiện bảng "Nhà chính cấp N" kèm những gì vừa mở: đất mới, màn PvE, công trình, nghiên cứu, công thức… (UX06 §4). Trước đây chỉ có một dòng báo như mọi công trình khác.
- Thủ lĩnh lên cấp có bảng riêng, vòng XP chạy đầy quanh ảnh và số XP cần cho cấp sau. Trước đây con số ở góc đổi lặng lẽ.
- Bảng chỉ hiện khi đang ở ngoài đảo, lần lượt từng cái, tự ẩn sau 2,5 đến 5,3 giây và không chặn cú chạm.

## 25/12/2026 · Chữ to không còn làm vỡ màn

- Chữ 150% bản tiếng Anh: màn Thủ lĩnh năm tab từng rộng quá màn hình, nút đóng nằm ngoài mép. Nay từ bốn tab trở lên thì các tab chia nhau bề ngang.
- Từ dài hơn cả dòng (như "Execution", "Enhancement") thì chữ thu nhỏ cho vừa, tối đa còn 70%, thay vì bị bẻ đôi hoặc mất chữ cuối.
- Học viện: câu báo việc đặt trước đang thiếu gì được xuống dòng, không bị cắt.
- Bài chơi tự động nay báo lỗi khi có từ không vừa một dòng.

## 25/12/2026 · Đảo nghỉ khi không ai nhìn

- Mở một màn lớn (Túi, Rồng, Nhiệm vụ…) thì đảo phía sau được thay bằng một tấm hình chụp ngay lúc đó và ngừng vẽ, ngừng cử động; đóng màn thì chạy tiếp (D21-Detail §7.2). Đo trên đảo 40 rồng: lượt vẽ 3D từ 78 xuống 0, máy đo không có GPU chạy từ 18 lên 43 khung mỗi giây.
- Rồng và người ngoài khung nhìn chỉ nhích hoạt cảnh bốn lần mỗi giây (AN05 §4).
- Bộ tự chỉnh độ phân giải không còn tính lúc đảo nghỉ là máy dư sức. Pin và nhiệt trên điện thoại thật chưa đo.

## 25/12/2026 · Tiếng bước chân và búa gõ trên đảo

- Kéo camera lại gần thì nghe tiếng bước chân của người và rồng, tiếng thợ gõ búa, tiếng thủ lĩnh vuốt rồng, khớp với hoạt cảnh (D22.11, D22.12). Rồng nhỏ bước nhẹ, rồng cỡ lớn giậm nặng, họ rắn thì trườn sột soạt.
- Camera lùi ra thì nhỏ dần rồi im; đang mở màn khác thì không phát. Cùng lúc chỉ nghe tối đa bốn con gần nhất, máy yếu hai con. Âm lượng theo thanh Hiệu ứng.
- Sáu tiếng đều tổng hợp bằng mã trong `build-audio.mjs`, chưa được duyệt nghe.

## 25/12/2026 · Cảnh lai tạo quanh Tổ rồng

- Bắt đầu lai thì bố mẹ tới trước Tổ rồng, cụng mũi (cao chênh nhau nhiều thì cúi chào), vòng sáng theo nguyên tố của hai con lan ra trên cỏ (AN12 §1). Một con đang bận thì chỉ có vòng sáng.
- Có trứng thì trứng nằm trong ổ chừng 20 giây, bố mẹ đang rảnh chạy lại mừng. Trứng nở thì bố mẹ ở gần cúi chào con.
- Đang mở màn khác thì cảnh đợi tới khi quay ra đảo. Bật giảm chuyển động thì chỉ còn quả trứng trong ổ. Chỉ để nhìn, không đổi kết quả lai.
- Chưa có: các dáng riêng như sửa ổ, canh trứng, đẩy trứng.

## 25/12/2026 · Chạm khi nhìn cả đảo, báo khi mạng chậm

- Nhìn cả đảo từ xa thì cú chạm bỏ qua rồng và người đi ngang, nên chạm trúng nhà dễ hơn. Chạm nền thì phóng vào khu đó (UX10 §2).
- Lệnh gửi hơn một giây chưa có trả lời thì mép trên báo "Đang gửi…", quá mười giây thì nói mạng chậm và vẫn đang chờ (UX06 §1).

## 25/12/2026 · Chạm công trình để giao việc

- **Giao việc** trên thẻ rồng ngoài đảo thắp sáng mọi công trình nhận được con ấy, kèm phần trăm nó giúp thêm. Chạm một công trình là giao luôn (S32 §1).
- Công trình đã có rồng thì hiện tên con đang giúp; chạm vào mở danh sách để đổi. Nút **Danh sách** mở danh sách cũ. Rồng đói hoặc mệt thì vào thẳng danh sách để đọc lý do.
- Học viện: việc nghiên cứu đặt trước mà bị thiếu tài nguyên có nút chỉ chỗ kiếm ngay trên ô đang chờ (S70). Chữ to thì tên hiệu ứng nghiên cứu không còn bị bẻ thành từng vần.

## 25/12/2026 · Trang phục trên đảo, thợ khiêng gỗ

- Thủ lĩnh đi trên đảo mặc đúng trang phục đang đeo: mũ Giáng Sinh, áo Tết, áo choàng Halloween, hai khăn quàng theo mùa. Đổi ở tab Trưng bày thì trên đảo đổi ngay.
- Thợ vác bó gỗ tới chỗ làm rồi mới gõ búa. Tạm dừng việc thì ngồi nghỉ một lát rồi về Nhà chính (AN06 §3).
- Vẫn là hình tạm dựng bằng mã. Chưa có: cưỡi rồng, nhân vật cốt truyện trên đảo (AN06 §2.2, §5).

## 25/12/2026 · Người trên đảo

- Thủ lĩnh đi dạo quanh đảo, dừng xem công trình, chỉ tay vào nơi đang xây, mừng khi công trình ở gần vừa xong, và khoảng mỗi phút ghé vuốt một con rồng rảnh. Chạm vào thủ lĩnh thì mở hồ sơ. Vuốt rồng chỉ để nhìn, không cho gì cả (D01.19).
- Mỗi thợ đang làm có một người gõ búa ở mép công trình, tối đa năm. Việc xong thì mừng rồi về Nhà chính; tạm dừng thì về luôn.
- Hình tạm dựng bằng mã theo hai ảnh thủ lĩnh đang có. Chưa có: cưỡi rồng, thợ khiêng gỗ, thợ ngồi nghỉ, nhân vật cốt truyện (AN06 §2.2, §3, §5).

## 25/12/2026 · Giao việc từ con rồng, phả hệ nhiều đời

- Thẻ rồng trên đảo và tab Tổng quan có nút **Giao việc**: mở danh sách mọi công trình con ấy giúp được, kèm sản lượng hoặc giờ xong trước và sau. Chỗ còn trống và việc đang xây đứng trước; chỗ đã có rồng thì nói con nào đang giúp. Rồng đang làm thì nút đổi thành **Gọi về** (S32 §1).
- Khác tài liệu: chọn trong danh sách, chưa chọn bằng cách chạm công trình sáng lên trên đảo.
- Cây phả hệ có nút **+ Đời trước** ở ông bà còn biết bố mẹ, kể cả con đã thả, và nút quay về con đang xem (S32 §3).

## 25/12/2026 · Đảo về đêm có tiếng

- Trời tối trên đảo thì có tiếng dế, lá xào xạc và một loài chim đêm gọi thưa, chồng lên tiếng sóng. Bão tới, vào trận hoặc mở bản đồ quần đảo thì lặng.
- Chạm vào rồng đang đói hoặc mệt thì nghe giọng nó trầm và chậm hơn (D22.10). Chỉ kêu khi được chạm, không tự nhắc.
- Âm mới tổng hợp bằng mã, chưa có người duyệt nghe.

## 25/12/2026 · Kỷ niệm của từng rồng

- Hồ sơ rồng, nút **Khác → Kỷ niệm**: ngày chào đời, trưởng thành, tiến hóa, mỗi mười cấp, trận thắng thứ 1, 10, 50, 100, 500 và con đầu lòng, kèm tổng số trận thắng (D05.49). Từ 100 trận thì được gọi là Cựu binh.
- Chỉ để nhớ, không cộng chỉ số. Mỗi rồng tối đa 20 mốc, cả đảo 2.000. Thả rồng thì kỷ niệm đi theo nó. Mốc trước khi bật tính năng không có, trừ ngày chào đời.
- Cờ `WINGS_MEMORIES`, mặc định tắt; bản lưu v40 chỉ khi đã có kỷ niệm.

## 25/12/2026 · Ngày đêm trên đảo

- Nắng, trời và biển đổi theo ngày đảo 120 phút (ngày 75, hoàng hôn 10, đêm 25, bình minh 10), theo giờ máy chủ nên mọi máy cùng pha (D06.48–49). Ban đêm có vệt đèn ấm quanh công trình đã xây và các cây đèn trang trí.
- Đêm là xanh lam dịu, không tối đen; chữ, bong bóng thu hoạch và cửa sổ giữ nguyên độ sáng. Người đang học bài hướng dẫn luôn ở trời sáng.
- Trời đổi buổi thì vài con rồng đang rảnh vươn vai (bình minh), ngáp (hoàng hôn) hoặc ngước nhìn trời (đêm), và con buồn ngủ đi nằm ngay (AN11 §8).
- Nhạc đêm đổi theo trời trên đảo thay cho giờ trên máy.
- Màu là hệ số nhân lên ánh sáng đã đặt trong cảnh (`sky_rules.gd`), nên đổi ánh sáng ban ngày thì đêm đổi theo. Đèn và đom đóm thêm đúng 2 lượt vẽ.

## 25/12/2026 · Giải thích khái niệm đúng lúc

- Bảy khái niệm về rồng (cấp, tuổi, nguyên tố, kỹ năng, độ hiếm, tiềm năng, tiến hóa) được giải thích bằng một thẻ ngắn khi người chơi mở màn có khái niệm đó lần đầu, sau hướng dẫn mở đầu.
- Mỗi khái niệm chỉ nói một lần trên máy đó, nhiều nhất hai lần nói mỗi lần mở game. Chạm ra ngoài, đổi tab hoặc bấm **Đã hiểu** là đóng. Không hiện khi mất mạng, khi đang chờ lệnh hay khi có hộp thoại.
- Còn thiếu: chế độ hồ sơ đơn giản/nâng cao trong cùng tài liệu (DRAGON_DISCLOSURE_V1).

## 25/12/2026 · Lần mở đầu tiên theo máy

- Lần đầu mở game, ngôn ngữ, giảm chuyển động và tương phản cao theo cài đặt của máy (S55). Máy không dùng tiếng Việt thì game nói tiếng Anh; hộp tạo thủ lĩnh có nút đổi thứ tiếng ngay. Ai đã chơi rồi thì giữ lựa chọn cũ.
- Màn xếp đội ở chữ 150%: dòng thưởng cùng hệ rút gọn dưới hàng sau nên nút Bắt đầu trận không còn bị đẩy khỏi màn.

## 25/12/2026 · Hai bộ kỹ năng lưu sẵn

- Mỗi rồng lưu được hai bộ kỹ năng, Chiến đấu và Công việc, rồi đổi cả bộ bằng một lần chạm trong tab Kỹ năng. Miễn phí, chỉ khi rồng ở trên đảo; trận hoặc chuyến đã bắt đầu vẫn giữ bộ cũ. Game không tự đổi bộ.
- Cờ `WINGS_SKILL_SETS`, mặc định tắt trên máy chủ thật. Bản lưu lên v39 chỉ khi có bộ đã lưu.

## 25/12/2026 · Đảo và đội hình phản hồi rõ hơn

- Xếp hai rồng có thể tạo phản ứng nguyên tố thì một dải sáng nối hai ô, kèm tên phản ứng; phản ứng vừa mở ra thì dải chạy từ ô này sang ô kia và có tiếng báo (S41). Kết quả trận có thẻ kể phản ứng nào đã nổ, mấy lần và do con nào (S43).
- Trên đảo: số tài nguyên chạy lên khi nhận hàng, công trình vừa đặt nhún một nhịp và tung bụi, rồng ăn xong hiện trái tim. Giảm chuyển động thì không có cái nào.

## 25/12/2026 · Mỏ khác cùng loại, trứng sắp nở

- Mỏ trên Quần đảo đã cạn hoặc đã có đoàn thì nút chính chỉ sang mỏ cùng loại gần nhất gửi đoàn được ngay (S72 §4). Thẻ Còn thiếu cũng kể mỏ đó.
- Trong màn Ấp trứng, trứng rung nhẹ năm giây cuối và sáng lên khi chờ nhận (S36 §3). Giảm chuyển động thì đứng yên.

## 25/12/2026 · Thiếu gì thì chỉ chỗ kiếm

- Khi thiếu tài nguyên để nâng, xếp hàng, mở rộng đảo, nghiên cứu hoặc cường hóa, nút khóa đổi thành **Kiếm thêm ở đâu?** (C-16). Thẻ ghi còn thiếu bao nhiêu, thu hoạch hay chờ bao lâu thì đủ, và nút tới công trình cần xây, nhiệm vụ có thưởng hoặc màn PvE trả thứ đó. Không có chỗ nào mời mua.
- Màn Xây cũng vậy: công trình và món trang trí chưa đủ tiền thì chạm vào là thấy chỗ kiếm.
- Hộp cường hóa báo ngay lần thử vừa rồi được hay trượt, và số vàng, đá còn lại nếu thử tiếp (S35 §5).

## 24/12/2026 · Màn khởi động và lúc mất mạng

- Màn khởi động có thanh tải theo bước thật (nối, tải đảo, dựng đảo), không bao giờ quay lùi, kèm mẹo chơi đổi mỗi 6 giây và câu báo khi mạng chậm (S01).
- Góc dưới phải ghi phiên bản và mã người chơi rút gọn. Giữ hai giây để sao chép khi cần hỗ trợ mà chưa vào được đảo.
- Mất mạng quá 30 giây: hộp báo đóng được để xem tiếp đảo, dải ở mép trên mở lại hộp, game tự thử lại mỗi 30 giây và báo "Đã kết nối" khi có mạng (S10, S11).

## 24/12/2026 · Thêm nhạc và tiếng

- Bản đồ quần đảo và màn đoàn viễn chinh có nhạc ra khơi riêng (D22.04). Bão tới thì tiếng sóng đổi thành gió rít.
- Nở rồng Huyền thoại trở lên, tiến hóa xong, bắt đầu và xong nghiên cứu có tiếng riêng (D22.09, D22.15).
- Tất cả tự tổng hợp bằng `Client/tools/build-audio.mjs`. Chưa có người nghe duyệt.

## 24/12/2026 · Rồng hiếm nhìn khác ngay

- Rồng Sử thi trở lên có viền sáng quanh thân, Huyền thoại thêm vệt sáng dưới chân, Thần thoại thêm đốm sáng quanh ngực. Khung chân dung có ánh sáng lướt qua mỗi vài giây.
- Trứng hiếm lọt ánh sáng ra trước khi nở. Từ Huyền thoại hiện tên bậc thật to, Thần thoại có vòng sáng và cảnh đẩy lại gần.
- Chỉ để ngắm, không đổi sức mạnh hay cỡ thân. Máy yếu chỉ giữ viền sáng. Giảm chuyển động thì tắt đốm sáng và ánh lướt.
- Thẻ trong màn Xây ghi thời gian xây, hoặc "Xong ngay" (S24).
- Mức chất lượng vừa thôi vẽ bóng khi nhìn từ xa: đảo thử 40 rồng bớt từ 193 xuống 111 lượt vẽ ở tầm nhìn đó.

## 24/12/2026 · Lịch sử hoàn trả

- Hồ sơ thủ lĩnh có thêm tab **Lịch sử** (S26, D11.48): mỗi lần hủy xây, nâng cấp, nghiên cứu, đổi chuyên môn hoặc tiến hóa thì ghi đúng số tài nguyên được hoàn. Lọc theo loại việc, giữ 30 ngày và tối đa 50 dòng.
- Cờ `WINGS_HISTORY`, mặc định tắt trên máy chủ thật. Bản lưu lên v38 chỉ khi có dòng nào đó.
- Còn thiếu: bị cướp và mua kim cương, vì hai phần đó chưa có trong game.

## 24/12/2026 · Đảo báo tin của đàn

- Khi đang chơi mà rồng lớn lên, trứng nở, trứng lai xong hoặc tiến hóa xong thì đảo báo một dòng. Trước đây chỉ có bong bóng hoặc không có gì.
- Rồng lớn sang tuổi mới thì vươn cỡ trong 0,6 giây (S32 §5). Giảm chuyển động thì đổi cỡ ngay.
- Nhiều việc xong cùng lúc thì các dòng báo hiện lần lượt, không đè mất nhau.

## 24/12/2026 · Đảo đông chạy nhẹ hơn

- Đảo thử có 40 rồng, 12 công trình, 24 cây đá và 90 món trang trí: từ 437 xuống tối đa 138 lượt vẽ, từ khoảng 398.000 xuống tối đa 177.000 tam giác, ở mức chất lượng thấp. Tài liệu đặt mục tiêu 150 lượt và 150.000 tam giác (D21-Detail §7.3). Chưa đo số khung hình trên điện thoại thật.
- Cây đá hoang, giàn giáo, trứng trong tổ và đồ của rồng đã tiến hóa được gộp lưới, có thêm các mức ít mặt cho lúc nhìn xa.
- `Client/tests/scene_cost.tscn` đếm lại các số này trong CI và báo lỗi khi vượt.

## 24/12/2026 · Đảo phản hồi rõ hơn

- Thu hoạch thì biểu tượng bay từ công trình về đúng ô tài nguyên. Xây xong khi đang ở đảo thì có tia sáng, dòng báo và dấu ✓ trên mái tới khi mở thẻ (S20 §8).
- Công trình đang mở thẻ có viền vàng dưới chân (S20 §5). Giảm chuyển động thì không có biểu tượng bay và tia sáng.
- Dòng báo hiện lúc đang mở màn con không còn che thanh tài nguyên khi màn đó đóng.

## 24/12/2026 · Tìm trong túi và những lời nhắc nhỏ

- Túi đồ có từ tám loại trở lên thì có nút tìm theo tên (gõ không dấu vẫn ra) và xếp theo loại, số lượng hay mới (S52 §1).
- Tab Kỹ năng ghi rõ kỹ năng bẩm sinh; thiếu sách thì chỉ chỗ kiếm và dẫn tới đó (S34 §4, §6).
- Kết quả trận báo khi rồng lên cấp mở thêm ô kỹ năng. Hộp "Khi bạn vắng mặt" nói tên sự kiện vừa mở, mỗi sự kiện một lần (S76 §2).

## 24/12/2026 · Tiến hóa bậc 2

- Rồng đã có hình bậc 1 đi tiếp được lên bậc 2 của đúng nhánh đó, đủ 60 dạng (D08-Detail). Cần Nhà chính 10, rồng trưởng thành cấp 30 và một kỹ năng cấp 3; giá 12.000 thức ăn, 6.000 vàng, 200 pha lê, 12 giờ. Số lấy nguyên từ GameData, chỉ số cộng thêm vào phần của bậc 1.
- Hình bậc 2 là hình tạm vẽ bằng mã: mào lớn hai màu, bờm gáy, chót đuôi lớn hơn. Tên tiếng Anh của 60 dạng là bản dịch của mình, chưa ai duyệt.
- Cờ riêng `WINGS_EVOLUTION_E2`, mặc định tắt, cần cả `WINGS_EVOLUTION`. Bậc 3, EX và Primordial vẫn khóa.
- Ở chữ 150%, thanh tài nguyên tự rút gọn số khi đủ sáu loại để nút Cài đặt không ra ngoài màn.

## 24/12/2026 · Cỡ chữ 150%

- Cài đặt có thêm cỡ chữ 150%. Ở cỡ này màn và hộp thoại nào cao hơn khung thì cuộn được, lưới bớt cột để tên không bị cắt.
- Nút Cài đặt trên đảo không còn bị đẩy ra ngoài khi số dư dài.
- Chưa có 200% như UX07 muốn: màn Đội hình và thẻ công trình còn vỡ ở cỡ đó.

## 24/12/2026 · Hải đồ dễ đọc hơn

- Bản đồ quần đảo có vòng 15 và 30 phút bay quanh bến, la bàn, thước, số từng chặng trên đường đang xem, vòng trữ lượng quanh mỏ và bộ lọc "Đoàn của tôi" (S72 §4, §9, §14).
- Màn chuẩn bị đoàn có bảng chặng: tới đâu, qua biển hay đất, bao nhiêu ô, mất bao lâu; giờ tới và giờ về theo đồng hồ của người chơi.

## 24/12/2026 · Trạng thái và phản ứng nguyên tố trong trận

- Đòn trúng có thể để lại trạng thái theo nguyên tố: Bỏng, Tê, Ướt, Lạnh, Chói, Suy yếu; năm phản ứng như Điện giật và Đóng băng (D09-Detail §6). Cả hai phe đều theo cùng luật, số lấy nguyên từ GameData.
- Trói, Nặng nề, Đẩy lùi và Bùn lầy chưa có, vì trong trận chưa ai di chuyển nên chúng sẽ không có tác dụng.
- Màn Đội hình có nút Phản ứng nguyên tố; trận hiện chữ khi dính trạng thái; kết quả trận đếm phản ứng đã tạo. Cờ máy chủ `WINGS_STATUSES`, mặc định tắt; bản lưu không đổi.

## 24/12/2026 · Tiến hóa, Học viện và Nhiệm vụ nói rõ hơn

- Tab Tiến hóa ghi chỉ số trước → sau, trần cấp và trần thành thạo mới; rồng còn thấp cấp hoặc đang bận thì nút chính dẫn tới PvE hoặc gọi rồng về (S38 §4, §7).
- Học viện ghi đúng số tài nguyên còn thiếu, từng khoản bớt thời gian; chạm một dòng Tổng hợp để tới nghiên cứu còn nâng được nó (S70 §4, §5).
- Nhiệm vụ: mỗi tab ghi số quà đang chờ, việc đã nhận trong ngày hoặc tuần nằm cuối danh sách (S50 §2, §3).
- `check-live` báo hỏng khi có lỗi kịch bản. Trước đó bài `--pve` dừng giữa chừng ở bước lịch sử trận mà vẫn báo OK.

## 24/12/2026 · Thành thạo nguyên tố và đội cùng hệ

- Rồng ra đòn trong trận thì quen tay hơn với nguyên tố của mình: thắng +10, thua +4. Mỗi bậc cộng 2% phần sát thương nguyên tố, tối đa bậc 6, tiến hóa mở thêm một bậc (D09-Detail §4). Bão đảo và phế tích cũng tính; đánh thử đội hình thì không.
- Đội có 2, 3 hoặc từ 4 rồng cùng nguyên tố được +3%, +5%, +6% phần sát thương nguyên tố (§7). Màn Đội hình ghi rõ khi xếp đội.
- Tab Di truyền có thanh bậc thành thạo. Cờ máy chủ `WINGS_MASTERY`, mặc định tắt; bản lưu v35 chỉ khi có rồng đã học.

## 24/12/2026 · Nguồn chỉ số và xem trước khi đổi trang bị

- Chạm thẻ chỉ số trong hồ sơ rồng để xem phần nào từ rồng, từ trang bị, từ phần cộng theo phần trăm (S32 §2.2).
- Chọn một món trang bị thì thấy "Tấn công 84 → 94 ▲" trước khi mặc (S35 §3). Có phần cộng theo phần trăm thì ghi "≈" vì làm tròn; món có chỉ số phụ hoặc ngọc thì chưa xem trước được.
- Máy chủ gửi thêm các phần này trong ảnh chụp đảo phiên bản 34, không ghi vào bản lưu.
- Màn Ấp trứng: ô ấp còn khóa ghi rõ nghiên cứu nào mở nó và dẫn tới đó; kho trống có nút Tới PvE (S36 §3, §6).

## 24/12/2026 · Chỉ số chiến đấu thật, giọng rồng, câu hỏi thường gặp

- Hồ sơ rồng nay hiện máu, tấn công, phòng thủ, nhịp đánh, chí mạng và kháng (S32 §2.2). Trước đây máy chủ chưa từng gửi các số này cho rồng thật. Số do chính bộ tính trận đưa ra, nên khớp với lúc bắt đầu trận. Rồng non chưa ra trận nên không có số.
- Cài đặt có thanh Giọng rồng riêng, nút − và + cho mỗi thanh âm lượng, thả tay là nghe thử (S55).
- Hộp thư ghi số thư trên tab và nhãn "Mới" ở thư tới sau lần mở trước, ghi trên máy (S51 §3).
- Mục Câu hỏi thường gặp trong Cài đặt, 11 câu, đọc được khi mất mạng (S55).
- Chưa làm gửi báo lỗi: cần chỗ lưu trên máy chủ và quyết định giữ dữ liệu bao lâu.

## 24/12/2026 · Tăng tốc nghiên cứu, lọc rồng khi lai

- Vật phẩm tăng tốc 1, 5, 15, 60 phút dùng được cho cả nghiên cứu (D12.40, D19.28). Nút tia chớp nằm trong Học viện, dùng chung hộp với việc xây. Máy chủ chỉ trừ số vật phẩm còn cần; cấp đủ ngắn để Xong miễn phí thì không mời tăng tốc.
- Màn Lai có nút Lọc theo hệ và họ rồng (S37 §2).
- Thẻ công trình sản xuất ghi giờ đầy kho, thẻ Tổ rồng ghi số rồng và số trứng (S23 §4).
- Công trình vừa mở khóa có nhãn "Mới" trong lần đầu mở cửa hàng, ghi trên máy (S24).
- Sửa chữ: cấp nghiên cứu cuối đang chạy không còn ghi là "Đã xong".
- Trứng đang ấp vẫn không tăng tốc được, vì tài liệu vật phẩm chỉ cho xây và nghiên cứu.

## 24/12/2026 · Kết quả trận và hồ sơ rồng dễ đọc hơn

- Kết quả trận có thanh ngang dưới số gây, nhận và hồi máu, cùng một thang đo; thanh XP chạy tới mức hiện tại. Phần thưởng hiện lần lượt, chạm một cái là hiện hết (S43 §3).
- Thắng được trứng thì ghi trứng đã vào kho hay vào hộp thư vì kho đầy. Hết lượt thưởng lặp thì ghi bao lâu nữa làm mới.
- Tab Kỹ năng: giữ một kỹ năng để so sánh với kỹ năng đang chọn, kéo ô sang ô để đổi chỗ, kéo ra danh sách để tháo; mỗi kỹ năng ghi rõ Chiến đấu hay Công việc (S34 §4–5). Game không gợi ý nên dùng cái nào.
- Ba thanh sinh học trong hồ sơ có vạch ngưỡng và nói rõ hậu quả khi thấp (S32 §2.2).
- Thư còn từ 3 ngày trở xuống có biểu tượng đồng hồ (S51 §3).
- Sửa lỗi: rồng đang đi tới chào một bạn vừa rời đảo thì đứng lại, không còn báo lỗi.

## 24/12/2026 · Thẻ công trình nói rõ nâng cấp được gì

- Trên giá có dòng "Cấp n: ..." cho biết sản lượng, sức chứa, kho trứng, phần Kho bảo vệ hoặc thứ Nhà chính mở ra ở cấp kế. Sản lượng tính cả phần thêm đang có (S23 §6).
- Thiếu tài nguyên thì thẻ ghi thiếu bao nhiêu, thay cho câu chung chung.
- Màn Chế tạo có nút "Mặc cho rồng" khi còn món cùng loại chưa ai mặc; rồng mặc được đứng đầu danh sách (S28 §4).
- Kho tinh thể chưa hiện tác dụng vì máy chủ chưa tính phần bảo vệ của nó.

## 24/12/2026 · Thao tác trên đảo

- Giữ công trình hoặc trang trí nửa giây để nhấc lên rồi kéo ngay. Vật đi theo ngón tay và đứng cao hơn ngón tay để không bị che; kéo tới mép màn thì đảo tự trôi theo (S24 §2.3).
- Chỗ không đặt được có khung đỏ và lý do bằng chữ, nút Đặt khóa lại.
- Chạm đúp vào đất để phóng to theo mức, kéo rồi nhả thì đảo trôi thêm một chút, hai vật chồng nhau thì chạm lần nữa để chọn vật phía sau (S20 §6).
- Mở lại game thì đảo ở đúng góc nhìn lúc rời đi, lưu trên máy.

## 24/12/2026 · Xem hồ sơ như người khác thấy

- Hồ sơ thủ lĩnh có nút xem thẻ công khai (S26): ảnh với mỹ phẩm, tên, cấp, danh hiệu, thời đại và Nhà chính. Không có tài nguyên, rồng, nghiên cứu hay mã người chơi.
- `ui/player_card.gd` để dùng lại cho thẻ người chơi khác (S84) khi có mạng nhiều người.

## 24/12/2026 · Vẽ đường, đặt trang trí trong bản vẽ

- Màn sửa bố cục có ba tab: Công trình, Đường, Trang trí. Vuốt trên đất để lát, vuốt bắt đầu trên đường để xóa; chọn một món rồi chạm đất để đặt, chạm món đã đặt để gỡ.
- Bản vẽ chỉ dùng được số ô đường và món trang trí người chơi đang có, tính cả phần đang bày trên đảo. Màn hình ghi số còn lại, máy chủ kiểm lại.
- Vẫn là lệnh `layout.edit` dưới cờ `WINGS_LAYOUTS`; phiên bản bản lưu không đổi.

## 24/12/2026 · Sửa bố cục đang cất

- Bố cục đảo chưa dùng tới nay sửa được: chạm công trình rồi chạm chỗ mới, hoặc nhích từng ô. Lưu ngay, miễn phí, không giới hạn; hòn đảo đang chơi không đổi cho tới khi bấm Dùng (D03-Detail §3).
- Công trình xây sau khi lưu bản vẽ hiện thành danh sách để xếp chỗ.
- Lệnh mới `layout.edit`, dưới cờ `WINGS_LAYOUTS`. Đường và trang trí bị đè rời khỏi bản vẽ, khi đổi sang thì nằm trong kho.

## 24/12/2026 · Sách rồng có chuyện kể

- Mỗi loài từng sở hữu hiện một dòng kể về nơi sống hay nết riêng, lấy từ `dragon_profiles.json`; bản tiếng Anh do ta dịch, chưa duyệt.
- Thêm bộ lọc độ hiếm (S53 §2). Loài chưa gặp không khớp bộ lọc nào, để không lộ.

## 24/12/2026 · Rồng yêu thích, hộp thư gọn, túi có chấm "Mới"

- Hồ sơ rồng có nút ngôi sao. Rồng yêu thích có tab riêng trong đàn và không thả nhầm được: phải bỏ ngôi sao trước (D05). Máy chủ ghi nhớ, bản lưu v33 chỉ khi có ít nhất một ngôi sao.
- Hộp thư có nút dọn các thư đã nhận quà; thư còn quà luôn được giữ.
- Túi đồ đánh dấu "Mới" cho vật phẩm chưa xem lần nào, ghi trên máy theo từng tài khoản.

## 24/12/2026 · Xếp đội dễ hơn

- Màn chuẩn bị trận (S41): hàng rồng xếp con ra trận được lên trước, có bộ lọc theo nguyên tố và theo khắc chế.
- Kéo ô sang ô để đổi chỗ, kéo ra hàng rồng để cho nghỉ. Ô có mũi tên khắc chế, và phần trăm sức khỏe khi chưa đầy.
- Chạm rồng mờ thì thấy lý do; con đang giúp công trình có nút Gọi về ngay tại đó.
- Nút Mục tiêu mở bảng bốn lựa chọn kèm giải thích, thay vì bấm để xoay vòng.
- Còn thiếu: phản ứng nguyên tố (engine trận chưa áp dụng), thứ tự kỹ năng từng rồng.

## 24/12/2026 · Túi đồ dẫn đường

- Thẻ công trình đang xây có nút Tăng tốc: mở thẳng hộp dùng cho đúng việc đó, chọn sẵn món lớn nhất mà không phí (S23, S52 §4). Nút chỉ hiện khi trong túi có tăng tốc.
- Mỗi nguồn kiếm trong Túi đồ có nút Đi tới: đúng màn PvE, đúng tab nhiệm vụ, công thức, thành tựu hoặc quà cuộn tuần. Nguồn chưa tới được thì chỉ ghi tên.
- Nguyên liệu kể thêm những món làm ra được từ nó.

## 24/12/2026 · Tương phản cao và chế độ mù màu

- Cài đặt, tab Trợ năng có thêm hai công tắc (S55, UX07 §2). Tương phản cao: chữ phụ đậm như chữ chính, chữ trên thẻ đạt ít nhất 7:1, mọi nút, thẻ và công tắc có viền sẫm.
- Chế độ mù màu: thanh no gạch chéo, năng lượng chấm tròn, sức khỏe kẻ dọc; ô đường sắp lát đổi từ xanh lá sang xanh dương để khác hẳn ô sắp gỡ màu đỏ.
- Chưa có: hoa văn trong màn trận đấu.

## 24/12/2026 · Màn Tiến trình

- Tab nhiệm vụ Chính có thẻ mốc Nhà chính kế tiếp. Bấm vào thấy cấp đó cần bao nhiêu tài nguyên, bao lâu, còn thiếu gì, và mở ra những gì: công trình, đất, màn PvE, nghiên cứu, công thức, sức chứa đàn (S54). Hồ sơ thủ lĩnh cũng có lối vào.
- Chỉ kể những phần máy chủ đang mở. Đang nâng thì màn hiện giờ còn lại.

## 24/12/2026 · Hình tiến hóa trong Sách rồng

- Sách rồng có tab Tiến hóa: 60 hình bậc một xếp theo từng loài đã gặp, hình chưa đạt thì mờ, kèm chỉ số sẽ tăng và cách đạt (S53 §3). Loài chưa gặp chỉ được đếm, không lộ tên.
- Thả con rồng đã tiến hóa thì sách vẫn nhớ hình đó. Bản lưu chỉ lên v32 khi có hình không còn con nào mang.
- Chưa có: quà lần đầu đạt một hình, và bậc hai trở lên.

## 24/12/2026 · Tìm và lọc đàn rồng

- Màn Rồng có nút kính lúp: tìm theo tên, loài hoặc nguyên tố (gõ không dấu cũng ra), xếp theo cấp, độ hiếm, mới nhất hoặc cần chăm trước, lọc theo nguyên tố, trạng thái và tuổi (S30). Lựa chọn giữ tới khi tắt game.
- Hồ sơ rồng lật ‹ › theo đúng thứ tự đang xem. Thẻ rồng báo một việc đáng chú ý nhất: đói, kiệt sức, đang tiến hóa, đi xa hoặc bận.
- Đàn đông chỉ dựng 50 thẻ mỗi lượt, bấm để xem thêm.
- Chưa có: rồng yêu thích, vì máy chủ chưa lưu dấu này.

## 24/12/2026 · Cài đặt hiệu năng và giấy phép

- Cài đặt chia thành năm tab: Âm thanh, Hiển thị, Trợ năng, Ngôn ngữ, Hỗ trợ (S55).
- Tab Hiển thị có thêm chất lượng hình (Tự động, Thấp, Trung, Cao), 30 hoặc 60 khung mỗi giây, Tiết kiệm pin và Tự điều chỉnh hiệu năng. "Tự động" chọn theo bộ nhớ máy. Điện thoại mặc định 30 khung, máy tính 60.
- Khi cảnh 3D vẽ chậm, game hạ độ phân giải của cảnh từng bậc 100, 90, 85, 75%, mỗi bậc cách nhau ít nhất 10 giây, và thử nét lại khi máy đã ổn. Chữ và nút luôn nét. Godot không đọc được nhiệt độ máy nên game dựa vào số khung thật.
- Tab Hỗ trợ có mã người chơi để sao chép và trang giấy phép của Godot, thư viện đi kèm và hai phông chữ. Bản Android giờ mang theo giấy phép phông chữ.
- Chưa có: thông báo đẩy, tương phản cao, chế độ mù màu, gửi báo lỗi. Điều khoản và quyền riêng tư chưa đưa vào vì bản nháp còn nhắc tới nút xóa tài khoản mà game chưa có.

## 24/12/2026 · Bố cục đảo

- Lưu tới năm cách xếp cho cùng một hòn đảo rồi đổi qua lại, miễn phí, mỗi ngày đổi một lần (D03.21–26). Ô 1 và 2 có sẵn, ô 3, 4, 5 mở ở Nhà chính 10, 18 và 25. Vào từ nút "Bố cục đảo" ở màn Xây.
- Bố cục đang dùng chính là hòn đảo: di chuyển công trình là sửa bố cục đó. Đổi sang ô khác thì cách xếp cũ được giữ lại. Việc đang xây vẫn chạy, không mất hay thêm món nào.
- Công trình xây sau khi lưu, hoặc vướng đá và cây mới mọc, tự đứng vào chỗ trống gần nhất. Tài liệu ghi là không cho áp dụng khi thiếu công trình; làm vậy thì bố cục cũ thành vô dụng sau mỗi lần xây, nên máy chủ tự xếp. Đường và trang trí vướng chỗ thì về kho.
- Chưa có chế độ sửa bản nháp của ô không dùng: muốn sửa thì đổi sang ô đó, hoặc xếp đảo rồi lưu đè.
- Cờ `WINGS_LAYOUTS`, mặc định tắt, `play-local.mjs` bật sẵn. Bản lưu lên v31.
- Màn Xây không còn tràn ra ngoài khi có công trình cần ba loại tài nguyên.

## 24/12/2026 · Di tích bốn cấp và quà khám phá

- Di tích Cổng Lam có thêm cấp II, III và IV, mở bằng ba nghiên cứu "Tiếp cận di tích II", "Di tích III", "Di tích IV" (37/52 nút giờ dùng được). Đội địch lấy từ ải 15, 17 và 19. Thắng mỗi cấp lần đầu được 1.400, 1.900 và 2.700 vàng, trả một lần lúc trận xong; sau đó là trận tập. Thua không mất gì.
- Mức vàng do Duy Anh chọn, ghi ở `Backend/Shared/tools/ruin-tiers.json` vì thư mục GameData đang đóng băng cho P1.
- Rồng tới một nơi đặc biệt lần đầu thì đảo nhận quà ngay lúc tới: Đảo Đá Trắng 200 vàng, Di tích Cổng Lam 1.000 vàng, Đài Quan Sát Cổ 5 kim cương. Số này có sẵn trong `world_pois.json`, trước đây máy chủ chưa trả. Nơi đã tới từ trước không được trả bù.
- Vẫn sau cờ `WINGS_EXPEDITIONS` và `WINGS_RESEARCH`. Bản lưu lên v30.

## 24/12/2026 · Ngày lễ và tuần mừng bạn trở lại

- Sáu dịp lễ chạy song song với sự kiện tuần: Năm Mới, Tết, Rồng Đôi (14/2), Trung Thu, Đêm Hội Ma Rồng, Giáng Sinh. Chơi đủ một nửa số ngày của dịp lễ thì nhận một huy hiệu cùng một khung ảnh hoặc trang phục. Trong dịp lễ, Nhà chính bày một món trang trí ở góc trước.
- Vắng từ 30 ngày trở lên rồi quay lại thì có tuần Mừng bạn trở lại: mốc 1, 3 và 5 ngày cho một huy hiệu và hai món theo mùa đã lỡ. Cách nhau ít nhất 90 ngày. Không bù tài nguyên, không mời mua, không thông báo kéo về.
- Cùng cờ `WINGS_FESTIVALS`. Bản lưu lên v29.
- Thủ lĩnh có trang phục: Áo Dài Tết, Áo Choàng Phù Thủy (Halloween), Mũ Ông Già Tuyết (Giáng Sinh), Khăn Xuân và Khăn Len ở Hội Chợ của mùa Xuân Rồng và Đông Cực Quang. Mặc vào thì ảnh thủ lĩnh ở mọi màn đều đổi. Lớp vẽ sinh từ `generate-icons.mjs`.
- Bảng âm lịch trong GameData mới có Tết 2027–2028 và Trung Thu 2027–2029; năm khác thì hai dịp này không mở cho tới khi thêm ngày. Sinh nhật game chờ ngày ra mắt.

## 24/12/2026 · Sự kiện tuần và bộ trưng bày

- Bốn sự kiện nối nhau, mỗi cái một tuần từ thứ Hai (giờ UTC): Lễ hội Kiến Thiết, Mùa Sinh Sôi, Thử Thách Họ Rồng, Hội Chợ Mùa. Mỗi năm có 13 mùa; bốn mùa có lễ hội quay lại thì Hội Chợ đổi tên và huy hiệu, ví dụ Hội Đông.
- Mỗi ngày có làm một việc hợp lệ là ngày đó được tính, làm nhiều không thêm. Đủ 2, 4 và 5 ngày nhận một món. Quà chỉ là huy hiệu, khung ảnh và nền hồ sơ; không có tài nguyên, không làm rồng mạnh hơn. Quà đạt mà chưa nhận tự vào bộ trưng bày khi sang tuần.
- Màn Sự kiện có danh sách, bảy ngày trong tuần, ba mốc quà và lịch 4 tuần. Hồ sơ thủ lĩnh có tab Trưng bày để đeo và cất.
- `LIVEOPS_28D_V1` còn là đề xuất nên nằm sau cờ `WINGS_FESTIVALS`, mặc định tắt, `play-local.mjs` bật sẵn. Bản lưu lên v27 chỉ khi đã có sự kiện chạy.
- "Mảnh bộ miễn phí" trong tài liệu chưa có tên hay hình, nên tạm làm thành khung và nền theo mùa.
- Sửa: nút nhận quà cuộn có thể bị mờ khi còn món khác để nhận.

## 24/12/2026 · Xúc tác tăng trưởng dùng được

- Xúc tác tăng trưởng (`ITM_087`) nhận mỗi tuần từ trước nhưng máy chủ chưa có chỗ dùng. Giờ mỗi cái rút tối đa 30 phút, cả giai đoạn tuổi rút tối đa 25%, tổng mọi cách tối đa 50% (D06.29, `biology_rules.growth`). Dùng vô ích thì máy chủ từ chối, không trừ vật phẩm.
- Dùng từ Túi đồ (chọn rồng đang lớn) hoặc ngay trong hồ sơ rồng. Hồ sơ rồng non và thiếu niên ghi còn bao lâu thì sang tuổi kế tiếp.
- Thuộc P1 nên không cần cờ. Bản lưu lên v26 chỉ khi có rồng đang lớn đã dùng xúc tác; ảnh gửi cho client lên v26 khi có rồng đang lớn.
- Thư có quà ghi "Tự nhập kho sau N ngày" thay cho "Còn N ngày".

## 24/12/2026 · Hai quà tuần thêm

- Tab Tuần có thêm hai mốc theo D20-Detail §4: đủ 3 ngày hoàn thành nhận 8 Đá cường hóa (`WEEKLY_ENHANCE`), thắng 3 trận PvE có thưởng nhận 3 Sách kỹ năng (`WEEKLY_PVE_BOOKS`).
- Hai bảng này còn đánh dấu `proposal` trong GameData nên nằm sau cờ riêng `WINGS_WEEKLY`, mặc định tắt, `play-local.mjs` bật sẵn. Ảnh gửi cho client lên v25, bản lưu không đổi.
- Thưởng ngày và tuần đã làm xong mà quên nhận được gửi vào hộp thư khi sang kỳ mới, giữ 14 ngày (`completed_unclaimed_to_inbox`, cùng cờ). Đủ việc cho rương thì rương cũng gửi kèm và ngày đó tính là hoàn thành.
- Sửa: thư có quà quá hạn trước đây biến mất cùng quà. Giờ quà tự vào kho, thư chỉ có chữ thì xóa, và hộp thư giữ tối đa 100 thư, theo D11-Detail §6.1. Áp dụng cho cả P1, không cần cờ.
- Sửa: túi ghi Đá cường hóa có ở "Nhiệm vụ tuần" trong khi chưa nhiệm vụ nào phát. Giờ chỉ ghi khi máy chủ có mở.
- Chưa làm: Ấn cổ theo họ rồng, vì chỉ dùng cho tiến hóa EX còn khóa.

## 24/12/2026 · Cuộn thám hiểm

- Tám kỹ năng P2 cho đoàn thám hiểm: thu thập nhanh thức ăn, tinh thể, đá, vàng; chở thêm gỗ, đá hoặc mọi loại; bay về nhanh. Số liệu và điều kiện theo `skills.json` và `skill_effect_specs.json`, cộng với nghiên cứu tối đa +30% (`tech_bonus_cap`).
- Mỗi kỹ năng chỉ tính cho phần của con rồng có nó. Bay về nhanh lấy con giỏi nhất đoàn, không cộng dồn. Đoàn bị gọi về giữa đường cũng được bay về nhanh.
- Màn mới "Cuộn kỹ năng": nhận quà một lần của màn đã thắng, và mỗi tuần chọn 1 cuộn sau 5 trận PvE có thưởng (`WEEKLY_SCROLL_CHOICE`). Mở từ Việc cần làm và tab Kỹ năng của rồng.
- Màn gửi đoàn ghi kỹ năng nào đang giúp chuyến đi.
- Sửa: chi tiết cuộn trong túi ghi nguồn "Nhiệm vụ tuần" dù không nhiệm vụ nào phát cuộn. Giờ chỉ hiện nguồn máy chủ có thật.
- Cờ riêng `WINGS_SCROLLS`, mặc định tắt, `play-local.mjs` bật sẵn. Bản lưu không đổi; ảnh gửi cho client lên v24.

## 24/12/2026 · Trang bị bậc cao

- 30 công thức mới từ Ít gặp tới Sử thi, giá và điều kiện theo `recipes.json`. Mỗi món có 1–3 chỉ số phụ do máy chủ tung một lần; màn Chế tạo ghi rõ các chỉ số có thể ra và tỷ lệ từng mức.
- Ba món cùng ô, cùng độ hiếm ghép thành một món bậc trên, tới Nguyên thủy. Món chính giữ mã, chỉ số phụ và mức cường hóa cao nhất; ngọc về túi. Không tốn vàng, vì giá trong GCD 1.9 mới là đề xuất.
- Ngọc công, thủ, sinh lực khảm vào món từ Hiếm trở lên, tháo miễn phí. Số ô có tác dụng còn theo độ hiếm của rồng (D05-Detail §2).
- Nguồn: quà chế tạo tuần (xong hết việc ngày 3 ngày) và bản vẽ một lần (Nhà chính 5, thắng 5 màn PvE; dùng từ Nhà chính 10).
- Chỉ số phụ có tác dụng thật trong trận, khi giúp việc và khi hồi năng lượng. Riêng Tốc độ ghi rõ chưa có tác dụng. Chính xác chỉ giúp khi đối thủ biết né.
- Cờ riêng `WINGS_FORGE`, mặc định tắt, `play-local.mjs` bật sẵn. Bản lưu lên v23 khi đảo có món bậc cao. `--island-p1` nay tắt đủ mọi tính năng sau P1.
- Chưa làm: phân rã trang bị (chờ quyết định).

## 24/12/2026 · Bùa có tác dụng thật

- Sửa lỗi: bùa Sản lượng và bùa Tốc độ xây chế tạo được nhưng không làm gì. Giờ rồng đeo bùa giúp công trình hoặc giúp thợ thì được cộng đúng chỉ số của bùa, vẫn trong trần +50% sản xuất và +30% xây (D24.07, D24.15).
- Đeo hoặc tháo lúc rồng đang làm thì sản lượng đổi ngay.
- Hồ sơ rồng và màn Chế tạo nói bùa dùng để làm gì. Bùa Tốc độ ghi rõ hiện chưa có tác dụng, vì trận đấu chưa mô phỏng di chuyển.

## 24/12/2026 · Cuối tuần nghiên cứu

- Thứ Bảy và Chủ nhật đầu mỗi tháng (giờ UTC), nghiên cứu bắt đầu lúc này xong nhanh hơn 20%. Số lấy từ `event_catalog.json`, cộng cùng các khoản giảm khác và vẫn chặn ở 70% (D12.38, D20.35).
- Việc đang chạy giữ nguyên giờ. Việc đặt trước mà tới lượt trong cuối tuần thì cũng được giảm, kể cả khi người chơi đang vắng.
- Nút Sự kiện chỉ hiện trên đảo khi đang diễn ra. Lần đầu mở đảo trong cuối tuần có lời báo, chỉ một lần. Học viện có nhãn thời gian còn lại.
- Cờ riêng `WINGS_EVENTS`, mặc định tắt, `play-local.mjs` bật sẵn. Bản lưu không đổi phiên bản.
- Mới có một sự kiện nên dùng hộp nhỏ; danh sách hai cột của S76 làm khi có sự kiện thứ hai.
- Chữ cỡ 130% trên màn hẹp: nút Cài đặt không còn bị đẩy ra ngoài và tên công trình trong hàng chờ không bị cắt.

## 24/12/2026 · Đường nhập rồng 3D từ Blender

- Thả `DRG_xxx.glb` vào `Client/art/dragons/` là thành model trong game, có kiểm hướng, xương, số tam giác và cỡ ảnh. Tệp lỗi không ghi đè model đang dùng.
- Xuất được sáu khung xương mẫu để họa sĩ bắt đầu. Hướng dẫn ở [Nhập rồng 3D](Docs/NHAP-RONG-3D.md).
- Đã thử với một Rồng Mộc thử nghiệm xuất từ Blender, trên đảo và trong trận. Model trong game chưa đổi, vì chưa có tệp của họa sĩ.

## 24/12/2026 · Trứng, vật phẩm và trang bị có hình riêng

- 30 trứng theo màu và hoa văn của từng loài: chấm, vòng, sọc, vảy, trơn. Nhìn vỏ là đoán được loài sắp nở.
- Mỗi vật phẩm một hình. Đồng hồ tăng tốc tô phần mặt theo thời gian rút ngắn; cuộn kỹ năng có dấu tấn công, phòng thủ, hồi phục, khống chế hoặc việc đảo.
- 10 món trang bị khác nhau theo chất liệu thay vì chung ba hình.
- Sinh bằng `node Client/tools/generate-icons.mjs --write`; thêm vật phẩm mới mà chưa vẽ thì công cụ báo lỗi.

## 24/12/2026 · Rồng có cử chỉ riêng

- Người nhà gặp nhau thì bước sát lại cụng mũi. Bạn chưa thân hoặc cao thấp quá chênh thì cúi chào. Con nhút nhát quay mặt đi.
- Rượt nhau xong thì con đuổi rình rồi vồ, con chạy nhảy né sang bên, rồi cả hai cùng mừng.
- Ngủ cạnh nhau thì tựa vào nhau. Ngáp trước khi ngủ, vươn vai khi dậy. Con kiệt sức lê bước chậm.
- Con lười hay nằm ườn và đêm đến thì ngắm trời, con hiếu động đứng không yên. Đang đói mà chạm vào trong hồ sơ thì nó đòi ăn. Tiến hóa xong thì khoe hình mới.
- Số liệu cử chỉ đọc thẳng từ `animation_keyframes.json` (AN11, AN12). Bộ rồng này chưa có xương hàm nên ngáp vẫn ngậm miệng.
- Dáng ngủ nằm sát đất, và hết quầng đen quanh mắt lúc rồng nhắm mắt.

## 24/12/2026 · 30 loài rồng, mỗi loài một dáng

- Nặn lại cả 30 loài theo hồ sơ tạo hình: màu đúng `dragon_profiles.json`, mắt có màu riêng, miệng ngậm cười, không còn thè lưỡi.
- Mỗi loài có nét riêng ở đầu, lưng và đuôi: bờm rêu, mũ nấm trùm trán, gạc gỗ và râu rễ, cánh mây, sừng tia chớp, miệng núi lửa, tầng sa thạch, râu rồng sông, vành trăng, mang bạnh, vòng lông mặt trời, sừng san hô, bờm sóng, đôi ngà, cần đèn.
- Trong mỗi họ không còn hai loài chung kiểu đầu hoặc đuôi; có bài kiểm tra giữ điều này.
- Sửa ảnh nhỏ của con rồng đầu tiên bị trống ngay sau khi vào đảo.

## 24/12/2026 · Gia đình rồng quấn quýt nhau

- Rồng con đi theo sau bố mẹ khi cả hai đang rảnh, cả nhà đi theo bước con nhỏ nhất. Con ở xa thì tự chạy về bên bố mẹ.
- Bố mẹ, con, anh chị em và bạn đời nằm ngủ cạnh nhau.
- Hai con cùng lứa đang rảnh thỉnh thoảng rượt đuổi rồi cùng nhảy mừng. Khi sang chào, rồng chọn phía còn trống nên bớt chồng lên nhau.
- Mỗi con có tính cách riêng, nhận từ bố mẹ: điềm tĩnh, vừa phải hoặc hiếu động; nhút nhát, vừa phải hoặc thân thiện. Con hiếu động đi nhanh, ít nằm; con nhút nhát ít sang chào và lảng đi khi gặp bạn lạ. Xem ở hồ sơ rồng, thẻ Gen.
- Chỉ để nhìn, không đổi chỉ số hay công việc.

## 24/12/2026 · Ảnh nhỏ đúng hình từng con rồng

- Danh sách rồng, lai tạo, giúp việc, đội hình PvE, thám hiểm, cây gia đình và lúc nở dùng ảnh chụp từ chính con rồng ấy: đúng tuổi, hình tiến hóa và gen đã biết. Hai con cùng loài khác gen giờ phân biệt được bằng mắt.
- Sách rồng, lịch sử trận và rồng đã thả vẫn dùng ảnh chung của loài.
- Chụp sẵn 20 con sau khi vào đảo, mỗi lần một con, giữ tối đa 100 ảnh. Đang chờ chụp thì hiện ảnh loài.

## 24/12/2026 · Rồng có việc để làm trên đảo

- Rồng đang giúp sản xuất, giúp xây hay chăm Tâm đảo thì đi tới công trình ấy và làm việc ở đó. Kho đầy thì đứng chờ. Gọi về thì đi bộ về quanh tổ.
- Rồng rảnh đi dạo xa hơn, vòng qua nhà cửa, cây cối, trang trí và thích đi trên đường đã lát. Thỉnh thoảng nằm nghỉ, nhảy chơi, hoặc sang chào một con đang rảnh.
- Rồng mệt, đói lả hoặc đang tiến hóa thì nằm ngủ. Ban đêm theo giờ máy chủ, con còn dưới 60 năng lượng cũng ngủ.
- Thêm hai chuyển động ngủ và làm việc cho cả sáu bộ xương; rồng biết chớp mắt và nhắm mắt.
- Chỉ để nhìn (AN03): máy chủ, chỉ số và tốc độ hồi không đổi. Giảm chuyển động thì rồng hiện thẳng ở đúng chỗ, không đi.

## 24/12/2026 · Gen ngoại hình hiện trên thân rồng

- Mười gen ngoại hình trước đây chỉ là chữ, nay vẽ thẳng lên rồng ở đảo, hồ sơ và trận đấu: màu da, màu bụng, màu mắt, hoa văn sườn, hoa văn cổ và đuôi, vảy nổi, vảy viền màu, sừng dài hơn, chót đuôi to hơn, ánh sáng nhẹ lúc thong thả. Hai bảng màu cùng hiện thì rồng có yên màu dọc lưng và khoang ngang bụng.
- Rồng con hiện ngay từ lúc nở vì ngoại hình biểu hiện lộ sẵn; rồng gốc thì phân tích xong gen nào, gen ấy hiện ra. Gen chưa biết và gen thường giữ hình gốc của loài.
- Số liệu lấy từ `species_phenotypes.json`. Chỉ để nhìn: thân, chỉ số và chỗ chạm không đổi.
- Chưa làm: ảnh chân dung 2D trong danh sách vẫn là ảnh chung của loài. Chưa đo khung hình trên điện thoại thật.

## 24/12/2026 · Nhận thưởng thành tựu, đeo danh hiệu

- Màn Thủ lĩnh: bậc thành tựu đã đạt thì nhận được EXP thủ lĩnh và vật phẩm đúng số trong GameData, mỗi bậc một lần, tính cả việc làm từ trước. Một chạm nhận hết các bậc đang chờ của một chuỗi.
- Mỗi bậc cho một danh hiệu, giữ vĩnh viễn. Tab Danh hiệu để chọn một cái đeo dưới tên hoặc cất đi. Danh hiệu không cho chỉ số.
- Việc cần làm nhắc khi có bậc chờ nhận. Chuỗi Nhà tiến hóa hiện khi máy chủ mở tiến hóa.
- Cờ riêng `WINGS_ACHIEVEMENTS`, mặc định tắt, `play-local.mjs` bật sẵn. Bản lưu không đổi phiên bản.
- Chưa làm: ba thành tựu lẻ (đột biến, thắng trùm không mất rồng, đủ một họ) vì máy chủ chưa đếm; Đá hoàn nguyên nhận ở bậc 10 chưa dùng được vì chưa có hoàn nguyên tiến hóa.

## 24/12/2026 · Dự báo gen khi lai, bộ gen đầy đủ

- Nghiên cứu "Dự báo gen nâng cao" có tác dụng: chọn đủ đôi thì màn Lai tạo hiện khoảng tiềm năng mà khoảng 8 trên 10 rồng con rơi vào, và tỉ lệ từng kiểu ngoại hình. Chỉ tính từ gen người chơi đã biết (D07.42); gen chưa đủ thông tin thì nói rõ là chưa đủ.
- Nghiên cứu "Phân tích di truyền hoàn chỉnh" có tác dụng: rồng trưởng thành lộ hết bộ gen, kể cả gen ẩn. Tổng cộng 34 trên 52 nghiên cứu.
- Màn Lai tạo: đủ đôi rồi thì danh sách rồng (không chạm được nữa) nhường chỗ cho gen của đôi đó, không phải cuộn cột hẹp bên phải. Chạm vào bố hoặc mẹ để đổi.

## 24/12/2026 · Hàng chờ tiến hóa, phân tích tiềm năng

- Một rồng đang tiến hóa thì rồng khác xếp hàng được: trả đủ giá lúc xếp, tới lượt tự bắt đầu kể cả lúc vắng mặt, bỏ khỏi hàng nhận lại đủ (D08-Detail §7). Hàng có 1 chỗ, hai nghiên cứu Hàng chờ tiến hóa thêm mỗi cái 1 chỗ. Rồng đang bận thì nhường lượt cho rồng sau. Rồng xong mà chưa nhận hình thì đứng riêng, không chặn hàng.
- Nghiên cứu "Phân tích tiềm năng" có tác dụng: rồng trưởng thành lộ hết tám tiềm năng, không cần phân tích từng gen. Tổng cộng 32 trên 52 nghiên cứu.
- Bản lưu lên phiên bản 20 khi hàng có rồng. "Xuyên kháng" vẫn khóa vì nghiên cứu đứng trước nó chưa có thiết kế tác dụng.

## 24/12/2026 · Nhìn cả quần đảo

- Bản đồ quần đảo có nút "Toàn vùng" (hoặc chụm hai ngón) để thấy cả 24 điểm trong một khung; chạm chỗ nào thì phóng tới chỗ đó và chọn luôn điểm gần nhất.
- Khi nhìn toàn vùng có nút lọc theo tài nguyên và nơi có quái canh; điểm khác mờ đi. Chỉ có nút cho những loại đã khám phá, để không lộ trước.

## 24/12/2026 · Xếp hàng công trình mới

- Hết thợ vẫn chọn được công trình mới và chỗ đặt: nút trong danh sách đổi thành "Xếp hàng". Chỗ đất và tài nguyên được giữ sẵn, trên đảo hiện khung giàn giáo ghi "Đang chờ". Thợ rảnh thì tự xây, kể cả lúc vắng mặt. Bỏ khỏi hàng thì trả lại đất và đủ tài nguyên.
- Dùng chung số chỗ và cờ `WINGS_RESEARCH` với hàng chờ nâng cấp. Bản lưu không đổi phiên bản.

## 24/12/2026 · Khoảng tiềm năng từ lúc nở

- Rồng lai vừa nở đã cho thấy khoảng của từng tiềm năng, ví dụ "Tấn công: 4–8" (D07-Detail §7), thay cho dấu ?. Lớn lên hoặc phân tích gen thì hiện đúng số. Máy chủ rút khoảng một lần rồi giữ nguyên, nên xem nhiều lần cũng không đoán thêm được. Màn lai tạo và điều kiện tiến hóa cũng dùng khoảng này.

## 24/12/2026 · Chọn trang bị dễ hơn

- Chọn một món trong tab Trang bị thì thấy ngay hơn hay kém món đang mặc bao nhiêu. Danh sách trong túi xếp một cột nên đọc được đủ tên và chỉ số. Ô chưa có món nào thì có nút "Tới PvE" để đi kiếm.

## 24/12/2026 · Tiến hóa bậc một

- Hồ sơ rồng có thêm tab **Tiến hóa** (S38): hai nhánh Chiến đấu và Hộ vệ cho mỗi loài, xem trước hình, điều kiện đạt hay chưa, chỉ số và trần cấp tăng thêm. Bậc này cần Nhà chính 5, rồng cấp 15 từ tuổi thiếu niên và tiềm năng đủ mức; giá 1.500 thức ăn và 1.000 vàng, bốn giờ, theo đúng GameData.
- Mỗi lần một rồng, không tăng tốc được. Trong lúc đổi hình rồng nghỉ tại chỗ và không đói thêm. Dừng giữa chừng nhận lại một nửa và không mất lượt. Cấp, EXP, kỹ năng và kích thước giữ nguyên.
- Chủ dự án đã duyệt làm bậc một với **hình tạm**: rồng ngả màu theo bảng màu của nhánh, thêm mào và chót đuôi, viết gọn trong `Client/scripts/world/evolved_look.gd` để thay khi có model thật. Ảnh chân dung nhỏ trong danh sách vẫn là hình loài gốc.
- Chưa làm: bậc 2 trở lên, đổi nhánh, hoàn nguyên, thêm lượt, thành tựu tiến hóa. Tốc độ tăng theo nhánh chưa tính vì trận đánh chưa dùng tốc độ, nên màn hình cũng không hứa.
- Cờ riêng `WINGS_EVOLUTION`, mặc định tắt trên máy chủ, `play-local.mjs` bật sẵn. Tắt cờ thì rồng đang đổi hình vẫn xong và hình đã có vẫn giữ. Bản lưu lên phiên bản 19 khi có rồng đã hoặc đang tiến hóa.

## 24/12/2026 · Hành trình đảo, tách các nút biểu tượng

- Cốt truyện của đảo vào game: 5 chương, 25 nhiệm vụ và lời thoại đã viết sẵn trong GameData (S27). Mở từ tab **Hành trình** của màn Nhiệm vụ. Việc làm trước khi nhận nhiệm vụ vẫn được tính, chương chưa tới chỉ gợi ý cấp Nhà chính chứ không khóa, và cốt truyện không phải điều kiện nâng Nhà chính.
- Nhận thưởng xong thì nhân vật nói lời kết, rồi Rồng Mộc nói một câu chỉ thủ lĩnh nghe được, sau đó mới sang nhiệm vụ kế. Chạm lại nhiệm vụ đã nhận để nghe lại.
- Năm chân dung nhân vật vẽ bằng nét trong `Client/assets/npc`, theo khóa nhận diện của AI-ART-GUIDE §5.1; hình tạm cho tới khi có hình chính thức. Bản tiếng Anh của lời thoại chưa được người bản ngữ duyệt.
- Cờ riêng `WINGS_STORY`, mặc định tắt trên máy chủ, `play-local.mjs` bật sẵn. Tắt cờ thì ẩn tab và không nhận thêm thưởng; bản lưu không đổi phiên bản.
- Biểu tượng thu hoạch trên đảo có nền tròn, nhỏ lại khi nhìn xa và tự tách nhau thay vì chồng lên nhau. Chạm thẳng vào biểu tượng là thu hoạch. Cột nút bên phải thẳng một trục và thoáng hơn, hình trong nút tròn không còn chạm viền. Nút **Về bến** trên hải đồ chỉ hiện khi đã rời xa bến.

## 24/12/2026 · Khám phá xa hơn

- Hai nút nhánh Khám phá có tác dụng. **Thăm dò địa hình** mở khai thác các mỏ từ bậc 4 (Nhà chính 10 trở lên, theo `requires_tech` của GameData), gồm mỏ tinh thể với tốc độ khai thác bằng 1/24 (D11-Detail §4.3). **Tốc độ hành trình** giúp đoàn bay nhanh hơn 5/10/15%.
- Thiết kế chỉ ghi "tầm quét +1/2/3 ô". Cách làm: đoàn tới nơi thì các mỏ quanh đó trong vòng 2/3/4 ô cũng vào bản đồ, không phải cử rồng dò từng mỏ. Mỏ còn khóa theo Nhà chính thì chưa hiện.
- **Thao luyện đội hình** thêm nút **Đánh thử** ở màn chuẩn bị đội: máy chủ đánh 20 trận với đúng đội và chiến thuật đang chọn rồi báo thắng mấy trận. Không thưởng, không tính lượt, không mất gì.

## 24/12/2026 · Tiềm năng di truyền và phân tích gen

- Rồng con lai ra có tám tiềm năng riêng từ 0 tới 10, quanh mức trung bình của bố mẹ và không vượt ngân sách của độ hiếm (D07-Detail §2, §3.2). Sinh lực, tấn công, phòng thủ đổi chỉ số khi đánh; xây, sản xuất, khai thác, sức tải đổi số sao khi làm việc và thám hiểm. Tốc độ đã di truyền nhưng trận đánh chưa dùng tới. Rồng không phải rồng lai, và mọi rồng có từ trước, vẫn theo số của loài.
- Tab Di truyền chia tiềm năng thành Chiến đấu và Công việc. Rồng trưởng thành tự lộ bốn tiềm năng chiến đấu; phần còn lại hiện dấu ? cho tới khi phân tích gen. Màn lai tạo đặt cạnh nhau tiềm năng đã biết của bố và mẹ.
- Nghiên cứu **Phân tích gen cơ bản** mở việc phân tích một gen chưa biết (200 thức ăn nhân hệ số thời đại, 10 phút). **Phân tích phả hệ nâng cao** xem được gen ẩn của ngoại hình (gấp đôi). Mỗi rồng phân tích một gen một lúc, rồng vẫn làm việc khác bình thường.
- Cờ riêng `WINGS_GENETICS`, mặc định tắt trên máy chủ, `play-local.mjs` bật sẵn. Bản lưu lên phiên bản 17 khi có rồng hoặc trứng mang tiềm năng riêng.

## 24/12/2026 · Trang trí đảo

- Cửa sổ Xây có thêm tab **Trang trí**: 30 món gồm hoa, cây, đèn, tượng, cờ và đá cảnh của năm bộ Mộc, Sông, Núi, Gió, Sương (D03.27–29). Giá 50 tới 250 vàng, mỗi bộ mở theo Nhà chính cấp 1 tới 5. Chỉ để ngắm, không cộng chỉ số và không giới hạn số lượng.
- Đặt xong có thể đặt tiếp ngay ở ô kế bên. Chạm vào một món để dời hoặc cất vào kho; món đã cất đặt lại không tốn vàng.
- Có cờ riêng `WINGS_DECORATIONS`, mặc định tắt trên máy chủ, `play-local.mjs` bật sẵn. Tắt cờ thì không mua thêm được nhưng món đã có vẫn dời, cất và đặt lại được. Đây chưa phải Shop của D19: Shop vẫn chờ duyệt.
- Bản lưu lên phiên bản 16 khi đảo đã có món trang trí.

## 24/12/2026 · Rồng dạy kỹ năng, kỹ năng lao động có tác dụng

- Rồng biết một kỹ năng từ cấp 3 dạy được cho rồng cùng họ, giá 300 vàng nhân hệ số thời đại (D10-Detail §2). Rồng dạy không mất gì, rồng học bắt đầu từ cấp 1 và chưa trang bị. Cả hai phải đang rảnh. Tab Kỹ năng liệt kê luôn những gì học được từ rồng khác, cạnh các cuộn trong túi.
- Cần mẫn, Tay thợ và Thợ khéo giờ có tác dụng khi đang trang bị: cộng vào phần rồng giúp sản xuất (trần +50%) và giúp xây (trần +30%). Thợ khéo không giúp xây mới.

## 24/12/2026 · Tạm dừng công trình

- Bấm − khi chỉ còn một thợ thì công trình tạm dừng và giữ nguyên tiến độ (D04.19). Thợ rảnh làm việc khác, hoặc tự nhận cấp đang xếp hàng. Bấm **Làm tiếp** ở thẻ công trình hay ở Hàng chờ xây để đi tiếp từ chỗ dừng.
- Trong lúc tạm dừng, rồng giúp xây về nghỉ, không dùng được vật phẩm tăng tốc và xong miễn phí. Vẫn hủy được như thường.
- Bản lưu lên phiên bản 15 khi có việc đang tạm dừng.
- Danh sách rồng: tên dài được cả bề ngang của ô.

## 24/12/2026 · Mở rộng đảo

- Khi Nhà chính đạt cấp 5, 10, 18 và 25, biển báo hiện ở bãi biển để mở đảo từ 32 lên 40, 48, 56 và 64 ô mỗi chiều (D03-Detail §1, S20 §5.2). Cần tài nguyên và một thợ rảnh, từ 30 phút tới 24 giờ, kể cả lúc đi vắng. Công trình, đường giữ nguyên chỗ.
- Đất mới tự mở khi hết giờ, không cần chạm nhận. Chướng ngại mọc thêm ở vùng mới tới nửa giới hạn của cỡ đảo đó. Đang mở rộng thì viền vùng mới hiện quanh đảo.
- Bản lưu lên phiên bản 14 khi đã hoặc đang mở rộng. Mặt đất, bãi biển và cây được kéo giãn từ hình đảo sẵn có, không đổi cách vẽ của PR 392.
- Chưa làm: viền nhấp nháy, mở bảng này từ thẻ Nhà chính.

## 24/12/2026 · Nhiều thợ cùng làm một công trình

- Thẻ công trình đang xây có nút thêm, bớt thợ (S23): 2, 3, 4, 5 thợ nhanh gấp 1,65, 2,1, 2,4 và 2,6 lần một thợ (D04-Detail §2.2), nhân với phần rồng giúp và nghiên cứu. Đổi giữa chừng không mất tiến độ. Thợ được bớt ra tự nhận việc trong hàng chờ.
- Bản lưu lên phiên bản 13 khi có việc hơn một thợ. Sửa luôn: xong miễn phí một cấp rồi hàng chờ xây tiếp cùng công trình thì rồng giúp việc cũ về nhà trước, giờ xong của việc mới không còn bị tính lẫn.
- Chưa làm: rút hết thợ để tạm dừng (D04.19), thợ thứ tư và thứ năm (mở bằng kim cương).

## 24/12/2026 · Tự lát và gỡ đường

- Màn Xây có thẻ Lát đường (S24 §3): kéo một ngón để vẽ, hai ngón để dời đảo, chạm lại một ô để bỏ chọn, tối đa 64 ô mỗi lần. Không cần thợ, xong ngay. Mở sau bài lát đường của Hành trình đầu tiên.
- Giá mỗi ô theo thời đại, từ đất nện 10 vàng tới cẩm thạch 600 vàng (D03-Detail §3). Ô đã gỡ lát lại miễn phí và giữ vật liệu cũ; lát đè lên vật liệu cũ tốn nửa giá ô mới.
- Đường chặn chỗ xây như S24 §2.4. Bản lưu lên phiên bản 12 khi người chơi tự lát.
- Chưa làm: rồng ưu tiên đi trên đường, vì rồng hiện chỉ dạo quanh tổ; đặt công trình đè lên đường (thuộc chế độ sửa đảo P3).

## 24/12/2026 · Bụi rậm, cây đổ và đá trên đảo

- Sau bài "Lát 5 ô đường, dọn cây đổ" của Hành trình đầu tiên, đảo hiện 5 bụi rậm, 5 cây đổ và 3 đá lớn (D03-Detail §2). Chạm vào để dọn: tốn vàng, 30 giây tới 5 phút, nhận thức ăn, gỗ hoặc đá. Không cần thợ, dọn nhiều cái cùng lúc được.
- Cứ 12 tới 48 giờ mọc lại một thứ ở ô trống cách công trình và đường ít nhất một ô, không bao giờ quá 30 ô. Giá và phần nhận nhân theo thời đại; phần nhận chốt lúc bắt đầu dọn.
- Mọi số sinh từ GameData bằng `Backend/Shared/tools/generate-obstacles.mjs`; riêng tỉ lệ từng loại khi mọc lại lấy từ D03-Detail §2.2. Bản lưu lên phiên bản 11 khi có chướng ngại.
- Chưa làm: mở rộng đảo, tự lát đường ở chỗ mình chọn.

## 24/12/2026 · Đàn rồng tự ăn

- Rồng trên đảo tự ăn khi độ no dưới 25, ăn tới 75, đúng giờ cả lúc đi vắng (D06-Detail §2.4). Bật sẵn cho mọi đảo. Mỗi điểm no tốn 1, 2 hoặc 3 thức ăn theo tuổi, như cho ăn tay.
- Luôn chừa lại 20% ngưỡng bảo vệ thức ăn. Thiếu thức ăn thì rồng kiệt sức ăn trước, rồi rồng đói, rồng đang làm việc, rồng non, còn lại.
- Danh sách rồng có nút "Tự cho ăn" để chỉnh hai mức hoặc tắt (S32 §2.7). Rồng trong Khu bảo tồn không ăn. Tự ăn không cho kinh nghiệm và không tính vào nhiệm vụ cho ăn.
- Bản lưu lên phiên bản 10 khi cài đặt khác mặc định.

## 24/12/2026 · Hành trình đầu tiên

- Sau hướng dẫn, đảo luôn chỉ một mục tiêu kế tiếp trong mười mục tiêu (D02-Tutorial-Detail §4, S04 §5): dòng chữ góc trái dưới khi không có việc gấp, và một dòng có phần thưởng, nút Đi tới trong "Việc cần làm". Máy chủ đã có luật này từ trước, nay client Godot mới hiện ra.
- Bước hai làm được: lát 5 ô đường (50 vàng) và dọn cây đổ (50 vàng, 30 giây, được thêm 100 gỗ). Đường và cây hiện trên đảo 3D, không xây đè lên được.
- Xong bước thứ mười thì mở thợ xây thứ ba. Bước này là Nhà chính cấp 4 theo S04 §5, vì bản gốc cần Học viện thuộc P2.
- Chưa làm: tự lát đường ở chỗ mình chọn, gỡ đường, dọn các chướng ngại khác.

## 24/12/2026 · Thả rồng về tự nhiên, rồng đại diện

- Hồ sơ rồng có nút "Khác": đổi tên, đặt làm rồng đại diện, thả về tự nhiên. Đổi rồng đại diện phải chờ 24 giờ giữa hai lần; nó luôn ở trên đảo.
- Thả rồng nhận lại thức ăn và vàng theo tuổi, cấp và thời đại (D05-Detail §7), tối đa 20 con có thưởng mỗi ngày (D24.43). Phải nhấn giữ 2 giây. Trang bị về túi, sách rồng và phả hệ vẫn nhớ. Không thả được Rồng Mộc đầu tiên, rồng đại diện, rồng đang bận và con cuối cùng.
- Chưa làm: vật phẩm nhỏ khi thả rồng Hiếm trở lên, vì tài liệu chưa ghi danh sách món. Phân rã trang bị cũng chờ: hoàn 25% rồi làm tròn xuống thì đồ P1 (tốn 3 nguyên liệu) nhận về 0.

## 24/12/2026 · Rồng giúp xây

- Việc đang xây hoặc nâng có nút "Rồng giúp xây" (D04.20–23): nhanh thêm 10% tới 30% theo sao, cộng với nghiên cứu. Rồng non chưa giúp được, thiếu niên ba phần tư, rồng đói một nửa.
- Rồng tốn 6 năng lượng mỗi giờ. Mệt thì con khỏe khác vào thay, không có con nào thì thợ làm tiếp. Xây xong hoặc hủy việc thì rồng tự về; gọi về giữa chừng vẫn giữ phần đã nhanh hơn.
- Thanh trên cùng tự thu gọn khi màn hẹp và chữ lớn, để nút Cài đặt không bị đẩy ra ngoài lúc đang xây. Bản lưu lên phiên bản 9 khi có rồng giúp xây.

## 24/12/2026 · Rồng giúp việc và đặt tên rồng

- Thẻ công trình sản xuất có nút "Giao rồng" (D11.19–24). Mỗi sao làm việc của loài thêm 10% sản lượng; rồng non giúp một nửa, thiếu niên ba phần tư, rồng đói một nửa (D05-Detail §5, D06-Detail). Cộng với nghiên cứu và chuyên môn, vẫn không quá 100%.
- Rồng làm tới khi còn 20 năng lượng (đầy thì được 16 giờ), rồi con khỏe nhất đang rảnh tự vào thay. Không còn con nào đủ khỏe thì chỗ làm đợi con hồi tới 60. Kho công trình đầy thì rồng nghỉ, không tốn năng lượng. Đi vắng nhiều ngày cũng tính đúng từng ca.
- Hồ sơ rồng có nút "Gọi về" và "Đổi tên". Đổi tên miễn phí, cùng luật với tên thủ lĩnh, để trống thì về tên loài; Duy Anh duyệt ngày 24/12. Chưa có bộ lọc từ cấm: phải thêm trước khi người chơi khác thấy tên này.
- Chưa làm: bắt rồng mệt làm với 75% sức. Bản lưu lên phiên bản 8 khi có rồng được giao việc.

## 24/12/2026 · Dời công trình, hủy xây, tốc độ khai thác

- Thẻ công trình có nút "Dời chỗ": chạm ô trống rồi bấm Đặt. Miễn phí, việc đang nâng vẫn chạy; bỏ giữa chừng thì công trình về chỗ cũ. Dời Tổ rồng thì đàn đi theo.
- Hủy được việc đang xây hoặc nâng, nhận lại 50% (D04.27). Máy chủ đã có lệnh từ trước, nay client mới dùng tới. Việc sắp xong thì hiện "Xong ngay" thay cho nút Hủy.
- Nghiên cứu "Tốc độ khai thác" có tác dụng với đoàn thám hiểm và mở lối tới "Hiệu suất công trình", "Tối ưu sản xuất". Tổng cộng 24 trên 52.

## 24/12/2026 · Chuyên môn công trình và xong miễn phí

- Nghiên cứu "Chuyên môn công trình" (Nhà chính 5) mua được và có tác dụng: nông trại, xưởng gỗ, mỏ đá, mỏ vàng và mỏ pha lê chọn thêm sản lượng hoặc chứa nhiều hơn; Tổ rồng chọn ấp nhanh hoặc thêm chỗ trứng; Học viện chọn nghiên cứu nhanh hoặc xong miễn phí sớm hơn. Từ Nhà chính 18 mức tăng lớn hơn.
- Lần chọn đầu miễn phí và có tác dụng ngay. Đổi về sau tốn 20% giá nâng cấp và 2 giờ (6 giờ từ Nhà chính 18), không cần thợ; chuyên môn cũ chạy tới lúc đổi xong. Hủy đổi hoàn 50%.
- Nút "Xong ngay" hiện khi việc xây hoặc nghiên cứu còn 5 phút trở xuống (10, 15, 20, 30 phút theo cấp Nhà chính), không tốn gì. Ở đầu game hầu hết cấp nâng ngắn hơn 5 phút nên xong được ngay. Phần xây thuộc P1 nên luôn có; các phần khác đi cùng cờ `WINGS_RESEARCH`.
- Mọi số lấy nguyên từ GameData. Tổng mức tăng sản lượng không quá 100% (D24.15). Kho chưa có chuyên môn vì chưa có gì lấy được tài nguyên của đảo. Bản lưu lên phiên bản 7 khi có công trình đã chọn.

## 24/12/2026 · Hàng chờ xây

- Khi thợ bận, thẻ công trình có nút Xếp hàng. Tài nguyên giữ sẵn lúc xếp, bỏ ra trước khi khởi công thì nhận lại đủ (D04.35). Thợ rảnh tự nhận việc đầu hàng làm được, kể cả lúc người chơi vắng mặt.
- Hàng có 2 chỗ, thêm 3 chỗ từ ba nghiên cứu Hàng chờ xây. Bốn nghiên cứu mở thêm: ba nút đó và ô nghiên cứu thứ hai. Tổng cộng 20 trên 52.
- Chạm dải Thợ trên đảo để xem việc đang làm, đổi thứ tự hoặc bỏ khỏi hàng. Các cấp của cùng công trình luôn theo thứ tự; bỏ một cấp thì các cấp sau của nó cũng được trả lại.
- Đi cùng cờ `WINGS_RESEARCH`. Bản lưu lên phiên bản 6 chỉ khi hàng có việc.

## 24/12/2026 · Thêm bảy nghiên cứu có tác dụng thật

- Mua được thêm: Dinh dưỡng (rồng đói chậm hơn), Hồi năng lượng, Sức tải (đoàn khai thác chở nhiều hơn), ổ ấp thứ hai và thứ ba, Kháng chiến đấu, Hiệu quả chăm sóc (ấp và lớn nhanh hơn). Tổng cộng 16 trên 52. Mức tăng lấy nguyên từ GameData.
- Đói và hồi năng lượng tính theo đồng hồ máy chủ, nên mở game liên tục hay vắng mặt lâu đều ra cùng kết quả. Trứng đã vào ổ giữ giờ nở cũ; rồng đang lớn được rút ngắn ngay.
- Kháng chiến đấu cộng cho mọi nguyên tố, tổng kháng tối đa 60% (D24.34). Sức tải chỉ mở khi máy chủ bật thám hiểm.
- Hàng chờ xây chưa mở vì game chưa có hàng chờ, chỉ có số thợ. Slot nghiên cứu thứ hai đứng sau nút đó nên cũng chưa mở.

## 24/12/2026 · Lõi Đảo và bão băng

- Chạm Nhà chính, chọn Lõi Đảo rồi chăm lõi bằng một con rồng hoặc thủ lĩnh. Sau đó bão băng kéo tới: đưa tối đa năm rồng ra chống, hoặc trú. Chỉ khi người chơi chăm lõi mới có bão; thua hay lỡ không mất gì, thắng chưa có thưởng.
- Khi bão tới, đảo phủ màn xanh và tuyết (tắt tuyết khi bật Giảm chuyển động), có tiếng báo, và việc chống bão lên đầu danh sách việc cần làm. Đánh xong xem trận ngay và xem lại được.
- Trận bão dùng tạm kẻ địch của các ải đầu, máy chủ chưa có quái riêng. Không đổi số trong GameData.
- `play-local.mjs` bật sẵn, máy chủ vẫn tắt mặc định (`WINGS_SURVIVAL`). Chưa thử trên điện thoại thật.

## 24/12/2026 · Bản đồ quần đảo và thám hiểm (P2)

- Từ Nhà chính 3 có nút Quần đảo. Bản đồ 24 nơi, nơi chưa tới chỉ hiện dấu hỏi. Gửi rồng dò đường, khai thác mỏ bậc 1–3 hoặc đánh tập, và gọi về giữa chừng.
- Giờ tới, giờ về, năng lượng và hàng mang về hiện trước khi gửi, do máy chủ tính cho đúng đoàn đang chọn. Rồng đi xa không còn đứng trên đảo và không ra trận được.
- Sửa lỗi có từ trước ở mọi cửa sổ: đảo cập nhật đúng lúc ngón tay đang nhấn thì nút bị thay và cú chạm mất.
- Khác thiết kế S72: chưa có phóng to thu nhỏ, bộ lọc và la bàn; tên tiếng Anh của 24 nơi tự đặt vì GameData chỉ có tiếng Việt. Không đổi số trong GameData.
- `play-local.mjs` bật sẵn, máy chủ vẫn tắt mặc định (`WINGS_EXPEDITIONS`). Chưa thử trên điện thoại thật.

## 24/12/2026 · Học viện và nghiên cứu (P2)

- Từ Nhà chính 3 xây được Học viện. Màn nghiên cứu có bốn nhánh, năm thời đại, 52 nghiên cứu; một ô chạy và một việc đặt trước. Đặt trước chưa trừ tài nguyên, hủy cấp đang chạy hoàn 50%.
- Chín nghiên cứu có tác dụng thật: sản lượng thức ăn, vàng, gỗ, đá, tinh thể; tốc độ xây; kho tạm của công trình; tấn công và phòng thủ của rồng. Số còn lại ghi "Sắp có" và không cho mua, vì máy chủ chưa áp dụng tác dụng.
- Khác thiết kế S70: nhánh là tab, thời đại xếp từ trên xuống, để chuỗi nghiên cứu tiên quyết nằm trọn trên một màn cuộn.
- `play-local.mjs` bật sẵn Học viện, thêm `--p1` để chơi đúng bản P1. Máy chủ vẫn tắt mặc định (`WINGS_RESEARCH`), bản P1 kín không đổi. Phạm vi mới ghi ở [ADR 0015](Docs/adr/0015-pham-vi-sau-p1.md). Không đổi số trong GameData.
- Chưa có tăng tốc và hoàn thành miễn phí. Ảnh chân dung Học viện chụp từ model 3D, chưa có bản vẽ. Chưa thử trên điện thoại thật.

## 24/12/2026 · Thua trận thì biết vì sao

- Bảng thua ghi còn mấy kẻ địch, còn bao nhiêu phần máu, và gợi ý theo thứ tự: đổi mục tiêu, nguyên tố hoặc cấp, luyện ở màn đã thắng. Màn chuẩn bị giải thích mục tiêu đang chọn.
- Lý do: bot 30 ngày kẹt màn 12 từ ngày 3. Ở cùng cấp rồng, mục tiêu "Máu thấp nhất" thắng 96–99%, mặc định "Gần nhất" 35–47%. Không đổi luật trận, API hay số cân bằng.

## 24/12/2026 · Giọng rồng

- Chạm một con rồng trên đảo hoặc trong hồ sơ thì nghe giọng của nó. Chín nguyên tố có chín chất giọng; rồng non kêu cao, rồng lớn và to kêu trầm, các loài cùng nguyên tố lệch cao độ.
- Vẫn tổng hợp bằng `Client/tools/build-audio.mjs`, thêm khoảng 85 KB. Chưa có duyệt nghe của chủ dự án.

## 24/12/2026 · Hồ sơ thủ lĩnh, cây phả hệ

- Chạm ảnh thủ lĩnh trên đảo để mở hồ sơ: cấp, số rồng, Sách rồng, ngày chơi, mã người chơi và tiến độ bốn chuỗi thành tựu.
- Tab Di truyền có nút Xem phả hệ, vẽ ông bà, bố mẹ và con.
- Chưa nhận được thưởng thành tựu hay đeo danh hiệu vì hợp đồng P1 chưa có lệnh. Không đổi luật chơi, API hay GameData. Chưa xem trên điện thoại thật.

## 24/12/2026 · Quay lại đảo và xem nhanh

- Vắng hơn bốn giờ, đảo mở ra với hộp "Khi bạn vắng mặt": công trình đầy hàng, việc đã xong, rồng đói, và nút Thu hoạch tất cả.
- Chạm thanh tài nguyên để xem số chính xác và đường tới Kho. Hồ sơ rồng có nút sang con trước, con sau; rồng non có lời giải thích cách lớn nhanh.
- Máy ghi lần mở đảo gần nhất trong `user://visit.cfg`, chỉ để kể lại. Không đổi luật chơi, API hay GameData. Chưa xem trên điện thoại thật.

## 24/12/2026 · Bố trí lại nút và thông tin

- Màn Xây, Rồng, Lai tạo, Chế tạo và hồ sơ rồng hiện tài nguyên đang có ở thanh tiêu đề. Đang xây thì ô Thợ trên đảo kèm giờ xong sớm nhất.
- Giá, thời gian và lý do bị khóa đứng ngay trên nút chính. Nút đóng của thẻ công trình tách khỏi nút Nâng cấp.
- Chế tạo xếp món làm được lên đầu, món thiếu ghi số đang có trên số cần và có nút dẫn tới nơi kiếm. Lai tạo tô ô sẽ nhận rồng tiếp theo. Cài đặt chia hai cột Âm thanh và Hiển thị.
- Bỏ các dòng lặp: "Thiếu nguyên liệu" ở từng món, "???" ở từng loài, nút "Đã no", nhiều ô "Ấp trứng".
- Không đổi luật chơi, API hay GameData. Chưa xem trên điện thoại thật.

## 24/12/2026 · Việc cần làm và cỡ chữ lớn

- Màn Nhiệm vụ có tab đầu Việc cần làm: thu hoạch tất cả, cho ăn tất cả, nhận trứng nở, nhận thưởng, thợ rảnh, ô ấp trống, ải mới, thư. Thẻ góc trái trên đảo hiện việc đáng làm nhất.
- Mỗi nhiệm vụ đang làm có nút Đi tới. Nhận tất cả lấy hết thưởng của tab, kể cả nhiệm vụ vừa mở ra đã đạt. Tab Ngày và Tuần ghi giờ làm mới.
- Cài đặt có Cỡ chữ 100, 115 và 130%. Test đo tương phản màu chữ và thử màn 4:3.
- Dùng lệnh P1 đã có, không đổi luật chơi, API hay GameData. Chưa xem trên điện thoại thật.

## 23/12/2026 · Hiệu ứng kỹ năng, camera và cách đọc trận PvE

- Mỗi nguyên tố có hình riêng: lửa bùng, sét giáng, gai băng và đá, nước tóe, lốc xoáy, cột sáng, hố tối. Một chiêu gồm tụ lực, ra đòn, trúng và vết để lại. Đòn gần lao tới mục tiêu. Kỹ năng trúng nhiều con giờ là một lượt, không còn lặp tên trên từng mục tiêu.
- Camera tự lấy khung một lần theo đội hình và cỡ màn, nên trận một đấu một không còn nhỏ. Giữa trận vẫn không zoom; chỉ rung khi chí mạng và khi trùm vào pha, tắt khi giảm chuyển động.
- Trùm có vùng cảnh báo và dòng chữ trước mỗi pha, đúng `telegraph_seconds`. Thêm thanh máu tổng của địch, vệt máu vừa mất, ba nút 1×, 2×, 4× và dấu ✕ khi rồng gục. Sát thương cùng nhịp trên một mục tiêu được cộng thành một số.
- Hiệu ứng tách thành bốn lớp: công thức chiêu và phong cách nguyên tố trong `data/battle_fx.json`, hình vẽ trong `shaders/fx`, dàn cảnh trong `scripts/world/fx`. Nâng cấp theo [hướng dẫn](Client/scripts/world/fx/README.md), không phải sửa màn trận.
- Đòn mới nối tiếp từ dáng đang có nên rồng không giật về chỗ cũ; trúng đòn không cắt ngang đòn đang ra. Mọi hình được dịch sẵn lúc mở màn. Khi đông chiêu, máy chậm hoặc 4×, lớp phụ tự bỏ.
- Kẻ địch được gộp lưới để bù cho hiệu ứng mới. Đo ở trận năm đấu bốn: đỉnh lúc cả hai đội cùng mở màn là 390 lượt vẽ, trước khi làm hiệu ứng là 353.
- Không đổi luật trận, số liệu hay máy chủ. Chưa thử trên điện thoại thật; chưa có tiếng cảnh báo riêng cho trùm.

## 23/12/2026 · Nâng chất lượng giao diện

- Mọi cửa sổ dùng chung khung gỗ, nền giấy, nút có chân lún khi chạm và thông báo nền tối. Cửa sổ và thẻ có chuyển động ngắn, tắt hết khi bật Giảm chuyển động.
- Hồ sơ rồng hiện mô hình 3D xoay được bằng cách kéo. Bản đồ PvE là hòn đảo vẽ, màn chuẩn bị có màu theo vùng, kết quả trận có dải thắng hoặc thua. Màn trống có hình và nút dẫn đi tiếp.
- `check-live.mjs --ui` đo thêm vùng chạm, phần tử chồng nhau, chữ bị cắt và nội dung ra ngoài màn. `--stretch 0.4` kéo dài chữ 40% để thử.
- Không đổi luật chơi, API hay GameData. Chưa xem trên điện thoại thật.

## 23/12/2026 · Âm thanh, bản Android, màn 20:9 và tiếng Anh

- Game có nhạc đảo ngày và đêm, nhạc trận, tiếng biển và 21 hiệu ứng, đều tổng hợp bằng `Client/tools/build-audio.mjs` nên không vướng bản quyền. Cài đặt thêm Tắt hết âm thanh và Rung. Màn PvE có nhạc trận và tiếng đòn đánh.
- Xuất được APK arm64 khoảng 33 MB bằng `Client/tools/build-android.mjs`, có preset AAB. `play-android.mjs` cài lên điện thoại và nối máy chủ qua cáp USB. GitHub Actions mở game trên máy ảo Android.
- Sửa: nền tối không phủ vùng tai thỏ, nút Rồng và Xây lệch khỏi mép phải, tên nhiệm vụ tiếng Anh bị cắt, bàn phím ảo che ô nhập.
- Chưa có: thử trên điện thoại thật và duyệt nghe của chủ dự án.

## 23/12/2026 · Đổi tên game thành Wings to Light

- Tên hiển thị đổi từ tên cũ sang **Wings to Light**, dùng chung cho mọi ngôn ngữ và không dịch. Logo và biểu tượng là bản dựng tạm, chưa duyệt.
- Lúc đó mã nguồn, biến môi trường và gói Android còn giữ tên cũ; đã đổi nốt ngày 26/12/2026.
- Trên máy tính, client vẫn dùng thư mục dữ liệu cũ để không mất cài đặt và lệnh chưa gửi.

## 23/12/2026 · Đánh PvE trong client Godot

- Có bản đồ 20 ải, màn chuẩn bị đội, trận 3D, kết quả và lịch sử 10 trận. Client gửi đúng một lệnh `UI_pve_resolve`, rồi phát lại nhật ký máy chủ trả về; không tự tính sát thương hay thưởng.
- 25 loại kẻ địch và năm vùng sân đấu là hình dựng tạm bằng khối. Trận có tốc độ 1×, 2×, 4× và Bỏ qua; khi bật giảm chuyển động thì chỉ còn thanh máu và số.
- `check-live.mjs --pve` chơi hướng dẫn trên máy chủ có đồng hồ lùi ba ngày để rồng đủ tuổi, mở lại đảo với giờ thật rồi thắng ải 1 bằng cú chạm, đánh lại và xem lại. CI chạy bước này.
- Nút PvE trên đảo hiện từ Nhà chính cấp 3 như tài liệu UX01. Gợi ý phản ứng nguyên tố chưa hiện vì trận P1 chưa áp phản ứng.
- Chưa chạy trên điện thoại thật.

## 23/12/2026 · Chuyển client sang Godot 4 Standard, gỡ Unity

- `Client/` giờ là project Godot 4.8 Standard viết bằng GDScript. Đã chơi trọn hướng dẫn 11 bước, xây, nhận nhiệm vụ và nối lại sau khi mất mạng với `Backend/IslandServer` thật, bằng cả lệnh mạng lẫn cú chạm trên giao diện.
- Bản Unity nằm ở nhánh `archive/unity-client`. Luật C# mà máy chủ dùng chuyển sang `Backend/Shared/`, giữ nguyên nội dung luật; test đi kèm ở `Backend/Shared.Tests/`. Bộ kiểm thử C# của VS1 ở `Backend/vs1/Integration/`.
- GitHub Actions bỏ các job cần giấy phép Unity, thêm job Godot chạy miễn phí. Quyết định ghi ở [ADR 0014](Docs/adr/0014-client-godot-4-standard.md).
- Chưa có trong client Godot lúc đó: đánh PvE, ấp và lai ngoài hướng dẫn, trang bị, kỹ năng, túi đồ, thư, Sách rồng, chế độ vương quốc, âm thanh, model 3D chính thức và bản Android.
- Các mục nhật ký cũ hơn nói về Unity mô tả bản đã lưu trữ.

## 23/12/2026 · Đối chiếu Playtest 19:58 và bảo vệ bản lưu Windows

- Trước sửa, Editor đạt 35/35 màn, bước 4 tìm trứng qua 6/6 cấu hình. Đảo low/medium tối đa 84/117 draw calls, PvE 60/59. Giữ nguyên camera, UI và cân bằng.
- GC còn WARN. Đảo 335,5/255 B mỗi khung (100%), PvE 131/120,7 B (20,2/19,3%). Năm vùng đo riêng đều 0 B. Giảm tạo chuỗi, cấp phát danh sách khi dựng replay và mesh sân đấu. Bot lấy mẫu GC.Alloc riêng sau lượt chuẩn để truy nguồn trên luồng chính, giữ nguyên ngưỡng. Cần chạy lại Editor để đo hiệu quả.
- Bot Backend bị thiếu island.sav trong hồ sơ thử ngắt ghi Windows, seed 20261223. Tách xuất bản bản sao và thay tệp chính, kiểm tra staging dở dang, tệp bị khóa và thử lại. Vẫn báo lỗi khi thiếu tệp chính. Bổ sung kiểm thử hồi quy máy chủ.

## 23/12/2026 · GC đảo và PvE, tìm trứng, lộ trình luyện đội

- Mốc Windows sau #377 trong performance.csv lúc 18:43 là 84/117 draw calls, 334,4/251,6 B mỗi khung hình trên đảo (100% khung cấp phát). PvE 4× có 19,2%/19,9% khung cấp phát. Các tab hồ sơ đã đạt. Bước 4 kẹt ở 20:9 tiếng Việt kéo dài, kéo theo các bước 5–11.
- Dùng lại bộ nhớ tìm đường và bảng màu, giữ riêng đường đi của mỗi rồng. PvE chỉ xử lý sự kiện mới khi phát liên tục, dùng lại nhân vật khi tua. Có kiểm thử chi phí cấp phát, so sánh tua với tính lại và kiểm tra camera trôi chậm.
- Bot bước 4 chấp nhận camera còn cờ chuyển động nếu cả camera và vùng chạm ổn định 250 ms. Vẫn phải chạm trúng và nhận egg_found. Cập nhật lại report.md, performance.md mỗi lượt hoàn tất. Chạy Wings to Light → Kiểm thử → Chạy tất cả kiểm thử trên Windows để kiểm tra 20x9_vi_long và đọc số byte theo nhóm hàm. Chưa xác nhận GC ≤1% trên máy thật.
- Bot Backend sao chép hồ sơ ngày 30 vào thư mục thử riêng, đánh lại màn đã qua theo XP và hạn mức máy chủ, cho ăn và thử PVE_012 mỗi ngày tối đa 45 ngày. Đọc mục “luyện đội” trong Backend/QA/Playtester/out/report.md, phân biệt với bảng cấp giả định. Không sửa cân bằng, UI hay dữ liệu P1.

- [Lượt CI đầu của #378](https://github.com/nldanh13/wingstolight/actions/runs/51326545441/job/158562781561) đạt 16 kiểm tra Alpha, IslandServer.Tests và Bot Backend. Đội 8/8/6/7/5 thắng 6 lượt PVE_011 trong 2 ngày, nhận 6.900 XP cả đội rồi vượt PVE_012 ở cấp 9/9/7/8/6 với chiến thuật lowest_hp. Mở lại còn chiến thắng, bản lưu gốc không đổi. Đây là một lượt, không bảo đảm mọi đội đều qua ngày 32. Bot đo thêm 500 seed trước và sau mỗi ngày luyện trên bản sao.

## 23/12/2026 · Bóng rồng trên đảo, Bot hồ sơ và mô phỏng PVE_012

- Gom bóng tiếp xúc rồng vào một mesh động dùng chung vật liệu. Giữ vị trí, kích thước và màu ngày đêm. PlayMode kiểm tra thu nhỏ và khôi phục đàn, tái sử dụng mesh, ẩn bóng khi chuyển sang toàn cảnh.
- Tái sử dụng bộ đệm đồng bộ công trình, rồng và tìm nút. Bỏ cấp phát do tra cứu rồng, công trình và đếm việc xây. Bot thử từng nút hồ sơ với đảo mới, ưu tiên thử cho ăn, báo lỗi nếu nút biến mất và khôi phục chế độ hồ sơ của môi trường thử.
- Chạy `dotnet run --project Backend/QA/Playtester -c Release`. Khi gặp PVE_012, Bot lấy bản sao đội có tổng cấp cao nhất, chạy 500 seed chung × 4 chiến thuật × 5 kịch bản. Xem bảng thắng, thua, hết giờ trong `out/report.md`. Các mốc cấp giả định không chứng minh người chơi đạt được trong 30 ngày. Không ghi thưởng, sửa cân bằng hay thay UI.
- [CI của PR #377](https://github.com/nldanh13/wingstolight/actions/runs/51317774467/job/158532904512) đạt 16 kiểm tra, IslandServer.Tests và Bot Backend. Bot cày 90 phiên trong 30 ngày lên HQ16, rồng cao nhất cấp 8, thử PVE_012 410 lần chưa qua. Không vi phạm bất biến máy chủ.
- 10.000 trận riêng, mỗi chiến thuật 500 trận mỗi mốc. Đội gốc 8/8/6/7/5 và đội cấp 10 đều thắng 0/2.000. Cấp 12 chỉ đánh mục tiêu ít máu nhất thắng 412/500 (82,4%). Cấp 15 chiến thuật này thắng 500, đánh mạnh nhất thắng 4, bảo vệ đồng đội thắng 26, đánh gần nhất thắng 0. Cấp 20 thắng 2.000/2.000. Không trận nào hết giờ. Nên kiểm tra lộ trình huấn luyện trước khi đề xuất chỉnh màn.
- Kiểm tra cục bộ đạt khóa P1 và 114 JSON. Cần chạy Bot Unity trên Windows để xác nhận hồ sơ 16:9 và 20:9, so sánh draw calls, SetPass và GC trong performance.csv. Mốc medium trước sửa là 122 draw calls, chưa có số đo mới.

## 23/12/2026 · Hồi quy Bot P1 và ngân sách đảo

- Chiếu 9 loại công trình từ hai alias release, kiểm đủ 225 cấp. Giữ nguyên PVE_012 và toàn bộ GameData.
- Hành trình dùng lối đi khởi đầu 5 ô và cây đổ 30 giây. Ghi nhận hỗ trợ xây nông trại từ TUT_008, tính cả hồ sơ cũ. Mở hồ sơ rồng ghi DLY_05 một lần mỗi ngày UTC.
- Máy chủ quay cường hóa và seed trận. Capture v2 lưu seed nội bộ, công cụ replay vẫn đọc v1. Gate Alpha chạy thêm Bot Backend.
- Gom phần tĩnh trên đảo và bóng rồng/thợ. Bóng dùng tư thế nghỉ theo thân. Cần đo lại trên Unity (mốc Low 95, Medium 146, yêu cầu dưới 120).

## Những lần cập nhật gần nhất

### 23/12/2026 · Hướng dẫn làm art AI không trùng khuôn

- Thêm [hướng dẫn art AI](Docs/GDD-2.0/02-World-Art-Audio/AI-ART-GUIDE.md): prompt 4 lớp, bản sắc riêng cho 30 loài, 17 công trình, 4 NPC và 5 cổng duyệt.
- Màu và giải phẫu theo hồ sơ loài, tên NPC theo `LORE.md`. Bảng điểm lệch với bản gốc nằm ở mục 0. Không đổi `ART_BIBLE.md` hay GameData, chưa có art mới.

### 23/12/2026 · Kịch bản mới cho Hành trình đảo

- 25 nhiệm vụ cốt truyện có tên, lời mở và lời hoàn thành mới, xoay quanh một câu hỏi: ai dựng sẵn ngôi nhà và cái tổ? Mục tiêu, ngưỡng và phần thưởng giữ nguyên.
- Năm nhân vật có tên và tính cách (Bà Mây, Cả Đẽo, Thầy Lục, Ngàn, Giọng trong sương), dùng chung cho `LORE.md` và `09-STORY.md`. Tên là tên tạm, chưa tra trùng nhãn hiệu.
- Rồng Mộc nói một câu riêng sau mỗi nhiệm vụ. Nhận thưởng nhiệm vụ cuối chương giờ đọc hết thoại rồi mới sang chương kế; trước đây câu chốt chương bị bỏ qua.
- Bản tiếng Anh nằm trong gói chờ duyệt, client vẫn chỉ hiện tiếng Việt ở màn này. Máy chủ đảo vẫn từ chối lệnh nhận thưởng truyện, nên người chơi thật chưa nhận được.
- Kiểm thử PlayMode mới **chưa chạy trong Unity Editor**.

### 23/12/2026 · Bốn tab Hồ sơ rồng chạm được ngay khi mở

- Bot QA báo thiếu `dprof.tab.overview / genes / skills / gear` vì chế độ Đơn giản (mặc định) ẩn cả cột tab. Tên nút vẫn đúng.
- Sau hướng dẫn, cột tab hiện ở cả hai chế độ. Mặc định vẫn là Đơn giản theo `dragon_disclosure_policy`; "Chi tiết rồng" thêm chỉ số chiến đấu. Xem tab khác không đổi chế độ đã nhớ. Rồng bảo tồn vẫn chỉ có Tổng quan.
- Thêm ca PlayMode trong `UiMatteLayoutTests`. Ca này và bốn màn 12–15 của bot **chưa chạy lại trong Unity Editor**.

### 23/12/2026 · Khoảnh khắc nở trứng

- Nhận rồng giờ mở lớp phủ toàn màn thay cho hộp thoại: nền tối 65%, trứng lắc hai nhịp, ánh vàng ấm bung ra, chân dung rồng con hiện rồi tới thẻ tên, độ hiếm, nguyên tố và nơi rồng vào. Dài 2,5 giây, chạm bất kỳ đâu hoặc Back để tua.
- Đáy chỉ còn `Về đảo` và `Xem rồng`. Rồng vào Khu bảo tồn cũng mở được hồ sơ. Lai tiếp, tab Gen và Nuôi rồng đi từ màn Ấp trứng hoặc hồ sơ.
- Chưa có ô đặt tên: `dragon.rename` mới là đề xuất trong `ux_action_additions.json`, chưa có contract P1.
- "Giảm chuyển động" vào thẳng kết quả. Tiếng vỏ vỡ rồi tiếng chúc mừng (dùng lại cue lên cấp), mỗi tiếng một lần.
- Test C# ngoài Unity và các lệnh kiểm tra tĩnh đã chạy. `HatchingRevealTests` (PlayMode), phần nhìn và nhịp **chưa chạy trong Unity Editor hay trên máy thật**.

### 23/12/2026 · Cửa sổ game nổi, nút nổi khối và hình ảnh cho PvE, Tiến trình

- Màn con thu về 92% màn hình, khung gỗ viền kem, giấy có vân và bảng gỗ tiêu đề. Phía sau là đảo mờ tối 50%, chụp đúng một khung rồi tắt camera nên không vẽ 3D liên tục. Màn tạo thủ lĩnh giữ toàn màn.
- Nút và tab có chân nổi 3 dp, viền sáng ở cạnh trên và lún 2 dp khi nhấn, kể cả khi bật "Giảm chuyển động". Nút khóa nằm phẳng.
- PvE có nền bản đồ đảo và đường đứt nét cong; `Chuẩn bị` màu mật ong ghim đáy. Màn chuẩn bị có chân dung rồng đối đầu kẻ địch. Tiến trình có ảnh Nhà chính.
- Rút gọn câu chữ PvE, chuẩn bị trận, Tiến trình, Lịch sử đấu. Lịch sử hiện "Quặng thô" thay cho `ITM_010`.
- Icon, chip không còn bị kéo thành bầu dục (`UiImage` không báo cỡ ưa thích của sprite); vùng cuộn chừa lề để không cắt mép chữ; hộp Tài nguyên một hàng mỗi loại.
- Gồm cả phần sửa bố cục PvE, Nhiệm vụ của PR 359. `UiGameWindowTests` (PlayMode) và phần nhìn **chưa chạy trong Unity Editor**.

### 23/12/2026 · Bớt cấp phát bộ nhớ khi phát lại trận PvE

- Số sát thương, hồi máu và khắc chế bay lên lấy từ 24 nhãn tạo sẵn lúc mở màn, không tạo và hủy giữa trận. Chữ của cả trận (số, tên kỹ năng, đồng hồ, số địch còn lại) ghép một lần lúc mở màn.
- Tiếng đánh được dựng lúc mở trận thay vì ở đòn đầu tiên. Cảnh đảo đang bị che không còn tự làm mới mỗi giây; về đảo thì làm mới ngay.
- Đo ngoài Unity với trận mẫu PVE_004: phần tính chữ và diễn biến từ 59/270 bước có cấp phát (30,9 KB) xuống 0. Công thức và kết quả trận không đổi.
- Lần hai, theo báo cáo cấp phát trên 100% khung hình: hàng đợi chân dung rồng tạo một danh sách rỗng mỗi khung ở mọi màn, giờ dùng lại một danh sách. Nút BUG của bản thử tạo kiểu chữ mỗi lượt vẽ, giờ tạo một lần. Lớp hướng dẫn và thẻ hệ thống không ghép chuỗi mỗi khung.
- Nhịp máy chủ mẫu mỗi giây trên đảo không cấp phát khi không có việc nào xong. HUD, nhãn công trình vẫn dựng lại theo giây.
- Số đo thật của `pve_battle_4x` và `island_zoom` **chưa chạy lại**: cần mở Unity chạy Bot QA Playtest.

### 23/12/2026 · Tổng kiểm tra UI trước Alpha: tám màn P1

- Hộp thư, Kỹ năng và hộp Cường hóa: nút chính ghim dưới khung, không còn nằm cuối vùng cuộn. Huy hiệu số ở tab thư và nhãn "Đã thả" trong Sách rồng không đè lên chữ hay chân dung.
- Cài đặt: Điều khoản, Chính sách, Xóa tài khoản có viên "Mở ›" thay dấu › trơ. "Bỏ chọn" ở Lai tạo, "Tối đa" và "Tất cả cuộn" ở Túi đồ cũng thành viên phụ.
- Màu ô tăng tốc, bóng loài chưa biết và chữ "Chờ chỗ trống" về tông giấy ấm; viền đêm chuyển nâu nhạt; bỏ chữ "(Demo)" và "chip" trong bản tiếng Việt.
- `UiAlphaAuditTests` kiểm tám màn và các màn con ở 16:9, 20:9: chồng đè, nút ghim đáy, khung nút, từ tiếng Anh, chữ dài +40%. Bộ này **chưa chạy trong Unity Editor**.

### 23/12/2026 · Hiệu ứng nhẹ cho cảnh đảo và trận PvE

- Đảo: rồng đứng nghỉ thở và nhún nhẹ, nghiêng đầu vui khi được chạm hoặc cho ăn; khói mảnh từ ống khói Nhà chính; vòng hạt sáng xoay chậm trên công trình đang đầy hàng; vài cánh hoa, lá bay qua.
- PvE: tia trúng đòn theo màu nguyên tố, vòng sáng cho đòn khắc chế, dấu cộng xanh bay lên khi Nhựa sống hồi máu, mục tiêu chớp sáng, camera rung rất nhẹ khi tung kỹ năng hoặc khắc chế. Hiệu ứng chạy theo đồng hồ phát lại nên dừng, tua và 2×/4× vẫn khớp.
- "Giảm chuyển động" tắt khói, hoa lá, nhịp thở, hiệu ứng đòn, chớp sáng và rung. Hạt sáng báo đầy hàng vẫn hiện nhưng đứng yên.
- Dùng chung một lưới động và vật liệu sẵn có, không sửa shader. Ba màu mới đổi được theo skin: `smoke`, `harvest_glow`, `harvest_spark`.
- Hiệu ứng khắc chế chỉ hiện khi nhật ký trận có ghi khắc chế; bản phát lại từ máy chủ (replay_v1) chưa có dấu này.
- Đã chạy test C# ngoài Unity và các lệnh kiểm tra tĩnh. `IslandAmbienceTests` (PlayMode), phần nhìn và hiệu năng **chưa chạy trong Unity Editor hay trên máy thật**.

### 23/12/2026 · Khóa build Alpha P1 và tổng hợp Playtest 7 ngày

- Windows Alpha: chỉ Boot, Mono x64 non-QA, thư mục xuất mới trống, worker self-contained qua pipe với `--island-p1`. Cả client và worker chặn Lõi Đảo/hành quân, bỏ mọi biến môi trường WINGS_ khỏi tiến trình Alpha; không đóng gói Realtime và không in stderr thô khi publish lỗi. Hai menu Alpha từ chối define DEBUG/WINGS_ lưu cố định và tài nguyên QA còn sót. Pseudo-locale +40% vẫn chỉ biên dịch trong Editor.
- Android staging Alpha: IL2CPP ARM64, Vulkan/GLES3, ASTC, ngang; origin HTTPS công khai được xác thực, không mã mời đóng gói, giữ cùng hồ sơ khi nối lại. Chỉ staging Alpha mới có telemetry P1, xuất báo cáo cục bộ khi pause/thoát; chỉ ghi sau snapshot đảo hợp lệ. Bản trial thường vẫn chặn mạng, không telemetry.
- `node Client/tools/summarize-playtest.mjs "<thư-mục>" --days 7`: báo cáo VI tutorial 11 bước, thời gian trung vị và cỡ mẫu, phiên/ngày ước tính, PvE 20 màn (chưa xác nhận ≠ thua, bỏ replay riêng), FPS/RAM, nhóm lỗi. Đọc schema 1, bỏ Editor, trùng nội dung, báo tệp lỗi; không upload, không in tên tệp/dữ liệu thô. Theo [hướng dẫn 7 ngày](https://github.com/nldanh13/wingstolight/blob/archive/unity-client/Client/tools/ALPHA-7-DAY-TELEMETRY.md).
- Snapshot nguồn main + patch: GameData (gồm freeze), readiness baseline, toolchain, imports, LQA, hygiene, player IO, lifetime, culture, Unity API/6, Android isolation/permissions và 6/6 test report PASS. Hai gate phụ thuộc .NET thiếu SDK cục bộ; CI PR #362 đã PASS alpha-pre-release, client-core, check, slice-dto, DPAPI, Realm và closed-alpha soak 20 phiên/3 phút; Unity EditMode/PlayMode bỏ qua do thiếu license. Merge vào main: `1684af7e`. Không sửa UI layout, dữ liệu cân bằng hay freeze. Chưa có báo cáo từ tester, Unity build/PlayMode, APK/ADB, FPS thiết bị thật hoặc staging thật; chưa mở cổng Alpha production.

### 23/12/2026 · Bề mặt pastel 3D và sân PvE mềm hơn

- Chỉ sửa render 3D, không sửa HUD/màn UI, VFX, animation/rig, logic, catalog hay freeze. Built-in Linear giữ nguyên ánh nắng, ambient, fog và tier bóng hiện có.
- `WingsToLight/PaintedSolid`: diffuse ấm theo hướng/phần cao, rim nhẹ theo hướng nhìn, fill bóng, emission cửa sổ, 1 ForwardBase + 1 ShadowCaster có GPU Instancing. Dùng lại cache palette của WorldKit (1 material/màu, 1 cửa sổ dùng chung), giữ Standard fallback. Graphics Settings pin shader PaintedSolid và IslandBattle để Shader.Find không mất shader khi build; giữ instancing variants vì material tạo runtime. Không chuyển URP, không thêm Resources hoặc texture. Có thể tăng kích cỡ shader variant trong build, cần đo.
- Làm mềm normal trên tam giác đã có (ngưỡng 60°, giữ cạnh 90°, không weld/đổi đỉnh, mesh, submesh, collider); chỉ hình khối procedural đảo và các phần opaque của trận, không đụng marker/impact/bolt. Shader trận vẫn đổi vertex sRGB → Linear đúng một lần, giữ weight alpha=0 của cue không bị đổi ánh sáng, dùng key/fill/rim ấm độc lập thời gian đảo.
- Sân đấu: 1.728 tam giác nền như cũ nhưng màu theo vị trí đỉnh trùng nhau, rìa cát→cỏ olive mềm; thay mảng thô và nón cây bằng cụm bụi/đá/hoa tròn, giữ vùng di chuyển replay. Từ 41 xuống 21 cụm viền, 76 xuống 36 cụm ngoài, bỏ 155 tam giác speck trang trí. Nền trước/sau: 1 renderer, 1 submesh, 1 material arena, 1 pass màu; mô hình đảo trước/sau cùng số renderer/submesh/material cache, cùng bóng tiếp xúc và caster tier. Đây là số cấu trúc tĩnh, **chưa phải số draw calls hoặc RAM từ GPU**.
- Test mới: normal mềm và cạnh hộp, continuity nền, source shader/material budget; PlayMode so cache material và nền cua cát, chưa chạy Editor. GameData + freeze, asset-imports, toolchain, hygiene và static shader test PASS cục bộ; yêu cầu CI chạy .NET. Unity 6000.6.10f1 chưa render/compile shader trong môi trường này. Đo Frame Debugger/Profiler (cùng HQ, cùng góc camera, cùng replay PVE_004, 30 FPS; Windows, Vulkan và GLES3), kiểm màu LCD/OLED và shadow tier trước nghiệm thu. Không có ảnh frame nguồn `image_53e2a3` trong lượt này, chỉnh theo mô tả/source. Medium vẫn dùng hard realtime shadow nhẹ + contact shadow mềm, High soft, Low blob, chưa đo răng cưa thật.
- CI PR #365 (commit 8ab8108b): 15/15 static gate, 976 .NET pass / 2 skip, 8 Node test pass, IslandServer/Realtime/Realm integration và closed-alpha soak 20 phiên/3 phút PASS; Unity EditMode/PlayMode bị skip do thiếu license. Đã hợp nhất nhật ký với thay đổi song song từ #363/#364, giữ toàn bộ code VFX/UI của main; chạy lại gate trên head tích hợp.
- Kiểm tra lại head tích hợp `104c3826`: [GameData và tài liệu](https://github.com/nldanh13/wingstolight/actions/runs/51291501721) và [Realm/closed-alpha](https://github.com/nldanh13/wingstolight/actions/runs/51291501727) đều PASS; Unity runner không có license. Ba gate yêu cầu và 2 test shader nguồn PASS cục bộ trên snapshot tích hợp. Giữ ghi chú QA/VFX/UI mới của main.

### 23/12/2026 · Sửa lỗi biên dịch CS0111 ở IslandWorld

- PR #370 thêm `LateUpdate` vào `IslandWorld.cs` trong khi `DragonVisitPreview.cs` (cùng lớp partial) đã có sẵn một hàm. Nay chỉ còn một `LateUpdate`: gộp lại cụm công trình rồi gọi `FollowVisit` để camera theo rồng đi thăm, giao hàng.
- Biên dịch thử ngoài Unity bằng thư viện tham chiếu cũ hơn: tái hiện đúng CS0111 trước khi sửa và hết lỗi sau khi sửa. **Chưa chạy trong Unity Editor.**

### 23/12/2026 · Sửa AudioListener và giảm draw call đảo (QA island_zoom)

- QA Windows báo island_zoom Low 222 draw / 100 SetPass, Medium 525 / 183; mục tiêu bắt buộc dưới 120 draw ở cả hai tier. Chỉ đổi render 3D, sở hữu listener và kiểm thử, không đổi ánh sáng, scene layout, animation, VFX, game rules hoặc freeze.
- MainAudioListener đặt đúng một listener trên Main Camera lúc Boot (cả local/Android fail-closed), đảo và QA stage. Tắt listener cũ trước khi bật mới; Camera render có thể tắt khi mở màn con nhưng listener vẫn hoạt động. AudioDirector/IslandBattleAudio không tự thêm listener; bot giữ Main Camera khi đổi đảo/trận và thu cảnh báo audio listener, không lọc bỏ lỗi.
- MeshKit islandShadow dùng 1 submesh, 1 material palette chung cho mỗi phần procedural thay cho N submesh/màu; màu đỉnh sRGB→Linear đúng một lần, cửa sổ giữ tint/emission theo đêm qua cờ alpha. Cache mesh theo shape + palette (gồm highlight; không nhân material theo actor); shader fallback/preview giữ đường cũ. Có thêm bộ nhớ mesh biến thể, cần đo peak RAM Android.
- Mesh.CombineMeshes gộp body công trình tĩnh và contact shadow thành tối đa 4 cụm mỗi loại; giữ collider và transform gốc, bỏ body nhập FBX hoặc đang pop nâng cấp khỏi batch, dựng lại chỉ khi mesh/transform/thành viên đổi. Giữ gradient/rim, shader caster, ánh nắng và contact shadow; không thêm renderer theo đá/cây/hoa vì GroundDetails/Nature/ShoreRocks vốn đã gộp. Vòng chọn công trình dùng chung vật liệu palette thay cho một material mỗi nhà.
- Cổng bot: >=120 là FAIL cho island_zoom cả Low/Medium; không đọc draw counter cũng FAIL; đọc lại SetPass từ CSV baseline để cảnh báo hồi quy. Test mới: cache/màu cửa sổ, collider và batch, listener khi camera render tắt, cổng 119/120 + baseline SetPass (.NET và Unity).
- Trên snapshot có main #367 + patch: asset-imports 89 ảnh/0 audio PASS, culture PASS, GameData 114 JSON + freeze PASS, toolchain/hygiene/Unity API/6/lifetime PASS, 3/3 test Node shader PASS. Không có Unity Editor/license hoặc thiết bị trong môi trường làm việc; chưa đo lại FPS/draw/SetPass thực, chưa xác nhận dưới 120. Chạy lại Wings to Light → Kiểm thử → Chạy tất cả kiểm thử trên Windows, giữ baseline cũ và so hai dòng island_zoom trong performance.csv, kiểm màu/đêm/chọn/nâng cấp/zoom và tiếp tục đo Vulkan/GLES3.

### 23/12/2026 · Sửa 5 lỗi bố cục thấy trên ảnh chụp Unity

- Nhiệm vụ: cột thưởng rộng theo dòng dài nhất, nút Nhận còn 104 dp, icon thưởng cuối không còn nằm dưới nút.
- Kết quả PvE: đáy hộp luôn hai cột bằng nhau (Về đảo bên trái, việc chính bên phải) và ghim cả khi chữ phóng to; "▶ Xem lại" và hành động thứ ba (Đổi đội, hoặc Đánh lại khi có Màn kế tiếp) lên hàng tiêu đề.
- Bản đồ PvE: vạch nối chỉ chạy giữa hai mép nút, nhãn NC ở màn 6, 11, 16 lệch khỏi vạch dọc, màn khóa có nền tròn kem xám, hai nút của thẻ nằm trong chân thẻ riêng.
- Chuẩn bị: ô trống là thẻ kem sáng viền nét đứt. Trận đấu: sân chạm hai mép vùng an toàn, Bỏ qua là viên phụ 48 dp như Tạm dừng.
- Thêm 5 test PlayMode trong `UiPveHatchFeelTests`. Chưa chạy Unity.

### 23/12/2026 · Màn khởi động, điều khoản và popup mạng cho Closed Testing

- Từ lúc mở icon tới khi vào đảo dùng chung một khung giấy ấm: logo, việc đang làm, thanh tải. Thêm màn điều khoản lần đầu, trang đọc Điều khoản và Chính sách trong app, luồng yêu cầu xóa tài khoản ba bước (chỉ tạo nội dung để sao chép, chưa gửi vì chưa có máy chủ nhận).
- Popup Đang nối lại, Mất kết nối, Xung đột phiên và Bảo trì dùng chung `SystemCard`, nền tối 55%. Dưới 3 giây chỉ có chấm góc. Chi tiết: [S01 §3a](Docs/GDD-2.0/06-UX-UI/screens/S01-system.md).
- `PlayerError` là chỗ duy nhất đổi mã lỗi sang chữ VI/EN; mã lạ dùng câu chung. Không còn mã lỗi hay URL máy chủ trên giao diện người chơi.
- Đã chạy test C# ngoài Unity, các lệnh kiểm tra tĩnh và biên dịch thử bằng Roslyn. `UiSystemFlowTests` và phần nhìn **chưa chạy trong Unity Editor**.
- Còn cần: duyệt câu chữ pháp lý, trang web công khai cho chính sách và xóa tài khoản, email liên hệ.

### 23/12/2026 · Phòng duyệt Art 3D và Art Brief cho Alpha

- Menu **Wings to Light → Kiểm thử → Mở phòng duyệt Art**: scene tạm dùng đúng camera, đèn, sương, cỏ và bóng của đảo, có lưới ô đất 1 × 1, 2 × 2, 3 × 3, 5 × 5. Kéo prefab hoặc FBX vào để xem cỡ, pivot, LOD, ngày/đêm và bấm thử clip. Scene không có tệp nên không vào bản build.
- Bảng PASS/FAIL cho LOD, pivot, kích thước, texture ASTC, vật liệu, socket, clip, tệp dùng chung giữa các nhóm và script tạo bản sao vật liệu. Chỉ model PASS mới đánh dấu được cho Alpha (`Client/tools/alpha-art.json`); sửa tệp sau khi duyệt thì dấu hết hiệu lực.
- [Art Brief](Docs/ART-BRIEF-ALPHA.md): 6 công trình, 5 Lâm long, 12 âm hiệu ứng, kèm cỡ, màu, số tam giác và tên clip.
- Chưa có tệp art nào nên `approved_assets` vẫn là 0. Game mới có một chỗ model cho cả họ Lâm long, chưa theo từng loài. Chưa chạy trong Unity.

### 23/12/2026 · Móc nối âm thanh P1, Cài đặt âm và đánh bóng hướng dẫn

- Một bộ phát chung (`AudioDirector`) cho chạm nút, mở/đóng bảng, thu hoạch, bắt đầu và xong xây, cho ăn, lên cấp, trứng nở, vào trận, thắng, thua. Âm gameplay chỉ phát sau biên nhận. Mỗi khung hình tối đa hai âm, cùng loại phải cách nhau một khoảng ngắn, 8 nguồn phát cố định.
- Chưa có file âm cuối: slot trống im lặng, không lỗi. Editor và bản desktop có tiếng tổng hợp giữ chỗ; **bản Android im lặng** cho tới khi gán clip đã duyệt vào `AudioBank`. Nhạc nền có slot đảo ngày, đảo đêm, trận và chuyển mờ dần.
- Cài đặt → Âm thanh: kéo thanh nghe ngay, thả tay mới lưu; thêm dòng Rung (bật/tắt, vì Android không cho chỉnh mức). Tiếng rồng kêu theo thanh Giọng rồng.
- Hướng dẫn: câu nói cao theo chữ và không đè lên vùng sáng, bàn tay lật lên khi đích sát đáy, đích ngoài khung thì camera quay về, không phủ khi đang mở màn khác. Ba câu ở bước xây, thu hoạch, cho ăn nói rõ việc cần làm; D02-Tutorial-Detail §3.1 (đang khóa pin) vẫn giữ câu mẫu cũ.
- Thêm `AudioAndCoachTests` và `UiAudioTutorialTests` (PlayMode, đi hết các bước, có chữ dài +40%). Chưa chạy Unity.

### 23/12/2026 · Màn PvE, kết quả, ấp/lai và phản hồi "đã tay"

- Bản đồ PvE ghim nút dưới thẻ và vừa bốn hàng ở 16:9; nút vàng duy nhất của cụm này là **Bắt đầu trận** (trước ghi "Đánh"). Năm thẻ đội hình cao bằng nhau, nguyên tố và cấp đứng đầu thẻ.
- Kết quả trận: bảng ba cột Gây · Nhận · Hồi máu, mỗi cột một thang đo, XP nằm cùng hàng với rồng; hàng nút ghim dưới hộp. Không chấm MVP. Số liệu vẫn lấy từ nhật ký trận, không đổi cách tính.
- Ấp trứng còn một nút vàng mỗi lúc; hộp rồng nở đặt chân dung cạnh thông tin. Lai tạo ghim giá và thời gian ngay trên nút xác nhận.
- Phản hồi chỉ chạy sau biên nhận: thanh tài nguyên nảy khi số bay tới (Game Feel §3), chân dung nhún và tim bay khi cho ăn hoặc lên cấp, thanh XP chạy 350 ms, phần thưởng và rồng nở hiện từng nhịp. Giảm chuyển động thì hiện ngay.
- Thêm `UiPveHatchFeelTests` (PlayMode, có chế độ chữ dài +40%) và một test mô hình. Chưa chạy Unity.

### 23/12/2026 · Chuẩn hóa giao diện lì ấm cho HUD đảo và các màn con

- Chỉ sửa UI của Client. Header màn con cố định 52 dp; nền tối sau popup là 55%; nút lọc, sắp xếp, đổi chế độ là pill kem lì viền nâu nhạt; ô Kỹ năng, Trang bị, Bố mẹ bỏ viền, dùng nền kem đậm hơn một tông.
- Mỗi màn danh sách chỉ một nút vàng mật ong: Nhiệm vụ (Nhận tất cả), Xây (thẻ xây được đầu tiên), Cốt truyện (nhiệm vụ nhận được đầu tiên).
- Phần thưởng dùng huy hiệu tròn thay ô chữ XP/S ở Nhiệm vụ, hộp thưởng, thư và hiệu ứng bay. Túi đồ tối đa 4 cột lấp đầy khung. Sách rồng có chip tiến độ cạnh tiêu đề, thẻ cùng cỡ, tên không rớt lẻ chữ. Hồ sơ rồng chia 32/16/52%, chân dung một khung, dòng danh tính ba phần, ô kỹ năng có biểu tượng.
- Thêm `MatteUiModelTests` (EditMode) và `UiMatteLayoutTests` (PlayMode). Test .NET của Core/Domain và các bộ kiểm tra Node đạt. Chưa chạy Unity: cần chạy PlayMode và nhìn lại các màn ở 16:9 và 20:9.

### 23/12/2026 · Android Alpha P1 — HTTPS/WSS staging candidate

- Thêm build riêng cho Android P1, chung campaign/Boot/UI đảo, chỉ nhập origin HTTPS công khai lúc build và mã mời bí mật lúc chạy. Phòng `island_p1`/worker `--room-p1` duy nhất, tắt Core/Expeditions kể cả biến môi trường thử nghiệm; không Realm, không local backend, không takeover. Hai origin phải cùng một profile/instance. APK trial thường vẫn fail-closed, không đổi freeze/gate/balance, không chỉnh Look-Dev/Art Brief.
- Kết nối sau lỗi 2/4/8 giây; chỉ failover khi không có phản hồi hoặc lần thử tiếp theo sau lỗi WSS/proxy. Khóa ghi lúc mất kết nối/pause, đọc state UID/sequence/revision trước; lưu đúng envelope qua native Android Keystore/CAS no-backup, không lưu mã mời. Giữ request_id cũ, không phát sinh giao dịch mới khi chưa sync.
- Menu Android Alpha staging: ARM64 IL2CPP, Linear, Vulkan → GLES3, ASTC, landscape, Internet, không BUG/QA/Development, restore setting/asset tạm. Mở khóa các khối code campaign hiện có qua compile define riêng (không đổi nội dung UI/audio/art).
- Workspace: GameData/check-all 114 JSON + freeze đạt, toolchain/asset import/Unity source/culture/Android isolation đạt; dotnet SDK thiếu (127), npm cache thiếu dependency và npm test không nạp được SDK. Thêm ca C# fault trước/sau commit harvest/build/PvE và Node staging admission/reconnect; CI PR #354 (commit f377bbbb7866): Pre-release 15/15 + đúng lệnh dotnet run đạt (PASS staging origin/2-4-8s, fault model harvest/build/PvE, room P1 và FTUE/replay); bước npm test Backend/Realtime cũng đạt. Hai workflow phụ ban đầu bị chặn do tạo global.json đã tồn tại; dùng SDK 8 thông qua lock đã commit, không đổi global.json, chạy lại CI. Unity workflow bỏ EditMode/PlayMode vì thiếu UNITY_LICENSE. Chưa có APK, HTTPS/WSS thực tế hoặc thiết bị; không tuyên bố Alpha đạt. [Hướng dẫn staging và APK](https://github.com/nldanh13/wingstolight/blob/archive/unity-client/Client/tools/ANDROID-ALPHA-STAGING.md).

### 23/12/2026 · Staging Alpha P1 kín — vận hành và checklist Play (#355)

- Bổ sung mode Realtime `WINGS_DEPLOYMENT=alpha-p1` riêng (allowlist SHA-256, ≤50 hồ sơ, một worker/profile, không Realm, bucket chống spam, chỉ health aggregate nội bộ). Không thay UI P0, manifest, freeze hoặc cân bằng. Realm Compose vẫn dev-only.
- [CI backend](https://github.com/nldanh13/wingstolight/actions/runs/51253175194): IslandServer.Tests Release đạt; Realtime 6/6, Realm 86/86 (không skip, PITR đúng mốc đạt). [GameData](https://github.com/nldanh13/wingstolight/actions/runs/51253175178) đạt, local 114 JSON; policy/backup local 2/2; môi trường local không có .NET/Colyseus/pg nên test tích hợp chạy trên runner.
- P1 thật (fixture loopback): 20 phiên/180s/1.200 reads, p95 đọc 11,85ms, ghi 113,85ms; backup/restore 61 tệp/20 hồ sơ, tất cả cùng UID/receipt; drain 0 room/worker/socket. RSS Node 89,71→84,14 MB (đỉnh 90,26 MB), worker tổng 1.051,97→1.205,07 MB (đỉnh 1.220,02 MB). Chưa kết luận không leak trong 3 phút. Realm thử riêng 20/180s, 1.200 reads, p95 34,2ms, PostgreSQL 1–16 kết nối, sau host exit về baseline, resume đúng 20 UID/receipt.
- Runbook [Staging](Docs/ALPHA-P1-STAGING.md), [Google Play](Docs/GOOGLE-PLAY-ALPHA-CHECKLIST.md). API 36, ký ngoài repo, Data Safety, Closed track, kiểm BUG/chữ +40% là gate bàn giao. Chưa dựng TLS Internet, chưa đo 50 phiên lâu dài/máy thật hoặc xuất AAB/chứng nhận Store. Giữ các mục UI/art do luồng khác cập nhật độc lập.

### 23/12/2026 · Hiệu năng và telemetry Alpha chơi thử 7 ngày

- LOD 15 Hz: ngưỡng vào xa >110, trở gần ≤100; rig FBX ngừng evaluate ngoài viewport, giữ đồng hồ tư thế và đồng bộ pha khi trở gần. DRS policy 100/90/85/75% giữ khoảng cách đổi, loại mẫu nền, reset trạng thái khi disable và đợi nhịp khi resume; không đổi Settings UI. Bỏ collision/raycast nhãn ngoài viewport hoặc nhãn đã ẩn; PvE replay tái dùng frame/card/HP buffer và chuỗi đồng hồ, quantize render texture 16 px, không thay BATTLE_TX_V1 hay thưởng.
- Chỉ menu Alpha P1 Windows / Editor: thêm collector cục bộ qua biên nhận terminal, mask 11 bước (TUT_001 đã được xác nhận), thời lượng foreground, đếm hành động, PvE thắng/thua/chưa xác nhận và skip replay riêng, FPS, peak Unity reserve/working set (lấy mẫu), DRS, GC, lỗi phân nhóm và missing Loc. Không lưu UID, định danh máy, nội dung lỗi, token, stack hay timestamp. Checkpoint 30 giây/pause/quit, ghi nền, F8 hoặc thoát xuất JSON tối đa 256 phiên; công cụ tổng hợp offline, không upload. Bản Windows thường không thu, Android vẫn block transport; không thay Audio/Tutorial UI/Settings UI hoặc hồ sơ trò chơi.
- LQA: bổ sung copy VI/EN ứng viên cho 20 màn và 25 địch PvE theo catalog P1, không sửa nguồn đã freeze; static audit fail nếu literal/nhánh điều kiện thiếu khóa, kiểm 116 khóa động từ resolver và tên Sách rồng. Còn site động và native LQA chưa nghiệm thu; telemetry đếm thiếu khóa khi chơi thật. Không sửa UI của luồng khác.
- Script tổng hợp mới `node Client/tools/check-alpha-pre-release.mjs --dotnet` (không tìm thấy script Alpha Đợt 2 trong main). Workspace GameData/check-all, readiness baseline, LQA 1673 khóa/1027 literal/116 dynamic domain/0 thiếu literal, tools static 72/72 đạt; assembly boundary và dotnet run thiếu SDK local. PR #353 (commit 0b9edea739af): CI Pre-release 15/15 + đúng lệnh dotnet run đạt, C# 944 pass/2 skip, Realm PostgreSQL/Redis 86/86, QA giả lập 10/10, Windows tools 13/13, DPAPI 12/12, 3 workflow thành công. Unity EditMode/PlayMode bị skip vì thiếu UNITY_LICENSE. [Quy trình 7 ngày và 10 tiêu chí](https://github.com/nldanh13/wingstolight/blob/archive/unity-client/Client/tools/ALPHA-7-DAY-TELEMETRY.md). Chưa có Unity Editor, GPU/thermal/GC profiler hay thiết bị thật, chưa chứng nhận Alpha.

### 23/12/2026 · Cảnh đảo 3D và đường kiểm thử Alpha P1

- Cảnh 3D Linear: nắng vàng 1.15, ambient sáng dịu, lớp cỏ ô liu/lá mạ giảm độ tương phản neon, bóng tiếp xúc chung mềm dưới mô hình và rồng ở mọi tier. Đường mòn màu đất ấm nối các footprint thực, tối đa 12 đoạn không lấn công trình thứ ba, bỏ cỏ/hoa trên đường; dùng chung mesh GroundDetails, không thêm collider hay dữ liệu gameplay, ẩn khi đặt nhà/overview. Khung camera chỉ fit vùng xây lần đầu, tính cả chiều dọc và ngang, ưu tiên vùng giữa hơi trái, giữ pan/zoom thủ công.
- Không sửa HUD hoặc màn hình con (bao gồm IslandScene): nhãn hiện có chữ trắng viền tối, bỏ cấp ngoài zoom gần, ẩn tên ngoài khoảng cách 58 và khi chồng/che HUD; bong bóng đầy và thanh việc là node độc lập. Thêm kiểm tra PlayMode cho nhãn, status, camera, đường mòn và tái dùng mesh; không khẳng định đã nhìn trực tiếp trong Unity.
- Menu **Wings to Light → Chơi Alpha P1 (hồ sơ riêng)**, **Wings to Light → Build → Windows x64 (Alpha P1 release)**: boot campaign riêng `AlphaP1/Island` dưới persistentDataPath, không tự kết nối Realm/Colyseus hoặc kế thừa WINGS_EXPEDITIONS/WINGS_SURVIVAL, đóng QA define/endpoint, non-development, Linear. Không đổi save cũ, không mở P2/P3/IAP. Android trial ARM64 release vẫn chặn QA endpoint/define; transport Android chưa được duyệt, không phải APK chơi P1 đầy đủ. Các menu thử nghiệm có sẵn không mở gate mặc định.
- Kiểm thử đầu-cuối: 11 bước tutorial (TUT_001 region_ok đã có, 10 lệnh TUT_002–011), xây farm/nâng HQ, thu hoạch/cho ăn, đóng và mở `island.sav`/`island.bak` với 30 phút đồng hồ QA; không sửa freeze: rồng nhỏ 5400 giây (tốt nhất 4860 giây) mới trưởng thành bước đầu, nên PvE khóa ở 30 phút. Test PvE 001–004 và replay, chống lặp receipt, lưu lại kết quả trên đội rồng trưởng thành trong hồ sơ QA riêng; không cấp cho người chơi. Test bổ sung child process bỏ biến môi trường thử nghiệm. Workflow chạy đúng lệnh dotnet run được yêu cầu.
- Kiểm tra workspace: GameData/check-all (114 JSON, freeze), toolchain, asset imports (89 ảnh), Unity source/runtime, Android isolation và 69/69 kiểm thử công cụ đạt. dotnet run tại workspace thiếu SDK (127), nhưng đúng lệnh dotnet run trên CI PR #352 (commit 2474629dfa62) đạt cả 3 ca Alpha và toàn bộ regression; C# 937 pass/2 skip, Realm PostgreSQL/Redis 86/86, QA thương mại 10/10, Windows 13/13 và DPAPI 12/12. Cả 3 workflow thành công; Unity test runner bỏ qua vì thiếu UNITY_LICENSE. Chưa nghiệm thu Editor, build thật, GPU/thermal và thiết bị. Xem [quy trình Alpha P1](https://github.com/nldanh13/wingstolight/blob/archive/unity-client/Client/tools/ALPHA-P1-PLAYTEST.md). Không cập nhật p1-freeze.json, catalog, kinh tế hoặc gameplay gate.

### 23/12/2026 · Đường lát đá oval mềm trên đảo 3D

- Thay dải chữ nhật bằng đá oval thấp cạnh vát, kích cỡ, góc và màu ấm lệch nhẹ theo seed tuyến; tự bỏ viên trùng ở đoạn chữ V. Giữ tuyến giữa footprint, khoảng hở với nhà và màu cỏ/đèn hiện có. Cùng một mesh GroundDetails, không collider, không thay cơ chế gameplay hoặc freeze; ẩn ở tổng quan/đặt nhà như cũ.
- Bổ sung kiểm thử hình học thuần C# (khoảng hở, V, hướng mặt, giới hạn tam giác, ổn định) và PlayMode về số viên/tái dùng một submesh. Local: GameData 114 JSON + freeze, toolchain, asset imports 89 ảnh, static Unity source đạt; assembly boundary cần .NET trên CI. Chưa chạy Unity Editor/quan sát hình thật hoặc đo GPU trên thiết bị; xem kết quả CI gắn PR trước merge.

### 23/12/2026 · Nối huấn luyện kỹ năng và chuẩn bị PvE trong game chung

- **Chơi Wings to Light → PvE → Chuẩn bị → Kỹ năng trong đội → Mở huấn luyện**: mỗi thành viên hiện số ô kỹ năng chiến đấu/công việc/trống ở cấp hiện tại, cảnh báo nếu có kỹ năng chưa áp dụng trong trận hoặc ID chưa nhận diện. Thống nhất phân loại với quy tắc NotApplied của main mới; giữ nguyên cập nhật hiệu ứng chiến đấu song song. Chỉ xem thông tin, không gợi ý hoặc tự trang bị/tự học. Mở màn kỹ năng đã có bằng đúng ID rồng trong ô, chỉ khi không có lệnh đang chờ và đã hoàn thành tutorial. Không thêm đường vào cho vertical slice hạn chế.
- Nút Trở về đội hình và Back hệ thống khôi phục stage, chiến thuật, vị trí/rồng chọn và ngữ cảnh draft từ deeplink cục bộ, kể cả khi ngăn xếp hai màn thay màn trên cùng. Khi trạng thái đổi, dựng lại từ snapshot mới; bỏ rồng đã mất/chuyển kho/không còn hợp lệ theo quy tắc draft hiện có. Nếu rồng biến mất khi đang huấn luyện, gỡ control ghi cũ và giữ đường về, không tự gửi lệnh. Đích về chỉ nhận draft PvE hợp lệ chứa đúng rồng ban đầu.
- D10.08–30/CURRENT §3: tái dùng UI và lệnh học, trang bị, nâng cấp đã có; không thêm endpoint, preset, giá, skill mới, EXP/timer skill, tự tối ưu, reward hoặc bật gate. Khi về PvE, skill/cấp đã đổi được đọc từ trạng thái sau receipt. Cấu hình và tính trận bất biến.
- Thêm 3 test logic (đi/về qua stack 2, từ chối đích sai và kiểm lại sở hữu, phân loại ô mở), 1 test PlayMode nâng cấp rồi về đúng vị trí/chiến thuật, cập nhật danh sách Windows. Realm journey dùng dữ liệu thử trong server cô lập: học một cuộn, chọn ô, nâng 1 cấp bằng 1 sách, retry cùng ID không trừ lại, quay về draft rồi PvE và đọc lại cấp/ô sau reconnect. Kết quả workspace: GameData/check-all, freeze, LQA, Android isolation, Unity source/runtime/lifetime/culture guards và công cụ 66/66 đạt trên nền ban đầu, 69/69 đạt sau đồng bộ cập nhật main. Đã bảo toàn 40 commit song song; PR #350 (CI commit da8ddf13a4e1): C# 936 pass/2 skip, Realm PostgreSQL/Redis 86/86 và QA thương mại giả lập 10/10, Windows DPAPI 12/12 và công cụ Windows 13/13; cả 3 workflow thành công. Unity EditMode/PlayMode trên Editor bỏ qua do thiếu UNITY_LICENSE; chưa nghiệm thu thiết bị.

### 23/12/2026 · Đội hình đề xuất trong chuẩn bị PvE

- Cùng **Chơi Wings to Light → PvE → Chuẩn bị**, khi đội chưa đủ số rồng gợi ý của màn, thẻ Rồng đề xuất liệt kê tên, cấp, ô dự kiến và tương khắc với địch chính. Chỉ thêm vào ô trống khi người chơi bấm nút; giữ vị trí đã chọn và chiến thuật, có thể sửa lại trước khi Xuất trận. Không đề xuất rồng nhỏ, bận, tiến hóa, sức khỏe dưới 40 hoặc đang bảo tồn; nếu thành viên hiện tại không hợp lệ thì yêu cầu người chơi xử lý bằng thao tác sẵn có. Không thay đội hoặc gửi lệnh khi màn khóa / trận đang chờ.
- D13.03–05/08/11 và CURRENT §3: đề xuất là hỗ trợ cục bộ, ưu tiên rồng đạt cấp gợi ý, rồi tương khắc với địch chính, cấp, sức khỏe và ID ổn định; nếu chưa đạt cấp thì cấp cao hơn trước. Không dự báo thắng, không tính trang bị/role thành mô hình sức mạnh, không tự chọn kỹ năng hay chi phí. Dữ liệu từ P1Rules và điều kiện PvE dùng chung; không thay catalog, gate, thưởng, IAP, engine hay API. Kiểm lại chính xác danh sách trước khi áp dụng; nếu đã đổi, báo xem lại. Chỉ Xuất trận mới gửi lệnh bình thường và lưu đội thật khi máy chủ chấp nhận.
- Thêm 4 test logic đề xuất (xếp hạng, trần/ô thủ công, điều kiện rồng, snapshot thay đổi, pending/màn khóa, không ghi tài sản), PlayMode thao tác đề xuất rồi thêm mà không gửi trận, cập nhật bộ Windows validation; Realm journey qua PostgreSQL/Redis lấy đề xuất từ snapshot đã xác thực, kiểm read-only rồi xuất trận đúng đội và retry receipt. Kết quả workspace: GameData/check-all, freeze, LQA, Android isolation, Unity source/runtime/lifetime/culture guards và công cụ 66/66 đạt. PR #349 (CI commit d52e57a2d9fa): C# 891 pass/2 skip, 69/69 Realm không skip (có journey dùng đội đề xuất), Windows DPAPI 12/12 và công cụ Windows 13/13; GameData/DTO và cả 3 workflow thành công. Hai job Unity bỏ qua Editor do thiếu UNITY_LICENSE, ca PlayMode mới chưa chạy trong Editor; chưa nghiệm thu thiết bị hoặc đo hiệu năng.

### 23/12/2026 · Đăng nhập bằng mã mời trên cùng bản Unity và trạng thái tài khoản đúng nguồn

- Cùng Boot/IslandStartup/IslandConnection, khi có `WINGS_REALTIME_URL` hợp lệ nhưng thiếu mã mời, hiện ô nhập 64 hex che ký tự; khi máy chủ trả AUTH_REQUIRED chuyển về nhập lại, giữ nguyên origin đã cấu hình. Không tự mở đảo cục bộ nếu thiếu/sai mã, origin sai hoặc phiên bận. Không lưu mã vào file, PlayerPrefs, telemetry, environment hay argv từ UI; chỉ giữ trong RAM phiên. Origin HTTPS hoặc loopback HTTP như trước, không nhập địa chỉ tự do. Công cụ `node local.mjs play-prompt <exe> ...` khởi chạy với origin loopback, bỏ mã/DB secret/Editor descriptor kế thừa, không đọc file tài khoản. Lệnh `play <alias>` cũ giữ tương thích.
- Đảo, WebSocket xã hội và hỗ trợ lấy đúng mã từ cùng IslandConnection đã đọc snapshot; không đọc lại biến môi trường để chọn account, không tự mở social từ đảo cá nhân. Chỉ cấp mã cho socket xã hội sau read hợp lệ; khi auth/phiên bị từ chối hoặc dispose kết nối thì chặn socket mới, đóng panel. Mã hết hiệu lực khi đang chơi: thoát rồi mở lại để nhập mã mới, giữ pending đã lưu. Màn Cài đặt → Tài khoản hiện đảo cá nhân lưu cục bộ hoặc vương quốc thử nghiệm lưu phía máy chủ, UID đầy đủ vẫn sao chép được; không dùng proof giả trong campaign, kể cả snapshot được nhập có metadata provider. Fixture kiểm thử riêng vẫn giữ nguyên.
- D01.01–02 / CURRENT §4: Guest đăng ký công khai, liên kết Google/Apple, thưởng liên kết, xử lý xung đột hai bản save, xóa tài khoản và chuyển phiên không có contract/runtime được duyệt, nên chưa triển khai; không mở gate P2/P3/IAP hay đổi kinh tế. Mã mời là bí mật bearer do operator cấp, không phải OAuth, không tự phục hồi khi mất mã. Đổi thiết bị thử nghiệm dùng cùng realm/mã sau khi đóng phiên cũ. Chưa triển khai HTTPS/WSS Internet hoặc Android; chưa thử thao tác prompt trong Editor/thiết bị thực.
- Kiểm thử thêm chính sách origin/mã mời, trạng thái AccountPresenter, CLI play-prompt không kế thừa bí mật và C# Realm journey dùng factory chung + social của đúng hai UID, đóng kết nối và resume đúng receipt. Kết quả workspace: GameData/check-all, P1 freeze, LQA, Android isolation, Unity source/runtime/culture guards và 66/66 tools đạt; CLI 1/1 pass. PR #348 (CI commit 10803484bc9d): 887 C# pass/2 skip, biên dịch assembly đạt, Windows DPAPI 12/12 và kiểm tra công cụ Windows 13/13; Realm PostgreSQL/Redis 69/69. Cả 3 workflow thành công; hai job Unity EditMode/PlayMode không chạy Editor vì thiếu UNITY_LICENSE. Chưa nghiệm thu Unity runtime hay thiết bị thật.

### 22/12/2026 · Kỹ năng rồng có tác dụng thật trong trận

- Ba kỹ năng học bằng cuộn trước đây tốn cuộn và sách nhưng không làm gì khi đánh PvE, nay chạy đúng catalog P1: **Phản đòn** (15% cơ hội phản 20–30% sát thương, nghỉ 5 giây, không phản dây chuyền), **Bản năng né** (né 6–8,4% đòn trực tiếp), **Nhịp nhanh** (đòn thường nhanh hơn 6–8,4%, không giảm hồi chiêu). Xem lại trận ghi "Né" và tên kỹ năng phản đòn; bảng đóng góp cộng cả sát thương phản.
- 11 kỹ năng chưa có tác dụng ghi rõ "Bản này chưa áp dụng hiệu ứng" ở hồ sơ kỹ năng và lúc chọn cuộn: 7 kỹ năng làm chậm (trận chưa có di chuyển), Tập trung (chưa kẻ địch nào né), 2 kỹ năng xây và 1 kỹ năng sản lượng (hợp đồng P1 chưa có lệnh giao việc). Vẫn học và nâng được như trước.
- Không đổi giá, thưởng, dữ liệu boss hay định dạng bản lưu. Kẻ địch P1 không có ba kỹ năng này. 800 trận mẫu của đội không dùng chúng cho nhật ký giống hệt bản trước, nên input trận đã lưu vẫn tái hiện khớp; trận cũ có rồng trang bị một trong ba kỹ năng sẽ báo MISMATCH khi chạy lại bằng bản mới. Đo 2.000 trận mỗi kỹ năng (đội 5 rồng cấp 12, 20 màn): tỷ lệ thắng 78,4% thành 78,3% / 80,8% / 79,9%, ngang hai nội tại HP và tấn công đang chạy.
- Chưa mở Unity: cần nhìn lại chữ "Né", đòn phản trong phát lại và dòng ghi chú kỹ năng ở màn hẹp.

### 22/12/2026 · Khôi phục lệnh đang chờ qua lần mở lại game Windows

- Cùng Boot/CommandBus/IslandConnection và wire IslandRequest hiện có. Trên Windows Editor/Standalone, trước khi truyền lệnh gameplay đã được người chơi xác nhận, lưu đúng UID/request ID/sequence/endpoint/target/payload đã mã hóa bằng Windows DPAPI CurrentUser vào một slot theo UID (thư mục PendingCampaign trong persistentDataPath). Bind vào profile/local path hoặc tập origin Realm đã xác thực cấu hình; không lưu mã truy cập, OAuth, chat hay hỗ trợ, không thêm lệnh ngoại tuyến. File tạm chỉ chứa ciphertext, flush rồi rename không ghi đè, khóa độc lập theo UID. Chỉ xóa khi nhận đúng receipt cuối hoặc người chơi xác nhận dùng snapshot máy chủ mới hơn khi không thể xác định kết quả cũ.
- Khi mở lại, đọc trạng thái từ máy chủ trước; chỉ retry nguyên wire nếu sequence khớp lệnh hoặc ngay trước nó. Server đã xử lý: nhận lại biên nhận cũ. Nếu sequence đã vượt, yêu cầu người chơi xác nhận dùng snapshot mới, không gửi lệnh mới thay cho lệnh cũ. Nếu cùng sequence nhưng conflict, yêu cầu xác nhận với đúng envelope. Snapshot lùi, UID/scope sai hoặc lỗi giải mã: khóa ghi, giữ slot. Không takeover, không đoán thưởng, không mở gate P2/P3/IAP hoặc đổi luật P1.
- Kiểm thử bổ sung: C# store/recovery (chưa gửi, mất receipt, xung đột sequence, sai UID/scope/tamper, từ chối route nhạy cảm); test tiến trình server thật qua pipe đóng/mở lại trước send và sau commit; Windows CI test DPAPI thật. Kiểm tại workspace: GameData/check-all, P1 freeze, LQA, Android isolation, Unity source/runtime/culture guards, 66/66 tools đạt. PR #346 (CI commit 2ba971eeeb6b): C# Core/Domain 876 pass/2 skip, assembly compile, test server subprocess trước send/sau commit pass; Windows runner 12/12 CampaignPendingTests (DPAPI thực, 0 skip), Realm 68/68 (0 skip); 3 workflow thành công. Hai job Unity bỏ qua EditMode/PlayMode do thiếu UNITY_LICENSE. Không coi test C# hoặc DPAPI là kiểm thử Unity runtime, chưa chạy game/device thật.
- Giới hạn: DPAPI chỉ trên Windows, không chuyển slot qua thiết bị/tài khoản Windows; macOS/Linux giữ RAM như trước, Android chưa mở luồng campaign. Không bảo đảm lưu qua mất điện/ổ đĩa hỏng, chưa đo latency ghi/khởi động trên thiết bị. Nếu slot hỏng hãy giữ tệp và chẩn đoán, không tự xóa hồ sơ hoặc mở máy chủ khác để bỏ qua.

### 22/12/2026 · Bố cục từng màn theo đặc tả thống nhất

- Đảo: cột phải một trục (Cài đặt · Túi · ≡), biểu tượng cách mép ≥ 16 dp; dải tài nguyên + pill Thợ cao 38 dp căn tâm theo avatar; ba nút tròn cách nhau 16 dp; "Đã lưu" 12 sp trắng 65%; banner mạng 28 dp.
- Việc cần làm: bảng giữa màn rộng ~64%, cao tối đa 75%; cột nút 136 dp, chỉ "Thu hoạch tất cả" màu vàng.
- Nhiệm vụ: "Nhận tất cả" là nút chính vàng; tab nhìn cao 38; cột thưởng rộng cố định; huy hiệu thưởng không phải tài nguyên thành đồng tròn có bóng; đệm đáy 16 dp.
- Túi đồ: ba cột 18/47/35, lưới 4 ô, chấm mới đỏ san hô, nguồn kiếm thành hàng có pill "Đi tới ›", nút khóa kèm một dòng lý do.
- Codex đổi tên "Sách rồng"; tiến độ thành chip cạnh tiêu đề; hai cột 62/38, lưới 4 thẻ cùng cỡ; "Xem rồng" là nút chính.
- Xây: chip "Thợ rảnh" cạnh ×; thẻ ảnh 34% → tên → giá + thời gian → Đã xây → đáy nút Xây hoặc nhãn trạng thái.
- Hồ sơ rồng: chân dung một khung có mặt nạ cùng bán kính; dòng danh tính bỏ lặp tên loài; tab "Di truyền"; Bố/Mẹ song song; kỹ năng lưới 3 + 2 có ổ khóa/dấu +; ô trang bị khóa có ổ khóa mờ; chip "Nuôi rồng" (dev) cạnh tiêu đề Chăm sóc.

### 22/12/2026 · Bảo vệ phiên chơi và tự kết nối lại trên bản Unity chung

- Cùng Boot/IslandConnection/CommandBus và Realm đã có; không mở gate P2/P3/IAP hoặc đổi snapshot, token, API quyền tài sản. Phân biệt SESSION_IN_USE (409 có body đúng), AUTH_REQUIRED (525 có body đúng), SERVER_BUSY (503) và CLIENT_UPDATE_REQUIRED; proxy không có body phù hợp không bị coi là lỗi tài khoản. Không thử origin khác sau khi có phản hồi HTTP. Chỉ ghi nhận origin tốt sau handshake WebSocket.
- Thông báo ngay khi mở game và màn trạng thái hiện hành có chữ VI/EN; phiên đang có chủ và mã truy cập sai chỉ thử lại bằng thao tác rõ ràng, không dùng luồng takeover của demo. Snapshot sai/không xác nhận được chặn ghi, không tự tạo đảo, không đoán kết quả. Tự retry lỗi vận chuyển/máy chủ bận trong cửa sổ 30 giây (1/2/4/8 giây, jitter 15%, tối đa 8s) theo đồng hồ đơn điệu, giữ đúng request ID/sequence/payload đang chờ; không thêm hàng đợi offline. Foreground không vượt backoff. Sau 30 giây dùng màn offline hiện hành.
- Thêm bài thử C# với 2 worker, từ chối phiên trùng và token sai, worker thứ ba báo bận; phiên cũ còn đọc đúng UID/sequence. Kết nối lại, chặn ghi trước read, gửi lại đúng request PvE trả cùng receipt và sequence; DB chỉ có một battle input PvE, không có thao tác mới. Test thuần thêm lịch retry hết 30 giây, giới hạn, loại lỗi và chữ/CTA. Kiểm tại workspace: GameData/check-all, freeze, balance, 66 tools, LQA, Android isolation, Unity source guards, lifetime/culture, 5 QA và ad-free static đạt; Realm 43 pass/23 skip do thiếu DB/Redis/.NET. Không chạy assembly build cục bộ do thiếu dotnet. CI PR #344 (commit a8e1fabae415): 68/68 Realm pass, 0 skip (PostgreSQL/Redis, transport C# thật, PITR drill), C# Core/Domain 865 pass/1 skip, assembly compile, 66 tools, GameData/DTO/guard pass; load 16 × 10 drain/resume pass. Hai job Unity thiếu license nên bỏ qua EditMode/PlayMode.
- Chưa có OAuth/Guest, force logout, xóa tài khoản, durable pending envelope qua khi tắt app; giữ lệnh trong RAM cùng phiên Unity. Chưa chạy Editor/PlayMode/thiết bị, chưa đo Wi-Fi/4G và p95 reconnect thật. Không coi backend CI là chứng nhận Mobile Reconnect hoặc Alpha.

### 22/12/2026 · Số dư hiện ngay khi về đảo sau PvE

- Khi đảo hiện lại, HUD hiển thị ngay số dư trong bản đọc đã xác nhận thay vì chạy hiệu ứng đếm từ số dư cũ. Các thay đổi khi HUD đang hiển thị vẫn dùng hiệu ứng như trước.
- Ca PlayMode về đảo sau replay kiểm tra số dư máy chủ cố ý khác số cũ cộng phần thưởng. Không đổi luật thưởng, dữ liệu lưu hay lệnh máy chủ.

### 22/12/2026 · Gộp Việc cần làm vào Nhiệm vụ

- Thẻ góc dưới trái chỉ còn Nhiệm vụ + Hành trình: huy hiệu Nhiệm vụ cộng nhiệm vụ nhận được và dòng việc cần làm; màn Nhiệm vụ có tab đầu "Việc cần làm" (`quest?tab=todo`), mở thẳng tab này khi chỉ còn việc cần làm. Bảng `todo` cũ vẫn mở được qua deeplink.

### 22/12/2026 · Bỏ viền kép ở tab, panel, thẻ

- Tab, ô chọn (nút Flat) và panel không dùng art có viền trong nữa: chưa chọn = kem sáng, đang chọn = vàng kem, panel = tấm kem sáng hơn nền màn + bóng nâu ấm; thẻ rồng/công trình/ô hồ sơ = nền thẻ lì + bóng (Ui.Card). Art frame.panel/frame.raised/button.flat vẫn được duyệt nhưng code không gắn.
- Hồ sơ rồng: cột tab 148 dp, chữ 16 sp ("Gen · Nguyên tố" một dòng). Cài đặt: ô chọn chữ 16 sp, "Tự đặt theo máy" → "Tự động" để bốn mức Chất lượng nằm một hàng.

### 22/12/2026 · Đảo sáng ấm lại, tinh chỉnh HUD

- Đêm thật chỉ áp 40% lên ánh sáng đảo (nửa đêm vẫn tươi, ngả xanh nhẹ); nắng ngày mạnh hơn, vàng ấm; cỏ sáng hơn bản trước mà không về xanh chanh.
- Huy hiệu Túi neo đúng góc ba lô; "≡" thành ba vạch kem có bóng; "Đã lưu" chữ trắng 70% có bóng; thẻ mục tiêu có vạch ngăn mờ trước "Hành trình", bớt khoảng thừa bên phải.
- Cụm đáy trái/phải cách mép đáy 16 dp (tránh thanh cử chỉ máy 20:9); tên công trình tự ẩn khi camera xa (>58) hoặc đang có bong bóng thu hoạch, để đảo đông nhà không rối chữ.
- Màn con: thẻ Xây dựng co cao theo màn (208–272) và thu ảnh khi chữ dài, không còn bị cắt đáy; ô gen chưa biết "? ×n" không xuống dòng; hàng "Bộ" ở tab Trang bị chia đều một hàng; "Việc cần làm" có nền tối phía sau, chạm nền để đóng; ô Túi đồ giãn phủ kín bề ngang lưới.

### 22/12/2026 · Màn con gọn và thống nhất hơn

- Nút phụ (lọc, sắp xếp, đổi chế độ, Xem…, Đi tới) thành viên kem 36 dp viền nâu nhạt, chữ 14 sp, không còn khối xanh bóng; chỉ nút chính mang màu.
- Thanh tiêu đề màn con mỏng hơn (tiêu đề 20 sp, hàng 40); "‹" chỉ hiện khi vào sâu hơn một tầng, "‹ ×" là chữ không hộp.
- Ô Kỹ năng, Trang bị, Gen trong hồ sơ rồng dùng khung kem như thẻ, bỏ viền nâu 1 px. Banner mạng thành dải mảnh 24 dp sát mép trên.
- Tông ấm hơn (skin Đảo nhiệt đới): thẻ tối hơn nền một bậc + bóng nâu mềm, xanh dương nhấn thành xanh ngọc lì, xanh lá thành rêu dịu; cỏ đảo ô-liu bớt chói, nắng vàng nhẹ.

### 22/12/2026 · HUD đảo bớt hộp bọc, gom tầng

- Nút phụ không còn hộp vuông: chính biểu tượng (bóng đổ) là nút, vùng chạm vẫn 48. Dải tài nguyên, viên Thợ và thẻ mục tiêu là dải mảnh 30–40 dp bán trong suốt. Lề HUD 8 dp, avatar 56, nút tròn chính 48 có nhãn viền nâu.
- Một thẻ mục tiêu dưới trái: Nhiệm vụ · Việc cần làm · "Hành trình n/10". Cột phải: bánh răng nhỏ sát góc, Túi, và "≡" mở ngăn kéo Hộp thư · Codex.
- Nhãn công trình chỉ còn chữ viền (không hộp nền). Chấm huy hiệu tròn thay ô vuông. "Đã lưu" bản dev là một dòng chữ mờ dưới avatar.

### 21/12/2026 · Sắp lại bố cục HUD đảo theo nhóm

- Nhóm mục tiêu về một chỗ, ngay dưới avatar: Nhiệm vụ · Việc cần làm · chip "Hành trình n/10" (thẻ mở ra nằm ngay dưới).
- Nút chính thành một hàng thẳng PvE · Rồng · Xây, Xây sát góc phải dưới. Cột phải còn Cài đặt (trên cùng) · Hộp thư · Túi · Codex.
- Thợ rảnh/khóa thành viên trạng thái "Thợ ●●○" ngay sau dải tài nguyên (không còn ô búa trùng nút Xây). "Đã lưu" bản dev thành viên nhỏ chữ 12 sp.
- Dải tài nguyên ôm sát số; nhãn công trình chỉ hiện tên ở mức mở màn ("Cấp n" khi phóng gần); camera mở màn đẩy cụm nhà lệch trái khỏi cột nút phải.

### 21/12/2026 · Tải tài nguyên tiếp khi đứt mạng, vòng đời app mobile và mời bạn đúng Vương quốc

- Thêm bộ tải bản vá cho Addressables từ CDN (Cloudflare R2): tải tiếp bằng HTTP Range và If-Range, chỉ quyết định nối hay ghi lại sau khi thấy mã trạng thái, flush mỗi 1 MiB, thử lại theo backoff chỉ đếm lần không tiến triển, kiểm SHA-256 trên luồng nền. Kiểm dung lượng trống trước khi ghi (Android StatFs, iOS plugin, desktop DriveInfo) và báo đúng số MB còn thiếu. Nhóm `boot` tải trước, `background` tải ngầm trong lúc chơi hướng dẫn. Gói tùy chọn Addressables đọc bundle đã kiểm từ đĩa. **Tắt mặc định**: chưa có CDN được duyệt; Editor/Development Build thử bằng `WINGS_PATCH_MANIFEST_URL`. Xem [MOBILE-PATCHING-LIFECYCLE](Docs/GDD-2.0/03-Tech/MOBILE-PATCHING-LIFECYCLE.md).
- `AppLifecycleDriver` là chỗ duy nhất xử lý pause/focus toàn app: mất focus quá 1 giây thì 10 FPS và render 1/6 khung; vào nền thì 1 FPS, dừng mô phỏng rồng thợ, thủ lĩnh và hiệu ứng công trình, tắt tiếng, hủy lượt tải. Bỏ qua mất focus do bàn phím ảo Android. Khi quay lại, phiên đang rảnh tự đọc lại trạng thái và giờ máy chủ, không gửi lại lệnh hay chiếm phiên. Desktop giữ hành vi cũ.
- Realm kín tùy chọn `WINGS_REALM_INVITES=1`: mã mời theo realm, dùng một lần, hạn 7 ngày, tối đa 5 mã chưa dùng và 10 mã/24h từ Nhà chính cấp 3. `--provision --invite` tạo tài khoản, đổi mã và ghi quan hệ mời trong một giao dịch. Client nhận mã từ link khi mở app, Play Install Referrer và ô nhập mã. Không thưởng mời. Vị trí "cạnh đảo người mời" mới chỉ được ghi lại vì bản đồ đảo chung thuộc P2.
- Trang Store tùy biến (CPP iOS, CSL Android) cho các nhóm quảng cáo `breed`, `alliance`, `island` và việc ngoài code ghi ở [STOREFRONT-CPP-CSL](Docs/GDD-2.0/04-Business-LiveOps/STOREFRONT-CPP-CSL.md).
- Đã kiểm tại workspace: xem PR. Chưa biên dịch bằng Unity Editor, chưa PlayMode, chưa thử trên máy iOS/Android thật hay với bucket R2 thật.

### 21/12/2026 · HUD đảo gọn hơn nữa

- Thợ rảnh/khóa thành một hàng biểu tượng búa 48 dp (rảnh: chấm xanh; khóa: mờ), chỉ việc đang chạy mới là thẻ chữ. Thẻ hành trình hẹp còn 272 dp, nút "Ẩn" chỉ là chữ. Nút lưu (bản dev) chỉ ghi "Đã lưu · giờ" và rộng theo chữ.
- Nhãn cột biểu tượng phải chỉ hiện khi chạm giữ hoặc rê chuột, không chiếm chỗ thường trực.
- Thẻ hành trình mặc định là chip một dòng "Hành trình n/10" (chạm để mở). Bốn nút tròn chính 56 dp thay 64.

### 21/12/2026 · Rà giấy phép, ranh giới nhà cung cấp và ADR

- Thêm danh sách trắng giấy phép (`Backend/QA/license-policy.json`) và `check-licenses.mjs` chạy trong CI: 220 gói npm, 4 gói NuGet, gói Unity, 3 font OFL (`fsType` cho nhúng), âm thanh và plugin nhị phân. Không phát hiện GPL/AGPL. Bộ art `wings_v2` còn thiếu ghi nguồn và quyền thương mại, chặn ở `--release`. Xem [LICENSING](Docs/LICENSING.md).
- Realm Node có lớp `providers/` cho đăng nhập, thông báo đẩy và dịch chat, có timeout, ngắt mạch, xử lý 429 và dự phòng theo thứ tự. Mặc định giữ đúng hành vi cũ: mã đăng nhập của realm, không push, không dịch. `check-vendor-boundary.mjs` chặn SDK ngoài hoặc `fetch` trong mã nghiệp vụ. Ba module gọi ra ngoài có sẵn (Play Integrity, cảnh báo Slack/Telegram, OTLP) được ghi danh và bắt buộc có timeout.
- Thêm [Docs/adr](Docs/adr/README.md) với 13 quyết định đang có trong mã, gồm máy chủ có thẩm quyền, lease và fence, kim cương `paid`/`free`, thử việc R4 48 giờ.
- Đã kiểm tại workspace: QA Node 8/8, Realm 65 pass/6 skip sau khi hợp nhất main (PostgreSQL 16 và Redis cục bộ, thiếu .NET cho 4 bài journey). Không đổi gameplay, gate hay dữ liệu P1.

### 21/12/2026 · Bố trí thử trên đảo

- Trong **Wings to Light → Chơi Wings to Light → Xây**, chọn **Bố trí thử** ở công trình đủ điều kiện mở. Kéo hình mẫu, nhập tọa độ hoặc xoay để thấy ô trống, ô vướng công trình và mép lưới. Thiếu tài nguyên không ngăn xem thử vị trí.
- Thoát để bỏ hình mẫu. Chế độ thử không tạo lệnh xây, không trừ tài nguyên và không ghi vị trí. **Chọn vị trí** vẫn mở quy trình xây có bước duyệt chi phí riêng.
- Thêm ca PlayMode cho kéo/xoay, mép đất, ô vướng, thiếu ngân sách và thoát. Các ca cần được chạy trong Unity.

### 21/12/2026 · Mùa giải Chinh phục, Mã Nhà sáng tạo và nhận diện có sẵn (thiết kế)

- Thêm [đặc tả ứng viên](Docs/GDD-2.0/04-Business-LiveOps/SEASON-CREATOR-UGC-V1.md) và [cấu hình](GameData/design/season-creator-ugc-v1.json). Mùa Chinh phục 56 ngày (bằng 2 vòng 28 ngày), xoay Bão Băng, Nham Thạch, Quần Đảo Trôi; giữ nguyên đảo, rồng và tài sản, chỉ làm mới mục tiêu chung, thưởng chỉ là mỹ phẩm. Cờ P3 vẫn tắt.
- Mã Nhà sáng tạo cho Cửa hàng và Web Shop: người mua không được gì thêm, nhà sáng tạo nhận 5%, giữ tiền 60 ngày qua hoàn tiền, máy chủ thử tách riêng có watermark. Chỉ mở sau G2 và IAP thật. 5% tính trên doanh thu thuần (CC-01, người dùng chốt).
- Không tải ảnh ngoài: chỉ dùng Avatar, Khung và Biểu tượng bang có sẵn, máy chủ chỉ nhận ID đã sở hữu. Guard `Backend/QA/check-no-image-upload.mjs` chạy trong CI Realm, báo lỗi khi có plugin chọn ảnh, camera, quyền thư viện ảnh hay middleware upload.
- Kiểm tra: validator mới 66 điểm, GameData/check-all và freeze (92 pin) đạt, guard và test của nó đạt trên repo hiện tại. Không đổi manifest, giá, flag hay mở phase. Chưa có runtime cho mùa giải hay Creator Code.

### 21/12/2026 · Gọn giao diện màn hình đảo

- Mở màn đảo: camera vào giữa vùng đã xây, gần hơn mức vừa (khoảng cách 46, nới tới 64 khi vùng xây rộng). Bản demo tô vùng đã mở sáng hơn rừng quanh nó 12%.
- Cột trái: ô thợ rảnh/khóa gộp thành một hàng chip "Rảnh" · "Khóa" (chạm ô khóa vẫn báo điều kiện mở); nút "Đảo của tôi · Đã lưu" thành nút phụ một dòng. Thẻ hành trình dùng nút "Ẩn" thay ký hiệu ˅ (font vẽ thành chữ "V").
- Cột biểu tượng phải có nhãn chữ bên trái. Nhãn công trình: tên · "Cấp n" chữ nhạt thay số trong vòng màu; hết chỗ thì thử lệch phải/trái/dưới, rút gọn chỉ giữ tên (trước đây nông trại cạnh Nhà chính chỉ còn số "1"). Nút BUG của QA chuyển xuống giữa mép dưới.
- Hồ sơ rồng theo đúng mẫu K4: cột trái cố định (chân dung, ‹ ›, danh tính, cấp), cột tab dọc ở chế độ Chi tiết, nội dung tab cuộn riêng; ô kỹ năng/trang bị/bố mẹ cùng kiểu thẻ có viền; chỉ số chiến đấu lưới hai cột; nút đổi chế độ ghi "Thu gọn" thay "Đơn giản".
- Chưa chạy Unity: cần mở Editor kiểm biên dịch, PlayMode `UiShellTests`/`ResponsiveTextLayoutTests` và nhìn lại màn đảo và hồ sơ rồng ở 360–432 dp cao.

### 21/12/2026 · Tin chưa đọc theo mốc đã đọc, fuzz máy chủ, tăng tốc không trừ oan, bỏ ghi đĩa giữa lúc chơi

- Realm: chat liên minh đếm tin chưa đọc từ mốc `chat_read_at` của từng người; gửi tin không ghi vào dòng của thành viên khác. Tab hiện "Trò chuyện (n)". Sự kiện `progress.hq` và truy vấn P50/P90 thời gian đạt từng cấp Nhà chính.
- Fuzz có hạt giống cố định: bộ giải mã khung và luật lệnh của máy chủ đảo (C#), bộ lọc chat, khung niêm phong và phiên bản client (Node).
- Vật phẩm tăng tốc tính lại thời gian còn lại lúc xử lý: việc đã xong không trừ, còn ít thì chỉ trừ số cần.
- Client: nhịp 30 giây không còn gọi `PlayerPrefs.Save()`; cache chân dung ghi trên luồng nền. CI `check-player-io.mjs` chặn bật rich text và ghi đĩa đồng bộ mới. Chuẩn âm thanh ADPCM/Vorbis Streaming, sprite thế giới lưới Tight.
- Đối chiếu và backlog: [RISK-BATCH-8-BACKLOG](Docs/GDD-2.0/05-Production/RISK-BATCH-8-BACKLOG.md). Cần mở Unity để kiểm biên dịch và PlayMode.

### 21/12/2026 · Rủi ro đợt 7: index khóa ngoại, nhãn metric, canvas màn dị biệt, rung, chỉ báo mạng 2 tầng, runbook

- Realm: mọi khóa ngoại có index (lint `Backend/Realm/ddl-lint.mjs` trong `npm test`, chặn cả khóa `serial` 32-bit); 7 index thêm mới dựng không khóa ghi. Nhãn span chỉ nhận tập hữu hạn, tên endpoint lạ thành `other`.
- **Cỡ giao diện mặc định 100%** (Duy Anh chốt): bản lưu cũ đang 85% tự lên 100% một lần. Luật P3 mới: nhãn vai trò rồng ([G3.12](Docs/GDD-2.0/05-Production/P3-IAP-GUARDRAILS-V1.md)) và Lò Chuyển Hóa (G3.13).
- Client: canvas Expand theo tỷ lệ màn thật (tablet 4:3, máy gập không còn bị cắt); nút nhỏ nới vùng chạm tới 48 dp; rung vi mô theo nút Rung trong Cài đặt; mất mạng dưới 3 giây chỉ hiện chấm ở góc; model và rig rồng không cập nhật khi ngoài khung, 15 Hz khi camera xa. CI chạy `node Client/tools/check-ui-lifetime.mjs`.
- [Sổ tay sự cố 10 kịch bản](Backend/Realm/RUNBOOKS.md) và [đối chiếu đợt 7](Docs/GDD-2.0/05-Production/RISK-BATCH-7-BACKLOG.md). Cần mở Unity để kiểm biên dịch, thử rung và chỉ báo mạng trên máy Android thật.

### 21/12/2026 · Tái hiện trận lỗi, điểm nối dự phòng, khóa toolchain

- Mỗi trận PvE và trận giao hữu trên vương quốc lưu input bất biến 72 giờ. `node Backend/Realm/replay-battle.mjs <id>` chạy lại đúng trận và báo MATCH/MISMATCH; xem [OPERATIONS](Backend/Realm/OPERATIONS.md#tái-hiện-trận-đấu-và-điểm-nối-dự-phòng-21122026).
- `WINGS_REALTIME_URL` nhận nhiều origin cách nhau bằng dấu phẩy; origin chính treo thì sau 5 giây client chuyển sang origin dự phòng.
- CI chặn `renderer.material`, giữ `Resources/` trong ngân sách và kiểm khóa Unity/.NET/Node/Action/lockfile theo `toolchain.json`. `global.json` khóa .NET SDK 8.0.
- Đối chiếu đợt 6 và backlog P3/IAP: [RISK-BATCH-6-BACKLOG](Docs/GDD-2.0/05-Production/RISK-BATCH-6-BACKLOG.md).

### 21/12/2026 · Chế độ thử chữ dài trong Unity Editor

- Theo UX07, thêm **Wings to Light → Kiểm thử → Thử chữ dài (+40%)** trước khi chọn **Chơi Wings to Light**. Tăng chiều dài chuỗi hiển thị, giữ nguyên gói VI/EN, mã khóa, giá trị tham số và dữ liệu lưu. Không đưa chế độ này vào bản build.
- Bổ sung ca EditMode cho chuỗi giả và ca PlayMode kiểm tra chuỗi đó đến HUD, bảng công việc và kết quả PvE. Đây là công cụ phát hiện lỗi bố cục, không phải nghiệm thu toàn bộ ma trận TEXT_FIT_V1.

### 21/12/2026 · Văn hóa Invariant, tự nhả lớp chặn chạm, ngủ màn hình, giới hạn lệnh nặng

- Client đặt `InvariantCulture` cho mọi luồng trước khi nạp scene; CI chạy `node Client/tools/check-culture.mjs` chặn parse/định dạng phụ thuộc văn hóa máy. Hiển thị số vẫn qua `Fmt`.
- Nền mờ hướng dẫn tự nhả sau 8 giây khi không tìm thấy đích và ghi `input-watchdog` vào log. Màn hình chỉ giữ sáng khi xem lại trận hoặc đếm ngược tập kết.
- Realm: lệnh xã hội nặng (vào/rời bang, quản trị, báo cáo, phiếu hỗ trợ) giới hạn 6 lệnh mỗi phút mỗi tài khoản. `dr.mjs status` kiểm khe sao chép WAL; compose đặt `max_slot_wal_keep_size`.
- Đối chiếu và backlog: [RISK-BATCH-5-BACKLOG](Docs/GDD-2.0/05-Production/RISK-BATCH-5-BACKLOG.md). Cần mở Unity để kiểm biên dịch và PlayMode.
### 21/12/2026 · Màu Linear, chuẩn nhập asset, nút báo lỗi QA và co giãn độ phân giải

- Dự án chuyển sang **Linear Color Space**. Shader Wings to Light tự đổi màu đỉnh sRGB sang linear; xem [ART_BIBLE §6.1](Docs/GDD-2.0/02-World-Art-Audio/ART_BIBLE.md). Cần mở Unity, nhìn lại đảo, nở trứng, lai, trận PvE và UI bán trong suốt trên máy Android thật.
- `WingsToLightAssetImportRules` ép chuẩn ảnh và âm thanh khi nhập (tắt Read/Write, mipmap UI, ASTC Android, nhạc Streaming); CI chạy `node Client/tools/check-asset-imports.mjs`.
- Bản Editor, Development hoặc build `-wingsQa` có nút **BUG** (hoặc lắc máy) gửi ảnh, 200 dòng log, UID, RAM, FPS; xem [QA-BUG-REPORTER](https://github.com/nldanh13/wingstolight/blob/archive/unity-client/Client/tools/QA-BUG-REPORTER.md). Bản trial phát hành không có nút.
- Cài đặt › Hiển thị có **Tự điều chỉnh hiệu năng** (mặc định bật): cảnh đảo hạ 100 → 90 → 85 → 75% khi tụt khung hoặc máy nóng, UI giữ 100%. Chỉ có tác dụng trên Vulkan.
- Luật chặn trước cho P3 và IAP (tập kết, shadow-mute, đình chiến sau bảo trì, vinh danh, giá Webshop, OFAC, phễu thanh toán) ở [P3-IAP-GUARDRAILS-V1](Docs/GDD-2.0/05-Production/P3-IAP-GUARDRAILS-V1.md). Chưa bật gì.

### 21/12/2026 · Thu hoạch khi đường rồng bị chặn

- Trong **Wings to Light → Chơi Wings to Light**, nếu không thể cử rồng tới công trình đang có hàng, màn chọn rồng hiện **Thu hoạch trực tiếp** ngay dưới lời giải thích; nếu còn đường, vẫn cử rồng như trước.
- Chỉ gửi lệnh thu hoạch hiện có khi người chơi bấm. Không tự cộng tài nguyên, không dịch chuyển rồng, không đổi luật sản xuất hoặc dữ liệu lưu.
- Kiểm thử PlayMode dựng đường chắn, kiểm tra nút hết hiệu lực khi có bản đọc mới, bấm hai lần chỉ gửi một lệnh và số dư chỉ đổi sau phản hồi máy chủ giả lập. Cần chạy PlayMode trên Unity để xác nhận.

### 21/12/2026 · Đóng góp từng rồng trên màn kết quả PvE

- Hộp kết quả sau trận thắng hoặc thua ở bản Unity chung hiển thị sát thương thực gây/nhận và hồi máu thực hiện cho từng rồng. Số liệu là biến động HP đã ghi trong nhật ký trận, không tính khiên như sát thương nhận, không suy đoán khống chế và không chạy lại trận. Dùng tên tại thời điểm chiến đấu nếu bản ghi có ảnh chụp đội hình; bản ghi cũ chỉ có tóm tắt thì ghi rõ thiếu dữ liệu.
- Bản dịch VI/EN, kiểm thử tổng 64 bit, phân biệt hồi máu và dùng kỹ năng, không đọc nhầm rồng đã đổi khỏi đội, và kiểm tra bảng hiển thị từ luồng PvE/replay trong PlayMode. Không đổi máy chủ, thưởng, hồ sơ lưu, cân bằng hay gate P1. Không bổ sung tải replay cho luồng HTTP Editor thử nghiệm; cần xác nhận bố cục trên Unity Windows/Android.

### 21/12/2026 · Bản đồ PvE không chạy tác vụ cuộn khi đang ẩn

- Khi replay nằm trên ngăn xếp, cập nhật của đảo không dựng lại bản đồ PvE đang ẩn. Quay lại bản đồ sẽ đọc trạng thái mới và cuộn tới màn đã chọn nếu bố cục cần cuộn. Tác vụ cuộn hủy khi màn ẩn và chỉ chạy lại khi màn hoạt động.
- Thêm ca PlayMode tái tạo đường cập nhật khi đang xem replay rồi quay lại bản đồ. Không thay công thức trận, phát replay, dữ liệu lưu hay luật P1. Cần chạy lại ca trên Unity Windows để nghiệm thu lỗi Console.

### 21/12/2026 · Kiểm thử tiến trình vắng mặt qua 00:00 UTC

- Dùng cùng một bản lưu thử để đối chiếu mở đảo ở từng mốc với chỉ mở lại sau 14 giờ. Chạy ba ca nông trại hoàn tất nâng cấp ngay trước, đúng và ngay sau 00:00 UTC ngày thứ Hai; kiểm sản lượng cũ tới hạn nâng cấp, tiến độ ngày/tuần/toàn thời gian, chăm lõi và kết thúc bão khi không có người chơi can thiệp.
- Mở lại ở cùng thời điểm không tính thêm công việc; kiểm số dư không đổi khi chưa thu hoạch và gửi lại đúng mã thu hoạch không cộng lần hai. Chỉ dùng đồng hồ và hồ sơ thử trên máy chủ đảo hiện có; không có lệnh tua giờ trong bản phát hành, không thay cân bằng P1 hay mở PvP.
- Lượt kiểm thử này không xác nhận giao diện trên Unity Windows/Android hoặc máy chủ Internet.

### 21/12/2026 · Khôi phục hướng dẫn Local Tutorial Bridge ở 11/11

- Bản trước đã chặn nút Next ở cửa sổ chẩn đoán khi đủ 11 bước. Nay nút đó và đường gọi từ đảo dùng cùng bước kiểm tra trạng thái máy chủ; lời gọi đến muộn ở 11/11 không lập lệnh mới, không khóa ghi và không ghi đè nguyên nhân lỗi đang chờ xử lý.
- Kiểm thử cầu nối HTTP giả lập hai trường hợp: đóng/mở lại sau khi hoàn thành và mở lại sau khi máy chủ đã hoàn thành nhưng mất biên nhận. Trường hợp thứ hai giữ yêu cầu đã lưu, dùng lại đúng mã khi người chơi chọn thử lại và chỉ mở ghi sau khi đọc trạng thái xác thực. Không cấp thêm tài nguyên, đổi API hay thay dữ liệu P1.
- Trên Windows, đóng Unity và chạy `node Client/tools/prepare-editor-bridge.mjs` trước khi mở lại Editor. Kiểm thử trình điều khiển không thay thế chạy Unity/DPAPI thật.

### 21/12/2026 · Bảo vệ độ chính xác số liệu trong bản Unity chung

- PvE và máy chủ vương quốc đọc hệ số khắc chế từ điểm cơ bản nguyên (10.000 = 100%). Giữ nguyên hệ số P1, cách làm tròn, định dạng bản lưu và thang phần trăm trên giao thức Realm. Dùng trung gian 64 bit ở các phép tính sát thương, hồi máu và khiên đã rà soát; chưa mở rộng trường chỉ số/replay sang 64 bit.
- HUD hiển thị được toàn dải số nguyên 64 bit, kể cả giá trị âm nhỏ nhất; giữ K/M và locale VI/EN hiện hành. Kiểm thử xác nhận ID chuỗi và hai ID liền nhau lớn hơn giới hạn nguyên an toàn JavaScript không đổi qua save và snapshot gửi về Unity. Không thêm Snowflake, không di chuyển ID/hồ sơ hiện có.
- Không đổi catalog, manifest, freeze, giá, PvP, gacha hay IAP; không đưa dữ liệu thật vào staging. Các mục phục hồi cache tải từ xa, chế độ chống quá nhiệt và đối soát thanh toán chưa thuộc lần này. Cần kiểm giao diện và lưu/mở lại trên Unity Windows thật.

### 21/12/2026 · Nền tảng thị trường quốc tế, biểu tượng nguyên tố và thông báo đẩy thông minh

- Hồ sơ 18 locale của L10N 1.0 với chiều chữ, chuẩn hóa tag hệ điều hành và luật chỉ phát hành vi/en. Định dạng số tách khỏi bộ chữ UI (de-DE, fr-FR, hi-IN, chữ số Ả Rập), giá tiền thật chỉ là chuỗi nền tảng được cô lập hai chiều, helper bidi và luật lật bố cục RTL. Chưa bật locale mới, chưa có renderer chữ Ả Rập.
- Chín nguyên tố có hình riêng (lửa, lá, núi, tia sét, giọt nước, bông tuyết, gió, mặt trời, trăng khuyết), luôn hiện trên chip, ô đội hình PvE, phả hệ, hồ sơ rồng, màn lai và Sách rồng. Luật nét viền lãnh thổ ta/địch cho bản đồ phase sau.
- `PushPlanner`: giờ yên tĩnh 22:00–08:00 theo múi giờ máy (có giờ mùa hè), gom tin trong 30 phút, kinh tế tối đa một lần mỗi ngày, hai cảnh báo khẩn (bị tấn công, tập kết) mặc định tắt và chỉ chúng được vượt giờ yên tĩnh. Chưa có lớp gửi thật.
- Đề xuất văn hóa cho Mỹ, Nhật, Hàn, Đài Loan, Trung Đông ở [INTERNATIONAL-MARKETS-V1](Docs/GDD-2.0/00-Product/INTERNATIONAL-MARKETS-V1.md). Đổi thứ tự đợt locale cần sửa L10N 1.0 đang bị khóa, để PR riêng.
- Kiểm tại workspace: 803 .NET pass/1 skip, LQA inventory cập nhật. Chưa chạy Unity Editor hay thiết bị thật.

### 21/12/2026 · Phòng thủ nhiều lớp cho máy chủ vương quốc

- Giới hạn số kết nối WebSocket đồng thời theo dải IP /24 và /48 ở cả cổng đảo và cổng xã hội, trước khi xác thực. Chỉ tin địa chỉ do proxy TLS trên cùng máy ghi đè. Lớp chống DDoS ở biên (Cloudflare Spectrum hoặc AWS Global Accelerator, giới hạn theo ASN) và cách ẩn IP gốc được mô tả trong [hướng dẫn bảo mật](Backend/Realm/SECURITY.md), chưa triển khai.
- Socket xã hội ký từng lệnh bằng số thứ tự tăng dần và HMAC theo khóa riêng mỗi lần kết nối. Gói tin bắt được không phát lại, sửa hay chèn được. Client Unity tự bật. Máy chủ mặc định vẫn nhận client cũ, chuyển sang bắt buộc bằng `WINGS_REALM_SEAL=required`.
- Client hỗ trợ ghim khóa chứng chỉ, bắt buộc có khóa dự phòng và ngày hết hạn bộ pin để không khóa người chơi khi đổi chứng chỉ.
- Máy chủ có module xác thực thiết bị cho Google Play Integrity và Apple App Attest với thử thách dùng một lần. Chưa nối vào thao tác nào vì tài khoản Khách, bản đồ 4X và giao dịch sự kiện chưa có trong P1. Chưa có plugin Android và iOS.
- Thêm công cụ người vận hành: lệnh đền bù từ ngưỡng giá trị phải có người thứ hai duyệt, nhật ký quản trị chỉ ghi thêm và có chuỗi băm. Lệnh đã duyệt chưa cộng vào hồ sơ người chơi vì P1 không cho thêm nguồn tài nguyên. Mật khẩu cơ sở dữ liệu và Redis đọc được từ file do Vault/KMS cấp.
- Đã thử trên Linux với PostgreSQL 16 và Redis: 33 bài Node.js của vương quốc đạt, gồm thử chặn SQL tay sửa nhật ký và tự duyệt. 772 bài .NET đạt, 1 bỏ qua như trước. Mã giao diện biên dịch với .NET Standard 2.1. Chưa chạy Unity Editor, chưa thử ghim chứng chỉ trên Mono, Android hay iOS, chưa có thiết bị thật.

### 21/12/2026 · Quản trị liên minh kín và bảo vệ phiên chơi (tiếp tục PR #296)

- Tích hợp ngay RealmPanel trong bản Unity chung, không demo, không thay freeze hoặc mở P1/PvP production. Gate mới `WINGS_REALM_GOVERNANCE=1` chỉ cho realm kín mới; DB từ chối nâng guild legacy chưa migration và quay về mode legacy.
- R1–R5; R5 phân rank/quyền kick và rally PvE (bitmask), R4 thử việc 48h, rolling 3 kick/R4 và 10 kick/bang mỗi 24h (R5 miễn quota). Transaction PostgreSQL + fence + khóa realm, audit 30d, retry cùng request ID không trùng, Redis thông báo sau commit. UI VI/EN có xác nhận, quota, rank, audit riêng 20 mục cho R4/R5, rời bang vẫn giữ tiến trình và báo cáo đã lưu.
- Manual chuyển bang chủ cho R4 gia nhập đủ 7d; cảnh báo trong UI sau 5d offline, tick 60s sau 7d chọn người active 72h theo rank, proxy số rally đã resolve đúng guild trong 14d, ngày vào, power, UID. Dormant 30d ẩn tuyển thành viên, login đảo thật khôi phục. Giải tán đợi 72h mọi cỡ, hủy được, không tuyển/tập kết mới trong thời gian chờ; không đụng tài nguyên/đảo. Trần 30 thành viên chưa đổi.
- Kiểm thử mới: schema riêng 30 member và 20 kick cạnh tranh, quota/permission/idempotency, reload, chuyển quyền tranh chấp, fixture SQL tua 48h/5d/7d/30d/72h, disband/restore, archive giữ, expiry. C# transport thử promote/retry/reconnect và 5 kết nối trùng tài khoản bị từ chối, PlayMode kiểm UI. Không có GM cho production.
- Kiểm tại workspace: GameData/check-all, freeze 91 pin/53 catalog/15 contract, balance, 44 tools, LQA, Android isolation, Unity source guard, QA 5/5 và ad-free static đạt; Realm Node thuần 12 pass/10 skip do thiếu DB/Redis/.NET cục bộ. CI PR #298 trên commit `2d24f99ba2b6` (đã hợp nhất PR #297 về đồ họa): Realm **24/24 pass, 0 skip**, bao gồm PostgreSQL/Redis/C# thật, test quota/auto succession/disband, session conflict, raid archive và drain/resume; load 16 × 10 và QA lịch 7/14/30 ngày đạt. GameData, DTO, Windows runner guards, 764 .NET pass/1 skip Editor Bridge. Hai job Unity báo thiếu license và bỏ qua Editor/PlayMode; chưa kiểm hình ảnh/giao diện trên máy thật.
- Chưa có OAuth/Guest public, force logout, account deletion thực, shield/PvP, công trình/các quyền chưa tồn tại, đóng góp kinh tế đầy đủ, 50 thành viên hay scale lớn. Giữ phiên đầu (409). Chưa chạy Unity Editor/device; xem [runbook](Backend/Realm/OPERATIONS.md#quản-trị-liên-minh-vương-quốc-kín--21122026) trước khi bật realm kín.

### 21/12/2026 · Hình mẫu cho mọi công trình và icon vật phẩm

- Cả 17 công trình trong `buildings.json` có mô hình dựng bằng code riêng, lớn thêm chi tiết theo cấp. Mẫu mới: Nhà thợ xây, Học viện, Mỏ tinh thể, Kho tinh thể, Tháp canh, Tháp hộ vệ, Trạm hỗ trợ, Bến viễn chinh, Chợ, Nhà liên minh. Không còn công trình nào rơi về nhà mặc định.
- Trên đảo của máy chủ, Nhà thợ xây, Mỏ tinh thể và Kho tinh thể giờ hiện mô hình thay vì chỉ chiếm đất vô hình. Loại chưa có bản ghi catalog P1 vẫn không hiện. Không đổi giá, gate hay dữ liệu P1.
- Bảng màu tường/mái gom về `BuildingShapes.TryPalette`, dùng chung cho cảnh đảo, nhãn cấp và ảnh thu nhỏ. Thêm slot `model.building.*`, `portrait.building.*` và màu skin cho mọi công trình (SKINS.md sinh lại).
- Ô ảnh công trình ở màn Xây và bảng công trình vẽ ảnh thu nhỏ từ chính mô hình khi skin chưa có ảnh, thay khối màu + chữ cái. Ô túi đồ có icon nét theo loại vật phẩm (sách, cuộn, lửa tiến hóa, quặng, ngọc, đồng hồ cát, mầm, hộp).
- Đã kiểm: 764 .NET pass/1 skip, GameData/check-all, 44 kiểm thử tools, kiểm skin/Unity 6 tĩnh/assembly. Chưa biên dịch phần UI bằng Unity Editor và chưa chạy PlayMode; xem lại hình trong Editor trước khi duyệt art thật.

### 21/12/2026 · Chống phình báo cáo, tranh chấp và QA trước thương mại hóa (tiếp tục PR #295)

- Giữ cùng Unity Boot, hồ sơ/Realm hiện hành và P1 freeze. Không demo mới, không mở IAP, ad SDK, mua/bán tài sản, PvP/KvK hoặc thưởng mới. CI thêm kiểm tĩnh manifest/lock/plugin/marker quảng cáo và QA độc lập.
- Bản game chung Vương quốc → Tập kết hiển thị tối đa 10 báo cáo của chính participant trong 14 ngày. PostgreSQL một summary có cấu trúc mỗi report_id, tham chiếu per participant (không copy replay), ghi cùng giao dịch resolve, giới hạn đọc và cascade TTL; history giữ qua rời/disband, không lộ sang UID khác. Legacy result text ngắn giữ tương thích, không backfill. Không phải dịch vụ R2/replay PvP hoàn chỉnh.
- Regression tranh chấp bổ sung 50 support đồng thời (29 account và 21 retry) → 30 đội, 30 resolve → một report và 30 refs; kiểm truy cập/expiry/disband, hai CAS cùng version → một thành công. Thêm QA clock trong assembly test chơi tutorial, nhảy ngày 7/14/30, kiểm daily/weekly, tiền, lifetime và mở lại; process server không chấp nhận --time-warp. Không thêm GM command.
- QA mô phỏng offer off-by-default; cửa sổ trượt 2/24h và khoảng cách 3h, không dùng thật. Synthetic KvK top300 active 14 ngày + top10 + active count, chỉ báo cờ review, không tự ghép. Cashflow 180 ngày với 30/45/75 ngày lag giả định cho thấy margin ghi nhận +22.500 đơn vị mà buffer thiếu hụt đỉnh 76.950/83.700/91.600. Đây là mô hình minh họa, không phải dự báo giá hay ngân sách. Không mua quảng cáo, không chào bán gói lúc thua.
- Kiểm tại workspace: GameData/check-all, freeze 91 pin/53 catalog/15 contract, balance, 44 tools, LQA, Android isolation và Unity source guard; QA 5/5, ad-free static đạt, Realm Node thuần 12 pass/9 skip (không có DB/Redis/.NET trong phiên làm việc cục bộ). CI PR #296 (commit 0b7075ebdd9c8): Realm 23/23 pass/0 skip với PostgreSQL/Redis và C# thật, virtual calendar 7/14/30 ngày pass, shipping --time-warp bị từ chối; load 16 × 10 và drain/resume pass; 764 .NET pass/1 skip Editor Bridge; GameData, DTO, Windows runner guards pass. Hai job Editor báo thiếu Unity license và bỏ qua EditMode/PlayMode, chưa thử device. Không coi thử tải đã chứng minh 5k–10k.
- Block GCD1.10, D01/D23/D24/P3: ledger cap thực, chargeback/MoR, Store/thuế/pháp nhân, giá vùng, KvK và GM production; desktop Win/Linux hiện có workflow Editor, tôn trọng tài khoản thường, Mac chưa hỗ trợ, chưa xuất APK/IPA/PC trong lần này. [Runbook](Backend/Realm/OPERATIONS.md#pure-iap-báo-cáo-tập-kết-và-qa-trước-thương-mại-hóa-21122026) có giả định và nguồn đối chiếu chính thức.

### 21/12/2026 · Bảo trì và vận hành tài khoản (tiếp tục PR #294)

- Cùng cảnh Boot/Unity và máy chủ Realm hiện hành, không demo mới, không đổi dữ liệu cân bằng hoặc gate P1. Cấp lại mã truy cập nội bộ khi realm đã offline, có khóa độc quyền và fencing; giữ UID/snapshot/receipt, thu hồi mã cũ. Chỉ dành cho operator sau xác minh chủ sở hữu, không phải đăng nhập Google/Apple công cộng.
- Realm kín tùy chọn `WINGS_REALM_SUPPORT=1`: Cài đặt → Hỗ trợ và tab hỗ trợ ngay Vương quốc, 4 loại vấn đề, receipt/copy ID, danh sách riêng 5 phiếu, 3 mới/24h, retry không trùng, thời hạn 30 ngày. PostgreSQL lưu UID đã xác thực + phiên bản wire + thời gian, không thu nội dung tự do/mã máy/email/thông tin thanh toán. Operator tra cứu theo mã phiếu ở CLI; chưa có kênh CS/VIP hay quản lý bồi hoàn.
- Nhật ký liên minh: thành lập, gia nhập, rời bang ghi chung giao dịch; UI Việt/Anh hiển thị 12 mục gần nhất đủ điều kiện, chỉ member hiện tại xem từ lúc gia nhập. Không backfill hoặc cấp thêm quyền chủ bang.
- Bảo trì SIGTERM: chặn lệnh mới, chờ social đang xử lý và frame ghi đảo, kiểm exit của worker rồi mới nhả DB/Redis/lease. Quy trình dừng standby trước; chưa đóng băng hoặc cộng bù giờ bay. Đồng hồ đảo theo server; 1.000 poll liên tục không tăng thời gian và thử server clock lùi.
- RealmPanel áp Safe Area, giữ anchors cuối hợp lệ khi resize thoáng qua và tính lại khi rect ổn định; thêm PlayMode cho các tình huống resize, nhật ký và ticket. Tận dụng sáu hình thể DragonShapes/MeshKit hiện có, chưa thêm bộ rig. Chưa chạy Unity Editor, Android/fold/iOS trên thiết bị thật.
- Kiểm thử thực tế: 23/23 Realm (PostgreSQL, Redis, Colyseus, transport C#), 10 nhóm IslandServer; bài test khóa hàng DB và SIGTERM xác minh ghi xong, retry không nhân đôi. Thử tải khi 32 và 64 phiên còn online lúc tắt; 32/32 và 64/64 quay lại đúng hồ sơ/receipt. Lần 64: 1.280 read, p95 read 67,30 ms, open 254,00 ms, resume 260,79 ms trên loopback. Các lỗi test assertion/worker close ở lượt đầu đã sửa; chạy lại đầy đủ đạt. Không phải benchmark 5k–10k CCU. Hồi quy GameData/check-all, freeze 91 pin/53 catalog/15 contract, balance regression, 764 .NET pass/1 skip Editor Bridge, 44 tools pass; static LQA, Android isolation và Core/Domain compile đều đạt. Chưa chạy Unity PlayMode.
- Các cổng vẫn block: GCD1.10/D01/D23/D24 và P3 — OAuth/link reward, D2C, giá vùng/nạp thật, R1–R5/quyền phá công trình/auto succession; chưa cấu hình kênh Discord, chống RMT, CMP/age gate, xóa toàn tài khoản và backup, chưa chạy obfuscation/hotfix code. Dùng config/cập nhật server an toàn, không tải mã thực thi để né Store review. Xem [runbook](Backend/Realm/OPERATIONS.md#bảo-vệ-tài-khoản-hỗ-trợ-nhật-ký-liên-minh-và-bảo-trì-21122026).

### 21/12/2026 · Nền tảng vận hành dài hạn (tiếp tục PR #293)

- Giữ cùng Unity Boot, HUD, bản lưu và máy chủ hiện hành; không thêm demo, không thay manifest/freeze. Công cụ kiểm kinh tế qua resolver: 24 kịch bản đa tài nguyên 30/90/180/365 ngày. Kịch bản 3 lượt/ngày active: HQ24 ngày 180, 8.579.362 gỗ tồn (xả 18,01% nguồn vào), ngày 365 HQ25 và 31.583.452 gỗ (xả 6,61%). Đây là budget workload cũ giả định, không phải dự báo player thật.
- Công cụ 10.000 trận 5v5 trên bộ phân xử giao hữu Realm thật: 10 đội mẫu từ 30 loài P1, seed tái lập, đảo thứ tự/initiative, báo cặp áp đảo (31/90 cặp khác đội cần review, chưa bao gồm skill/gear/di truyền). Không tự tăng/giảm chỉ số.
- Vương quốc kín: lịch Hải đăng tùy chọn 2 giờ/ngày xoay 00/08/16 UTC, DB chặn ngoài giờ và ghim timetable theo realm; game hiển thị lần mở lại theo giờ máy. Không đổi gate, không thưởng, không mất tài sản. Bốn câu chat có sẵn tự hiện VI/EN đúng ngôn ngữ, không gửi nội dung sang dịch vụ ngoài. Không dịch tự do.
- Bản Unity chung: giữ mặc định 30 FPS, thực thi giới hạn sau chọn quality, auto chọn Low trên mobile RAM báo dưới 4GB, tôn trọng lựa chọn explicit; nghe tín hiệu thiếu RAM, nhả cache model không còn view giữ handle và cache sprite, unload assets không dùng tối đa một lần/30s. Thêm kiểm thử PlayMode cache và lịch đóng. Không tự nén lại art, chưa đo RAM/thermal/atlas/instancing trên máy thật.
- Test bot thụ động tùy chọn: chỉ đếm phiên có khoảng cách mutation sequence đều qua 12 mẫu, không lưu nội dung/ID, không tự phạt. Nâng harness tải disposable 2–64, test thật cả 32 và 64 cùng online; lần 64: 64 write + 1.280 read, restart 64, retry đủ; p95 read 93,20ms, open 372,90ms, resume 603,03ms (loopback). Lần 32: p95 read 28,49ms. Không tuyên bố 5k–10k hoặc chịu tải production.
- Thêm LFS cho định dạng nguồn art lớn mới, giữ file PNG/pin hiện có; CI báo cáo tổng hợp, workflow Android trial thủ công chỉ main với license và guard hiện hành. Chưa xuất APK/iOS hay chạy Unity Editor trên máy thật.
- Kiểm thử local: GameData/check-all, freeze 91 pin/53 catalog/15 contract, hồi quy 180 trận + 6 budget, audit kinh tế, 44 kiểm thử tools, 764 .NET pass/1 skip Editor Bridge, 9 nhóm IslandServer, 20 Realm pass không skip (PostgreSQL/Redis/Colyseus thật trong schema dùng một lần), load 32 và 64. Xem [hướng dẫn vận hành](Backend/Realm/OPERATIONS.md#độ-bền-6-tháng-phép-thử-và-cấu-hình-vương-quốc-kín).
- Quyết định còn block: GCD1.8–1.9/P1 freeze không mở sink mới, rồng mới/gear mới, giá và loot; D08/CA03/10/13/15 chưa mở mastery/nhánh mới, PvP tài sản, offline auto-rally, bảo hiểm thương tích và Event Engine thưởng 7/14 ngày cần gate/thiết kế duyệt. Đo full 5v5 skills, cân bằng sau 180 ngày, thiết bị Android 3–4 GB, chat translation API/privacy, tải hỗn hợp 5k–10k, signed builds và PITR là bước tiếp theo.

### 21/12/2026 · Vận hành vương quốc kín và chuẩn bị soft launch

- Tiếp tục trên main sau PR #292, giữ cùng Boot/Unity, máy chủ và hồ sơ. Tích hợp ngay Vương quốc → Liên minh/Trò chuyện: nút chặn/bỏ chặn chat, báo cáo theo ID tin thật, DB lưu mute/report, không chặn toàn bộ tương tác. Giới hạn 100 mute và 10 báo cáo mới/24h, báo lại không trùng; dọn báo cáo sau 30 ngày. Chưa mở chat công cộng.
- Vùng biển có tuần tra NPC tùy chọn (cờ ambient tắt mặc định), đánh dấu riêng, không giả online, không cấp tài nguyên hay liên minh giả. Kiểm tra gộp realm chỉ đọc: sức chứa, UID và tên bang trùng, chặn thực thi vì chưa có ô đảo chung/giao dịch gộp. Không sửa dữ liệu người chơi.
- Hai đường vào realm gửi wire 2; host mới vẫn nhận wire 1 mặc định; thử min 2 từ chối bản cũ. Nâng host trước client. Khi mất kết nối, giảm backoff lần đầu xuống 1 giây, giữ cơ chế đồng bộ snapshot/biên nhận trước khi gửi lại lệnh; chưa đo thời gian chuyển Wi-Fi/4G. Thêm chuỗi VI/EN qua Loc, cập nhật inventory LQA, và cue thu hoạch sau biên nhận được chấp nhận; không phát khi đọc lại/lệnh lỗi.
- FTUE tùy chọn tắt mặc định: snapshot máy chủ đã ghi trước, đếm cohort lần đầu quan sát trước intro trong 30 phút; mốc intro, trứng đầu, thu hoạch, tutorial, HQ3, chăm Lõi Đảo (không có Core level 3). Hồ sơ đã tiến triển không tính vào cohort. DB lưu theo UID nội bộ; không SDK quảng cáo/thiết bị. Tạo lệnh nội bộ chỉ đọc cho báo cáo FTUE/merge/report; chưa có policy xóa FTUE, admin panel RBAC hoặc xử lý report production.
- Kiểm tra cục bộ: GameData/check-all và freeze P1 đạt (91 pin, 53 catalog, 15 contract), 764 kiểm thử .NET đạt/1 bỏ qua do thiếu Editor Bridge; 44 kiểm thử công cụ client đạt; 9 nhóm kiểm thử tiến trình IslandServer đạt; 16 kiểm thử Realm đạt, không bỏ qua, gồm PostgreSQL/Redis/Colyseus thật trong DB thử riêng, hai client C#, FTUE, chặn bản cũ, NPC và mute/report. Thêm workflow Realm disposable để chạy lại khi thay đổi. Lần CI đầu trên PostgreSQL 17 phát hiện race khi releaser đóng kết nối chưa kịp nhả advisory lock; sửa graceful release đợi DB xác nhận nhả khóa trước khi tiến trình kế tiếp nhận vương quốc, kiểm thử lại.
- Chưa chạy Unity Editor/PlayMode/Windows/Android thực tế; kiểm thử PlayMode mới được viết, chưa xác minh hình ảnh/âm thanh/rung. Không triển khai máy chủ Internet, chưa thử tải/độ trễ trên mạng di động thực, chưa kiểm tra CI tại thời điểm ghi. Không đổi manifest, freeze lock, giá, loot hay bật P2/P3/P4.
- Cổng còn lại: full migration (tọa độ, guild và rank), anti-farm kinh tế chỉ khi có quyền chuyển/cướp, IAP/hoàn tiền xác thực và ledger, xóa tài khoản/retention, ATT nếu theo dõi quảng cáo, LQA bản xứ, CPI test có ngân sách được duyệt, admin RBAC và PITR/restore drill. Xem [runbook](Backend/Realm/OPERATIONS.md) để biết cấu hình thử và điều kiện pháp lý/store; chưa tuyên bố đủ điều kiện soft launch.

### 21/12/2026 · Bản đảo sống và đồ họa thay thế

- Dùng cùng một Unity Boot, không thêm game trình duyệt hay hồ sơ chơi riêng. Thêm bản xem hình khối (greybox), mô hình rồng dựng bằng code với hiệu ứng/hành vi theo công việc; đường nhập FBX và package Addressables cục bộ tùy chọn, kiểm SHA-256 và tiêu chí art trước khi dùng. Không có FBX đã được duyệt; không đưa tài liệu mẫu hay tài sản bên ngoài vào kho.
- Thêm Lõi Đảo thức tỉnh theo tutorial, cảnh đảo thay đổi, chăm lõi, cảnh báo, bão băng, trú ẩn hoặc phòng thủ bằng đội tới 5 rồng, xem lại trận gần nhất. Máy chủ kiểm quyền và mốc giờ, lưu v4, xử lý công việc khi vắng mặt và chống thực thi lặp. Không mất tài nguyên vì bão, không thêm tiền/thưởng hoặc mở ranked trong P1.
- Bổ sung Hải đăng Mầm Xanh trong tab Tập kết khi quản trị viên bật `WINGS_REALM_CONTEST=1`. Vòng 5 phút, mỗi UID đăng ký đội một lần, liên minh có nhiều đội nhất thắng, hòa khi đồng điểm, lưu PostgreSQL; chưa phải hành quân PvP chiếm lãnh thổ thực tế.
- Kiểm tra dữ liệu và freeze P1 đạt. 764 kiểm thử .NET đạt (1 bỏ qua do thiếu cấu hình Editor Bridge), bộ kiểm thử tiến trình máy chủ gồm migration, phòng thủ và hồi phục offline đạt. 44 kiểm thử công cụ/skin đạt; 13 kiểm thử vương quốc với PostgreSQL, Redis và Colyseus đạt, có tranh điểm và kết nối lại.
- Các assembly Unity Editor và kiểm thử biên dịch với thư viện tham chiếu; chưa chạy PlayMode trực tiếp, chưa kiểm nghiệm đồ họa/animation trên Unity Editor hay Windows x64. Package Addressables là tùy chọn chưa nghiệm thu runtime. Bước tiếp theo: thử hình ảnh thật, Profiler, lưu v4 và hai máy chơi qua mạng trước khi mở rộng.

### 21/12/2026 · Quần đảo, hành quân và vương quốc

- Giữ đảo 3D, LOD, nuôi, lai, ấp, gia phả, kỹ năng, trang bị, 20 màn PvE và lịch sử trận trong một trò chơi. Máy chủ chọn kết quả lai bằng bộ sinh ngẫu nhiên an toàn. Chỉ khi nhận rồng mới trả loài, độ hiếm và gen. Thời gian ấp vẫn hiện để người chơi lên kế hoạch.
- Trinh sát, khai thác ở mỏ cá nhân, gọi về giữa đường, xem trận luyện tập NPC sau chuyến đi. Máy chủ giữ đường bay và mốc thời gian, khóa rồng đang bận, tự nhập hàng một lần cả khi thoát nhiều ngày. Mỏ cộng đồng và nghiên cứu chưa mở.
- Colyseus quản lý phiên trên từng đảo. PostgreSQL lưu hồ sơ trước khi xác nhận. Một kết nối riêng đồng bộ vùng biển, lời mời và kết quả giao hữu. Liên minh dùng Redis Pub/Sub để báo thay đổi và PostgreSQL lưu thành viên, chat, kết quả tập kết. Các trận này không đổi kho đồ.
- Đã thử bằng C# trên Linux từ đảo mới qua 11 bước hướng dẫn, nâng Nhà chính, trinh sát và khai thác. Đã thử hai tài khoản qua Colyseus, WebSocket, PostgreSQL và Redis, gồm chuyển vùng, đấu có xác nhận, lập nhóm, gửi tin, tập kết và kết nối lại.
- Đã thử 16 tài khoản cục bộ với 480 lượt đọc và khởi động lại máy chủ. Cả 16 khôi phục đúng hồ sơ, gửi lại lệnh giữ nguyên biên nhận. Giới hạn 5.000 tài khoản mỗi vương quốc và 32 phiên cùng lúc là cấu hình mặc định. Chưa kiểm chứng ở quy mô đó.
- Đã thử dừng đột ngột máy chủ game đang hoạt động. Máy chủ dự phòng nhận lại cả hai cổng, mở đúng đảo và không thực hiện lại lệnh đã lưu. Chưa thử dự phòng cơ sở dữ liệu hay sao lưu bằng Docker.
- Còn phải chạy trực tiếp Unity Editor, thử thao tác chuột và cảm ứng, đo Profiler và Frame Debugger khi zoom, xuất Windows x64 và thử chuyển phiên giữa hai máy. Biên dịch bằng thư viện Unity chỉ kiểm tra mã nguồn.

### 21/12/2026 · Phòng Colyseus và zoom toàn đảo

- Dùng chung hồ sơ cho đường kết nối cũ và phòng Colyseus cục bộ. Khi có thay đổi, máy chủ chủ động đẩy trạng thái. Nếu mất mạng, game giữ mã lệnh cũ và đồng bộ lại trước khi gửi tiếp. Chưa triển khai dịch vụ Internet hay mở PvP.
- Zoom xa hơn 190 ô để xem biểu tượng phẳng. Zoom gần hơn 170 ô để khôi phục mô hình. Cây dùng chung một lưới tĩnh, nhân vật dùng một lưới cập nhật theo vị trí. Ẩn bóng và chi tiết nhỏ ở tầm xa. Rồng vẫn di chuyển và thợ vẫn làm việc.
- Đã thử kết nối bằng SDK Colyseus và mã C# dùng trong Unity trên Linux. Máy chủ gửi trạng thái trứng đến hạn khi client đứng chờ. Gửi lặp lệnh nhận rồng rồi mở lại hồ sơ bằng đường kết nối cũ vẫn chỉ có một rồng.
- Đã thêm ba kiểm thử PlayMode cho LOD. Chưa chạy Unity Editor, đo GPU hoặc chạy game trên Windows. Chưa có số liệu FPS thực tế.

### 17/12/2026 · Lịch sử đấu, tua trận và dùng lại đội hình

- Sau hướng dẫn, mở **Lịch sử đấu** từ **Đảo của tôi** hoặc bản đồ **PvE**. Chọn một trận để xem thời điểm đấu, kết quả, chiến thuật, vị trí, HP cuối trận, XP và thưởng. Nếu cùng màn đã có lần thắng trước trong danh sách, bạn có thể so thời gian thắng.
- **Xem lại 3D** hỗ trợ tạm dừng, tua tiến hoặc lùi 5 giây và phát từ đầu. Xem xong sẽ trở lại trận đã chọn. Không dùng lượt thưởng hay cộng XP lần nữa. Bản ghi vượt 64 KiB giữ tóm tắt và đội hình, bỏ phần phát lại.
- **Dùng lại đội hình** mở màn chuẩn bị và giữ các vị trí còn hợp lệ. Ô thiếu rồng báo số ô và tên rồng. Có thể đổi rồng, chỉnh chiến thuật rồi mới bấm đấu. Máy chủ vẫn kiểm tra đội và giới hạn thưởng như trước.
- Giữ nguyên thư mục lưu khi nâng cấp. Hồ sơ cũ mở được và bắt đầu ghi lịch sử từ trận mới đầu tiên. Đã thử mở hồ sơ do máy chủ bản trước tạo, gửi lại lệnh, giữ đúng 10 trong 12 trận và xem lại sau 48 giờ mô phỏng.
- Đã kiểm tra lưu, mở và tua trận ở cả 20 màn với đội 5 rồng. 749 bài kiểm tra .NET và 107 bài Node.js đạt. Một bài tích hợp Editor Bridge bị bỏ qua vì thiếu cấu hình máy chủ thử riêng. Kiểm tra dữ liệu P1 đạt.
- Đã thử máy chủ đóng gói trên Linux và tạo gói máy chủ Windows x64. Mã giao diện đã biên dịch với thư viện tham chiếu Unity. Chưa chạy Unity Editor, PlayMode và bản game Windows thực tế.

### 17/12/2026 · Tích hợp đảo và lưu tiến trình

- Gộp lối vào Unity. Máy chủ đi kèm dùng một hồ sơ, kiểm tra lệnh và ghi cả kết quả trước khi báo thành công. Dữ liệu thử tạm thời trước đây không có bản lưu để chuyển sang.
- Khi trở lại, **Đảo của tôi** ghi số việc đã xong và số rồng đã lớn thêm từ lần chơi trước. Trong **Thông tin** của nông trại hoặc mỏ đã tích đủ sản lượng, bạn có thể nhờ rồng rảnh đi thu hoạch. Rồng chỉ mang tài nguyên về khi máy chủ xác nhận.
- Giữ các thay đổi giao diện trên [bản cập nhật gần nhất](https://github.com/nldanh13/wingstolight/commit/bb3f928fa1a54a796cc9586e6dcfd44830bf11aa), gồm ảnh công trình, chân dung rồng, thẻ thông tin gọn hơn và hiệu ứng thưởng bay vào túi.
- Đã thử tạo thủ lĩnh có tên tiếng Việt, dừng tiến trình máy chủ, kết nối lại, gửi lặp, mở hai phiên, lỗi ghi, tệp hỏng và khôi phục sau **48 giờ mô phỏng**. Kiểm tra lại gia đình ba rồng, kỹ năng, tài nguyên và tiến độ xây đảo.
- Đã kiểm tra logic C#, dữ liệu P1, mã giao diện và đóng gói máy chủ. Kiểm tra bằng thư viện tham chiếu và điều khiển giả lập chưa xác nhận hiển thị, âm thanh hoặc cảm ứng trong Unity.
- **Khi cập nhật game**, giữ nguyên thư mục lưu. Không đưa tệp chơi cá nhân vào GitHub.

### 17/12/2026 · Các mốc đã gộp vào bản chung

- [#289](https://github.com/nldanh13/wingstolight/pull/289) · Đảo chung, máy chủ cục bộ, hồ sơ chơi tiếp và nhật ký này.
- [#288](https://github.com/nldanh13/wingstolight/pull/288) · Nuôi rồng ba giai đoạn, huấn luyện, đội hình gia đình và trận đấu 3D.
- [#287](https://github.com/nldanh13/wingstolight/pull/287) · Nhà ấp, chọn cặp, di truyền và gia phả.
- [#286](https://github.com/nldanh13/wingstolight/pull/286) · PvE trên đảo và phát lại trận.
- [#285](https://github.com/nldanh13/wingstolight/pull/285) · Rồng chuyển tài nguyên.

Các lần sau cập nhật bảng trên cùng và thêm mục mới ngay dưới tiêu đề lịch sử. Ghi ngày, thay đổi người chơi nhìn thấy, phần đã kiểm chứng và việc còn lại.
