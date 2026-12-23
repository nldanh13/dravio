# Phòng thủ nhiều lớp cho vương quốc Wings to Light

Tài liệu này mô tả các lớp bảo vệ máy chủ vương quốc, cái gì đã có trong mã, cái gì là việc hạ tầng phải làm khi triển khai, và cái gì còn bị chặn. Không lớp nào thay cho lớp khác. Máy chủ vẫn là nơi có thẩm quyền và kiểm tra mọi lệnh như trước.

Trạng thái chung: các module dưới đây đã có kiểm thử tự động trên Linux với PostgreSQL 16 và Redis. Chưa có dịch vụ Internet, chưa triển khai Cloudflare hay AWS, chưa có bản Android hoặc iOS. Không coi CI là bằng chứng vận hành thật.

## 1. Chống DDoS cho WebSocket

### Lớp biên (hạ tầng, chưa triển khai)

Máy chủ vương quốc chỉ lắng nghe trên `127.0.0.1`. Khi đưa ra Internet:

1. Đặt **Cloudflare Spectrum** (ứng dụng TCP/HTTPS, bật Argo Smart Routing nếu cần) hoặc **AWS Global Accelerator** trước cụm. Người chơi chỉ thấy IP anycast của lớp biên.
2. Tường lửa của máy gốc (security group, nftables) chỉ nhận cổng 443 từ dải IP công bố của nhà cung cấp lớp biên. Mọi nguồn khác bị chặn. IP gốc không được xuất hiện trong DNS, bản ghi lịch sử, email hệ thống hay chứng chỉ công khai. Nếu IP gốc từng lộ, đổi sang IP mới.
3. Giới hạn theo ASN và tốc độ kết nối mới đặt ở lớp biên: Cloudflare WAF/Rate Limiting theo `ip.geoip.asnum`, hoặc AWS WAF trên ALB sau Global Accelerator. Đây là nơi duy nhất có dữ liệu ASN chính xác.
4. Proxy TLS trên máy gốc (Caddy, nginx, Envoy) **ghi đè** `X-Forwarded-For` bằng IP người chơi mà lớp biên chuyển tới (Spectrum dùng Proxy Protocol v1/v2, Global Accelerator giữ IP nguồn). Proxy không được nối thêm vào header có sẵn.

### Lớp gốc (đã có trong mã)

`edge.mjs` giới hạn số kết nối WebSocket đồng thời theo dải IP ngay tại cổng Colyseus và cổng xã hội, trước khi tốn công xác thực hay truy vấn DB.

| Biến | Mặc định | Ý nghĩa |
|---|---|---|
| `DRAVIO_REALM_PREFIX_CONNECTIONS` | `64` | Số kết nối đồng thời tối đa cho mỗi dải /24 (IPv4) hoặc /48 (IPv6). |
| `DRAVIO_REALM_TRUST_PROXY` | `0` | Đặt `1` khi chạy sau proxy TLS trên cùng máy. Khi đó chỉ tin `X-Forwarded-For` có đúng một giá trị và đến từ loopback. Thiếu hoặc nhiều giá trị thì từ chối. |

Vượt giới hạn trả `503` và đóng socket. `/healthz` có thêm `capped` (số lần chặn) và `unsealed` (số khung không hợp lệ). Bộ đếm token toàn cục cho yêu cầu ghép phòng vẫn giữ nguyên.

## 2. Chống bot không đồ họa và dịch ngược gói tin

### Ký gói tin phiên (đã có, server và thư viện C# dùng chung; client Godot chưa có)

Socket xã hội hỗ trợ niêm phong phiên (`seal.mjs`, `Backend/Shared/Core/Net/SessionSeal.cs`):

- Client gửi `"seal":1` trong lệnh `auth`. Máy chủ trả `{"op":"seal","nonce":...}` trước mọi trạng thái.
- Khóa phiên là `HMAC-SHA256(mã tài khoản, "dravio-seal-v1|" + nonce)`. Khóa không bao giờ đi trên mạng.
- Mỗi lệnh sau đó có dạng `<16 byte MAC dạng hex>.<JSON>`, trong JSON có `seq` tăng đúng 1 đơn vị. Sai MAC, lặp `seq`, nhảy `seq` hay khung chưa niêm phong đều đóng socket với mã `4009`.

`DRAVIO_REALM_SEAL`: `optional` (mặc định, client cũ vẫn vào được), `required` (từ chối client không niêm phong với `CLIENT_UPDATE_REQUIRED`), `off`. Chuyển sang `required` khi mọi bản client đã cập nhật.

Lớp này chặn **phát lại, sửa và chèn** gói tin đã bắt được, kể cả giữa hai lần kết nối. Nó không chặn được bot nắm giữ mã tài khoản thật của chính người chơi. Phần đó thuộc về xác thực thiết bị và kiểm tra phía máy chủ. Kết nối đảo (Colyseus) đã có mã yêu cầu và biên nhận bền, gửi lại cùng mã không thực hiện lần hai.

### Ghim chứng chỉ có chứng chỉ dự phòng (đã có ở client)

`CertificatePins.cs` ghim SHA-256 của SubjectPublicKeyInfo:

- Bắt buộc **ít nhất hai pin khác nhau**: khóa đang chạy và một khóa dự phòng được tạo sẵn, cất ngoại tuyến, chưa từng dùng. Thiếu pin dự phòng thì client từ chối khởi động kết nối.
- Bắt buộc **ngày hết hạn** cho bộ pin. Sau ngày đó client chỉ dùng kiểm tra chứng chỉ của hệ điều hành, để bản game cũ không bị khóa vĩnh viễn.
- Pin luôn kiểm thêm, không bao giờ nới lỏng kiểm tra chuỗi chứng chỉ thông thường.
- Ghim theo khóa công khai, không theo chứng chỉ, nên gia hạn chứng chỉ với cùng khóa không cần cập nhật client.

Cấu hình trên Windows: `DRAVIO_REALM_PINS="pinChinh,pinDuPhong"` và `DRAVIO_REALM_PINS_EXPIRE="2027-06-30"`. Bản mobile sẽ nhúng hai giá trị này lúc build. Tính pin của một khóa: `openssl pkey -in khoa.pem -pubout -outform der | openssl dgst -sha256 -binary | base64`.

Quy trình xoay vòng:
1. Luôn có sẵn khóa dự phòng B trong bộ pin của bản đang phát hành, cùng khóa đang chạy A.
2. Khi cần đổi (hết hạn, lộ khóa): cấp chứng chỉ mới trên khóa B và chuyển máy chủ sang B. Người chơi không bị gián đoạn.
3. Tạo khóa dự phòng C. Bản client tiếp theo ghim {B, C}. Gỡ A khi hầu hết người chơi đã cập nhật.
4. Đặt ngày hết hạn bộ pin dài hơn chu kỳ phát hành tối thiểu, ví dụ 12 tháng.

Lưu ý: `ClientWebSocketOptions.RemoteCertificateValidationCallback` biên dịch với .NET Standard 2.1 nhưng chưa được kiểm chứng trên Android hay iOS. Phải thử với proxy mitmproxy trên thiết bị thật trước khi bật.

### Xác thực thiết bị chính chủ (có module phía server, chưa nối vào thao tác nào)

`attestation.mjs` cung cấp:

- Thử thách dùng một lần, hết hạn sau 120 giây, gắn với một tài khoản và một thao tác (`guest_create`, `map_unlock`, `event_trade`). Thử thách bị tiêu hủy ngay cả khi bằng chứng sai.
- **Google Play Integrity**: giải mã qua `decodeIntegrityToken` phía server, rồi kiểm tên gói, chứng chỉ ký, `PLAY_RECOGNIZED`, `MEETS_DEVICE_INTEGRITY` (hoặc `MEETS_STRONG_INTEGRITY`), thời điểm và `requestHash` gắn tài khoản, thao tác, nonce.
- **Apple App Attest**: đăng ký khóa (kiểm chuỗi chứng chỉ tới Apple App Attestation Root CA, nonce trong phần mở rộng `1.2.840.113635.100.8.2`, key id, App ID, môi trường, bộ đếm 0) và kiểm assertion cho mỗi lần sau (chữ ký ECDSA, App ID, bộ đếm phải tăng, cập nhật kiểu compare-and-set trong bảng `dravio_device_keys`).
- Ba chế độ `off`, `monitor` (ghi lỗi nhưng cho qua, để đo tỉ lệ chặn nhầm), `enforce`.

Việc còn lại trước khi bật:
- Trong repo chưa có tài khoản Khách, mở khóa bản đồ 4X hay giao dịch sự kiện. Các thao tác này thuộc P2/P3 và đang tắt theo CURRENT §2. Khi xây chúng, gọi `gate.require(...)` trước khi ghi DB.
- Client chưa có plugin Android (Play Integrity Standard API) và iOS (`DCAppAttestService`). Bản Windows hiện tại không có cơ chế tương đương.
- Khóa dịch vụ Google và file Apple Root CA phải do người vận hành cung cấp qua kho bí mật. Không đưa vào repo. Tải Root CA từ trang của Apple và kiểm tra dấu vân tay trước khi dùng.

## 3. Chống gian lận nội bộ (GM)

### Duyệt hai lớp và nhật ký không sửa xóa (đã có)

`admin.mjs` là công cụ dòng lệnh cho người vận hành. Không có route HTTP quản trị. Quy tắc nằm trong trigger PostgreSQL, nên kể cả người gõ SQL tay cũng phải tuân theo:

- Mỗi người vận hành có mã riêng (lưu băm), vai trò `maker`, `checker` hoặc `both`. Vô hiệu hóa người nghỉ việc bằng `disable-operator`.
- Đề xuất đền bù (`propose`) tính giá trị theo bảng chính sách `DRAVIO_ADMIN_POLICY_FILE`. Loại vật phẩm không có trong bảng thì không đền được. Mỗi loại có trần số lượng.
- Từ ngưỡng `threshold` trở lên, lệnh phải được **một người khác** có quyền `checker` duyệt. Người đề xuất không tự duyệt được. Lệnh chờ quá 72 giờ tự hết hạn khi có người xử lý.
- Lệnh đã quyết định không sửa, không xóa được. Bảng `dravio_admin_audit_logs` chặn UPDATE, DELETE, TRUNCATE. Mỗi dòng chứa băm của dòng trước. `node admin.mjs verify` phát hiện nếu ai đó tắt trigger rồi sửa dữ liệu.

Ví dụ bảng chính sách:

```json
{ "threshold": 500, "kinds": { "gem": { "unit": 1, "max": 5000 }, "gold": { "unit": 0.01, "max": 1000000 } } }
```

**Bị chặn:** CURRENT §2 và GCD1.10 không cho thêm nguồn tài nguyên, không có kim cương trả tiền trong P1. Vì vậy lệnh đã duyệt chỉ là hồ sơ ủy quyền. Chưa có đường nào ghi vật phẩm vào hồ sơ người chơi. Nối phần này cần quyết định riêng của người dùng.

Khi vận hành thật:
- Ứng dụng game dùng role PostgreSQL riêng, **không** sở hữu các bảng quản trị và không có quyền ALTER/DROP trigger. Chỉ role migration sở hữu schema.
- Đẩy `dravio_admin_audit_logs` sang kho chỉ ghi thêm bên ngoài (R2/S3 Object Lock chế độ compliance) định kỳ, kèm băm đầu chuỗi từ `verify`.

### Bí mật trong KMS/Vault (đã có)

`secrets.mjs` đọc `DATABASE_URL`, `REDIS_URL` và mã người vận hành từ file qua biến `TÊN_FILE`:

- File phải là đường dẫn tuyệt đối, chỉ chủ sở hữu đọc được (chmod 600), không quá 8 KiB.
- Đặt `DRAVIO_REALM_SECRETS=file` trên máy production: khi đó giá trị đặt thẳng trong biến môi trường bị từ chối.
- File được Vault Agent, Secrets Store CSI driver, `systemd LoadCredential` hoặc Docker secrets ghi vào tmpfs từ HashiCorp Vault, AWS KMS/Secrets Manager hay GCP Secret Manager. Khóa R2 và khóa xác minh IAP sau này cũng theo cách này.
- Môi trường phát triển cục bộ (`local.mjs`) vẫn dùng biến môi trường như trước.

## 4. Kiểm thử

```sh
cd Backend/Realm
DRAVIO_TEST_DATABASE_URL=... DRAVIO_TEST_REDIS_URL=... node --test test/defense.test.mjs
cd ../Shared.Tests && dotnet test --filter "FullyQualifiedName~SessionSealTests|FullyQualifiedName~CertificatePinsTests"
```

Kiểm thử App Attest dùng chuỗi chứng chỉ tự tạo bằng OpenSSL, không dùng dữ liệu thật của Apple. Kiểm thử Play Integrity dùng kết quả giải mã giả lập. Cả hai cần thử lại với thiết bị thật.
