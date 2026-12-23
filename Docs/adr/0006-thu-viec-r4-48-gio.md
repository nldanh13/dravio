# 0006. Sĩ quan R4 thử việc 48 giờ và quota kick

- Trạng thái: Đang áp dụng trong vương quốc kín (`DRAVIO_REALM_GOVERNANCE=1`)
- Ngày: 2026-12-21 (PR #298)
- Phạm vi: `Backend/Realm/governance.mjs`

## Bối cảnh
Kiểu phá bang phổ biến: xin vào, được phong sĩ quan, rồi kick hàng loạt trong một đêm. Thủ lĩnh vắng mặt cũng làm bang chết.

## Quyết định
- R4 mới phong phải đủ 48 giờ (`promoted_at + 48h`) mới được kick. Bang chủ cũ bị hạ xuống R4 cũng thử việc lại.
- Mỗi R4 tối đa 3 kick trong 24 giờ trượt, cả bang tối đa 10 kick của R4 trong 24 giờ. R5 không bị quota. R4 không kick được R4/R5.
- Chuyển quyền thủ công chỉ cho R4 vào bang đủ 7 ngày. Thủ lĩnh vắng 7 ngày thì tự chọn người kế nhiệm còn hoạt động trong 72 giờ.
- Giải tán chờ 72 giờ, hủy được. Không đụng đảo hay tài nguyên của ai.
- Mọi thay đổi trong transaction có fence và khóa realm, có audit 30 ngày.

## Phương án đã loại
Phong quyền có hiệu lực ngay: mở đúng lỗ phá bang. Chỉ có bang chủ được kick: bang lớn không vận hành được khi bang chủ vắng.

## Đừng gỡ nếu chưa
Có dữ liệu thật cho thấy lạm dụng thấp và có công cụ khôi phục thành viên bị kick. Không rút ngắn 48 giờ chỉ vì người chơi than chờ lâu.

## Nguồn
`Backend/Realm/governance.mjs`, `Backend/Realm/test/governance.test.mjs`, [OPERATIONS](../../Backend/Realm/OPERATIONS.md) mục quản trị liên minh.
