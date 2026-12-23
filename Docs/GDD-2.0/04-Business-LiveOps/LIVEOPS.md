# LiveOps — vận hành nội dung sau ra mắt

**Trạng thái:** đề xuất, cần duyệt. Dựa trên D20 (mùa PvP 28 ngày, sự kiện theo thời hạn, sự kiện cuối tuần đầu tháng giảm 20% thời gian), DIR.12 (Tháp Thử thách) và cờ tính năng D23. Lên nhà chính 25 mất khoảng 180 ngày (DIR.05), nên phải có nội dung mới đều đặn để người chơi giữa game không thấy trống.

## Vòng sự kiện tự động 28 ngày (LIVEOPS_28D_V1)

**Phạm vi:** ứng viên P4, mọi cờ tắt, chưa có runtime. Người dùng gỡ tạm dừng hẹp ngày 2026-12-08 chỉ cho phần này: 4 mẫu sự kiện, lễ hội mùa, ngày lễ theo lịch và chào mừng trở lại, chỉ thưởng mỹ phẩm. Dữ liệu ở [liveops-28d-v1.json](../../../GameData/design/liveops-28d-v1.json), kiểm bằng `validate-liveops-28d-v1.mjs`. Phần còn lại của LiveOps (sự kiện lớn, sự kiện thủ công) vẫn tạm dừng.

Bốn mẫu cố định xoay vòng tự động, khớp tuyệt đối với [Sổ Hành Trình 28 ngày](MONETIZATION-V2.md) §2: bắt đầu 00:00 UTC thứ Hai, mỗi tuần một mẫu, không cần người vận hành bấm tay.

| Tuần | Sự kiện | Hành động tính (trigger hiện có) | Thưởng |
|---|---|---|---|
| 1 | Lễ hội Kiến Thiết | `build_steps`, `collect_gold/food/wood/stone` | 2 huy hiệu, 1 khung Showcase |
| 2 | Mùa Sinh Sôi | `feed_food`, `hatch_eggs`, `breed_eggs` | 2 huy hiệu, **1 món bộ sưu tập miễn phí** |
| 3 | Thử Thách Họ Rồng | `rewarded_pve_wins_with_family`*, 2 họ rồng xoay theo mùa | 3 huy hiệu |
| 4 | Hội Chợ Mùa | `daily_complete`*, `collect_gold/food/wood/stone` | 2 huy hiệu, **1 món bộ sưu tập miễn phí** |

\* Có trong danh mục trigger D20 nhưng chưa có luật trong `progress_event_rules`; cần thêm luật tiến độ trước runtime, không phải hành động mới.

**Không bắt cày thêm.** Điểm là số ngày UTC trong tuần có ít nhất một hành động hợp lệ, không phải số lượng. Mốc ở 2, 4 và 5 ngày, nên chơi 5 trong 7 ngày là đủ. Không có mini-game hay hành động mới, sự kiện chỉ đổi trọng tâm mỗi tuần. Mốc chưa nhận khi hết tuần được tự cấp ở lần đăng nhập sau.

**Nối với bộ sưu tập.** Mỗi mùa có một bộ 4 món ([V2](MONETIZATION-V2.md) §6): 2 món miễn phí từ tuần 2 và tuần 4, 1 món trong Sổ Hành Trình, 1 món ở Cửa hàng mùa hoặc Gói Đỡ Đầu.

**Ba hàng rào kỹ thuật.**
1. Chống nhận trùng: khóa `uid:event_template_id:utc_cycle:milestone`, chỉ đếm `event_id` máy chủ đã commit.
2. Không hồi tố: chỉ tính sự kiện phát sinh trong khung tuần UTC nửa mở [đầu tuần, đầu tuần sau). Việc làm trước đó không tính.
3. Không phát tài nguyên: thưởng chỉ là mỹ phẩm, nên không cần trần ngân sách 5–8% và không chạm sàn HQ25 ≥180 ngày.

**Hoãn khỏi đề xuất gốc (cần quyết định và mô phỏng riêng):**
- Thưởng thức ăn và sách kỹ năng ở tuần 2: là nguồn tài nguyên mới, luật freeze cấm thêm nguồn khi chưa mô phỏng.
- Tiến hóa ở tuần 2: mọi bậc tiến hóa đang tắt.
- Lọc theo nguyên tố ở tuần 3: chưa có luật tiến độ theo nguyên tố. Lọc theo họ rồng đã có nên dùng tạm.
- Đổi vàng ở tuần 4: CURRENT §3 (D24.08, GCD1.6–1.7) không cho thêm chỗ tiêu vàng thử nghiệm. Mô phỏng hiện tại kết thúc năm với khoảng 21,4–22,3 triệu vàng. Con số 66–68 triệu chỉ là trần tham chiếu của bài kiểm tra hồi quy.
- Thăm đảo và thả tim ở tuần 4: tương tác giữa người chơi, đang tạm dừng (P3).
- Giảm 20% thời gian xây hoặc nghiên cứu cuối tuần đầu tháng: không dùng trong vòng này.

## Lễ hội quay lại theo mùa (RETURNING_FESTIVALS_V1)

Người dùng yêu cầu thêm sự kiện "vài tháng quay lại" ngày 2026-12-08. Vẫn là ứng viên P4, cờ tắt, chỉ thưởng mỹ phẩm, cùng khung 28 ngày ở trên.

Một năm có 13 vòng 28 ngày (364 ngày), trong đó 4 vòng là lễ hội: vòng 1, 6, 9 và 12. Khoảng cách 5/3/3/2 vòng không đều, để mỗi lễ hội rơi đúng mùa thật khi vòng 1 bắt đầu khoảng 2 tuần trước Tết. Mỗi lễ hội quay lại đúng một lần mỗi năm. Lịch lệch khoảng 1,25 ngày mỗi năm. Khi lệch quá 14 ngày (khoảng 11 năm), đổi phiên bản cấu hình và chèn một tuần nghỉ. Tết và Trung Thu theo âm lịch nên có năm lệch vài ngày so với vòng; chủ đề theo mùa, không gắn đúng ngày lễ.

| Vòng trong năm | Lễ hội |
|---|---|
| 1 | Lễ hội Xuân Rồng |
| 6 | Hè San Hô |
| 9 | Đêm Trăng Thu |
| 12 | Đông Cực Quang |

Vòng lễ hội giữ nguyên 4 mẫu tuần và cách tính điểm. Nó chỉ thay chủ đề của Sổ Hành Trình, bộ sưu tập của mùa, cùng tên và huy hiệu tuần 4. Lịch tính tự động từ vòng đầu tiên, không cần người vận hành.

Khi lễ hội quay lại:
- Người lỡ năm trước nhận lại được các món miễn phí cũ bằng cách hoàn thành mốc như bình thường. Món trả phí năm trước quay lại Cửa hàng mùa.
- Mỗi lần quay lại thêm 1 món mới cho bộ, để người đã có đủ vẫn có lý do chơi.
- Đã có món thì bỏ qua, không quy đổi thành tài nguyên. Tiến độ không cộng dồn từ năm trước.

Mẫu `EVT_WINTER` cũ trong `event_catalog` có thưởng Skin Đảo `SKIN_005`. Phần này vẫn chờ mở D18, Đông Cực Quang dùng mỹ phẩm không bị tạm dừng.

## Chào mừng trở lại (WELCOME_BACK_V1)

Người dùng yêu cầu ngày 2026-12-08. Ứng viên P4, cờ tắt, chỉ thưởng mỹ phẩm, bám D20.44 ("trợ giúp quay lại chỉ hiện trạng thái công việc và phần thưởng đủ điều kiện, không thưởng khai thác giả").

**Ai được nhận:** đã qua tutorial và vắng ít nhất 30 ngày, tính bằng máy chủ từ phiên đã commit gần nhất. Mỗi lần kích hoạt cách nhau ít nhất 90 ngày, nên không thể cố ý nghỉ để nhận lại liên tục. Mỗi lúc chỉ có một lần kích hoạt.

**Khi đăng nhập lại:**
1. Một thẻ tóm tắt, tắt được: rồng nào đang làm gì (kể cả rồng đang bảo tồn), đệm sản xuất, công việc xong và phần thưởng đã đủ điều kiện nhận. Không bày thêm sản lượng giả cho thời gian vắng.
2. Một sổ 7 ngày, tính điểm giống vòng sự kiện (số ngày UTC có hành động, không hồi tố). Mốc ở 1, 3 và 5 ngày.

| Mốc | Thưởng |
|---|---|
| 1 ngày | Huy hiệu "Trở về đảo" |
| 3 ngày | 1 món bộ sưu tập miễn phí của mùa đã lỡ |
| 5 ngày | 1 món bộ sưu tập miễn phí của mùa đã lỡ |

Món đã lỡ lấy từ các vòng người chơi vắng mặt, mới nhất trước. Món đã có thì bỏ qua. Nếu không còn món nào để cấp thì đổi thành huy hiệu. Khóa nhận quà là `uid:WELCOME_BACK_V1:activation_id:milestone`.

**Không có:** bù tài nguyên, tăng tốc, kim cương, lời mời mua lúc quay lại, đếm ngược, hay thông báo đẩy riêng để kéo người chơi về. Thông báo đẩy vẫn chỉ theo giới hạn D11.49.

## Lịch trình sự kiện một năm

Lịch dưới đây được sinh từ [liveops-28d-v1.json](../../../GameData/design/liveops-28d-v1.json) (`year_schedule`). Ngày chỉ là **ví dụ** nếu vòng 1 bắt đầu thứ Hai 25/01/2027; ngày thật đặt theo ngày soft launch và luật ở mục trên.

**Trong mỗi vòng 28 ngày (giống nhau mọi vòng):**

| Ngày trong vòng | Tuần | Sự kiện tuần | Sổ Hành Trình | Bộ sưu tập |
|---|---|---|---|---|
| 1–7 | 1 | Lễ hội Kiến Thiết | Mở mùa mới, chủ đề mới | Ra mắt bộ 4 món; món bán lẻ lên Cửa hàng mùa |
| 8–14 | 2 | Mùa Sinh Sôi | Tiếp tục tích dấu | Món miễn phí thứ nhất |
| 15–21 | 3 | Thử Thách Họ Rồng (2 họ của mùa) | Tiếp tục tích dấu | — |
| 22–28 | 4 | Hội Chợ Mùa (hoặc tuần lễ hội) | Đóng mùa; bậc chưa nhận tự cấp ở lần đăng nhập sau | Món miễn phí thứ hai |

**Cả năm (13 vòng):**

| Vòng | Bắt đầu (ví dụ, UTC) | Chủ đề mùa | Ngày lễ trong vòng |
|---|---|---|---|
| 1 | 25/01/2027 | **Lễ hội Xuân Rồng** | Tết Nguyên Đán 06/02, Rồng Đôi (Lễ Tình Nhân) 14/02 |
| 2 | 22/02/2027 | Hoa Anh Đào | — |
| 3 | 22/03/2027 | Mưa Rừng | — |
| 4 | 19/04/2027 | Đảo San Hô | — |
| 5 | 17/05/2027 | Gió Biển | — |
| 6 | 14/06/2027 | **Hè San Hô** | — |
| 7 | 12/07/2027 | Rừng Đom Đóm | — |
| 8 | 09/08/2027 | Mùa Gặt | — |
| 9 | 06/09/2027 | **Đêm Trăng Thu** | Trung Thu 15/09 |
| 10 | 04/10/2027 | Lá Phong | Đêm Hội Ma Rồng (Halloween) 31/10 |
| 11 | 01/11/2027 | Sương Núi | — |
| 12 | 29/11/2027 | **Đông Cực Quang** | Giáng Sinh 25/12 |
| 13 | 27/12/2027 | Tuyết Đầu Mùa | Năm Mới 01/01 |
| — | ngày ra mắt | — | Sinh nhật Wings to Light (theo ngày soft launch) |

Chào mừng trở lại không nằm trên lịch: nó bật riêng cho từng người chơi khi họ quay lại và chạy song song với vòng đang diễn ra.

## Ngày lễ theo lịch (HOLIDAY_OVERLAYS_V1)

Người dùng yêu cầu ngày 2026-12-08: các ngày lễ lớn có sự kiện riêng, đúng ngày thật. Ứng viên P4, cờ tắt, chỉ thưởng mỹ phẩm.

| Ngày lễ | Ngày | Dài | Nằm trong lễ hội mùa |
|---|---|---|---|
| Năm Mới | 01/01 | 3 ngày | — |
| Tết Nguyên Đán | Âm lịch 1/1 | 6 ngày | Lễ hội Xuân Rồng |
| Rồng Đôi (Lễ Tình Nhân) | 14/02 | 3 ngày | — |
| Trung Thu | Âm lịch 15/8 | 5 ngày | Đêm Trăng Thu |
| Đêm Hội Ma Rồng (Halloween) | 31/10 | 7 ngày | — |
| Giáng Sinh | 25/12 | 7 ngày | Đông Cực Quang |
| Sinh nhật Wings to Light | Ngày ra mắt | 7 ngày | — |

- **Chạy chồng lên sự kiện tuần**, không đổi cách tính điểm tuần. Mỗi lúc tối đa một ngày lễ; validator kiểm không trùng nhau ở 2027 và 2028.
- **Giờ:** tính theo ngày UTC, mở sớm 1 ngày và đóng muộn 1 ngày để mọi múi giờ đều có trọn ngày lễ.
- **Thưởng:** vào game ở nửa số ngày của dịp lễ (làm tròn lên) thì nhận 1 huy hiệu và 1 món mỹ phẩm của dịp lễ. Khóa nhận quà `uid:holiday_id:year:milestone`. Cửa hàng có tối đa 1 món của dịp lễ, không đếm ngược, năm sau quay lại.
- **Trang trí đảo miễn phí theo lễ** (đèn lồng Trung Thu, tuyết Giáng Sinh) chờ mở D18.
- **Tết và Trung Thu theo âm lịch:** ngày lấy từ bảng cấu hình, thêm từng năm, không tự tính lúc chạy. Đã kiểm 2026-12-08: Tết 06/02/2027 và 26/01/2028; Trung Thu 15/09/2027, 03/10/2028 và 22/09/2029 ([ngaydep 2027](https://ngaydep.com/ngay-le-am-lich-va-duong-lich-nam-2027.html), [ngaydep 2028](https://ngaydep.com/xem-lich-nam-2028.html), [studycli 2028](https://studycli.org/vi/chinese-holidays/2028/), [holidayfyi 2029](https://holidayfyi.com/vi/holiday/mid-autumn-festival/2029/)). Tết 2029 trở đi cần thêm và kiểm trước khi chạy.
- **Không làm:** ngày lễ chính trị, quốc gia (nhạy cảm với người chơi quốc tế) và Quốc tế Thiếu nhi (không nhắm thương mại vào trẻ vị thành niên).

## Phân loại sự kiện

Tên, thời gian, hoạt động, cách tổ chức và phần thưởng của từng sự kiện: [đặc tả chi tiết](LIVEOPS-EVENTS-DETAIL.md).

| Loại | Gồm | Khi nào chạy | Tự động | Trạng thái |
|---|---|---|---|---|
| Sự kiện tuần xoay vòng | Kiến Thiết, Sinh Sôi, Thử Thách Họ Rồng, Hội Chợ Mùa | Mỗi tuần UTC | Có | Ứng viên, tắt |
| Lễ hội mùa | Xuân Rồng, Hè San Hô, Đêm Trăng Thu, Đông Cực Quang | Vòng 1, 6, 9, 12 mỗi năm | Có | Ứng viên, tắt |
| Ngày lễ theo lịch | Năm Mới, Tết, Rồng Đôi, Trung Thu, Halloween, Giáng Sinh, Sinh nhật Wings to Light | Theo bảng ngày | Có | Ứng viên, tắt |
| Sự kiện cá nhân | Chào mừng trở lại | Khi người chơi quay lại sau ≥30 ngày | Có | Ứng viên, tắt |
| Sự kiện thủ công cũ | `EVT_HARVEST`, `EVT_CARE`, `EVT_WINTER` | Mở tay | Không | Giữ trong catalog, không xếp lịch; đã thay bằng sự kiện tuần và lễ hội |
| Khóa theo phase | `EVT_RESEARCH_WEEKEND` (P2), mùa giải League (P3), boss liên minh (P3) | Sau gate phase | Không | Tạm dừng |

Mọi loại dùng chung luật: chỉ thưởng mỹ phẩm, không hồi tố, khóa nhận quà theo kỳ, không đếm ngược, không mời mua theo thất bại.

Trước lần bật đầu và mỗi lần đổi mẫu, thử ranh giới kỳ, reconnect, nhận thưởng lặp và ảnh hưởng kinh tế trên staging. Khi lỗi, tắt mẫu và đối soát giao dịch đã ghi. Chỉ bổ sung sự kiện thủ công hoặc nội dung P2/P3 sau khi có nguồn lực và đạt gate trong [kế hoạch sản xuất](../05-Production/PRODUCTION_PLAN.md).
