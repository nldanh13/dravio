# D03 — Hòn đảo, lưới xây dựng và bố cục

**Đặc tả gameplay đang xây dựng | 2026-12-04.** Nguồn: [checkpoint quyết định](../CHECKPOINT_2026-12-04.md). Phần diễn giải và luồng được phát triển từ lựa chọn đã chốt; mọi UI, mô hình dữ liệu, kiểm thử và quy tắc ghi là đề xuất chưa được duyệt riêng. Không phải bản chép nguyên văn hội thoại. **Đặc tả chi tiết và số liệu:** [D03-Island-Detail.md](D03-Island-Detail.md).

## 1. Định hướng thế giới
Đảo có lõi đất phẳng dành cho xây dựng và cảnh quan tự nhiên ở ngoài: bãi biển, cây, đá, thác nước. Người chơi xây trong một vùng chung, không bắt buộc phân vùng dân cư, kinh tế hay phòng thủ. Cảnh quan ngoài vùng xây chỉ đổi bằng Island Skin. Mục tiêu hình ảnh là đảo nhỏ gọn, dễ nhìn công trình/rồng, không tăng gánh nặng Android bằng chi tiết thừa.

## 2. Lưới và mở rộng (D03.01–07, D04.03)
| Mốc | Kích thước | Diện tích ô | Giới hạn ô chướng ngại 3% (làm tròn xuống) |
|---|---:|---:|---:|
| Ban đầu | 32×32 | 1024 | 30 |
| Nhà chính 5 | 40×40 | 1600 | 48 |
| Nhà chính 10 | 48×48 | 2304 | 69 |
| Nhà chính 18 | 56×56 | 3136 | 94 |
| Nhà chính 25 | 64×64 | 4096 | 122 |

Mỗi lần mở thêm 4 ô ở mỗi phía; giữ nguyên tâm và tọa độ vật thể hiện có. Điều kiện gồm cấp nhà chính và tài nguyên, giá mở rộng chưa duyệt. Không tự dịch chuyển công trình. Tile vật lý trong Unity chưa chốt; phải kiểm thử camera landscape, pan/pinch và mật độ vật thể Android. Nhà chính chiếm 5×5, đường 1×1; các footprint khác chưa chốt.

## 3. Chướng ngại tự nhiên (D03.08–14)
Chướng ngại ban đầu và tái sinh tạo hoạt động dọn dẹp có ích. Tái xuất hiện ngẫu nhiên 12–48 giờ, chỉ ở ô trống hợp lệ, tổng diện tích bị chiếm tối đa 3%. Đây là số **ô**, không phải số lượng vật thể. Một đá chiếm nhiều ô phải tính toàn footprint. Người chơi chọn vật cản rồi Dọn dẹp, trả vàng, nhận tài nguyên tương ứng sau thời gian phụ thuộc kích thước. Cho phép nhiều hoạt động dọn đồng thời, không dùng thợ xây. Giá, phần thưởng, thời lượng từng loại chưa chốt. Máy chủ kiểm tra lại vùng trống khi đặt vật cản hoặc xây công trình để tránh chồng lấn (đề xuất kỹ thuật).

## 4. Đường đi (D03.15–20)
Đường là tile 1×1, hình dạng/chiều rộng/chiều dài tùy ý trong vùng hợp lệ. Người chơi kéo ngón tay để lát; đường có giá vàng từng ô, vật liệu phụ thuộc tiến trình nhà chính/nguyên tố/skin. Rồng và nhân vật ưu tiên đường khi tìm lối nhưng vẫn có thể đi ở vùng hợp lệ không lát. Đường có thể chuyển vị trí, thu hồi để tái sử dụng, không trả tiền mua lại phần đã sở hữu. Không dùng đường như tường phòng thủ. Đề xuất UI hiển thị preview tuyến, số ô mới và chi phí trước xác nhận; quy tắc khi đường không hợp lệ cần thử nghiệm.

## 5. Bố cục (D03.21–26)
Không xây tường/rào phòng thủ; phòng thủ bằng rồng và công trình chức năng. Hai cách bố trí: di chuyển trực tiếp một công trình hoặc vào chế độ chỉnh toàn đảo. Có thể cất tạm từng hoặc toàn bộ công trình để sắp xếp; không xóa cấp/tiến trình. Có tối đa năm bố cục, tất cả mở miễn phí qua D14.35, chỉ một hoạt động; các bố cục dùng chung tài sản sở hữu, không nhân bản công trình sản xuất. Cooldown chuyển bố cục 24 giờ. Quy tắc raid và layout active xem D14.34–39.

Luồng đề xuất: chọn bố cục → chỉnh bản nháp → kiểm tra footprint, số lượng tài sản, phạm vi vùng mở → xem trước → xác nhận áp dụng. Bố cục hoạt động cũ nên giữ nguyên đến khi xác nhận thành công; hủy chỉnh sửa không mất công trình. Cần duyệt rõ công trình tạm cất có tiếp tục sản xuất hay không và điều kiện hợp lệ khi lưu bố cục.

**Cải tiến 2026-12-05 (D03.25):** bản đầu chỉ có **2 bố cục miễn phí**. Ba slot còn lại hiển thị khóa với chú thích "mở cùng hệ thống phòng thủ", không bán kim cương, vì giá trị chính của bố cục thứ ba trở đi là phòng thủ PvP (D14) chưa thiết kế. Đây là checkpoint lịch sử; D14.35 theo ủy quyền đã chốt slot 3/4/5 mở miễn phí ở nhà chính 10/18/25. Slot chưa phát hành giữ khóa theo feature flag; không bán. Khi lưu active phải đặt đủ công trình chức năng, không cất để né raid.

Chi tiết: [Cải tiến 2026-12-05 §2](IMP-2026-12-05-Improvements.md).

## 6. Trang trí và Island Skin (D03.27–30)
Trang trí thuần thẩm mỹ, không cộng chỉ số, kiếm qua vàng/kim cương/nhà chính/nhiệm vụ/thành tựu/sự kiện/khám phá. Không đặt số lượng cap riêng, vẫn bị giới hạn bởi sở hữu, diện tích và hiệu suất. Island Skin có thể đổi cảnh quan, nhưng giữ vùng xây, bố cục và đường; thuộc tính gameplay của skin sẽ được thiết kế D18, khác trang trí và skin ngoại hình nhà chính.

## 7. UI, dữ liệu và hiệu suất — đề xuất
Giao diện xây dựng cần lưới hợp lệ/không hợp lệ, vùng mở rộng, thông tin footprint, kho tài sản cất tạm, năm ô bố cục và đồng hồ cooldown. Dữ liệu logic: IslandGrid, BuildingInstance, RoadTile, Obstacle, Layout, OwnedDecor, IslandSkin. Máy chủ lưu vị trí lưới và bố cục hoạt động; Unity nội suy vị trí thế giới, LOD/culling, tìm đường cục bộ phù hợp dữ liệu. Không đồng bộ từng frame vị trí nhân vật. Các tên cấu trúc chưa phải schema.

## 8. Kiểm thử đề xuất
- Mở 32→40 giữ tâm và mọi tọa độ cũ; đủ bốn lần đạt 64×64, không vượt.
- Không cho đặt công trình chồng footprint hoặc ngoài vùng mở; chướng ngại không vượt 3% ô.
- Hai lần dọn cùng lúc không chiếm thợ xây; phần thưởng không nhận hai lần.
- Thu hồi đường, đặt lại không tính giá mua mới cho cùng tile đã sở hữu.
- Lưu năm bố cục không làm nhân bản công trình; chỉ một bố cục sản xuất; không đổi trước 24 giờ.
- Đổi skin giữ bố cục/vùng xây. Kiểm thử Android ở đảo đông rồng và trang trí.

## Phụ lục — truy vết quyết định
| ID | Chọn | Nội dung đã ghi nhận |
|---|---|---|
|D03.01|D|Trung tâm phẳng, xung quanh thiên nhiên/bãi biển/cây/đá/thác.|
|D03.02|A|Vùng xây chung, không chia khu bắt buộc.|
|D03.03|E|Mở rộng bằng cấp nhà chính và tài nguyên.|
|D03.04|A|Mở rộng đối xứng bốn phía, giữ tọa độ tâm.|
|D03.05|B|32×32 ban đầu, tối đa 64×64.|
|D03.06|B|Bốn lần mở rộng: 32,40,48,56,64 ô mỗi chiều; thêm 4 ô mỗi phía/lần.|
|D03.07|E|Mốc cấp nhà chính, chốt tại D04.03.|
|D03.08|E|Chướng ngại ban đầu và tái xuất hiện có kiểm soát.|
|D03.09|B|Chướng ngại chiếm tối đa 3% diện tích lưới (làm tròn xuống).|
|D03.10|D|Tái xuất hiện ngẫu nhiên 12–48h ở ô trống hợp lệ, theo giới hạn.|
|D03.11|Tùy chỉnh|Chọn vật cản rồi bấm Dọn dẹp.|
|D03.12|E|Thời gian dọn theo kích thước, số giây chưa chốt.|
|D03.13|B|Tốn vàng, nhận tài nguyên tương ứng.|
|D03.14|D|Dọn đồng thời không giới hạn, không dùng thợ xây.|
|D03.15|E|Tìm đường ưu tiên đường lát, không bắt buộc.|
|D03.16|Tùy chỉnh|Đường 1×1, tự do hình dạng/chiều rộng/dài trong vùng hợp lệ.|
|D03.17|B|Kéo tay để lát đường.|
|D03.18|E|Vật liệu đường theo nhà chính/nguyên tố/skin.|
|D03.19|B|Chi phí vàng mỗi ô.|
|D03.20|E|Di chuyển/thu hồi đường để tái sử dụng, không mua lại.|
|D03.21|A|Không tường/rào phòng thủ; dùng rồng và công trình.|
|D03.22|D|Di chuyển trực tiếp và chế độ chỉnh sửa toàn đảo.|
|D03.23|D|Tạm cất công trình riêng/toàn bộ khi bố trí lại; giữ cấp và tiến trình.|
|D03.24|Tùy chỉnh|Tối đa 5 bố cục lưu, 2 miễn phí, 1 hoạt động, dùng chung tài sản.|
|D03.25|Tùy chỉnh|Slot bố cục 3/4/5 mở miễn phí ở nhà chính 10/18/25 theo D14.35; bản đầu 2 slot miễn phí, không bán slot. Cập nhật Cải tiến 2026-12-05 và D14.35, thay B.|
|D03.26|D|Cooldown đổi bố cục 24h.|
|D03.27|A|Trang trí chỉ thẩm mỹ.|
|D03.28|E|Trang trí từ vàng/kim cương/cấp nhà chính/nhiệm vụ/thành tựu/sự kiện/khám phá.|
|D03.29|A|Không giới hạn số trang trí riêng, vẫn chịu diện tích/sở hữu/hiệu suất.|
|D03.30|D|Cảnh quan ngoài vùng xây chỉ đổi qua Island Skin, giữ diện tích/bố cục.|
