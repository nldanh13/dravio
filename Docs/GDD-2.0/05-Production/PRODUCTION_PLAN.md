# Kế hoạch sản xuất

**Trạng thái:** đề xuất, cần duyệt. **Mô hình:** Claude làm toàn bộ phần sản xuất (thiết kế, code, dữ liệu, asset, tài liệu); Duy Anh duyệt và làm những việc bắt buộc phải là người thật. Không thuê ngoài. Phạm vi và gate lấy từ D24 và DIR.04.

## 1. Phân vai
| Việc | Ai làm | Ghi chú |
|---|---|---|
| Thiết kế game, cân bằng, simulator, GameData | Claude | Như GDD/GCD hiện tại |
| Code Unity (C#): client, render, UI, tối ưu | Claude | Qua PR trên GitHub |
| Backend Supabase: schema, migration, RLS, Edge Function, test | Claude | Chạy trên project staging |
| Asset 3D low-poly stylized: rồng, công trình, đảo, trang trí | Claude | Dựng bằng script Blender (Python) và procedural; xem §3 |
| Animation | Claude | Animation theo code/procedural trên rig chung 6 họ; xem §3 và [07-Animation](../07-Animation/README.md) |
| UI 2D, icon | Claude | SVG/vector, xuất atlas |
| Âm thanh | Claude | Licensed asset-first: foley thiên nhiên/sinh vật từ thư viện hợp lệ, code chỉ mix/variation; nhạc có license thương mại |
| Tài liệu, chính sách, điều khoản, trang cửa hàng, nội dung cộng đồng | Claude | Pháp lý vẫn cần luật sư xem |
| Duyệt mọi PR, chốt quyết định thiết kế | **Duy Anh** | Mỗi PR một quyết định rõ |
| Chạy và thử game trên điện thoại Android thật | **Duy Anh** (Claude điều khiển qua Remote Control khi máy kết nối) | Claude không có điện thoại thật trong môi trường đám mây |
| Tài khoản và thanh toán: Google Play, Supabase, Unity, tên miền | **Duy Anh** | Cần danh tính và thẻ của chủ sở hữu |
| Lập công ty, nhãn hiệu, giấy phép, ký hợp đồng | **Duy Anh** | Cần người đại diện pháp luật |
| Người chơi thử | Người thật | Claude soạn kịch bản và phân tích kết quả ([playtest](PLAYTEST_PLAN.md)) |

## 2. Trình tự triển khai ưu tiên — Integration-First / Vertical Slice

**Phạm vi thực hiện trước:** hợp đồng hẹp, local integration và lát cắt chơi được. Không mở rộng P1 theo số lượng asset hoặc số endpoint trước khi đạt gate. Các mốc thời lượng bên dưới là ước tính lịch sử cho toàn dự án, không phải cam kết. Không thay game balance/flags/production approval.

| Cổng | Công việc bắt buộc theo thứ tự | Bằng chứng để đi tiếp |
|---|---|---|
| VS0 — wire | Dùng [slice wire](../../../GameData/design/vertical-slice-wire-v1.json) và `node GameData/generate-vertical-slice-dtos.mjs --check`; ba session (bootstrap/takeover/delta), 11 API P1 lõi, 10 action tutorial riêng; tổng 24 thao tác core, đủ 11/11 mapping. 6 companion DTO ngoài slice (4 đề xuất + 2 commit). Generated schema/TS/C# ở `GameData/contracts/vertical-slice-v1`. | Mã sinh không lệch, parser raw reject duplicate/unknown/overflow; compile TS/.NET, golden fixtures JS/C#, adapter Unity review, semantics/error mapping được duyệt. Chưa coi DTO là validator. |
| VS1 — P0 tuần đầu | Local Supabase CLI + Docker, auth provider test, private schema, UID/session epoch binding, registry/receipt/tombstone, wallet/reservation/ledger, reward claim, revision/catch-up, migration và RLS/pgTAP. Không dựa vào staging hoặc APK để tìm lỗi cơ bản. | 2 UID isolation, deny anon/authenticated direct writes, 100 duplicate requests cùng ID, khác payload conflict, 100 claim race khác ID chỉ grant 1, stale session/no silent takeover, crash before/after commit, restore and reconcile. Tests thực thi với DB thật. |
| VS2 — battle | Implement BATTLE_TX_V1 sớm ở local backend, first 4 encounters, 10Hz/180s, same immutable seed/snapshot, replay ≤65536 decoded bytes; prepare commit → CPU no DB/connection → finalize commit. | Full engine same seed/replay hash, fence/lease expired reject, retry/abort/no duplicate reward, 100+100 held-out seeds với roster thực sự đạt được; A/B p95 ≤50ms từng tx, CPU p95 <500ms, E2E p95 ≤1.5s target, replay ≥99.9% target; đo thực tế 100 users theo readiness, không dùng prototype JS làm bằng chứng. |
| VS3 — 15 phút | Rồng Mộc ART_001, island/camera 2.5D, nhà chính/thợ/tổ/nông trại BLD_001–004, art/animation/UX/audio vừa đủ. TUT001–011 đúng catalog: hatch đầu 7s đúng 1 DRG_001, farm free buffer200, collect từ buffer, first feed 50food→Lv2 không đổi tuổi. Journey tùy chọn chỉ sau tutorial_done; chưa cần tất cả công trình. | Online UI nối qua hợp đồng đã review, reconnect không trùng grant, game feel receipt-driven; 15 phút đầu đo với người thật. Người mới không bị buộc đánh thật khi chưa đủ tuổi. |
| VS4 — device gate | Android RAM3GB Adreno610/Mali-G52, 30FPS, scale .75, sea/foam low, camera 120s, đo p95/p99, memory peak, thermal/15min soak, loading, offline/reconnect, vi/en LQA. Test slice 1 rồng và riêng stress scene 40 rồng theo perf_budgets; stress clone không phải approved 40 asset. | Chủ dự án duyệt Rồng Mộc, chất lượng art/licensing, APK chơi được và evidence DB/CPU/device/player. Chỉ khi đạt mới scale thêm 6 họ, E1 review riêng, 30 loài/20 màn. Không tự approve asset hoặc Alpha. |

### VS0 — các quyết định wire hẹp cần xác nhận khi nối adapter
- Auth SDK sign-in/refresh không là gameplay endpoint; backend xác minh credential/subject/provider session binding, không nhận UID hoặc epoch như bằng chứng sở hữu. Bootstrap lần đầu bind atomically; binding khác/expired/revoked trả takeover_required không snapshot, explicit confirm và expected_previous_epoch; takeover same ID cùng verified binding retry một increment, không trả receipt sang device khác, sync trước resume. P0 delta phải contiguous revision (from+1 đến revision), scope cùng UID+binding+config, snapshot nếu gap>1000 hoặc bytes quá lớn; syncing có as_of và cấm mutation mới. Snapshot row limits là transport bounds của slice, không thay gameplay cap, không cắt mất dữ liệu hoặc dùng cho full P1. Wallet đủ sáu resource distinct, reserved≤amount; owned=active+preserved; jobs/IDs/quests unique theo key; server validate semantic trước trả. Delta upsert/remove disjoint, không cộng lặp, revision/as_of monotonic. Transport raw malformed trả HTTP400 ngoài gameplay enum (không promote INVALID_REQUEST); invalid auth HTTP401 ngoài gameplay body; 403 policy denied nếu không có authorized session; transient busy/sync nonterminal, không cache rejected BUSY như terminal. Rejected/terminal theo wire và registry semantics; không trả private seed. C# branch classes riêng theo status; nested union `JsonElement` phải validate/dispatch trước khi dùng. `System.Text.Json` adapter cần Unity compatibility review, không dùng JsonUtility bỏ qua missing fields. Optional absent khác explicit null theo schema; canonical hash sorted UTF16 + safe int, expected_revision nếu có, exclude JWT/epoch/retry, provider binding server-only.
- 24 thao tác core có mapping local-review: 3 session, 11 API P1 hiện có, 10 tutorial action riêng. TUT009 dùng building.collect; 11/11 mapping đúng tutorial_steps. 6 companion DTO gồm building.cancel_preview, item.use_preview, skill.template_save, skill.template_apply, building.cancel_job, item.use chỉ compile/review ngoài slice; 4 đề xuất chưa pin screen_actions, không mở UI/runtime. 23 remote P1 ngoài core vẫn ngoài slice (2 có companion DTO). P0 privacy export/delete/consent/identity link/provider conflict ngoài scope local slice, không phát hành công khai. Không dùng generic client event grant hoặc giả mốc tutorial. TUT001 region.profile_confirm chỉ đọc bằng chứng region/age/consent đã xác minh server; local fixture được cấp riêng, không nhận client khai `verified=true`, không bỏ qua production. Snapshot/delta mang tutorial_state và prefix completed (TUT001–011), owner-scoped starter IDs/leader/intro start, không lộ proof/hidden data. Mọi bước thực hiện theo thứ tự, UID lock + once key + receipt, 7s hatch server clock, scheduler/claim chung unique grant; TUT009 chuyển đúng 200 food có sẵn, phần sản lượng khác giữ lại; TUT010 trả 50 food và level2 đúng một lần, tuổi sinh học không đổi. Gate thường yêu cầu tutorial_done. TUT001–008,010–011 mới có contract local-review, không có handler thực tế. Giới hạn/field choices do PR đề xuất cần kiểm adapter/DB. Trận mẫu sau first_feed 30–45s dùng NPC hoặc sample replay không mutation/XP/reward; PVE001 thật cần juvenile, HQ1, tutorial_done, health≥40. PVE002–004 chỉ chạy trên account test đã đủ điều kiện hoặc tiến trình thật; không giảm timer/tuổi/giá, không cấp rồng miễn phí ngoài catalog. First 15min không đồng nghĩa hoàn thành 4 trận thật.

### VS1/VS2 — local test setup và evidence
Môi trường dev độc lập, chỉ fake/test accounts; **không** link hosted project, db push remote, credentials thật, production data. CLI version phải kiểm chứng trước dùng; theo [local development](https://supabase.com/docs/guides/local-development) và [database testing](https://supabase.com/docs/guides/database/testing), cài CLI và container runtime trên máy dev, chạy `supabase --version`, `supabase --help`, `supabase init`, `supabase start`; kiểm `supabase migration new --help` và tạo migration bằng CLI, local reset chỉ với DB disposable, `supabase test db`, `supabase db lint` và advisors nếu phiên bản hỗ trợ. Không có migration/DB run trong PR spec. Schema logic từ D23 và BATTLE_TX_V1, không thêm 2 registry riêng, mọi writer UID lock trước, RLS deny by default, no exposed internal RPC, no service key client, provider auth/session verify thật trước admission. pgTAP kiểm policy/constraints và rollback; harness nhiều kết nối độc lập kiểm concurrency/fault injection, không coi test tuần tự chứng minh race. Report ghi commit, schema/engine/config/codec version, fixture checksum, CLI/PG versions, sample count, raw logs, p50/p95/p99, timeout/duplicate/ledger mismatch; gate vẫn BLOCKED nếu thiếu evidence.

### Mốc và thời lượng toàn dự án (tham khảo sau khi VS0–VS4 đạt)
Khi Claude làm, giới hạn tốc độ không còn là số giờ viết code mà là **tốc độ duyệt PR và thử trên máy thật**. Ước tính dưới đây giả định Duy Anh duyệt và thử máy vài lần mỗi tuần; sẽ đo lại sau 4 tuần đầu.

| Mốc | Phạm vi (D24) | Ước tính | Gate | Đầu ra |
|---|---|---|---|---|
| Tiền sản xuất | Pipeline asset bằng script, Rồng Mộc mẫu, cảnh đảo mẫu trên máy yếu | 2–4 tuần | Duy Anh duyệt phong cách; cảnh mẫu đạt ngân sách D21 trên máy hạng thấp | [Art bible](../02-World-Art-Audio/ART_BIBLE.md) chốt, prototype |
| P0 | Nền máy chủ: UID/session, RLS, idempotency, ledger, scheduler, config version, test harness; battle registry/reservation/lease/fence (BATTLE_TX_V1); contract IAP/entitlement, mock provider, không chat schema | 3–6 tuần | 2 UID cách ly, retry không nhân đôi, timestamp offline đúng | Backend chạy staging |
| P1 | Tân thủ, đảo 32→64, nhà/thợ/kho/thu hoạch, sở hữu và sinh học rồng, lai/ấp/tiến hóa, kỹ năng; SHOWCASE_V1 ảnh đảo/thẻ rồng cục bộ | 2–4 tháng | Vòng lõi hoàn chỉnh, không mất tài sản, đo máy thấp | Bản alpha |
| PvE bản đầu | 20 màn PvE đơn giản, engine trận một lần gọi (DIR.01); Tháp Thử thách DIR.12 tắt | 3–5 tuần, song song cuối P1 | CPU <500 ms; A/B p95 ≤50 ms/transaction, không checkout DB trong CPU; retry không nhân thưởng; đo tải thật | Có trong alpha |
| Showcase P1 | 2 local actions trong S20/S32; native share, whitelist, privacy/LQA/device test; không backend | Ứng viên 3–7 ngày công, đo lại khi prototype | Region/age/legal/QA gate; không ảnh PII, không upload, không mutation | Ảnh chia sẻ nếu đạt gate |
| Alpha → beta | Sửa lỗi, cân bằng, KPI tân thủ; sandbox billing, không tiền thật | 1–2 tháng | [KPI gate](../03-Tech/KPI_ANALYTICS.md) | Bản beta |
| Soft launch | Bản ra mắt ở nước thử; IAP cosmetic chỉ sau gate | 2–3 tháng (thời gian đo người chơi, không rút ngắn được) | KPI soft launch | Quyết định giữ giới hạn/mở rộng theo KPI |
| P2 | Học viện, bản đồ cá nhân/NPC, PvE đầy đủ, nhiệm vụ; không liên UID/chat | 2–3 tháng, sau ra mắt | Gate P2 trong D24 | Cập nhật lớn 1 |
| P3 | Phòng thủ, liên minh, giao thương cấu trúc (từng gate); chat tự do backlog riêng | 2–3 tháng | Gate P3; giấy phép G1 nếu phục vụ Việt Nam | Cập nhật lớn 2 |

**Tổng tới soft launch (ước tính):** khoảng 7–12 tháng. Phần cố định là thời gian đo người chơi thật (D7, D30) và thủ tục (Google Play, pháp lý).

## 3. Asset do Claude làm
| Loại | Số lượng | Cách làm |
|---|---|---|
| Rig tổng | 10 (6 rồng + 3 địch + 1 người) | Script Blender dựng khung xương và mesh gốc theo bảng hình khối art bible; làm trước |
| Rồng gốc | 30 | Mesh tham số trên rig họ (sừng, gai, vây, đuôi là mô-đun ghép), texture màu phẳng + gradient theo nguyên tố; 3 LOD theo ngân sách 4.500 / 1.800 / 450 tam giác |
| Biến thể tiến hóa | 210 | Thay mô-đun phụ, hoa văn, VFX; không đổi khung (D08.13) |
| Animation | 25 định nghĩa cơ sở + 49 clip keyframe mở rộng | 78 brief theo họ là dẫn xuất (13 × 6), không cộng như clip độc lập; chỉ áp dụng clip tương thích rig/phase. Xem [AN](../07-Animation/README.md). |
| Công trình | 17 (× cấp) | Mô-đun low-poly, mỗi cấp thêm chi tiết |
| Địch | 25 | Dùng lại rig rồng hoặc 3 rig địch riêng (côn trùng, golem, linh thể; [AN01](../07-Animation/AN01-Rigs.md)), đổi màu và mô-đun |
| Trang trí | 30 | Procedural, ưu tiên thấp |
| Âm thanh/VFX | 24 cue (GCD C29) | Licensed SFX ưu tiên, procedural chỉ placeholder hoặc cue phù hợp đã duyệt; VFX bằng particle Unity |
| UI | 70 mã UX + 11 mã chat = 81 mã màn/hộp thoại | 30 wireframe GSD là tập con cũ; 79 ảnh UX và 23 ảnh chat là trạng thái, không phải 102 màn. Phạm vi P1: 50 mã UX; chat P3a/b tắt. |

**Giới hạn cần biết:** phong cách low-poly làm bằng script sẽ gọn và đồng nhất, nhưng không đạt độ chi tiết như một họa sĩ 3D chuyên nghiệp vẽ tay. Nếu sau khi xem Rồng Mộc mẫu Duy Anh muốn chất lượng cao hơn, có hai cách thay thế mà vẫn không thuê người: mua asset có giấy phép thương mại trên Unity Asset Store và chỉnh lại, hoặc dùng công cụ AI tạo 3D rồi Claude làm sạch, giảm tam giác và gắn rig. Cả hai đều ghi vào sổ giấy phép ([pháp lý](../04-Business-LiveOps/LEGAL_COMPLIANCE.md)).

**Thứ tự asset:** trước hết chỉ ART_001 Rồng Mộc + cụm BLD_001–004, cảnh đảo/biển và tối thiểu UI/animation/địch mẫu cho lát cắt. Sau VS4 mới xét scale 6 họ và 30 loài; E1 cần gate riêng, chưa sản xuất hàng loạt. Dữ liệu 210 hình thái trong GCD giữ nguyên, chỉ khóa bằng cờ.

**Nguồn đếm:** [CURRENT](../../CURRENT.md) và các catalog/hình thực trong repo; số liệu là backlog thiết kế, không phải asset đã sản xuất. Không lấy tích số clip × mọi rig.

**Gate trước P0:** [BUS 1.0](../04-Business-LiveOps/MONETIZATION-SOCIAL-ROADMAP.md) chọn mô hình IAP, thiết kế wallet/receipt/refund, không dựng chat infrastructure. Tổng thời lượng phía trên chưa tính chat tự do; phải có dự toán nhân sự và pháp lý riêng trước khi mở.

## 4. Chi phí
Không có chi phí nhân sự hay thuê ngoài. Chỉ còn chi phí dịch vụ và thủ tục:

| Hạng mục | Mức | Khi nào |
|---|---|---|
| Máy chủ Supabase | Free tới alpha; Pro từ 25 USD/tháng từ beta (DIR.08) | Beta |
| Unity | Personal miễn phí khi doanh thu và vốn dưới 200.000 USD | Luôn |
| Google Play | Phí đăng ký một lần | Trước alpha |
| Tên miền, trang web | Vài trăm nghìn đồng mỗi năm | Trước alpha |
| Nhãn hiệu | Khoảng 1 triệu đồng mỗi nhóm × 2 nhóm phí nhà nước | Ngay |
| Lập công ty, luật sư, giấy phép | Theo báo giá | Trước khi phát hành ở Việt Nam |
| Nhạc có giấy phép, asset mua (nếu dùng) | Theo gói | P1 |
| Quảng cáo soft launch | 1.000–5.000 USD mỗi nước thử | Soft launch |

## 5. Quy trình làm việc
- **Mỗi việc là một PR nhỏ** có mô tả, ảnh chụp hoặc video, và mã D/IMP/DIR liên quan. Duy Anh chỉ cần xem và trả lời merge hoặc yêu cầu sửa.
- **Thử trên máy:** mỗi tuần một bản APK; Duy Anh cài và thử, hoặc kết nối máy để Claude tự chạy và đo qua Remote Control.
- **Định nghĩa xong:** chạy được trên máy hạng thấp, có test máy chủ, không vỡ ngân sách D21, cập nhật GDD nếu luật thay đổi.
- **CI:** build APK tự động; kiểm tra JSON GameData bằng các script `validate-*.mjs`; chạy test máy chủ.
- **Phiên bản:** app theo `MAJOR.MINOR.PATCH`; cấu hình game có `config_version` riêng (D23).
- **Ghi nhớ giữa các phiên:** Claude không tự nhớ giữa các phiên làm việc, nên GDD, CHANGELOG, mô tả PR và bảng công việc trên GitHub là nguồn sự thật duy nhất.

## 6. Feasibility solo
[FEASIBILITY_V1](../00-Product/FEASIBILITY-V1.md): GameAnalytics ứng viên ngoài gameplay DB, kiểm chứng phí/quota/privacy trước SDK; không mua thêm hạ tầng trước duyệt. Prototype 6 họ/9 nguyên tố và 5v5 trên máy yếu, chốt bounds trước sản xuất hàng loạt. Animation theo catalog 25 + 49, 78 brief dẫn xuất. Solo admin review hai thời điểm, không giả định người duyệt thứ hai. Mọi IAP/UA spend/runtime chưa bật.

## QUALITY_GATE_V2 — chất lượng trước sản xuất
Simulator đa thế hệ và ma trận combat offline, CI regression; chưa runtime. Playtest vi/en từ PT0. Audio licensed asset-first: phạm vi alpha D22.48; ngân sách tham khảo 0–120 USD, chưa duyệt mua. Lưu license, attribution, receipt/version, không commit source pack trái license. [QUALITY_GATE_V2](../00-Product/QUALITY-GATE-V2.md).

## Release gate asset theo tier
[GAMEDATA_SCHEMA_V2](../00-Product/GAMEDATA-SCHEMA-V2.md): 30 base + 60 E1 (2 nhánh/loài) = 90 hình thái ứng viên bản đầu; 150 E2/E3/EX hoãn. 312 spec_only không phải asset đã làm. Tất cả content subflag false, không tự mở vì feature P1. Cần audit progression và review asset thực tế trước production.

## ASSET_PIPELINE_V2
312 spec rows có feature, release_wave, dependency, production_status; 125 initial candidates nếu E1 được duyệt, 65 nếu flag off, approved 0. 13 base dragon clips + extended rig/phase references. [SYSTEM_REVIEW_V2](../00-Product/SYSTEM-REVIEW-V2.md).

## DRAVIO_READINESS_V3 — điều kiện sản xuất
Áp dụng [gate V3](../00-Product/DRAVIO-READINESS-V3.md). Trước sản xuất hàng loạt cần VS0–VS4; sau khi slice Rồng Mộc đạt mới thử 6 mẫu họ rồng, Rồng Mộc E1 khi duyệt riêng, review thẩm mỹ/biểu cảm/licensing và thiết bị thấp, không coi script output là final. P0 tuần đầu dựng local integration harness, contract fixtures và trace xuyên tầng; không phụ thuộc APK hằng tuần để phát hiện lỗi giao dịch. Chưa duyệt mua asset hoặc runtime. Chỉ mở Alpha sau evidence và review gate, không tự mở E1.
