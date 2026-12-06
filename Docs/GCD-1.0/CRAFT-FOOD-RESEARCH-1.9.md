# GCD 1.9 — Chế tạo, mua/cho ăn và nâng nghiên cứu

2026-12-06. Theo yêu cầu đào sâu 3 nhóm chi phí. [Catalog máy đọc](../../GameData/GCD-1.0/craft_food_research_review.json), [validator](../../GameData/GCD-1.0/validate-craft-food-research.mjs). Toàn bộ disabled; không sửa catalog release, GDD, Unity, Supabase hoặc luật tính năng đã chốt. Profile extension thay trực tiếp các quote recipe/research của 1.8 theo ID, không nhân hai lần. Các số liệu là đề xuất tác giả; D05/D06/D11/D12/D17/D19/D24 và các gate đã duyệt vẫn ưu tiên.

## 1. Chế tạo trang bị

40 recipe gear + REC_001 ghép 10 mảnh Tinh hoa → 1 Tinh hoa, giá vàng 0 giữ nguyên. 10 recipe mỗi nhóm; 41 hàng đầy đủ trong JSON (tên, ID, output, nguyên liệu chính/phụ cụ thể, HQ, phase, blueprint, station, batch, timer, trước/sau). Giữ chế tạo tức thời tại Nhà chính, không thêm nhà chế tạo, không mua trực tiếp trang bị bằng kim cương, không sửa stat/roll/skill hoặc nâng độ hiếm ngẫu nhiên.

| Nhóm | HQ | Phase | Giá cũ | GCD1.8 | Giá 1.9 | Nguyên liệu thường chính/phụ | Đá mài | Bụi tinh thể |
|---|---:|---|---:|---:|---:|---|---:|---:|
| Common | 1 | P1 | 100 | 100 | 100 | 2/1 | 0 | 0 |
| Uncommon | 5 | P2 | 350 | 350 | 600 | 4/2 | 1 | 0 |
| Rare | 10 | P2 | 1100 | 1650 | 4000 | 6/3 | 2 | 1 |
| Epic | 18 | P2 | 4000 | 8000 | 24000 | 9/4 | 3 | 2 |

Ví dụ REC_002 Nanh Gỗ I: 2 Quặng thô (ITM_010) + 1 Sợi bền (ITM_011) + 100 vàng; REC_012 Giáp Gỗ II: 4 Da mềm + 2 Sợi bền + 1 Đá mài + 600 vàng; REC_022 Bùa Gỗ III: 6 Quặng thô + 3 Vảy mỏng + 2 Đá mài + 1 Bụi tinh thể + 4.000 vàng; REC_032 Nanh Gỗ IV: 9 Da mềm + 4 Quặng thô + 3 Đá mài + 2 Bụi tinh thể + 24.000 vàng. Tất cả giữ recipe item IDs ban đầu. P2 tắt, các đồ II–IV không được bán/nhận qua P1. Rare/Epic còn yêu cầu CRAFT_ADVANCED, không bỏ gate. Giá vàng Epic ở HQ18 bằng 0,25 ngày sản lượng cơ sở tối đa (96.000/ngày), không tính nguyên liệu và điều kiện mở.

## 2. Nâng độ hiếm và nguồn nguyên liệu

46 đường nâng rarity và 115 báo giá cho lựa chọn output cụ thể, giữ 3 món cùng slot/rarity, 2 món phụ bị tiêu thụ, món chính giữ identity, giữ enhance cao nhất, trả gem theo luật. Chỉ thêm vàng tại commit thành công nếu bật thử nghiệm; không charge lúc preview, không trừ lại khi retry, output phải vượt đúng một tier, kiểm cả gate nguồn/đích, không mint thêm gear; không phí chồng lên chế tạo hoặc enhancement. Giá: Common→Uncommon 500, Uncommon→Rare 1500, Rare→Epic 6000, Epic→Legendary 24000, Legendary→Mythic 60000, Mythic→Primordial 120000. Không sửa salvage (hoàn 25% nguyên liệu theo luật, không vàng/diamond); phải kiểm tra provenance/giá trị để không tạo vòng sinh lời.

Vấn đề: P2_WEEKLY_CRAFT hiện có 1 bụi tinh thể và 3 đá mài/tuần, điều kiện daily_complete ≥3, một claim/reset. Đề xuất **thay** bằng 3 bụi, 6 đá mài, giữ ba vật phẩm khác và gate P2, không thêm bảng thưởng đồng thời. 27 Epic trực tiếp → 9 Legendary → 3 Mythic → 1 Primordial; giả định đều cùng slot, lựa chọn output hợp lệ, không salvage, không loot gear khác: 27×24000 + 9×24000 + 3×60000 + 120000 = 1.164.000 vàng (chưa enhancement), 54 bụi, 81 đá mài, 351 nguyên liệu thường. Với nguồn tuần đơn độc: trước 54 tuần cho bụi và 27 tuần cho đá; mới 18 tuần cho bụi và ceil(81/6)=14 tuần cho đá. Tối thiểu 117 ngày từ repeat PvE với 3 clear có thưởng/ngày và đúng nguyên liệu (không tính first-win, vật liệu tồn, thời điểm reset hoặc khả năng thắng). Đây là stress lower-bound theo giả định chọn route; không cam kết có món sau 18 tuần. Không tăng giới hạn PvE. Tăng nguồn chỉ áp thử nghiệm cùng giá/đường nâng; cần đo rarity supply, hoarding, retention, lựa chọn slot và thời gian hoàn thành.

**Sửa nhận định 1.8:** equipment_rules.json thực sự có era_multiplier 1/2/4,5/17/53 trên gold_base; bảng enhance_costs bằng nhau giữa rarity chưa đủ để kết luận giá thực bằng nhau ở mọi thời đại. Không áp bảng 1.8 rarity-only như báo giá cuối, cũng không nhân chồng rarity×era khi chưa duyệt. Giữ công thức hiện hành, đá và pity; cần xem xét giá thực theo thời đại và nguồn đá riêng. Ví dụ +10 era V = 4000×53 = 212.000 vàng trước mọi thay đổi thử nghiệm, không phải 4000. 

## 3. Mua thức ăn — D17 Chợ giữa người chơi

GDD D11.45 cấm hệ thống đổi trực tiếp tài nguyên, D17 cho người chơi giao thương food bằng vàng. **Không thêm NPC bán thức ăn bằng vàng** nếu chưa duyệt ngoại lệ; không tự mua khi kho thiếu. Chợ P3 tắt, HQ≥10, liên kết/tân thủ chợ/region gate giữ nguyên. P1 vẫn có nông trại đầu miễn phí và nguồn tự sản xuất. Một loại food duy nhất, không thức ăn cao cấp tăng lực; ITM_087 vẫn là xúc tác không no/XP.

| Lượng food | Giá đơn 1 vàng | Giá đơn 2 vàng | Giá đơn 3 vàng |
|---:|---:|---:|---:|
| 100 | 100 | 200 | 300 |
| 500 | 500 | 1000 | 1500 |
| 1000 | 1000 | 2000 | 3000 |
| 5000 | 5000 | 10000 | 15000 |
| 15000 | 15000 | 30000 | 45000 |

15 mẫu quote không phải shop pack tồn kho cố định, phải có listing hợp lệ thực. Lô tối thiểu 100, bước 50, tối đa 15000. Gross cap chung mọi hàng/đối tác theo HQ: 10–14: 10k; 15–19: 50k; 20–24: 150k; 25: 300k; kiểm cả buyer/seller phần còn lại. Tối đa 10 giao dịch thành công/ngày, 5 listing, listing 24h, phí đăng 10 vàng riêng, seller fee floor(gross×5%). Mua 1000 food giá 2: buyer -2000 gold +1000 food; seller -1000 food +1900 gold; 100 vàng burn, 10 phí đăng tính lúc đăng không trừ lần hai. Không mint food. Validate listing/price/revision/stock, lock hai account theo UID, check cap và fee, receipt idempotent, preview giá và quantity, không giao dịch self/same owner. Không bảo đảm tìm được người bán. Nếu sau này muốn NPC bán food, cần DIR riêng cho ngoại lệ D11.45, giới hạn mint/cap và test arbitrage; không nằm trong profile này.

## 4. Cho rồng ăn và bồi dưỡng

1/2/3 food mỗi điểm no cho non/thiếu niên/trưởng thành (giữ theo tuổi/loài và hiệu ứng hợp lệ). 27 tình huống nominal (3 tuổi×3 cỡ×0/12/24h làm việc); 64 cấp XP theo catalog, 25 mức HQ với trần đàn, 1/2/4 lượt thu hoạch. 24h làm việc liên tục chỉ là stress envelope, không phải sinh học khả thi vì năng lượng. Chăm sóc cơ bản không tăng giá để ép tiêu.

| Rồng trưởng thành | Rảnh 24h | Làm 12h | Làm 24h |
|---|---:|---:|---:|
| Nhỏ | 72 | 108 | 144 |
| Vừa | 72 | 144 | 216 |
| Lớn | 72 | 180 | 288 |

Ví dụ rồng trưởng thành no 25→75 cần 150 food; non 50, thiếu niên 100. Auto feed khi dưới 25 tới 75, giữ dự trữ 20% ngưỡng bảo vệ food + các khoản reserved, không bồi dưỡng tự động/không XP thưởng thêm. Thủ công nhận 1 XP/food theo D05/D06; từ chối bồi dưỡng dư nếu cap, vẫn cho ăn khi cần no; không bank XP. Tính no và XP theo luật hiện hữu, server xử lý phân số/age/effect; cần test runtime cho điểm no lẻ, cap giữa batch. Không tách phí vàng khi cho ăn. Không tăng giá thức ăn bằng kim cương.

| Cấp đích | Food tích lũy nếu toàn bộ XP từ thức ăn |
|---:|---:|
| 5 | 1443 |
| 10 | 8424 |
| 20 | 45734 |
| 30 | 121028 |
| 40 | 240358 |
| 50 | 408510 |
| 60 | 629519 |
| 64 | 733528 |

Cấp 64 là trần tuyệt đối, không phải mọi rồng đều đạt; cap cá thể theo rarity/tiến hóa/gen. XP từ chiến đấu, việc làm, thám hiểm làm giảm food cần để lên cấp, không tiêu trùng bồi dưỡng và chăm sóc. HQ25 có 40 rồng, 5.760 food/ngày duy trì nếu đều vừa/adult làm 12h, trong khi farm cùng cấp sản xuất 458.832 food/ngày nếu thu đủ (1,26%); ngay stress 40 rồng lớn/adult làm 24h là 11.520 (2,51%). 40 rồng từ 1→50 chỉ bằng food cần 16.340.400 food ~35,6 ngày sản lượng HQ25, nhưng không phải mọi rồng cap50 và không thể tính toàn đàn sẵn có từ ngày 1. Sink bồi dưỡng hữu hạn. Giải pháp tiếp theo là tăng nhu cầu sưu tầm/lai/tiến hóa, food research và dịch vụ tự nguyện GCD1.7, không tăng đói hoặc thêm premium food. Không coi sản lượng bằng nhu cầu; không kết luận cân bằng sau khi chỉ kiểm arithmetic.

## 5. Nâng cấp nghiên cứu

52 node / 110 cấp. Giữ gate P2, HQ theo era 3/5/10/18/25, DAG, slot, thời gian tối đa 48h, hiệu ứng, điều kiện và miễn phí cấp đầu Canh tác. Áp giá trực tiếp từ base một lần: era I/II ×1, III ×1,15, IV ×1,30, V ×1,50 cho vàng, food, gỗ, đá; tinh thể không đổi. So với 1.8 chỉ bổ sung hệ số cho food (đã tăng gold/wood/stone rồi). Làm tròn ceil, không tăng giá 0. Dữ liệu có từng cấp, hiệu ứng lấy từ research.json, tham chiếu prerequisite, timer, phase, HQ, số ngày sản lượng cơ sở cần để trả riêng từng tài nguyên, không phải thời gian đạt cấp.

| Tài nguyên | Tổng 110 cấp cũ | Ứng viên 1.9 |
|---|---:|---:|
| Vàng | 520403 | 742193 |
| Food | 493628 | 706238 |
| Gỗ | 861856 | 1235050 |
| Đá | 713931 | 1020557 |
| Tinh thể | 127277 | 127277 |

Ví dụ Hiệu quả chăm sóc III level 3: food 4950→5693, vàng 4050→4658, crystal 450; thời gian 18432s. Phân tích di truyền V: food 82500→123750, vàng 67500→101250, crystal 7500; 86400s. Nghiên cứu Tối ưu sản xuất V level 3: gỗ 74250→111375, đá 60750→91125, crystal 6750; 147456s. Tại HQ25 tinh thể sản xuất cơ sở 6360/ngày, 6750 tinh thể tương đương hơn một ngày sản lượng, không tăng để tránh nút thắt. Tổng mọi cấp không phải ngân sách bắt buộc để đạt HQ. Không thêm phí hằng ngày hay tăng sức mạnh. Job chạy giữ giá/thời gian version; hàng chờ không tương thích yêu cầu xác nhận lại; không tự đổi food ra resource thiếu.

## 6. Kiểm thử và hạn chế

Validator tạo lại toàn bộ bảng từ catalog gốc, kiểm flags, coverage, nguyên liệu, gate, phí bảo toàn giao thương, XP tích lũy và giá nghiên cứu. Kiểm arithmetic thuần đã chạy trước ghi; không chứng minh concurrency, UI, backend, retention, giá thị trường hoặc full economy. Tất cả 4 module disabled. Cần mô phỏng có inventory/roster thực, nguồn item từ PvE/ngày, daily cap chung, phase, lựa chọn gear, research DAG/slot, food/XP cap, trade stock/reserve và progression, đối chiếu GCD1.7/1.8 mà không nhân chồng giá. Test concurrent craft/upgrade, duplicate claim weekly, market partial fill/stale price/cap, no-effect feed/cap/auto reserve, research queue và rollback trước kích hoạt.
