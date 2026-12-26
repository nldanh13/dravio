# Giấy phép tài nguyên và thư viện

Trang này giải thích danh sách trắng trong [`Backend/QA/license-policy.json`](../Backend/QA/license-policy.json). Lý do nằm ở [ADR 0011](adr/0011-danh-sach-trang-giay-phep.md). Đây là kiểm tra kỹ thuật, không thay ý kiến luật sư trước khi phát hành.

## Được phép

| Loại | Giấy phép | Điều kiện |
|---|---|---|
| Thư viện npm, NuGet, plugin | MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, ISC, 0BSD | Lockfile phải ghi `license`. Plugin nhị phân (`.dll`, `.aar`, `.so`…) phải có dòng trong `binaries`. |
| Add-on Godot | Như thư viện ở trên | Mỗi thư mục trong `Client/addons/` phải có dòng trong `godot_addons`. Hiện không dùng add-on nào. |
| Font | SIL OFL 1.1, Apache-2.0 | Tệp `OFL-<họ>.txt` cạnh font, `fsType` không hạn chế nhúng, đủ dấu tiếng Việt. Gợi ý: Nunito, Baloo 2 (đang dùng), Be Vietnam Pro, Noto Sans và Noto Sans JP/KR/SC cho tiếng Nhật, Hàn, Trung. |
| Âm thanh | Tự làm, CC0, hoặc giấy phép thương mại đã mua | Ghi `source`, `license` và `receipt` (số hóa đơn hoặc đường dẫn tới bản lưu riêng, không đưa hóa đơn lên GitHub). |
| Art | Tự vẽ, đặt vẽ có hợp đồng, hoặc giấy phép thương mại | Mỗi bộ skin cần `status: cleared`, `source`, `license`. |

**Cấm:** GPL, AGPL, LGPL, SSPL, EUPL, giấy phép phi thương mại (CC-BY-NC), BUSL. Không tải font "free" từ trang chia sẻ font khi không có tệp giấy phép gốc.

## Kết quả rà ngày 21/12/2026, cập nhật 23/12/2026

- npm (Realm, Realtime, runtime Node đóng gói): 220 gói, toàn bộ MIT, ISC, Apache-2.0, BSD-3-Clause hoặc 0BSD. Không có GPL/AGPL.
- NuGet: Microsoft.NET.Test.Sdk, NUnit, NUnit3TestAdapter (chỉ để test), đều MIT.
- Godot 4: giấy phép MIT. Màn thông tin của bản phát hành phải hiện giấy phép của Godot và các thư viện đi kèm.
- Font: Baloo 2 Bold, Nunito Bold, Nunito SemiBold, OFL 1.1 từ Google Fonts, `fsType` = 0 (cho nhúng). Baloo 2 có chỉnh chiều cao dòng; bản gốc không khai Reserved Font Name nên giữ tên được, giấy phép đi kèm vẫn giữ nguyên.
- Âm thanh: 25 tệp trong `Client/assets/audio` do `Client/tools/build-audio.mjs` tổng hợp từ mã trong repo, không dùng mẫu thu hay thư viện. Chủ dự án chưa nghe duyệt theo AUDIO_LICENSED_V1.
- Runtime Node.js đóng gói kèm `LICENSE.node.txt`.
- **Còn treo:** bộ art `Client/assets/skins/dravio_v2` (89 ảnh) đã được duyệt hình. Chủ dự án xác nhận ngày 23/12/2026 là ảnh do AI vẽ, một số được AI dựng tiếp sang 3D. Còn thiếu tên công cụ, gói tài khoản lúc tạo và điều khoản dùng thương mại của từng công cụ. `check-licenses.mjs --release` sẽ báo lỗi cho tới khi điền đủ.
- **Còn treo:** model công trình `Client/art/buildings` (thêm 25/12/2026). 8 nhà dựng bằng Meshy AI từ ảnh mẫu của chủ dự án, cùng 20 vật trong `Client/art/props` (giàn giáo, trứng, cây đá); Kho và Kho tinh thể dựng bằng Blender theo ảnh mẫu. Ảnh `portrait.building.*` của 10 nhà này chụp từ chính model đó. Còn thiếu gói tài khoản Meshy lúc tạo và điều khoản dùng thương mại.

### Lưu ý với art tạo bằng AI

- Quyền dùng thương mại phụ thuộc điều khoản của từng công cụ và gói tài khoản tại thời điểm tạo ảnh (nhiều công cụ chỉ cho dùng thương mại ở gói trả phí). Lưu ảnh chụp điều khoản và hóa đơn gói ở nơi riêng, ghi đường dẫn vào `license`.
- Ở nhiều nơi (ví dụ Mỹ), ảnh do AI tạo hoàn toàn khó được bảo hộ bản quyền, nên người khác có thể sao chép. Phần chỉnh sửa thủ công đáng kể giúp tăng khả năng bảo hộ.
- Tránh prompt nêu tên họa sĩ, game hay nhân vật có thật, để ảnh không giống tác phẩm của người khác.
- Kiểm tra yêu cầu khai báo nội dung AI của từng cửa hàng trước khi phát hành.

## Chạy kiểm tra

```sh
node Backend/QA/check-licenses.mjs            # CI, chặn mọi lỗi
node Backend/QA/check-licenses.mjs --release  # trước khi phát hành, chặn cả mục còn treo
```

Thêm thư viện, font, âm thanh hay art mới: thêm dòng vào policy trong cùng PR, sau khi đã đọc giấy phép gốc. Không thêm dòng chỉ để CI xanh.
