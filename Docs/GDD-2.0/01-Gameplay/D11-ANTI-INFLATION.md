# D11 — Chống lạm phát (GCD 1.7, đề xuất)

2026-12-06 · Bổ sung D11.46/50, D17, D24; GDD và DIR đã chốt ưu tiên. Dùng profile release_candidate từ GCD 1.6, không đổi giá hoặc flag hiện hành. Không áp mô hình Gold-only Unity cũ lên GDD sáu tài nguyên. P4 thử nghiệm, disabled; không phải quyết định gameplay hay release gate đã đạt.

## 1. Bằng chứng và vấn đề

- [GCD 1.6](../../GCD-1.0/SEASONS-ECONOMY-1.6.md) mô hình 365 ngày: 3 phiên/ngày, không tham gia 67.650.399 vàng, medium 15.749.335, high 14.762.423. 40 cấp đại công trình hữu hạn, cần nguồn chi dài hạn. Mô hình này chưa chứng minh hành vi thật.
- [Top Eleven, PLOS ONE 2017](https://journals.plos.org/plosone/article?id=10.1371/journal.pone.0186407): thử nghiệm 575.000 người chơi; tăng endowment tiền ảo có thể gây lạm phát nhanh; không suy ra hệ số cho Wings to Light.
- [Market Interventions in a Large-Scale Virtual Economy](https://arxiv.org/abs/2210.07970): phí giao dịch OSRS không có ảnh hưởng rõ tại ngưỡng thuế, item sink tăng giá đồ xa xỉ. Không tự áp thuế cao hoặc mua lại/xóa gear.
- [EVE Online MER May 2026](https://www.eveonline.com/news/view/monthly-economic-report-may-2026): đo source/sink định kỳ và công bố dữ liệu tổng hợp. Áp dụng cách đo, không sao chép cơ chế tiền tệ.

## 2. Luật bất biến

Không xóa số dư, không reset mùa, không thuế tài sản/chi phí đăng xuất, không trần gameplay số dư, không chuyển đổi tài nguyên trực tiếp, không bán NPC mint vàng vô hạn, không đổi sức khỏe/hồi miễn phí, không mất rồng hoặc hỏng gear, không ép kim cương. Raid/giao thương là chuyển quyền; phí vàng 5% D17.17 giữ nguyên. Không đặt giá theo người hoặc AI, không auto-tune. Giữ đệm sản xuất và cap bonus D24.15 +100%, không làm giảm production hiện hành. Không dùng phí giải đấu (GCD 1.6 không mint, không phí, không mất sức khỏe). Thực thi mới cần review P4.

## 3. Catalog thí nghiệm

[anti_inflation_rules.json](../../../GameData/GCD-1.0/anti_inflation_rules.json) có 25 hàng tham chiếu theo HQ, 40 báo giá (5 loại × HQ18–25), sáu tài nguyên; giá lấy từ producer release_candidate cùng cấp HQ, 2 farm từ HQ10 và 2 mine từ HQ18. R = 24 × tổng rate/h cơ sở (chưa cap đệm); giá = ceil(R × số ngày / 100) × 100. Giá cố định theo HQ tại quote và version, không theo số dư, tài khoản, bonus hoặc số lượt chơi.

| ID | Hiệu ứng trình bày 7 ngày (không stat) | Tài nguyên | Ngày R | HQ18 | HQ25 |
|---|---|---|---:|---:|---:|
| ECO_FEST_GOLD | Lễ hội ánh vàng, đèn lồng | vàng | 5 | 480000 | 1529600 |
| ECO_FEST_FOOD | Yến tiệc rồng, bàn trái cây | thức ăn | 4 | 576200 | 1835400 |
| ECO_FEST_WOOD | Vườn treo mùa vụ, hoa theo tuần | gỗ | 4 | 160100 | 509800 |
| ECO_FEST_STONE | Triển lãm tượng đá, sân trưng bày | đá | 4 | 128000 | 407900 |
| ECO_FEST_CRYSTAL | Đêm ánh tinh thể, đèn phản quang | tinh thể | 3 | 6000 | 19100 |

Mở HQ18; mỗi loại tối đa 1 lần/tuần UTC (thứ hai 00:00), tối đa một hiệu ứng đang hoạt động mỗi loại, 5 loại có thể cùng tồn tại; thời hạn 7 ngày từ commit. Mỗi tuần thay chủ đề visual, xem trước miễn phí, xác nhận rõ đây là dịch vụ trình bày tạm thời chứ không mất tài sản đã sở hữu. Không vật phẩm mới, tiền mới, tăng lực, XP, thưởng, buff hoặc cạnh tranh tiêu tiền. Không tự gia hạn. Người chơi bỏ qua vẫn đầy đủ nội dung lõi. Chưa có asset/UX thực tế; giá rất cao nên cần playtest willingness-to-pay. Không ép đủ chỉ tiêu sink bằng cách tăng phí.

Reserve thử nghiệm = max(3 ngày R, chi phí HQ kế tiếp) riêng từng tài nguyên, cộng khoản job đã đặt trước khi xét available (không đếm hai lần nếu đã trừ). Không dùng số dư đang bị khóa. Reserve chỉ chặn **mua dịch vụ tùy chọn**, không chặn chi lõi; không khóa tiền thực tế. Quote cho biết giá, hạn dùng, thời điểm hết hiệu ứng, số dư sau mua, điều kiện và version. Xác nhận kiểm tra version/HQ/quyền/tuần/hiệu ứng/available lại; nếu stale thì yêu cầu quote mới; transaction idempotent, atomic debit và ghi entitlement. Khóa duy nhất uid:offer_id:week_start, active_until; không mua nếu active. Lỗi hệ thống rollback; không hoàn từ việc tự tắt hiển thị; nếu dịch vụ bị thu hồi do lỗi hệ thống thì hỗ trợ hoàn đúng receipt một lần, không thêm bồi thường tự động.

## 4. Nguồn/sink và kế toán

Theo từng tài nguyên, version, shard và ngày UTC. Ghi source khi tạo quyền sở hữu lần đầu, sink khi thật sự hủy khỏi lưu thông, không phải chuyển sang kho trung gian. Chọn phạm vi M là ví + đệm sản xuất đã sinh + cargo/escrow/reward entitlement đã cấp có số lượng xác định, mỗi đơn vị đúng một bucket. Sản xuất ghi tại settlement lúc tạo vào đệm; phần không sản xuất vì đầy không mint, thu hoạch chỉ transfer; job reserve chỉ khóa; trả phí job khi bắt đầu là burn, hoàn lại là reverse receipt tham chiếu debit (báo cáo gross và net). Mở tài khoản/grant, nhiệm vụ, PvE, gathering, event, compensation, premium purchase/free grant là source phù hợp thời điểm phát sinh; raid/market chuyển giữa UID, phí giao dịch burn, alliance escrow chuyển đến lúc tiêu. Không tính tài nguyên chưa khai thác từ node vào M; loot khai thác chỉ mint một lần khi quyền sở hữu xác lập. Bản ghi gắn reason, resource, integer delta, bucket_from/to, request_id, receipt_id, config_version, timestamp, transaction group; paid/free diamond riêng. Không dùng log nhạy cảm hoặc tạo dịch vụ riêng.

M_close = M_open + mint - burn + adjustment đã kiểm toán; toàn server/shard tổng transfer nội bộ = 0; cross-shard nếu cho phép phải có in/out (hiện không thêm). Theo dõi 6 tài nguyên riêng, item stack/gear/dragon population riêng; không cộng đơn vị khác nhau. Không đồng nhất balance cao với lạm phát giá. Chặn double collect, claim race, retry, replay, negative balance, overflow int64; ghi số nguyên, kiểm tra trung gian. Ưu tiên sổ receipt D11.50, không event sourcing.

## 5. Giám sát shadow mode

Mỗi 28 ngày UTC, active = có thao tác gameplay hợp lệ trong cửa sổ; nhóm HQ1–5 / 6–10 / 11–17 / 18–24 / 25 tại đầu kỳ, báo riêng người mới/rời game, không kết luận nếu dưới 100 active. Sink ratio = burn/mint nếu mint>0, null nếu không; khoảng giả thuyết 50–65 / 65–80 / 75–90 / 85–95 / 90–100%; không phải thu bắt buộc hay mục tiêu diamond. Tách mọi chỉ số cohort và từng resource; P50/P90/P99 balance, days of income = số dư/thu nhập bình quân ngày 28d nếu >0 (null nếu không); cảnh báo P50 >30 ngày, nghiêm trọng >60; tỷ trọng tài sản top 1%, tỷ lệ overflow kho, shortfall nhu cầu lõi, thời gian đạt mốc, tỷ lệ tham gia opt-in, giá trị chi/mua, churn/retention D1/D7/D30. Thống kê cả tài khoản inactive trong M toàn hệ thống, không loại bỏ số dư.

CPI market: basket cố định các tài nguyên giao dịch được (food/wood/stone/crystal), giá vàng mỗi đơn vị là median giao dịch hoàn tất hợp lệ không self-trade/wash trade; mỗi mặt hàng >=30 giao dịch hợp lệ mỗi kỳ. Trọng số 25% mỗi mặt hàng, index = 100 × sum(w × price_current/price_base); nếu thiếu bất kỳ thành phần nào thì null, không đổi basket bí mật. So 28 ngày trước, >5% cảnh báo, >10% nghiêm trọng, không tự điều chỉnh. Giá NPC cố định không phải chỉ số thị trường. Nếu market tắt thì CPI unavailable. Kiểm tra chất lượng dữ liệu và gian lận trước can thiệp. Không có dữ liệu thị trường trong mô phỏng.

Điều chỉnh công khai bằng version sau review 28 ngày: ưu tiên sửa exploit rồi reward lặp, cải tiến giá trị nguồn chi; mỗi thay đổi giá/thưởng thông thường tối đa 10% so version trước, không áp hồi tố, giữ job/quote đã commit, grandfather entitlement; sửa exploit khẩn cấp theo review riêng, không xóa ví hợp lệ. Giữ flag tắt nếu guardrail, retention, shortfall hoặc tiến trình chưa đạt; rollback ngừng quote mới, giữ hiệu ứng đã mua đến hết hạn hoặc hoàn theo receipt khi lỗi.

## 6. Mô phỏng 730 ngày

Chạy `node GameData/GCD-1.0/simulate-anti-inflation.mjs` (JSON stdout); `node GameData/GCD-1.0/validate-anti-inflation.mjs` (CI smoke được check-all tự phát hiện). 5 HQ cố định × 5 hành vi × 3 cú sốc × 1000 seed = 75.000 đường chạy cặp baseline/trial. Checkpoint 30/90/180/365/730 ngày. Không lẫn với mô phỏng tiến trình GCD1.6, không ước tính ngày đạt HQ25. Số dư ban đầu = reserve, thu theo 1/2/4 phiên, cap buffer, bonus base/100% hoặc mint thêm giả định 50% R; core sink giả định 10–65% thu nhập, xác suất muốn mua từng loại/tuần 0–95%, độc lập, reserve. Không dùng actual behavior, không tính diamond, thị trường, chiến đấu, roster, nghiên cứu, đệm giữa phiên khác nhau; không dự báo giá. Model không đảm bảo đạt mục tiêu. Có thể dùng để phát hiện độ nhạy, không để duyệt production.

Kết quả HQ25, shock base, ngày 730, median vàng (baseline → trial):
| Nhóm | Baseline | Trial | Tỷ lệ burn/mint |
|---|---:|---:|---:|
| casual | 107361932 | 69121932 | 58.35% |
| regular | 123738752 | 38081152 | 83.36% |
| active | 101407322 | 1983322 | 99.52% |
| hoarder | 201896932 | 201896932 | 10.00% |
| optimizer | 79076622 | 2596622 | 99.25% |

Nhóm regular vẫn có 80.980.036 food và 1.483.920 crystal; không đạt ngưỡng HQ25. Hoarder hoàn toàn không đổi đúng opt-out, không được coi là lỗi rồi ép chi. Kết quả active phụ thuộc giả định core/adoption, không phải bằng chứng người chơi sẽ trả giá. Cần thêm mô hình agent/roster thật, progression 2 năm, tỷ trọng cohort, thị trường, test hành vi (A/B có consent/đối chứng), audit các reward và sink theo catalog trước bật. Không có playtest hoặc Unity/Supabase integration ở PR này.

## 7. Acceptance và rollout

- P0: reconcile receipt per resource, duplicate/negative/overflow, no mint via market/raid, paid/free diamond, migration rollback, version pin. P1: audit source/sink, budgets PvE/quest, free recovery, food need, no double charge. P2/P3: verify market fee, CPI/abuse, alliance donations only burn when consumed, tournament no fees/no mint. P4: preview 5 services, opt-in, quote expiry, weekly limit, UTC edge, active effect expiry, idempotency, reserve and protected core, no stat, no extra notifications; tests two concurrent clients, disabled state, rollback entitlement. All runtime cases pending.
- Release gates: 100% conservation checks and no known exploit; no decline in core completion rate vs baseline >5 percentage points, no increase shortfall >5pp, median HQ completion not delayed >10%, D7 retention not worse >3pp (hypotheses; need sample sizes/power and confidence intervals); optional feature can be skipped completely. No CPI targets until market live, no activation if signal insufficient. Security, regional and platform review unchanged. 
