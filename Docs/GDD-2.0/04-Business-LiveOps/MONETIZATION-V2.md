# Wings to Light — Mô hình kiếm tiền V2 (MONETIZATION_V2)

Ngày 2026-12-08. Đây là **thiết kế ứng viên**, không phải bảng giá chính thức, không có shop, không có thanh toán và không bật gì. Mọi thứ vẫn F2P tới hết beta và chỉ có thể bán sau cổng G2 soft launch ([BUS](MONETIZATION-SOCIAL-ROADMAP.md) §6). Số liệu và cờ nằm ở [monetization-v2.json](../../../GameData/design/monetization-v2.json), kiểm bằng `validate-monetization-v2.mjs`. [CURRENT](../../CURRENT.md) vẫn là nguồn quyền cao nhất.

Trang này gom các đề xuất của người dùng: Sổ Hành Trình 28 ngày, gói Quản Gia Đảo, Gói Đỡ Đầu, hai đòn bẩy (thăm đảo/bình chọn và thông điệp "0 quảng cáo, 0 P2W"), bán theo bộ sưu tập, mỹ phẩm liên minh và Web Shop. Hai quyết định người dùng chốt ngày 2026-12-08:

1. **Giữ tạm dừng** cho Skin Đảo (D18), trang trí đảo (P4), thăm đảo S87 và bình chọn tuần. Chúng được ghi là ứng viên có gate, không viết thêm vào D18 hay S87.
2. **Quản Gia Đảo bỏ tự thu hoạch** và ô mẫu kỹ năng, chỉ giữ phần không ảnh hưởng gameplay.

## 1. Luật không đổi

- Không bán sức mạnh, tài nguyên, kim cương, sách kỹ năng, thức ăn, trứng, rồng, slot gameplay, tăng tốc hay vật phẩm ngẫu nhiên.
- HQ25 F2P vẫn mất ít nhất 180 ngày. Người mua và người không mua làm cùng hành động thì có cùng trạng thái gameplay.
- Không tự gia hạn. Đồ đã nhận sở hữu vĩnh viễn. Chỉ người trưởng thành đủ điều kiện mới mua được. Không đồng hồ đếm ngược giả, không mời mua khi thua trận, đói hay đang chờ.
- Đồ mỹ phẩm giữ nhận diện loài, nguyên tố, hitbox và tín hiệu chiến đấu (FEASIBILITY §4).
- Giá hiển thị lấy từ bảng giá nền tảng theo vùng. Các con số USD ở đây là mức tham khảo. Giá Việt Nam (ví dụ ~99.000đ) đặt theo mẫu giá của Google Play khi có quyết định phát hành VN, hiện VN vẫn bị chặn.

## 2. Sổ Hành Trình 28 ngày — nguồn thu lặp lại chính

| Mục | Thiết kế |
|---|---|
| Thời lượng | 28 ngày, bắt đầu 00:00 UTC thứ Hai, đúng 4 tuần reset |
| Giá tham khảo | 4,99 USD mặc định; 7,99 USD chỉ để nghiên cứu giá |
| Tiến trình | 20 bậc. Mỗi ngày UTC hoàn thành nhiệm vụ ngày được 1 dấu. Đủ 20 trong 28 ngày là xong, nên nghỉ 8 ngày vẫn hoàn thành. Không cày thêm, không mua bậc |
| Mua muộn | Nhận đủ các bậc đã đạt. Hết mùa còn bậc chưa nhận thì tự cấp ở lần đăng nhập sau |
| Nhánh miễn phí | Trình bày lại thưởng tuần đang có (`WEEKLY`, `WEEKLY_MATERIALS`, `WEEKLY_PVE_BOOKS`) thành mốc trên sổ, cùng khóa quyền nhận nên không cấp trùng, cộng 1 món mỹ phẩm miễn phí mỗi mùa. **Không thêm nguồn sách hay thức ăn mới** |
| Nhánh trả phí | Chỉ mỹ phẩm |
| Đồ mùa cũ | Sau 2 mùa quay lại cửa hàng bán lẻ, để không ép mua vì sợ lỡ |

**Nội dung khi còn tạm dừng (dùng cho mùa đầu):** 2 ngoại hình rồng, 1 bộ VFX kỹ năng, 1 trang phục thủ lĩnh, 1 khung ảnh Showcase. Theo giá lẻ tham khảo, gói này đáng 2,4–3,4 lần giá 4,99 USD.

**Nội dung theo đề xuất gốc (sau khi D18 và trang trí được đưa vào phase bán):** 1 Skin Đảo, 1 ngoại hình rồng, 1 VFX kỹ năng, 5 món trang trí. Đáng 2,7–4,6 lần ở 4,99 USD, và 1,7–2,9 lần ở 7,99 USD. Mức "gấp 4 lần" chỉ đúng ở 4,99 USD và khi dùng giá lẻ cao. Chỉ được ghi "tiết kiệm so với mua lẻ" khi các món đó thật sự được bán lẻ ở giá ấy, nếu không thì là giá tham chiếu ảo.

Lưu ý chi phí asset: một Skin Đảo mỗi 28 ngày là khối lượng lớn cho dự án một người. Khi D18 được mở, nên xen kẽ mùa có Skin Đảo và mùa chỉ có rồng/VFX/trang trí.

## 3. Quản Gia Đảo — 30 ngày, 3,99–4,99 USD

Mua một lần cho 30 ngày, không tự gia hạn.

| Đề xuất gốc | Kết luận | Lý do |
|---|---|---|
| Tự thu hoạch khi đệm đầy | **Bỏ** | Đây là bán thêm sản lượng. D11 ghi rõ "không tạo dịch vụ trả phí". Mô phỏng 365 ngày (§8) cho thấy người hay lỡ phiên nhận thêm 11–46% tài nguyên và lên HQ25 sớm 1–17 ngày |
| Tự cho ăn, tự xoay nghỉ theo ngưỡng | **Đã miễn phí** | D06.05 và luân phiên tự động trong D11 (`auto_rotation_min_energy`) là tính năng F2P. Bán lại là lấy mất đường miễn phí |
| Thêm ô mẫu kỹ năng | **Bỏ** | BUS §2 cấm bán slot. API mẫu kỹ năng chưa được duyệt trong P1 (CURRENT §3 D10) |
| Thêm ô lưu bố cục đảo | **Giữ** | Chỉ là sắp xếp hình ảnh. Cần đặc tả tính năng lưu bố cục trước khi bán |

Nội dung giữ lại: linh vật quản gia đi lại trên đảo (chỉ hình ảnh), 2 ô lưu bố cục đảo, và mỗi tuần 1 quà mỹ phẩm lấy từ nhóm đồ không bị tạm dừng.

Nếu sau freeze muốn giảm ma sát cho người đi làm, cách đúng là xem lại đệm sản xuất cho **mọi người** (cần mô phỏng và quyết định riêng), không phải bán nó.

## 4. Gói Đỡ Đầu — 14,99 và 29,99 USD

Mua một lần cho mỗi phiên bản nội dung, bán suốt phiên bản đó, không đếm ngược.

| Gói | Có thể bán khi còn tạm dừng | Chờ mở phase P4/D18 |
|---|---|---|
| Đỡ Đầu 14,99 | 2 ngoại hình rồng, 1 bộ VFX kỹ năng, 1 khung Showcase cao cấp | Tượng "Người Sáng Lập" (trang trí P4) |
| Đỡ Đầu Thượng Hạng 29,99 | Gồm gói 14,99, thêm 2 ngoại hình rồng, 2 bộ VFX | Skin Đảo cao cấp, 2 hiệu ứng thời tiết (mưa sao băng, cực quang) |

Thang giá tham khảo: 0,99 / 1,99 / 2,99 / 3,99 / 4,99 / 7,99 / 9,99 / 14,99 / 29,99 USD. Hai bậc cao chỉ dành cho người trưởng thành đã xác minh, như mọi gói khác.

## 5. Hai đòn bẩy

**Thăm đảo chỉ đọc (S87) và bình chọn Đảo Đẹp hàng tuần:** giữ tạm dừng, là ứng viên P3. Lý do: CURRENT cấm tương tác và cạnh tranh giữa các UID tới hết P2; xem đảo người khác vẫn cần gate pháp lý G4, kiểm duyệt tên rồng và bố cục; bình chọn cần chống phiếu ảo và tài khoản phụ. Không có chat không có nghĩa là không cần kiểm duyệt. Nếu thiếu "khán giả" làm mỹ phẩm bán kém, đo bằng nghiên cứu FEASIBILITY §8 (mock gallery) trước rồi mới trình mở sớm.

**"0 quảng cáo, 0 bán sức mạnh":** nhận làm thông điệp bán hàng chính cho trang Google Play và đầu trang Cửa hàng, sau G2. Thông điệp chỉ đúng khi các cờ trong `positioning` còn giữ: không SDK quảng cáo, không quảng cáo có thưởng, không bán sức mạnh, tài nguyên, kim cương hay vật phẩm ngẫu nhiên. Vì vậy quảng cáo có thưởng bị gỡ khỏi danh sách mô hình ứng viên. Nhãn "Có mua hàng trong ứng dụng" của Google Play vẫn phải bật.

## 6. Bán theo bộ sưu tập hoàn chỉnh

Mỹ phẩm được thiết kế theo bộ chủ đề 4–5 món thay vì món rời. Gom đủ bộ thì mở thưởng hoàn thành, cũng chỉ là mỹ phẩm.

| Nguồn món trong bộ | Số món | Ghi chú |
|---|---|---|
| Miễn phí | ít nhất 2 | Từ vòng sự kiện 28 ngày ([LIVEOPS](LIVEOPS.md), tuần 2 và tuần 4), nhánh miễn phí của Sổ Hành Trình hoặc kênh thành tựu có sẵn |
| Sổ Hành Trình | 1 | Nhánh trả phí |
| Bán lẻ | tối đa 2 | Giá cố định, xem trước miễn phí |

Thưởng hoàn thành dùng được ngay: nhạc nền đảo riêng, huy hiệu trưng bày trên thẻ Showcase. Hiệu ứng thời tiết chờ mở D18.

Luật công bằng để "muốn gom đủ" không thành ép mua:
- Mọi món đều xác định trước, không ngẫu nhiên. Màn hình bộ sưu tập hiện rõ đã có mấy món, món còn thiếu lấy ở đâu và giá bao nhiêu.
- Món cuối không bao giờ chỉ nằm trong một gói đắt hơn. Món của mùa đã qua vẫn mua lẻ được (theo luật §2 "sau 2 mùa quay lại cửa hàng") hoặc nhận lại miễn phí.
- Không đếm ngược ở màn hình bộ sưu tập, không nhắc mua khi người chơi vừa nhận món miễn phí.

Ví dụ bộ khi còn tạm dừng: trang phục thủ lĩnh (miễn phí), khung Showcase (miễn phí), ngoại hình rồng (Sổ Hành Trình), VFX kỹ năng (bán lẻ); đủ bộ mở nhạc nền đảo.

## 7. Ứng viên sau này: mỹ phẩm liên minh và Web Shop

**Mỹ phẩm tập thể cho Liên Minh (P3):** khung cờ hiệu cao cấp, skin sân đấu boss ALB_001 cho cả hội cùng thấy, pháo hoa hoặc khung kỷ niệm khi hạ boss. Chỉ ghi lại ý tưởng, vì Liên Minh đang tạm dừng (PR #94) và là tương tác giữa người chơi. Khi mở P3 cần thiết kế thêm: ai sở hữu món dùng chung, xử lý khi người mua rời hội hoặc được hoàn tiền, không để người không trả tiền bị áp lực đóng góp. Không viết thêm vào D16.

**Web Shop trực tiếp:** bán Sổ Hành Trình và Gói Đỡ Đầu qua trang web, đăng nhập bằng tài khoản đã liên kết (`account.link`), tặng thêm 1 món mỹ phẩm nhỏ cũng có trong app (trang trí đảo còn chờ mở P4). Chỉ làm sau soft launch khi có cộng đồng ổn định, và sau khi duyệt riêng về pháp lý và thanh toán. Dùng chung sổ quyền (entitlement ledger) với IAP, cấp đúng một lần.

Kiểm tra 2026-12-08 ([billing choice program](https://support.google.com/googleplay/android-developer/answer/17161464?hl=en), [Android Developers Blog](https://android-developers.googleblog.com/2026/06/play-expanded-billing.html)): chương trình thanh toán thay thế và liên kết ra web của Google Play mở ở Anh và EEA từ 30/06/2026, Úc và Nhật từ 30/09/2026, Mỹ có chương trình riêng. **Việt Nam chưa có trong danh sách.** Mua qua liên kết ra web vẫn chịu phí dịch vụ của Play (10% cho 1 triệu USD đầu mỗi năm, 20% mức chuẩn với lượt cài mới), chỉ bỏ được phí thanh toán 5%. Vì vậy mức tiết kiệm thực tế khoảng 0–5 điểm phần trăm, không phải 10–12%, chưa trừ phí cổng thanh toán web, thuế và chi phí hỗ trợ hoàn tiền. Trong app vẫn phải cho chọn Google Play Billing. Ở Việt Nam còn cần tổ chức thanh toán được cấp phép.

## 8. Mô phỏng tự thu hoạch

`simulate-steward-convenience-365.mjs` chép mô hình `simulate-budget-365` (bản gốc không đổi), chạy cùng lịch ghé thăm, một bản F2P và một bản tự thu hoạch khi đệm đầy. Đây là stress test ngân sách, không phải dự báo.

| Lịch chơi | HQ25 F2P (ngày) | Có tự thu hoạch | Thêm sản lượng vàng |
|---|---:|---:|---:|
| 2 phiên/ngày đều, active | 196 | 195 | +0,2% |
| 3–4 phiên/ngày đều | 190,7–191 | như F2P | 0% |
| 2 phiên 7h và 21h | 194,9–195,9 | sớm 1 ngày | +0,4% |
| 2 phiên, cứ 3 ngày bỏ 1 phiên sáng | 198,9–201,9 | sớm 1–6 ngày | +11,8–12,3% |
| 1 phiên/ngày lúc 21h | 220,9–221,9 | sớm 16–17 ngày | +46% |

Người chơi đều đặn gần như không được gì, còn người bận rộn (đúng nhóm mà gói nhắm tới) được nhiều tài nguyên hơn rõ rệt. Sàn 180 ngày vẫn giữ, nhưng đây là bán tài nguyên, trái với thông điệp "0 P2W".

## 9. Doanh thu: độ nhạy, không phải dự báo

Giả định 5.000 MAU, phí nền tảng 15%, hoàn tiền 5%, chi phí 1.100 USD/tháng, chưa thuế.

| Kịch bản | Tỷ lệ trả tiền | ARPPU | Gộp | Sau phí/hoàn | Sau chi phí | MAU hòa vốn |
|---|---:|---:|---:|---:|---:|---:|
| Thấp | 1% | 6 | 300 | 242,25 | −857,75 | 22.704 |
| Giữa | 2,5% | 8 | 1.000 | 807,50 | −292,50 | 6.812 |
| Cao | 4% | 10 | 2.000 | 1.615 | +515 | 3.406 |

Mục tiêu 2,5–4% là giả thuyết cần đo ở soft launch, không phải KPI đã đạt. ARPPU 8–10 USD giả định có người mua Sổ Hành Trình đều đặn cộng một phần mua Đỡ Đầu.

## 10. Còn chờ trước khi bán

- Cổng G2 của BUS §6: asset, phase, giá vùng, billing, hoàn tiền, tuổi, pháp lý, test.
- Đặc tả: tiến trình và quyền nhận của Sổ Hành Trình, quyền 30 ngày của Quản Gia (ngày lỡ, hoàn tiền, hết hạn), tính năng lưu bố cục đảo, loại mỹ phẩm VFX kỹ năng mới.
- Thêm luật tiến độ `rewarded_pve_wins_with_family` và `daily_complete` vào `progress_event_rules` trước khi chạy vòng sự kiện ([LIVEOPS](LIVEOPS.md)).
- Quyết định riêng để đưa D18 và trang trí P4 vào phase bán, khi P1 đã có bản chơi được.
- Không đổi catalog kinh tế, `shop_catalog` (vẫn thử nghiệm) hay profile `release_candidate`.
