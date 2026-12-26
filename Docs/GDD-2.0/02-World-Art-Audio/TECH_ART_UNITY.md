# TECH_ART_UNITY — Technical Art, Shader và Ánh sáng

Nguồn: gói bổ sung wings-bo-sung-tai-lieu-v1.zip do chủ dự án cung cấp. Candidate P1, không phải asset hoặc Unity code được duyệt. Đọc theo CURRENT, ART_BIBLE, perf_budgets, animation_specs, FEASIBILITY §4 và UX10 camera. Số dưới đây là mục tiêu thiết kế cần đo trên thiết bị, không thay các giới hạn đã pin.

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

WingsToLight/StylizedDragonURP: 2-band toon ramp, rim mỏng; cùng họ tối đa 1–2 atlas/material, texture 1024² ASTC6x6 ứng viên. Benchmark SRP Batcher và instancing riêng; không giả định skinned mesh tự instancing hay MaterialPropertyBlock tương thích SRP Batcher. Hit flash dùng property/pool không clone material mỗi hit; reset khi release. WingsToLight/StylizedEnvURP: baked lightmap hoặc vertex color + gradient fog; mặt biển theo §2.1 (Low không đọc scene depth, bọt dùng dải mesh tĩnh). 9 nguyên tố qua icon/vòng chân unlit, shape+color, màu loài thắng màu thân. No shader đổi stat/hitbox.

### 2.1 Biển stylized — Low Android RAM 3 GB

Quyết định thiết kế: ưu tiên mặt biển phẳng, màu và chuyển động giả lập, không mô phỏng chất lỏng. Giữ camera đảo và chu kỳ 120 phút theo baseline. Không có thay đổi sinh học, địa hình gameplay hoặc mạng. Đây là đặc tả art/client, chưa có shader/asset/benchmark Unity.

| Thành phần | Low — mục tiêu thiết kế |
|---|---|
| Mặt biển | Một quad 4 đỉnh, 2 tam giác, một material shared, một pass Unlit Opaque (ZWrite On, ZTest LEqual, Cull Back); nằm dưới đảo và bao đủ frustum ở mọi zoom hợp lệ |
| Vân nước | Hai UV scroll chéo ngược hướng trên cùng một texture seamless grayscale 256×256 hoặc 512×512 nếu kiểm chứng aliasing cần; 2 samples/fragment, repeat, mipmaps, ASTC/ETC2 tùy thiết bị, không normal map |
| Màu | _ShallowColor và _DeepColor; day/night controller nội suy hai màu theo giờ visual hiện hành; dùng mask bờ bake vào dải bờ, không suy ra độ sâu từ camera depth |
| Bọt bờ | Một dải mesh tĩnh đi theo silhouette chân đảo ở mặt nước, UV.x dọc bờ, UV.y ngang bờ; một material/pipeline pass, không ParticleSystem |
| Shadow | Cast Off, Receive Off, không ShadowCaster pass, không sample shadowmap |
| Chi phí | Mục tiêu ≤2 draw/pass cho biển+bờ trong camera chính (không tính render pass chung), ≤256 tam giác toàn dải bờ nếu đủ silhouette; không hứa GPU time từ số tam giác |

Shader mặt biển: UV world XZ hoặc UV cố định theo mesh để pattern không trượt theo camera; hai offset tốc độ ví dụ (+0.018,+0.011), (−0.013,+0.020) UV/s với scale khác nhau (candidate). Tính offset bằng _Time.y, wrap thời gian/UV phù hợp để tránh mất precision ở phiên dài; dùng float cho UV/time và half cho màu khi phù hợp GPU. Mix nhẹ hai vân làm sáng/tối nước, không flicker, không thêm đèn. Màu nước sâu từ palette, nông từ dải bờ mask bake/vertex color (quad 4 đỉnh không thể tự biểu diễn hình dạng bờ phức tạp). Không sample thêm scene color/depth để tạo vùng nông. Tắt animate khi reduced motion/thermal fallback; không ảnh hưởng thời gian server.

Dải bờ: bake mesh theo đường bờ art, không mỗi frame raycast hoặc rebuild; không intersect gây z-fighting, giữ độ rộng world-space hợp lý và mipmap khi zoom xa. Ví dụ UV.y distance mask với biên smoothstep và offset 0.06*sin(2π*t/3.5 + phase theo UV.x); texture bọt tùy chọn dùng chung atlas, không displacement hình học. Co giãn **dải màu/alpha trong shader**, không dịch mesh. Nền nông→sâu và bọt trong cùng dải; ưu tiên opaque gradient match với biển, nếu cần alpha blend chỉ một dải hẹp, ZWrite Off, ZTest LEqual, kiểm thứ tự so với đảo/UI và overdraw. Không dùng nhiều lớp trong suốt phủ toàn màn hình. Nếu không đạt chất lượng/hiệu năng, giảm mật độ đỉnh, dùng border bake hoặc bọt tĩnh, không bật particle.

Low cấm riêng mặt biển: Planar Reflection/camera phụ/reflection probe realtime; refraction, _CameraOpaqueTexture, _CameraDepthTexture, Scene Color/Scene Depth; depth foam/soft particles; tessellation, high-density grid, vertex displacement; nhận/đổ bóng. Low URP Asset/camera không yêu cầu Opaque/Depth Texture vì biển; rà các renderer feature/overlay khác trước khi tắt camera textures toàn cảnh. Depth Texture có thể cần depth copy hoặc prepass tùy URP/render path, không đồng nghĩa luôn sao chép toàn bộ màu khung hình. Planar reflection thường thêm render scene nhưng chi phí phụ thuộc culling/resolution; không cam kết đúng gấp đôi. Mặt biển ít đỉnh vẫn có thể fill-rate bound khi phủ màn hình: đo fragment sampling, overdraw, GPU bandwidth, không gọi bọt mesh là miễn phí. Giữ mid/high cùng asset mặc định, chỉ nâng chất lượng nếu có ngân sách và phê duyệt; không tự bật reflection/refraction ở tier khác.

Day/night: chỉ cập nhật _ShallowColor, _DeepColor theo palette nội suy trên shared material/global của biển, không clone material hoặc rebuild texture/mesh khi đổi giờ. Dùng timeline 120 phút server-derived hiện hành từ biology_rules; bảng §3 là palette art candidate, không dùng để thay thời lượng phase. Không sinh thêm request. Wave phase local cosmetic; không cần đồng bộ giữa UID.

Nghiệm thu (target ứng viên, chưa đo): Low RAM3GB Android10, Adreno610 và Mali-G52; 30fps, render scale0.75, HQ25/64×64/40 rồng/max buildings. A/B cùng build, resolution, camera path120s theo perf_budgets: nước tĩnh (cùng silhouette/màu) vs 2-scroll+foam, 3 lượt mỗi thiết bị/tier, 15 phút soak nhiệt candidate; kiểm cả bình minh/ngày/hoàng hôn/đêm, zoom min/max, pan/focus/UI, pause/resume. Ghi CPU/GPU frame time p50/p95/p99, over34ms/50ms, memory peak, draw/pass, thermal; mục tiêu incremental GPU p95 ≤1ms nếu GPU timing có sẵn, không thay tiêu chí toàn game đã pin. Dùng Frame Debugger/Render Graph hoặc GPU capture xác nhận không có extra depth/color copy, reflection camera, shadow pass do biển tạo ra; nếu GPU timing không hỗ trợ báo unavailable. Nếu fail: một UV sample → bọt tĩnh → nước tĩnh; giữ silhouette và palette, không tăng budget. Không tuyên bố 30 FPS đã đạt chỉ từ design/CI.

Tài liệu kỹ thuật: [Unity URP mobile/tile-based optimization](https://docs.unity3d.com/Manual/xr-untethered-device-optimization.html) (nguyên lý copy texture/bandwidth; ngữ cảnh XR, cần đo Android riêng).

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
