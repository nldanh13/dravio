# Quy ước tích hợp và quyết định baseline

GCD mô tả dữ liệu C01–C30. Chi tiết ở [mục lục](README.md), [Genetics](GENETICS.md), [Catalogs](CATALOGS.md), [Tutorial](TUTORIAL.md), [Production](PRODUCTION.md), [Validation](VALIDATION.md). JSON là config thiết kế versioned, không migration; adapter Unity và server thống nhất enum, đơn vị, ID. RLS/ownership/session_epoch/request_id/atomic receipt theo D23. Founder_genomes chỉ server; không gửi seed/gen ẩn, chỉ phenotype. Khi import cần JSON Schema + referential checks; không dùng client như nguồn có thẩm quyền.

## Quyết định không đổi GDD
- DIR 06/12 ưu tiên tuyệt đối: P0+P1+PvE quanh đảo; research/map/daily/achievement P2, raid/social/trade P3, skin/cosmetic P4. Equipment cơ bản có catalog nhưng cần feature gate. Không có monetization tiền thật; giá gem placeholder, mọi nguồn có F2P. Không mở backend/APK hoặc thay DB.
- Mọi tên, ID, số lượng, gene founder, stats, 210 evolution, skill và loot là baseline được ủy quyền chọn. Không phải quyết định đã đo. Bảng giá HQ từ tài liệu hiển thị, canonical baseline.py; giá công trình đã dùng hàm nice theo baseline.py; cần validator đối chiếu trước import. Nhà chính cấp 2 chỉ cần farm 1, cấp 3 cần farm 1 và kho 1 để không kẹt Journey; từ cấp 4 cần farm/mỏ vàng/kho cùng cấp trước. DIR.05 sàn cứng: thời gian HQ là min_elapsed_seconds, thợ hoặc speedup không giảm dưới sàn; khác mô tả miễn phí HQ của tutorial cũ. Giữ các chi phí/điều kiện trong JSON. Cần thử khả thi từng level.
- D02 cũ 300 food/h mâu thuẫn D24 180; lấy 180. Journey bước 10 xây mỏ vàng thay Học viện để P1 không mở P2. Thợ 3 qua quest hoặc HQ4. Tân thủ 7s, farm free, feed 50 → Lv2. Không tạo bonus thủ lĩnh. PvE chỉ khi có rồng đủ tuổi.
- D06 tuổi và năng lượng không chết. D19.28 speedup 1/5/15/60 phút ưu tiên; không áp tiến hóa. D05 slot gear 5/15/25. EX không đổi size, giữ skill; điều kiện/pity riêng. Nguyên tố chỉ combat; skill không nguyên tố; không nhầm rarity loài với rarity cá thể. Cả hai thuộc tính work star/gene không được tính hai lần.
- Catalog art/audio là yêu cầu sản xuất, không có model/texture/audio thực. Core data có toàn bộ 30 loài nhưng rollout từng mốc tùy kiểm thử; không xóa tài sản sở hữu khi flag đổi. Các màn UI có trạng thái/API dự kiến, cần mockup tương tác và usability test.

## Trình tự thực thi P0–P4
1. Chuẩn hóa schema và enum, kiểm tra ID & tham chiếu, đồng bộ công thức GDD. Không import live trước gate.
2. Engine ledger/jobs/timestamp + tutorial; test hủy, retry, mất kết nối. 3. Combat resolve/replay và F2P progression; battle/economy/genetics simulation. 4. Asset pipeline, UI state, QA Android. 5. Mở rộng feature theo roadmap sau gate. Không có thay đổi ngoài repo tài liệu.

