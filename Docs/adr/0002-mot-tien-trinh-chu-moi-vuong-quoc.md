# 0002. Một tiến trình chủ mỗi vương quốc, khóa PostgreSQL và fence

- Trạng thái: Đang áp dụng
- Ngày: 2026-12-21
- Phạm vi: `Backend/Realm/accounts.mjs` (`leaseRealm`), `host.mjs`

## Bối cảnh
Hai tiến trình cùng phục vụ một vương quốc sẽ ghi đè snapshot của nhau. Khi tiến trình chủ treo mạng nhưng chưa chết, tiến trình thay thế không được để nó ghi tiếp.

## Quyết định
- Một kết nối riêng giữ advisory lock phiên của vương quốc. Tiến trình `--standby` chờ lock rồi mới mở cổng.
- Khi lấy được lock, tiến trình đổi `fence` (UUID mới) trong `dravio_realms` trước khi mở phòng. Mọi lệnh ghi kèm `fence`; tiến trình cũ còn kết nối khác trong pool cũng không ghi được.
- Mất kết nối giữ lock thì thoát ngay (`process.exit(1)`), không phục vụ phiên cũ.
- Các thao tác liên minh còn khóa thêm `pg_advisory_xact_lock` theo realm (realm nhỏ, kín).

## Phương án đã loại
- Khóa bằng Redis: Redis là một dịch vụ đơn lẻ, không bền như dữ liệu hồ sơ.
- Nhiều tiến trình active chia shard: chưa cần với trần 5.000 tài khoản thử nghiệm.

## Hệ quả
Chuyển máy chủ an toàn và khôi phục lệnh đã ghi. Một realm bị giới hạn bởi một tiến trình. Khóa chung liên minh phải tách theo guild trước khi mở rộng.

## Đừng gỡ nếu chưa
Có cơ chế bầu chủ và fencing khác đã test chuyển máy. Không bỏ điều kiện `fence` trong câu `UPDATE` để "đơn giản hóa".

## Nguồn
`Backend/Realm/accounts.mjs` (`leaseRealm`, `rotateCredential`), `Backend/Realm/governance.mjs` (`govLock`), [OPERATIONS](../../Backend/Realm/OPERATIONS.md) mục "Máy chủ dự phòng".
