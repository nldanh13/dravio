# D22 — Âm thanh và trải nghiệm nghe

**Đặc tả bottom-up 2026-12-05 | 50 quyết định được ủy quyền.** Giữ 547 quyết định trước đó trên main. Số liệu mới là baseline thử nghiệm D24; chưa triển khai, chưa kiểm thử runtime.

## Luồng, phụ thuộc và ngoại lệ

Luồng: gameplay event hợp lệ hoặc Unity visual event → audio router → ưu tiên/mixer → pool source → release; không có dữ liệu audio ảnh hưởng kết quả. Ngân sách clip/voice là tiêu chí thử nghiệm. Kiểm thử mute hoàn toàn vẫn chơi được, audio không chạy vô ích khi app nền. 

## Truy vết luật gameplay và kỹ thuật
|ID|Chọn|Quyết định|
|---|---|---|
|D22.01|Ủy quyền|Âm thanh phục vụ cảm giác đảo sống động, rồng có cá tính và chiến đấu dễ đọc; không bắt buộc nghe mới chơi được.|
|D22.02|Ủy quyền|Nhạc nền đảo yên bình, nhạc khám phá và chiến đấu riêng; không nhạc thương mại chưa có quyền.|
|D22.03|Ủy quyền|Dùng nhạc gốc hoặc thư viện có license phù hợp, lưu chứng từ/nguồn; không nhúng file không rõ quyền.|
|D22.04|Ủy quyền|Mỗi context chọn một track hoặc layer nhẹ; crossfade giữa đảo/map/trận, tránh phát nhiều track cùng lúc.|
|D22.05|Ủy quyền|Nhạc đảo có biến thể ngày/đêm nhẹ, không phụ thuộc dữ liệu người chơi khác.|
|D22.06|Ủy quyền|Âm biển, gió, lá, chim giả tưởng và tiếng lửa là ambient loop; giới hạn layer theo chất lượng.|
|D22.07|Ủy quyền|Mưa/phong cảnh skin dùng ambient phù hợp, tắt mưa ở quality thấp nếu tải cao; không tăng lợi thế.|
|D22.08|Ủy quyền|Mỗi loài rồng có nhóm tiếng gầm, thở, vui, mệt; reuse clip theo pitch nhẹ và kích thước.|
|D22.09|Ủy quyền|Tuổi rồng đổi pitch/timbre phù hợp, tiến hóa có motif riêng nhưng không ngụ ý đổi kích thước.|
|D22.10|Ủy quyền|Tiếng no/đói/mệt chỉ phản ánh trạng thái đã biết, không spam cảnh báo hoặc tạo buff.|
|D22.11|Ủy quyền|Thủ lĩnh tương tác rồng có foley nhẹ, không âm phần thưởng vì không cấp buff/EXP.|
|D22.12|Ủy quyền|Đi bộ/bay/bơi dùng foley vật liệu/phương thức, giới hạn số nguồn nghe đồng thời.|
|D22.13|Ủy quyền|Công trình có âm chọn, hoàn thành, thu hoạch; sản xuất không phát loop to từ mọi nhà.|
|D22.14|Ủy quyền|Thu hoạch tất cả phát một cue tổng hợp, không 9 hiệu ứng cùng lúc.|
|D22.15|Ủy quyền|Nghiên cứu/ấp/tiến hóa có cue bắt đầu và hoàn thành, không phát khi app đóng.|
|D22.16|Ủy quyền|Tiến hóa đặc biệt có âm kết quả nhẹ, thất bại không dùng alarm gây xấu hổ.|
|D22.17|Ủy quyền|Nâng kỹ năng fail/pity có phản hồi trung tính, không hiệu ứng gần trúng kích thích mua.|
|D22.18|Ủy quyền|UI click/confirm/cancel/error khác nhau, đủ rõ khi âm lượng thấp; không mọi tap đều tiếng lớn.|
|D22.19|Ủy quyền|Combat chia cue chuẩn bị, commit, impact, trạng thái, thắng/thua; đồng bộ event hợp lệ.|
|D22.20|Ủy quyền|Đòn diện rộng nguy hiểm có cue riêng trước impact cùng telegraph visual; không chỉ âm thanh.|
|D22.21|Ủy quyền|Đòn thường reuse theo loài/nhóm, pitch random visual-only, không dùng random audio quyết định damage.|
|D22.22|Ủy quyền|Skill có bộ cue chức năng, không tạo 5 clip mỗi cấp chỉ vì tăng chỉ số; giữ nhận diện D10.|
|D22.23|Ủy quyền|Nguyên tố có sắc thái âm thanh khi hiệu ứng dragon modifier thực sự kích hoạt, không gắn vào mọi skill.|
|D22.24|Ủy quyền|Hồi máu/khiên/khống chế có cue phân biệt, ưu tiên cảnh báo mục tiêu của người chơi.|
|D22.25|Ủy quyền|Rồng gục dùng cue ngắn, không tiếng chết bạo lực; kết quả không mất cá thể.|
|D22.26|Ủy quyền|Boss có motif báo pha, loop nhạc vừa phải; cue quan trọng không bị nhạc lấn.|
|D22.27|Ủy quyền|Rút lui, hết giờ, disconnect có cue trung tính; không lặp âm lỗi mỗi frame.|
|D22.28|Ủy quyền|Phòng thủ/raid report không phát tiếng báo động khi người chơi đang ở tân thủ/trận khác.|
|D22.29|Ủy quyền|Liên minh/chat thông báo âm tắt mặc định hoặc theo preference; không âm mỗi message khi nền.|
|D22.30|Ủy quyền|Shop không nhạc gacha/âm thưởng khi mua; cue xác nhận giao dịch đơn giản.|
|D22.31|Ủy quyền|Mixer có master, music, SFX, ambience, UI; slider riêng và mute tất cả.|
|D22.32|Ủy quyền|Rung/haptic tùy chọn độc lập, dùng ngắn cho confirm/cảnh báo; không bắt buộc.|
|D22.33|Ủy quyền|Giảm chuyển động/tắt âm vẫn nhận đủ chữ, icon và telegraph; không accessibility disadvantage.|
|D22.34|Ủy quyền|App nền/pause giảm hoặc dừng audio; không giữ audio focus gây tốn pin.|
|D22.35|Ủy quyền|Khi cuộc gọi/audio focus bị mất, pause/duck đúng lifecycle; khôi phục không phát lại cue cũ.|
|D22.36|Ủy quyền|Không voice chat alpha; chat text hỗ trợ D16, tránh chi phí/moderation âm thanh.|
|D22.37|Ủy quyền|Không thu microphone hoặc ghi âm người chơi; không yêu cầu quyền không cần thiết.|
|D22.38|Ủy quyền|Spatial audio 3D đơn giản cho rồng/công trình gần, stereo UI/nhạc; không mô phỏng âm học nặng.|
|D22.39|Ủy quyền|Giới hạn baseline 16 nguồn âm đồng thời low, 24 medium/high; ưu tiên combat cue/UI quan trọng.|
|D22.40|Ủy quyền|Pool AudioSource, không instantiate/destroy theo mỗi event; cull distant sound theo camera.|
|D22.41|Ủy quyền|Clip ngắn preloaded có ngân sách, track dài stream/cache phù hợp; không tải mọi pack skin vào RAM.|
|D22.42|Ủy quyền|Âm chất lượng thấp giảm sample/voice count/ambience, không giảm cue gameplay.|
|D22.43|Ủy quyền|Loudness mục tiêu nhất quán, tránh clipping và peak bất ngờ; đo trên loa điện thoại/tai nghe.|
|D22.44|Ủy quyền|Asset ID/version trong catalog Unity; server chỉ event/ID trạng thái, không stream audio theo mạng mỗi giây.|
|D22.45|Ủy quyền|Localization âm giọng nếu có trong tương lai là package tùy chọn, text vẫn đủ; alpha không lồng tiếng dài.|
|D22.46|Ủy quyền|Test âm ở mọi quality, 40 rồng, trận AoE, pause/resume, mute, loa/tai nghe, mất mạng.|
|D22.47|Ủy quyền|Kiểm tra license toàn bộ track/clip và ngân sách size trước build; asset chưa duyệt không đưa vào release.|
|D22.48|Ủy quyền|Alpha cần 1 nhạc đảo, 1 battle, ambient biển/gió, 10–20 cue cơ sở; mở rộng theo chất lượng thực tế.|
|D22.49|Ủy quyền|Tiêu chí release: không clipping, không lỗi focus, cue quan trọng nghe rõ ở volume vừa, không tụt FPS do âm.|
|D22.50|Ủy quyền|D22 chỉ đặc tả âm thanh, không tạo file nhạc/asset thật hoặc dùng dịch vụ trả phí.|

## AUDIO_LICENSED_V1
Ưu tiên thu âm/asset thiết kế có quyền thương mại, code làm mixer/pitch/priority/spatial; procedural chỉ prototype hoặc cue phù hợp sau duyệt nghe. Alpha giữ 1 track đảo, 1 battle, ambient biển/gió, 10–20 cue; 24 cue C29 là backlog. Thư viện ứng viên Sonniss, Freesound (ưu tiên CC0, CC BY có attribution, không NC), Kenney; verify từng file và quyền phân phối bản build/repo, không mua/tải trước duyệt. Ngân sách 0–120 USD là giả định. [QUALITY_GATE_V2](../00-Product/QUALITY-GATE-V2.md).
