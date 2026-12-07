# D24 — Cân bằng, roadmap và tiêu chí phát hành

**Đặc tả bottom-up 2026-12-05 | 50 quyết định được ủy quyền.** Giữ 547 quyết định trước đó trên main. Số liệu mới là baseline thử nghiệm D24; chưa triển khai, chưa kiểm thử runtime.

## Luồng, phụ thuộc và ngoại lệ

### Bảng kinh tế khởi điểm (baseline để dựng simulator, chưa đo)
| Tài nguyên | Rate nhà cấp 1 / giờ | Đệm 8h | Ngưỡng bảo vệ cơ sở ở nhà chính 1 |
|---|---:|---:|---:|
| Vàng | 120 | 960 | 1.000 |
| Thức ăn | 180 | 1.440 | 1.000 |
| Gỗ | 100 | 800 | 1.000 |
| Đá | 80 | 640 | 1.000 |
| Tinh thể | 5 (khi mở) | 40 | 100 |
| Kim cương | 0 | — | toàn bộ |
Công thức rate nền cấp L = floor(rate1 × 1,18^(L−1)); riêng mỏ vàng BLD_007 trong release_candidate từ L18 đến L25 dùng floor(1695 × 1,04^(L−17)), giữ Lv1–17. Capacity = floor(rate × buffer_hours) cho các dòng mỏ vàng hiệu chỉnh; không đổi thời gian, giá, số mỏ hay buffer_hours. Tất cả số thực thi lấy từ building_levels alias release. Experiment round2 và các bảng tham chiếu kinh tế lịch sử giữ đường cong cũ, không import vào P1. base protection cấp H = floor(base1 × 1,25^(H−1)); kho thêm floor(base1 × 1,35^(warehouseLv−1)) cho từng loại phù hợp; tech bảo vệ theo stat cap. Số dư có thể vượt. Nhà sản xuất thứ hai đúng D11.25. Chi phí xây/nâng base riêng từng loại, tinh thể mở khi nhà chính 10 (đề xuất). Tân thủ farm miễn phí/tức thời D02 ưu tiên. Bảng giá mẫu công trình Lv1: farm 200 vàng (tân thủ 0); mỏ vàng 100 gỗ + 100 đá; xưởng gỗ 150 vàng; mỏ đá 180 vàng + 50 gỗ; kho cơ bản 200 gỗ + 150 đá; Học viện 400 vàng + 300 gỗ + 200 đá. Công thức tăng trưởng cần chạy mô phỏng ngân sách, không áp chi phí mẫu để khóa tân thủ.

### Mốc giá/thời gian nghiên cứu baseline
| Era | Tổng tài nguyên cơ bản/nút cấp 1 (chia nhóm) | Thời lượng |
|---|---:|---|
| I | 200–1.000 | 1–30 phút |
| II | 1.000–4.000 | 30 phút–2 giờ |
| III | 4.000–15.000 | 2–8 giờ |
| IV | 15.000–60.000 | 8–24 giờ |
| V | 60.000–200.000 | 12–48 giờ |
Công nghệ đầu tiên trong Hành trình đầu tiên miễn phí và tức thời; giá từng cấp/nút khác điều chỉnh theo giá trị; giá cao cấp thêm tinh thể/item khi có nguồn F2P, không bắt kim cương. Khung không bảo đảm khả thi với rate sơ bộ: chạy mô phỏng thu nhập/chi phí toàn hệ thống trước khóa cấu hình. Baseline chiến đấu: công thức D24.33 dùng defense không âm; phần nguyên tố cộng đúng ngân sách, không nhân tất cả nguyên tố. Không coi bảng đối kháng/skill, genome loci, toàn bộ catalog asset là hoàn chỉnh cuối.

### Roadmap thực thi theo phụ thuộc
**Định hướng 2026-12-06 (DIR.04):** bản phát hành đầu gồm P0 + P1, thêm chuỗi PvE đơn giản quanh đảo (DIR.01 engine). Gate phát hành ở P4 (playtest, pháp lý, cửa hàng, thiết bị yếu) vẫn áp cho phạm vi này; P2–P4 tắt bằng cờ và mở sau.

| Mốc | Backlog chính | Gate |
|---|---|---|
| P0 (bản đầu) | Rà repo hiện tại, inventory schema/Unity, version config, UID/session, RLS, idempotency, ledger, scheduler, test harness | 2 UID cách ly, retry không double, offline timestamp đúng |
| P1 (bản đầu) | Tân thủ, 32→64 tile, nhà/thợ/kho/harvest, dragon ownership/bio/LOD, lai/ấp/evo, skills | vòng lõi hoàn chỉnh, không mất tài sản, đo máy thấp |
| P2 | Học viện, catalog nút, route/node/cargo, PvE authoritative, quest/rewards | slot nghiên cứu thứ hai mở bằng tech Kinh tế III, 1 đặt trước/slot, 5 gather, one combat, cap & rollback |
| P3 | Defense layout, raid snapshot, alliance, trade contract, region flags, moderation | security/load/loot/abuse tests, không bật nếu gói Pro không đạt |
| P4 | UI polish, skin/audio pack, balancing simulation, playtest, legal/store review, beta APK thủ công | test gate toàn bộ; Pro khoảng 25 USD/tháng từ beta (DIR.08), chi phí khác phải duyệt |

### Tiêu chí release
- P0/P1 defect = 0 (mất tài sản, double claim, lộ thông tin, crash/core loop fail, exploit); test ownership/transaction/clock/retry/race phải pass.
- Đo tải server 1/10/50/100 user, 5/20 trận, p95 theo D23/BATTLE_TX_V1; kiểm không connection checkout trong CPU, A/B p95 ≤50ms target, stale fence/recovery và double reward; beta đo trên gói Pro; không tuyên bố hạ tầng đủ nếu chưa đo quota, latency, CPU, bandwidth.
- Device thấp/trung/cao: island cap, camera pan, 40 rồng active với LOD + 1.000 owned, page ≤50 và không scene preserved, 5-rồng battle, 30 phút thermal/battery, memory peak, reconnect.
- Playtest F2P: giờ đầu, 1 ngày, 7 ngày và giai đoạn cuối; kiểm tra ngân sách thức ăn, time-to-next, số lần blocked, không bắt trả tiền.
- Monetization và region feature chỉ bật sau review chính sách/pháp lý; không phát sinh chi phí hoặc release tự động.
- Những giá trị số mới là baseline do trợ lý chọn theo ủy quyền. Phải cân chỉnh bằng mô phỏng và playtest, không phải giá trị live đã chứng minh. 

## Truy vết luật gameplay và kỹ thuật
|ID|Chọn|Quyết định|
|---|---|---|
|D24.01|Ủy quyền|Baseline cân bằng là cấu hình thử nghiệm chung, không phải kết quả live; thay đổi theo phiên bản, không định giá cá nhân.|
|D24.02|Tùy chỉnh|Mục tiêu trải nghiệm: phiên 5–10 phút, 2–4 lần mỗi ngày; giờ đầu hiểu đảo/rồng/thu hoạch/xây; không bắt online liên tục. Định hướng 2026-12-06 (DIR.03), thay Ủy quyền.|
|D24.03|Ủy quyền|Nhà chính cap 25, mở rộng 32/40/48/56/64 ở 1/5/10/18/25; không đổi mốc đã chốt.|
|D24.04|Tùy chỉnh ROSTER_V1|Active cap 4/6/10/13/16/20/23/28/31/35/40 tại HQ1/3/5/8/10/13/15/18/20/23/25. Owned cap 12/24/50/80/120/180/250/400/550/750/1000. Mở miễn phí; progression_rules là nguồn owned.|
|D24.05|Tùy chỉnh ROSTER_V1|Giữ cá thể khi cap giảm, honor hatch reservation đã có. Active full vẫn ấp nếu owned còn chỗ, claim preserved; owned full giữ trứng. Không ép thả.|
|D24.06|Ủy quyền|Thợ 2 sẵn, 3 qua quest hoặc nhà chính 4, 4–5 giá 250/750 kim cương baseline; nguồn F2P đủ tích dần.|
|D24.07|Ủy quyền|Thợ bổ sung hiệu suất biên 100/65/45/30/20% so thợ đầu; rồng hỗ trợ cộng theo năng lực có cap 30% baseline.|
|D24.08|P1 freeze|Sản xuất cơ sở theo building_levels alias release; vàng Lv18+ tăng 4%/cấp từ Lv17, các tài nguyên khác giữ nguyên. Rate final = base × (1 + tổng bonus hợp lệ có cap), không nhân lại modifier.|
|D24.09|Ủy quyền|Đệm nhà sản xuất baseline 8 giờ sản lượng cơ sở, tăng theo cấp/tech có cap 24 giờ, đầy thì dừng và không drain worker.|
|D24.10|Ủy quyền|Kho là ngưỡng bảo vệ không trần số dư; base protection theo nhà chính + kho + tech; ví kim cương độc lập.|
|D24.11|P1 freeze|Một cấp một bậc; giá/thời gian theo building_levels alias release. DIR09 (2 bậc, 55%/bậc, 8% HQ window) chỉ experiment_round2, OFF.|
|D24.12|Tùy chỉnh|Nâng nhà chính theo bảng checkpoint: 5–30 phút ở cấp 1–4, tính bằng ngày ở giữa, 2–4 tuần mỗi cấp cuối; tổng khoảng 180 ngày đến cấp 25; không buộc nghiên cứu/rồng. Định hướng 2026-12-06 (DIR.05), thay Ủy quyền.|
|D24.13|Ủy quyền|Chi phí nghiên cứu theo nhóm D12, khung giá theo bảng thời đại, cấp đích nhân 1,5 cho mỗi cấp tăng, node value factor cấu hình; cân chỉnh để không ép grind.|
|D24.14|Ủy quyền|Thời gian nghiên cứu gốc ≤48h D12.18; giảm thời đại cũ 50%, Học viện 2%/cấp sau Lv1 tối đa 30%, sự kiện 20%, tổng giảm cơ sở cap 70% trước trợ giúp/tăng tốc; S thường 3 cấp +5% mỗi cấp, U 1 cấp.|
|D24.15|Ủy quyền|Tổng bonus nghiên cứu theo một stat baseline +30%, tổng production/work modifier từ mọi nguồn +100%; không đếm trùng.|
|D24.16|Ủy quyền|Nguồn tài nguyên cân theo 1 ngày chơi thường, sink xây/tech/lai; không mint qua market/PvP; khi shop mở, tinh thể bán tối đa 10% ngân sách kiếm/ngày theo thời đại, vật phẩm nghiên cứu đặc biệt 1/ngày/loại, không vượt cap riêng (D12.41).|
|D24.17|Ủy quyền|Tài nguyên thưởng quest lần đầu đủ cho bước kế, thưởng lặp có ngân sách ngày/tuần theo thời đại, không tự cấp vô hạn.|
|D24.18|Ủy quyền|Biological no/energy/health 0–100; baseline đói dưới 25, mệt dưới 20, sức khỏe thấp dưới 40; không chết.|
|D24.19|Ủy quyền|No giảm 1 điểm/giờ nghỉ, 2–4 khi làm việc tùy loài/tuổi, auto feed khi dưới 25 đến 75 nếu đủ quyền/tài nguyên.|
|D24.20|Ủy quyền|Năng lượng làm việc baseline 5–12 điểm/giờ, nghỉ hồi 15 điểm/giờ; health hồi khi đủ no/nghỉ; không cộng trực tiếp combat HP.|
|D24.21|Ủy quyền|Một điểm no cần thức ăn theo tuổi/loài, baseline non 1, thiếu niên 2, trưởng thành 3; cân với farm trước release.|
|D24.22|Ủy quyền|Rồng trưởng thành baseline non→thiếu niên 2 giờ, thiếu niên→adult 12 giờ, biến thiên gen/loài có cap; trứng riêng D07.|
|D24.23|Ủy quyền|XP rồng target cấp L→L+1 = floor(100×L^1,35) baseline, trần loài/tiềm năng cấu hình; không XP cho hành vi visual.|
|D24.24|Ủy quyền|Cấp thủ lĩnh target floor(200×L^1,25), cap baseline 50, EXP chỉ quest/achievement, không tăng sức mạnh.|
|D24.25|Ủy quyền|Sinh sản hợp lệ 100% một trứng; cấm bố mẹ/con, anh chị em và tổ tiên chung trong 2 thế hệ gần, không bệnh/dị tật.|
|D24.26|Ủy quyền|Lai/ấp baseline 30 phút–24 giờ theo tier, cooldown bố mẹ 6–24 giờ; tân thủ 7 giây riêng; không trừ phí nếu chưa start.|
|D24.27|Ủy quyền|Tiến hóa thường 100%, đặc biệt baseline xác suất ≥40% và pity hữu hạn; preview rõ, không tăng tốc D08.31.|
|D24.28|Ủy quyền|Lượt tiến hóa nền theo loài/tiềm năng baseline 3, mở rộng +3, shop +1 max/cá thể; 10 mảnh→1 Tinh hoa, nguồn F2P IMP.|
|D24.29|Ủy quyền|Kỹ năng Lv1–5: sách 1/2/3/5, nền 100/80/60/40%, tối đa fail 0/1/2/3 trước lần chắc chắn; pot modifier có cap.|
|D24.30|Ủy quyền|Sách F2P 1/ngày (3 nhiệm vụ), 5/tuần, PvE giới hạn và achievement; shop tối đa 3/ngày, giá 20/40/60 kim cương baseline.|
|D24.31|Ủy quyền|Gear +1–5 chắc chắn, +6–10 baseline 90/80/70/60/50%, fail tối đa 1/1/2/2/3 trước chắc chắn; không hỏng gear.|
|D24.32|Ủy quyền|Skill cap cooldown tối thiểu 30% thời gian gốc và 1 giây, crit chance ≤35%, crit multiplier ≤1,75 baseline.|
|D24.33|Ủy quyền|Sát thương trung tính = max(1, round(ATK×skill_coef×100/(100+DEF))) trước crit; phần nguyên tố xử lý riêng có cap.|
|D24.34|Ủy quyền|Khắc chế nguyên tố chỉ phần thực phát sinh, hệ số baseline 0,8–1,2, kháng hiệu lực 0–60%, xuyên không vượt kháng.|
|D24.35|Ủy quyền|Hiệu ứng khiên cap 25% max HP, hard CC liên tục tối đa 3 giây trong cửa sổ 10 giây baseline; trần hiệu ứng D09/D10.|
|D24.36|Ủy quyền|Một đoàn chiến đấu 5 rồng, gather 5 đoàn tối đa, 3 rồng/đoàn baseline; tốc độ route theo map, không nguyên tố.|
|D24.37|Ủy quyền|Cargo = sum tải cá thể hợp lệ × (1 + bonus có cap), gather dừng min(cargo,stock,energy,time); không tự mở chuyến mới.|
|D24.38|Ủy quyền|PvP cap 10% phần vượt, 3 raid có loot/ngày, 24h không lặp đối thủ, khiên 12/24h; thử abuse trước mở.|
|D24.39|Ủy quyền|Công trình phòng thủ baseline tháp canh từ nhà chính 5, hộ vệ từ 10 + tech III, hỗ trợ từ 18 + tech IV; mỗi loại 1–2 tùy mốc/đất.|
|D24.40|Ủy quyền|Liên minh 30 thành viên, 5 help/job, 20/ngày, tổng giảm ≤10%; không bắt buộc alliance để chơi lõi.|
|D24.41|Ủy quyền|Market phí 5%, listing 24h, max 5 active/10 giao dịch ngày; price bounds và cap value theo test chống vòng.|
|D24.42|Tùy chỉnh|Kim cương F2P từ liên kết 100 và mốc một lần, quest tuần baseline 20; cosmetic-first trước P0, alpha/beta F2P; soft launch IAP chỉ sau duyệt riêng; không bán sức mạnh độc quyền. Định hướng 2026-12-06 (DIR.07), thay Ủy quyền.|
|D24.43|Ủy quyền|Thả rồng giữ luật IMP: hoàn nhỏ hơn chi phí lai, gear trả về, không hoàn Tinh hoa/kim cương; cap 20 lần có thưởng/ngày.|
|D24.44|Ủy quyền|Đo sink/source tổng, phân vị balance, tỷ lệ overflow, thời gian chờ, skill/pity, PvP mismatch, churn theo cohort aggregate; không cá nhân hóa giá.|
|D24.45|Ủy quyền|Mục tiêu Android thấp 30 FPS p95 frame ≤33,3ms, RAM process baseline ≤700MB và crash-free ≥99% trong mẫu test; điều chỉnh dựa máy thật.|
|D24.46|Tùy chỉnh|Bản phát hành đầu gồm P0 nền + P1 đảo/rồng + chuỗi PvE đơn giản; P2 tech/map/PvE, P3 xã hội/PvP, P4 mở rộng theo sau, tắt bằng cờ; gate phát hành P4 áp cho phạm vi đầu; không làm song song phá kiến trúc. Định hướng 2026-12-06 (DIR.04), thay Ủy quyền.|
|D24.47|Ủy quyền|Mỗi tính năng có unit/integration/e2e, tài sản không mất, offline timestamp, security, UI low device và rollback; test fixture định lượng.|
|D24.48|Ủy quyền|Không phát hành beta/PvP/market nếu fail security, economy, performance hoặc chính sách vùng; fail gate giữ module tắt.|
|D24.49|Ủy quyền|Điều chỉnh số liệu sau playtest, giữ quyền sở hữu/job active; dùng changelog và version, không âm thầm nerf tài khoản riêng.|
|D24.50|Ủy quyền|Hoàn thành phạm vi quyết định GDD không đồng nghĩa Unity đã code/test; danh mục nội dung chi tiết, art/audio và balance live tiếp tục qua backlog.|

## Gate khả thi thương mại
[FEASIBILITY_V1](../00-Product/FEASIBILITY-V1.md) phân tầng KPI, UA và hard gates; không thay sàn HQ25 ≥180 ngày, giá, reward, simulator hay release flags. Paid convenience/tháng/pass phải qua simulator paired 365 ngày, gate độc lập và duyệt mới.
