# 0003. Mã đăng nhập do vương quốc cấp, chỉ lưu giá trị băm

- Trạng thái: Đang áp dụng (vương quốc kín, chưa có OAuth công khai)
- Ngày: 2026-12-21
- Phạm vi: `Backend/Realm/accounts.mjs`, `Backend/Realm/providers/`

## Bối cảnh
Vương quốc kín cần tài khoản mà chưa có nhà cung cấp đăng nhập. Rò rỉ bản sao DB hay log không được làm lộ quyền đăng nhập.

## Quyết định
- Mã 32 byte ngẫu nhiên, chỉ in một lần ra stdout khi `--provision` hoặc `--rotate-token` để chuyển thẳng vào tệp riêng. PostgreSQL chỉ giữ `token_digest`.
- Mã sai định dạng bị loại trước khi chạm DB.
- Đổi mã dùng chung lease của realm (ADR 0002), không đổi được mã của người đang chơi.
- Xác thực đi qua cổng `identity` (ADR 0012) với adapter `local`. Đăng nhập Apple/Google sau này là adapter mới, không sửa `worker.mjs` hay `social.mjs`.
- Log không chép lỗi của thư viện ngoài vì có thể chứa chuỗi kết nối.

## Phương án đã loại
Lưu mã gốc để hỗ trợ "quên mã": lộ DB là lộ mọi tài khoản. Dùng device ID làm quyền sở hữu: trái D23.05.

## Đừng gỡ nếu chưa
Có nhà cung cấp danh tính thật qua adapter, và quy trình khôi phục tài khoản đã duyệt.

## Nguồn
`Backend/Realm/accounts.mjs` (`authenticateIn`, `provision`, `rotateCredential`), `Backend/Realm/host.mjs`, D23.05.
