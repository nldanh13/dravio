# Wireframe khung chat

**Thuộc [khung chat](../README.md).** 12 khung độ trung thực thấp, cùng quy ước với [wireframe 06-UX-UI](../../06-UX-UI/wireframes/README.md): lưới 1920 × 1080, **1 dp = 2,5 px**, màu theo token [UX05](../../06-UX-UI/UX05-Design-System.md), CSS dùng chung. Hình rồng, avatar và biểu tượng chỉ là chỗ giữ. Phần tử và trạng thái mô tả ở [CH02](../CH02-UI-Content.md).

Nguồn: [wireframes.html](wireframes.html), mỗi khung là một `<section>`. Sửa HTML rồi chụp lại PNG (Playwright, chụp từng `section` ở 1920 × 1080).

## Đảo và bảng chat

| Mã | Màn | Hình |
|---|---|---|
| CW01 | `island` · nút Trò chuyện và thẻ nhắc tên | ![CW01](CW01.png) |
| CW02 | `chat_panel` · Liên minh | ![CW02](CW02.png) |
| CW03 | `chat_panel` · đang gõ, bàn phím ngang | ![CW03](CW03.png) |
| CW04 | `chat_panel` · Hoạt động | ![CW04](CW04.png) |
| CW07 | `chat_panel` · tin nhắn nhanh (chế độ dưới 16) | ![CW07](CW07.png) |
| CW08 | `chat_panel` · trạng thái tin, bị cấm chat, giới hạn tốc độ | ![CW08](CW08.png) |
| CW09 | `chat_rules` trên trạng thái trống | ![CW09](CW09.png) |

## Thao tác trên tin

| Mã | Màn | Hình |
|---|---|---|
| CW05 | `chat_message_menu` (người xem là Phó) | ![CW05](CW05.png) |
| CW06 | `chat_report` | ![CW06](CW06.png) |
| CW12 | `chat_mute_member` | ![CW12](CW12.png) |

## Màn toàn phần

| Mã | Màn | Hình |
|---|---|---|
| CW10 | `alliance` · tab Trò chuyện | ![CW10](CW10.png) |
| CW11 | `settings` · tab Trò chuyện | ![CW11](CW11.png) |

**Phát hiện khi vẽ:** màn `alliance` có 6 tab (D16.41) cộng tiêu đề và hai nút trên thanh 72 dp chỉ vừa khi tab đệm 8 dp và tiêu đề rút gọn thành "[Tag] Liên minh". Nếu tên tab dài hơn khi dịch, cần đổi sang thanh tab cuộn như Cài đặt.
