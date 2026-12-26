# CURRENT trước P1 freeze — lịch sử, không có hiệu lực triển khai

Bản lưu nguyên văn từ commit 11f52f3f789e564e3657da925e97e5788728b3c6. Đọc [CURRENT](CURRENT.md) cho luật hiện hành. Không áp dụng nội dung bên dưới như lớp override hoặc catalog.

# Wings to Light — CURRENT: luật và cấu hình triển khai (v1)

**Baseline lập trình/test, không production.** [Manifest duy nhất](../GameData/implementation-profile.json) khóa profile, cờ, vai trò và blob từng catalog. [AGENTS](../AGENTS.md) hướng dẫn người và AI. Không tạo tầng ưu tiên thứ tám: đây là điểm vào và bản phân giải các ngoại lệ đã nhận diện; luật người dùng đã chốt không bị hạ quyền.

## 1. Ba nhóm, một đường đọc

- **Hiện hành để lập trình:** CURRENT → domain ở §4 → catalog qua manifest/resolver. Ngoại lệ đã phân giải ở §3. Detail chỉ bổ trợ phần không mâu thuẫn. Nếu gặp xung đột chưa phân giải, dừng phần việc liên quan, ghi ID, hai nguồn và tác động; không tự chọn theo ngày mới nhất.
- **Đề xuất/thử nghiệm:** DIR09–12, GCD 1.6–1.10, locale mới, các module chưa mở. Dùng khi nhiệm vụ rõ là thử nghiệm/thiết kế tương ứng; merge không đồng nghĩa bật.
- **Lịch sử/bằng chứng:** IMP, consistency audit, CHANGELOG, DESIGN_DECISIONS, checkpoint, GBD, mô phỏng. Dùng truy vết, không import giá hoặc override trực tiếp. Quyết định mới được duyệt phải cập nhật CURRENT, catalog và manifest cùng PR.

## 2. Một profile kinh tế: release_candidate

P0 nền tảng, P1 bật, P2–P4 tắt; PvE đơn giản thuộc P1. DIR09–12 false. Production chưa được phép. Không chồng lớp giá. Hai alias bắt buộc: hq_levels → hq_levels_release.json; building_levels → building_levels_release.json. Catalog hỗn hợp vẫn chứa record tương lai, phải kiểm phase, HQ, quyền, unlock và prerequisite từng record trước thực thi; manifest không phải quyền grant.

| Nhóm | Baseline dùng để lập trình | Chưa áp dụng |
|---|---|---|
| HQ/công trình | bảng release, một cấp một bậc, sàn HQ cứng | DIR09/10, experiment_round2, giá 1.8 |
| Mùa giải/chi tự nguyện | không mở | GCD1.6: tournament, landmark, archive, skill fee, treatment, exertion |
| Chống lạm phát | source/sink hiện có D11 | GCD1.7 dịch vụ và giá đề xuất |
| Chế tạo, gear, evolution | recipes, equipment_rules, gear_upgrade_paths, evolutions gốc; kiểm gate | GCD1.8/1.9 tăng giá, phí ghép mới, tăng thưởng tuần |
| Nghiên cứu | research gốc cho thiết kế P2, không thực thi P1 | 1.8/1.9, không nhân chồng |
| Food | biology_rules, XP; Chợ theo market_rules khi P3 được mở | quote 1.9, NPC bán food |
| Shop | tắt | 41 SKU 1.10, tiền thật |
| Trị thương | hồi phục tự nhiên; không có nhà mới | paid treatment 1.6, clinic 1.8 |

GCD1.9 thay quote 1.8 khi mô phỏng cùng bộ thử nghiệm, không nhân hai lần. 1.8 rarity-only không thay công thức enhancement theo era hiện có. Không chọn thêm giá mới, không phê duyệt balance. Cấu hình gốc release_profiles vẫn giữ nguyên.

## 3. Các ngoại lệ đã phân giải

| Chủ đề | Luật triển khai | Truy vết |
|---|---|---|
| Battle | Một lần gọi bình thường, 10Hz/180s/đội5; prepare commit → CPU không DB → finalize commit, reservation/lease/fence, replay sau commit | DIR01, BATTLE_TX_V1 |
| PvP | Chỉ loot phần vượt bảo vệ; P3 tắt | DIR02/04, D14 |
| Nhịp chơi | 5–10 phút, 2–4 phiên/ngày; HQ25 khoảng 180 ngày trở lên, sàn cứng; research ≤48h | DIR03/05 |
| Phase | P0+P1 cộng PvE đơn giản; nghiên cứu, map, market, raid, xã hội, skin tắt | DIR04, CA06 |
| Nguyên tố | 1 chủ đạo + tối đa 2 phụ; E2 giữ primary/secondary cá thể | DIR06, CA04 |
| Tiền thật | Thiết kế IAP cosmetic trước P0; alpha/beta F2P, soft launch chỉ sau gate riêng; starter cosmetic sau tutorial là ứng viên; paid diamond tắt | DIR07/08, BUS 1.0 |
| Food | 1 tài nguyên; ITM_087 xúc tác growth 30 phút, cap 25% xúc tác/50% tổng, không no/EXP | CA01 |
| Đảo | HQ chỉ mở trần diện tích; mở đất bằng job/chi phí/claim, EXP_001 khởi tạo hoàn tất | CA02 |
| Huyết thống | E3: LINEAGE_E3, tổ tiên E2 trong 2 thế hệ lúc tạo trứng hoặc GEN_ANCIENT | CA03/10 |
| Gear | kiểm gate cao nhất nguồn/đích, không cấp output P2 ở P1 | CA05/11 |
| Nghiên cứu | 52 node/110 cấp, tách gỗ/đá, P2 tắt, không bán slot | CA07, D12 |
| Queue | 2 cơ bản + 3 node II/IV/V, max5; P2 tắt thì 2 | CA08 |
| Sách F2P | 5 mốc tuần, không reward tổng trùng; claim theo UID/tuần/mốc | CA09 |
| Skill | học tối đa 8, slot 2/3/4/5 ở Lv1/10/25/40, một bộ đang dùng, hai mẫu lưu | CA12 |
| Mastery | cap min(10,6+số lần tiến hóa thành công); thắng/thua 10/4; memory max(cũ,floor(EXP/2)) | CA13 |
| Primordial | EX refinement cùng form, một lần thành công HQ25 Lv50, LINEAGE_PRIMORDIAL, 5 lượt thành công từ E0; không tăng rarity/stat lặp | CA15; chưa playtest |
| Thợ | thợ 3 qua Journey hoặc HQ4 | IMP §1, D24 |
| Bố cục | slot 3/4/5 miễn phí HQ10/18/25; giữ phase gate | IMP §2, D14.35 |
| Farm/mỏ | farm thứ hai HQ10, gold mine thứ hai HQ18; kho không nhân bản | IMP §7, D11 |
| Journey | Học viện và nghiên cứu miễn phí hoãn đến P2, không dời thưởng thợ 3 | DIR04, tutorial_steps |
| Kho/chợ | ngưỡng bảo vệ không trần số dư; không đổi trực tiếp sáu tài nguyên; P2P phí 5% seller khi P3 mở | D11.36–50, D17 |
| Camera | rồng 3D, camera 2.5D cố định; không xuất toàn bộ rồng thành sprite 2D | UX10, CHANGELOG |
| Chat/xã hội | P0–P2 không chat/tương tác liên UID trong game; P1/P2 xuất ảnh own cục bộ theo SHOWCASE_V1 sau gate; P3 structured trước, chat tự do backlog; giữ retention 24 tháng khi triển khai | DIR.SOC, BUS 1.0 |
| Locale | vi/en nền, locale mới sau LQA; không đổi region | D21.41, L10N |

Không tuyên bố đã audit từng dòng 1.150 quyết định. Ngoài bảng, dùng domain ở §4; nếu luật/chi tiết/JSON mâu thuẫn chưa được giải quyết thì block, không tự quyết. Nguồn truy vết: [DIR](GDD-2.0/00-Product/DIR-2026-12-06-Direction.md), [Consistency 1.3](GCD-1.0/CONSISTENCY-1.3.md), [IMP](GDD-2.0/01-Gameplay/IMP-2026-12-05-Improvements.md), [CHANGELOG](GDD-2.0/CHANGELOG.md).

## 4. Domain luật nhóm

| Domain | Đặc tả |
|---|---|
| D01 | [D01-Account.md](../Docs/GDD-2.0/01-Gameplay/D01-Account.md) |
| D02 | [D02-Tutorial.md](../Docs/GDD-2.0/01-Gameplay/D02-Tutorial.md) |
| D03 | [D03-Island.md](../Docs/GDD-2.0/01-Gameplay/D03-Island.md) |
| D04 | [D04-Buildings.md](../Docs/GDD-2.0/01-Gameplay/D04-Buildings.md) |
| D05 | [D05-Dragons.md](../Docs/GDD-2.0/01-Gameplay/D05-Dragons.md) |
| D06 | [D06-Biology.md](../Docs/GDD-2.0/01-Gameplay/D06-Biology.md) |
| D07 | [D07-Genetics.md](../Docs/GDD-2.0/01-Gameplay/D07-Genetics.md) |
| D08 | [D08-Evolution.md](../Docs/GDD-2.0/01-Gameplay/D08-Evolution.md) |
| D09 | [D09-Elements.md](../Docs/GDD-2.0/01-Gameplay/D09-Elements.md) |
| D10 | [D10-Skills.md](../Docs/GDD-2.0/01-Gameplay/D10-Skills.md) |
| D11 | [D11-Economy.md](../Docs/GDD-2.0/01-Gameplay/D11-Economy.md) |
| D12 | [D12-Research.md](../Docs/GDD-2.0/01-Gameplay/D12-Research.md) |
| D13 | [D13-Combat.md](../Docs/GDD-2.0/01-Gameplay/D13-Combat.md) |
| D14 | [D14-Defense.md](../Docs/GDD-2.0/01-Gameplay/D14-Defense.md) |
| D15 | [D15-WorldMap.md](../Docs/GDD-2.0/01-Gameplay/D15-WorldMap.md) |
| D16 | [D16-Alliance.md](../Docs/GDD-2.0/01-Gameplay/D16-Alliance.md) |
| D17 | [D17-Trade.md](../Docs/GDD-2.0/01-Gameplay/D17-Trade.md) |
| D18 | [D18-IslandSkin.md](../Docs/GDD-2.0/01-Gameplay/D18-IslandSkin.md) |
| D19 | [D19-Items.md](../Docs/GDD-2.0/01-Gameplay/D19-Items.md) |
| D20 | [D20-Progression.md](../Docs/GDD-2.0/01-Gameplay/D20-Progression.md) |
| D21 | [D21-Interface.md](../Docs/GDD-2.0/03-Tech/D21-Interface.md) |
| D22 | [D22-Audio.md](../Docs/GDD-2.0/02-World-Art-Audio/D22-Audio.md) |
| D23 | [D23-Server.md](../Docs/GDD-2.0/03-Tech/D23-Server.md) |
| D24 | [D24-Balance.md](../Docs/GDD-2.0/01-Gameplay/D24-Balance.md) |

Hợp đồng [GSD](GSD-1.0/README.md), [UX/UI](GDD-2.0/06-UX-UI/README.md), [Animation](GDD-2.0/07-Animation/README.md), [Chat](GDD-2.0/08-Chat/README.md), [L10N](GDD-2.0/04-Business-LiveOps/LOCALIZATION-MULTILINGUAL.md) dùng theo phase; không đổi luật kinh tế. [GBD](GBD-1.0/README.md) là bằng chứng.

## 5. Resolver và gate CI

```sh
node GameData/resolve-implementation.mjs --list
node GameData/resolve-implementation.mjs --catalog hq_levels
node GameData/resolve-implementation.mjs --catalog recipes
node GameData/resolve-implementation.mjs --contract screen_actions
node GameData/check-all.mjs
```

Resolver trả đúng JSON envelope, không deep merge, không đọc filename tùy ý, từ chối production/experiment. Role baseline dùng lập trình/test; contract là thiết kế kỹ thuật, không import runtime; gated_design là thiết kế tương lai; experiment, evidence và control không cấp catalog qua resolver. CI kiểm đủ mọi JSON, blob pin, alias, flags và chặn lookup sai. Khi thay đổi catalog, cập nhật pin đã review cùng PR; không tự regenerate để bỏ qua guard. Runtime chưa triển khai gate từng record.

Promotion: đề xuất rõ nguồn/ID → quyết định người dùng → chọn duy nhất một giá cuối mỗi field, mô phỏng và integration → cập nhật CURRENT/manifest/catalog/test → giữ version job/receipt → phê duyệt production riêng. Không dùng profile latest. Nếu chưa quyết, giữ blocked.

## 6. Chưa giải quyết

DIR09–12: tiêu đề vòng 2 nói người dùng duyệt theo đề xuất nhưng bảng đầu ghi đề xuất, CA06 và release_profiles đặt false. Giữ false, cần quyết định promotion rõ. GCD1.6–1.10 chưa chọn bật; trị thương tức thời vs clinic, enhancement era vs rarity, NPC food vs D11.45, item supply chưa chốt production. Chưa audit từng điều khoản 24 nhóm, chưa full economy simulator, runtime, playtest, security/load/legal gates. Manifest chỉ ngăn đọc/trộn nhầm và kiểm drift, không chứng minh balance.


## 7. Đồng bộ phạm vi UI/animation/chat/map

- UI: 70 mã UX (50 P1) + 11 chat = 81 mã, 41 GSD + 40 UX extension; 30 wireframe JSON là tập con, 79 ảnh UX và 23 ảnh chat. 47 mã lỗi và 54 endpoint chat đăng ký trong GSD, P3+ backlog tắt; tất cả payload chat có `payload_review_required`, không code từ request_fields rỗng.
- Animation: 10 rig, 25 định nghĩa clip cơ sở, 78 brief dẫn xuất theo họ, 49 clip keyframe mở rộng; không nhân chồng hay coi là asset hoàn thành.
- Bản đồ P2 mở HQ3, không cần BLD_015 (HQ5); `mission_rules.entry_hq=3`, `require_bench_building=false`, `enabled=false`. Số ô theo HQ; không suy diễn buff/slot cho công trình. Kiểm gate server/deep link; P2 vẫn tắt.


## 8. Phạm vi kinh doanh và xã hội đã cập nhật

[BUS 1.0](GDD-2.0/04-Business-LiveOps/MONETIZATION-SOCIAL-ROADMAP.md) là đặc tả cho DIR.07 và DIR.SOC: cosmetic-first trước P0; không IAP live trước soft launch và phê duyệt riêng, không paid diamond đợt đầu. P0–P2 notice/Hộp thư server, NPC/PvE cá nhân; P1/P2 bổ sung ảnh Showcase cục bộ sau gate; P2 node stock theo UID, không PvP/market/alliance/friends/visit/chat hay tranh stock liên UID. Catalog mission/world giữ nguyên đang tắt, cần triển khai và kiểm chứng isolation khi mở P2; không đọc luật tranh stock chung thành luật P2. 08-Chat là backlog P3+, không dựng hạ tầng/lưu log chat trước gate. Giữ nghĩa vụ VN/retention tương lai; chưa xác nhận pháp lý. Manifest có business_social_policy, không đổi 12 module hoặc catalog pin.


## 9. Hợp đồng transaction chiến đấu

[BATTLE_TX_V1](GDD-2.0/03-Tech/D23-Battle-Transaction-Contract.md) + mutation_contract là quy tắc hiện hành khi code PvE: hai transaction ngắn, không DB I/O/connection/row lock trong CPU, snapshot/seed/version pin, reservation bền vững, recovery lease/fence và terminal reward/receipt nguyên tử. Không reroll, abort không tính thua. P1 tối đa một active battle/UID, 15s lease/120s deadline/3 compute attempts là target cần benchmark; reset reward UTC theo finalize. P3 PvP/boss cần settlement riêng. Không đổi 10 Hz, cap thưởng hay giá; chưa migration/runtime/load test.


## 10. Sức chứa rồng (ROSTER_V1)

[ROSTER_V1](GDD-2.0/01-Gameplay/D05-Dragon-Roster-Preservation.md) thay cap sở hữu cũ. `hq_levels.dragon_cap` qua release alias chỉ active 4–40; owned riêng 12–1.000 từ `progression_rules.dragon_roster_policy.ownership_cap_by_hq`. Preserved không scene/food/XP/recovery/work, freeze biology; move/swap idle thủ công 300s, không reset trạng thái. Hatch reserve owned, claim active nếu còn chỗ nếu không preserved; cap giảm honor reservation; không ép thả. Giữ mọi cap lao động/đội và bảng giá, không mở module hoặc production. 1.000 là target capacity chưa benchmark; không vô hạn.


## 11. Showcase P1 — chia sẻ thành quả cục bộ

[SHOWCASE_V1](GDD-2.0/06-UX-UI/SHOWCASE-P1.md) cập nhật DIR.04/DIR.SOC: S20 chụp đảo và S32 thẻ rồng own (kể cả preserved), 2 local actions; preview và native share theo thao tác người dùng. Không ảnh raw HUD, tên custom, UID/gen ẩn, public code/URL, upload, reward, cross-UID hoặc backend mới. Runtime off tới gate region/age/privacy/legal/QA; P1 design, P2 solo giữ nguyên. Read-only visit là ứng viên P3 riêng. Chưa benchmark thiết bị/retention; không đổi gameplay, phase flags hay giá.

## 12. DRAGON_DISCLOSURE_V1 — giảm quá tải nhận thức
[Đặc tả](GDD-2.0/06-UX-UI/DRAGON-DISCLOSURE-P1.md), `ux_specs.dragon_disclosure_policy`: 7 trục giữ nguyên, mode đơn giản mặc định 3 nhóm, chi tiết 5 tab sau tutorial_done; mốc hành động chỉ trigger tip, không đổi unlock. 1 concept/context, 2 tip/phiên, không thêm tutorial bắt buộc, auto equip/spend, screen hay server mutation. Không giấu giá/odds/điều kiện/hậu quả và gen ẩn không gửi client. Giữ tutorial rewards/timer, ROSTER_V1, SHOWCASE_V1, phase gates. Các target cần playtest; chưa runtime.

## Cập nhật P1 — kỹ năng, thao tác đảo và vận hành

Sách trong túi tích lũy tới giá cố định 1/2/3/5 cho Lv2/3/4/5. Thanh tiến độ hiển thị số sách đang có trên giá cấp đích. Khi đủ, xác nhận trừ sách và tăng đúng một cấp trong cùng giao dịch, thành công 100%. Retry dùng lại request_id. Thiếu sách hoặc cấp đích đã đổi thì trả lại trạng thái hiện hành. Không lưu pity kỹ năng. Người chơi có thể lưu hai mẫu ô Chiến đấu và Lao động cho từng rồng, áp dụng thủ công một chạm trên đảo. Chỉ một bộ có hiệu lực. Kiểm tra quyền sở hữu, ô đã mở, kỹ năng tương thích và trạng thái khóa trước khi thay toàn bộ ô trong một giao dịch. Giữ cooldown và snapshot công việc/trận đã bắt đầu. Dữ liệu cũ giữ bộ hiện hành, tạo mẫu khi người chơi lưu. Quy tắc này thay toàn bộ mô tả nâng kỹ năng bằng xác suất và cấm lưu mẫu trong tài liệu cũ. Bảo hộ của trang bị và tiến hóa thuộc luật riêng. D23 áp dụng phần schema bổ sung H02 §6 và quy trình xóa tài khoản trong LEGAL_COMPLIANCE. H08 quy định phản hồi theo mục tiêu trên đảo. LIVEOPS sử dụng lịch tự động 3–6 tháng đầu.

## FEASIBILITY_V1 — cập nhật thiết kế, chưa runtime

[FEASIBILITY_V1](GDD-2.0/00-Product/FEASIBILITY-V1.md) phân giải gate IAP starter trước 24h (chỉ sau duyệt, GCD1.10 vẫn 24h), analytics ngoài DB, tỷ lệ visual, cue nguyên tố, Skip và solo review, KPI/UA ba mức. Không đổi 12 module, release flags, catalog pin, social scope hoặc gameplay balance.

## QUALITY_GATE_V2 — offline quality review
[QUALITY_GATE_V2](GDD-2.0/00-Product/QUALITY-GATE-V2.md) bổ sung simulator độc lập, combat readiness ứng viên, lore/PvP presentation, LQA vi/en, licensed audio. Không thay catalog pins, phase, gameplay, release gates, tên chính thức hay mua asset.

## GAMEDATA_SCHEMA_V2
[Đặc tả](GDD-2.0/00-Product/GAMEDATA-SCHEMA-V2.md): canonical TEC/BRD adapter, 47 mapped/5 blocked research, breeding shared rule, 112 vi/en draft, six content subflags false; giữ phase, giá, ownership, production. 12 hybrid experiment không import.

## SYSTEM_REVIEW_V2
[Đặc tả](GDD-2.0/00-Product/SYSTEM-REVIEW-V2.md) bổ sung asset phase/animation metadata, offline pipeline plan, 25 HQ daily reward rows, 41 craft candidate rows, Academy 27 nodes/53 levels, market/chat/shop/expedition/CDN/support candidates. system_review_v2 là experiment, không import runtime; phase/subflags/production unchanged.

## WINGS_READINESS_V3 — cổng chất lượng trước Alpha
[Đặc tả](GDD-2.0/00-Product/WINGS-READINESS-V3.md) và `node GameData/check-release-readiness.mjs` phân biệt hồi quy với đủ điều kiện phát hành; `--require-alpha` phải fail khi thiếu evidence. Thử nghiệm PvE/kinh tế không thay catalog, flags, 10 Hz, 64 KiB, sàn HQ25 hay quyền production. API audit, catalog distribution, region benchmark, replay, art, E1, trải nghiệm, privacy và integration là các gate cần chứng minh. Merge tài liệu không duyệt runtime, chi phí hoặc rollout.


## P1 wire / international readiness — design-only, merged #84/#85

- [P1 WIRE V4](GDD-2.0/03-Tech/P1-WIRE-V4-RESOLUTION.md): 34 existing UI remote P1 endpoints have proposed request/response shapes, with offline shape/catalog checks. Not runtime DTO authority; review new actions/errors, semantics and integration before promotion. BATTLE_TX_V1 and pinned screen_actions remain authoritative.
- [INTERNATIONAL_ROSTER_RECONNECT_V1](GDD-2.0/00-Product/INTERNATIONAL-ROSTER-RECONNECT-V1.md): locale separation, roster curation, deferred P3 layout evidence, online-only reconnect. No new rewards, phases, runtime or legal approval.
- P1 localization V2: [additional player-facing pack](../GameData/localization/p1-player-facing-vi-en-v2.json), composed with core pack by `node GameData/project-p1-localization.mjs keys|en|vi|check` (choose one argument). 519 records, 889 keys each locale, 14 catalog groups. Added 241 records / 421 keys: resource/building labels, P1 stage/enemy, gear/recipe, screen/action labels, tutorial titles/selected hints and achievements. Source pins and exact scope checked; display-key projections only, not raw gameplay catalog changes. Phase P1 tags are not subflag/asset/region authorization; gated evolution and other unavailable content remain inaccessible. Copy is draft, not native LQA or complete game translation. Tutorial find-egg stays visual-only; other hints are candidate copy, no added mandatory step, reward, price or timer. Remaining inventory: item descriptions, wider UI strings/UX extension screens, story/notifications/audio/fonts/formatting, LQA and runtime. No Unity, DB, deployment or manifest promotion.


## P1 closure V3 — tiếp tục sửa dữ liệu và lỗi kiểm thử offline

- Localization projection `node GameData/project-p1-localization.mjs check` now includes 73 P1 item descriptions: 592 projected records, 962 keys per locale. Shared bundle_id ties keys/vi/en to the exact same snapshot; verify all three match before cache replacement. 5 chapters/25 story quests (140 keys per locale) translated separately under [gated story](../GameData/localization/gated-story-vi-en-v1.json), deliberately excluded from the combined pack because story catalog role is gated_design. Do not infer unlock from P1 label. Copy is draft; native LQA, device clipping, wider UI/notifications still unverified.
- [P1 wire V4 schema](../GameData/design/p1-wire-v4.schema.json) now contains four separate proposed_actions: building.cancel_preview, item.use_preview, skill.template_save, skill.template_apply. These are typed candidates, not in the 34 pinned UI endpoints; no endpoint or feature activation, no override of CURRENT/manifest. Preview no mutation, skill template save only stores; apply uses saved list after server checks and atomic replace. Auth, eligibility, stale revision, token binding, idempotency remain integration requirements.
- Reconnect offline model now preserves the session-replaced barrier against delayed network callbacks, rejects stale snapshots and other UID responses, requires explicit verified session transition, keeps same unresolved request for same UID, clears prior view on account change. Not an Android client or real auth test.
- See [P1 closure ledger](GDD-2.0/00-Product/P1-CLOSURE-V1.md) for what is resolved at design level versus evidence required before activation. No Unity, backend, migration, production, balance or phase changes.

## WINGS_LEAGUE_V1 — seasonal rank candidate

[Design](GDD-2.0/04-Business-LiveOps/WINGS-LEAGUE-V1.md) and [candidate config](../GameData/design/wings-league-v1.json): five HQ divisions, seven rank tiers, 28-day season, logical competition pools, permanent ownership and cosmetic-only rank rewards. HQ5 minimum, P3 disabled; P0–P2 remain solo. Separate from D14 raid/loot, no manifest promotion, no production or extra infrastructure. Offline boundary checks only; thresholds/matchmaking/engine/retention need evidence.
