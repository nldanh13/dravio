# Phiên bản dữ liệu, cấu hình nóng và khôi phục chọn lọc

Runbook cho vương quốc kín (closed realm). Không phải quyền production, không mở IAP hay đổi giá P1. Tách riêng khỏi `OPERATIONS.md` để không đè lên các PR vận hành đang mở; sẽ gộp mục lục sau.

## 1. Đổi bảng cân bằng khi người chơi đang online (`config.mjs`)

**Vấn đề:** đẩy file cân bằng mới lên R2 trong lúc người chơi online thì client giữ bản cũ còn server chạy bản mới.

**Cách làm trong repo này:**

- Gói `state` mà socket xã hội đẩy mỗi 5 giây (heartbeat) luôn có `config`: `config_version`, `config_sha256`, `config_bytes`, `config_url`. Trong 15 phút chuyển giao có thêm `config_previous` và `config_grace_until`.
- Server chấp nhận **cả bản cũ và bản mới trong 15 phút** (`GRACE_SECONDS = 900`). Hết 15 phút, phiên nào còn báo bản cũ nhận `CONFIG_UPDATE_REQUIRED` và bị đóng mã 4011 để nạp lại. Client cũ chưa biết báo phiên bản không bị ảnh hưởng.
- Client (`ConfigHandoff.cs`, `RealmPanel.Config.cs`) tải ngầm qua HTTPS, kiểm SHA-256 và kích thước, thử lại 30 giây nhân đôi tới 10 phút. Gói chỉ có hiệu lực ở **lần chuyển cảnh tiếp theo** (mở màn Vương quốc), hoặc ngay khi server báo hết hạn chuyển giao. Gói là dữ liệu, không bao giờ là mã thực thi.
- Bản 1 là baseline P1 biên dịch sẵn trong game, không cần tải.

**Khóa P1:** descriptor phải ghi đúng SHA-256 của `GameData/p1-freeze.json` mà host được build từ đó. Gói làm từ lock khác (giá chưa review) bị từ chối, server giữ bản đang chạy và ghi log không kèm nội dung file. Muốn đổi số liệu vẫn phải qua PR cập nhật catalog, manifest, test và lock như `Docs/CURRENT.md` §1.4. Luật đảo hiện vẫn biên dịch trong worker C# và client, nên kênh này chưa đổi được giá trong P1; nó chuẩn bị đường giao nhận cho bản sau.

**Quy trình:**

```sh
node config.mjs describe bundle.json 2 https://cdn.example/dravio/config/2.json > config.next
# tải bundle.json lên R2 đúng URL trên, rồi thay file nguyên tử:
node config.mjs check config.next && mv config.next "$DRAVIO_REALM_CONFIG"
kill -HUP <pid realm>   # hoặc chờ tối đa 10 giây để host tự đọc lại
```

`DRAVIO_REALM_CONFIG` trỏ tới file descriptor. Thiếu file thì dùng baseline. File hỏng lúc khởi động thì host từ chối chạy. Phiên bản chỉ được tăng; dùng lại số cũ với gói khác bị từ chối. Đăng bản mới trong lúc đang chuyển giao sẽ bỏ ngay bản cũ nhất (chỉ giữ hai bản).

## 2. Tương thích ngược cho dữ liệu JSON cũ (`migrate.mjs`)

- Mọi cục JSONB lưu trong PostgreSQL mang `"schema_ver"` ngay bên trong. Cục cũ không có trường này được coi là v1.
- Khi bản sau đổi tên trường hoặc thêm thuộc tính, thêm **một hàm nâng cấp** vào `UPGRADERS[kind]`. Lúc đọc, server chạy chuỗi nâng cấp từng bước trên RAM rồi ghi lại bằng compare-and-set (không đè bản mới hơn được lưu trong lúc đó).
- Cục do bản **mới hơn** ghi bị từ chối (fail closed), để host bị rollback không cắt mất dữ liệu.
- Đang áp dụng cho `dravio_last_duel.replay` (đọc/nâng cấp/ghi lại) và `dravio_mail.body`.
- Đảo của người chơi (`dravio_profiles.snapshot`, nơi chứa công trình và rồng thợ) không phải JSON: đó là `IslandSnapshotCodec` nhị phân có byte phiên bản riêng (v1–v4) và trình đọc cho mọi bản cũ. Kiểm thử `SurvivalTests` mở lại save v2/v3. Quy tắc tương đương: **đổi thứ tự trường phải tăng phiên bản và giữ trình đọc bản cũ**.

## 3. Khôi phục chọn lọc theo tài khoản (`restore.mjs`)

Không rollback cả PostgreSQL khi chỉ một nhóm bị hỏng. Quy trình:

1. Dựng bản sao lưu về thời điểm trước sự cố trên **staging** (ví dụ bằng diễn tập PITR: base backup + WAL).
2. Lập danh sách `account_id` bị ảnh hưởng, mỗi dòng một UUID (dòng `#` là ghi chú).
3. Xem kế hoạch (chỉ đọc):

   ```sh
   export DATABASE_URL=<live> DRAVIO_RESTORE_SOURCE_URL=<staging> DRAVIO_REALM_ID=s1
   node restore.mjs plan accounts.txt
   ```

   Báo cáo chia: `restore` (sẽ ghi đè), `unchanged`, `missingInStaging` (tạo sau mốc sao lưu, không đụng), `emptyInStaging`, `missingLive`.
4. Thực hiện: `node restore.mjs apply accounts.txt s1_dragon_vault` (mã lý do ngắn).
5. Nếu cần hoàn tác: `node restore.mjs undo <restore_id>`. Chỉ trả lại ảnh cũ cho tài khoản **chưa chơi tiếp** sau khi khôi phục; tài khoản đã chơi được liệt kê `playedSince` và giữ nguyên.

**Đảm bảo:**

- Chỉ chép cột `snapshot` của đúng các tài khoản trong danh sách. Không chép mã đăng nhập (`token_digest`), không đụng tài khoản, bảng hay dòng khác. Khi có sổ thanh toán thật, sổ đó phải nằm ngoài snapshot để không bị ảnh hưởng.
- Staging mở ở chế độ chỉ đọc; URL staging trùng live bị từ chối.
- Chạy được khi vương quốc đang online: mỗi hồ sơ tăng `version` trong cùng giao dịch, nên phiên đang giữ trạng thái hỏng không ghi đè được (compare-and-set báo `Stale profile`), client kết nối lại và mở đảo đã khôi phục.
- Ảnh trước khi khôi phục được lưu trong `dravio_restore_items` để hoàn tác.

## 4. Thư bồi thường theo bộ lọc (`mail.mjs`)

- Bật bằng `DRAVIO_REALM_MAIL=1`. Thư hiện ở đầu trang Hỗ trợ của màn Vương quốc, tối đa 10 thư trong 30 ngày, chỉ chủ tài khoản thấy.
- Bộ lọc đóng, không nhận SQL tự do: `{accounts:[...]}`, `{restore_id}` hoặc `{updated_from, updated_to}` (tối đa 7 ngày).
- Gửi cho đúng nhóm vừa khôi phục, mặc định chạy thử, idempotent theo `restore_id`:

  ```sh
  node restore.mjs mail <restore_id> 2026-12-21T10:00:00Z          # đếm người nhận
  node restore.mjs mail <restore_id> 2026-12-21T10:00:00Z --send   # gửi
  ```

- **Chặn đính kèm phần thưởng.** Tặng vật phẩm, vàng hay kim cương qua thư là thêm nguồn tài nguyên mới, trái `Docs/CURRENT.md` §3 (Nguồn vật phẩm; GCD1.6–1.7/D11; GCD1.10). Cần quyết định riêng trước khi mở. Hiện bồi thường chính là trạng thái đảo được khôi phục; thư chỉ thông báo (mẫu `restore_notice`, `maintenance_notice`).

## Kiểm thử

`test/dataversion.test.mjs`: cửa sổ 15 phút, descriptor gắn freeze lock, đọc lại file nóng, chuỗi nâng cấp và từ chối bản mới hơn, bộ lọc thư, và trên PostgreSQL thật: khôi phục 2 trong 4 tài khoản khi một phiên đang mở, giữ mã đăng nhập đã đổi, hoàn tác có điều kiện, thư idempotent, ghi lại replay 1.0. `RealmJourney` kiểm heartbeat và từ chối phiên bản lạ qua socket C# thật. `ConfigHandoffTests` kiểm phía client.
