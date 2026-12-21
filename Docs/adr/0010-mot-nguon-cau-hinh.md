# 0010. Manifest và resolver là nguồn cấu hình duy nhất

- Trạng thái: Đang áp dụng
- Ngày: 2026-12-21
- Phạm vi: `GameData/`

## Bối cảnh
Thư mục GameData có nhiều bản catalog, overlay thử nghiệm và đề xuất. Đọc JSON theo glob hay chọn tệp mới nhất từng làm số liệu thử nghiệm lọt vào bản chính.

## Quyết định
- `GameData/implementation-profile.json` là manifest duy nhất. Code lấy catalog qua `resolve-implementation.mjs`, resolver dừng nếu role, SHA hoặc profile không khớp.
- `p1-freeze.json` chỉ khóa nội dung, không chứa luật thứ hai.
- Không glob, không overlay, không chọn theo timestamp. Đổi số liệu thì sửa nguồn, manifest, test và lock trong cùng PR.

## Đừng gỡ nếu chưa
Có hệ thống cấu hình khác đã ghi phiên bản và kiểm toàn vẹn tương đương.

## Nguồn
[AGENTS.md](../../AGENTS.md), [CURRENT](../CURRENT.md) §1 và §5, `GameData/resolve-implementation.mjs`, `GameData/GCD-1.0/validate-p1-freeze.mjs`.
