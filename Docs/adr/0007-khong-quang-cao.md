# 0007. Không quảng cáo trong game

- Trạng thái: Đang áp dụng
- Ngày: 2026-12-21
- Phạm vi: `Client/`, `Backend/QA/check-ad-free.mjs`

## Bối cảnh
Mô hình doanh thu là Pure IAP (khi mở). SDK quảng cáo kéo theo mã định danh quảng cáo, khai báo quyền riêng tư phức tạp, tăng dung lượng và có thể vô tình được thêm qua một gói phụ thuộc.

## Quyết định
Không có SDK quảng cáo, không quyền `AD_ID`. CI chạy `check-ad-free.mjs` quét add-on Godot, manifest và Gradle Android, tên plugin và mã GDScript.

## Đừng gỡ nếu chưa
Chủ dự án đổi mô hình kinh doanh bằng quyết định mới, đã cập nhật chính sách quyền riêng tư và nhãn Store.

## Nguồn
`Backend/QA/check-ad-free.mjs`, [MONETIZATION_PRINCIPLES](../GDD-2.0/04-Business-LiveOps/MONETIZATION_PRINCIPLES.md).
