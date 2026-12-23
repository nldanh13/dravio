# Giấy phép tài nguyên và thư viện

Trang này giải thích danh sách trắng trong [`Backend/QA/license-policy.json`](../Backend/QA/license-policy.json). Lý do nằm ở [ADR 0011](adr/0011-danh-sach-trang-giay-phep.md). Đây là kiểm tra kỹ thuật, không thay ý kiến luật sư trước khi phát hành.

## Được phép

| Loại | Giấy phép | Điều kiện |
|---|---|---|
| Thư viện npm, NuGet, plugin | MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, ISC, 0BSD | Lockfile phải ghi `license`. Plugin nhị phân (`.dll`, `.aar`, `.so`…) phải có dòng trong `binaries`. |
| Gói Unity | `com.unity.*` theo điều khoản Unity | Gói của bên thứ ba ghi trong `unity.third_party`. |
| Font | SIL OFL 1.1, Apache-2.0 | Tệp `OFL-<họ>.txt` cạnh font, `fsType` không hạn chế nhúng, đủ dấu tiếng Việt. Gợi ý: Nunito, Baloo 2 (đang dùng), Be Vietnam Pro, Noto Sans và Noto Sans JP/KR/SC cho tiếng Nhật, Hàn, Trung. |
| Âm thanh | Tự làm, CC0, hoặc giấy phép thương mại đã mua | Ghi `source`, `license` và `receipt` (số hóa đơn hoặc đường dẫn tới bản lưu riêng, không đưa hóa đơn lên GitHub). |
| Art | Tự vẽ, đặt vẽ có hợp đồng, hoặc giấy phép thương mại | Mỗi bộ skin cần `status: cleared`, `source`, `license`. |

**Cấm:** GPL, AGPL, LGPL, SSPL, EUPL, giấy phép phi thương mại (CC-BY-NC), BUSL. Không tải font "free" từ trang chia sẻ font khi không có tệp giấy phép gốc.

## Kết quả rà ngày 21/12/2026

- npm (Realm, Realtime, runtime Node đóng gói): 220 gói, toàn bộ MIT, ISC, Apache-2.0, BSD-3-Clause hoặc 0BSD. Không có GPL/AGPL.
- NuGet: Microsoft.NET.Test.Sdk, NUnit, NUnit3TestAdapter (chỉ để test), System.Text.Json (công cụ Editor Bridge), đều MIT.
- Unity: chỉ gói `com.unity.*` dựng sẵn; gói tùy chọn `com.dravio.dragon-addressables` cần `com.unity.addressables`.
- Font: Baloo 2 Bold, Nunito Bold, Nunito SemiBold, OFL 1.1 từ Google Fonts, `fsType` = 0 (cho nhúng). Baloo 2 có chỉnh chiều cao dòng; bản gốc không khai Reserved Font Name nên giữ tên được, giấy phép đi kèm vẫn giữ nguyên.
- Âm thanh: không có tệp nào. Âm hiệu ứng trận được tổng hợp bằng code (`IslandBattleAudio.cs`).
- Runtime Node.js đóng gói kèm `LICENSE.node.txt`.
- **Còn treo:** bộ art `Skins/dravio_v2` (89 ảnh) đã được duyệt hình nhưng chưa ghi người vẽ hay công cụ tạo ảnh và quyền dùng thương mại. `check-licenses.mjs --release` sẽ báo lỗi cho tới khi chủ dự án điền mục này.

## Chạy kiểm tra

```sh
node Backend/QA/check-licenses.mjs            # CI, chặn mọi lỗi
node Backend/QA/check-licenses.mjs --release  # trước khi phát hành, chặn cả mục còn treo
```

Thêm thư viện, font, âm thanh hay art mới: thêm dòng vào policy trong cùng PR, sau khi đã đọc giấy phép gốc. Không thêm dòng chỉ để CI xanh.
