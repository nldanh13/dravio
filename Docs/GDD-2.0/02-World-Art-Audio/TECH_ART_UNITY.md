# TECH_ART_UNITY — Technical Art, Shader và Ánh sáng

Nguồn: gói bổ sung dravio-bo-sung-tai-lieu-v1.zip do chủ dự án cung cấp. Candidate P1, không phải asset hoặc Unity code được duyệt. Đọc theo CURRENT, ART_BIBLE, perf_budgets, animation_specs, FEASIBILITY §4 và UX10 camera. Số dưới đây là mục tiêu thiết kế cần đo trên thiết bị, không thay các giới hạn đã pin.

## 1. URP Mobile

Mobile 3D Forward Renderer, 3 tier. perf_budgets là authority; mid mặc định 1.0, 30 fps (60 tùy chọn), thử 0.90 nếu tải/nhiệt cần. Low 3GB Adreno610/Mali-G52 30fps scale .75; high 60fps scale1. Không hứa đạt draw call hoặc FPS nếu chưa đo.

| Budget thử | Low | Mid | High |
|---|---|---|---|
| MSAA | off | 2x | 4x |
| Shadow | blob, no realtime | hard 1 cascade 1024 | soft 2 cascade 2048 |
| Post | LUT nhẹ, no Bloom/SSAO/DOF | Bloom nhẹ threshold1.2 | Bloom + grading |
| Draw call đảo 40 rồng | ≤90 | ≤140 | ≤200 |
| Dragon tris | LOD2 450 xa, LOD1 1800 vừa | LOD1/LOD0 4500 | LOD0 4500 |

Nếu ART_BIBLE hoặc rig/asset budget chặt hơn, giữ budget chặt hơn. Các mesh/LOD và 40 rồng phải đo p95 frame, memory, nhiệt, camera 120s theo perf_budgets. Không tự tăng budget để cứu art.

## 2. Shader và nhận diện

Dravio/StylizedDragonURP: 2-band toon ramp, rim mỏng; cùng họ tối đa 1–2 atlas/material, texture 1024² ASTC6x6 ứng viên. Benchmark SRP Batcher và instancing riêng; không giả định skinned mesh tự instancing hay MaterialPropertyBlock tương thích SRP Batcher. Hit flash dùng property/pool không clone material mỗi hit; reset khi release. Dravio/StylizedEnvURP: baked lightmap hoặc vertex color + gradient fog; mặt biển một plane UV scroll 2 lớp và foam depth/vertex alpha, no realtime reflection probe. 9 nguyên tố qua icon/vòng chân unlit, shape+color, màu loài thắng màu thân. No shader đổi stat/hitbox.

## 3. Ngày đêm 120 phút

| Phút | Light color/intensity | Ambient | Emission |
|---|---|---|---|
| 0–25 Dawn | #FFD2A1 / .95 | #8FA8C8 | .25→0 |
| 25–75 Day | #FFF8EB / 1.15 | #A8D0F0 | 0 |
| 75–95 Dusk | #FF9B6A / .90 | #6E6A9E | 0→.6 |
| 95–120 Night | #6A86C8 / .55 | #263459 | .85 |

Color.Lerp giữa keyframes theo chu kỳ visual, wrap cuối→đầu; dawn góc25°, tránh đỏ quá gắt, độ sáng đêm .55 candidate, cue unlit và accessibility không phụ thuộc đèn. Không thay giờ server, sinh học, production, camera gameplay.

## 4. Import rig

FBX/GLB 1 unit=1m, +Z front, +Y up, scale1 sau transform; pivot rồng giữa chân tiếp đất, công trình tâm footprint (5x5 tâm2.5,2.5), placement vẫn theo grid/rotation authority. Visual normalization FEASIBILITY không scale hitbox theo biological length. Dùng socket canonical animation_specs: sk_mouth, sk_chest, sk_ground, sk_head_top, sk_hit, sk_tail_tip (sk_saddle theo rig). vfx_specs dùng trực tiếp tên sk_* (sk_mouth, sk_chest, sk_ground). Bảng `socket_aliases` chỉ để đổi tên khi nhập tài liệu cũ: socket_mouth→sk_mouth, socket_chest→sk_chest, socket_overhead_hp→sk_head_top (offset hiển thị .4m candidate), self_root/target_root→sk_ground, target_chest→sk_chest, target_ground từ event; không viết tên socket_* mới. socket_wings tùy rig, không bắt buộc hoặc đổi skeleton. Trần xương theo LOD là [40, 20, 10] theo `animation_specs.bone_limits_by_lod`, và không rig nào vượt `bones_by_lod` của chính nó. Check socket tồn tại ở mọi LOD hoặc fallback hiển thị an toàn, không tự đổi combat position. Test low-memory, repeated load/release, colorblind, day/night, 5v5 và full island. Chưa thực thi Unity.
