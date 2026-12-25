# Ghi chép quyết định kiến trúc (ADR)

Mỗi tệp ghi **một** quyết định kỹ thuật đã có trong mã: vì sao chọn, đã loại phương án nào và điều gì sẽ hỏng nếu "tối ưu lại". Đọc ADR liên quan trước khi gỡ một chỗ trông phức tạp.

ADR không thay [CURRENT](../CURRENT.md), manifest hay [Sổ quyết định GDD](../GDD-2.0/DESIGN_DECISIONS.md). Sổ GDD ghi luật chơi và số liệu. ADR ghi lý do của cấu trúc hệ thống. Khi hai bên khác nhau, CURRENT và manifest thắng, rồi sửa ADR trong cùng PR.

## Danh sách

| Số | Quyết định | Trạng thái |
|---|---|---|
| [0001](0001-may-chu-co-tham-quyen.md) | Máy chủ quyết định mô phỏng đảo, client chỉ hiển thị | Đang áp dụng |
| [0002](0002-mot-tien-trinh-chu-moi-vuong-quoc.md) | Một tiến trình chủ mỗi vương quốc, khóa PostgreSQL và fence | Đang áp dụng |
| [0003](0003-ma-dang-nhap-chi-luu-bam.md) | Mã đăng nhập do vương quốc cấp, chỉ lưu giá trị băm | Đang áp dụng |
| [0004](0004-cong-vao-hep.md) | Cổng vào hẹp, giới hạn tốc độ toàn cục, không tin header chuyển tiếp | Đang áp dụng |
| [0005](0005-tach-kim-cuong-paid-free.md) | Tách kim cương `paid` và `free` | Thiết kế, chưa chạy |
| [0006](0006-thu-viec-r4-48-gio.md) | Sĩ quan R4 thử việc 48 giờ và quota kick | Đang áp dụng (realm kín) |
| [0007](0007-khong-quang-cao.md) | Không quảng cáo trong game | Đang áp dụng |
| [0008](0008-khong-nhan-noi-dung-tu-do.md) | Hỗ trợ và chat mặc định không nhận nội dung tự do | Đang áp dụng |
| [0009](0009-phien-ban-wire-client.md) | Phiên bản wire của client, nâng máy chủ trước | Đang áp dụng |
| [0010](0010-mot-nguon-cau-hinh.md) | Manifest và resolver là nguồn cấu hình duy nhất | Đang áp dụng |
| [0011](0011-danh-sach-trang-giay-phep.md) | Danh sách trắng giấy phép font, âm thanh, thư viện | Đang áp dụng |
| [0012](0012-dich-vu-ngoai-sau-adapter.md) | Dịch vụ ngoài nằm sau adapter có dự phòng | Đang áp dụng |
| [0013](0013-giao-dich-tran-ba-buoc.md) | Giao dịch trận ba bước, tính trận ngoài transaction | Đang áp dụng |
| [0014](0014-client-godot-4-standard.md) | Client dùng Godot 4 Standard, .NET 8 chỉ ở Backend | Đang áp dụng |
| [0015](0015-pham-vi-sau-p1.md) | Làm tiếp các giai đoạn sau P1, bật bằng cờ máy chủ | Đang áp dụng |

## Cách viết ADR mới

1. Chép mẫu dưới thành `NNNN-ten-ngan.md` với số kế tiếp. Không đánh số lại ADR cũ.
2. Viết ngắn, lời thường. Dẫn tới mã hoặc tài liệu chứng minh quyết định đang chạy.
3. Muốn đổi quyết định cũ thì viết ADR mới, đổi trạng thái ADR cũ thành `Thay bằng NNNN`. Không xóa.
4. Thêm dòng vào bảng trên trong cùng PR với thay đổi mã.

```markdown
# NNNN. Tên quyết định

- Trạng thái: Đề xuất | Đang áp dụng | Thay bằng NNNN | Bỏ
- Ngày: YYYY-MM-DD
- Phạm vi: thư mục hoặc dịch vụ bị ảnh hưởng

## Bối cảnh
Vấn đề cần giải quyết và ràng buộc.

## Quyết định
Điều đã chọn, cụ thể tới mức người khác làm lại được.

## Phương án đã loại
Phương án và lý do loại.

## Hệ quả
Cái được, cái phải trả, việc phải làm cùng.

## Đừng gỡ nếu chưa
Điều kiện cần có trước khi bỏ quyết định này.

## Nguồn
Đường dẫn mã, test, tài liệu.
```
