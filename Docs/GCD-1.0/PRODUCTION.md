# C27–C29 — UI, art, animation, VFX, SFX

[UI screens](../../GameData/ui_screens.json) gồm 30 màn/panel với trạng thái, nút, API dự kiến, feature, feedback và quy ước layout 1920×1080 tham chiếu; không phải pixel tuyệt đối. Landscape safe area, HUD 6 tài nguyên, không có thanh mana. Mỗi nút gọi command server bằng request_id, hiện giá/điều kiện, pending, receipt, lỗi có lý do. Offline chỉ đọc, không gom mutation. Mọi tính năng tắt phải ẩn entry point hoặc giải thích lý do, không cản core. Replay có 1x/2x/4x/skip, không có lệnh tay.

| Màn | Nút chính | Feature |
|---|---|---|
| Đăng nhập | Chơi với khách; liên kết; tiếp tục; xác nhận đổi thiết bị | core |
| Cập đảo | Bỏ qua; tìm trứng; đặt tổ | core |
| Đảo | Thu hoạch; xây; chọn rồng; bố cục; PvE | core |
| Danh mục xây | Chọn công trình; xem giá; đặt ô; xác nhận | core |
| Công trình | Nâng; gán thợ; hủy; hoàn thành; tăng tốc | core |
| Sửa đảo | Kéo; xoay; cất tạm; lưu; hủy | core |
| Kho | Xem bảo vệ; xem lịch sử; đóng | core |
| Đàn rồng | Lọc tuổi/role; chọn; định vị | core |
| Hồ sơ rồng | Cho ăn; phân bổ; giao việc; xem gen; kỹ năng | core |
| Cho ăn | Chọn lượng; xem EXP/no; xác nhận; auto feed | core |
| Lai tạo | Chọn hai cá thể; dự báo; xác nhận; hủy | core |
| Ấp trứng | Chọn trứng; ấp; nhận; xem thời gian | core |
| Tiến hóa | Xem cây; so chỉ số; xác nhận; hủy; xem pity | core |
| Kỹ năng | Học; trang bị; nâng; xác nhận | core |
| Túi đồ | Lọc; xem công dụng; dùng; xác nhận | core |
| Thử thách quanh đảo | Chọn màn; xem thưởng; đội hình | core |
| Đội hình | Đặt 5 vị trí; chọn ưu tiên mục tiêu/kỹ năng; bắt đầu | core |
| Phát lại | 1x; 2x; 4x; bỏ qua; kết quả | core |
| Kết quả | Nhận kết quả; xem log; về đảo | core |
| Hành trình đầu | Đi tới mục tiêu; nhận thưởng; ẩn | core |
| Bách khoa | Xem loài; nguồn; nhận trứng/cuộn | core |
| Cài đặt | Âm thanh; chất lượng; ngôn ngữ; thông báo; hỗ trợ | core |
| Học viện | Cây; chọn slot; nghiên cứu; hủy | P2 |
| Bản đồ | Pan; chọn POI; gửi đoàn; gọi về | P2 |
| Trang bị | Trang bị; chuyển; nâng; khảm | equipment |
| Phòng thủ | Xếp đội; vùng phủ; report | P3 |
| Đột kích | Tìm; xác nhận; xem loot | P3 |
| Liên minh | Tìm; gia nhập; giúp; dự án | P3 |
| Chợ | Đăng; mua; hủy; xem phí | P3 |
| Ngoại hình đảo | Preview; áp dụng; về mặc định | P4 |

[Art assets](../../GameData/art_assets.json) có 423 dòng yêu cầu sản xuất, không phải file 3D thực. Mỗi model có ID, subject, rig, visual brief, LOD/texture/material đề xuất, biến thể và animation; 6 họ dùng rig chung tương thích, scale theo tuổi, không tăng size vì evolution. Mỗi rồng đang ở đảo vẫn có đối tượng 3D; culling chỉ render. LOD 0/1/2 theo khoảng cách và máy. VFX giản lược ở máy yếu nhưng telegraph và kết quả giữ nguyên. 30 loài + 216 hình thái là phạm vi catalog, nên sản xuất theo mốc HQ và ưu tiên tái sử dụng rig/material, không cam kết có đủ model cho alpha.

[Audio assets](../../GameData/audio_assets.json): 57 cue, nhạc/ambient/SFX/voice, thời lượng, mixer, pool, format, license; chỉ phát khi cần, không ảnh hưởng kết quả, mute vẫn chơi được. Kiểm tra rights trước đưa vào build.

**Acceptance:** mọi asset ID resolve hoặc placeholder rõ; không dùng placeholder ở bản phát hành nếu chưa duyệt; thiết bị yếu đo 40 rồng, 5v5, 30 phút thermal, memory peak, reconnect. Chưa có concept art/animation/texture/audio thực tế; catalog là backlog sản xuất.
