# Wings to Light — Mùa giải Chinh phục, Mã Nhà sáng tạo và nhận diện có sẵn (SEASON_CREATOR_UGC_V1)

Ngày 2026-12-21. Đây là **thiết kế ứng viên**, không bật gì. [CURRENT](../../CURRENT.md) và manifest vẫn là nguồn quyền cao nhất. Số liệu và cờ nằm ở [season-creator-ugc-v1.json](../../../GameData/design/season-creator-ugc-v1.json), kiểm bằng `validate-season-creator-ugc-v1.mjs` (chạy trong `check-all.mjs`).

Trang này làm mục 3 trong đề xuất của người dùng ngày 21/12/2026. Người dùng yêu cầu thiết kế ba phần này ngay, nên trang này là ngoại lệ có chủ đích với lệnh tạm dừng viết thêm tài liệu P3/P4 ở CURRENT §6, chỉ cho đúng ba phần dưới. Không mở phase, không đổi manifest, giá, flag hay quyền tài sản.

| Phần | Phase | Trạng thái |
|---|---|---|
| §1 Mùa giải Chinh phục | P3 | Ứng viên, cờ tắt. Cần hành quân chiếm lãnh thổ thật, hiện chưa có. |
| §2 Mã Nhà sáng tạo | Sau G2 và IAP thật | Ứng viên, cờ tắt. CC-01 đã chốt: 5% tính trên doanh thu thuần. |
| §3 Chỉ dùng Avatar, Khung, Biểu tượng bang có sẵn | Áp dụng từ P0 | Luật hiện hành: không có tính năng tải ảnh. Thêm guard tĩnh để giữ nguyên như vậy. |

## 1. Mùa giải Chinh phục (CONQUEST_SEASON_V1)

**Vấn đề.** Sau 3–4 tháng, một vương quốc 4X thường ngã ngũ: một liên minh giữ gần hết bản đồ, cả bên thắng lẫn bên thua đều mất động lực.

**Cách làm.** Mỗi mùa làm mới **mục tiêu chung trên bản đồ**, còn mọi thứ người chơi sở hữu giữ nguyên.

| Mục | Thiết kế |
|---|---|
| Thời lượng | **56 ngày**, nằm trong khoảng 45–60 người dùng đề xuất. Bằng đúng 2 vòng LiveOps 28 ngày và 2 mùa Sổ Hành Trình, nên lịch sự kiện và mỹ phẩm không lệch nhau. |
| Mốc | Bắt đầu 00:00 UTC thứ Hai, khoảng nửa mở [start, end). |
| Ngày 1–3 · Trinh sát | Xem bản đồ mới, luật môi trường và vị trí Thánh Địa. Không đánh, không chiếm. |
| Ngày 4–49 · Chinh phục | Hành quân, tập kết và chiếm mục tiêu chung. |
| Ngày 50–53 · Chung kết | Như chinh phục, bảng điểm chốt cuối ngày 53. |
| Ngày 54–56 · Đình chiến | Không đánh. Quyết toán thưởng, công bố luật mùa sau, dựng bản đồ mới. |

**Luật môi trường xoay vòng.** Cố định theo vòng, không lặp hai mùa liền nhau. Mọi thay đổi được báo trước ít nhất 24 giờ. Không luật nào làm mất tài nguyên, rồng hay công trình của người chơi.

| Mùa | Luật | Ghi chú |
|---|---|---|
| Bão Băng | Một số hải lộ đóng băng theo khung giờ công bố trước, đoàn phải đi đường vòng hoặc chờ. | Dùng lại hình ảnh bão băng của Lõi Đảo, không cần asset mới lớn. |
| Nham Thạch | Miệng núi lửa phun theo lịch, tạm đóng một Thánh Địa trong khung giờ đó. Ai đang giữ thì vẫn giữ, chỉ không đánh vào và không tính điểm. | |
| Quần Đảo Trôi | Thánh Địa di chuyển theo lộ trình tuần, công bố trước 7 ngày. | **Không di chuyển đảo của người chơi.** |

**Giữ nguyên qua mùa:** đảo và vị trí đảo, Lõi Đảo, công trình, toàn bộ rồng gồm Rồng Chúa, gen và gia phả, tài nguyên, vật phẩm, trang bị, kỹ năng, XP, HQ, liên minh và rank R1–R5, mỹ phẩm, thành tựu.

**Làm mới mỗi mùa:** quyền kiểm soát mục tiêu chung, điểm mùa, trạng thái bản đồ mùa.

**Chống ngã ngũ sớm (số liệu ứng viên, cần đo):** 9 mục tiêu chung, mỗi liên minh giữ tối đa 3 cùng lúc, nên không bang nào giữ được đa số. Quyền kiểm soát không mang sang mùa sau.

**Thưởng.** Giữ mục tiêu chỉ cho điểm mùa và danh hiệu hoặc mỹ phẩm ứng viên. Không cộng chỉ số, không thêm tài nguyên, kim cương, vật phẩm tiêu hao, tăng tốc hay sản lượng, vì CURRENT §2 cấm tự thêm nguồn tài nguyên. Quyền nhận là duy nhất theo `season_id + account_id`. Người vắng cả mùa không bị phạt và không mất gì.

**Quyết toán.** Đóng nhận trận khi hết mùa. Trận đã nhận chỉ kết thúc một lần. Gửi lại cùng request không chuyển trận sang mùa sau và không cấp thưởng hai lần. Không di chuyển dữ liệu người chơi giữa máy chủ.

**Quan hệ với League.** [DRAVIO LEAGUE V1](DRAVIO-LEAGUE-V1.md) là chế độ riêng với mùa 28 ngày, không đổi. Một mùa Chinh phục bằng hai mùa League.

**Còn thiếu trước khi mở:** duyệt P3, hành quân PvP chiếm lãnh thổ thật (Hải đăng Mầm Xanh hiện chỉ là đếm đội, chưa phải chiếm đất), giao thức quyết toán trận P3, mô hình ô đảo chung, thử tải và độ trễ, thử với người chơi.

## 2. Mã Nhà sáng tạo (CREATOR_CODE_V1)

**Mục tiêu.** Game không có quảng cáo và chỉ bán mỹ phẩm, nên chi phí mua người dùng phải bù bằng kênh rẻ hơn. YouTuber/TikToker có mã riêng. Người chơi nhập mã ở Cửa hàng hoặc Web Shop, nhà sáng tạo được chia 5% doanh thu từ các lần mua đó.

| Mục | Thiết kế |
|---|---|
| Khi nào | Sau cổng G2 soft launch và khi IAP thật cùng sổ quyền (entitlement ledger) đã có. Hiện không có shop (CURRENT §3 GCD1.10). |
| Nơi nhập | Cửa hàng trong game và Web Shop, dùng chung một mã và chung sổ quyền. |
| Mã | 4–16 ký tự A–Z, 0–9, không phân biệt hoa thường. Chỉ studio cấp, không tự đăng ký. Lọc từ cấm như tên liên minh (`cleanText`) và tên thương hiệu. |
| Người mua được gì | **Không gì cả.** Không giảm giá, không quà, không mở nội dung. Chỉ là "ủng hộ nhà sáng tạo". Lý do: App Store Review Guidelines 3.1.1 không cho dùng mã để mở khóa nội dung ngoài IAP, và giữ thông điệp "0 P2W". |
| Ghi nhận | Mã có hiệu lực 14 ngày sau khi nhập. Người chơi đổi hoặc gỡ mã bất cứ lúc nào. Mã được chụp lại vào từng giao dịch lúc mua. |
| Áp dụng cho | Sổ Hành Trình, Gói Đỡ Đầu, mỹ phẩm bán lẻ ([MONETIZATION V2](MONETIZATION-V2.md)). Tất cả đã là mỹ phẩm. |
| Chia sẻ | 5% **doanh thu thuần**, tức sau phí cửa hàng, thuế và hoàn tiền (CC-01, người dùng chốt 21/12/2026). |
| Giữ tiền | Trả sau khi qua 60 ngày cửa sổ hoàn tiền. Hoàn tiền hoặc chargeback thì trừ lại. Trả tay mỗi tháng khi đủ ngưỡng (ứng viên 50 USD). |
| Chống gian lận | Không tính tài khoản của chính nhà sáng tạo và tài khoản liên kết. Cần ít nhất 5 người mua khác nhau mỗi kỳ trả. Tỷ lệ hoàn tiền trên 20% thì tạm dừng mã để xem xét. |
| Nhà sáng tạo | Từ 18 tuổi, có hợp đồng, phải ghi rõ nội dung là quảng cáo theo Luật Quảng cáo sửa đổi số 75/2025/QH15 (hiệu lực 01/01/2026) và luật nội dung có tài trợ của từng nền tảng. Cần xem lại khấu trừ thuế cho cá nhân. |
| Bảng số liệu | Chỉ số tổng theo tháng, không hiện danh tính người mua, không hiện khi nhóm dưới 5 người. |

### Máy chủ thử cho nhà sáng tạo (CREATOR_SANDBOX)

Để họ làm video hướng dẫn lai tạo mà không cần cày 180 ngày:

- Vương quốc và cơ sở dữ liệu tách riêng. Không chuyển gì sang máy chủ thật, không liên kết UID thật.
- Studio cấp sẵn hồ sơ ở các mốc HQ5, HQ10, HQ18, HQ25. Chỉ ở đây mới được tua nhanh thời gian.
- Không IAP, không dùng được mã nhà sáng tạo.
- Góc màn hình luôn có dòng "Máy chủ thử nghiệm · tiến trình dựng sẵn", để video không gây hiểu lầm về tốc độ tiến trình thật.
- Không lộ kết quả lai trước khi nở, giống máy chủ thật.

**Còn thiếu trước khi mở:** G2, IAP thật và sổ quyền, pháp lý và thanh toán Web Shop (VN chưa có trong chương trình thanh toán thay thế của Google Play, xem MONETIZATION V2 §7), hợp đồng và thuế, duyệt Store.

## 3. Chỉ dùng Avatar, Khung và Biểu tượng bang có sẵn (UGC_PRESET_IDENTITY_V1)

**Quyết định áp dụng từ P0:** không có tính năng tải ảnh từ điện thoại làm ảnh đại diện hay cờ liên minh. Một ảnh phản cảm lọt qua đủ để Apple/Google gỡ app, còn lọc ảnh bằng AI thì tốn kém. Hiện game chưa có tính năng này. Phần này chốt luật để không ai thêm vào sau.

| Vị trí | Tiền tố ID | Bộ miễn phí ban đầu (ứng viên) |
|---|---|---|
| Ảnh đại diện | `AVT_` | 12, dựng từ chân dung loài rồng có sẵn |
| Khung ảnh | `FRM_` | 3 |
| Biểu tượng bang · hình | `EMS_` | 16 |
| Biểu tượng bang · nền | `EMB_` | 6 |
| Biểu tượng bang · màu | `EMC_` | 10 |

- **Máy chủ chỉ nhận ID có sẵn mà người chơi hoặc bang đã sở hữu.** Từ chối bytes, base64, URL, data URI, ID lạ và ID chưa sở hữu.
- Biểu tượng bang ghép từ hình, nền và màu có sẵn: 16 × 6 × 10 = 960 tổ hợp. Chỉ R5 được đổi, chờ 24 giờ giữa hai lần đổi, có ghi audit.
- Client không có trình chọn ảnh, camera, quyền đọc thư viện ảnh. Máy chủ không có middleware upload.
- Tên vẫn qua bộ lọc chữ hiện có (`cleanText`). SHOWCASE_V1 vẫn chỉ dùng ảnh cục bộ, không upload, không đổi.
- **Nguồn thưởng:** bộ miễn phí ban đầu, nhánh miễn phí và trả phí của Sổ Hành Trình, thành tựu, mỹ phẩm Mùa Chinh phục, và thưởng đua top sau khi P3 mở (tới hết P2 không có cạnh tranh giữa các UID).

**Guard tĩnh.** `Backend/QA/check-no-image-upload.mjs` chạy trong workflow Realm. Nó báo lỗi nếu Client có plugin chọn ảnh hay camera (NativeGallery, NativeCamera, ImagePicker, WebCamTexture), quyền `CAMERA`/`READ_MEDIA_IMAGES`/`READ_EXTERNAL_STORAGE`, khóa `NSPhotoLibraryUsageDescription`/`NSCameraUsageDescription`, form upload file của UnityWebRequest, hoặc Backend có multer/busboy/formidable/express-fileupload, `multipart/form-data`, `express.raw`, `data:image/`. Form upload file chỉ được phép trong file biên dịch riêng cho Editor, Development hoặc `DRAVIO_QA` (ví dụ nút báo lỗi nội bộ gửi ảnh chụp màn hình của game), vì bản phát hành không chứa chúng. Plugin chọn ảnh, camera và quyền thư viện ảnh bị chặn ở mọi file. Guard chỉ quét mã nguồn, không chứng nhận bản build cuối.

**Muốn mở lại tải ảnh** cần quyết định riêng của người dùng, cùng: nhà cung cấp lọc ảnh tự động, hàng chờ duyệt bằng người, đối chiếu hash CSAM đã biết, quy trình báo cáo và gỡ có SLA, rà chính sách Store và duyệt chi phí.

## 4. Quyết định

| ID | Câu hỏi | Kết quả |
|---|---|---|
| CC-01 | 5% tính trên doanh thu thuần hay giá người chơi trả? | **Doanh thu thuần** (sau phí Store, thuế, hoàn tiền). Người dùng chốt 21/12/2026. |
