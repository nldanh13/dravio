# 07 — Animation

**Trạng thái:** đề xuất, cần duyệt. Bản thiết kế (blueprint) cho toàn bộ chuyển động của Wings to Light: rig, clip, state machine, đồng bộ với trận đấu 10 bước/giây, VFX, ngân sách hiệu năng và quy trình sinh animation bằng code. Chưa dựng asset trong Blender hay Unity.

**Nguyên tắc gốc**
1. **Animation không quyết định kết quả.** Máy chủ tính sinh học, sản xuất, tiến hóa và trọn trận (D06.50, DIR.01, D20.22). Unity chỉ trình bày; tắt hoặc bỏ qua animation không đổi gì.
2. **Ít rig, nhiều tái dùng.** 6 rig rồng theo họ (ART_BIBLE §2) dùng chung cho 30 loài và 210 biến thể tiến hóa (D08.12–13). Địch dùng lại rig rồng cộng 3 rig địch riêng (đã chốt AN.Q1). Thủ lĩnh, thợ xây và NPC dùng chung một rig người.
3. **Sinh bằng code.** Keyframe tạo bằng script Blender Python từ thư viện chuyển động tham số (PRODUCTION_PLAN §3), nên đổi nhịp, biên độ, trọng lượng chỉ là đổi số.
4. **Đọc được trên màn hình nhỏ.** Tư thế rõ, đà chuẩn bị (anticipation) rõ, ít rung lắc nhỏ. Telegraph không bao giờ chỉ dựa vào animation (D21, D13.26).
5. **Vừa máy yếu.** CPU animation ≤ 5 ms/khung, xương ≤ 40/20/10 theo LOD, bộ nhớ animation ≤ 40 MB (D21-Detail §7).

| Tài liệu | Nội dung |
|---|---|
| [AN01 Rig và xương](AN01-Rigs.md) | 6 rig rồng + 3 rig địch, danh sách xương theo LOD, socket, tỷ lệ theo tuổi, ghép mô-đun tiến hóa |
| [AN02 Bộ clip](AN02-Clip-Catalog.md) | 10 clip lõi + 3 clip mở rộng, thời lượng, vòng lặp, marker sự kiện, khác biệt theo họ |
| [AN03 State machine](AN03-State-Machines.md) | Máy trạng thái trên đảo, trong trận phát lại, ấp nở, tiến hóa; thời gian chuyển |
| [AN04 Chiến đấu, VFX và UI](AN04-Combat-VFX-UI.md) | Ánh xạ tick 10 Hz sang clip, tốc độ 1×/2×/4×, trạng thái hiệu ứng, telegraph boss, VFX theo nguyên tố, chỗ giao với UX05 |
| [AN06 Thủ lĩnh, thợ và tương tác](AN06-Characters-Interactions.md) | Rig người dùng chung, clip thủ lĩnh và thợ xây, cưỡi rồng, giao lưu thủ lĩnh–rồng, rồng với rồng, lai tạo, NPC |
| [AN07 Keyframe rồng](AN07-Dragon-Keyframes.md) | Dòng thời gian từng khung, góc xương, easing cho 13 clip rồng và khác biệt của 6 họ |
| [AN08 Keyframe người, quái, boss](AN08-Human-Enemy-Keyframes.md) | Keyframe 11 clip người, 3 rig quái, hệ số quái trên rig rồng, tư thế telegraph từng boss |
| [AN09 Nghiên cứu và phương án đã chốt](AN09-Research-Decisions.md) | Người làm game xử lý animation thế nào (GDC, Unity, Android, game cùng thể loại) và 15 quyết định chốt kèm nguồn |
| [AN10 Hợp đồng khung xương và ngoại hình](AN10-Skeleton-Contract-Appearance.md) | Đặc tả để lập trình làm ngay: bảng xương từng rig (tên, cha, kênh, LOD, đường dẫn Unity, hash), tỷ lệ loài, mô-đun tiến hóa, shader bề mặt, quy trình Blender, code Unity đổi hình thái, kiểm tra tự động, checklist |
| [AN11 Bộ clip mở rộng](AN11-Extended-Clips.md) | 20 clip cho viễn chinh/bản đồ, phòng thủ, thả về tự nhiên, lên cấp/kỹ năng/trang bị, chạm/gọi/kéo, hồ sơ/codex, ngày đêm: keyframe đầy đủ, hệ số biên độ/nhịp theo họ, thông số chuyển động gốc, quy tắc kích hoạt |
| [AN12 Clip đời sống và xã hội](AN12-Life-Social-Clips.md) | 29 clip: sinh sản và trứng, tiến hóa, rồng với rồng, tính cách, đói/kiệt sức/hồi phục, nước và sóng, thủ lĩnh với rồng, cảnh ngắn; bảng tham số tính cách, dòng thời gian lai và tiến hóa, camera cảnh tân thủ và mở khóa loài |
| [AN05 Pipeline, hiệu năng và QA](AN05-Pipeline-Performance-QA.md) | Quy ước đặt tên, sinh clip bằng Blender, import Unity, ngân sách, hạ chất lượng theo nhiệt, kiểm thử và gate duyệt |

**Dữ liệu máy đọc:** [animation_specs.json](../../../GameData/GCD-1.0/animation_specs.json), kiểm chéo bằng `node GameData/GCD-1.0/validate-animation.mjs` (rig khớp `families.json`, marker trúng `basic_attacks.json`/`skills.json`, thời lượng khớp `audio_vfx.json`, xương trong giới hạn D21).

**Liên quan:** [Art bible](../02-World-Art-Audio/ART_BIBLE.md) · [D22 Âm thanh](../02-World-Art-Audio/D22-Audio.md) · [D21 hiệu năng](../03-Tech/D21-Interface-Detail.md) · [D13 Chiến đấu](../01-Gameplay/D13-Combat.md) · [DIR.01](../00-Product/DIR-2026-12-06-Direction.md) · [Kế hoạch sản xuất](../05-Production/PRODUCTION_PLAN.md) · UX05 Design System (motion token UI, thư mục `06-UX-UI`, PR #48).

## Các câu đã chốt
Toàn bộ phương án kỹ thuật (kiểu rig, Animator, giảm tần số, nén, hitstop, hạ chất lượng khi nóng…) chốt ở [AN09](AN09-Research-Decisions.md) kèm nguồn nghiên cứu.
| # | Câu hỏi | Đề xuất |
|---|---|---|
| AN.Q1 | Thêm 3 rig địch (côn trùng nhiều chân, golem, linh thể) hay chỉ dùng lại rig rồng | **Đã chốt 2026-12-06: thêm 3 rig** (Duy Anh chọn) |
| AN.Q2 | Làm 3 clip mở rộng (vui, mệt, chiến thắng) trong P1 hay để sau | **Đã chốt: làm trong P1** ([AN09](AN09-Research-Decisions.md)) |
| AN.Q3 | Dực long bay, Hải long bơi trên đảo | **Đã chốt: bản đầu chỉ đi bộ; bay/bơi sau P1** ([AN09](AN09-Research-Decisions.md)) |


## Đếm phạm vi sản xuất

10 rig (6 rồng, 3 địch, 1 người); `animation_specs.json` có 25 định nghĩa clip cơ sở; `animation_clip_specs.json` có 78 brief dẫn xuất theo họ (13 × 6); `animation_keyframes.json` có 49 clip keyframe mở rộng (20 AN11 + 29 AN12). Không cộng brief dẫn xuất thành clip mới hoặc nhân tất cả clip với tất cả rig. Backlog theo phase và rig tương thích; chưa có asset runtime.
