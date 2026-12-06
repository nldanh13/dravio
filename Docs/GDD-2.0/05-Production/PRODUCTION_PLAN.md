# Kế hoạch sản xuất

**Trạng thái:** đề xuất, cần duyệt. **Mô hình:** Claude làm toàn bộ phần sản xuất (thiết kế, code, dữ liệu, asset, tài liệu); Duy Anh duyệt và làm những việc bắt buộc phải là người thật. Không thuê ngoài. Phạm vi và gate lấy từ D24 và DIR.04.

## 1. Phân vai
| Việc | Ai làm | Ghi chú |
|---|---|---|
| Thiết kế game, cân bằng, simulator, GameData | Claude | Như GDD/GCD hiện tại |
| Code Unity (C#): client, render, UI, tối ưu | Claude | Qua PR trên GitHub |
| Backend Supabase: schema, migration, RLS, Edge Function, test | Claude | Chạy trên project staging |
| Asset 3D low-poly stylized: rồng, công trình, đảo, trang trí | Claude | Dựng bằng script Blender (Python) và procedural; xem §3 |
| Animation | Claude | Animation theo code/procedural trên rig chung 6 họ; xem §3 và [07-Animation](../07-Animation/README.md) |
| UI 2D, icon | Claude | SVG/vector, xuất atlas |
| Âm thanh | Claude | Licensed asset-first: foley thiên nhiên/sinh vật từ thư viện hợp lệ, code chỉ mix/variation; nhạc có license thương mại |
| Tài liệu, chính sách, điều khoản, trang cửa hàng, nội dung cộng đồng | Claude | Pháp lý vẫn cần luật sư xem |
| Duyệt mọi PR, chốt quyết định thiết kế | **Duy Anh** | Mỗi PR một quyết định rõ |
| Chạy và thử game trên điện thoại Android thật | **Duy Anh** (Claude điều khiển qua Remote Control khi máy kết nối) | Claude không có điện thoại thật trong môi trường đám mây |
| Tài khoản và thanh toán: Google Play, Supabase, Unity, tên miền | **Duy Anh** | Cần danh tính và thẻ của chủ sở hữu |
| Lập công ty, nhãn hiệu, giấy phép, ký hợp đồng | **Duy Anh** | Cần người đại diện pháp luật |
| Người chơi thử | Người thật | Claude soạn kịch bản và phân tích kết quả ([playtest](PLAYTEST_PLAN.md)) |

## 2. Mốc và thời lượng
Khi Claude làm, giới hạn tốc độ không còn là số giờ viết code mà là **tốc độ duyệt PR và thử trên máy thật**. Ước tính dưới đây giả định Duy Anh duyệt và thử máy vài lần mỗi tuần; sẽ đo lại sau 4 tuần đầu.

| Mốc | Phạm vi (D24) | Ước tính | Gate | Đầu ra |
|---|---|---|---|---|
| Tiền sản xuất | Pipeline asset bằng script, Rồng Mộc mẫu, cảnh đảo mẫu trên máy yếu | 2–4 tuần | Duy Anh duyệt phong cách; cảnh mẫu đạt ngân sách D21 trên máy hạng thấp | [Art bible](../02-World-Art-Audio/ART_BIBLE.md) chốt, prototype |
| P0 | Nền máy chủ: UID/session, RLS, idempotency, ledger, scheduler, config version, test harness; battle registry/reservation/lease/fence (BATTLE_TX_V1); contract IAP/entitlement, mock provider, không chat schema | 3–6 tuần | 2 UID cách ly, retry không nhân đôi, timestamp offline đúng | Backend chạy staging |
| P1 | Tân thủ, đảo 32→64, nhà/thợ/kho/thu hoạch, sở hữu và sinh học rồng, lai/ấp/tiến hóa, kỹ năng; SHOWCASE_V1 ảnh đảo/thẻ rồng cục bộ | 2–4 tháng | Vòng lõi hoàn chỉnh, không mất tài sản, đo máy thấp | Bản alpha |
| PvE bản đầu | 20 màn PvE đơn giản, engine trận một lần gọi (DIR.01); Tháp Thử thách DIR.12 tắt | 3–5 tuần, song song cuối P1 | CPU <500 ms; A/B p95 ≤50 ms/transaction, không checkout DB trong CPU; retry không nhân thưởng; đo tải thật | Có trong alpha |
| Showcase P1 | 2 local actions trong S20/S32; native share, whitelist, privacy/LQA/device test; không backend | Ứng viên 3–7 ngày công, đo lại khi prototype | Region/age/legal/QA gate; không ảnh PII, không upload, không mutation | Ảnh chia sẻ nếu đạt gate |
| Alpha → beta | Sửa lỗi, cân bằng, KPI tân thủ; sandbox billing, không tiền thật | 1–2 tháng | [KPI gate](../03-Tech/KPI_ANALYTICS.md) | Bản beta |
| Soft launch | Bản ra mắt ở nước thử; IAP cosmetic chỉ sau gate | 2–3 tháng (thời gian đo người chơi, không rút ngắn được) | KPI soft launch | Quyết định giữ giới hạn/mở rộng theo KPI |
| P2 | Học viện, bản đồ cá nhân/NPC, PvE đầy đủ, nhiệm vụ; không liên UID/chat | 2–3 tháng, sau ra mắt | Gate P2 trong D24 | Cập nhật lớn 1 |
| P3 | Phòng thủ, liên minh, giao thương cấu trúc (từng gate); chat tự do backlog riêng | 2–3 tháng | Gate P3; giấy phép G1 nếu phục vụ Việt Nam | Cập nhật lớn 2 |

**Tổng tới soft launch (ước tính):** khoảng 7–12 tháng. Phần cố định là thời gian đo người chơi thật (D7, D30) và thủ tục (Google Play, pháp lý).

## 3. Asset do Claude làm
| Loại | Số lượng | Cách làm |
|---|---|---|
| Rig tổng | 10 (6 rồng + 3 địch + 1 người) | Script Blender dựng khung xương và mesh gốc theo bảng hình khối art bible; làm trước |
| Rồng gốc | 30 | Mesh tham số trên rig họ (sừng, gai, vây, đuôi là mô-đun ghép), texture màu phẳng + gradient theo nguyên tố; 3 LOD theo ngân sách 4.500 / 1.800 / 450 tam giác |
| Biến thể tiến hóa | 210 | Thay mô-đun phụ, hoa văn, VFX; không đổi khung (D08.13) |
| Animation | 25 định nghĩa cơ sở + 49 clip keyframe mở rộng | 78 brief theo họ là dẫn xuất (13 × 6), không cộng như clip độc lập; chỉ áp dụng clip tương thích rig/phase. Xem [AN](../07-Animation/README.md). |
| Công trình | 17 (× cấp) | Mô-đun low-poly, mỗi cấp thêm chi tiết |
| Địch | 25 | Dùng lại rig rồng hoặc 3 rig địch riêng (côn trùng, golem, linh thể; [AN01](../07-Animation/AN01-Rigs.md)), đổi màu và mô-đun |
| Trang trí | 30 | Procedural, ưu tiên thấp |
| Âm thanh/VFX | 24 cue (GCD C29) | Licensed SFX ưu tiên, procedural chỉ placeholder hoặc cue phù hợp đã duyệt; VFX bằng particle Unity |
| UI | 70 mã UX + 11 mã chat = 81 mã màn/hộp thoại | 30 wireframe GSD là tập con cũ; 79 ảnh UX và 23 ảnh chat là trạng thái, không phải 102 màn. Phạm vi P1: 50 mã UX; chat P3a/b tắt. |

**Giới hạn cần biết:** phong cách low-poly làm bằng script sẽ gọn và đồng nhất, nhưng không đạt độ chi tiết như một họa sĩ 3D chuyên nghiệp vẽ tay. Nếu sau khi xem Rồng Mộc mẫu Duy Anh muốn chất lượng cao hơn, có hai cách thay thế mà vẫn không thuê người: mua asset có giấy phép thương mại trên Unity Asset Store và chỉnh lại, hoặc dùng công cụ AI tạo 3D rồi Claude làm sạch, giảm tam giác và gắn rig. Cả hai đều ghi vào sổ giấy phép ([pháp lý](../04-Business-LiveOps/LEGAL_COMPLIANCE.md)).

**Đề xuất cắt cho bản đầu:** 30 loài gốc đầy đủ; biến thể tiến hóa chỉ làm nhánh đầu (E1) cho mỗi loài, nhánh sau ra theo cập nhật. Dữ liệu 210 hình thái trong GCD giữ nguyên, chỉ khóa bằng cờ.

**Nguồn đếm:** [CURRENT](../../CURRENT.md) và các catalog/hình thực trong repo; số liệu là backlog thiết kế, không phải asset đã sản xuất. Không lấy tích số clip × mọi rig.

**Gate trước P0:** [BUS 1.0](../04-Business-LiveOps/MONETIZATION-SOCIAL-ROADMAP.md) chọn mô hình IAP, thiết kế wallet/receipt/refund, không dựng chat infrastructure. Tổng thời lượng phía trên chưa tính chat tự do; phải có dự toán nhân sự và pháp lý riêng trước khi mở.

## 4. Chi phí
Không có chi phí nhân sự hay thuê ngoài. Chỉ còn chi phí dịch vụ và thủ tục:

| Hạng mục | Mức | Khi nào |
|---|---|---|
| Máy chủ Supabase | Free tới alpha; Pro từ 25 USD/tháng từ beta (DIR.08) | Beta |
| Unity | Personal miễn phí khi doanh thu và vốn dưới 200.000 USD | Luôn |
| Google Play | Phí đăng ký một lần | Trước alpha |
| Tên miền, trang web | Vài trăm nghìn đồng mỗi năm | Trước alpha |
| Nhãn hiệu | Khoảng 1 triệu đồng mỗi nhóm × 2 nhóm phí nhà nước | Ngay |
| Lập công ty, luật sư, giấy phép | Theo báo giá | Trước khi phát hành ở Việt Nam |
| Nhạc có giấy phép, asset mua (nếu dùng) | Theo gói | P1 |
| Quảng cáo soft launch | 1.000–5.000 USD mỗi nước thử | Soft launch |

## 5. Quy trình làm việc
- **Mỗi việc là một PR nhỏ** có mô tả, ảnh chụp hoặc video, và mã D/IMP/DIR liên quan. Duy Anh chỉ cần xem và trả lời merge hoặc yêu cầu sửa.
- **Thử trên máy:** mỗi tuần một bản APK; Duy Anh cài và thử, hoặc kết nối máy để Claude tự chạy và đo qua Remote Control.
- **Định nghĩa xong:** chạy được trên máy hạng thấp, có test máy chủ, không vỡ ngân sách D21, cập nhật GDD nếu luật thay đổi.
- **CI:** build APK tự động; kiểm tra JSON GameData bằng các script `validate-*.mjs`; chạy test máy chủ.
- **Phiên bản:** app theo `MAJOR.MINOR.PATCH`; cấu hình game có `config_version` riêng (D23).
- **Ghi nhớ giữa các phiên:** Claude không tự nhớ giữa các phiên làm việc, nên GDD, CHANGELOG, mô tả PR và bảng công việc trên GitHub là nguồn sự thật duy nhất.

## 6. Feasibility solo
[FEASIBILITY_V1](../00-Product/FEASIBILITY-V1.md): GameAnalytics ứng viên ngoài gameplay DB, kiểm chứng phí/quota/privacy trước SDK; không mua thêm hạ tầng trước duyệt. Prototype 6 họ/9 nguyên tố và 5v5 trên máy yếu, chốt bounds trước sản xuất hàng loạt. Animation theo catalog 25 + 49, 78 brief dẫn xuất. Solo admin review hai thời điểm, không giả định người duyệt thứ hai. Mọi IAP/UA spend/runtime chưa bật.

## QUALITY_GATE_V2 — chất lượng trước sản xuất
Simulator đa thế hệ và ma trận combat offline, CI regression; chưa runtime. Playtest vi/en từ PT0. Audio licensed asset-first: phạm vi alpha D22.48; ngân sách tham khảo 0–120 USD, chưa duyệt mua. Lưu license, attribution, receipt/version, không commit source pack trái license. [QUALITY_GATE_V2](../00-Product/QUALITY-GATE-V2.md).

## Release gate asset theo tier
[GAMEDATA_SCHEMA_V2](../00-Product/GAMEDATA-SCHEMA-V2.md): 30 base + 60 E1 (2 nhánh/loài) = 90 hình thái ứng viên bản đầu; 150 E2/E3/EX hoãn. 312 spec_only không phải asset đã làm. Tất cả content subflag false, không tự mở vì feature P1. Cần audit progression và review asset thực tế trước production.

## ASSET_PIPELINE_V2
312 spec rows có feature, release_wave, dependency, production_status; 125 initial candidates nếu E1 được duyệt, 65 nếu flag off, approved 0. 13 base dragon clips + extended rig/phase references. [SYSTEM_REVIEW_V2](../00-Product/SYSTEM-REVIEW-V2.md).

## DRAVIO_READINESS_V3 — điều kiện sản xuất
Áp dụng [gate V3](../00-Product/DRAVIO-READINESS-V3.md). Trước sản xuất hàng loạt cần 6 mẫu họ rồng, Rồng Mộc E1, review thẩm mỹ/biểu cảm/licensing và thiết bị thấp, không coi script output là final. P0 tuần đầu dựng local integration harness, contract fixtures và trace xuyên tầng; không phụ thuộc APK hằng tuần để phát hiện lỗi giao dịch. Chưa duyệt mua asset hoặc runtime. Chỉ mở Alpha sau evidence và review gate, không tự mở E1.
