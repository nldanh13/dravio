# 0001. Máy chủ quyết định mô phỏng đảo, client chỉ hiển thị

- Trạng thái: Đang áp dụng
- Ngày: 2026-12-21 (ghi lại quyết định đã chạy từ PR #289)
- Phạm vi: `Backend/IslandServer`, `Backend/Realm/worker.mjs`, `Client/scripts/core`

## Bối cảnh
Đảo, rồng làm việc, nông trại, ấp trứng và trận PvE tạo ra tài nguyên và tài sản. Nếu client tự tính kết quả, người chơi sửa bộ nhớ hoặc chỉnh đồng hồ máy là có tài nguyên. Game còn có tiến trình theo thời gian thực khi offline.

## Quyết định
- `IslandSession` (C#, `Backend/IslandServer`) giữ đồng hồ, RNG, hàng chờ việc và ghi kết quả trước khi báo thành công. Mỗi phiên đảo chạy trong một tiến trình `RoomWorker` riêng, chỉ nhận thư mục làm việc và snapshot của chính nó, không nhận token hay chuỗi kết nối DB.
- Client chỉ gửi lệnh, nhận biên nhận và hiển thị. Đồng hồ đếm ngược nội suy theo giờ máy chủ (D23.32). Khi offline không cho thay đổi mới. Kết nối lại thì đồng bộ trước rồi mới chơi tiếp.
- Bản chơi đơn cũng dùng cùng máy chủ cục bộ đi kèm, không có nhánh mô phỏng riêng ở client.

## Phương án đã loại
- **Mô phỏng Rồng Thợ 100% ở client, máy chủ chỉ lưu.** Đặc tả ngày 21/12/2026 có nhắc phương án này. Mã hiện tại làm ngược lại và CURRENT §3 chốt "máy chủ có thẩm quyền". Phương án này mở đường gian lận tài nguyên và lệch tiến trình giữa hai thiết bị. Muốn đổi phải có ADR mới được chủ dự án duyệt.
- Client dự đoán rồi máy chủ sửa lại: cần cơ chế đối soát phức tạp, chưa cần ở nhịp phiên 5–10 phút.

## Hệ quả
- Mọi luật gameplay viết một lần trong C# dùng chung (`WingsToLight.Domain`).
- Cần máy chủ cho cả chế độ chơi đơn. Mất mạng thì chỉ xem, không làm.
- Hoạt ảnh rồng đi lại trên đảo là trang trí; kết quả chỉ có khi máy chủ xác nhận.

## Đừng gỡ nếu chưa
Có chống gian lận khác đủ mạnh (ký lệnh, đối soát server) và ADR mới. Không chuyển một phép tính tài nguyên nào sang client "cho mượt".

## Nguồn
`Backend/IslandServer/RoomWorker.cs`, `Backend/Realm/worker.mjs`, [D23-Server](../GDD-2.0/03-Tech/D23-Server.md) D23.03, D23.32, [CURRENT](../CURRENT.md) §3 dòng "Online / khu vực".
