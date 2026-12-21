# 0005. Tách kim cương `paid` và `free`

- Trạng thái: Thiết kế, chưa có trong runtime (chưa có IAP thật, CURRENT §2)
- Ngày: 2026-12-21
- Phạm vi: mô hình dữ liệu kinh tế D11, ví sau này

## Bối cảnh
Khi bán kim cương, hoàn tiền, chargeback, thuế và luật tiền ảo ở từng khu vực cần biết kim cương nào đã trả tiền. Gộp chung thì không trả lời được người chơi đã tiêu bao nhiêu tiền thật, không thu hồi đúng phần bị hoàn và không lập được báo cáo doanh thu chưa ghi nhận.

## Quyết định
- Ví giữ hai số dư nguyên 64 bit `gems_paid` và `gems_free`. HUD hiện một tổng.
- Tiêu `free` trước, để người trả tiền giữ phần đã mua lâu nhất. Cần kiểm lại theo luật hoàn tiền từng khu vực.
- Thưởng, sự kiện, bồi thường chỉ cộng vào `free`. Chỉ biên nhận cửa hàng đã xác minh mới cộng `paid`.

## Phương án đã loại
Một số dư duy nhất: đơn giản hơn nhưng không xử lý được hoàn tiền và báo cáo pháp lý.

## Đừng gỡ nếu chưa
Pháp lý xác nhận không cần phân biệt ở mọi khu vực phát hành. Không gộp hai cột khi viết migration ví.

## Nguồn
[D11-Economy-Detail](../GDD-2.0/01-Gameplay/D11-Economy-Detail.md) (bảng `player_resource_balance`, luật tiêu `free` trước), [MONETIZATION-V2](../GDD-2.0/04-Business-LiveOps/MONETIZATION-V2.md), [LEGAL_COMPLIANCE](../GDD-2.0/04-Business-LiveOps/LEGAL_COMPLIANCE.md).
