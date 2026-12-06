# D19 — Vật phẩm và trang bị

**Đặc tả bottom-up 2026-12-05 | 50 quyết định được ủy quyền.** Giữ 547 quyết định trước đó trên main. Số liệu mới là baseline thử nghiệm D24; chưa triển khai, chưa kiểm thử runtime.

## Luồng, phụ thuộc và ngoại lệ

Luồng item: nguồn reward/recipe/purchase → kiểm tra entitlement → inventory → chọn hành động → server check điều kiện, cap, quantity → atomic consume + result. Gear là instance; không copy khi chuyển. Bảng sách D10 giữ 5 cấp, nguồn F2P và pity; gear không có durability. Không bán loot box tiền thật; khu vực hạn chế có đường cố định. 

## Truy vết luật gameplay và kỹ thuật
|ID|Chọn|Quyết định|
|---|---|---|
|D19.01|Ủy quyền|Sáu tài nguyên D11 nằm ngoài túi đồ; vật phẩm là catalog riêng, không thêm tiền tệ thứ bảy.|
|D19.02|Ủy quyền|Nhóm vật phẩm: sách kỹ năng, tăng tốc, nguyên liệu chế tạo, bản thiết kế, Tinh hoa tiến hóa, gear, mỹ phẩm, trứng quản lý riêng.|
|D19.03|Ủy quyền|Mỗi item có ID, loại, nguồn, điều kiện, khả năng stack, binding, hiệu ứng và version; không dùng tên dịch làm khóa.|
|D19.04|Ủy quyền|Vật phẩm stack lưu quantity nguyên dương; gear unique lưu instance ID, cấp, khảm và owner.|
|D19.05|Ủy quyền|Không cap số lượng stack toàn túi gây mất thưởng; giới hạn danh mục/gear bằng cap hợp lý và pending inbox không mất sở hữu.|
|D19.06|Ủy quyền|Trứng dùng kho D07.48–49, không hết hạn; không tính trứng là rồng sở hữu trước nở.|
|D19.07|Ủy quyền|Gear cơ sở phân ô theo giải phẫu, baseline tối đa 3 ô: công, thủ, hỗ trợ; từng loài có tương thích.|
|D19.08|Ủy quyền|Gear không hiển thị 3D D05.38; mỹ phẩm thủ lĩnh là hai ô độc lập không buff D01.|
|D19.09|Ủy quyền|Rarity gear dùng catalog riêng, không áp rarity kỹ năng D10.42; không suy rarity rồng thành chỉ số tự động.|
|D19.10|Ủy quyền|Trang bị có yêu cầu loài/cấp/vai trò/giải phẫu theo D05.33; skill không bị khóa bởi nguyên tố.|
|D19.11|Ủy quyền|Gear một instance chỉ gắn một rồng; chuyển tại đảo có xác nhận, không mất enhance/khảm.|
|D19.12|Ủy quyền|Preset gear được lưu theo chuyên môn D05.39, một bộ hoạt động, không thay preset skill D10.29.|
|D19.13|Ủy quyền|Đổi gear/preset ngoài chiến đấu tại đảo hoặc giữa nhiệm vụ trên đảo theo quyền; snapshot trận đã start không đổi.|
|D19.14|Ủy quyền|Cường hóa cơ bản thành công 100%, cấp nâng cao RNG hữu hạn pity D05.35, không giảm cấp hay phá gear khi fail.|
|D19.15|Ủy quyền|Chi phí enhance theo cấp/loại, hiển thị xác suất và bảo hộ; không sử dụng tiền thật trực tiếp cho RNG.|
|D19.16|Ủy quyền|Trần gear baseline +10, +1–5 chắc chắn, +6–10 có pity tối đa theo D24; kiểm tra tương thích khi tiến hóa.|
|D19.17|Ủy quyền|Nâng độ hiếm gear có công thức xác định và nguyên liệu, không tự đổi gear ID/owner khi nâng.|
|D19.18|Ủy quyền|Khảm dùng ô cố định catalog, tháo/đổi bằng thao tác có giá công khai, không mất gem do đổi ngoài chi phí hiển thị.|
|D19.19|Ủy quyền|Chuyên môn gear chọn chức năng hỗ trợ, đổi có xác nhận, giữ tiến trình và không vượt trần tổng D10.44.|
|D19.20|Ủy quyền|Không độ bền, không sửa chữa định kỳ D05.36, không tước gear khi thua hoặc logout.|
|D19.21|Ủy quyền|Chế tạo qua menu công trình phù hợp hiện có, không thêm nhiều nhà chế tạo alpha; recipe xác định đầu ra.|
|D19.22|Ủy quyền|Recipe dùng nguyên liệu/vật phẩm hoặc tài nguyên để tạo vật phẩm, không đổi trực tiếp sáu tài nguyên qua recipe.|
|D19.23|Ủy quyền|Không tháo dỡ gear thành vòng sinh lợi; salvage nhận nguyên liệu ít hơn giá trị đầu vào, không hoàn premium.|
|D19.24|Ủy quyền|Sách kỹ năng một loại chung, nâng trực tiếp tức thời D10, không dùng sách thay cấp Học viện.|
|D19.25|Ủy quyền|Sách F2P nguồn ngày/tuần đảm bảo theo IMP, shop có cap 3/ngày baseline; không random mua sách.|
|D19.26|Ủy quyền|Tinh hoa tiến hóa +1 lượt/cá thể, cap mở rộng +3, mua tối đa +1/cá thể, nguồn F2P không bị cap mua.|
|D19.27|Ủy quyền|Mảnh Tinh hoa 10:1 tự ghép, gắn tài khoản; đây là item recipe, không chuyển đổi tài nguyên D11.|
|D19.28|Ủy quyền|Vật phẩm tăng tốc có thời lượng định sẵn (1/5/15/60 phút), dùng chung cho xây và nghiên cứu theo D12.40, chỉ dùng job hợp lệ, không áp tiến hóa D08.31.|
|D19.29|Ủy quyền|Nếu thời lượng vượt phần còn lại, UI cảnh báo; mặc định ưu tiên loại nhỏ, phần dư không tự chuyển job khác.|
|D19.30|Ủy quyền|Vật phẩm hồi HP chiến đấu nếu có chỉ ngoài trận và ở đảo, không hồi sinh giữa trận, không chữa bệnh sinh học.|
|D19.31|Ủy quyền|Không thuốc bệnh, thức ăn đặc biệt hay mana item trái D06/D10; một thức ăn chung. ITM_087 Xúc tác tăng trưởng chỉ giảm thời gian lớn lên theo D06, không phải thức ăn và không cấp EXP/no.|
|D19.32|Ủy quyền|Bản thiết kế mở công trình/chức năng khi đạt tiên quyết, tiêu một lần; không vượt cap nhà chính/công trình.|
|D19.33|Ủy quyền|Mỹ phẩm chỉ sở hữu/áp dụng, không cấp sức mạnh, không nâng cấp hay durability.|
|D19.34|Ủy quyền|Vật phẩm tiêu hao chỉ trừ khi hành động hợp lệ commit; lỗi/timeout không tự tiêu lần hai.|
|D19.35|Ủy quyền|Loot table PvE versioned, xác suất công bố khi liên quan, seed server, cap lặp; thưởng lần đầu cố định.|
|D19.36|Ủy quyền|Không hộp quà trả tiền ngẫu nhiên hoặc mua loot box trong bản đầu; reward ngẫu nhiên kiếm qua chơi phải minh bạch.|
|D19.37|Ủy quyền|Profile vùng có thể thay phần thưởng ngẫu nhiên bằng chọn item tương đương hoặc cố định, không chặn lõi.|
|D19.38|Ủy quyền|Shop danh mục trực tiếp, giá và quantity rõ ràng; mua/tiêu kim cương phải xác nhận, không auto spend.|
|D19.39|Ủy quyền|Phân biệt kim cương paid/free nội bộ theo receipt, một số dư UI; không dùng giá khác vì tài khoản giàu.|
|D19.40|Ủy quyền|Receipt thanh toán platform xác thực server, không tin client báo mua thành công, refund có quy trình đối soát.|
|D19.41|Ủy quyền|Không giao dịch item bind hoặc gear/dragon/egg trong chợ đầu D17; không tặng tự do để né vùng/cap.|
|D19.42|Ủy quyền|Thưởng dư được claim inbox có thời gian hiển thị, không mất vật phẩm đã thuộc quyền chỉ vì UI đầy.|
|D19.43|Ủy quyền|Danh mục bị ngừng bán không mất ownership; nếu hiệu ứng lỗi, khóa dùng tạm có lý do và migration/bù hợp lý.|
|D19.44|Ủy quyền|Túi đồ nhóm theo loại, lọc/search, stack, compare gear, thao tác batch chỉ với vật phẩm an toàn.|
|D19.45|Ủy quyền|Hành động phá/hủy/salvage/thả có xem trước; vật phẩm đã dùng không hoàn tùy ý; undo chỉ khi chưa commit.|
|D19.46|Ủy quyền|Server inventory/gear/equip/receipt/pity/ownership; transaction liên kết tài nguyên, job và item consumption.|
|D19.47|Ủy quyền|Log ledger cho biến động item quan trọng, không log animation; không lưu bí mật RNG trong client.|
|D19.48|Ủy quyền|Kiểm thử double use, equip race, rollback purchase, cap pity, retry, full inbox, đổi gear khi battle, region flag.|
|D19.49|Ủy quyền|Alpha chỉ item cần vòng lõi, sách, Tinh hoa, tăng tốc kiếm từ chơi và gear cơ bản; monetization sau alpha.|
|D19.50|Ủy quyền|D24 cân bằng giá/nguồn/sink và pity, không thêm item chỉ để kéo dài grind.|

## Trình bày gear theo việc người chơi muốn làm

Ở P1, khi chọn một món, hiện vai trò, biểu tượng và chênh lệch hiệu quả so với món đang mặc, ví dụ thời gian làm việc hoặc chỉ số chiến đấu liên quan. Khi đủ điều kiện cường hóa, cho xem chi phí, kết quả và bảo hộ trước xác nhận. Ẩn hành động của phase tắt. Khi mở khảm, nâng hiếm hoặc chuyên môn hóa, giới thiệu từng hành động tại lần đầu có món đủ điều kiện. Dùng ảnh trang bị trong bảng so sánh để nhận diện món đồ. Kiểm thử liệu người mới chọn đúng một món cho công việc và giải thích được lý do trước khi giới thiệu trục nâng tiếp theo.

D10 hiện có hai mẫu kỹ năng thủ công Chiến đấu/Lao động. Màn trang bị và màn kỹ năng dùng cùng từ “Lưu mẫu”, “Áp dụng” và cùng phản hồi khi rồng bận. Mỗi màn hiển thị rõ phạm vi áp dụng, kiểm tra item/ô/skill hợp lệ và hiển thị bộ đang dùng sau biên nhận. Áp dụng mẫu đồ chỉ thay đồ; áp dụng mẫu kỹ năng chỉ thay kỹ năng. Thử chuyển vai trò theo hai chiều với món gear đang thuộc rồng khác và skill đang hồi chiêu.

## CRAFT_JOB_V1 (ứng viên P2)
11 P1 recipes instant unchanged; 30 P2 timed by rarity, HQ5 one slot/HQ18 two, no new building or paid slots/finish. [SYSTEM_REVIEW_V2](../00-Product/SYSTEM-REVIEW-V2.md).
