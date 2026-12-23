# DRAGON_DISCLOSURE_V1 — Hồ sơ rồng dễ tiếp cận, chiều sâu theo ngữ cảnh

**Trạng thái:** baseline thiết kế UX P1, chưa triển khai. Áp dụng D02/D05/D21, S30–S33, hatch/breed/evolve/skills; [CURRENT](../../CURRENT.md). Hợp đồng máy đọc: `ux_specs.dragon_disclosure_policy`. Không sửa giá, reward, tỷ lệ, age, gen, cấp, skill slots, evolution requirements, phase, ROSTER_V1, SHOWCASE_V1 hoặc BATTLE_TX_V1. Không thêm tutorial bắt buộc, screen ID hay mutation server. Trục độc lập về ý nghĩa không có nghĩa tách rời về điều kiện: ví dụ độ hiếm/gen/tiến hóa ảnh hưởng cap cấp; tuổi ảnh hưởng đủ điều kiện, nhưng không đồng nhất tuổi với cấp.

## 1. Ba lớp thông tin

L0 (đảo/thẻ danh sách): chân dung, tên, cấp, một trạng thái cần chú ý; độ hiếm vẫn nhận biết bằng chữ/icon khi chọn hoặc inspect, không chỉ màu. Không gắn đồng thời 7 thanh lên rồng. Rồng preserved có nhãn "Khu bảo tồn" riêng với ngủ sinh học.

L1 (hồ sơ đơn giản mặc định): ba nhóm thông tin — (1) danh tính/cấp và chân dung; (2) chăm sóc và việc hiện tại; (3) một hành động chính theo ngữ cảnh. No, năng lượng, sức khỏe hiện đầy đủ khi mở Chăm sóc, cảnh báo/lý do chặn không giấu. Cấp/XP ở chi tiết thanh cấp; tuổi mô tả "Rồng non/Thiếu niên/Trưởng thành", không thêm thanh XP thứ hai. Mô hình minh họa 2.5D/landscape hiện có; không nhồi cả bảng chỉ số, genome, gear và 9 nguyên tố vào Tổng quan. Có một lối rõ ràng "Chi tiết rồng" → L2. Trước tutorial_done chỉ trình bày thao tác đang học; thông tin chi tiết liên quan đến giá, điều kiện và kết quả vẫn luôn hiện trước xác nhận.

L2 (chi tiết): 5 tab cũ Tổng quan / Gen & Nguyên tố / Kỹ năng / Trang bị / Tiến hóa; giữ full info đã biết và feature/HQ/age guards, không khóa L2 theo ngày chơi. Sau tutorial_done, chuyển Đơn giản ↔ Chi tiết bất cứ lúc nào, nhớ preference cục bộ theo UID; không ảnh hưởng gameplay hoặc server. Mở đúng tab từ action/deep link, back về ngữ cảnh trước; không buộc bật chế độ chi tiết mới được thực hiện action. Khi mất preference, mặc định đơn giản, không chạy lại tutorial. Chế độ nâng cao không cấp quyền xem gen chưa khám phá hay mở P2–P4. Rồng preserved vẫn chỉ đọc cho đến activate theo ROSTER_V1. Share preview riêng giữ whitelist SHOWCASE_V1.

## 2. Giới thiệu 7 khái niệm đúng lúc

| Khái niệm | Mốc giải thích chủ động (không phải unlock) | Câu chữ Việt ngắn | Chi tiết khi cần |
|---|---|---|---|
| Cấp | TUT_010 / first_feed đã commit | "Cho ăn và hoạt động giúp rồng lên cấp. Lên cấp tăng chỉ số, không làm rồng trưởng thành ngay." | XP, trần cấp và nguồn XP hiện hành |
| Tuổi | Lần đầu đổi age_stage hoặc thấy điều kiện tuổi | "Rồng lớn theo thời gian khi được chăm sóc; tuổi khác cấp độ." | Age stage, điều kiện/giờ dự kiến nếu luật hiện có cho phép; preserved freeze |
| Nguyên tố | Mở chuẩn bị PvE lần đầu hoặc tự mở chi tiết | "Nguyên tố ảnh hưởng chiến đấu, không tăng sản lượng. Xem tương quan khi chọn đối thủ." | Primary + tối đa 2 phụ, affinity/mastery/resistance theo D09 |
| Kỹ năng | Lần đầu mở quản lý kỹ năng hoặc xem vật phẩm skill nhận được | "Kỹ năng là đòn đặc biệt. Bạn tự chọn bộ kỹ năng đang dùng." | Lv1–5, học tối đa 8, 2/3/4/5 ô theo Lv1/10/25/40, chi phí cố định, thành công 100%, không pity |
| Độ hiếm | Rồng sở hữu thứ hai được claim hoặc tự xem rarity | "Độ hiếm ảnh hưởng tiềm năng; rồng hiếm hơn không chắc thắng." | 7 bậc, cap/chênh lệch thật, không khuyến khích loại bỏ Common |
| Tiềm năng | Lần đầu preview lai, xem gen đã biết hoặc nhánh tiến hóa đòi gen | "Tiềm năng là nền tảng di truyền, không phải chỉ số đang có. Con non có thể khác bố mẹ." | Gen biết/ẩn (?), xác suất/điều kiện thật, ngân sách tiềm năng |
| Tiến hóa | Tự mở preview hoặc có nhánh đủ điều kiện thật lần đầu | "Tiến hóa thay đổi hình thái và năng lực. Không tự tăng cấp hay thay kỹ năng." | Nhánh, cost, timer, điều kiện, odds/attempt/pity đầy đủ |

Giới thiệu tuổi bằng hình ảnh ngay lần nở nhưng không bắt đọc công thức. Rarity/form/element được hiển thị chính xác ở hatch reveal theo luật cũ ngay khi cần; không cố giấu sự kiện hiếm chỉ vì tip chưa hiện. Mốc độ hiếm thứ hai là mốc giải thích so sánh, không trì hoãn thông tin giao dịch. Chỉ dùng thông tin server đã commit. Không dùng giờ/ngày đăng ký, HQ tùy ý hoặc "đã xem tip" làm điều kiện server. E1 dùng đúng required_hq/required_level/required_age/gen theo từng row (ví dụ Rồng Mộc E1 HQ5 Lv15 juvenile và gen phù hợp), không mặc định HQ5 đủ. PvE001 yêu cầu tutorial_done, HQ1, rồng juvenile, health ≥40; nếu rồng non, không mở trận, không tạo combat tutorial bắt buộc hoặc đổi tuổi để đánh ngày đầu. Có hoạt động xây/thu hoạch/ấp thứ hai trong Journey khi chờ. Khi chưa đủ điều kiện, giải thích lý do đúng chứ không hiện 7 hệ thống khóa.

## 3. Tân thủ và nhắc theo ngữ cảnh

Giữ nguyên TUT_001–011, phần thưởng, thời lượng ấp đầu 7s, nông trại miễn phí, thu hoạch 200 food đã có, cho ăn 50 food lên Lv2 một lần; tutorial_done sau first_feed. Không gắn bài học lý thuyết gen/độ hiếm vào các bước bắt buộc. First Journey TUT_017–026 giữ event/reward, optional/retroactive, P2 academy defer và fallback thợ3 HQ4. Không thêm nhiệm vụ buộc chiến đấu, lai hay tiến hóa trước tuổi/cap/phase phù hợp. Không áp mốc "ngày đầu" như một điều kiện kỹ thuật. Không cho bỏ qua thao tác bắt buộc để nhận reward; chỉ skip phần giải thích/animation được phép hiện có.

Sau tân thủ: tối đa 1 concept mới mỗi ngữ cảnh và 2 tip chủ động mỗi phiên chơi (foreground session theo chính sách analytics hiện có; nếu thiếu định nghĩa, reset khi khởi động mới, không reset khi đổi tab/đổi foreground ngắn). Tip ≤2 câu, một CTA chính, luôn "Để sau"/đóng; không modal nối tiếp, không nhắc khi pending/confirm/replay/offline/error, ưu tiên cảnh báo trạng thái/giao dịch. Khi nhiều trigger đến cùng lúc, không xếp hàng pop-up: hiện một tip phù hợp action hiện tại, các khái niệm khác truy cập qua Chi tiết/tooltip. Không replay burst khi login lại. Dismiss ghi seen local UID+concept_version, không thêm server write; đổi ngôn ngữ/mode không cấp lại reward hoặc reset seen. Mở trợ giúp theo yêu cầu không bị cap tip. Bản dịch vi/en, ưu tiên câu đời thường, giữ glossary L10N; không đòi thuộc thuật ngữ tiếng Anh. Không dùng tip để tự đề xuất/equip skill, auto spend, upsell, tạo job hoặc tự điều hướng; một CTA chính là affordance, không phải thao tác tự động. Nếu hành động có hậu quả, preview/confirm hiện **mọi** điều kiện, chi phí, xác suất, giới hạn và hậu quả liên quan, kể cả khi vượt budget summary; không cắt bớt để đạt chỉ tiêu UI.

## 4. Hợp đồng UI và trạng thái

Dùng S30/S32 cũ, không thêm screen. View state local: mode simple|advanced, current_tab, active_dragon_id, seen_concepts[version], tips_shown_this_session. Chọn Chi tiết chỉ đổi state, lazy load các query owner-only đã quy định H04; không gọi mutation, không gửi toàn bộ genome, 1.000 rồng preserved hay full phả hệ. Mode không thay số liệu, query authorization, request_id, config_version hoặc server guard. Server vẫn kiểm đủ yêu cầu khi trực tiếp gọi API; UI unlock từ authoritative eligibility hiện hành, không local seen flags. Xem mô tả kỹ năng, giá, điều kiện từ catalog/preview pin; không thêm bảng cân bằng riêng. Chế độ simple và advanced dùng chung view model và resolver, không hai bộ luật. W05/W06/W26–29 là hình minh họa cũ, chưa cập nhật asset; dựng prototype responsive trước ship. 48dp touch min, spacing 8dp, primary 64dp, body 16dp, +30% bản dịch, 100/125/150/200% text scale và safe area theo D21. Nếu chữ lớn, reflow/scroll, không giấu confirm hoặc thu chữ dưới chuẩn.

## 5. Playtest và gate (chưa đo)

PT1 bổ sung 8–12 người mới (không từng chơi Wings to Light), ≥5 người quen game chiến thuật/sưu tầm; mẫu nhỏ tìm lỗi, không chứng minh retention. Test blind task trước trợ giúp; ghi thành công không trợ giúp, thời gian, số chạm sai, lý do nhầm tuổi/cấp, số lần mở chi tiết, quá nhiều tip, bỏ bước, điểm tự đánh giá độ khó 1–5. Chia mẫu hoặc counterbalance simple/full prototype nếu đủ người; không phát biểu hiệu quả nhân quả từ mẫu nhỏ. Target ban đầu: ≥80% mới cho ăn lần đầu không cần trợ giúp; ≥80% phân biệt đúng tuổi/cấp bằng ví dụ "Lv2 nhưng vẫn non"; ≥80% setup PvE đầu **khi đã đủ điều kiện** không trợ giúp; ≥80% nhóm kinh nghiệm tìm một thông tin nâng cao trong 30s; không lỗi nghiêm trọng/ẩn điều kiện/auto spend. Báo tử số/mẫu, cả nhóm thất bại; không làm tròn để đạt. Theo cohort có đồng ý, đo completion/exit funnel tutorial, D1/D7 theo định nghĩa hiện có (giữ mục tiêu D1 hiện hành, không tự sửa), retention không suy từ số lượt mở tip. Không thu tên rồng, gen, UID thô hoặc PII trong analytics; chỉ aggregate đã duyệt, không bật telemetry trong PR. Test vi/en, 200% chữ, Android thấp, reconnect, advanced navigation. Chỉ ship khi QA/UX review đạt; sửa hướng dẫn thay vì tăng phần thưởng khi khó hiểu.

| ID | Ca | Kết quả bắt buộc |
|---|---|---|
| PD01 | Tutorial hatch/feed | 1 concept/step, 7s/50food/Lv2 đúng baseline |
| PD02 | Lv2 non, age tăng sau đó | Không gọi Lv2 trưởng thành; không thay tuổi |
| PD03 | Chưa đủ tuổi PvE001 | Lý do chặn chính xác, không thêm gate/auto battle |
| PD04 | Nhận rồng hiếm đầu tiên | Rarity và outcome thật hiện ngay, tip không phải unlock |
| PD05 | Skill management lần đầu | Học/slot/chi phí cố định đúng, không pity, không auto equip |
| PD06 | Lai hoặc evolve có nhiều điều kiện | Preview đầy đủ, gen ẩn không leak |
| PD07 | 7 trigger đồng thời / reconnect | ≤1 tip/context, ≤2/session, không burst |
| PD08 | Dismiss, đổi mode/ngôn ngữ | Không lặp tip đã dismiss, không mutation/reward |
| PD09 | Expert mở Chi tiết sau tutorial | Mọi chi tiết hợp lệ truy cập được, không đợi ngày/HQ UI |
| PD10 | Preserved, 1.000 owned | Chỉ read/activate theo ROSTER_V1, lazy page |
| PD11 | Pending battle/confirm/error | Tip không che receipt/giá/lý do |
| PD12 | P2–P4 off, 200% text, vi/en | Không mở phase; không cắt nội dung cần xác nhận |

Nguồn UX tham khảo: [Progressive Disclosure](https://www.nngroup.com/articles/progressive-disclosure/), [Onboarding Tutorials vs. Contextual Help](https://www.nngroup.com/articles/onboarding-tutorials/). Các mốc, cap tip và target là quyết định thiết kế Wings to Light đề xuất, không phải số thực nghiệm lấy từ các nguồn này. Runtime, playtest, device QA chưa chạy.
