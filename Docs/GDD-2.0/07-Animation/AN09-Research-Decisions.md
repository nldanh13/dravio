# AN09 — Nghiên cứu tham khảo và các phương án đã chốt

**Trạng thái:** đã chốt theo ủy quyền của Duy Anh (2026-12-06: "Bạn hãy chốt các phương án giúp"). Mỗi quyết định ghi nguồn và lý do; số đo thật ở bước A0 trên máy hạng thấp có thể đổi lại quyết định nào ghi "đo lại ở A0".

Nhãn nguồn: **[Nền tảng]** tài liệu chính thức của Unity hoặc Android · **[Nghiên cứu]** sách, bài nói GDC/SIGGRAPH, bài phân tích của người làm game · **[Suy luận]** áp dụng của Wings to Light, chưa có số đo riêng.

---

## 1. Người làm game xử lý animation như thế nào

### 1.1 Nguyên tắc chuyển động trong game
| Nguồn | Họ làm gì | Wings to Light áp dụng |
|---|---|---|
| Jonathan Cooper, *Game Anim: Video Game Animation Explained*, chương 12 nguyên tắc ([Game Developer trích](https://www.gamedeveloper.com/production/the-12-principles-of-animation-in-video-games)) **[Nghiên cứu]** | Đà chuẩn bị (anticipation) ngắn thì đòn nhẹ bẫng, dài thì nhân vật chậm phản hồi. Đòn của **địch** cố ý chuẩn bị lâu (telegraph) để người chơi kịp đọc; đòn càng mạnh chuẩn bị càng lâu. Pha lắng (follow-through) ít ràng buộc gameplay hơn nên là chỗ thêm "trọng lượng". Hành động phải phóng đại ("plusing") và có bóng đen rõ để đọc được từ xa | Đòn thường của rồng chuẩn bị 0,4 s cố định theo dữ liệu (`basic_attacks.json`); boss chuẩn bị 1,5–2,0 s. Trọng lượng của Thạch long đặt ở pha lắng (6 khung), không kéo dài pha chuẩn bị. Tư thế chính phải đọc được bằng bóng đen (AN07 §14) |
| Bài phân tích hitstop của critpoints ([nguồn](https://critpoints.net/2017/05/17/hitstophitfreezehitlaghitpausehitshit/)) **[Nghiên cứu]** | Dừng hình ngắn đúng lúc trúng đòn để người chơi kịp thấy đòn đã trúng và cảm thấy lực. Street Fighter 2 dừng cả hai nhân vật khoảng 10 khung; thiếu hitstop (Dark Souls 2) thì đòn khó nhận ra | Giữ tư thế đánh 2 khung ở `ev_contact` (AN07 §6). Vì trận là phát lại có thời gian cố định, hitstop **chỉ dừng tư thế, không dừng đồng hồ trận** và nằm sẵn trong clip |
| Hướng dẫn đi bốn chân ([Game Developer: Animating four-legged beasts](https://gamedeveloper.com/art/animating-four-legged-beasts)) **[Nghiên cứu]** | Thứ tự đặt chân: sau trái → trước trái → sau phải → trước phải. Hông và ngực như hai quả bóng nảy lệch pha, đầu là quả bóng thứ ba. Chu kỳ phải đối xứng, nếu không bước đi bị giật; chân đi theo đường cong, không đi thẳng | AN07 §2.1 dùng đúng thứ tự này và cho ngực thấp nhất lệch 25 % chu kỳ so với hông; script sinh clip kiểm tra đối xứng hai nửa chu kỳ |

### 1.2 Animation bằng code và ít keyframe
| Nguồn | Họ làm gì | Wings to Light áp dụng |
|---|---|---|
| David Rosen (Wolfire), GDC 2014 *Animation Bootcamp: An Indie Approach to Procedural Animation* ([GDC Vault](https://gdcvault.com/play/1020049/Animation-Bootcamp-An-Indie-Approach)) **[Nghiên cứu]** | Dùng các kỹ thuật procedural đơn giản để có chuyển động mượt và phản hồi với **rất ít keyframe** (Overgrowth, Receiver) | Mỗi clip của Wings to Light chỉ là vài tư thế khóa + đường cong easing, sinh bằng script (AN05 §2, AN07) |
| Rain World ([Unity blog](https://unity.com/blog/exploring-procedural-design-rain-world)) **[Nghiên cứu]** | Hơn 100 sinh vật dựng bằng code; tay chân, đuôi của nhân vật chính hoàn toàn procedural; tác giả: "code is how you make things move in a computer game" | Xác nhận hướng "Claude viết code sinh animation" khả thi cho một đội nhỏ. Wings to Light không chạy vật lý thời gian thực (máy yếu), chỉ sinh keyframe trước |
| Chris Hecker và cộng sự, *Real-time Motion Retargeting to Highly Varied User-Created Morphologies* (Spore, SIGGRAPH 2008, [DOI](https://doi.org/10.1145%2f1360612.1360626)) **[Nghiên cứu]** | Viết animation một lần ở dạng ngữ nghĩa ("đưa miệng tới mục tiêu", "chân chạm đất") rồi áp lên sinh vật hình dạng bất kỳ | Wings to Light đơn giản hơn: 6 rig cố định, nhưng giữ ý tưởng "một mô tả, nhiều loài": tham số dáng theo loài (AN01 §5) thay vì clip riêng |
| Dragon Up (East Side Games, [bài viết](https://www.eastsidegames.com/?p=1698)) **[Nghiên cứu]** | Game nuôi rồng: mỗi con rồng trông khác nhau nhưng thiết kế đủ giống để **dùng chung một bộ animation**; bỏ tay chân để đơn giản hóa | Khớp lựa chọn 6 rig dùng chung cho 30 loài và 210 biến thể của Wings to Light |

### 1.3 Trận đấu tính trước, phát lại như video
| Nguồn | Họ làm gì | Wings to Light áp dụng |
|---|---|---|
| Devlog *Pre-calculated battles & time controls* ([itch.io](https://itch.io/devlog/1180973/pre-calculated-battles-time-controls.amp)) **[Nghiên cứu]** | Mô phỏng trọn trận trước, ghi lại rồi "phát lại như video"; cho đổi tốc độ, tua. HUD vẽ từ dữ liệu ghi lại chứ không hỏi thực thể đang chạy; đạn tính đường bay để tới đúng điểm đã định | Giống DIR.01. Chốt: thanh HP, số sát thương, biểu tượng trạng thái đọc từ nhật ký theo tick, không từ trạng thái animation; đạn bắn sớm để chạm đúng tick (AN04 §4.1) |
| Riot Games, loạt bài *Determinism in League of Legends* ([Riot](https://www.riotgames.com/en/news/determinism-league-legends-implementation)) **[Nghiên cứu]** | Tách mô phỏng xác định khỏi phần trình bày để phát lại chính xác | Mô phỏng ở máy chủ (D13 chi tiết), Unity chỉ trình bày; animation không bao giờ ghi ngược vào kết quả |

### 1.4 Hiệu năng animation trên điện thoại
| Nguồn | Nội dung | Wings to Light áp dụng |
|---|---|---|
| Unity Manual, *Mecanim performance and optimization* ([Unity](https://docs.unity.com/en-us/engine/6000.6/manual/animation-section/animation-mecanim/mecanim-peformanceand-optimization)) **[Nền tảng]** | Curve scale đắt hơn xoay/tịnh tiến, tránh dùng; curve hằng số rẻ. Giữ ít layer; layer có trọng số 0 thì bỏ qua. Rig Generic không dùng root motion thì đừng đặt root bone. Dùng hash thay chuỗi. Đặt Culling Mode `Cull Completely` và tắt `Update When Offscreen` | Không curve scale (AN01 §4). Chỉ 2 layer (trạng thái + `hit` additive), layer `hit` về trọng số 0 khi rảnh. Không root motion. Tham số Animator gọi bằng hash |
| Unity `AnimatorCullingMode` ([Unity](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/animatorcullingmode)) **[Nền tảng]** | `AlwaysAnimate`, `CullUpdateTransforms` (vẫn chạy state machine, không ghi transform khi khuất), `CullCompletely` (tắt hẳn khi khuất) | Rồng và quái: `CullCompletely`. Rồng đang trong chuỗi ấp nở/tiến hóa có camera nhìn: không bị ảnh hưởng vì luôn trong khung |
| Unity Manual, *Modeling characters for optimal performance* ([Unity](https://docs.unity3d.com/es/current/Manual/ModelingOptimizedCharacters.html)) **[Nền tảng]** | Một Skinned Mesh Renderer mỗi nhân vật (nhiều mesh skin có thể gấp đôi thời gian render); 2–3 material; thêm 15 xương vào rig 30 xương làm tăng 50 % phép tính ở Generic; tối đa 4 xương/đỉnh | Mỗi rồng 1 Skinned Mesh Renderer; mô-đun tiến hóa gộp vào mesh khi build hoặc gắn cứng (không skin); tối đa 2 material (thân + mắt). Xương giữ ở 18–33 |
| Unity Learn, *Rig Optimization for Mobile* ([Unity Learn](https://learn.unity.com/tutorial/rig-optimization-for-mobile)) **[Nền tảng]** | Giảm xương và skin weight trong phần mềm dựng; nhân vật nền dùng animation đơn giản hơn nhân vật chính. Coi `Optimize Game Objects` là lựa chọn cuối | Xem quyết định AN-D05 |
| Thảo luận Unity về cập nhật Animator thủ công ([Unity Discussions](https://discussions.unity.com/t/prevent-animator-from-auto-updating/633734)) **[Nghiên cứu]** | Có thể tắt Animator rồi gọi `Animator.Update(dt)` để giảm tần số, nhưng cập nhật thủ công chạy **đơn luồng**, mất lợi thế Unity chia Animator ra nhiều nhân; gộp 800 Animator vào một PlayableGraph còn chậm hơn | Xem quyết định AN-D04: không mặc định giảm tần số thủ công |
| Animancer, so sánh hiệu năng với Mecanim ([Kybernetik](https://kybernetik.com.au/animancer/docs/introduction/mecanim-vs-animancer/performance)) **[Nghiên cứu]** | Hệ dựa trên Playables nhanh hơn Animator Controller khoảng 5 % với 100 nhân vật; khác biệt thực tế "cực nhỏ"; loại rig ảnh hưởng nhiều hơn (Generic rẻ hơn Humanoid) | Xem quyết định AN-D03 |
| Unity blog, *Animation Instancing for SkinnedMeshRenderer* ([Unity](https://blog.unity.com/engine-platform/animation-instancing-for-skinnedmeshrenderer)) **[Nền tảng]** | Nướng animation vào texture, skin trên GPU: iPhone 6 từ khoảng 150 lên 900 nhân vật ở 30 FPS; không hỗ trợ chuyển tiếp và layer, tốn thêm bộ nhớ texture, là giải pháp thử nghiệm | Xem quyết định AN-D06 |
| Space Ape, *Crowd Rendering on mobile with Unity* ([Medium](https://medium.com/spaceapetech/crowd-rendering-on-mobile-with-unity-b14745126a2a)) **[Nghiên cứu]** | Đám đông hàng nghìn người dùng sprite 2D billboard gộp một draw call vì mesh skin 3D quá đắt | Chỉ dùng cho thứ ở rất xa nếu sau này cần (ví dụ đám đông khán giả sự kiện); không dùng cho rồng |
| Nicholas Frechette, *Animation Compression: Unity 5* ([blog](https://nfrechette.github.io/2017/01/30/anim_compression_unity5)) **[Nghiên cứu]** | "Optimal" là mặc định hợp lý; ngưỡng sai số áp cho cả bộ xương nên dễ gây trượt chân; phải kiểm tra trượt chân sau khi nhập | Xem quyết định AN-D07 |
| Unity Animation Rigging trên máy yếu ([Unity Discussions, Quest 2](https://discussions.unity.com/t/performance-of-animation-rigging-is-very-rough-on-quest-2/859595)) **[Nghiên cứu]** | Người dùng báo hiệu năng IK runtime nặng trên thiết bị di động | Xem quyết định AN-D02 |
| Android, *Best practices for ADPF* ([Android](https://developer.android.com/games/optimize/adpf/best-practices-adpf)) **[Nền tảng]** | Hạ chất lượng từng bước nhỏ, tách từng thiết lập, chuyển dần qua vài khung; có công tắc cho người chơi (mặc định bật); thử phiên dài từ 15 phút | Xem quyết định AN-D09 |
| Netmarble, *Game of Thrones: Kingsroad* dùng ADPF ([Android](https://developer.android.com/stories/games/netmarble-got-adpf)) **[Nền tảng]** | Độ phân giải là đòn bẩy nhiệt lớn nhất; headroom trung bình giảm từ 1,04 xuống 0,92 và không vượt 1,0; FPS ổn định 50–60 thay vì 40–56 | Animation không phải thứ hạ đầu tiên khi nóng (AN-D09) |

---

## 2. Các phương án đã chốt

| Mã | Câu hỏi | Chốt | Lý do và nguồn |
|---|---|---|---|
| **AN.Q1** | Rig riêng cho quái | **3 rig quái** (côn trùng, golem, linh thể) | Duy Anh chọn 2026-12-06 |
| **AN.Q2** | 3 clip mở rộng (vui, mệt, thắng) | **Làm trong P1** | Tâm trạng chỉ thể hiện bằng hình ảnh (D06); cần cho tương tác AN06 và kết trận; thêm khoảng 1 MB |
| **AN.Q3** | Dực long bay, Hải long bơi trên đảo | **Bản đầu chỉ đi bộ; bay/bơi là gói cập nhật sau P1** | Cần đường bay và vùng nước trong D03; mỗi rig thêm 2–3 clip và một hệ di chuyển mới; không cần cho vòng lõi P1 |
| **AN-D01** | Kiểu rig trong Unity | **Generic**, kể cả rig người `HUM`; không Humanoid | Generic rẻ hơn Humanoid (Animancer); rồng không phải người nên Humanoid vô ích; `HUM` không cần chia sẻ animation với asset người khác |
| **AN-D02** | IK và vật lý lúc chạy | **Không dùng** Animation Rigging/IK runtime hay vật lý xương ở P1. Chỉ một lớp "nhìn" viết tay trong `LateUpdate` cho ≤ 10 rồng gần (AN03 §4) | IK runtime nặng trên thiết bị di động; trên đảo phẳng, chân không cần bám địa hình. Xem lại nếu đảo có dốc ở bản sau |
| **AN-D03** | Animator Controller hay Playables/Animancer | **Animator Controller**: 1 controller mỗi rig + Override Controller theo loài | Chênh lệch khoảng 5 %, "cực nhỏ" trong game thật; Animator có công cụ gỡ lỗi trực quan, dễ cho người duyệt |
| **AN-D04** | Giảm tần số animation rồng xa | **Mặc định không giảm thủ công.** Mọi Animator chạy bình thường (Unity tự chia đa luồng) + `CullCompletely`. Chỉ khi đo ở A0 thấy CPU animation > 5 ms với 40 rồng thì bật giảm tần số 15/10 Hz bằng `Animator.Update` thủ công, **chia lượt** (mỗi khung chỉ cập nhật một phần rồng xa) | Cập nhật thủ công chạy đơn luồng nên có thể chậm hơn trên máy nhiều nhân. Số rồng (40) thấp hơn nhiều mức Unity đo được (khoảng 150 nhân vật ở 30 FPS trên iPhone 6). **Đo lại ở A0** |
| **AN-D05** | `Optimize Game Objects` | **Bật cho rồng và quái**, chỉ lộ socket `sk_*`; **tắt cho rig người `HUM`** | Rồng có tới 40 con cùng lúc nên đáng giảm transform; Unity Learn coi đây là lựa chọn cuối nên giữ cách dễ gỡ lỗi cho `HUM` (tối đa 6 người). **Đo lại ở A0**: nếu không thấy khác biệt thì tắt hết cho dễ làm |
| **AN-D06** | GPU animation instancing / texture animation | **Không dùng ở P1** | Không hỗ trợ chuyển tiếp và layer (cần cho `hit` additive), tốn bộ nhớ texture, là giải pháp thử nghiệm; 40 rồng không cần. Giữ làm phương án dự phòng nếu sau này có cảnh trên 100 đơn vị |
| **AN-D07** | Nén clip | **Optimal**; sai số xoay 0,5°, vị trí 0,5 %; **clip `walk` và `carry` dùng ngưỡng chặt hơn (0,2°)**; không curve scale | Optimal là mặc định hợp lý; ngưỡng chung dễ gây trượt chân nên clip có chân chạm đất cần ngưỡng chặt; kiểm tra trượt chân trong QA (AN05 §5) |
| **AN-D08** | Hitstop | **2 khung (0,067 s) ở tốc độ 1×, nằm sẵn trong clip; ở 2× còn 1 khung; ở 4× bỏ.** Chí mạng: 3 khung ở 1× | Hitstop giúp đọc đòn trúng (critpoints); nhưng trận phát lại có đồng hồ cố định nên hitstop chỉ dừng tư thế, không dừng thời gian; ở 4× khung quá ngắn để thấy |
| **AN-D09** | Hạ chất lượng khi máy nóng | **Thứ tự: (1) độ phân giải render, (2) VFX phụ và lớp procedural, (3) tần số animation rồng xa.** Mỗi bước nhỏ, cách nhau ≥ 10 s, chuyển dần qua vài khung. Thêm công tắc "Tự điều chỉnh hiệu năng" trong Cài đặt, mặc định bật | Netmarble: độ phân giải là đòn bẩy lớn nhất; ADPF: bước nhỏ, tách thiết lập, có công tắc. Animation đứng cuối vì ảnh hưởng trực tiếp tới cảm giác "rồng sống" |
| **AN-D10** | HUD trong trận phát lại | **Đọc từ nhật ký theo tick**, không đọc từ trạng thái animation | Cách làm của game tính trận trước; tránh HUD lệch khi đổi tốc độ |
| **AN-D11** | Số Skinned Mesh Renderer và material | **1 Skinned Mesh Renderer, tối đa 2 material** mỗi rồng; mô-đun tiến hóa gộp vào mesh lúc build hoặc gắn cứng không skin | Unity: nhiều mesh skin có thể gấp đôi thời gian render |
| **AN-D12** | Công cụ làm animation | **Script Blender Python sinh keyframe** (bpy, `keyframe_points`), không tay, không mua asset animation ở P1 | Khớp PRODUCTION_PLAN; cách tiếp cận ít keyframe của Rosen và Rain World cho thấy khả thi. Nếu Duy Anh không hài lòng sau A0 thì xem lại theo PRODUCTION_PLAN §3 (mua asset có giấy phép) |

---

## 3. Thay đổi kéo theo trong các tài liệu khác
- [README](README.md): AN.Q2 và AN.Q3 chuyển sang đã chốt.
- [AN03 §5](AN03-State-Machines.md): giảm tần số thủ công chỉ bật khi đo vượt ngân sách (AN-D04).
- [AN05 §3–4](AN05-Pipeline-Performance-QA.md): thiết lập import và thứ tự hạ chất lượng khi nóng theo AN-D05, AN-D07, AN-D09.
- [D21-Detail §7.2](../03-Tech/D21-Interface-Detail.md): dòng "Nhiệt" đổi theo thứ tự AN-D09.
- [AN07 §6](AN07-Dragon-Keyframes.md): hitstop theo tốc độ phát (AN-D08).
- `animation_specs.json`: thêm khối `decisions`, `hitstop_frames_by_speed`, thứ tự hạ chất lượng.
