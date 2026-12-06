# Kế hoạch sản xuất

**Trạng thái:** đề xuất, cần duyệt. **Giả định:** đội nhỏ gồm 1 người làm thiết kế và sản xuất, 1–2 lập trình viên (Unity và backend), thuê ngoài art 3D, animation, âm thanh. Nếu đội khác giả định này, thời lượng phải tính lại. Phạm vi và gate lấy từ D24 và DIR.04.

## 1. Mốc và thời lượng ước tính
Thời lượng là ước tính thô cho đội giả định, chưa đo tốc độ thật. Sau 4 tuần đầu P0, ước tính lại dựa trên tốc độ đo được.

| Mốc | Phạm vi (D24) | Ước tính | Gate | Đầu ra |
|---|---|---|---|---|
| Tiền sản xuất | Concept art, prototype đảo và rồng trên máy yếu, quyết định thị trường và pháp nhân | 1–2 tháng | Art style được duyệt; cảnh đảo mẫu đạt ngân sách D21 trên máy hạng thấp | [Art bible](../02-World-Art-Audio/ART_BIBLE.md) duyệt, prototype |
| P0 | Nền máy chủ: UID/session, RLS, idempotency, ledger, scheduler, config version, test harness | 2–3 tháng | 2 UID cách ly, retry không nhân đôi, timestamp offline đúng | Backend chạy staging |
| P1 | Tân thủ, đảo 32→64, nhà/thợ/kho/thu hoạch, sở hữu và sinh học rồng, lai/ấp/tiến hóa, kỹ năng | 4–6 tháng | Vòng lõi hoàn chỉnh, không mất tài sản, đo máy thấp | Bản alpha |
| PvE bản đầu | 20 màn + Tháp Thử thách, engine trận một lần gọi (DIR.01) | 1–2 tháng, song song cuối P1 | Trận dưới 500 ms CPU, retry không nhân thưởng | Có trong alpha |
| Alpha → beta | Sửa lỗi, cân bằng, KPI tân thủ | 2–3 tháng | [KPI gate](../03-Tech/KPI_ANALYTICS.md) | Bản beta |
| Soft launch | Bản ra mắt ở nước thử | 2–3 tháng | KPI soft launch | Quyết định ra mắt toàn cầu |
| P2 | Học viện, bản đồ, PvE đầy đủ, nhiệm vụ | 3–4 tháng, sau ra mắt | Gate P2 trong D24 | Cập nhật lớn 1 |
| P3 | Phòng thủ, liên minh, giao thương, kiểm duyệt | 3–4 tháng | Gate P3; giấy phép G1 nếu phục vụ Việt Nam | Cập nhật lớn 2 |

**Tổng tới soft launch (ước tính):** khoảng 12–19 tháng.

## 2. Khối lượng asset (từ GCD)
| Loại | Số lượng | Ghi chú sản xuất |
|---|---|---|
| Rig rồng theo họ | 6 | Làm trước; mọi loài cùng họ dùng chung |
| Rồng gốc | 30 | Mesh + texture + 10 animation dùng chung rig |
| Biến thể tiến hóa | 210 | Chủ yếu đổi mesh phụ, texture, VFX; có thể ra mắt với một phần, phần còn lại qua LiveOps |
| Công trình | 17 (× nhiều cấp) | Mỗi cấp thêm chi tiết, không làm lại |
| Địch | 25 | Có thể dùng lại rig rồng/động vật |
| Trang trí | 30 | Ưu tiên thấp, bổ sung dần |
| Âm thanh/VFX | 24 cue (GCD C29) | Mua thư viện + chỉnh |
| UI | 13 màn hình (GCD C27) | Theo D21 |

**Đề xuất cắt cho bản đầu:** 30 loài gốc đầy đủ; biến thể tiến hóa chỉ làm nhánh đầu tiên (E1) cho mỗi loài, nhánh sau ra theo cập nhật. Giữ nguyên dữ liệu 210 hình thái trong GCD, chỉ khóa bằng cờ.

## 3. Mẫu ngân sách
Điền khi có báo giá. Đơn vị: VND mỗi tháng hoặc trọn gói.

| Hạng mục | Cách tính | Tiền sản xuất | P0–P1 | Alpha–soft launch |
|---|---|---|---|---|
| Nhân sự nội bộ | Lương × người × tháng | | | |
| Art 3D thuê ngoài | Đơn giá × asset | | | |
| Animation | Đơn giá × rig/bộ | | | |
| Âm thanh | Trọn gói hoặc thư viện | | | |
| Máy chủ | Supabase Free tới alpha, Pro từ beta (DIR.08) | 0 | 0 | ≈ 25 USD/tháng |
| Công cụ | Unity Personal (≤ 200.000 USD), Git, quản lý dự án | | | |
| Pháp lý | Lập công ty, nhãn hiệu, luật sư, giấy phép | | | |
| Marketing | Video, cộng đồng, quảng cáo soft launch (1.000–5.000 USD mỗi nước) | | | |
| Dự phòng | 15–20% tổng | | | |

## 4. Quy trình làm việc
- **Sprint 2 tuần:** lập kế hoạch đầu sprint, demo cuối sprint trên máy Android thật.
- **Bảng công việc:** GitHub Projects; mỗi việc gắn mã D/IMP/DIR để truy vết về GDD.
- **Định nghĩa xong:** chạy được trên máy hạng thấp, có test máy chủ, không vỡ ngân sách D21, cập nhật GDD nếu luật thay đổi.
- **CI:** build APK tự động; kiểm tra JSON GameData bằng các script `validate-*.mjs` có sẵn; chạy test máy chủ.
- **Phiên bản:** app theo `MAJOR.MINOR.PATCH`; cấu hình game có `config_version` riêng (D23).
- **Thuê ngoài art:** brief theo art bible, mỗi asset qua 3 bước duyệt (blockout → model → texture/animation), kiểm tra ngân sách tam giác trước khi nhận.
