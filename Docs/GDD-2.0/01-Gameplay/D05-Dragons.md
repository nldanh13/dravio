# D05 — Cá thể rồng, phát triển và trang bị

**Cập nhật ưu tiên 2026-12-05:** Các lựa chọn D05 là lịch sử; đọc theo [D01](D01-Account.md), [D08](D08-Evolution.md), [D09](D09-Elements.md), [D10](D10-Skills.md). D05.06–08: tối đa 3 nguyên tố (DIR.06), không nguyên tố ẩn, chủ đạo ổn định, không tự chọn affinity cao nhất. D05.21: tiến hóa không đổi kích thước. D05.30: không bond/buff từ giao lưu thủ lĩnh; quyền lợi đại diện khác chỉ áp nếu còn tương thích. D05.41–47: không nguyên tố làm điều kiện kỹ năng, không EXP/rarity kỹ năng, chỉ nâng bằng vật phẩm chung tới Lv5, không nhánh chức năng mới; giữ ID/cấp/pity khi tiến hóa, một loadout, ô chung, đổi tay miễn phí tại đảo, không tự đề xuất/trang bị. D05.39–40 về trang bị vật phẩm khác không bị mặc nhiên thay bằng luật loadout kỹ năng. Không dùng mô tả cũ trái các quyết định này làm yêu cầu triển khai.


**Đặc tả gameplay đang xây dựng | 2026-12-04.** Nguồn: [checkpoint quyết định](../CHECKPOINT_2026-12-04.md), với các quyết định mới D08 được tham chiếu khi liên quan. Nội dung diễn giải từ quyết định đã chốt; các UI, mô hình dữ liệu, kiểm thử và chi tiết ghi là đề xuất chưa được duyệt riêng. Không phải bản chép nguyên văn hội thoại. **Đặc tả chi tiết và số liệu:** [D05-Dragons-Detail.md](D05-Dragons-Detail.md).

## 1. Mục tiêu thiết kế và định danh (D05.01–04)
Rồng là cá thể sống có lịch sử riêng, không phải một đơn vị quân đội tiêu hao. Mỗi rồng được xác định bởi họ hình thái, chủng loài, nguyên tố, độ hiếm, vai trò, tính cách, tuổi sinh học và chuyên môn. Họ, loài và nguyên tố là các chiều độc lập, không đồng nhất. Hai rồng cùng loài có thể khác màu sắc, tiềm năng, vai trò và lịch sử phát triển. Tên và ID cá thể cần duy trì xuyên suốt tiến hóa, chuyển sở hữu hoặc thay đổi trang bị.

Bảy bậc độ hiếm đã chốt: Common (Thường), Uncommon (Không phổ biến), Rare (Hiếm), Epic (Sử thi), Legendary (Huyền thoại), Mythic (Thần thoại), Primordial (Nguyên thủy). Độ hiếm phản ánh tiềm năng và khả năng đặc biệt chứ không quyết định thắng thua. Rồng phổ biến được đầu tư tốt vẫn có giá trị. Bảng màu, danh sách loài, danh sách họ và xác suất xuất hiện chưa chốt.

## 2. Các trục phát triển (D05.05–13)
| Trục | Ý nghĩa và giới hạn |
|---|---|
| Độ hiếm | Có thể thay đổi qua tiến hóa/di truyền/điều kiện đặc biệt; có trần loài, ngoại lệ có kiểm soát (D08.14) |
| Nguyên tố | Số lượng linh hoạt; độ tương thích mỗi nguyên tố độc lập, cao nhất là chủ đạo; bẩm sinh, huấn luyện, môi trường, tiến hóa |
| Cấp độ | EXP tích lũy qua hoạt động, có giới hạn cá thể dựa trên tiềm năng/gen/hiếm/tiến hóa |
| Tuổi | Sinh trưởng độc lập cấp độ (D06); già không chết |
| Tiến hóa | Hình thái và năng lực theo nhánh, không tự tăng cấp, không đổi kích thước, không tự đổi kỹ năng (D08) |
| Tiềm năng | Nền tảng di truyền, có ngân sách, không phải chỉ số hiện hành (D07) |

EXP đến từ chăm sóc, chiến đấu, huấn luyện, khám phá, xây dựng và sản xuất; hiệu suất có thể theo vai trò. Giao lưu tự động thủ lĩnh–rồng không cho EXP (D01.18–20). Chỉ số phân thành chiến đấu, sinh học, nguyên tố (chỉ bổ trợ chiến đấu, D09.40), kinh tế/hỗ trợ và di truyền; tầng "liên kết thủ lĩnh" của D05.11 không còn vì D01.18–20 bỏ bond. Phát triển gồm tăng trưởng tự động, di truyền, hoạt động và điểm người chơi tự phân bổ. Reset điểm chỉ áp phần đã phân bổ thủ công, lần đầu miễn phí, lần sau tài nguyên/vật phẩm/kim cương; giữ các thành quả khác. Công thức EXP, trần cấp, bảng chỉ số và giá reset chưa chốt; khi chuyển nhánh làm giảm trần cần quyết định riêng, không mặc nhiên xóa EXP.

## 3. Chuyên môn và công việc (D05.14–17)
Mỗi rồng có thiên hướng bẩm sinh, một vai trò chính và các vai trò phụ; người chơi định hướng linh hoạt. Ví dụ vai trò chiến đấu, phòng thủ, sản xuất, hỗ trợ, khám phá chỉ minh họa nhóm chức năng, chưa phải danh sách đóng. Một rồng chỉ thực hiện một nhiệm vụ chủ động một lúc, nhưng có thể hưởng hiệu ứng thụ động đủ điều kiện. Rồng rảnh tự di chuyển, nghỉ, chăm sóc, giao tiếp theo sinh học và tính cách. Thiếu năng lượng hoặc điều kiện sinh học có thể khiến dừng/từ chối nhiệm vụ; D06.16 xác định tính cách chỉ ảnh hưởng hành vi tự chủ, không trực tiếp giảm chỉ số hay cấm chuyên môn. Quy tắc ưu tiên nhiệm vụ và thay thế thuộc D06.

## 4. Sở hữu, sức chứa và hình ảnh (D05.18–28)
Phân biệt rồng sở hữu, rồng đang có mặt trên đảo, rồng đi xa, rồng đang làm nhiệm vụ và rồng được camera render. Sức chứa dựa vào nơi ở, nhà chính, diện tích, loài/kích thước và tiến trình; không dùng giới hạn số rồng hiển thị tùy thiết bị làm giới hạn sở hữu.

**Lựa chọn F tại D05.19:** tất cả rồng có mặt ở đảo phải tồn tại trong thế giới 3D, không loại bỏ cá thể tùy cấu hình máy. Rồng đang đi xa không có mặt. LOD, culling khi ngoài camera, giảm chi tiết animation và vật liệu giúp tối ưu mà không thay đổi thành phần đàn. Không buộc mọi mesh ngoài camera phải render.

Kích thước tự nhiên theo loài/gen/tuổi. D08.13 đã loại bỏ thay đổi kích thước do tiến hóa; vẫn có thể biến đổi cánh, sừng, vảy, màu và hiệu ứng trong phạm vi tỷ lệ hiển thị. Tách kích thước sinh học khỏi tỷ lệ hiển thị theo bối cảnh, không thay đổi lợi thế gameplay. Phong cách 3D stylized, rồng non dễ thương, trưởng thành mạnh mẽ, tiến hóa ấn tượng nhưng đảo vẫn nhỏ gọn. Dùng rig/mô hình thành phần và texture tương thích; trang bị không xuất hiện trên mô hình (D05.38).

Đa số rồng đực/cái, một số loài có cơ chế sinh sản giả tưởng; khác biệt ngoại hình hoặc sinh học không tạo ưu thế sức mạnh mặc định. Di chuyển tùy hình thái/nguyên tố/tiến hóa; bay, đi bộ hay phương thức khác cần thống nhất với D15. Điều khiển linh hoạt: gọi, theo, chỉ điểm, điều khiển trực tiếp; không bỏ hành vi tự chủ khi rảnh. Chưa chốt joystick hoặc camera của chế độ trực tiếp.

### ROSTER_V1 — đàn hoạt động và khu bảo tồn (D05.20)

Trần 4–40 theo HQ là active roster, gồm rồng đi xa/bận. Tổng sở hữu riêng 12–1.000 theo HQ, khu bảo tồn không scene 3D, giữ cá thể và phả hệ; không tạo food/XP/recovery/sản lượng. Active full không chặn ấp; claim preserved nếu không còn active slot, reserve owned slot trước. Owned full giữ trứng; không ép thả. [Đặc tả ROSTER_V1](D05-Dragon-Roster-Preservation.md).

### Cải tiến 2026-12-05 — thả rồng về tự nhiên (D05.18)
Người chơi có thể thả một rồng để giải phóng chỗ. Luồng: chọn rồng → màn xem trước (phần nhận lại, những gì được giữ) → xác nhận; rồng hiếm từ Epic trở lên hoặc có đột biến cần giữ nút 2 giây. Có cảnh rồng bay về chân trời, không mang cảm giác bị phạt.
- **Không thả được:** rồng duy nhất, rồng đại diện (đổi đại diện trước), rồng đang nhiệm vụ/viễn chinh/sinh sản/tiến hóa, rồng đang trong hợp đồng lai với người khác.
- **Nhận lại:** một ít thức ăn/vàng và vật phẩm nhỏ theo cấp và giai đoạn tuổi. Giá trị luôn thấp hơn chi phí lai tạo trung bình để không thành vòng farm; không hoàn kim cương.
- **Được giữ:** mục codex, phả hệ (ID vẫn được bố mẹ/con tham chiếu, hiện là "đã về tự nhiên"), danh hiệu đã mở. Trang bị tự tháo về túi đồ. Không hoàn tác.

Chi tiết: [Cải tiến 2026-12-05 §5, §6](IMP-2026-12-05-Improvements.md).

## 5. Rồng đại diện (D05.29–31)
Một rồng đại diện chính gắn với hồ sơ; không nhất thiết là rồng có điểm chiến đấu cao nhất. Theo D01.21–35, cấp thủ lĩnh không mở rộng sức chứa chỉ huy và thủ lĩnh không có thiên phú, nên "nhóm đồng hành mở dần theo cấp/thiên phú thủ lĩnh" không còn áp; đội viễn chinh cố định tối đa 5 rồng. Theo D01.18–20 không còn bond thủ lĩnh–rồng, nên điều kiện "liên kết tối thiểu" khi đổi đại diện (D05.31) và lợi ích liên kết của D05.30 không còn hiệu lực. **D05.31 (cập nhật 2026-12-05): đổi đại diện chỉ cần hết cooldown, không điều kiện nào khác**; giữ EXP/tiến trình của rồng cũ. Độ dài cooldown và quyền lợi hồ sơ còn lại chưa chốt.

## 6. Trang bị (D05.32–40)
Trang bị theo giải phẫu/loài, cấp độ, nguyên tố, vai trò, kích thước, tiến hóa và tương thích. Có cường hóa, nâng độ hiếm, khảm và chuyên môn. Cường hóa cơ bản luôn thành công; nâng cao có xác suất thất bại kèm bảo hộ hoặc tiến độ tích lũy. Không có độ bền, sửa chữa hay hao mòn. Chuyển trang bị theo loại/điều kiện, giữ tiến trình cường hóa và khảm. Không thể dùng một vật phẩm vật lý cho hai rồng đồng thời. Trang bị chỉ hiện ở chỉ số/giao diện, không gắn giáp 3D.

Preset thông minh theo chuyên môn cho phép chuyển thủ công hoặc tự động theo thiết lập; một preset hoạt động, không tự ý chi tài nguyên. Khi đổi preset, cần kiểm tra từng vật phẩm còn sở hữu và đủ điều kiện. Quy tắc chuyển giữa lúc chiến đấu chưa chốt. Tên slot, bậc, cấp cường hóa, công thức và tỷ lệ thất bại chưa xác định.

## 7. Kỹ năng (D05.41–47; D08.17)
Nguồn kỹ năng theo D10.06: bẩm sinh (loài/gen/huyết thống), học được (huấn luyện/giảng dạy/nghiên cứu/vật phẩm) và thức tỉnh tiềm năng. Nguyên tố và liên kết không còn là nguồn hoặc điều kiện kỹ năng (D09.40, D01.18–20); D05 từng dự kiến nguồn tiến hóa. **D08.17 A là quyết định mới nhất: tiến hóa hình thái rồng không tự động đổi, nâng hoặc mở khóa kỹ năng.** Hệ thống kỹ năng riêng sẽ quản lý học, nâng, tiến hóa/hợp nhất kỹ năng tương thích; không xóa các tiến trình đã học chỉ vì tiến hóa hình thái. Các điểm cũ D05.41–46 cần giải nghĩa theo D08.17, không dùng làm lý do tự động thay kỹ năng. Quy tắc ô đang kích hoạt khi hình thái/điều kiện mới thay đổi cần xác nhận trong D10.

Phân biệt danh sách kỹ năng đã học và bộ kỹ năng đang trang bị. Theo D10: mọi kỹ năng tối đa Lv5, không độ hiếm, không EXP sử dụng/thành thạo kỹ năng; chỉ nâng bằng một loại vật phẩm tăng cấp chung, có xác suất và bảo hộ hữu hạn (D10.11–22). Nâng cấp chỉ tăng hiệu quả hiện có, không cây/nhánh hay hợp nhất kỹ năng (D10.22). Một bộ kỹ năng duy nhất cho mọi ngữ cảnh, ô dùng chung, đổi thủ công miễn phí tại vương quốc; không preset kỹ năng hay đồng bộ preset trang bị (D10.26–30). Preset trang bị vật phẩm D05.39–40 vẫn giữ. Số ô và điều kiện học từng kỹ năng chưa chốt.

## 8. Danh hiệu và hồ sơ (D05.48–50)
Danh hiệu đến từ chiến đấu, kinh tế, khám phá, di truyền, tiến hóa, liên kết và thành tựu; một số có thể tạo lợi ích, quyết định E thay A. Không tự chốt số danh hiệu hoạt động hoặc hiệu ứng. Lịch sử giữ mốc quan trọng, thống kê tổng hợp, phả hệ và ký ức có giới hạn, không lưu từng hành động nhỏ. Hồ sơ nhiều lớp: tổng quan, chỉ số/tuổi, nguyên tố/gen, trang bị/kỹ năng, nhiệm vụ, lịch sử/phả hệ và gợi ý; số tab chính thức chưa chốt.

## 9. Giao diện và dữ liệu — đề xuất kỹ thuật
Hồ sơ hiển thị tên/loài/độ hiếm/cấp/tuổi/nhánh/vai trò/trạng thái và các trang chi tiết. Thay preset hoặc giao nhiệm vụ phải hiện lý do nếu không hợp lệ. Dữ liệu logic tách DragonIdentity, SpeciesDefinition, Genome, GrowthState, Progression, EvolutionState, ActiveTask, EquipmentOwnership, SkillProgress, TitleHistory. Tên không phải schema. Máy chủ giữ danh tính và quyền, tính chỉ số khi dữ liệu nguồn thay đổi, xác thực một nhiệm vụ chủ động. Unity hiển thị model, animation và preview, không tự cộng điểm.

## 10. Kiểm thử đề xuất
- Hai rồng cùng loài nhưng gen khác có thể khác màu/tiềm năng; rarity cao không mặc định thắng.
- Không tạo nhiệm vụ chủ động thứ hai; hết năng lượng khi hỗ trợ xây không làm dừng thợ.
- Đổi thiết bị/quality vẫn giữ tất cả cá thể ở đảo; rồng đi xa không xuất hiện.
- Chuyển trang bị không nhân bản, giữ enhancement/khảm; không có hao mòn.
- Reset điểm chỉ reset phần phân bổ thủ công, lần đầu miễn phí.
- Tiến hóa giữ kích thước, cấp/EXP và toàn bộ kỹ năng; không tăng cấp hay mở skill tự động.
- Đổi đại diện giữ lịch sử cá thể cũ; danh hiệu không cộng ngoài quy tắc cân bằng.

## Phụ lục — truy vết quyết định
| ID | Chọn | Nội dung đã ghi nhận |
|---|---|---|
|D05.01|E|Nhiều họ rồng và hệ sinh thái; họ, loài, nguyên tố độc lập.|
|D05.02|E|Danh tính cá thể gồm họ/loài/nguyên tố/độ hiếm/vai trò/tính cách/tuổi/chuyên môn.|
|D05.03|E|7 độ hiếm: Common, Uncommon, Rare, Epic, Legendary, Mythic, Primordial.|
|D05.04|E|Độ hiếm ảnh hưởng tiềm năng/năng lực đặc biệt, không quyết định tuyệt đối sức mạnh.|
|D05.05|E|Độ hiếm thay đổi qua tiến hóa/di truyền/điều kiện đặc biệt, có trần loài và ngoại lệ hiếm.|
|D05.06|E|Số nguyên tố linh hoạt theo loài/gen/tiến hóa, chưa chốt trần.|
|D05.07|E|Tương thích từng nguyên tố độc lập; cao nhất là nguyên tố chủ đạo.|
|D05.08|E|Tương thích từ bẩm sinh/huấn luyện/môi trường/tiến hóa.|
|D05.09|E|Trần cấp cá thể theo tiềm năng/gen/độ hiếm/tiến hóa.|
|D05.10|E|EXP từ chăm sóc, chiến đấu, huấn luyện, khám phá, xây dựng, sản xuất, tương tác; hiệu suất theo vai trò.|
|D05.11|E|Chỉ số đa tầng: chiến đấu, sinh học, nguyên tố, kinh tế/hỗ trợ, gen, liên kết thủ lĩnh.|
|D05.12|E|Tăng trưởng tự động, di truyền, hoạt động, điểm phát triển phân bổ.|
|D05.13|E|Reset điểm phân bổ thủ công lần đầu miễn phí, sau dùng tài nguyên/vật phẩm/kim cương; không mất tiến trình khác.|
|D05.14|E|Thiên hướng bẩm sinh + chuyên môn linh hoạt, một vai trò chính và vai trò phụ.|
|D05.15|E|Một nhiệm vụ chủ động mỗi lúc, hiệu ứng thụ động đủ điều kiện.|
|D05.16|E|Hành vi tự chủ khi rảnh theo sinh học/tính cách/môi trường/xã hội.|
|D05.17|E|Có thể từ chối/tạm dừng nhiệm vụ theo điều kiện; D06.16 giới hạn tính cách chỉ tác động hành vi.|
|D05.18|Tùy chỉnh ROSTER_V1|Tách sở hữu và hoạt động; bảo tồn miễn phí, thả tự nguyện theo confirm cũ, không ép giải phóng chỗ.|
|D05.19|F tùy chỉnh|Tất cả rồng đang ở đảo được hiện 3D, không giảm số theo thiết bị; rồng đi xa không hiện; dùng LOD/culling.|
|D05.20|Tùy chỉnh ROSTER_V1|Active cap 4–40 theo HQ; owned cap riêng 12–1.000; đảo đầy vẫn ấp nếu còn owned slot; bảo tồn giữ cá thể, không auto release.|
|D05.21|E|Kích thước theo loài/gen/tuổi; lớn không đồng nghĩa mạnh; D08.13 loại bỏ thay đổi kích thước do tiến hóa.|
|D05.22|E|Phân biệt kích thước sinh học và tỷ lệ hiển thị theo bối cảnh, không đổi lợi thế gameplay.|
|D05.23|E|3D stylized nhất quán, non dễ thương, trưởng thành mạnh mẽ, tiến hóa ấn tượng.|
|D05.24|E|Ngoại hình đa dạng qua màu/hoa văn/bộ phận/gen/đột biến/tiến hóa, dùng chung rig tương thích.|
|D05.25|E|Đa số đực/cái, ngoại lệ sinh sản giả tưởng theo loài/cá thể.|
|D05.26|E|Khác biệt giới theo loài/ngoại hình/sinh học/hành vi; không giới nào mạnh mặc định.|
|D05.27|E|Di chuyển theo hình thái/nguyên tố/tiến hóa; nhiều phương thức, cần hòa giải với bay bản đồ.|
|D05.28|E|Tự chủ và điều khiển linh hoạt: gọi, theo, chỉ vị trí, chế độ trực tiếp.|
|D05.29|E|Một rồng đại diện chính và nhóm đồng hành mở rộng theo cấp/thiên phú thủ lĩnh.|
|D05.30|E|Rồng đại diện có lợi ích hồ sơ/liên kết/EXP/phối hợp.|
|D05.31|Tùy chỉnh|Đổi đại diện chỉ cần cooldown, không điều kiện khác; giữ tiến trình cũ. Cập nhật 2026-12-05, thay E (bỏ liên kết tối thiểu theo D01.18–20).|
|D05.32|E|Trang bị đa dạng theo giải phẫu và vai trò.|
|D05.33|E|Yêu cầu trang bị theo loài/cấp/nguyên tố/vai trò/kích thước/tiến hóa/tương thích.|
|D05.34|E|Cường hóa, nâng độ hiếm, khảm, chuyên môn trang bị.|
|D05.35|E|Cường hóa cơ bản luôn thành công; nâng cao có thể thất bại, bảo hộ/tích lũy.|
|D05.36|A|Không độ bền, không sửa chữa định kỳ.|
|D05.37|E|Chuyển trang bị theo loại, giữ tiến trình cường hóa/khảm, kiểm tra điều kiện.|
|D05.38|A|Trang bị không hiện trên mô hình 3D, chỉ chỉ số/giao diện.|
|D05.39|E|Preset trang bị thông minh theo chuyên môn.|
|D05.40|E|Đổi preset thủ công/tự động có thiết lập; một bộ hoạt động, một vật phẩm không dùng trùng.|
|D05.41|E|Kỹ năng bẩm sinh/loài/nguyên tố/huấn luyện/gen/tiến hóa/liên kết.|
|D05.42|E|Phân biệt kỹ năng đã học/đang kích hoạt, giới hạn theo chuyên môn/nhiệm vụ/tiến hóa.|
|D05.43|E|Phát triển kỹ năng qua cấp/EXP sử dụng/thành thạo/tài nguyên/huấn luyện/tiến hóa.|
|D05.44|E|Trần kỹ năng theo độ hiếm/gen/cấp/tiến hóa/tiềm năng.|
|D05.45|E|Tiến hóa kỹ năng phân nhánh, hợp nhất tương thích.|
|D05.46|E|Bảo tồn linh hoạt sau tiến hóa/hợp nhất; nhánh đặc biệt có quy tắc riêng.|
|D05.47|E|Bộ kỹ năng tùy chỉnh thông minh thủ công/tự động, có thể đồng bộ preset trang bị.|
|D05.48|E|Danh hiệu đa dạng, một số có lợi ích; thay A.|
|D05.49|E|Lịch sử mốc quan trọng, thống kê tổng hợp, phả hệ/ký ức có giới hạn.|
|D05.50|E|Hồ sơ rồng thông minh đa tầng, tổng quan/chi tiết/nhiệm vụ/đề xuất.|

## DRAGON_DISCLOSURE_V1 — trình bày 7 trục
Bảy trục gồm độ hiếm, tuổi, cấp, nguyên tố, tiềm năng, tiến hóa và kỹ năng. Độc lập về khái niệm, có quan hệ điều kiện/cap theo D05–D10 hiện hành. Không đổi công thức. Hồ sơ đơn giản mặc định; sau tutorial người chơi tự mở Chi tiết, không đợi HQ/ngày riêng. [Đặc tả](../06-UX-UI/DRAGON-DISCLOSURE-P1.md).
