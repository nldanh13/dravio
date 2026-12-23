# Định hướng sản phẩm 2026-12-06

**Trạng thái:** người dùng chốt qua 8 câu trắc nghiệm ngày 2026-12-06. Đây là luật cấp cao nhất: khi một đặc tả nhóm D01–D24 hoặc Cải tiến 2026-12-05 nói khác, tài liệu này thắng. Các hàng truy vết bị ảnh hưởng đã đổi sang "Tùy chỉnh … Định hướng 2026-12-06" trong đặc tả nhóm và [DESIGN_DECISIONS.md](../DESIGN_DECISIONS.md).

| # | Câu hỏi | Chọn | Kết luận |
|---|---|---|---|
| DIR.01 | Chiến đấu chạy thế nào | A | Server tính trọn trận trong một lần gọi; Unity phát lại |
| DIR.02 | Vai trò PvP | B | Giữ luật D14: chỉ cướp phần vượt ngưỡng bảo vệ |
| DIR.03 | Độ dài phiên chơi | A | 5–10 phút, vài lần mỗi ngày |
| DIR.04 | Bản phát hành đầu | A + PvE + Showcase | P0 + P1, PvE đơn giản và chia sẻ ảnh cục bộ sau gate |
| DIR.05 | Thời gian lên nhà chính 25 | C | 6 tháng trở lên |
| DIR.06 | Số nguyên tố mỗi rồng | A | Tối đa 3: 1 chủ đạo, 2 phụ |
| DIR.07 | Kiếm tiền | Cập nhật | Cosmetic-first trước P0; alpha/beta F2P; starter mỹ phẩm sau tutorial là ứng viên soft launch; tiện lợi/tháng/pass gate riêng |
| DIR.08 | Chi phí máy chủ | B | Cho phép Supabase Pro khoảng 25 USD/tháng từ beta |
| DIR.09 | Thợ rảnh cuối game (vòng 2) | Đề xuất | Mỗi cấp công trình 2 bậc; thời gian bậc gắn 8% thời gian nâng nhà chính |
| DIR.10 | Tài nguyên dư cuối game (vòng 2) | Đề xuất | Giá nhà chính từ cấp 11 gắn với thu nhập cửa sổ |
| DIR.11 | Tăng tốc thời gian dài (vòng 2) | Đề xuất | Kim cương chỉ xong ngay khi còn ≤ 48 giờ |
| DIR.12 | PvE hết nội dung (vòng 2) | Đề xuất | Thêm Tháp Thử thách lặp vô hạn, trần thưởng ngày |

---

## DIR.01 — Trận đấu tính trọn trong một lần gọi

**Lý do:** Edge Function của Supabase giới hạn CPU và thời gian cho mỗi lần gọi, không giữ được vòng lặp trận chạy liên tục. Tính trọn trận trong một lần gọi thông thường là mô hình được chọn; không đồng nghĩa một DB transaction.

**Luồng**
1. **Chuẩn bị (trên đảo):** chọn tối đa 5 rồng, xếp 5 vị trí, chọn **chiến thuật** cho từng rồng: ưu tiên mục tiêu (gần nhất / máu thấp nhất / mạnh nhất / bảo vệ đồng đội) và thứ tự ưu tiên kỹ năng đang trang bị. Lưu được tối đa 3 mẫu chiến thuật.
2. **Gửi yêu cầu:** client gửi `battle/resolve` với `request_id`, đội hình, chiến thuật, encounter. Không có lệnh nào trong lúc trận diễn ra.
3. **Server tính (BATTLE_TX_V1):** (A) transaction ngắn kiểm quyền, tạo snapshot bất biến, seed/version, battle_id, reservation rồng và job có lease/fence; COMMIT và nhả DB. (B) mô phỏng thuần trong bộ nhớ Edge Function 10 Hz, tối đa 1.800 bước, không DB I/O/connection/transaction/row lock. (C) transaction ngắn kiểm fence và reservation, ghi kết quả, thưởng/loot, XP, ledger/outbox, nhật ký và receipt, giải phóng đúng reservation nguyên tử; COMMIT rồi trả kết quả. [Hợp đồng chi tiết](../03-Tech/D23-Battle-Transaction-Contract.md).
4. **Phát lại:** Unity phát lại nhật ký ở tốc độ 1×/2×/4× hoặc bỏ qua để xem kết quả ngay. Kết quả đã chốt trước khi phát; tắt app giữa chừng không đổi gì.

**Ngân sách:** mục tiêu dưới 500 ms CPU mỗi trận 5 đấu 5 (đo trong P0); nhật ký sự kiện ≤ 64 KB. Không đạt thì tối ưu CPU/giảm chi tiết nhật ký không đổi kết quả; không tự đổi 10 Hz hoặc logic.

**Hệ quả**
- Bỏ lệnh tay trong trận (di chuyển, chọn mục tiêu, dùng skill, rút lui). Người chơi thắng bằng chuẩn bị: đội hình, chiến thuật, kỹ năng, nguyên tố, gear.
- Mất kết nối: retry cùng `request_id` nhận pending hoặc terminal receipt; nếu worker chết, claim lại đúng snapshot/seed với fence mới. Không reroll, không cộng thưởng hai lần; abort do lỗi hạ tầng không phải thua.
- PvP tấn công (D14) dùng cùng engine: bên thủ là snapshot bố cục và rồng phòng thủ, bên công là đội và chiến thuật.
- Boss liên minh (D16) dùng cùng engine, nhưng P3 phải có hợp đồng settlement/đồng thời riêng trước mở; không dùng trực tiếp settlement PvE.
- Replay (D13.45) có sẵn nhờ nhật ký; xem lại được trong thời hạn lưu báo cáo.

**Kiểm thử:** cùng seed + đội + chiến thuật + version cho cùng kết quả; retry không cộng thưởng hai lần; rồng bận bị từ chối; crash A/B, stale fence, lease expiry, pool checkout trong CPU, race recovery và reset UTC đều phải test; trận dài nhất vẫn dưới ngân sách CPU; phát lại 4× và bỏ qua hiển thị đúng kết quả server.

## DIR.02 — PvP giữ luật cướp phần vượt
Không đổi D13/D14: thắng cướp tối đa 10% phần vượt ngưỡng bảo vệ, 3 trận có loot mỗi ngày, khiên 12/24 giờ, không mất rồng hay công trình. PvP vẫn nằm ngoài bản phát hành đầu (DIR.04).

## DIR.03 — Phiên chơi 5–10 phút
- Mỗi lần mở game phải có việc có ích làm xong trong 5–10 phút: thu hoạch, cho ăn, giao việc, xếp hàng chờ xây/nghiên cứu/ấp.
- Hàng chờ và thời gian chờ thiết kế để người chơi quay lại 2–4 lần mỗi ngày; không có vòng lặp buộc online liên tục.
- Đệm sản xuất 8 giờ (D24.09) giữ nguyên để một lần vắng qua đêm không mất sản lượng.
- Thông báo đẩy vẫn theo D11.49 và D12.24.

## DIR.04 — Bản phát hành đầu chỉ P0 + P1
- Gồm: nền máy chủ (P0), tân thủ, đảo 32→64, nhà/thợ/kho/thu hoạch, sở hữu và sinh học rồng, lai/ấp/tiến hóa, kỹ năng (P1).
- P1 bổ sung [SHOWCASE_V1](../06-UX-UI/SHOWCASE-P1.md): ảnh đảo/thẻ rồng của chính mình, preview cục bộ và native share sheet theo lựa chọn; không public profile/mã truy cập, upload, cross-UID, thưởng chia sẻ; chỉ mở sau region/age/privacy/QA gate.
- P2–P4 (nghiên cứu, bản đồ, PvE, nhiệm vụ, phòng thủ, liên minh, giao thương, skin) để sau, tắt bằng cờ tính năng. Gate phát hành của P4 (playtest, pháp lý, cửa hàng, thiết bị yếu) vẫn áp cho phạm vi P0 + P1.
- **PvE đơn giản trong bản đầu (người dùng chọn 2026-12-06):** vì kỹ năng và nguyên tố chỉ có tác dụng trong chiến đấu (D09.31–35), bản đầu có một chuỗi màn PvE để rồng có chỗ thể hiện sức mạnh.
  - Chuỗi khoảng 15–20 màn quanh đảo, mở từ trên đảo (không cần bản đồ D15), độ khó tăng dần theo cấp nhà chính.
  - Dùng engine một lần gọi của DIR.01: đội tối đa 5 rồng, chiến thuật đặt trước, phát lại hoặc bỏ qua.
  - Thưởng: EXP rồng, tài nguyên cơ bản, sách kỹ năng và mảnh Tinh hoa. Thắng lần đầu có thưởng đầy đủ; đánh lại có trần ngày (D24.17, D13.41).
  - Không cần PvP, nghiên cứu, khai thác bản đồ hay boss liên minh.
  - Mỗi trận dài 30–90 giây thời gian trận để vừa phiên 5–10 phút (DIR.03).
  - Bản đồ, điểm gặp và PvE đầy đủ vẫn ở P2.

## DIR.05 — Nhà chính 25 mất 6 tháng trở lên
- Mục tiêu: người chơi F2P, 2–4 phiên mỗi ngày, không tăng tốc, đạt nhà chính 25 sau **khoảng 180 ngày**.
- Cách đảm bảo: thời gian nâng nhà chính là sàn cứng, tổng khoảng 180 ngày. Bảng thời gian mới trong [NUMBERS_BASELINE §2](../Appendix/NUMBERS_BASELINE.md), sinh từ [baseline.py](../Simulations/Numbers/baseline.py).
- Đầu game giữ nhanh (5–30 phút ở cấp 1–4); giữa game tính bằng ngày; cuối game 2–4 tuần mỗi cấp.
- Thay D24.12 (cũ: tối đa 48 giờ). Nghiên cứu vẫn giữ trần 48 giờ mỗi cấp (D12.18).
- Rủi ro cần simulator: thời gian chờ dài khiến tài nguyên dư nhiều. Cần đủ sink (công trình khác, nghiên cứu, lai) để người chơi không tích trữ vượt ngưỡng bảo vệ quá lớn.

## DIR.06 — Tối đa 3 nguyên tố mỗi rồng
- Mỗi rồng: đúng 1 chủ đạo, tối đa 2 phụ. Giữ 9 loại nguyên tố, không nguyên tố ẩn (D09.08).
- Di truyền: chủ đạo của con lấy từ bố hoặc mẹ (50/50); mỗi nguyên tố phụ của bố mẹ có 35% truyền sang, giữ tối đa 2 phụ; nếu vượt, giữ phụ có affinity cao nhất.
- Đột biến/tiến hóa chỉ thêm phụ khi còn chỗ; khi đã đủ 3, phải thay một phụ (người chơi chọn trong preview).
- Thay D09.05 (cũ: 1 chủ đạo + 5 phụ), D09.21, D09.37 và các chỗ "tối đa 6".

## DIR.07 — Thiết kế kiếm tiền trước P0, kích hoạt sau gate
- Cập nhật theo yêu cầu người dùng 2026-12-06: cosmetic-first, IAP mỹ phẩm xác định trước; thiết kế entitlement/ledger/verify/refund trước P0. Alpha và beta không tiền thật. Soft launch chỉ được mở IAP mỹ phẩm khi có duyệt SKU/giá, pháp lý, billing, bảo vệ tuổi và kiểm thử; hiện tắt.
- Ngoại lệ thiết kế FEASIBILITY_V1: thay cấm IAP tuyệt đối 24h bằng gate hoàn thành tutorial + tài khoản liên kết + đủ tuổi/vùng + opt-in tự mở Shop; starter cố định mỹ phẩm có thể mua trước 24h chỉ sau duyệt riêng. Không popup/đếm ngược/upsell theo khó khăn. Shop GCD1.10 vẫn giữ 24h. Tiện lợi có đường F2P, thẻ tháng và pass là ứng viên nghiên cứu, không tự mở (kể cả sau G2). Không bán slot sở hữu rồng. [FEASIBILITY_V1](FEASIBILITY-V1.md).
- Giữ F2P ≥180 ngày, không bán sức mạnh/paid random/trứng hoặc diamond trả tiền ở đợt IAP đầu. GCD1.10 vẫn tắt; không đổi giá và phase gate. Xem [BUS 1.0](../04-Business-LiveOps/MONETIZATION-SOCIAL-ROADMAP.md).

## DIR.SOC — Xã hội tinh gọn đến hết P2
- P0–P2 giữ thông báo server/Hộp thư, NPC/PvE và bản đồ cá nhân khi P2 mở; P1/P2 có ngoại lệ xuất ảnh cục bộ theo SHOWCASE_V1, không giao tiếp liên UID trong Wings to Light; không chat tự do/tin nhanh giữa UID, bạn bè, nhóm, DM, tranh stock, PvP, liên minh, giao thương hay thăm đảo người khác. P2 node instance theo UID; cần kiểm thử trước mở.
- Giữ thiết kế 08-Chat làm backlog P3+: ưu tiên tương tác cấu trúc trước, chat tự do gate riêng. Không dựng schema/log/Realtime chat trong P0–P2. Giữ yêu cầu lưu chat 24 tháng và dữ liệu vn tại Việt Nam cho phạm vi tương lai khi áp dụng; không bỏ nghĩa vụ pháp lý khác. VN launch cần xác nhận pháp lý riêng. [BUS 1.0](../04-Business-LiveOps/MONETIZATION-SOCIAL-ROADMAP.md).

## DIR.ROSTER — Tách sở hữu khỏi đàn hoạt động
- Trần 4–40 cũ chỉ là active roster (bao gồm rồng đi xa); mọi cá thể có mặt trên đảo vẫn 3D. Tổng sở hữu mở miễn phí theo HQ, ứng viên 12→1.000, khu bảo tồn 2D không sản xuất/sinh học thụ động. Active full không chặn ấp; reserve owned slot, claim vào bảo tồn nếu hết active. Không bắt thả, không bán slot. [ROSTER_V1](../01-Gameplay/D05-Dragon-Roster-Preservation.md) thay phần cap cũ D05/D07/D23/D24/IMP. Chưa runtime/playtest.

## DIR.08 — Supabase Pro từ beta
- Dev và alpha: Supabase miễn phí.
- Từ beta: được phép nâng project Seoul lên **gói Pro (khoảng 25 USD/tháng)**, bật giới hạn chi tiêu (spend cap) để không phát sinh vượt mức. Chi phí ngoài gói Pro vẫn phải duyệt riêng.
- Gate tải (D24) đo trên gói Pro cho beta; PvP/market vẫn tắt nếu gói Pro không đạt.
- Thay D23.01 và các gate "không trả phí" trong D24.

---

# Vòng 2 (2026-12-06): đề xuất thử nghiệm, KHÔNG áp dụng P1

Sinh ra từ nhịp 6 tháng (DIR.05). Kiểm tra bằng [bảng gốc §9](../Appendix/NUMBERS_BASELINE.md).

## DIR.09 — Mỗi cấp công trình gồm 2 bậc
- Từ cấp 2, mỗi cấp công trình được nâng qua **2 bậc**. Bậc đầu cho nửa mức tăng của cấp (sản lượng, ngưỡng bảo vệ, hiệu ứng tính theo `cấp − 0,5`); bậc sau hoàn tất cấp. Giữ D04.10: cấp công trình không vượt cấp nhà chính.
- Giá mỗi bậc = 55% giá cấp cũ (2 bậc ≈ 110% giá một cấp cũ).
- Thời gian mỗi bậc = `max(công thức cũ, 8% thời gian nâng nhà chính ở cấp đó)`. Ví dụ ở nhà chính 20 (cửa sổ 18 ngày): mỗi bậc khoảng 35 giờ.
- Kết quả: hai thợ ngoài thợ nâng nhà chính bận khoảng 70–80% mỗi cửa sổ, mỗi phiên 5–10 phút có bậc mới để xếp hàng (DIR.03).
- UI: thẻ công trình hiện "Cấp 12 · bậc 1/2"; thanh tiến độ cấp chia đôi.
- Kiểm thử: không nâng bậc vượt cấp nhà chính; hủy bậc hoàn 50% đúng bậc đó; chỉ số ở bậc 1/2 bằng công thức `cấp − 0,5`.

## DIR.10 — Giá nhà chính cuối game gắn với thu nhập
- Từ cấp 11, mỗi tài nguyên của giá nâng nhà chính lấy giá trị lớn hơn giữa công thức cũ và `α(n) × thu nhập cả cửa sổ` của tài nguyên đó, với `α(n) = 0,55 × min(1, (n−10)/4)` (tăng dần từ 0 ở cấp 10 lên 0,55 ở cấp 14).
- Mục tiêu: cuối game phần dư trước nghiên cứu khoảng 1× ngưỡng bảo vệ thay vì khoảng 5×; nghiên cứu thời đại IV–V hút phần còn lại. Người chơi giữ tài nguyên chủ yếu trong ngưỡng, giảm rủi ro bị cướp (DIR.02).
- Giữa game (11–17) hơi thiếu vàng/đá: chờ thêm khoảng 1–2 ngày mỗi cấp hoặc bù bằng khai thác, nhiệm vụ, PvE.
- Chi phí mở rộng đảo vẫn dùng công thức cũ, không áp phần tăng này.

## DIR.11 — Kim cương chỉ xong ngay khi còn ≤ 48 giờ
- Giữ bảng giá D04-Detail §3.2 đến 48 giờ (tối đa 340 kim cương mỗi lần). Việc còn hơn 48 giờ không bấm xong ngay được; nút hiện "Xong ngay khi còn 48 giờ".
- Vật phẩm tăng tốc vẫn dùng bất kỳ lúc nào.
- Mục đích: người nạp tiền rút ngắn tối đa khoảng 2 ngày mỗi cấp nhà chính, giữ mục tiêu 6 tháng có ý nghĩa cho mọi người chơi. Mô hình kiếm tiền vẫn quyết định sau (DIR.07).

## DIR.12 — Tháp Thử thách (PvE lặp)
- Mở sau khi hoàn thành chuỗi PvE quanh đảo (DIR.04). Tầng không giới hạn; sức mạnh địch tăng 5% mỗi tầng, cứ 10 tầng thêm một cơ chế mới (khiên, khống chế, kháng nguyên tố).
- Dùng engine một lần gọi (DIR.01); mỗi tầng 30–90 giây thời gian trận.
- Thưởng: lần đầu qua mỗi tầng có thưởng cố định (EXP rồng, tài nguyên, sách kỹ năng, mảnh Tinh hoa). Mỗi ngày nhận thưởng tối đa **5 trận thắng**; đánh thêm vẫn được nhưng không có thưởng. Tầng cao nhất đạt được mở rương tuần.
- Không bảng xếp hạng ở bản đầu; không ảnh hưởng PvP.
- Kiểm thử: không nhận thưởng lần đầu hai lần cho cùng tầng; trần 5 trận/ngày đúng theo giờ máy chủ; retry không cộng thưởng.

## Phân tách cấu hình Consistency 1.3 — quyết định P1 freeze

DIR.09–12 vẫn là giả thuyết cân bằng; chỉ bật trong `experiment_round2`, không bật trong `release_candidate`. Hai bảng HQ/công trình riêng đã được tạo từ công thức D24: `hq_levels_release.json`, `building_levels_release.json` cho release_candidate; catalog cũ cho experiment_round2. Chỉ release_candidate là baseline lập trình/test qua resolver; experiment_round2 là thử nghiệm, không import runtime. P1 freeze giữ DIR09–12 false, không promote. Xem [so sánh](../../GBD-1.0/PROFILE-COMPARISON-1.3.md). Không thay đổi DIR.01–08. [Audit](../../GCD-1.0/CONSISTENCY-1.3.md).
