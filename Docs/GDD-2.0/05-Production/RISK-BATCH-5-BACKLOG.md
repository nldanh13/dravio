# Đối chiếu rủi ro đợt 5 và backlog

**Trạng thái:** backlog, không phải luật P1. Ngày 21/12/2026. Danh sách gốc viết cho gateway Go, `game-node` và mô hình 4X Pure IAP. Dravio dùng Unity C#, IslandServer C#, Realm Node/Colyseus với PostgreSQL và Redis, phạm vi P1 chơi một mình, F2P, không bán sức mạnh, không loot box trả tiền ([CURRENT](../../CURRENT.md) §2, [MONETIZATION_PRINCIPLES](../04-Business-LiveOps/MONETIZATION_PRINCIPLES.md) mục 2). Đợt trước: [đợt 4](RISK-BATCH-4-BACKLOG.md), [luật chặn P3/IAP](P3-IAP-GUARDRAILS-V1.md).

Ký hiệu: **Đã có** (repo đã xử lý), **Đã làm** (sửa trong đợt này), **Backlog** (ghi lại, chưa viết mã), **Chờ duyệt** (luật thiết kế mới, cần Duy Anh chốt).

## 1. Tài nguyên hệ thống, WAL, mạng nội bộ, dữ liệu mồ côi

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Giới hạn tần suất theo chi phí lệnh | Đã có một phần, Đã làm phần còn lại | Đã có: socket xã hội dùng xô 10 lệnh, nạp 4/giây cho mọi lệnh; chat có giới hạn riêng trong DB (`alliance.mjs` `sendMessage`); cổng ghép phòng đảo có xô toàn cục 50/25; phòng đảo xử lý một lệnh mỗi lần. Đã làm: `social.mjs` `heavyOps` (tạo/vào/rời bang, tập kết, chặn, báo cáo, phiếu hỗ trợ, lệnh quản trị) rút thêm từ xô theo tài khoản 6 lệnh, nạp 6/phút, kết nối lại không hồi xô; vượt mức trả lỗi và giữ socket, `/healthz` đếm `throttled`. Backlog: khi có tìm kiếm liên minh, tải lịch sử chiến báo dài hoặc quét bản đồ D15, xếp chúng vào nhóm nặng. |
| Khe sao chép làm đầy đĩa WAL | Đã làm | `compose.yaml` đặt `max_slot_wal_keep_size=4GB`. `node dr.mjs status` kiểm `pg_replication_slots`, thoát mã 2 khi chưa đặt trần, khe đã mất hoặc sắp mất, hay khe không hoạt động giữ quá 2 GB. Hiện chưa có khe nào. Backlog: cảnh báo dung lượng ổ ở 70% và 80% trên hệ giám sát máy chủ, khi có hạ tầng production ([OPERATIONS](../../../Backend/Realm/OPERATIONS.md)). |
| Cô lập mạng nội bộ, mTLS, Admin sau lớp danh tính | Đã có một phần, Backlog | Đã có: host, PostgreSQL, Redis chỉ nghe `127.0.0.1`; không có route HTTP quản trị, `admin.mjs` là công cụ dòng lệnh với RBAC, đề xuất/duyệt hai người và audit chuỗi băm ([SECURITY](../../../Backend/Realm/SECURITY.md)). Chưa có Webshop, trang giới thiệu hay công cụ marketing. Backlog khi tách dịch vụ ra nhiều máy: mạng riêng không IP công cộng, mTLS giữa proxy biên, host realm và worker; bảng điều khiển vận hành (nếu có giao diện web) chỉ mở sau Cloudflare Access hoặc Tailscale; Webshop nằm ở mạng khác, chỉ gọi API cấp quyền hẹp. |
| Quét và gỡ dữ liệu mồ côi | Phần lớn không áp dụng, Backlog | Realm không lưu `alliance_id` trùng ở hai bảng: thành viên chỉ nằm trong `dravio_members`, có khóa ngoại tới `dravio_guilds` và `dravio_profiles`. Tập kết hết hạn được giải quyết khi đọc. Chưa có bản đồ chiếm ô hay cờ `ON_MARCH`. Backlog: khi D15 có ô bị chiếm và đội đang hành quân, thêm tác vụ quét theo từng realm, chạy ngoài giờ cao điểm, `lock_timeout` ngắn, theo lô; chỉ ghi log và gỡ các trạng thái có quy tắc rõ (ô trỏ tới đảo không còn ở đó, đội hành quân quá thời gian tối đa), không tự sửa tài sản người chơi. Ứng viên ngay khi cần: tập kết có `ends_at` quá 10 phút mà chưa có `result`. |

## 2. Gacha, cộng dồn hiệu ứng, lực chiến, đơn vào bang

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Tích trữ trứng/rương phá doanh thu rồng mới | Không áp dụng ở P1, Backlog | Không bán trứng/rồng bằng tiền thật và không có loot box trả tiền. Backlog nếu sau này có trứng sự kiện ngẫu nhiên: mỗi loại trứng gắn một bể theo mùa cố định, mô tả vật phẩm ghi rõ danh sách loài, rồng mùa mới thuộc trứng mới. |
| Cộng dồn hiệu ứng và chống khóa cứng | Đã có, Chờ duyệt phần mới | Đã có: mọi trạng thái trong `statuses.json` dùng `refresh_no_magnitude_stack` (cùng loại chỉ làm mới thời gian, không cộng mức); khống chế cứng tối đa 3 giây trong mỗi 10 giây (`combat_rules.json` `hard_cc_max_seconds_in_10s`, vượt thì hiện "Kháng"); mỗi rồng tạo tối đa 1 trạng thái mỗi 3 giây, mỗi mục tiêu 1 phản ứng nguyên tố mỗi 2 giây. Chưa có kỹ năng giảm giáp. Chờ duyệt: (a) hai trạng thái khác nhau cùng chỉ số (Ướt −10% và Nặng nề −20% tốc độ di chuyển) chưa có luật kết hợp (`status-components.mjs` ghi rõ chưa xử lý cộng dồn tốc độ): cộng, hay chỉ lấy mức cao nhất; (b) cửa sổ miễn nhiễm khống chế sau khi hết Trói/Đóng băng; (c) phân tầng hiệu ứng có thể thanh tẩy. |
| Tách Tổng lực chiến và Lực chiến đội hình | Đã có ở realm, Backlog | Lực chiến hiển thị trên realm và dùng cho tranh Hải đăng tính từ đội hình (`social.mjs` `onProfile`: công + thủ + máu/10 của từng rồng), không gồm công trình hay rồng thợ. Backlog khi mở D15/KvK: điểm Thịnh vượng đảo chỉ dùng cho xếp hạng phát triển; ghép cặp, hiển thị trước PvP và tuyển quân dùng lực chiến đội hình. |
| Spam đơn xin vào bang, bảng ghim chiến thuật | Không áp dụng hiện tại, Backlog | Realm thử nghiệm chỉ có chế độ mở, vào thẳng, không có hàng đợi duyệt. D16.05 đã ghi chế độ duyệt đơn có giới hạn đơn và chống spam. Backlog khi làm chế độ duyệt: điều kiện tối thiểu (cấp Lõi Đảo, lực chiến đội hình), đơn treo quá 24 giờ tự hủy, giới hạn số đơn đang chờ của mỗi bang; bảng ghim chỉ đạo của R4/R5 tách khỏi luồng chat. |

## 3. Client Unity

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Văn hóa máy (`CultureInfo`, chữ `i` Thổ Nhĩ Kỳ) | Đã có phần lớn, Đã làm phần còn lại | Đã có: các phép parse và định dạng thập phân đều truyền `InvariantCulture`; hiển thị số qua `Fmt` theo hồ sơ locale của ngôn ngữ game. Đã làm: `Core/Text/CulturePolicy.cs` đặt Invariant cho mọi luồng trước khi nạp scene (`App/PlatformPolicies.cs`); `Client/tools/check-culture.mjs` chặn trong CI các lời gọi `ToUpper()`/`ToLower()`, parse số/ngày không có provider, `ToString("0.##")`/`"N0"` không có provider; sửa hai chỗ còn sót (`RealmPanel.Sea`, `QaBugReporter`). Test `PlatformPolicyTests` chạy trên vi-VN, de-DE, tr-TR. |
| Phình cache Addressables, kiểm tra dung lượng trống | Không áp dụng hiện tại, Backlog | Client chưa dùng Addressables khi chạy, gói cài đặt chứa toàn bộ tài nguyên. Backlog khi đưa Addressables vào: sau khi tải catalog mới gọi `Addressables.CleanBundleCache` để xóa gói không còn trong catalog; trước khi tải kiểm dung lượng trống ít nhất gấp 2 lần kích thước tải, thiếu thì báo người chơi và không bắt đầu. |
| Lớp chặn chạm treo màn hình | Đã có phần lớn, Đã làm phần còn lại | Đã có: UI không dùng tấm chặn trong suốt khi chờ máy chủ; nút bị tắt theo trạng thái (`CampaignBusy`, `Syncing`), lệnh mạng có timeout 15 giây rồi về trạng thái lỗi có nút thử lại; hộp xác nhận chặn HUD vì chờ chính người chơi. Lớp còn có thể phủ kín màn là nền mờ hướng dẫn khi không tìm thấy đích. Đã làm: `Core/InputBlockWatchdog.cs` và `TutorialOverlay` nhả nền mờ sau 8 giây không có đích, ghi `input-watchdog` vào log (bản QA gửi kèm báo lỗi); đích xuất hiện lại thì lớp hướng dẫn quay lại. Backlog: gửi sự kiện này về hệ giám sát khi có kênh báo lỗi production. |
| Ngủ màn hình theo ngữ cảnh | Đã làm | `Core/ScreenWake.cs` và `ScreenWakeDriver`: chỉ giữ sáng khi đang xem lại trận (không tạm dừng) hoặc đang đếm ngược tập kết; ngoài ra trả về chế độ tự tắt của hệ điều hành. Không dùng lease, màn bị đóng thì sau 2 giây tự nhả. Backlog: khi có tải gói lớn, màn tải gọi `ScreenWake.Request`. |

## 4. Minh bạch xác suất, tài sản AI, khảo sát, ASO

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Bảng xác suất sinh từ dữ liệu máy chủ | Không áp dụng ở P1, Backlog | Không có vật phẩm ngẫu nhiên trả phí. Nếu sau này có (phải qua luật mới): bảng tỷ lệ trong game và trên web đọc trực tiếp từ cùng tệp cấu hình máy chủ dùng để quay, gồm tỷ lệ theo loài, thay đổi khi đạt bảo hiểm mềm hay danh sách ước; không gõ tay vào tệp dịch. Thêm kiểm tra CI so tổng tỷ lệ bằng 100% và khớp bản công bố. Bổ sung vào cổng IAP của [P3-IAP-GUARDRAILS](P3-IAP-GUARDRAILS-V1.md). |
| Quản lý tài sản có hỗ trợ AI | Backlog | Hợp đồng họa sĩ thuê ngoài: khai báo nguồn gốc từng tài sản (vẽ tay, có AI hỗ trợ, công cụ nào), chuyển giao tệp nguồn phân lớp (PSD, Spine) cho mọi nhân vật chính, cam kết không dùng mô hình huấn luyện trên tác phẩm không có phép. Lưu cùng hồ sơ duyệt skin hiện có (`check-skins.mjs` đã lưu người duyệt và SHA-256). Nếu phát hành trên Steam: điền mục kê khai nội dung AI. |
| Khảo sát vi mô trong game | Backlog | Khảo sát 5 câu điều khiển từ cấu hình từ xa, thưởng Đá Quý miễn phí khi điền xong, kèm theo dõi chỉ báo rời bỏ sớm (giảm đột ngột lượt Hỗ trợ Liên minh, 48 giờ không vào sau trận thua lớn). Cần kênh cấu hình production và luồng phân tích `events.mjs`; phần thưởng phải qua GCD và mức trần kim cương miễn phí. |
| Tự động hóa ảnh và metadata cửa hàng | Backlog | Scene chụp ảnh tự động trong Unity (dữ liệu mẫu cố định, mỗi ngôn ngữ, mỗi kích cỡ) cộng Fastlane `supply` cho Google Play. Hiện chỉ phát hành Android nên chưa cần `deliver` (App Store). Làm khi gần soft launch. |

## Câu hỏi chờ Duy Anh

Luật mới về cộng dồn khác nguồn, miễn nhiễm khống chế và thanh tẩy (mục 2) chưa ghi vào đặc tả. Khi chốt, ghi vào D09 và `combat_rules.json`, rồi khóa lại freeze.
