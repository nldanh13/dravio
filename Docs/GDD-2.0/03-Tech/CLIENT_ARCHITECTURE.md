# CLIENT_ARCHITECTURE — Unity Client và vòng đời Android

Nguồn: gói bổ sung dravio-bo-sung-tai-lieu-v1.zip; candidate P0/P1. Không đổi repo Unity, không phải kế hoạch migration thư mục đã duyệt. CURRENT, D23, BATTLE_TX_V1, INTERNATIONAL_ROSTER_RECONNECT_V1, P1 wire candidate và perf_budgets là nguồn liên quan.

## 1. Thin authoritative client

Read Model có thể dựng lại từ snapshot/delta xác thực. Không tính RNG, kết quả combat, ví/XP/asset grant hoặc lưu seed/gen bí mật. Pending envelope tối thiểu không phải read model; lưu encrypted/account scoped để recover exact request. Không xóa nó chỉ vì refresh auth/cache. Mọi delta theo UID, server epoch, revision và config; stale receipt không cộng lần nữa.

## 2. Cấu trúc module đề xuất (không tự đổi đường dẫn project đang dùng)

Assets/_Project/Core (bootstrap/DI/clock/flags), Network (ApiClient, IdempotencyStore, ReconnectBarrier, DTO candidate), Data (CatalogCache/LocalizationStore), Domain (ReadModels), Features/Island (camera/grid/wander), Battle (ReplayDecoder10Hz/BattlePlayer/VfxPool/FloatingTextPool), Dragons (Roster/Hatch/Feed/Disclosure), Onboarding (Tutorial/FirstJourney), UI (screen/toast/modal/components), Art (shader/rig/prefab). Tests/EditMode DTO/clock/replay; Tests/PlayMode reconnect/40-dragon device. Phân tầng logic, không tự refactor hoặc generate DTO từ shape chưa promote.

## 3. Asset và cache

Addressables group candidate CoreUI, IslandCommon, DragonFamilies_P1; only approved assets. Mỗi handle/instance có owner và release đúng API (ReleaseInstance với InstantiateAsync, Release handle với LoadAssetAsync), idempotent, không release shared asset đang dùng. Preserved không 3D; rời scene/pool release theo lifetime. No paid vendor/CDN tự động.

Bootstrap gửi app_version/config_version/locale qua contract được duyệt. Verify decoded SHA, schema/version, keys/vi/en cùng bundle_id; atomic replace khi đủ, giữ last-known-good nếu download lỗi, không mix locale. Không tải private server catalogs/experiments. UI strings không bật feature. Locale pack schema4 chỉ là offline projection, chưa runtime/CDN. Gate pin config/version khi action submit.

## 4. Network và reconnect

34 remote P1 inventory gồm query/preview và mutation; chỉ mutation có request_id theo typed contract. Preview/query read-only, không tự biến thành command queue. Four proposed actions chưa pin, không gọi. Canonical hash, same ID/payload/config/expected_revision, session transport epoch hiện hành, không retry khác ID khi chưa terminal. One unresolved mutation/client/UID, no offline queue/new writes. Auth/session barrier server epoch và local generation: mọi callback cần đúng UID + generation + epoch, không optional; reject stale revision; sync coherent snapshot/delta trước resume. SESSION_REPLACED không biến thành offline thông thường; explicit verified takeover/login, sync rồi exact retry, không silent takeover.

account.link cùng UID: giữ pending envelope và confirmed state, refresh auth/session theo server, reconcile trước tiếp tục, không clear queue chỉ vì link. Switch UID: xóa active view/credentials cũ, cách ly encrypted pending theo UID hoặc không cho mở nếu không an toàn; không replay sang UID khác. Unknown committed status tra receipt, không đoán. Local monotonic clock server_now_utc + elapsed realtime, đánh dấu stale khi offline/background; countdown không tự settle grant.

## 5. Android lifecycle

Pause: tạm nhạc, lưu minimal pending/confirmed cache, giữ replay tick; resume network/auth/version check, >60s full snapshot candidate nếu cần hoặc delta theo server; không bỏ sync khi pause ngắn nếu mất mạng/epoch. Offline giữ scene, banner 3–30s, >30s read-only, backoff jitter 1/2/4/8s, khóa gửi mutation mới, không spinner vô hạn. Version mismatch dùng error_catalog; maintenance/force update copy là display-only, không invent error ID; URL store từ trusted config. LowMemory: giảm VFX/quality, release unused owned handles và schedule UnloadUnusedAssets ngoài gameplay nóng, không GC đồng loạt mỗi callback. Render scale .75 low, giữ perf budgets.

## 6. BATTLE_TX_V1 client

Idle → Submitted(request_id persisted) → Resolving/Pending (pending retry_after_ms hoặc timeout backoff, không coi 15s lease là client deadline, không abort server khi disconnect) → Committed/Replay hoặc Summary → Result → Idle. Terminal rejected/aborted: no loss giả, sync, mới cho battle mới. Pending có battle_id/retry_after, không outcome. Committed receipt có immutable result, replay binary ≤65536 bytes inclusive header; base64 wire có thể lớn hơn, validate decoded size/codec/ordered tick; unsupported/corrupt summary fallback không làm mất reward. 1x/2x/4x/Skip visual only, không gọi resolve lại. Apply delta theo monotonic revision một lần, nếu gap fetch snapshot/delta. 15s lease/120s deadline/3 attempts là server candidate, không tự hạ. Test timeout after commit, pending restart, auth expiry, same UID link, different UID, takeover, low-memory, duplicate tap, stale receipt, 2–60s loss; chưa integration/device.
