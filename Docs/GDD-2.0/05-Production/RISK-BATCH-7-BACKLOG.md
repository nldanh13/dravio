# Đối chiếu rủi ro đợt 7 và backlog

**Trạng thái:** backlog, không phải luật P1. Ngày 21/12/2026. Danh sách gốc viết cho server Go, Spine và UniTask. Wings to Light dùng Unity C# (model 3D + Playables, không Spine, không UniTask), IslandServer C#, Realm Node/Colyseus với PostgreSQL và Redis, chỉ Android, F2P không bán sức mạnh ([CURRENT](../../CURRENT.md) §2).

Ký hiệu: **Đã có** (repo đã xử lý), **Đã làm** (sửa trong đợt này), **Backlog** (ghi lại, chưa viết mã), **Không áp dụng**, **Đã chốt** (luật thiết kế mới Duy Anh duyệt 21/12/2026).

## 1. Chi phí mạng, giám sát, PostgreSQL

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Phí egress và truyền chéo AZ | Backlog | Repo chưa có hạ tầng cloud nào. Quy tắc khi dựng: host realm, PostgreSQL, Redis cùng một AZ; tài nguyên tĩnh qua CDN/kho không tính egress; theo dõi egress theo tuần. Ghi ở [RUNBOOKS](../../../Backend/Realm/RUNBOOKS.md#lưu-trữ-và-chi-phí-mạng-khi-dựng-production). Không chọn nhà cung cấp trong đợt này. |
| Bùng nổ nhãn metric | Đã làm | Không có Prometheus; thứ gần nhất là span OTLP trong `Backend/Realm/trace.mjs`. Tên endpoint đảo đến từ khung lệnh của client (tối đa 128 byte), nên client sửa đổi có thể tạo nhãn mới mỗi lệnh. Nay span chỉ giữ khóa trong `SPAN_ATTRIBUTES`, và `labelSet()` nhận tối đa 256 tên hợp lệ mỗi tiến trình, còn lại thành `other`. Log vẫn giữ giá trị gốc. Test: `test/storage-rules.test.mjs`. |
| Trễ bản sao đọc | Không áp dụng (ghi luật) | Không có read replica: mọi truy vấn đọc nút chính. Luật read-your-own-writes 5 giây, CSKH và hóa đơn luôn đọc nút chính, ngưỡng trễ 3 giây đã ghi sẵn trong [RUNBOOKS](../../../Backend/Realm/RUNBOOKS.md#đọc-bản-sao-khi-thêm-read-replica). |
| Khóa ngoại thiếu index | Đã làm | `Backend/Realm/ddl-lint.mjs` quét DDL khởi động: 28 bảng, 29 khóa ngoại, 7 khóa thiếu index (`dravio_admin_grants` maker/checker/account, `dravio_guild_log` actor, `dravio_chat_blocks` target, `dravio_chat_reports` target, `dravio_beacon_teams` account). Đã thêm index; bảng đã có dữ liệu dựng bằng `createIndexConcurrently`, nay có khóa advisory thử-lại để hai realm khởi động cùng lúc không xóa index đang dựng của nhau. Lint chạy trong `npm test` (CI realm-tests). |
| `SERIAL` 32-bit | Đã có + lint | Không bảng nào dùng `serial`: khóa là `uuid`, nhật ký vận hành dùng `bigint GENERATED ... IDENTITY`. Lint nay chặn `serial`, `smallserial` và `int ... IDENTITY`. Fixture `Backend/vs1` cũng không dùng serial. |

## 2. Tài khoản phụ, quấy rối, giá trị rồng, túi đồ

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Tài khoản nông trại hợp pháp | Không áp dụng (P3 tắt) | Cướp D14 chọn đối thủ qua matchmaking theo nhà chính và lực phòng thủ ([D14.15](../01-Gameplay/D14-Defense.md)), không chọn được nạn nhân cụ thể; chỉ cướp 10% phần vượt ngưỡng bảo vệ, kho không bao giờ đầy; item, trứng, rồng, trang bị không bao giờ bị cướp (D14.22). CURRENT cấm chuyển tài nguyên giữa UID. Nếu sau này mở tấn công trực tiếp trên bản đồ: thêm thuế hao hụt khi cướp lặp cùng mục tiêu trong 24 giờ, cần duyệt riêng. |
| Quấy rối bằng đội "1 rồng" | Không áp dụng (P3 tắt) | D14.13 chỉ một raid hoạt động mỗi đảo; D14.19 khiên 12–24 giờ sau khi bị đánh; matchmaking không cho chọn đảo VIP. Đấu giao hữu `battle.mjs` cần đối phương chấp nhận và có hồi 5 giây. Khi mở tấn công trực tiếp: ngưỡng lực chiến xuất kích theo cấp Lõi Đảo và gom trận không gây thiệt hại vào một báo cáo phụ. |
| Lệch giá trị rồng PvE/PvP | Đã chốt ([G3.12](P3-IAP-GUARDRAILS-V1.md#g312-nhãn-vai-trò-rồng-và-hệ-số-theo-ngữ-cảnh)) | Rồng đến từ lai tạo, không có gacha hay bán rồng, nên không có "hối hận sau khi nạp". Luật: thẻ rồng hiện 1–2 nhãn vai trò suy ra từ kỹ năng có sẵn (Thủ Bão, Đánh Boss, Công Thành, Đồn Trú), không thêm chỉ số; hệ số kỹ năng tách PvE/PvP khi PvP mở (P3). |
| Phình túi đồ, lò tái chế | Đã chốt cho P3 ([G3.13](P3-IAP-GUARDRAILS-V1.md#g313-lò-chuyển-hóa)) | P1 không thêm hệ thống lặp mới trước khi có bằng chứng playtest. Luật cho P3: Lò Chuyển Hóa đổi vật phẩm không còn dùng được (nguyên liệu nâng sao của rồng đã tối đa, xu sự kiện hết hạn) thành bụi nâng cấp theo tỷ lệ cố định; không bao giờ nhận rồng hay trứng; không đổi ra vé quay. Rồng thừa đã có luồng thả/bảo tồn ([D05](../01-Gameplay/D05-Dragon-Roster-Preservation.md)). |

## 3. Hoạt ảnh, giao diện, vòng đời, cảm giác tay

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Hoạt ảnh ngoài màn hình | Đã làm | Không có Spine: rồng và công trình là model 3D (`ModelView`, Playables) hoặc rig thủ tục (`WorldDragon`). Model trên đảo nay đặt `Animator.cullingMode = CullCompletely` (không tính xương, không skinning khi không camera nào thấy). Rig thủ tục bỏ qua khi ngoài khung camera đảo (`IslandCamera.InView`). Kéo camera xa hơn 110 m: cả hai cập nhật 15 lần/giây, lệch pha theo từng con (`Core/AnimationLod.cs`). Toàn cảnh vốn đã dừng tư thế. Chưa đo CPU/nhiệt trên máy thật. |
| Canvas trên màn dị biệt | Đã làm | Mọi canvas khóa "khớp chiều cao", nên máy tính bảng 4:3 và máy gập mở bị cắt hai bên. Nay dùng `CanvasFit` (Expand): màn dài khớp chiều cao như cũ, màn vuông hơn 16:9 khớp chiều rộng, tự đổi khi gập/mở. Sửa luôn ba chỗ tính dp bằng `Screen.height`. |
| Vùng chạm 44–48 dp | Đã làm, đã chốt | Token 48 "dp" là đơn vị canvas, không phải dp thật: với cỡ giao diện cũ 85% trên điện thoại ngang cao 360–412 dp, nút 48 chỉ còn 34–40 dp thật. Duy Anh chốt cỡ mặc định **100%** (khung H01); bản lưu cũ đang 85% tự lên 100% một lần (`SettingsDefaults.Migrate`), ai chọn 75% giữ nguyên. Nút biểu tượng và nút phụ còn được nới vùng chạm vô hình tới 48 dp, tối đa nửa khe 8: máy 412 dp đạt 48 dp, màn ngoài máy gập (360 dp) khoảng 47 dp. |
| Rò sự kiện C# và async mồ côi | Đã có + lint | Không có UniTask. Mạng chạy trên Task với hàng đợi được rút ở luồng chính (`RealmSocket`, `CommandBus` thăm `IsCompleted` trong coroutine), mỗi panel sở hữu và hủy socket của mình. Sự kiện tĩnh chỉ có `Loc.Changed` và `IslandBattleAudio.Muted`; `DevOverlay` đăng ký bằng lambda không gỡ được, đã sửa. `Client/tools/check-ui-lifetime.mjs` chặn lambda và thiếu `-=` trên sự kiện tĩnh và `State.Changed`, chặn `async void` và `Handheld.Vibrate()`; chạy trong CI. |
| Rung vi mô | Đã làm | Nút Rung trong Cài đặt đã có nhưng chưa nối. Nay `Core/Haptics.cs` + `UI/Kit/AndroidHaptics.cs` gọi `View.performHapticFeedback` (không cần quyền VIBRATE, tôn trọng cài đặt hệ thống): gõ nhẹ khi thu hoạch được xác nhận, xác nhận khi nâng cấp xong, mạnh khi nở rồng Huyền Thoại trở lên. Chưa thử trên máy thật. |
| Chỉ báo mạng 2 tầng | Đã làm | Trước: mất mạng là hiện ngay dải vàng; luồng chiến dịch hiện luôn màn offline toàn phần. Nay theo MOBILE_RECONNECT_V1: dưới 3 giây chỉ có chấm nhấp nháy ở góc phải (`island.net_cue`); 3–30 giây dải vàng không chặn chạm; từ 30 giây màn `offline_full`. Chập chờn ngắn không hiện "Đã kết nối" hay "Đang đồng bộ". Luồng chiến dịch chỉ hiện màn toàn phần khi ba lần thử lại 1/2/4 giây đều hỏng. |

## 4. Giá IAP, giả mạo, quảng cáo, ứng cứu sự cố

| Mục | Trạng thái | Chi tiết |
|---|---|---|
| Khoảng trống bậc giá và neo giá | Backlog (IAP) | Bổ sung cho [G3.06](P3-IAP-GUARDRAILS-V1.md#g306-đồng-bộ-giá-store-và-webshop): trước khi bật IAP, tài liệu kinh tế ghi bảng "USD trên mỗi đơn vị giá trị lõi" cố định cho từng bậc $0.99 / $4.99 / $9.99 / $19.99 / $49.99 / $99.99, có gói tiến độ ở $9.99–$19.99. Gói kỷ niệm không vượt 2 lần giá trị chuẩn của bậc; vượt phải duyệt riêng. Không gói nào bán sức mạnh. |
| Webshop giả mạo và app nhái | Backlog (ra mắt) | Trước soft launch: mua tên miền chính và biến thể gõ nhầm; Discord và trang chủ chỉ ghim một đường dẫn Webshop; chuẩn bị sẵn hồ sơ sở hữu (đăng ký nhãn hiệu, file gốc art, bản dựng có chữ ký) để gửi yêu cầu gỡ Google Play và báo phishing trong 24 giờ. Việc này cần pháp nhân và người thật (Duy Anh). |
| Khóa tài khoản quảng cáo | Backlog (UA) | Chưa chạy quảng cáo thật (OPERATIONS). Khi chạy: tài khoản dự phòng qua đại lý, không mở vương quốc mới khi luồng người chơi chưa ổn định 3 ngày, giữ kênh Creator Code (thiết kế ở PR 302). |
| Runbook và diễn tập | Đã làm | [Backend/Realm/RUNBOOKS.md](../../../Backend/Realm/RUNBOOKS.md): 10 kịch bản (host chết, nghẽn khóa, failover, WAL, Redis, khai thác kinh tế, client lỗi, lệnh chậm, khôi phục thời điểm, bồi thường) với lệnh kiểm chứng có thật trong repo, và lịch GameDay theo quý. |
