# GCD 1.8 — Rà soát giá nâng cấp và Nhà trị thương

2026-12-06. Chủ dự án đồng ý nghiên cứu Nhà trị thương và chi phí nâng cấp. Các giá, timer, footprint, slot và cách tính mới là đề xuất tác giả, không bật runtime. Base GCD 1.6 release_candidate, cùng nhánh thử nghiệm GCD 1.7. Không chồng lên DIR09/10 experiment_round2. [Dữ liệu](../../GameData/GCD-1.0/economy_cost_review.json) chứa cả giá cũ/mới theo ID, không thay file gốc. GDD/điều khoản đã chốt vẫn ưu tiên đến khi duyệt ngoại lệ.

## 1. Kết quả audit giá

| Phạm vi | Số hàng | Thay đổi đề xuất và lý do |
|---|---:|---|
| HQ | 24 | Giá vàng từ HQ10 ×1.25; HQ15–17 ×1.5; HQ18–21 ×2; HQ22–24 ×3; trước HQ10 không đổi. Giữ gỗ/đá/tinh thể/timer. |
| Công trình | 376 | Chỉ giá vàng đã có, cấp đích 11–17 ×1.15; 18–21 ×1.25; 22–25 ×1.5; các cấp khác và mọi resource còn lại giữ nguyên. Bậc 2 và giảm giá công trình thứ hai hiện có theo profile tương ứng, không thay. |
| Nghiên cứu | 110 | Tier I–II giữ nguyên; III ×1.15, IV ×1.3, V ×1.5 cho vàng/gỗ/đá; food/crystal và thời gian không đổi. Cấp đầu miễn phí giữ nguyên. |
| Cường hóa gear | 490 | 49 gear ×10; Common/Uncommon/Rare/Epic/Legendary/Mythic/Primordial ×1/1.15/1.5/2/3/4/5 trên gold_base theo rarity cố định của gear lúc quote. Không thêm hệ số thời đại vào giá mới; nếu có quy tắc giá khác phải review không nhân hai lần. Không thay xác suất, nguyên liệu, pity, phá hủy hoặc timing trừ phí. |
| Công thức chế tạo | 41 | Vàng từ required_hq 10–17 ×1.5; ≥18 ×2; trước 10 giữ nguyên; không đổi input item/output/rarity RNG. |
| Tiến hóa | 210 | Chỉ E3 vàng ×1.5, E1/E2/EX giữ nguyên (EX đã tốn 200k food, 120k gold, 4k crystal trong DRG_001 và còn xác suất/pity). |
| Nhà trị thương | 25 | Xây/nâng một lần; dịch vụ tự nguyện, không đổi chăm sóc thường ngày. |

Làm tròn ceil đến đơn vị nguyên với hệ số >1; giá 0 giữ 0; không áp cho tiền premium, không tăng gold trong việc không có giá gold gốc. Nhà chính tổng vàng 977.225 → 2.419.568; 24→25 237.000 → 711.000. Các bảng bao gồm cả hàng không đổi, không tuyên bố tất cả hàng tăng. Tổng trên catalog không phải nhu cầu của một người (ví dụ 376 hàng công trình gồm các loại có gate P2/P3, cấp 1 miễn phí hoặc prebuilt; nhiều tiến hóa là nhánh loại trừ nhau). Chỉ được nạp bằng profile resolver rõ ràng, không dùng catalog override trực tiếp cho production.

## 2. Các khoản không tăng ngay

- Lai giống: đã có hệ số era I–V 1/2/4.5/17/53 và rarity ×1..8. Common HQ25 15.900 vàng + 26.500 food, cao nhất theo rarity 127.200 + 212.000; cần kiểm thử tần suất và đa dạng gen trước tăng. Hồi tự nhiên, thức ăn chống đói, thưởng tân thủ, lượt thả rồng hợp lệ, EXP, tỷ lệ tiến hóa, cơ chế pity giữ nguyên.
- Phí nâng skill GCD1.6 đã tăng theo era, lên Lv5 tại HQ25 là 53.000 vàng, chỉ trừ khi thành công; không cộng phí mới. D24/D10 giới hạn sách; đo bottleneck, không áp phí kích hoạt skill. 
- Mỏ vàng chỉ tốn gỗ/đá ở bảng gốc; không tự thêm vàng vào giá để tránh đổi thành phần tài nguyên đã chốt. Nguồn food/gỗ/đá/crystal: đo nhu cầu thực theo từng loại; giữ phí market 5%, no NPC exchange/no mint/raid unchanged.
- Giữ giá trị thực của các khoản chi: không tăng phí đổi đội hình, thao tác miễn phí, thất bại hệ thống hoặc nội dung mùa giải. Phí đổi chuyên môn 20% giá nâng cấp theo D04.32 vẫn theo luật đó, không tính thêm phí chồng. Giá reset điểm, khảm/đổi rarity gear, chi phí mở đất, các reward lặp và lợi ích trang trí cần audit endpoint, recipe/ownership và mô phỏng thực trước quyết định thêm; không coi là đã cân bằng.

## 3. BLD_018 — Nhà trị thương (đề xuất ngoại lệ có phạm vi)

D04/D06 trước đây không có công trình chăm sóc sinh học riêng, GCD1.6 treatment_rules.no_new_building=true và chữa tức thời. Chủ dự án đồng ý xem xét nhà trị thương; thiết kế này là ngoại lệ **chỉ cho trị thương trả phí**, không thay việc cho ăn/nghỉ/chăm sóc cơ bản. Không sửa danh mục 17 công trình hiện hành; ID BLD_018 được dành riêng trong catalog ứng viên, chưa đăng ký asset/runtime. Flag clinic P1 tắt, mutually exclusive với CARE_TREATMENT_V1; khi bật profile clinic, không có đường trả phí tức thời song song, nhưng miễn phí không bị khóa. Cần phê duyệt cập nhật GDD D04/D06, bảng công trình hai profile, UI, API, save schema/asset và test trước kích hoạt.

| Cấp đích | HQ tối thiểu | Vàng | Gỗ | Đá | Giây xây/nâng | Giường | Giảm thời gian trị thương |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 3 | 600 | 450 | 300 | 600 | 1 | 0% |
| 5 | 5 | 1822 | 1367 | 911 | 1465 | 2 | 10% |
| 10 | 10 | 7300 | 5475 | 3650 | 4470 | 3 | 20% |
| 15 | 15 | 29255 | 21941 | 14628 | 13642 | 4 | 30% |
| 20 | 20 | 117235 | 87926 | 58618 | 41633 | 5 | 40% |
| 25 | 25 | 469814 | 352361 | 234907 | 127055 | 6 | 50% |

Footprint cố định 4×4, tối đa 1; giá mỗi cấp = ceil(base × 1.32^(L−1)), thời gian round(600 × 1.25^(L−1)) giây. 25 hàng đầy đủ trong JSON; các khoản xây/nâng của clinic không chịu multiplier công trình chung lần thứ hai. Không buộc xây để đạt HQ hoặc mở chức năng sinh học miễn phí. Không thuốc bắt buộc, không chuyên môn rồng trị thương ở V1; chưa có tác dụng đã duyệt cho các mục đó.

### Luồng chữa trị và chi phí

- Điều kiện theo GCD1.6: rồng sở hữu, rảnh, ở đảo, không tiến hóa/viễn chinh, health<100, no≥50; HP trận độc lập, không gây thương tích mới. Giường là job duy nhất, tính là nghỉ đối với sinh học; vẫn áp luật đói/hồi tự nhiên, không cộng lần hai. Trị thương tự nhiên ngoài nhà luôn 5 điểm/giờ khi nghỉ/no≥50.
- Chọn 1–30 điểm; tính tối đa điểm thiếu sau settle; giá per point dùng đúng GCD1.6 (era, kích thước, level), không thêm phí thuốc. Ví dụ rồng Lv40 vừa HQ25: 240 vàng/điểm +8 food/điểm; quote tối đa 30 điểm = 7.200 vàng +240 food; duration tối đa 60 phút cấp 1 /30 phút cấp 25. Giá mỗi điểm khóa tại start.
- Đặt trước giá tối đa khi start, không burn; tại thời điểm hoàn thành server (kể cả offline) quyết toán hồi tự nhiên đến đúng due, thực hồi có trả phí = min(điểm yêu cầu, 100−health sau hồi tự nhiên), burn đúng giá × thực hồi, giải phóng phần dư. Sau due settle sinh học tiếp với trạng thái mới. Không nhận lại full chi phí nếu chỉ là reserve; không tạo tiền. Nếu đã full, kết thúc miễn phí. 
- Hủy trước due trả quyền sử dụng reserve, không heal trả phí, không hoàn quota do tự hủy; hồi tự nhiên giữ nguyên. Nếu do cướp mất reserve, không ép trả phí khác: hủy paid job tại due, giải phóng giường và phần còn. Không tiêu số dư âm. Không kéo rồng đang điều trị vào nhiệm vụ khác. Nâng cấp dùng level cũ tới hoàn thành, job đã start giữ snapshot. 
- Tối đa 2 start thành công/rồng/ngày UTC, cooldown 4 giờ tính từ start; request retry/stale/lỗi không tiêu quota; key idempotency và lock dragon/bed/reservation atomic. Khi flag tắt giữ job đã chốt hoặc hủy an toàn, bảo toàn tài sản. Không auto-pay. Chi phí/giường/timer chỉ là baseline.
- Cần test đồng thời start ở giường cuối, một rồng hai job, hủy tại đúng due (settle ưu tiên), mất reserve khi raid, offline qua due, tự hồi đầy, đói giảm dưới ngưỡng, hủy/hoàn request retry, nâng cấp đang chữa, chuyển version và flag tắt. Chưa chạy runtime.

## 4. Mô phỏng 365 ngày (thử nghiệm 12 kịch bản)

[Script](../../GameData/GCD-1.0/simulate-cost-review-365.mjs), mô hình GCD1.6 none participation, 15 phút/bước, 2/3/4 phiên ngày, active/casual, 2 profile. Chạy cùng dữ liệu baseline, P1, không tính clinic/research/gear/market/event hoặc các offer 1.7; số dư khởi đầu và giả định XP/biology như 1.6. Mô hình vẫn không phải progression/biological simulation thật, không dùng discount công trình thứ hai, không thêm giá thuốc. 6 baseline và 6 candidate; tất cả bảo toàn ledger, không âm, zero shortfall chăm sóc giả lập.

| Phiên | Hành vi | HQ25 cũ | HQ25 mới | Vàng ngày 365 cũ | Vàng ngày 365 mới |
|---:|---|---:|---:|---:|---:|
| 2 | active | 196 | 198.5 | 65883973 | 59463759 |
| 2 | casual | 197 | 200.5 | 65621803 | 58905786 |
| 3 | active | 190.67 | 201 | 67650399 | 59169876 |
| 3 | casual | 190.67 | 196 | 67654343 | 60294269 |
| 4 | active | 191 | 198.25 | 67804327 | 60090674 |
| 4 | casual | 190.75 | 199 | 67790689 | 59634340 |

Kết quả giảm vàng khoảng 9.7–12.5%, chậm HQ25 tối đa 10.33 ngày (5.42%). Còn 58–60 triệu vàng, do đó chỉ tăng giá không đủ, cần GCD1.7 hoặc nguồn tiêu tự nguyện dài hạn. Food dư vẫn lớn (active ~4.3M, casual ~11.1M); không giải quyết bằng tăng đói, tăng phí chữa bắt buộc. Cần tiếp tục đo nhu cầu chế biến/chế tạo food và chi phí tùy chọn. Chưa mô phỏng 110 research và 490 enhancement trong vòng sở hữu thực; không chứng minh chúng phù hợp. Ứng viên không được duyệt production chỉ vì budget test qua.

## 5. Kiểm tra và ưu tiên

Chạy `node GameData/GCD-1.0/validate-cost-review.mjs` (check-all tự phát hiện). Tái tạo chính xác tất cả giá từ catalog gốc; check ID, coverage, không tăng crystal/diamond, giữ free/early/EX, mức giường/timer và giới hạn hồi. Kiểm tra 33.330 tổ hợp health/request/natural recovery là phép tính thuần, không server concurrency. Bước tiếp: audit mọi cost/reward reason và runtime entitlement; mô hình sở hữu/gear/tech, nguồn item, phiên thực tế, full progression 730d; kiểm tra giá/tiến độ vs baseline, playtest và feature flags. Không triển khai Unity/Supabase, không merge tự động.
