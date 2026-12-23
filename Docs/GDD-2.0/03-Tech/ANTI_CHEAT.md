# Chống gian lận và chế tài

**Trạng thái:** đề xuất, cần duyệt. Nền tảng đã có: máy chủ có thẩm quyền, client chỉ gửi ý định (MASTER §6), trận tính trọn trên máy chủ (DIR.01), idempotency và ledger (D23), kiểm tra lệnh combat (D13.49). Tài liệu này bổ sung lớp client, phát hiện bất thường, đa tài khoản và chế tài.

## 1. Mối đe dọa
| Mối đe dọa | Ví dụ | Mức rủi ro với Wings to Light | Lớp chặn |
|---|---|---|---|
| Sửa client | Đổi số trong bộ nhớ, sửa APK | Thấp: máy chủ quyết định kết quả | Máy chủ có thẩm quyền; Play Integrity |
| Gọi API trực tiếp | Script gửi lệnh nhanh, bot farm PvE | Trung bình | Rate limit, kiểm tra thời gian, Play Integrity |
| Gửi lặp | Gửi lại một lệnh để nhận thưởng hai lần | Thấp | `request_id` idempotency (D23) |
| Đổi giờ máy | Rút ngắn thời gian chờ | Thấp | Chỉ dùng giờ máy chủ (D12, D23) |
| Đa tài khoản | Tài khoản phụ nuôi tài khoản chính qua giao thương, lai hợp đồng, liên minh | **Cao** khi bật P3 | Điều kiện mở, giới hạn chuyển, phát hiện liên kết |
| Lỗi logic | Lỗi máy chủ cho thưởng sai | Trung bình | Kiểm tra bất biến ledger, cảnh báo |
| Chiếm tài khoản | Lộ mật khẩu, mua bán tài khoản | Trung bình | Liên kết tài khoản, một phiên thiết bị (D01) |

## 2. Lớp client
- **Play Integrity API:** gọi khi đăng nhập và trước các lệnh có giá trị (claim thưởng lớn, giao thương). Máy chủ xác minh token. Thiết bị không đạt thì vẫn cho chơi nhưng gắn cờ và tắt giao thương/PvP xếp hạng; không chặn cứng vì nhiều máy rẻ hoặc đã root hợp pháp.
- Không đầu tư chống debug hay mã hóa nặng trên client: không đáng chi phí khi máy chủ đã quyết định kết quả.

## 3. Lớp máy chủ
- **Rate limit** theo tài khoản và theo IP băm: ví dụ tối đa 2 lệnh `battle/resolve` mỗi 10 giây, 60 lệnh ghi mỗi phút. Chốt số sau đo P0.
- **Kiểm tra hợp lệ transaction:** BATTLE_TX_V1: request_id/battle_id, quyền đội hình, snapshot/version, reservation, lease/fence, finalize/receipt đúng một lần, server time và quota. Replay 1×–4×, Skip, đóng app hoặc xem lại sau commit không tạo reward/command mới; không dùng thời lượng xem hoặc số lần Skip làm bằng chứng gian lận. Rate limit dựa trên server admission và load, không tính retry idempotent thành trận mới; chỉ gắn cờ bằng tín hiệu server độc lập.
- **Bất biến ledger:** tổng số dư = tổng giao dịch; không có giao dịch tạo tài nguyên ngoài nguồn cấu hình. Chạy kiểm tra hằng giờ, cảnh báo khi lệch.
- **Trần ngày:** thưởng PvE lặp, Tháp (5 trận/ngày), kim cương miễn phí đều có trần (D20.38, DIR.12) nên bot chỉ đạt tối đa như người chơi chăm.

## 4. Đa tài khoản (trước khi bật P3)
- Chỉ tài khoản đã liên kết (D01), nhà chính tối thiểu (đề xuất 10) và tuổi tài khoản tối thiểu (đề xuất 14 ngày) mới được giao thương, lai hợp đồng.
- Giới hạn giá trị chuyển mỗi ngày giữa hai tài khoản và giá trị nhận mỗi ngày.
- Phát hiện: cùng thiết bị, cùng dấu vết mạng băm, chuyển một chiều lặp lại, tài khoản mới chỉ chuyển đi. Gắn cờ để người xem xét, không tự phạt.

## 5. Chế tài
| Mức | Khi nào | Biện pháp | Ai quyết định |
|---|---|---|---|
| 0. Ghi nhận | Một tín hiệu nhẹ | Gắn cờ, theo dõi | Tự động |
| 1. Cảnh cáo | Tín hiệu lặp lại, giá trị nhỏ | Thư cảnh báo trong game | Admin |
| 2. Thu hồi | Lợi ích bất hợp lệ xác định được | Rollback giao dịch từ ledger, giữ phần hợp lệ | Admin, có audit |
| 3. Khóa tính năng | Gian lận giao thương/PvP | Tắt giao thương/PvP 7–30 ngày | Admin |
| 4. Khóa tạm | Bot, khai thác lỗi có chủ ý | Khóa tài khoản 7–30 ngày | Admin, hồ sơ bằng chứng và audit |
| 5. Khóa vĩnh viễn | Tái phạm, gian lận quy mô | Khóa vĩnh viễn, thông báo lý do | Admin xác nhận lại sau ≥24h |

- Mọi biện pháp ghi audit (D23), có thông báo lý do và **kênh khiếu nại** trong 30 ngày ([hỗ trợ](../04-Business-LiveOps/SUPPORT_COMMUNITY.md)).
- Lỗi do game (không phải người chơi cố ý): thu hồi phần thừa, không phạt, kèm quà xin lỗi nếu ảnh hưởng nhiều người.
- Điều khoản sử dụng phải nêu rõ các hành vi bị cấm và mức xử lý ([pháp lý](../04-Business-LiveOps/LEGAL_COMPLIANCE.md)).

## 6. Solo review
[FEASIBILITY_V1](../00-Product/FEASIBILITY-V1.md): review lần hai là cùng admin, không phải kiểm duyệt độc lập. AI chỉ tổng hợp bằng chứng, không ra quyết định ban. Ghi case ID, receipt/ledger, rule version, lý do, scope, expiry, bằng chứng phản chứng, audit 2 thời điểm và đường khiếu nại. Khóa tính năng có thời hạn khi cần bảo vệ khẩn, không ban vĩnh viễn tự động; khôi phục khi sai. Không phạt chỉ dựa vào IP/thiết bị/Skip.
