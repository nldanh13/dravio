# P1 — LQA và kiểm thử lỗi (Editor / Android)

## Phạm vi và nguồn
- `lqa-key-inventory.json`: phân loại toàn bộ 1024 khóa đăng ký trong UiStrings (bao gồm cả khóa dùng chung ngoài P1); 78 khóa trùng gói, 946 khóa chỉ có ở client. Danh sách trùng gói **không** có nghĩa đã native LQA: pack vẫn `draft_native_lqa_required`, production_allowed=false.
- 21 action P1 có endpoint nhưng thiếu DTO: ID, màn và endpoint trong inventory; phân biệt với điều hướng local và runtime chưa duyệt. Không mở thêm route.
- `node Client/tools/check-localization-lqa.mjs` kiểm copy trùng gói, inventory; dùng --report để xem candidate literal chưa đăng ký; khóa ghép động / chuỗi hard-coded cần kiểm tay. Khi nguồn thay đổi, chỉ dùng `--write` sau khi rà soát; không chỉnh GameData.
- Copy rút gọn chỉ ở khóa draft takeover/pending; không thay copy đã pin để ép vừa khung. LocalTutorialGameView và P1ActionRouter.Reason đã dùng khóa VI/EN; ID/schema/status chẩn đoán vẫn hiển thị nguyên giá trị. Thao tác local hậu tutorial có copy draft riêng, giữ xác nhận chi phí và lý do khóa. Chưa có kết quả đo toàn bộ UI; kiểm PlayMode không thay thế kiểm trên thiết bị.

## Checklist (chưa thực thi)
- [ ] Editor demo: mở từng màn P1 theo screen_actions; VI/EN, 100/125/150/175/200%, màn nhỏ và safe area. Kiểm title/body/tab, nút và lý do khóa, chữ dài/placeholder/tên rồng; không cắt, đè, mất dấu; cuộn tới CTA. Đo cả rộng và cao vùng chạm >= 48 dp; ghi screen/UxId, locale, scale, ảnh và kích thước.
- [ ] Editor authoritative: bật bảng action P1, đối chiếu từng missing-wire ID; disabled, có lý do, không Submit, không pending mới, không đổi wallet/revision, không chuyển sang demo. Kiểm thêm DTO nhưng runtime chưa duyệt và local navigation.
- [ ] Battle busy: một trận pending; thao tác tiếp bị khóa, hiển thị lý do và CTA đồng bộ; retry giữ request_id/payload; không tính thua, không thay tài sản khi chưa có receipt.
- [ ] Battle aborted: terminal rejected, không replay thắng/thua hay grant; refresh ready rồi mới mở trận mới; so wallet/revision với read server.
- [ ] Takeover: thiết bị thứ hai nhận takeover_required; không tự xác nhận; hủy/thoát không đổi phiên, xác nhận rõ ràng mới tiếp quản; pending cũ phục hồi đúng ID.
- [ ] Offline: bật airplane mode trước gửi và sau gửi, retry không xếp hàng mới; sau reconnect vẫn khóa đến ready, không nhân đôi receipt. Kiểm app background/kill/reopen.
- [ ] Android: máy thật, font scale hệ thống và in-game 100–200%, cỡ màn nhỏ; thử offline, takeover hai máy, battle với backend được duyệt. Nếu chưa có provider production thì ghi BLOCKED, không dùng demo làm bằng chứng.

## Lệnh kiểm tra
```sh
(cd Client/DotnetTests && dotnet test)
node Client/tools/check-localization-lqa.mjs
node Client/tools/check-unity6-compat.mjs
node Client/tools/check-skins.mjs
node GameData/check-all.mjs
```
GitHub Actions GameData chạy client-core, skins và GameData; Unity PlayMode/Android vẫn cần Editor/device. Không đánh dấu PASS khi chưa có log.
