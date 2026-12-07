# GAME_FEEL_SPECS — Cảm giác chơi và phản hồi UI

Nguồn: gói bổ sung dravio-bo-sung-tai-lieu-v1.zip; candidate P1, chỉ presentation. CURRENT, D21, AN04 và receipt/replay là authority; tên màn đọc ui_screens, không hardcode route từ wireframe.

## 1. Battle replay 10Hz

| Cue | Màu | Scale | Motion / duration |
|---|---|---|---|
| Thường | #FFFFFF viền đen2px | 1 | parabol .6m/.65s |
| Chí mạng | #FFD54F + icon | 1.35 | punch1.5→1 trong .12s, .3s hold, tổng .85s |
| Khắc hệ | #FF7043 + ↑ | 1.2 | .8m/.75s |
| Heal | #66BB6A | 1.1 | lên/.75s |
| Shield absorb | #4FC3F7 | .95 | lệch bên/.6s |
| Miss/immune | #B0BEC5 | .9 | ngắn/.5s |

Chỉ hiển thị loại/amount/target nếu event server có, không suy diễn crit/immune. HP main bar cập nhật đúng event; lớp trail 120ms hold +280ms EaseOutQuad, không dùng làm HP thật. 2x cue duration 55% candidate, 4x giảm/suppress cue không cần thiết; replay timeline luôn theo speed server log, không thay outcome. Skip clear pool/VFX/audio rồi pve_result receipt đã commit; nếu pending, không giả kết quả.

## 2. Hit feedback

Flash .75 80–100ms, hitstop25–40ms animation local của target lớn/AoE, không dừng 10Hz clock hoặc Time.timeScale global. Shake light .06m/120ms/20Hz, medium .14m/220ms/24Hz, accessibility toggle settings và giảm motion/flash; không shake làm lệch camera picking. vfx_specs là hint, actual commit/hit tick thắng mọi impact_seconds. Thiếu asset dùng cue nhẹ, không che indicator.

## 3. Island

Collect: sau receipt/delta xác nhận mới spawn3–5 pooled icons, bật180ms, Bezier450ms EaseInCubic đến HUD; HUD punch1.15→1 trong120ms, count-up300ms chỉ animation giữa số dư đã xác nhận, không cộng lại tài nguyên. Feed: sau receipt phát eat/happy, icon heart trên sk_head_top và XP tween350ms đúng XP xác nhận. Placement ghost xanh #4CAF50 alpha.35/đỏ #F44336 alpha.45 + icon/text, chỉ advisory; sau create committed bounce Y1→.88→1.05→1 240ms + bụi. Không tạo công trình thật khi pending. Receipt cũ/retry/delta trùng không lặp grant hoặc hiệu ứng success; fail thì giữ read model và hướng dẫn retry đúng ID. Reconnect/skip/memory pressure hủy tween và render trạng thái confirmed mới nhất.

## 4. UI motion

Button press .94x60ms/release1.03→1 100ms, click audio theo audio_vfx event, không hardcode ID nếu khác. Modal open scrim alpha0→.6 + scale .92→1 180ms EaseOutBack, close alpha1→0 scale1→.95 130ms EaseInQuad. Toast safe-area180ms/2.2s, max1, thay thế; lỗi blocking, inline, cooldown, offline/session-replaced theo error catalog và barrier, không ép hết thành toast. Reduced motion cho phép bỏ animation, input không bị khóa vì tween. Chưa Play Mode/device acceptance.

## 5. Chuẩn bị đội và phân tích kết quả (P1 UX candidate)
Dùng screen pve (S41) và pve_result (S43), không tạo screen/action mới. S41 hiển thị tối đa 2 gợi ý liên quan rồi mở chi tiết theo yêu cầu; ví dụ “Có thể Đóng băng: Thủy → Băng”. Chỉ tính trên đội hợp lệ, đòn có thành phần nguyên tố được server xác nhận có thể sử dụng trong snapshot, đối chiếu elements.status_id → element_rules.reactions; không suy diễn từ icon hệ, skill bị khóa, kỹ năng chưa trang bị hoặc gen ẩn. Ghi rõ có thể, không chắc chắn: còn phụ thuộc proc, mục tiêu, phạm vi, thứ tự, hồi chiêu, trạng thái và trần CC. Không tự đổi đội/skill/tactics hoặc mô phỏng dự báo thắng; nếu engine chưa hỗ trợ reaction, ghi “Chưa hỗ trợ trong bản thử nghiệm”, không hiển thị như hiệu ứng đã hoạt động. Không có thao tác tay trong trận.
S43 sau committed receipt: kết quả và lý do (hết giờ/đội bị hạ/hoàn thành), phần thưởng thực, tối đa 5 hàng đóng góp theo slot snapshot; thanh ngang nhỏ cho damage dealt/taken/heal/shield absorbed, số lần reaction có số hoặc “chưa có dữ liệu”. Mặc định tổng quan, mở chi tiết một chạm, so sánh theo từng cột với cùng scale, zero denominator hiển thị 0, không tổng hợp thành điểm MVP/power hoặc quy kết người thua. Damage là HP thực giảm sau shield, không overkill; heal là HP thực hồi, không overheal; shield absorption ghi cho recipient, không tính trùng damage taken; reaction count ghi một lần cho nguồn kích hoạt khi server event thực sự applied, không đếm attempted, chain hoặc cue VFX. Nếu DOT/reflect, source theo attribution server; unknown không gán bừa. Stats tổng hợp trong CPU từ event resolution, lưu immutable receipt cùng finalize, không phụ thuộc replay hoặc decoder, không thay log 64KiB; skip, replay, exact retry đều dùng cùng stats, không gửi lại resolve. V4 shape candidate thêm contributions, legacy/unavailable rõ ràng; không trả cho pending/rejected. Prototype chỉ có damage/taken/heal/shield, reaction null, không đủ full engine evidence. Không phê duyệt API mới.
Playtest S41/S43: 8–12 mới + ≥5 quen chiến thuật; ≥80% giải thích đúng combo có điều kiện, ≥80% chỉ ra một hướng chỉnh đội dựa trên báo cáo trong ≤60s, không nhầm heal/absorbed, không tự động cấp thưởng. Đo lại low Android, vi/en/200% text và replay skip/legacy. Chưa có dữ liệu người chơi.
