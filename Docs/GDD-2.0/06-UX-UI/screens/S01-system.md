# S01–S03, S09–S12 · Khởi động và màn hệ thống (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 A1, A2](../UX08-Element-Inventory.md#a1-boot--w52). Hình: [W52](../wireframes/W52.png)–[W57](../wireframes/W57.png). Luật: [D01-Account-Detail §3–4](../../01-Gameplay/D01-Account-Detail.md), D21.36–37, [UX06 §3](../UX06-States-Feedback-Copy.md#3-mất-mạng-và-phiên).

## 1. S01 `boot`
| Bước | Hiện | Mục tiêu | Khi lỗi |
|---|---|---|---|
| 1 | Logo 160 dp trên nền tĩnh | ≤ 3 giây tới khung đầu | — |
| 2 | Thanh tải (50% rộng, 12 dp) + mẹo ≤ 80 ký tự; kiểm tra phiên bản giao thức | ≤ 1 giây | Cũ → S02 |
| 3 | Làm mới token hoặc tạo khách ẩn danh | ≤ 1 giây | Mạng → "Thử lại" ngay trên màn |
| 4 | `bootstrap` ≤ 200 KB | ≤ 2 giây | Bảo trì → S03; tài khoản chờ xóa → hộp hủy xóa (S56) |
| 5 | Dựng đảo, mờ màn tải 300 ms | đảo tương tác ≤ 6 giây ở lần sau | — |

Thanh tải chia theo bước thật (20/40/60/100%), không giả. Một bước > 10 giây: "Mạng chậm, đang thử lại…" + **Thử lại**. Góc dưới phải: phiên bản + mã người chơi rút gọn (giữ 2 giây để sao chép, dùng cho hỗ trợ khi không vào được game). Lần đầu: sau bước 3 → S04.

## 2. Màn hệ thống L5
Bố cục chung: nền tối phủ toàn màn, minh họa 120 dp, tiêu đề 26 sp, thân 16 sp (tối đa 3 dòng), nút chính 64 dp ở dưới giữa. Không có ×. Back hệ thống: không làm gì (S02, S03, S09) hoặc như nút chính (S12).

| Màn | Tiêu đề | Thân | Nút | Hành vi |
|---|---|---|---|---|
| S02 `force_update` | "Đã có bản mới" | "Cập nhật để tiếp tục chơi. Đảo và rồng của bạn được giữ an toàn." | **Cập nhật** (mở cửa hàng) | — |
| S03 `maintenance` | "Wings to Light đang bảo trì" | "Dự kiến xong lúc {giờ địa phương}." | **Thử lại** · Trang cộng đồng | Tự thử lại mỗi 60 giây; giữa phiên: banner C-19 báo trước 15 phút |
| S09 `session_replaced` | "Tài khoản đang mở ở máy khác" | "Việc đang chạy không bị ảnh hưởng." | **Vào lại trên máy này** | Vào lại → đá phiên máy kia, chạy lại S01 bước 3–5 |
| S11 `offline_full` | "Mất kết nối" | "Kiểm tra mạng rồi thử lại. Việc đang chạy vẫn tiếp tục." | **Thử lại** | Hiện sau 30 giây mất mạng; tự thử lại 5 → 10 → 20 → 30 giây |
| S12 `playtime_limit` | "Hôm nay bạn đã chơi đủ {60} phút" | "Hẹn gặp lại lúc {00:00}." + 3 dòng việc đang chạy và giờ xong | **Đóng game** | Toast cảnh báo ở mốc 30 và 5 phút còn lại; đang trong trận thì cho xong trận (≤ 3 phút) |

## 3. S10 `offline_banner`
Banner vàng 40 dp dưới thanh tài nguyên: "Mất mạng · đang kết nối lại…". Mọi nút ghi đổi nhãn "Chờ mạng" và khóa; đồng hồ vẫn chạy. Kết nối lại: banner lục "Đã kết nối" 2 giây; lệnh đang chờ gửi lại cùng `request_id`.

## 3a. Popup hệ thống cho Closed Testing (chốt 23/12/2026)
Mục này thay bố cục toàn màn ở §2 và banner 3–30 giây ở §3 trên client.

- Mọi popup dùng `SystemCard`: nền tối 55%, thẻ giấy ấm giữa màn, một nút vàng, tối đa một nút phụ kem. Thân tự cuộn khi chữ dài, nút không bao giờ ra ngoài thẻ.
- Mất mạng dưới 3 giây: chỉ có chấm nhỏ ở góc. Từ 3 giây: **Đang nối lại**. Từ 30 giây: **Mất kết nối**. Cả hai có **Thử lại** và **Đóng**; mạng về thì tự đóng.
- Sau khi bấm Đóng: popup không tự bật lại, dải mảnh ở mép trên giữ trạng thái và chạm vào thì mở lại popup. Client vẫn tự thử nền; nút ghi vẫn khóa.
- Xung đột phiên: **Thử lại** hoặc **Vào lại** cùng **Thoát**, không đóng được, không tự chiếm phiên. Bảo trì: **Thử lại** và **Đóng**, tự thử mỗi 60 giây.
- Chữ lỗi lấy qua `PlayerError` (thông điệp VI/EN của `error_catalog`). Mã lạ dùng câu chung. Không hiện mã, địa chỉ máy chủ hay stack trace.
- S01 trước và sau khi có đảo dùng chung `BootFrame`, nên không có khung trống và logo không nhảy chỗ.

## 4. Chấp nhận
1. Không màn hệ thống nào khiến người chơi nghĩ tài sản bị mất.
2. Khởi động lần sau: đảo tương tác được ≤ 6 giây trên máy chuẩn.
3. Thanh tải không bao giờ quay lùi.
