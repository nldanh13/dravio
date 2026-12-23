# Bảng thuật ngữ

Dùng thống nhất trong tài liệu, UI và dữ liệu. Cột "ID/khóa" là tên dùng trong GameData hoặc máy chủ; tên tiếng Việt không dùng làm khóa.

| Tiếng Việt | Tiếng Anh | ID/khóa | Định nghĩa ngắn | Nguồn |
|---|---|---|---|---|
| Thủ lĩnh | Leader | `leader` | Hình đại diện của người chơi, mang huyết thống rồng, không có sức mạnh riêng | D01 |
| Nhà chính | Headquarters (HQ) | `hq_levels` | Công trình trung tâm, cấp 1–25, mở đất, sức chứa và thời đại | D04 |
| Thợ xây | Builder | `builder_rules` | Người làm dự án xây; tối đa 5 | D04.14 |
| Hàng chờ | Queue | — | Danh sách việc xây, nghiên cứu, ấp đang chờ | D04, D12 |
| Ngưỡng bảo vệ | Protection threshold | — | Sức chứa kho; phần dưới ngưỡng không bị cướp | D11 |
| Phần vượt | Overflow | — | Số dư trên ngưỡng bảo vệ; có thể bị cướp | D11, D14 |
| Đệm sản xuất | Production buffer | — | Sản lượng tích trong công trình chờ thu hoạch, mặc định 8 giờ | D24.09 |
| Kim cương | Diamond | `diamond` | Tiền tệ cao cấp; không bị cướp | D11 |
| Tinh thể | Crystal | `crystal` | Tài nguyên hiếm dùng cho cấp cao | D11 |
| Họ rồng | Family | `FAM_xxx` | Nhóm giải phẫu (6 họ), quyết định rig và khả năng lai | GCD C01 |
| Loài | Species | `DRG_xxx` | Mẫu gốc của rồng (30 loài) | GCD C01 |
| Cá thể | Individual | `dragon_id` | Một con rồng cụ thể người chơi sở hữu | D05 |
| Độ hiếm | Rarity | — | 7 bậc, thuộc cá thể chứ không thuộc loài | D05 |
| Giai đoạn tuổi | Age stage | — | 4 giai đoạn, độc lập với cấp | D05, D06 |
| Gen | Gene / locus | `genetics` | Thông tin di truyền có ngân sách tiềm năng | D07 |
| Tiềm năng | Potential | — | Tổng điểm gen, có trần theo độ hiếm | D07 |
| Phả hệ | Pedigree / lineage | — | Cây bố mẹ qua mọi thế hệ | D07 |
| Dòng cổ | Ancient bloodline | — | 6 dòng tổ tiên lúc ra mắt ([cốt truyện](../02-World-Art-Audio/LORE.md)) | D07 |
| Lai tạo | Breeding | `breeding` | Hai bố mẹ hợp lệ tạo đúng một trứng | D07 |
| Ấp | Incubation | — | Thời gian từ trứng tới nở | D07 |
| Tiến hóa | Evolution | `evolutions` | Đổi hình thái/năng lực theo nhánh; không đổi kích thước | D08 |
| Hình thái | Form / variant | — | Kết quả một nhánh tiến hóa (210 hình thái) | D08 |
| Bảo hộ | Pity | — | Bảo đảm thành công sau số lần thất bại hữu hạn | D08, D10 |
| Nguyên tố chủ đạo / phụ | Primary / secondary element | — | 1 chủ đạo, tối đa 2 phụ | DIR.06 |
| Ký ức nguyên tố | Element memory | — | 50% thành thạo giữ lại khi mất nguyên tố | D09.17 |
| Kỹ năng | Skill | `skills` | Tối đa Lv5, nâng bằng vật phẩm | D10 |
| Chuyên môn | Specialization | `specializations` | Nhánh chức năng của công trình | D04 |
| Thời đại | Era | — | 5 thời đại nghiên cứu theo nhà chính | D12 |
| Ảnh chụp trận | Battle snapshot | — | Trạng thái đội khóa lúc bắt đầu trận | D13 |
| Phát lại | Replay | — | Client chiếu lại nhật ký trận máy chủ đã tính | DIR.01 |
| Khiên | Shield | — | Thời gian không bị tấn công sau khi bị cướp | D14 |
| Tháp Thử thách | Challenge Tower | — | PvE lặp vô hạn, trần 5 trận có thưởng/ngày | DIR.12 |
| Cờ tính năng | Feature flag | — | Bật/tắt mô-đun theo phiên bản hoặc khu vực | D23, MASTER §6a |
| Hồ sơ khu vực | Region profile | `global`, `vn` | Cấu hình luật theo quốc gia | MASTER §6a |
| Biên nhận | Receipt | — | Kết quả máy chủ trả cho một lệnh | D21, D23 |
| Khóa idempotency | Idempotency key / request_id | `request_id` | Khóa chống xử lý trùng khi gửi lại | D23 |
| Sổ giao dịch | Ledger | — | Bảng ghi mọi thay đổi số dư | D11.50, D23 |
| MAU / DAU | Monthly / daily active users | — | Số người chơi hoạt động trong tháng / ngày | [KPI](../03-Tech/KPI_ANALYTICS.md) |
| D1 / D7 / D30 | Day-N retention | — | Tỷ lệ người quay lại vào ngày thứ N sau cài đặt | [KPI](../03-Tech/KPI_ANALYTICS.md) |
