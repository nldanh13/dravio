# D19 — Shop Wings to Light chi tiết (GCD 1.10, ứng viên)

2026-12-06. Bổ trợ D19.24–50, D08.43–44, D11.45–46/50, D12.41, D17, D18, D24.16/28/30, DIR.07. Đọc [GCD 1.9](../../GCD-1.0/CRAFT-FOOD-RESEARCH-1.9.md), [catalog Shop](../../../GameData/GCD-1.0/shop_catalog.json) và [validator](../../../GameData/GCD-1.0/validate-shop-catalog.mjs). Mọi SKU và module disabled; không sửa release_profiles, không bán tiền thật, không chọn mô hình monetization. Thiết kế này mở rộng placeholder S77 trong tương lai, không sửa màn S77 ở nhánh UX song song. Giá có nguồn ghi ở từng SKU; HQ, cap và các giá vàng mới là giả thuyết cần duyệt.

## 1. Phạm vi, mục đích và luồng vào

Shop là menu hệ thống, không phải công trình mới, không phải Chợ P2P. Chứa sản phẩm có giá trực tiếp và hàng hóa xác định. Mục tiêu: nguồn chi tự nguyện cho crafting, chăm sóc phát triển, xây/nghiên cứu và mỹ phẩm; không ép mua, không phụ thuộc vào số dư hoặc hành vi. Shop mở thử từ HQ5, xong tutorial, tài khoản ít nhất 24h, flag shop + phase + region + quyền hợp lệ; riêng SKU có HQ tối thiểu và gate vật phẩm. Giá đồng nhất theo catalog version; không bán nếu asset hoặc luật sở hữu chưa sẵn sàng. Khi tắt không có nút chết, deeplink giải thích khóa và cho đường quay lại/nguồn kiếm miễn phí. Không popup bán hàng tân thủ, không đếm ngược giả, không quảng cáo bắt buộc, không auto-buy.

7 tab: Nguyên liệu, Kỹ năng, Rồng, Tăng tốc, Trang trí, Diện mạo đảo, Thức ăn. 41 SKU mua trực tiếp + tab Thức ăn chuyển Chợ; không trộn food với item. 30 decor dùng giá catalog hiện có; 2 skin dùng giá hiện có; 9 SKU khác gồm sách, lượt tiến hóa, 3 nguyên liệu và 4 tăng tốc. Tất cả chờ phê duyệt.

## 2. Danh mục sản phẩm

### 2.1 Nguyên liệu (thử nghiệm vàng)

| SKU | Vật phẩm | HQ | Phase vật phẩm | Vàng/đơn vị | Cap/tuần UTC | Batch tối đa |
|---|---|---:|---|---:|---:|---:|
| SHOP_ENHANCE_STONE | ITM_088 Đá cường hóa | 10 | P1 | 1500 | 7 | 5 |
| SHOP_GRIND_STONE | ITM_019 Đá mài | 10 | P2 | 6000 | 3 | 3 |
| SHOP_CRYSTAL_DUST | ITM_018 Bụi tinh thể | 18 | P2 | 18000 | 2 | 2 |

Mua tạo vật phẩm bind, burn vàng; không đổi crystal thành Bụi tinh thể, không mở quyền crafting II–IV/blueprint, không đổi nguồn miễn phí hay quy tắc 1.9. Cap dùng chung mọi deeplink bán cùng SKU, không reset khi update version/HQ. P2 chưa bật thì chỉ có đá cường hóa ở catalog dự kiến. Tối đa 64.500 vàng/tuần nếu đủ HQ18+ và P2; 10.500 ở HQ10 chỉ P1. Không bán nguyên liệu thường để giữ nhu cầu PvE. Không bán gear hoàn chỉnh, cuộn kỹ năng ngẫu nhiên, trứng/rồng, Ấn cổ, chỉ số vĩnh viễn, lượt PvP, khiên, sức mạnh giải đấu, thợ/slot nghiên cứu mới. Không mua lại vật phẩm bằng vàng.

### 2.2 Kỹ năng, rồng (giữ giá baseline đã có)

- Sách kỹ năng ITM_001, HQ5 dự kiến, P1: giá biên lần thứ 1/2/3 trong ngày UTC = 20/40/60 diamond; mua 2 khi chưa mua = 60; mua 3 =120; nếu đã mua 1, mua tiếp 2 =100. Cap tổng 3 đơn vị/ngày mọi kênh, không phải 3 giao dịch; không miễn phí thêm sách sau khi dùng. Giữ F2P ngày/tuần, pity, sách trừ theo D10. Không bán trực tiếp cấp kỹ năng.
- SHOP_EVOLUTION_EXTENSION, HQ5 dự kiến, P1: 300 diamond, chọn cá thể sở hữu đủ điều kiện trước quote. Cấp 1 lượt mở rộng trực tiếp, không cấp Tinh hoa trong túi để né cap. Max +1 mua/cá thể trọn đời, cộng với F2P không vượt +3 mở rộng (tổng 6). Kiểm đời sống cá thể, quyền, lock job, số mở rộng, receipt unique; không tiêu nếu đã cap, không reset khi đổi tên/tiến hóa/phiên bản. F2P vẫn có thể dùng các lượt còn lại theo D08, không bị khóa chỉ vì đã mua 1. Không tăng tốc tiến hóa.

### 2.3 Tăng tốc (giá vàng đề xuất)

| Item | Thời lượng | HQ | Vàng | Số/ngày |
|---|---:|---:|---:|---:|
| ITM_002 | 1 phút | 5 | 150 | 5 |
| ITM_003 | 5 phút | 5 | 750 | 3 |
| ITM_004 | 15 phút | 10 | 2250 | 2 |
| ITM_005 | 60 phút | 18 | 9000 | 1 |

Tổng tối đa mua 110 phút/ngày, 16.500 vàng/ngày nếu đủ gate; chỉ lượng mua, không giới hạn sử dụng F2P và không thay trần tăng tốc job đã chốt theo profile. Không mua/tiêu trực tiếp bằng nút bỏ qua confirm; mua vào túi, dùng riêng khi người chơi chọn job xây/nghiên cứu hợp lệ. Không dùng cho tiến hóa, trị thương, chiến đấu. Phần dư không chuyển job, UI cảnh báo trước khi dùng. Kho không tự hết hạn theo ngày, cap không rollover. Mức mua thử nghiệm có thể rút lại sau review; không tăng timer nền để bán.

### 2.4 Trang trí, diện mạo đảo

30 decor DEC_001–030 lấy đúng giá/footprint/gate cũ: 6 món mỗi bộ Mộc/Sông/Núi/Gió/Sương, 50/100/150/200/250 gold, HQ1/2/3/4/5 (Shop chung HQ5 và P4). Giá rẻ, không coi là sink dài hạn đủ lớn. Dùng luật sở hữu/đặt đồ sẵn có; nếu giới hạn chưa định nghĩa rõ hoặc asset thiếu, fail closed. Chỉ một lần debit khi mua/quyền sở hữu được cấp; bước đặt không tính tiền lại. Không thay đổi footprint vật lý của decor hoặc tự cấp buff. Mua từng món, preview bố cục trước confirm.

| Skin | Giá diamond | Nguồn | Gate |
|---|---:|---|---|
| SKIN_003 Rừng sương | 100 | Shop | P4, HQ5 dự kiến |
| SKIN_004 Bãi cát | 150 | Shop | P4, HQ5 dự kiến |

Mỗi skin mua một lần/tài khoản, không cần mua lại khi đổi. Skin default/achievement/event không đưa vào hàng bán. Asset manifest hiện chưa sản xuất, nên chưa đủ điều kiện mở. Đổi skin chỉ hình ảnh, không collision, production hoặc chiến đấu. Kim cương có nguồn miễn phí; không bán tiền thật trong profile này. Shop không bán lại đồ sở hữu, không xóa tài sản khi gỡ khỏi catalog.

### 2.5 Thức ăn

Chỉ có một tài nguyên food, không premium food, không item tăng no/XP trái D19.31. Tab hiển thị kho khả dụng, đàn đang đói, lối tới nông trại/thu hoạch/cho ăn. Khi Chợ P3 mở, HQ≥10, linked/tutorial/region đủ, nút "Mua thức ăn ở Chợ" mở lọc food của Chợ. Lô 100–15.000 bước 50, giá người bán 1–3 gold/food, cap gross chung D17, seller fee 5%, listing fee 10 gold. Ví dụ 1000 food giá 2 gold = buyer 2000, seller 1900, burn 100; phí đăng riêng. Không bảo đảm có listing, không auto-feed sau mua, không auto-buy. Khi Chợ tắt, nút mua ẩn, giải thích và chỉ nguồn sản xuất/kiếm. 

Không NPC mint food/wood/stone/gold đổi trực tiếp giữa sáu tài nguyên do D11.45. Nếu muốn quầy thực phẩm NPC, cần quyết định ngoại lệ D11.45, định nghĩa nguồn stock, cap/giá/mint và kiểm arbitrage riêng. D12.41/D24.16 dự kiến tinh thể mua tối đa 10% ngân sách kiếm/ngày theo era và vật phẩm nghiên cứu đặc biệt 1/ngày/loại; chưa định nghĩa ngân sách thực, chưa có SKU nghiên cứu đặc biệt được duyệt, cần đối chiếu D11.45 trước bật. Không bán crystal hoặc item nghiên cứu tự tạo trong catalog này.

## 3. UI/UX đề xuất S77

Landscape, tận dụng header HUD (gold/diamond khả dụng), back; không thêm resource HUD. Tab ngang cuộn, danh sách/card 3–4 cột tùy viewport, icon + tên + mô tả ngắn, số đang có, giá/đơn vị, cap còn lại, HQ/phase, nút Chi tiết/Mua. Không dùng màu đơn độc để báo khóa; screen reader đọc tên, số lượng, giá, lý do khóa, cap. Theo D21 touch targets 64 theo UX hiện hành, danh sách dùng lazy load, asset placeholder. Tab food không có SKU, hiển thị thông tin Chợ; khi P2/P4 khóa có thể ẩn tab không khả dụng hoặc hiện giải thích, không nút chết.

Wireframe logic:
```
[Quay lại]       CỬA HÀNG             [Vàng] [Kim cương]
[Nguyên liệu][Kỹ năng][Rồng][Tăng tốc][Trang trí][Skin][Thức ăn]
[Ảnh] Đá cường hóa  [Ảnh] Đá mài        [Ảnh] Bụi tinh thể
Đang có: 3          Đang có: 0          Đang có: 2
Còn 7/7 tuần        Còn 3/3 tuần        Còn 2/2 tuần
1.500 vàng          6.000 vàng         18.000 vàng
[Chi tiết / Mua]    [Chi tiết / Mua]    [Chi tiết / Mua]
[Nguồn kiếm miễn phí]                  [Lịch sử giao dịch]
```
Dialog preview: tên, quantity +/- và max, giá từng đơn vị/tổng (sách giá bậc), số dư trước/sau, giới hạn còn lại, điều kiện, sở hữu, nguồn kiếm khác; xác nhận/cancel rõ. Với lượt tiến hóa chọn rồng trước. Khi price/cap/version đổi: không tự mua, báo cập nhật báo giá và yêu cầu xác nhận lại. Hiển thị loading/empty/offline/locked/owned/sold-cap; offline chỉ xem cache không mua. Sau thành công cập nhật inventory + wallet + cap từ cùng receipt, nút đi tới túi/gear/skill, không tự equip/feed/use. Lịch sử là lọc receipt D11.48, không bảng thứ hai.

## 4. Server contract (đề xuất, không triển khai runtime)

| Endpoint | Vai trò |
|---|---|
| shop.catalog | Trả version, danh mục đã lọc theo profile/region, gate reason, price, remaining caps, asset availability |
| shop.preview | offer_id, qty, target_dragon_id nếu cần; server tính giá/cap, quote_id TTL 120s, version, expiry, reset period, inventory/wallet sau mua dự kiến |
| shop.purchase | request_id, quote_id, confirm; không tin price client; kiểm same request payload, profile, TTL, version, period, target lock, available funds, asset/ownership |
| shop.receipt | đọc trạng thái receipt khi reconnect; retry cùng request_id trả kết quả cũ nếu đã commit |

Sử dụng bảng số dư, inventory, ownership, transaction_receipts và cap counters theo D11.50/D19.46. Không cần dịch vụ riêng. Trong cùng transaction: lock account/counter/dragon/ownership theo thứ tự chuẩn, settle và kiểm điều kiện, tính lại giá, trừ gold/diamond và grant item/entitlement + tăng counter + receipt đúng một lần. Không thể grant thì rollback. Với skin/decor cần asset manifest khả dụng và quyền cấp rõ. Gold/diamond burn, item/ownership mới là mint item (không mint resource); không tính debit lại khi sử dụng. Cap ngày 00:00 UTC, tuần thứ hai 00:00 UTC, lifetime không reset theo version. Quote ở sát reset expire sớm hơn boundary liên quan; nếu cross-boundary reject, preview lại. Không sử dụng reserved balance. Nếu inventory không grant ngay được, dùng entitlement/inbox hiện hữu nguyên tử nếu hỗ trợ; nếu không reject no debit. Không tạo claim lần hai. Refund lỗi đúng receipt một lần, không âm ví, không hoàn tùy ý sau đã dùng. Phân biệt paid/free diamond nội bộ; thứ tự tiêu và đối soát cash chưa chốt, không bật cash. 

Lỗi nghiệp vụ đề xuất (mapping GSD hiện hành trước đăng ký mã mới): feature locked, region restricted, HQ locked, tutorial incomplete, quote expired, version stale, insufficient available funds, purchase limit, invalid qty/target, already owned, asset unavailable, request mismatch, inventory grant failure. Không lộ UID/tài sản người khác. Log analytics không chứa thông tin nhạy cảm.

## 5. Đánh giá kinh tế và kiểm thử

Vàng nguyên liệu tối đa 64.500/tuần; tăng tốc 16.500/ngày = 115.500/tuần; tổng 180.000/tuần khi đủ gate, khoảng 8,4% sản lượng vàng HQ25 cơ sở tối đa 2.141.328/tuần, không dự đoán thực chi. HQ18 cơ sở 672.000/tuần; 180.000/tuần ~26,8% trước core costs, nên theo dõi không cạnh tranh nhu cầu lõi. Đây là cap mua chứ không phải chi bắt buộc. Không coi việc bán nguyên liệu là pure sink mọi asset: vàng bị burn nhưng item supply tăng, theo dõi rarity, craft frequency, time-to-gear, item stock, speedup completion, retention, core shortfall và ngày HQ. 41 SKU kiểm tra tĩnh, 15 mẫu báo giá thức ăn trong 1.9, không có live market data. Cần mô phỏng supply bổ sung so với P2_WEEKLY_CRAFT 1.9, no-shop vs shop theo cohort, kiểm D24.44/1.7. Không bật nếu giảm core completion hoặc tạo lợi thế không thể kiếm bằng chơi.

Acceptance pending runtime: 3 sách/day across concurrent clients; mua lô book 2+1 đúng 120 tổng; qua UTC reset, stale quote, version change; concurrent same last item and cap; insufficient balance/negative/overflow; duplicate purchase/retry, payload mismatch; P2/P4/region disabled; evolution paid lifetime & total cap; skin duplicate, asset fail; no double charge decor; speedup usable only on allowed jobs, no evolution; full inventory rollback; P2P food cap and conservation, no NPC path; shop disabled while committed receipt exists; no client price injection; no auto buy or popups; refund exact once. No live release, no Unity/Supabase, no real-money prices, no platform integration. Các giá/cap vàng, HQ, TTL, UI và nhóm là quyết định thiết kế tác giả cần duyệt.

## Ngoại lệ phạm vi IAP
[FEASIBILITY_V1](../00-Product/FEASIBILITY-V1.md) chỉ cập nhật thiết kế starter IAP mỹ phẩm riêng; không thay gate 24h/HQ5/cap/giá của shop_catalog GCD1.10, không đưa IAP tiền thật vào SKU hiện có. Convenience/tháng/pass gate độc lập, không bán slot sở hữu rồng.

## SHOP_VALUE_V2 (ứng viên)
SKIN_003 300, SKIN_004 450 earnable diamond, giữ extension300; no paid diamond. Mô hình sink uptake 10/25/50/100% gồm festival/archive/academy; không đổi giá hoặc cap hiện tại. [SYSTEM_REVIEW_V2](../00-Product/SYSTEM-REVIEW-V2.md).
