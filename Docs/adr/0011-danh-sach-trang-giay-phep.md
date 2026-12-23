# 0011. Danh sách trắng giấy phép font, âm thanh, thư viện

- Trạng thái: Đang áp dụng
- Ngày: 2026-12-21
- Phạm vi: toàn repo, `Backend/QA/license-policy.json`, `Backend/QA/check-licenses.mjs`

## Bối cảnh
Studio mobile hay bị đòi bồi thường vì font không cho nhúng thương mại, âm thanh không có hóa đơn hoặc thư viện GPL/AGPL buộc công khai mã nguồn. Một gói phụ thuộc bắc cầu là đủ.

## Quyết định
- Mã: chỉ MIT, Apache-2.0, BSD-2/3-Clause, ISC, 0BSD. Cấm GPL, AGPL, LGPL, SSPL và giấy phép phi thương mại. Biểu thức SPDX `OR` cần một lựa chọn hợp lệ, `AND` cần tất cả.
- Font: SIL OFL 1.1 (hoặc Apache-2.0), có tệp `OFL-*.txt` cạnh font, bit `fsType` không hạn chế nhúng, đủ dấu tiếng Việt. Font Nhật, Hàn, Trung dùng họ Noto (OFL).
- Âm thanh: mỗi tệp phải có nguồn, giấy phép và hóa đơn trong policy. Hiện game tổng hợp âm bằng code, không có tệp âm thanh.
- Art: mỗi bộ skin phải ghi nguồn và quyền sử dụng. Bộ chưa đủ thông tin để `pending`, chặn ở `--release`.
- Gói Unity `com.unity.*` theo điều khoản Unity. Gói Unity, NuGet hay binary khác phải có dòng riêng.
- CI chạy `check-licenses.mjs` ở mọi PR. Chi tiết và cách thêm mục: [LICENSING](../LICENSING.md).

## Đừng gỡ nếu chưa
Có quy trình rà giấy phép bằng công cụ SBOM tương đương. Không thêm mục vào policy chỉ để CI xanh khi chưa đọc giấy phép.

## Nguồn
`Backend/QA/check-licenses.mjs`, `Backend/QA/license-policy.json`, `Client/Assets/_Project/Resources/Fonts/`.
