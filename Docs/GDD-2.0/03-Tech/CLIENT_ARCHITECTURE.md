# CLIENT_ARCHITECTURE — Unity Client, vòng đời Android và sẵn sàng iOS

Nguồn: gói bổ sung wings-bo-sung-tai-lieu-v1.zip; candidate P0/P1. Không đổi repo Unity, không phải kế hoạch migration thư mục đã duyệt. CURRENT, D23, BATTLE_TX_V1, INTERNATIONAL_ROSTER_RECONNECT_V1, P1 wire candidate và perf_budgets là nguồn liên quan.

## 1. Thin authoritative client

Read Model có thể dựng lại từ snapshot/delta xác thực. Không tính RNG, kết quả combat, ví/XP/asset grant hoặc lưu seed/gen bí mật. Pending envelope tối thiểu không phải read model; lưu encrypted/account scoped để recover exact request. Không xóa nó chỉ vì refresh auth/cache. Mọi delta theo UID, server epoch, revision và config; stale receipt không cộng lần nữa.

## 2. Cấu trúc module đề xuất (không tự đổi đường dẫn project đang dùng)

Assets/_Project/Core (bootstrap/DI/clock/flags), Network (ApiClient, IdempotencyStore, ReconnectBarrier, DTO candidate), Data (CatalogCache/LocalizationStore), Domain (ReadModels), Features/Island (camera/grid/wander), Battle (ReplayDecoder10Hz/BattlePlayer/VfxPool/FloatingTextPool), Dragons (Roster/Hatch/Feed/Disclosure), Onboarding (Tutorial/FirstJourney), UI (screen/toast/modal/components), Art (shader/rig/prefab), Platform (IAuthProvider/ISecureStorage/ILifecycleBridge/IStorePlatform, xem §7). Tests/EditMode DTO/clock/replay; Tests/PlayMode reconnect/40-dragon device. Phân tầng logic, không tự refactor hoặc generate DTO từ shape chưa promote.

## 3. Asset và cache

Addressables group theo [H08 §3](../06-UX-UI/handoff/H08-Cross-Cutting.md) và [AN10](../07-Animation/AN10-Skeleton-Contract-Appearance.md): `ui_core` (luôn có), `island`, `dragons_<family>` (một nhóm mỗi họ có trong P1), `combat`, `forms` (mesh hình thái tiến hóa); only approved assets. Tên cũ CoreUI/IslandCommon/DragonFamilies_P1 bỏ, tương ứng ui_core/island/dragons_<family>. Mỗi handle/instance có owner và release đúng API (ReleaseInstance với InstantiateAsync, Release handle với LoadAssetAsync), idempotent, không release shared asset đang dùng. Preserved không 3D; rời scene/pool release theo lifetime. No paid vendor/CDN tự động.

Bootstrap gửi app_version/config_version/locale qua contract được duyệt. Verify decoded SHA, schema/version, keys/vi/en cùng bundle_id; atomic replace khi đủ, giữ last-known-good nếu download lỗi, không mix locale. Không tải private server catalogs/experiments. UI strings không bật feature. Locale pack schema4 chỉ là offline projection, chưa runtime/CDN. Gate pin config/version khi action submit.

## 4. Network và reconnect

34 remote P1 inventory gồm query/preview và mutation; chỉ mutation có request_id theo typed contract. Preview/query read-only, không tự biến thành command queue. Four proposed actions chưa pin, không gọi. Canonical hash, same ID/payload/config/expected_revision, session transport epoch hiện hành, không retry khác ID khi chưa terminal. One unresolved mutation/client/UID, no offline queue/new writes. Auth/session barrier server epoch và local generation: mọi callback cần đúng UID + generation + epoch, không optional; reject stale revision; sync coherent snapshot/delta trước resume. SESSION_REPLACED không biến thành offline thông thường; explicit verified takeover/login, sync rồi exact retry, không silent takeover.

account.link cùng UID: giữ pending envelope và confirmed state, refresh auth/session theo server, reconcile trước tiếp tục, không clear queue chỉ vì link. Switch UID: xóa active view/credentials cũ, cách ly encrypted pending theo UID hoặc không cho mở nếu không an toàn; không replay sang UID khác. Unknown committed status tra receipt, không đoán. Local monotonic clock server_now_utc + elapsed realtime, đánh dấu stale khi offline/background; countdown không tự settle grant.

## 5. Android lifecycle

Pause: tạm nhạc, lưu minimal pending/confirmed cache, giữ replay tick; resume network/auth/version check, >60s full snapshot candidate nếu cần hoặc delta theo server; không bỏ sync khi pause ngắn nếu mất mạng/epoch. Offline giữ scene, banner 3–30s, >30s read-only, backoff jitter 1/2/4/8s, khóa gửi mutation mới, không spinner vô hạn. Version mismatch dùng error_catalog; maintenance/force update copy là display-only, không invent error ID; URL store từ trusted config. LowMemory: giảm VFX/quality, release unused owned handles và schedule UnloadUnusedAssets ngoài gameplay nóng, không GC đồng loạt mỗi callback. Render scale .75 low, giữ perf budgets.

## 6. BATTLE_TX_V1 client

Idle → Submitted(request_id persisted) → Resolving/Pending (pending retry_after_ms hoặc timeout backoff, không coi 15s lease là client deadline, không abort server khi disconnect) → Committed/Replay hoặc Summary → Result → Idle. Terminal rejected/aborted: no loss giả, sync, mới cho battle mới. Pending có battle_id/retry_after, không outcome. Committed receipt có immutable result, replay binary ≤65536 bytes inclusive header; base64 wire có thể lớn hơn, validate decoded size/codec/ordered tick; unsupported/corrupt summary fallback không làm mất reward. 1x/2x/4x/Skip visual only, không gọi resolve lại. Apply delta theo monotonic revision một lần, nếu gap fetch snapshot/delta. 15s lease/120s deadline/3 attempts là server candidate, không tự hạ. Test timeout after commit, pending restart, auth expiry, same UID link, different UID, takeover, low-memory, duplicate tap, stale receipt, 2–60s loss; chưa integration/device.

## 7. Lớp Platform: cô lập phụ thuộc hệ điều hành (iOS-ready)

Mục tiêu: P0/P1 chỉ build Android, nhưng khi bật iOS chỉ thêm implementation và cấu hình build, không sửa Core/Network/Domain/Features/UI. Candidate kiến trúc, chưa phải code được duyệt; không thêm SDK, package trả phí hay provider mới nếu chưa duyệt.

### 7.1 Quy tắc phụ thuộc

- `Assets/_Project/Platform/` gồm `Abstractions/` (chỉ interface + DTO trung lập, không `using` SDK nền tảng) và `Android/`, `iOS/`, `Editor/` (implementation). Mỗi thư mục implementation là một asmdef riêng, giới hạn bằng *Include Platforms* (Android, iOS, Editor); `Editor/` là bản giả dùng cho Play Mode và test.
- Core/Network/Domain/Features/UI chỉ tham chiếu asmdef `Platform.Abstractions`. Cấm `#if UNITY_ANDROID`/`#if UNITY_IOS` ngoài `Platform/`; review bằng grep trong CI khi có repo Unity.
- Core bootstrap chọn implementation qua DI theo platform một lần lúc khởi động; logic game không biết đang chạy trên OS nào.
- Callback từ plugin native (thường về từ thread khác) được marshal về main thread trong lớp Platform trước khi phát sự kiện; mọi callback auth vẫn phải mang đúng UID + local generation + server epoch như §4.

### 7.2 `IAuthProvider`

- Trách nhiệm: lấy bằng chứng danh tính từ nền tảng (sign-in khách ẩn danh, Google, sau này Sign in with Apple, Email OTP dự phòng, xác thực số điện thoại cho hồ sơ `vn` theo D01-Detail §2–3) và trả về một `ProviderCredential` trung lập (`provider_id`, `proof`, `expires_at`). Không tạo UID, không quyết định link/conflict; UID, `account.link` và `IDENTITY_IN_USE` do server và luồng D01 quyết định.
- Nhiều provider đăng ký song song; UI liệt kê theo `IsAvailable` của từng provider trên nền tảng hiện tại. Bật iOS = thêm `AppleAuthProvider` + đăng ký nó, màn hình liên kết tự hiện thêm lựa chọn.
- Đối chiếu: D01-Detail §2.1 đã ghi iOS cần Apple + Google và lưu ý quy định đăng nhập App Store (guideline 4.8: khi có đăng nhập bên thứ ba thì phải có thêm lựa chọn đăng nhập tương đương về quyền riêng tư; Sign in with Apple đáp ứng). Khi bật iOS, rà lại guideline hiện hành, không suy từ ghi chú này.
- Backend auth là Supabase Auth (D23.01 giữ Supabase; D01-Detail §2.1 và H06 dùng Supabase Auth cho khách ẩn danh và link identity). Unity Authentication trong D01-Detail §1 chỉ là tham khảo về mô hình khách → liên kết, không phải backend. `IAuthProvider` lấy token từ Google/Apple/OTP rồi chuyển cho Supabase Auth qua lớp Network. Còn mở: `account.link` proof là 1 trong 8 trường wire chưa phân giải (P1-WIRE-V3).

### 7.3 `ISecureStorage`

- Dùng cho pending envelope của `IdempotencyStore` (§1, §4: tối thiểu, encrypted, account scoped theo UID) và token phiên. Không lưu chúng trong `PlayerPrefs` hay file thô. `PlayerPrefs` chỉ cho thiết lập hiển thị loại `L:` theo H06.
- API candidate: `Write(uid, key, bytes)`, `Read(uid, key)`, `Delete(uid, key)`, `ListKeys(uid)`; key luôn có tiền tố UID để không đọc chéo UID (§4 switch UID).
- Cách lưu: khóa mã hóa nằm trong kho phần cứng (Android Keystore; iOS Keychain), dữ liệu mã hóa AEAD (ví dụ AES-GCM) ghi file trong `Application.persistentDataPath`, ghi atomic (file tạm rồi rename). Keystore chỉ giữ khóa, không giữ blob; dùng cùng mô hình cho iOS để code IdempotencyStore giống nhau.
- iOS: dùng mức truy cập kiểu `AfterFirstUnlockThisDeviceOnly` để pending không theo bản sao lưu sang máy khác. Khác biệt cần ghi nhận: mục Keychain có thể còn sau khi gỡ app, Android Keystore thì không. Không vấn đề về đúng đắn vì pending được tra receipt và retry exact theo UID (§4), nhưng test cài lại app phải phủ cả hai trường hợp.
- Nếu không giải mã được (khóa mất, dữ liệu hỏng): không đoán, không tạo request mới thay thế; xóa bản hỏng, sync snapshot và tra receipt theo §4 "Unknown committed status".

### 7.4 `ILifecycleBridge`

- Chuẩn hóa `OnApplicationPause`, `OnApplicationFocus`, `Application.lowMemory` (và `Application.focusChanged` nếu dùng) thành sự kiện trung lập: `Obscured` (mất focus nhưng vẫn chạy: kéo thanh thông báo, hộp thoại hệ thống, đăng nhập Google/Apple), `Backgrounded`, `Resumed(background_elapsed_realtime)`, `LowMemory`.
- Hai nền tảng phát callback khác thứ tự và khác điều kiện khi chuyển app, khóa màn hình, mở hộp thoại hệ thống; bridge khử trùng lặp (idempotent theo trạng thái), đo thời gian nền bằng monotonic realtime, không theo giờ máy.
- Hợp đồng với §5: `Backgrounded` lưu ngay minimal pending/confirmed cache vào `ISecureStorage` một cách đồng bộ (iOS có thể dừng app sau khi vào nền mà không báo thêm). `Resumed` mới chạy network/auth/version check và nhánh >60s. `Obscured` chỉ tạm nhạc/input; không coi là pause, nhất là khi đang mở luồng đăng nhập của `IAuthProvider`. `LowMemory` gọi đúng hành vi §5, không GC đồng loạt mỗi callback.
- Mạng di động: `Backgrounded` đóng sạch socket đảo và socket social, không giữ ping hay heartbeat ở nền; `Resumed` mở lại và đồng bộ theo receipt cuối. Khi đang mở màn hình, server ping 25 giây và đẩy snapshot rảnh 20 giây (dưới ngưỡng NAT 30–60 giây của nhà mạng, đủ thưa để sóng di động về nghỉ); watchdog client 35 giây. Không bật nén khung WebSocket (`permessage-deflate`). Kiểm trên 4G/5G thật theo [ANDROID-TRIAL-LQA](../../../Client/tools/ANDROID-TRIAL-LQA.md).
- Test PlayMode giả lập chuỗi sự kiện cho cả hai thứ tự; ma trận thiết bị: chuyển app, khóa màn hình, thanh thông báo, cuộc gọi đến, mở luồng đăng nhập, low memory.

### 7.5 `IStorePlatform`

- CURRENT và GCD1.10: không IAP thật trước soft launch và phê duyệt riêng. Ở P0/P1 chỉ có `NullStorePlatform`: `IsAvailable=false`, mọi lệnh mua trả `Unavailable`, không nạp package Unity IAP, không gọi Google Play Billing/StoreKit.
- Hình dạng candidate để sau này gắn Unity IAP mà không đổi UI: `IsAvailable`, `GetProducts(sku_ids)` (chỉ giá hiển thị từ store), `Purchase(sku_id, request_id)`, `PendingTransactions()`, `FinishTransaction(id)` sau khi server xác nhận. Cấp quyền lợi chỉ bằng receipt do server xác minh (cùng nguyên tắc thin client §1); client không tự cộng.
- SKU, giá, gói lấy từ catalog đã duyệt (MONETIZATION-V2, BUS 1.0); interface không mã hóa cứng SKU.

## 8. 5 cấu hình Unity bật từ ngày đầu

| # | Cấu hình | Lý do và kiểm chứng |
|---|---|---|
| 1 | Scripting backend IL2CPP, ARM64 cho mọi build thử Android (dev và CI), không chỉ bản phát hành | iOS chỉ có IL2CPP; Android ARM64 (yêu cầu 64-bit của Google Play) cũng cần IL2CPP. Build Mono chạy được không chứng minh DTO/replay chạy được sau stripping và AOT. Mono chỉ dùng trong Editor để lặp nhanh. |
| 2 | `link.xml` + `[Preserve]` cho DTO mạng | Đặt DTO của 34 action P1, envelope/receipt/error và replay codec vào asmdef riêng (ví dụ `WingsToLight.Network.Dto`) và preserve cả assembly trong `link.xml`; `[Preserve]` cho type ngoài assembly đó. Nếu dùng serializer dựa reflection (ví dụ Newtonsoft), cần đăng ký AOT cho generic collection. Test smoke trên build IL2CPP Android: round-trip các wire fixture dương/âm (P1-WIRE-V3) và một replay mẫu ≤65536 byte; EditMode không bắt được lỗi stripping. Chưa generate DTO từ shape chưa promote (§2). |
| 3 | `SafeArea` từ Canvas gốc | Thực thi D21.04/D21.47: một component áp `Screen.safeArea` cho panel gốc của mọi màn ngang, cập nhật khi safe area hoặc orientation đổi (LandscapeLeft ↔ LandscapeRight hoán vị cạnh tai thỏ/Dynamic Island); thanh Home iOS chiếm cạnh dưới. Android bật hiển thị vào vùng cutout để safe area có giá trị đúng. Nền và ảnh minh họa vẫn tràn viền; chỉ nút/chữ nằm trong safe area. |
| 4 | URP + Shader Graph/HLSL chuẩn URP + ASTC | Đã chốt trong TECH_ART_UNITY §1–2 (URP Mobile, ASTC 6x6 ứng viên). Thêm: không viết GLSL hay mã chỉ một graphics API; Android Vulkan + OpenGL ES3 dự phòng, iOS Metal; chạy shader variant stripping và warmup trên cả hai khi bật iOS. Định dạng cache ảnh runtime ([UX10](../06-UX-UI/UX10-Camera-2.5D.md): WebP/ETC2) đi qua cấu hình nền tảng, không hardcode. |
| 5 | Addressables tách theo nền tảng | Build path và load path dùng biến `[BuildTarget]` trong profile để mỗi nền tảng có bundle và catalog riêng; code chỉ tải bằng address/label, không chứa đường dẫn theo OS. Quy tắc handle/release giữ như §3. Không tự bật CDN trả phí. Tên nhóm theo §3. |

## 9. Mâu thuẫn đã phân giải

| ID | Nguồn | Mâu thuẫn | Phân giải |
|---|---|---|---|
| CA-RES-01 | §3, [H08 §3](../06-UX-UI/handoff/H08-Cross-Cutting.md), [AN10](../07-Animation/AN10-Skeleton-Contract-Appearance.md) | Nhóm Addressables: §3 cũ dùng `CoreUI`/`IslandCommon`/`DragonFamilies_P1`; H08 dùng `ui_core`/`island`/`dragons_<family>`/`combat`; AN10 thêm `forms` | Dùng bộ tên của H08 + `forms` của AN10 (handoff UI và animation đã tham chiếu), sửa §3 |
| CA-RES-02 | [D01-Detail §1, §2.1](../01-Gameplay/D01-Account-Detail.md), [H06](../06-UX-UI/handoff/H06-Bind-System-Account.md), D23.01 | Backend auth: Unity Authentication hay Supabase Auth | Supabase Auth, theo D23.01 và H06; Unity Authentication chỉ là tham khảo, ghi ở §7.2 |
