# Wings to Light — IAP sớm, xã hội tinh gọn (BUS 1.0)

Ngày 2026-12-06. Định hướng thiết kế được cập nhật theo yêu cầu người dùng: quyết định mô hình trước P0, không bán tiền thật trong alpha/beta; P0–P2 không chat tự do hay tương tác liên UID trong Wings to Light; P1/P2 được thiết kế xuất ảnh cục bộ theo SHOWCASE_V1 sau gate. **Chưa phê duyệt giá, SKU, mở thị trường, production hoặc thanh toán.** [CURRENT](../../CURRENT.md) là authority phạm vi; [DIR](../00-Product/DIR-2026-12-06-Direction.md) chỉ truy vết. Không dùng lịch sử ghi đè freeze. Không đổi catalog kinh tế, sàn HQ, GCD1.6–1.10 hay profile release_candidate.

## 1. Quyết định phạm vi

| Giai đoạn | Kiếm tiền | Xã hội |
|---|---|---|
| Trước P0 | Chọn cosmetic-first; lập hợp đồng entitlement/ledger và mô hình kinh tế | Thiết kế thông báo NPC/hệ thống một chiều, không UGC |
| P0 | Thiết kế dữ liệu, mock provider, test idempotency, audit; không SDK thanh toán live | Không chat tables, Realtime chat, bạn bè, nhóm hoặc kho archive chat |
| P1/alpha | F2P; sandbox riêng, không tiền thật; UI bán hàng ẩn | Hộp thư/thông báo do server tạo, PvE/NPC; chia sẻ ảnh cục bộ sau gate, không chat người chơi |
| Beta | Đo F2P, khảo sát nhu cầu mỹ phẩm, sandbox; không IAP live | Như P1 |
| Soft launch | Ứng viên IAP mỹ phẩm một lần, chỉ sau gate và quyết định mở riêng | Như P1; không tự mở P3 |
| P2 | Mở rộng gameplay PvE, nghiên cứu, bản đồ NPC/cá nhân; IAP đã duyệt nếu có | Không chat tự do, bạn bè/nhóm/DM, PvP, chợ, liên minh, đảo người thật, bảng xếp hạng tương tác hoặc tranh stock giữa UID |
| P3 | Cân nhắc mở thêm SKU sau đo | Từng module độc lập: ưu tiên tương tác cấu trúc, chưa chat tự do |
| P3+ | Không cam kết doanh thu | Chat tự do là dự án riêng, chỉ khi có ngân sách, pháp lý, người kiểm duyệt, security và load gate |

Mọi tính năng tương tác trực tiếp hoặc gián tiếp (kể cả chỉ đọc hồ sơ, chung stock, giao dịch, feed hoạt động) vẫn cần đánh giá pháp lý riêng. P2 dùng node instance theo UID; bảng POI/tuyến và regen giữ nguyên, không dùng lock tranh tài nguyên giữa người chơi; đồng thời nội bộ một UID vẫn nguyên tử, tránh nhân đôi. Đây là thay phạm vi phát hành theo hướng an toàn, không xóa thiết kế tương lai. Dữ liệu world/mission vẫn tắt; khi triển khai P2 cần đặc tả migration/instance test riêng. Không mở P2 bởi PR này.

## 2. Mô hình thương mại ưu tiên

Mỹ phẩm xác định trước, không loot box, không tự gia hạn. Mô hình ứng viên hiện hành là [MONETIZATION_V2](MONETIZATION-V2.md): Sổ Hành Trình 28 ngày (nhánh trả phí chỉ mỹ phẩm), Quản Gia Đảo 30 ngày (chỉ hình ảnh và ô lưu bố cục, không tự thu hoạch), Gói Đỡ Đầu 14,99/29,99 và thông điệp "0 quảng cáo, 0 bán sức mạnh"; mọi cờ tắt. Solo P0–P2 không có khán giả trong game là rủi ro thương mại thực sự, chưa có bằng chứng định lượng riêng Wings to Light. Ưu tiên giá trị sử dụng cá nhân lặp lại: ngoại hình rồng nhìn thấy khi chăm sóc/di chuyển, trang trí đảo nhìn thấy trong phiên chơi, thủ lĩnh và lưu ảnh cục bộ nếu SHOWCASE_V1 qua gate. Không thiết kế sản phẩm chỉ có giá trị khi khoe rank. Tài sản mỹ phẩm sở hữu vĩnh viễn, xem thử miễn phí, không biến mất khi hết mùa; giữ nhận diện loài/nguyên tố, hitbox và thông số gameplay. Không tăng số asset trước khi kiểm chứng. Đối chiếu lựa chọn solo với mock SHOWCASE local và mock P3 gallery trong nghiên cứu ngoài game theo FEASIBILITY §8; mock không nhận dữ liệu UID hoặc triển khai xã hội. Nếu solo không đạt, giảm chi phí/nội dung mỹ phẩm hoặc hoãn commerce; nếu bằng chứng cho thấy gallery là yếu tố quyết định, trình quyết định riêng để ưu tiên P3 read-only sau gate pháp lý/tuổi/privacy/report/block/RLS/moderation/load. Không tự mở thăm đảo, public profile, bảng xếp hạng hay tương tác liên UID P0–P2. Vật phẩm trả tiền không cộng stat, XP, sản lượng, cap, nguyên tố, gen, độ hiếm, giá trị salvage, khả năng chiến đấu hay slot. Không bán vật phẩm có thể giao dịch, tặng, đổi tài nguyên hoặc rút tiền. Không bán trứng/rồng/kỹ năng/sách/extension/thợ/tăng tốc bằng tiền thật ở soft launch đầu. Giữ mọi đường kiếm F2P hiện có; kim cương miễn phí vẫn tiêu theo luật baseline. Không tạo tiền tệ mới hoặc tỷ giá tiền thật → tài nguyên.

| SKU ứng viên (ID thiết kế, chưa catalog thật) | Quyền nhận | Giá tham khảo USD | Trạng thái |
|---|---|---:|---|
| COS_DECOR_STARTER | Bộ trang trí cố định 3 món, không stat | 1.99 | Tắt |
| COS_LEADER_STYLE | 1 trang phục cố định | 2.99 | Tắt |
| COS_ISLAND_THEME | 1 skin đảo cố định | 4.99 | Tắt |
| COS_DRAGON_STYLE | 1 ngoại hình cố định cho loài tương thích, không đổi hình thái/gen | 4.99 | Tắt |
| COS_SUPPORTER_BUNDLE | Bộ mỹ phẩm cố định, không đặc quyền gameplay | 9.99 | Tắt |
| PASS_JOURNEY_28D | Sổ Hành Trình, nhánh trả phí chỉ mỹ phẩm | 4.99 | Tắt |
| STEWARD_30D | Quản Gia Đảo 30 ngày, không tự gia hạn | 3.99 | Tắt |
| SUPPORTER_14 / SUPPORTER_29 | Gói Đỡ Đầu theo phiên bản | 14.99 / 29.99 | Tắt |

Ví dụ 9 SKU để xác định contract (4 dòng cuối theo [V2](MONETIZATION-V2.md)), **không phải giá chính thức, asset đã có hoặc lời hứa bán**. Giá hiển thị và tiền tệ lấy từ nền tảng, không tự quy đổi. Không tự đưa các SKU này vào shop_catalog GCD1.10 (đang tắt). Mỗi loại cần asset, quyền sở hữu, preview, khả năng trang bị, đường F2P tương ứng nếu dùng kim cương, gate phase hợp lệ; skin P4 không được mở sớm chỉ vì bán. Nếu không có cosmetic P1 hợp lệ, hoãn IAP đến khi có; không đổi phase của SKU cũ. Bán tiền thật trực tiếp entitlement cosmetic không mint diamond.

Không hiện lời mời mua trong tutorial, cho guest chưa liên kết hay khi chưa xác định đủ quyền; trước 24h chỉ ứng viên starter mỹ phẩm cố định do người chơi tự mở, sau gate riêng FEASIBILITY_V1; mọi gói khác giữ 24h; không upsell theo thất bại, đói, mất tài sản, thời gian chờ, tuổi hay chi tiêu. Không auto renew, quảng cáo bắt buộc hoặc paid random. Đề xuất chỉ cho người trưởng thành đã xác minh đủ điều kiện trong đợt IAP đầu; tài khoản dưới 18/không rõ tuổi không mua, không nhắc mua. Cơ chế tuổi hợp pháp, không thu thêm PII tùy tiện. Không bán khi region hoặc điều khoản nền tảng chưa duyệt.

## 3. Kim cương, ledger và IAP: thiết kế trước P0

Giữ một số dư hiển thị, hai bucket nội bộ free/paid, integer không âm; paid bucket luôn 0 trong baseline. Đề xuất nếu sau này bán diamond: tiêu free trước paid, ghi provenance từng debit/credit/refund, không đổi tổng khi migration. Diamond paid sale, tháng, pass, convenience đều là gate độc lập và phải có quyết định mới; không mở chỉ vì cosmetic IAP đạt gate. Không cộng gói thời gian/đổi tỷ lệ FX.

Hợp đồng logic (không phải schema đã triển khai): payment_orders(provider, token_hash_unique, uid, product_id, offer_version, currency, amount_minor, state, provider_verified_at); purchase_entitlements(uid, product_id, grant_id, status, origin_order_id); wallet_ledger(uid, currency_id, bucket, amount_delta, reason, request_id, config_version, origin_order_id); billing_inbox(event_id_unique, provider, event_type, processed_at); outbox(event_id_unique, kind, state, retry_at). Token gốc cần thiết cho verify/reconciliation được mã hóa, chỉ server có quyền, không log/analytics. Không lưu thẻ ngân hàng. Schema thực cần review D23/RLS, retention và accounting.

Luồng: catalog được duyệt → người chơi xác nhận giá nền tảng → provider checkout → backend nhận token → verify trực tiếp provider, package/product/UID/state/eligibility → nếu PURCHASED hợp lệ thì grant quyền đúng một lần và ghi receipt/outbox nguyên tử → acknowledge sau grant qua backend, retry idempotent → reconciliation refund/revoke. PENDING không grant. Không tin giá/state client. Unique token chống replay UID khác; kiểm binding obfuscated account; không dựa một mình request_id. Không giữ lock DB khi gọi mạng. Pending/retry/crash sau grant trước acknowledge không cấp lại. Khi không thể grant hợp lệ, hoàn/hủy theo chính sách provider, không chờ hết hạn một cách chủ động. Tắt shop chỉ chặn mua mới, không chặn receipt/refund/reconciliation giao dịch đã bắt đầu.

Refund cosmetic: thu hồi đúng entitlement nguồn đơn bị hoàn, nếu người chơi có nguồn sở hữu hợp lệ khác thì giữ; nếu đang equip thì về cosmetic mặc định. Không xóa rồng, đồ gameplay hoặc phá island. Không trừ diamond free do cosmetic refund. Khi tương lai bán paid diamond, phần chưa tiêu thu hồi đúng bucket, phần đã tiêu ghi debt riêng, chặn mua/chi paid tiếp nếu cần đối soát; không số dư free âm hoặc khóa vòng F2P; không áp quy tắc này cho game hiện tại. Đối soát, support và kháng nghị cần gate trước launch.

## 4. Kinh tế và doanh thu: chưa cân bằng production

Mục tiêu HQ25 F2P ≥180 ngày, 2–4 phiên/ngày, 5–10 phút/phiên, không tăng tốc. Sàn HQ và cap hàng chờ giữ nguyên. Cosmetic IAP không được đổi nguồn/sink gold/food/wood/stone/crystal/diamond hoặc tốc độ HQ. Test paired seed: F2P và cosmetic buyer cùng hành động phải có trạng thái gameplay giống nhau (bỏ trường cosmetic/payment), ngày HQ25 và reward giống nhau; không chi tiền để mở trứng, gen hoặc tránh đói.

Trước bất kỳ IAP tăng tốc/kim cương: simulator 365 ngày gồm mọi nguồn/sink và jobs, 2/3/4 phiên, active/casual, F2P vs payer, worst-case, kiểm cap, inventory/reward, tiến trình skill/gear/evolution, sink ratios và stock days; giá mỗi field một phiên bản, không overlay 1.8/1.9. Báo phân vị HQ25, time-to-power, sách/extension, tích lũy, deadlock, retention. Không tuyên bố hoàn thành mô phỏng khi chưa chạy. Phương án paid diamond giữ blocked đến khi có giới hạn tiến trình và chênh lệch được người dùng duyệt.

Kinh tế kinh doanh: doanh thu gộp tháng = MAU × tỷ lệ mua tháng × ARPPU tháng. Dòng đóng góp ước tính = gộp × (1 − tỷ lệ refund) × (1 − phí nền tảng giả định) − server/support/ops − marketing − thuế/chi phí khác. Không đồng nhất doanh thu với tiền về. Ví dụ nhạy cảm, USD/tháng, giả định 5,000 MAU, phí 15% *chỉ là giả định*, refund 5%, chưa thuế; giá và phí thực lấy báo cáo nền tảng từng vùng/chương trình. Không phải forecast.

| Kịch bản | Tỷ lệ mua | ARPPU | Gộp | Sau refund/phí giả định |
|---|---:|---:|---:|---:|
| Thấp | 1% | 5 | 250 | 201.88 |
| Trung bình | 2% | 10 | 1,000 | 807.50 |
| Cao | 4% | 15 | 3,000 | 2,422.50 |

Với marketing 1,000 USD/tháng và ops giả định 100 USD/tháng, cần gộp ≈1,362.23 USD/tháng (chưa thuế; 1,100/0.8075). Ở 2% × 10 USD cần ≥6,812 MAU theo giả định. Không coi 25 USD Pro là tổng chi phí; còn egress, DB, backup, observability, storage, support, thuế, asset và marketing. Soft launch ngân sách cũ 1,000–5,000 USD/nước là đề xuất tổng campaign, không phải chi tháng bắt buộc. Đo net LTV D30/D90/D180 theo cohort, CAC thực, payback, refund, retention, chi phí hỗ trợ; không tăng marketing nếu dữ liệu chưa chứng minh hiệu quả. Không cấp ngân sách hay tự chạy quảng cáo.

## 5. Xã hội tối giản và dữ liệu

P0–P2 giữ Hộp thư, thông báo cá nhân, thông báo vận hành dạng template server, NPC, PvE cá nhân; P1/P2 thêm xuất ảnh đảo/thẻ rồng của chính UID theo [SHOWCASE_V1](../06-UX-UI/SHOWCASE-P1.md), không upload hay tương tác liên UID trong game. Không hộp nhập chat, không gửi tin nhanh người → người, không DM/nhóm/friend list/rooms, không thẻ tuyển, không push chat, không feed do người chơi tạo. Không tạo schema lưu nội dung chat hay Realtime subscription/archive jobs trước gate. Tên rồng/thủ lĩnh tự nhập vẫn cần an toàn/kiểm duyệt ở nơi hiển thị; không công khai liên UID trước gate. Hỗ trợ qua kênh hỗ trợ riêng theo privacy, không phải chat game. Hệ thống thông báo không tự gửi lời chào bán hàng.

P3 ứng viên A: liên minh/tác vụ cấu trúc, yêu cầu hỗ trợ template/ID, chỉ mở theo quyền; báo cáo/chặn, chống spam, không tự do. Cả PvP, giao thương, đảo người khác, bảng xếp hạng liên UID đều gate riêng. P3+ ứng viên B: chat liên minh giới hạn, sau đó DM/nhóm và cuối cùng thế giới, nếu có nguồn lực. Không hứa bật một kênh nào; 6 kênh và 23 wireframe, 54 endpoint placeholder giữ ở backlog; không xóa lịch sử thiết kế hay làm yếu age/region controls.

Lưu chat 24 tháng và dữ liệu vn tại Việt Nam là quyết định thiết kế có điều kiện **khi chat được triển khai**, không phải kết luận mọi tin bắt buộc phải lưu 24 tháng theo luật. Khi không có chat thì không sinh log chat; không tạo kho rỗng để chạy P0/P1/P2. Không xóa trước hạn dữ liệu đã tồn tại hoặc legal hold; quy định lưu trữ gameplay, định danh, ledger và sự cố vẫn áp theo nghĩa vụ riêng. Đánh giá lại retention cho mỗi loại dữ liệu, căn cứ pháp lý, nơi đặt, DSR, backup, delete, legal hold; người dùng đã chốt 24 tháng thì giữ yêu cầu cho thiết kế tương lai tới khi có quyết định thay đổi. Không coi hồ sơ global là cách né nghĩa vụ Việt Nam.

## 6. Gate phát hành và test

- G0 P0: contract ledger + provider mock, RLS/2 UID, unique token, atomic grant, refund, versioning; không credentials live, không endpoint public chưa duyệt.
- G1 P1/beta: F2P paired equivalence, test sandbox, restore/retry/pending/refund, font/LQA, support; không mua live.
- G2 soft launch IAP: sản phẩm/asset/giá/phase, khu vực pháp lý, payment provider, tax/refund, chính sách tuổi, billing verification, fraud/support, kill switch và đối soát, đầy đủ test và duyệt người dùng. Nếu không đạt, vẫn F2P.
- G3 P2: thử 2 UID không thấy nhau, không tranh stock hoặc gửi tin/đoàn tới người khác; direct endpoint/deeplink từ chối; không side effect. Không khẳng định G2 pháp lý chỉ vì không chat.
- G4 P3 structured: luật sư xác nhận phân loại/giấy phép, phân vùng, report/block, spam, RLS/2 UID, tải/backup, nhân sự và ngân sách.
- G5 chat tự do: có người chịu trách nhiệm kiểm duyệt thực tế, lịch trực và xử lý khẩn, quy trình báo cáo/kháng nghị, trẻ em, dữ liệu/retention/địa điểm, kiểm toán, load/cost, disable switch; nếu thiếu người hoặc ngân sách, không mở. AI không thay thế nghĩa vụ giám sát của đơn vị vận hành.

Test tối thiểu: 1) mua pending không grant; 2) token lặp cùng UID; 3) token chéo UID; 4) crash sau grant; 5) duplicate webhook; 6) refund cosmetic đang equip; 7) refund quyền có nguồn khác; 8) tắt IAP giữa giao dịch; 9) age/region/tutorial/linked guard, 24h mặc định và ngoại lệ starter chỉ sau duyệt; 10) F2P không đổi nguồn/sink; 11) P0–P2 chat endpoint denied; 12) P2 no cross-UID stock/visit; 13) notice server-only; 14) report không lộ PII; 15) backlog P3 không tự bật. Các ca chưa chạy runtime.

## 7. Pháp lý và nguồn kiểm tra (2026-12-06)

[NĐ 147/2024/NĐ-CP](https://vanban.chinhphu.vn/?classid=1&docid=211654&pageid=27160&typegroupid=4), [NĐ 116/2026/NĐ-CP](https://vanban.chinhphu.vn/?docid=217549&pageid=27160), [QĐ 2883/QĐ-BVHTTDL 2026](https://thuvienphapluat.vn/van-ban/cong-nghe-thong-tin/quyet-dinh-2883-qd-bvhttdl-2026-cong-bo-thu-tuc-hanh-chinh-thong-tin-dien-tu-va-chuyen-doi-so-732712.aspx): kiểm văn bản hợp nhất và thủ tục đang áp dụng trước phát hành. G1/G2 phụ thuộc cách tương tác, không chỉ tên module chat. Không có chat không miễn giấy phép, xác thực tuổi/định danh, bảo vệ dữ liệu, giao dịch hoặc lưu trữ theo quy định áp dụng. Chưa có ý kiến luật sư, không kết luận đủ điều kiện phát hành VN. Mọi VN rollout giữ blocked đến khi xác nhận. [Google Play billing security](https://developer.android.com/google/play/billing/security), [one-time lifecycle](https://developer.android.com/google/play/billing/lifecycle/one-time), [service fees](https://support.google.com/googleplay/android-developer/answer/112622), [lower service fees](https://support.google.com/googleplay/android-developer/answer/16954621): phí thực tế thay đổi theo chương trình/thị trường; xác minh server, grant/acknowledge và xử lý refund. Không cam kết mức phí 15% cho tài khoản.


## 8. SHOWCASE_V1 — phạm vi P1/P2

Ngoại lệ cục bộ: ảnh tĩnh whitelist, preview và chia sẻ bằng hệ điều hành do người dùng xác nhận; không data API, bucket, public code, social graph, feed, chat hoặc reward. Gate tuổi/region/privacy/device và legal trước bật. Không đổi mô hình IAP, P2 solo hay P3 structured; read-only visit vẫn ứng viên P3 riêng. Không khẳng định xuất ảnh làm tăng retention hay miễn nghĩa vụ pháp lý.

## 9. FEASIBILITY_V1 — đa dạng hóa có kiểm soát
[FEASIBILITY_V1](../00-Product/FEASIBILITY-V1.md) cập nhật chính sách hiển thị IAP ứng viên, gate thương mại và UA. §2 vẫn cosmetic-first, SKU hiện có vẫn tắt; Sổ Hành Trình, Quản Gia Đảo và Gói Đỡ Đầu theo [V2](MONETIZATION-V2.md) cần đặc tả quyền nhận và duyệt riêng trong G2; thẻ tháng kim cương và tiện ích tác động kinh tế không dùng. Không sửa phạm vi xã hội hay luật F2P. Không auto renew trong đợt đầu.
