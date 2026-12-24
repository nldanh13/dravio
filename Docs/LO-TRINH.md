# Wings to Light · Lộ trình kiểm thử P1

**Đích đến** là chơi từ đảo mới đến trận PvE đầu tiên trên Android, mất kết nối rồi trở lại đúng đảo. Mỗi mốc có bài thử trên máy tính trước khi mang lên điện thoại.

## Hai bên làm gì

- **[Claude](tien-do/Claude.md)** phát triển tính năng mới, từ luật máy chủ đến giao diện Godot, kèm kiểm thử cho tính năng đó.
- **[Codex](tien-do/Codex.md)** phụ trách cả hai cột của 5 mốc dưới đây, viết kiểm thử hồi quy và sửa lỗi ở cả client lẫn máy chủ. Cải thiện cảnh đảo trong PR riêng để dễ kiểm tra ảnh trước và sau.

Từng bên có thể sửa cả `Client/` và `Backend/`. Trước khi nhận việc, đọc [quy tắc phối hợp](https://github.com/nldanh13/wingstolight/pull/422) và kiểm tra [các PR đang mở](https://github.com/nldanh13/wingstolight/pulls). Dùng `PHOI-HOP.md` ở thư mục gốc khi đã có trên main. PR nháp ghi mã việc, tệp dự định sửa và phần cần bên kia hỗ trợ. Nếu tệp đã có người nhận, làm phần độc lập trước. Theo dõi tiến độ bằng PR để hai bên không phải cùng sửa một bảng.

## Năm mốc của Codex

CL là ca thử trên client, CX là ca thử phía máy chủ. Mỗi hàng là một PR nháp độc lập. Khi nghiệm thu, ghi bản mã, lệnh, kết quả thực tế và phần chưa thử.

| Mốc | Client | Máy chủ | Đạt khi |
|---|---|---|---|
| 1. Tách bản P1 | **CL-01** Thử hướng dẫn, ngắt mạng, mở lại bằng chế độ P1 của công cụ kiểm thử. | **CX-01** Kiểm tra cả hai lối vào P1 khi tiến trình cha có cờ mở rộng. | Hoàn tất hướng dẫn 11 bước và mở lại đúng đảo. Mọi tính năng ngoài P1 vẫn tắt ở cả hai lượt. |
| 2. Xây đảo và nối lại | **CL-02** Thử thu hoạch, nâng cấp, hủy, nhận nhiệm vụ. Ngắt mạng trước khi nhận biên nhận. | **CX-02** Gửi lại cùng ID, so công việc và số dư sau khi mở lại máy chủ. | Không trừ hay thưởng hai lần. Hủy việc đang chạy hoàn đúng phần đã trả, hủy việc đang đợi giải phóng đúng phần đã giữ. |
| 3. Nuôi rồng | **CL-03** Từ kho trứng đến ấp, nhận rồng, cho ăn. Kiểm tra lý do bị chặn khi hết chỗ. | **CX-03** Thử giữ chỗ, đầy đàn hoạt động, giới hạn sở hữu và nhận lại cùng ID. | Mỗi quả trứng nở cho đúng một rồng. Khi hết chỗ hoạt động nhưng còn chỗ sở hữu, rồng vào Khu bảo tồn. Mở lại vẫn đúng đàn. |
| 4. Trận đầu tiên | **CL-04** Chọn đội, đánh `PVE_001`, xem kết quả và phát lại từ lịch sử. | **CX-04** Gửi lại ID trận, đối chiếu kết quả, lịch sử và thưởng sau khi khởi động lại. | Một trận chỉ quyết toán một lần. Xem lại không tạo trận, không thêm thưởng. |
| 5. Android | **CL-05** Chạy riêng P1 trên máy thật. Thử hai ngôn ngữ, chữ lớn, tai thỏ, phím Back và chuyển ứng dụng. | **CX-05** Đối chiếu đảo, công việc và yêu cầu đang chờ sau khi ứng dụng trở lại. | Ghi mẫu máy, Android, bản dựng và kết quả theo [danh sách Android](../Client/tools/ANDROID-TRIAL-LQA.md). Chưa thử điện thoại thật thì để mốc này mở. |

## Cách kết luận

- Tuân theo [AGENTS](../AGENTS.md), [CURRENT §2–4](CURRENT.md) và [ADR 0015](adr/0015-pham-vi-sau-p1.md). Tra `release_candidate` qua [manifest](../GameData/implementation-profile.json) và [resolver](../GameData/resolve-implementation.mjs). Nếu nguồn mâu thuẫn, ghi ID, nguồn, tác động và dừng đúng phần bị ảnh hưởng.
- Chạy `node GameData/GCD-1.0/validate-p1-freeze.mjs` và `node GameData/check-all.mjs`. Tách kết quả kiểm dữ liệu, kiểm thử tự động, chơi trên máy tính và thử trên điện thoại. Chỉ ghi đạt cho bước đã xác minh.
- Dùng đảo thử tách biệt. Giữ nguyên đảo cá nhân, dữ liệu người chơi, giá, thưởng và các cờ phát hành.
