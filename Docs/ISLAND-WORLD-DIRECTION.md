# Định hướng đảo cá nhân và thế giới chung — đề xuất triển khai

Yêu cầu người dùng: camera đảo chính mặc định khoảng 70%, kéo trong đảo; thu nhỏ hết cỡ hoặc nút Thế giới đưa người chơi ra bản đồ chung kiểu game chiến thuật. Thế giới chứa đảo của các tài khoản, điểm tài nguyên và điểm khám phá.

## Ranh giới hiện tại

- [CURRENT](CURRENT.md) là nguồn quyền P1. P2/P3 vẫn tắt, không mở thêm endpoint, tài nguyên, phần thưởng, giao tiếp giữa UID hoặc production trong đợt này.
- [UX10](GDD-2.0/06-UX-UI/UX10-Camera-2.5D.md) giữ camera 3D góc cố định và bản đồ 2.5D nhẹ; thông số 70% là chuẩn UX thử nghiệm, không phải tỷ lệ diện tích màn hình.
- [D15](GDD-2.0/01-Gameplay/D15-WorldMap.md) định nghĩa Region → Chunk → POI → RouteEdge, vị trí đảo nhà ổn định và quyền xem tọa độ theo nhu cầu gameplay.
- Client hiện có đảo cá nhân, chuyển cảnh zoom và 24 POI tĩnh P2 dev preview; không có dữ liệu đảo của UID khác hay dịch vụ thế giới chung. Không trình bày preview là multiplayer thật.

## Trình tự đề xuất

| Giai đoạn | Nội dung | Điều kiện nghiệm thu |
|---|---|---|
| A — đảo P1 | Camera giới hạn theo footprint màn hình; mặc định 70%; địa hình, mô hình, lưới theo ngữ cảnh, preview công trình; cảnh tĩnh khi giảm chuyển động | Unity EditMode/PlayMode, máy ngang 16:9 và màn rộng, tutorial không bị chặn, kéo/đặt không thay quyền hoặc tọa độ server |
| B — chuyển tầng dev | Zoom ra và về đảo, giữ tiêu điểm; UI map cuộn và chọn; hiển thị đảo nhà/mỏ từ catalog hiện tại | Không chuyển khi đặt, dialog, tutorial, P2 tắt; không mất tiến trình; không tự gửi đoàn |
| C — map chunk đọc thử nghiệm | Giao diện dữ liệu chunk với version, ID ổn định, cache giới hạn, vùng thấy + đệm; chỉ tải thay đổi theo viewport, hủy kết quả cũ; dữ liệu mẫu phải có nhãn dev | Cổng riêng được duyệt trước khi bổ sung contract; kiểm thử cạnh chunk, snapshot cũ, bộ nhớ, không bật release |
| D — thế giới chung | Backend cấp vị trí đảo và lưu UID↔đảo; server cấp quyền xem, dữ liệu công khai tối thiểu (không lộ kho/tài khoản); mỏ/POI từ catalog có version | Migration/contract được duyệt, kiểm thử cách ly UID và quyền xem, không giả danh người chơi thật |
| E — hành trình | Rồng bay theo graph và server ETA; stock, quyền khai thác và claim nguyên tử, fog theo tài khoản | Theo D15/D11 và gate P2; kiểm thử tranh chấp, offline, replay, không stock âm/claim trùng |
| F — xã hội/PvP | Thăm đảo, liên minh, cạnh tranh theo quyền | Chỉ khi cổng pha tương ứng được duyệt; không tự mở PvP |

## Thiết kế hiển thị

Đảo cá nhân giữ tọa độ lưới gameplay; không cho vật trang trí ảnh hưởng collider, kết quả đặt hay chi phí. Bản đồ chung dùng lớp 2.5D; zoom/pan không tải toàn bộ đảo 3D của các tài khoản. Khi quay về, phục hồi camera đảo cá nhân. Các phép đọc và hành động phải phân biệt rõ snapshot/preview với dữ liệu backend đã xác thực.

Không thay đổi catalog/manifest/freeze lock bằng tài liệu định hướng này. Các đề xuất C–F chưa phải contract, quyền triển khai production hay tuyên bố tính năng đã hoạt động.
