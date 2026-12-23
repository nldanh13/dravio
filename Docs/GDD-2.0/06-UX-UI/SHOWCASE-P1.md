# SHOWCASE_V1 — Chia sẻ thành quả P1

**Trạng thái:** phạm vi thiết kế P1 đã bổ sung theo yêu cầu người dùng, chưa runtime/production. Chia sẻ ảnh ra ngoài qua hành động chủ động của người dùng trên thiết bị, không mở giao tiếp trực tiếp/gián tiếp giữa UID bên trong dịch vụ Wings to Light. Không thay BUS 1.0 về IAP, chat, region, P2 solo hoặc gate P3. Đọc [CURRENT](../../CURRENT.md), [DIR](../00-Product/DIR-2026-12-06-Direction.md), [ROSTER_V1](../01-Gameplay/D05-Dragon-Roster-Preservation.md). Tính năng phải qua gate riêng trước khi bật ở mỗi vùng; không khẳng định miễn thủ tục pháp lý.

## 1. Mục tiêu và phạm vi

Giảm cảm giác chơi cô lập trong bản đầu: cho người xây đảo và sưu tầm ghi nhận thành quả và chia sẻ tự nguyện. Không giả định tăng retention đã được chứng minh. Không ép chia sẻ để nhận thưởng hoặc hoàn thành tutorial; không referral, bonus, nhiệm vụ chia sẻ, thông báo lôi kéo, lượt thích, xếp hạng hay tính số lần share vào thành tích. Không thêm currency, gameplay buff, thay timer, giá, gen, odds hoặc nguồn/sink. 20 màn PvE và active/owned cap giữ nguyên.

| Phạm vi | P1/P2 | Sau |
|---|---|---|
| Chụp đảo của chính mình và xuất ảnh | Ứng viên bật sau gate | Giữ |
| Tạo thẻ cá thể rồng của chính mình (kể cả preserved) | Ứng viên bật sau gate | Giữ |
| Mã loài/form catalog không định danh | Có thể in trong thẻ, không phải mã truy cập cá thể | Giữ |
| Hồ sơ công khai, mã cá thể có thể tra cứu, link thăm đảo | Tắt, không tạo endpoint | P3 ứng viên riêng |
| Read-only visit, danh bạ, feed, leaderboard, reactions, chat | Tắt | Gate P3/P3+ riêng |

Không có upload ảnh lên Wings to Light, share URL do server cấp, QR token, public storage bucket, anonymous lookup, CDN ảnh người chơi, in-app inbox người gửi, deep link tới UID hay invitation. Người nhận chỉ nhận file ảnh, không thể truy cập account/đảo/rồng hoặc xác minh quyền sở hữu qua ảnh. Ảnh có thể bị chỉnh sửa bên ngoài, không phải bằng chứng giao dịch/ownership. Không tạo yêu cầu cài app, không thu contacts, không gửi tự động. Người dùng có thể chọn ứng dụng ngoài qua native share sheet; ứng dụng nhận file hoạt động theo chính sách riêng. Không có quyền kiểm soát bản sao đã chia sẻ ngoài game, phải báo rõ trước khi xuất.

## 2. Hai mẫu ảnh trong màn hiện có

| Mẫu | Điểm vào | Nội dung được phép | Kích thước mục tiêu |
|---|---|---|---|
| Island postcard | S20 đảo → menu phụ → Chụp đảo | Cảnh 3D đảo hiện có, công trình/trang trí đã mở, tối đa active entities theo cap hiện hành, ánh sáng hiện tại hoặc preset hình ảnh không thay trạng thái; chữ Wings to Light + mẫu tiêu đề hệ thống đã dịch | 1280×720 PNG, fallback 960×540 |
| Dragon card | S32 hồ sơ rồng → menu ⋯ → Chia sẻ rồng | Chân dung/preview của đúng cá thể thuộc UID hiện hành, tên loài catalog, họ, form, độ hiếm, cấp, giai đoạn tuổi, nguyên tố đã biểu hiện, dấu đột biến đã được khám phá và cho phép hiển thị; watermark Wings to Light | 720×900 PNG, fallback 576×720 |

Không tạo thêm screen ID; preview là state/panel cục bộ trong S20/S32, dùng modal/layout hiện có. Rồng preserved cho phép xem và tạo thẻ từ preview một cá thể, không activate, không tạo entity sống hoặc tick biology. Không chụp gen ẩn/seed/server IDs, không dùng portrait từ cá thể người khác. Tắt tên tự đặt, tên thủ lĩnh, nickname, custom text, clan, player code, UID, account/session, email/phone, tài nguyên/số dư, timestamp riêng, đường dẫn debug, tọa độ chiến thuật chi tiết và dữ liệu riêng tư. Không in phả hệ cha mẹ có tên tự đặt; chỉ badge catalog công khai. Bắt buộc whitelist trường, không serialize hồ sơ rồi blacklist. Chỉ dùng asset/config/version đã duyệt và dữ liệu của UID hiện hành đã nạp; nếu chưa sẵn sàng, báo thử lại, không gọi API riêng để lấy dữ liệu khác. Không hình ảnh camera/microphone/ảnh tải từ người chơi. Mẫu ảnh không được gắn giá mua hoặc lời mời chi tiền.

## 3. Luồng trải nghiệm và giới hạn

- Sau hoàn tất tutorial, phiên hợp lệ và policy export của khu vực/độ tuổi cho phép. Mặc định export tắt nếu không xác định được quyền, đặc biệt tài khoản chưa trưởng thành/tuổi chưa rõ cho tới review bảo vệ trẻ em. Dùng entitlement/policy của session hiện có; không thu DOB/PII mới. P1 vẫn online-authoritative; không mở gameplay offline. Mất mạng/phiên hết hạn/region gate chưa biết: không tạo export mới, dọn preview tạm khi phiên invalid. Native share sheet đã giao file thì không thể thu hồi.
- Mở menu, chọn Chụp đảo/Chia sẻ rồng → tạo composition riêng từ dữ liệu đã load (không raw screenshot HUD, overlays hoặc notifications) → preview toàn bộ ảnh → người chơi chọn Chia sẻ hoặc Hủy. Không tự mở app khác hoặc đăng bài. Trợ năng label, focus, nút back và lỗi có bản dịch vi/en, L10N gate.
- Chỉ render một ảnh tại một thời điểm, giữ nguyên camera/job/island state; không pause clock server. Tách preview camera/RT, không thêm rig đảo; dispose texture/mesh và phục hồi UI khi cancel, lỗi, background hoặc session đổi. Budget thử nghiệm: 1280×720/720×900 max; một PNG ≤2 MiB, downscale 1 lần nếu vượt; không giảm chất lượng làm sai thông tin; nếu vẫn vượt, fail an toàn. Dùng thư mục tạm riêng, random filename không PII, encode sạch metadata (không EXIF/tEXt riêng tư, không GPS), chỉ cấp quyền đọc file đó cho native share flow. Không xin quyền đọc toàn thư viện hoặc filesystem rộng. Không ghi vào gallery mặc định; người dùng có thể lưu ở app đích nếu được. Cleanup theo lifecycle/TTL tối đa 24h, không xóa file đang được hệ điều hành đọc; purge orphan khi khởi động, không dùng lại file cũ khi đổi UID. Thiết kế chi tiết native bridge/grant và timeout cần test trên Android mục tiêu. Không upload/auto backup/analytics ảnh, không log recipient/app đích. Không server writes/ledger/request_id; không phát sinh API domain. Rate local: một render đồng thời, cooldown 3s từ lần render kết thúc; không tự retry nhiều lần.
- Câu chữ: ui.showcase.island / dragon / preview / share / cancel / unavailable / permission / failed / too_large / external_warning. "Ảnh sẽ được chia sẻ ra ngoài Wings to Light theo lựa chọn của bạn; bản sao ngoài game không thể thu hồi." Mẫu chữ do game tạo, không textbox. Không chấm đỏ hoặc popup ép chia sẻ. Khoe rồng từ hatch/evolution receipt có thể mở lại S32 sau khi đã nhận kết quả, không chia sẻ outcome pending.

## 4. Server, privacy, vận hành và đo lường

Chỉ 2 action local (`UI_island_showcase`, `UI_dragon_profile_showcase`) trong ux_action_additions; endpoint "—", operation local, request_id_required false. Gate từ manifest.business_social_policy.local_showcase: thiết kế P1, runtime off, region/age + QA approval trước mở; không mở P2–P4, không đổi module flags. Không cấp cross-UID lookup, thêm table, bucket, cron, Realtime, upload, public API hoặc vendor SDK marketing. Nguồn data vẫn private và RLS theo D23; nội dung tự đặt không bao giờ được đưa vào mẫu, ẩn HUD bằng composition, không chỉ che bằng overlay có thể lỗi.

Khi có privacy/analytics approval, đo aggregate local preview success/failure, share-sheet opened (không suy diễn gửi thành công), render ms/peak memory, số lần sử dụng, theo cohort sưu tầm/xây đảo đã đồng ý; không thu ảnh, tên, ID cá thể, app đích hay recipient. Không tự gửi telemetry bởi đặc tả này. Playtest 5–10 người mỗi nhóm là target nhỏ để tìm UX lỗi, không kết luận retention; sau beta so cohort D7/D30, tỉ lệ quay lại sau khi hoàn thành PvE, hatch/evolve, khảo sát động lực. Nếu không đủ hiệu quả, điều chỉnh feature, không tăng reward. Không cam kết giảm CAC hoặc chi phí server định lượng trước đo.

## 5. Gate và 12 ca kiểm thử

| ID | Ca kiểm thử | Kết quả |
|---|---|---|
| SH01 | Đảo HQ25, 40 active/1000 owned | Render đúng cảnh, không spawn 1000 rig, ảnh không HUD |
| SH02 | Rồng preserved hiếm/đột biến | Thẻ đúng preview, không activate, không XP/no/health delta |
| SH03 | Tên chứa PII/ký tự độc hại, tên thủ lĩnh, HUD notification | Không xuất bất kỳ text tự đặt/PII |
| SH04 | Hidden genome, pending evolution/battle | Chỉ dữ liệu đã commit và whitelist, không seed/ID |
| SH05 | Chọn hủy preview/native share | Không reward, mutation, notification hoặc auto resend |
| SH06 | Export gate off, guest/age/region chưa đủ quyền, session hết hạn | Từ chối, không file mới; dọn tạm đúng lifecycle |
| SH07 | Đổi UID/session khi đang render | Không chia sẻ ảnh UID cũ; discard result |
| SH08 | Low memory, thiếu asset, ảnh >2 MiB | Fallback một lần hoặc fail; giải phóng tài nguyên, phục hồi UI |
| SH09 | Native chooser không có app, lỗi URI permission, app background | Không crash hoặc grant file khác; cleanup an toàn |
| SH10 | Scan ảnh, metadata, network trace | Không PII/metadata riêng; không upload/analytics ảnh; không call cross-UID |
| SH11 | Direct request profile/visit/friend/chat ở P1/P2 | FEATURE_LOCKED/không endpoint, không side effect |
| SH12 | vi/en, text scale, xoay/resume và máy thấp | Không cắt label, không thay camera/gameplay; FPS/memory theo D21/D23 |

Trước release: duyệt region/age/privacy và chính sách nền tảng, xác nhận legal scope riêng; security test hai UID, kiểm ảnh thực bằng snapshot/golden tests, kiểm native share flow trên thiết bị thật, test không mutation/không backend network mới, đo memory/frame spikes, LQA và kill switch. Mục tiêu render p95 ≤2s trên máy thấp (chưa đo), không làm sập app. Thiết kế read-only visit/mã public cần quyết định riêng, security/abuse/age/region/legal/load/support và mới được mở sau gate P3. Không đồng nghĩa không chat là đủ điều kiện pháp lý. Tất cả runtime, đo tải và retention chưa chạy.
