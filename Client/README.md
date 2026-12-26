# Client Wings to Light · Godot 4 Standard

Project Godot **4.8 Standard** viết bằng GDScript, màn hình ngang 1280×720, renderer Compatibility. Không dùng bản Godot .NET. Client chỉ gửi lệnh và vẽ dữ liệu; mọi kết quả do `Backend/IslandServer` quyết định.

## Chơi trên máy tính

Cần Godot 4.8 Standard, Node.js 22 và .NET SDK 8 (chỉ để dựng máy chủ). Nếu lệnh `godot` không có trong PATH, đặt biến `GODOT` bằng đường dẫn tới tệp chạy.

```sh
dotnet build -c Release Backend/IslandServer
npm ci --prefix Backend/Realtime
node Client/tools/play-local.mjs          # chơi tiếp đảo đang có
node Client/tools/play-local.mjs --new    # tạo đảo mới
node Client/tools/play-local.mjs --p1     # tắt các tính năng sau P1 (Học viện, thám hiểm, bão đảo, trang trí, di truyền tiềm năng, cốt truyện, tiến hóa)
```

Để sửa cảnh, mở `Client/project.godot` bằng Godot Editor. Bấm Play trong Editor sẽ hiện màn nhập địa chỉ và mã mời, vì máy chủ chỉ tự mở khi chạy qua `play-local.mjs`.

## Chơi trên điện thoại Android

Cần Android SDK 36 (platform-tools, build-tools 36.1.0), JDK 17, bộ xuất Android của Godot 4.8 và điện thoại ARM64 đã bật Gỡ lỗi USB. Đặt `ANDROID_HOME` và `JAVA_HOME` trước.

```sh
node Client/tools/build-android.mjs           # tạo Client/build/WingsToLight.apk
node Client/tools/play-android.mjs --new      # cài lên điện thoại, mở máy chủ, tự điền mã mời
node Client/tools/play-android.mjs            # chơi tiếp đảo cũ
```

Không muốn cài Android SDK thì tải `WingsToLight-apk-thu` trong lượt chạy **Bản Android** trên GitHub Actions, đặt vào `Client/build/WingsToLight.apk` rồi chạy lệnh thứ hai (vẫn cần `adb`). Gói Google Play xuất bằng `build-android.mjs --aab` với khóa ký riêng; xem [Bản Android thử](tools/ANDROID-TRIAL-LQA.md).

## Kiểm tra

```sh
godot --headless --path Client --import                       # một lần sau khi tải mã
godot --headless --path Client --quit                         # nạp project
godot --headless --path Client res://tests/run_tests.tscn     # test GDScript
xvfb-run -a godot --rendering-driver opengl3 --resolution 1280x720 --path Client res://tests/scene_cost.tscn   # lượt vẽ và tam giác của đảo 40 rồng
node Client/tools/check-live.mjs                              # hướng dẫn, xây, mất mạng, mở lại, với máy chủ thật
node Client/tools/check-live.mjs --rough                      # lệnh qua mạng chập chờn: đứt giữa lệnh, đổi Wi-Fi sang 4G
node Client/tools/check-monkey.mjs                           # phát lại đảo do bot máy chủ tạo ra, mở màn và bấm nút ngẫu nhiên
node Client/tools/check-monkey.mjs --live 4000 7               # client tự bấm trên máy chủ thật, tìm nút sáng mà bấm vào bị từ chối
node Client/tools/check-live.mjs --ui anh/                    # chơi bằng cú chạm và chụp ảnh
node Client/tools/check-live.mjs --ui anh/ --lang en --size 1600x720 --cutout 90   # tiếng Anh, màn 20:9 có tai thỏ
node Client/tools/check-live.mjs --ui --lang en --size 1600x720 --cutout 90 --stretch 0.4   # chữ dài thêm 40%, tìm nút tràn, đè hoặc quá nhỏ
node Client/tools/check-live.mjs --ui --size 1024x768 --text 1.5   # màn 4:3 với cỡ chữ lớn nhất trong Cài đặt
node Client/tools/check-live.mjs --pve anh/                   # đánh PvE bằng cú chạm; cần lệnh faketime (Linux)
node Client/tools/check-live.mjs --research anh/              # Học viện bằng cú chạm; cần lệnh faketime (Linux)
node Client/tools/check-live.mjs --expedition anh/            # bản đồ quần đảo và đoàn thám hiểm; cần lệnh faketime (Linux)
node Client/tools/check-live.mjs --storm anh/                 # chăm Lõi Đảo và chống một đợt bão; cần lệnh faketime (Linux)
node Client/tools/check-toolchain.mjs                         # đúng phiên bản, không lẫn C# hay tệp Unity
```

## Cấu trúc

| Thư mục | Nội dung |
|---|---|
| `scripts/core` | Kết nối, mã hóa gói tin, phiên chơi, lưu lệnh đang chờ, ngôn ngữ, cài đặt, âm thanh |
| `scripts/domain` | Đọc danh mục và tính phần hiển thị: hướng dẫn, nhiệm vụ, ô xây, ấp, lai, kỹ năng, trang bị, túi, thư, luật ra trận, đọc nhật ký trận |
| `scripts/world` | Đảo 3D, camera, công trình, rồng, sân đấu và kẻ địch |
| `assets/models` | Công trình và vật trên đảo và kẻ địch nhập từ `art/buildings`, `art/props`, `art/enemies` bằng `tools/import_buildings.gd`; người từ `art/people` bằng `tools/import_people.gd`; 30 loài rồng và chuyển động sinh bằng `tools/build_models.gd`. Không sửa tay |
| `scripts/ui` | Bộ khung giao diện, HUD và các màn hình |
| `assets/icons` | Hình trứng, vật phẩm, trang bị, huy hiệu, dấu mùa, sinh bằng `tools/generate-icons.mjs`, không sửa tay |
| `data` | `catalog.json`, `pve.json`, `research.json` và `world.json` sinh từ GameData bằng `tools/generate-catalog.mjs`, không sửa tay |
| `assets/audio` | Nhạc và hiệu ứng, sinh bằng `tools/build-audio.mjs`, không sửa tay |
| `theme` | `wings_theme.tres` sinh bằng `tools/build_theme.gd` |

## Sửa hình rồng và công trình

Màu, sừng, đuôi của từng loài nằm ở `tools/models/dragon_specs.gd`, nét riêng (bờm, mang, cần đèn...) vẽ ở `tools/models/dragon_features.gd`; công trình ở `tools/models/building_sculptor.gd`; chuyển động ở `tools/models/dragon_clips.gd`, riêng cử chỉ đời sống đọc từ `GameData/GCD-1.0/animation_keyframes.json`. Sửa xong chạy lại, có thể kèm mã để chỉ dựng vài model:

```sh
godot --headless --path Client -s res://tools/build_models.gd -- DRG_001 BLD_001
```

Gen ngoại hình vẽ lên model lúc chơi: `scripts/world/gene_look.gd` và `shaders/dragon_genes.gdshader`. Model mang sẵn vùng màu ở alpha của màu đỉnh, chỗ trên thân ở UV, và hai xương `horns`, `tip` để kéo dài sừng và chót đuôi, hai xương `eyes`, `lids` để nhắm mắt.

Model của họa sĩ: thả `DRG_xxx.glb` vào `art/dragons/`, `tools/import_dragon.gd` tự đổi thành model trong game. Quy ước ở [Nhập rồng 3D](../Docs/NHAP-RONG-3D.md). Công trình: các bước ở [Art brief](../Docs/ART-BRIEF-ALPHA.md#6-giao-tệp-và-duyệt).

Rồng đứng đâu, làm gì trên đảo: `domain/mood_rules.gd` (dáng theo trạng thái máy chủ), `world/island_paths.gd` (đường đi, chỗ làm), `world/dragon_view.gd` (hành vi), `domain/kin_rules.gd` (ai là người nhà của ai), `domain/temper_rules.gd` (tính cách).

Ảnh nhỏ của rồng đang nuôi chụp từ model này bằng `scripts/ui/portraits.gd`: gọi `UiKit.dragon(dragon, cỡ)` hoặc `Portraits.image(dragon, cỡ)`, không dùng `UiKit.portrait` (ảnh chung của loài).

Test giữ trần 3.000 tam giác mỗi công trình và 4.500 mỗi rồng.

## Sửa hiệu ứng trận

Công thức chiêu, phong cách nguyên tố và hình vẽ tách riêng; cách sửa ở [scripts/world/fx/README.md](scripts/world/fx/README.md). Trần 20 hệ hạt và 300 hạt có test giữ.

## Sửa giao diện

- Hình dáng nút, thẻ, cửa sổ nằm ở `tools/build_theme.gd`, màu ở `scripts/ui/palette.gd`. Sửa xong chạy `godot --headless --path Client -s res://tools/build_theme.gd`.
- Nền có chiều sâu là `scripts/ui/painted_box.gd` (chuyển sắc, vệt sáng, chân nổi, vân gỗ), vẽ bằng nét nên không cần ảnh. Vân gỗ sinh bằng `tools/build_skin.gd`. Huy hiệu tiêu đề của từng màn ở `scripts/ui/crest.gd`, phông trời ở `scripts/ui/vista.gd`.
- Màn khởi động đặt mọi thứ theo tọa độ của tranh nền: tranh và logo ở `scripts/ui/boot_picture.gd`, thanh tải ở `scripts/ui/boot_bar.gd`, chữ ở `scripts/ui/boot_progress.gd`. Ảnh là `boot.*` và `logo.wings` trong skin.
- Bản đồ có biển dùng `scripts/ui/isle_chart.gd`: đưa các đoạn đường và màu đất, shader tự vẽ bờ cát, nước nông và bọt sóng quanh chúng, một lần thành ảnh. Cây và mốc của từng vùng ở `scripts/ui/isle_art.gd`.
- Mỗi màn nhiều nhất một nút vàng (`PrimaryButton`). Vùng chạm tối thiểu 64 × 64 px ở khung 1280 × 720.
- Chuyển động phản hồi đi qua `scripts/ui/juice.gd`, tự tắt khi bật Giảm chuyển động. Màn trống dùng `UiKit.empty`, phần thưởng dùng `UiKit.reward_flow`.
- Lượt chơi `--ui` và `--pve` đo bố cục ở mỗi điểm chụp và báo dòng `LAYOUT` khi nút ra khỏi màn hình, đè nhau, quá nhỏ hoặc chữ bị cắt mất.

- Cỡ chữ theo Cài đặt (100, 115, 130, 150%) nhân vào theme. Trên 140%, `GameWindow`, `SmallWindow` và hộp thoại cuộn được (`FitScroll`), lưới bớt cột (`UiKit.columns`); hình tự nhận cú kéo thì vào nhóm `UiKit.KEEPS_DRAGS`. Nhãn cần cỡ riêng thì gọi `UiKit.sized`, không gán thẳng `font_size`.
- Bố trí chung của cửa sổ: tài nguyên màn đó tiêu ở góc phải tiêu đề (`_spends`), con số nằm cạnh khu nó nói tới (`UiKit.section`), còn giá, thời gian và lý do bị khóa đứng ngay trên nút chính ở đáy cột phải. Nút phụ nằm trên hoặc bên trái nút chính.
- Chỉ để ra thứ giúp người chơi quyết định ngay lúc đó. Chỉ số quen thuộc dùng ký hiệu và số (`UiKit.gauge`, `Glyph`), tên đầy đủ hiện khi chạm (`Hint`) và luôn có trong `accessibility_name`. Trạng thái bình thường thì không cần lời.
- Thẻ công trình trên đảo (`bottom_card.gd`): bên trái là hình và nút dời chỗ, giữa là tình trạng, giá và lý do bị khóa, bên phải là mọi việc làm được với nút chính ở dưới cùng. Nút phụ mới thì thêm vào `choices`, `_pair_up` tự xếp hàng. Quà nhận khi đang mở cửa sổ hiện ở thanh tiêu đề (`GainCards`), không đè lên nội dung. Chữ nhỏ nhất là 16 px ở khung 1280 × 720, `layout_audit.gd` báo khi nhỏ hơn.
- Hộp nhỏ vài dòng kế thừa `SmallWindow`, màn đầy đủ kế thừa `GameWindow`. `VisitLog` ghi lần mở đảo gần nhất trên máy để hộp "Khi bạn vắng mặt" (S13) kể đúng việc đã xong; nó không chứa số dùng cho luật chơi.
- `TodoRules` sinh danh sách Việc cần làm cho cả HUD và màn Nhiệm vụ. Việc mới thêm vào `Kind` theo đúng thứ tự ưu tiên của S21.
- Dữ liệu đảo có thể đổi khi ngón tay còn đang nhấn. Màn tự dựng lại theo dữ liệu máy chủ thì gọi qua `UiKit.when_released`, nếu không nút đang nhấn bị thay và cú chạm mất.
- Loại nhiệm vụ mới cần một chỗ đến trong `QuestScreen.lead_to`; test báo lỗi nếu Đi tới không dẫn đi đâu.

## Đã có

Hướng dẫn 11 bước, tạo thủ lĩnh, đảo 3D, model riêng cho từng công trình và từng loài rồng (ba độ tuổi, chín chuyển động), xây, nâng, dời công trình và hủy việc đang xây, cho nhiều thợ cùng làm một việc, tạm dừng rồi làm tiếp, tự lát và gỡ đường, trang trí đảo (30 món), mở rộng đảo, giao rồng giúp sản xuất và giúp xây, đặt tên, chọn rồng đại diện và thả rồng về tự nhiên, thu hoạch, cho rồng ăn và cài đặt tự cho ăn, xem rồng còn bao lâu thì lớn và dùng Xúc tác tăng trưởng, đàn rồng và Khu bảo tồn, hồ sơ rồng (kỹ năng, dạy kỹ năng cho rồng cùng họ, trang bị, di truyền: tám tiềm năng, phân tích gen, tiến hóa ba bậc với hình tạm), ấp trứng, lai, chế tạo, túi đồ, thư, Sách rồng, nhận nhiệm vụ, cốt truyện (5 chương, 25 nhiệm vụ có lời thoại), Hành trình đầu tiên (mười mục tiêu, lát đường, dọn cây đổ), bụi rậm, cây và đá mọc lại để dọn lấy tài nguyên, đánh PvE (bản đồ 20 ải, chuẩn bị đội, trận 3D phát lại theo nhật ký máy chủ với hiệu ứng theo kiểu kỹ năng và nguyên tố, cảnh báo chiêu của trùm, kết quả, lịch sử đấu), Học viện, chuyên môn công trình, hàng chờ xây, xong miễn phí khi việc xây hoặc nghiên cứu gần hết giờ, bản đồ quần đảo và đoàn thám hiểm (dò đường, khai thác, đánh tập), Lõi Đảo và bão băng, hồ sơ thủ lĩnh và tiến độ thành tựu, sự kiện tuần, ngày lễ và bộ trưng bày, cây phả hệ ba đời, cài đặt, tiếng Việt và tiếng Anh, nhạc ngày, đêm và trận, tiếng biển, 21 hiệu ứng âm thanh, giọng rồng riêng theo nguyên tố, loài, cỡ và tuổi, rung, bản APK, tự nối lại và gửi lại lệnh dang dở đúng một lần.

## Chưa có

- Học viện: các nghiên cứu ghi "Sắp có" (máy chủ chưa áp dụng tác dụng).
- Chuyên môn của Kho: có trong GameData nhưng chưa mở, vì chưa có gì lấy được tài nguyên của đảo nên phần bảo vệ thêm vô ích.
- Hàng chờ xây: kéo thả để đổi thứ tự (hiện dùng nút lên).
- Quần đảo: bãi góp sức, đảo bạn bè.
- Đổi tên thủ lĩnh: chưa có lệnh trong hợp đồng P1.
- Trạng thái Trói, Nặng nề, Đẩy lùi và phản ứng Bùn lầy: cần di chuyển trong trận.
- Chế độ vương quốc (Realm) và ký gói tin phiên.
- Model 3D của họa sĩ: rồng, công trình và 25 kẻ địch đang dùng model tự dựng từ `tools/models`, chưa qua duyệt mỹ thuật. Chụp soát cả loạt bằng `tools/shoot_models.gd`.
- Chưa thử trên điện thoại Android thật.

Bản Unity trước đây nằm ở nhánh `archive/unity-client`. Lý do chuyển ghi ở [ADR 0014](../Docs/adr/0014-client-godot-4-standard.md).
