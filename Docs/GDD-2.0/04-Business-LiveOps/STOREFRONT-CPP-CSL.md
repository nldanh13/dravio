# Trang cửa hàng tùy biến và mời bạn đúng Vương quốc

Trạng thái: **kế hoạch vận hành và mã nền, tắt mặc định**. Chưa có tài khoản App Store Connect hay Play Console nào được cấu hình trong kho. Chưa có tên miền mời được duyệt. Không thêm SDK quảng cáo hay đo lường bên ngoài. Mọi số liệu giới hạn bên dưới đã đối chiếu tài liệu chính thức tháng 12/2026; kiểm lại trong console trước khi chạy chiến dịch.

## 1. Vì sao cần

Người xem video "Nuôi và lai rồng" mà vào trang Store toàn ảnh chiến trận liên minh sẽ dễ thoát. Mỗi nhóm video quảng cáo cần một trang Store có ảnh, video xem trước và câu mô tả khớp với đúng nội dung họ vừa xem.

## 2. Trang tùy biến theo nhóm quảng cáo

### Nhóm nội dung

| Mã nhóm | Thông điệp | Ảnh chụp màn hình (thứ tự) | Video xem trước |
|---|---|---|---|
| `breed` | Nuôi và lai tạo rồng | Ổ ấp và trứng nở, cặp bố mẹ, rồng con lớn, cây phả hệ, đảo có rồng thợ | Trứng nở và rồng con đi làm |
| `alliance` | Liên minh đánh Thánh Địa | Bảng tập kết, đội 5 rồng, trận PvE nhiều người, nhật ký liên minh, bản đồ vương quốc | Tập kết 60 giây và kết quả |
| `island` (mặc định) | Xây đảo bay | Đảo theo cấp, công trình, rồng thợ thu hoạch, Lõi Đảo | Zoom từ đảo ra quần đảo |

Chỉ dùng hình chụp từ bản build thật và đúng tính năng người chơi có được trong bản đó. Không đưa tính năng đang tắt (P2/P3, IAP, shop) lên ảnh Store. Ảnh phải dùng font trong danh sách trắng giấy phép.

### iOS: Custom Product Pages

- Tối đa 70 trang tùy biến cho mỗi app (Apple nâng từ 35 lên 70 năm 2025). Mỗi trang có URL riêng dạng `https://apps.apple.com/app/id<APP_ID>?ppid=<PAGE_ID>`.
- Mỗi trang đổi được ảnh chụp, video xem trước và câu quảng bá. Tên app, biểu tượng và mô tả chính giữ nguyên.
- Từ năm 2025, trang tùy biến có thể gắn từ khóa để xuất hiện trong tìm kiếm tự nhiên, và có thể gắn deep link riêng cho từng trang.
- Gắn `ppid` vào chiến dịch Apple Search Ads và vào link của từng nhóm video trên mạng xã hội.
- Duyệt trang tùy biến là quy trình riêng, độc lập với bản build. Chuẩn bị trước ít nhất 1 tuần.

### Android: Custom Store Listings

- Tối đa 50 custom store listing. Mỗi listing nhắm theo quốc gia, theo chiến dịch Google Ads, hoặc theo URL riêng.
- URL dạng `https://play.google.com/store/apps/details?id=<PACKAGE>&listing=<LISTING_NAME>`. Listing name đặt theo mã nhóm, ví dụ `breed`, `alliance`.
- Đổi được tên ngắn, mô tả, đồ họa và video. Mỗi listing có thể dịch theo ngôn ngữ như listing chính.

### Đo hiệu quả, không dùng SDK ngoài

- Theo dõi theo trang trong App Store Connect (Analytics → Product Page) và Play Console (Store listing performance).
- Trong game chỉ đo FTUE hiện có (`DRAVIO_REALM_FTUE`). Không thu IDFA/GAID, không ghép dữ liệu người dùng giữa hai nền tảng.
- So từng trang với trang mặc định sau ít nhất 7 ngày và đủ lượt xem. Giữ trang thắng, gỡ trang thua.

## 3. Mời bạn vào đúng Vương quốc (deferred deep link)

### Luồng

1. Người mời mở Vương quốc và yêu cầu mã mời (op `invite` trên social socket). Máy chủ cấp mã dạng `<realm_id>.<26 ký tự base32>`, hạn 7 ngày.
2. Game tạo link `https://<tên miền mời>/i/<mã>`. Trang web đó (cần dựng riêng, tĩnh) hiển thị mã, nút sao chép và hai nút Store:
   - Android: `https://play.google.com/store/apps/details?id=<PACKAGE>&referrer=dravio_invite%3D<mã>`.
   - iOS: link App Store, có `ppid` của trang mặc định hoặc trang `alliance`.
3. Người được mời cài game.
   - Android: lần mở đầu, `DeferredInviteIntake` đọc **Google Play Install Referrer** và nhận mã.
   - iOS: Apple không có cơ chế deferred deep link chính thức. Người chơi bấm **Nhập mã mời** và dán mã đã sao chép ở trang mời. Có thể thêm SDK bên thứ ba sau này qua giao diện `IDeferredLinkSource`, không đụng code nghiệp vụ.
   - Đã cài sẵn: Universal Link / App Link `https://<tên miền mời>/i/<mã>` hoặc `dravio://invite?code=<mã>` mở thẳng game.
4. Mã được giữ trên máy tối đa 7 ngày cho tới khi tạo tài khoản. Mã đầu tiên hợp lệ được giữ, link sau không âm thầm đổi vương quốc.
5. Tạo tài khoản: hiện vẫn là lệnh operator `--provision --invite <mã>` (xem [OPERATIONS](../../../Backend/Realm/OPERATIONS.md#mời-bạn-vào-đúng-vương-quốc-thử-nghiệm)). Khi có đăng nhập công khai theo cổng D01, mã đi cùng yêu cầu tạo tài khoản và dùng đúng hàm `redeemer` đó.

### Quy tắc

- Mã chỉ định tuyến. Nó không đăng nhập, không cấp vật phẩm, tiền hay phần thưởng, và không lộ UID của người mời.
- Mã dùng một lần. Đổi mã, tạo tài khoản và ghi quan hệ mời nằm trong một giao dịch: mã sai, hết hạn, đã dùng hoặc thuộc vương quốc khác thì không có tài khoản nào được tạo.
- Người mời cần Nhà chính cấp 3, tối đa 5 mã chưa dùng và 10 mã mỗi 24 giờ. Gửi lại cùng request ID nhận lại đúng mã cũ.
- "Nằm cạnh đảo người mời": hiện đảo của mỗi người là riêng tư, chưa có bản đồ đặt đảo chung (D15 thuộc P2, đang tắt). Máy chủ ghi `neighbor_of` trong `dravio_referrals` để dùng khi bản đồ đó được mở. Chưa có thay đổi vị trí nào trong game.
- Không thưởng cho việc mời. Thưởng mời bạn là một quyết định kinh tế riêng (D11/D24), cần PR và phê duyệt riêng.

### Việc còn lại ngoài code

| Việc | Ai | Ghi chú |
|---|---|---|
| Chọn tên miền mời, dựng trang tĩnh `/i/<mã>` | Vận hành | Không thu cookie hay dữ liệu cá nhân trên trang |
| `apple-app-site-association` với `applinks` cho `/i/*` | iOS | Thêm Associated Domains vào entitlement, rồi ghi tên miền vào `InviteConfiguration.ApprovedHost` |
| `assetlinks.json` và intent filter `autoVerify` cho `/i/*` và scheme `dravio` | Android | Cùng PR với ApprovedHost |
| Thêm Gradle `com.android.installreferrer:installreferrer` | Android | Thiếu thư viện thì nguồn referrer im lặng, không lỗi |
| Ô **Nhập mã mời** ở màn tạo tài khoản | Client | Gọi `DeferredInviteIntake.Enter`. Chặn tới khi có luồng tạo tài khoản công khai |
| Tạo trang CPP/CSL cho `breed`, `alliance`, `island` | Marketing | Theo bảng §2 |

## Nguồn đối chiếu

- [Apple: Custom product pages on the App Store](https://developer.apple.com/app-store/custom-product-pages/)
- [Apple: Enhancements to help you submit and market your apps and games (10/2025)](https://developer.apple.com/news/?id=gf6mgrs6)
- [Google Play Console Help: Create custom store listings](https://support.google.com/googleplay/android-developer/answer/9867158)
- [Google Play: Custom store listings](https://play.google.com/console/about/customstorelistings/)
- [Android Developers: Play Install Referrer Library](https://developer.android.com/google/play/installreferrer/library)
