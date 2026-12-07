# Dravio — CURRENT: P1 spec freeze 1.0

**Điểm vào duy nhất cho lập trình/test P0–P1. Không phải phê duyệt production, Alpha hay cân bằng cuối.** Chốt phạm vi của profile release_candidate từ commit 11f52f3; hiệu chỉnh số liệu boss và sản lượng vàng cuối game trong cùng PR freeze, không bật nội dung đang tắt. Bản này thay toàn bộ chuỗi cập nhật CURRENT trước đây, không cộng dồn. [Lịch sử trước freeze](CURRENT-HISTORY-2026-12-07.md) chỉ dùng truy vết. [Manifest](../GameData/implementation-profile.json) là nguồn cấu hình duy nhất; [freeze lock](../GameData/p1-freeze.json) chỉ khóa blob, không chứa bảng giá/luật thứ hai.

## 1. Đường đọc bắt buộc

1. Đọc CURRENT §2–3 để xác định phạm vi và ngoại lệ đã giải quyết. Chọn đúng nhóm công việc tại §4; chỉ mở domain/contract liên quan, không đọc tất cả lịch sử.
2. Đọc domain và detail tương ứng để hiểu ngữ nghĩa. Lấy số liệu, ID, role và flags từ manifest/resolver. Không parse prose thành giá, glob JSON, overlay, chọn theo timestamp, hoặc coi P1 tag là quyền mở. Contract là đặc tả, không phải config runtime.
3. Nếu detail trái với §3, dùng quy tắc §3 đã phân giải. Nếu nguồn cấu hình và quy tắc hiện hành mâu thuẫn hoặc thiếu, **block đúng hành động bị ảnh hưởng**, ghi ID + nguồn + tác động; không tự chọn. Backlog §6 không phải nguồn quyền.
4. Thay đổi quyết định đã freeze chỉ qua PR có quyết định, tác động, cập nhật tại đúng mục hiện hành và source/catalog/manifest/test/lock cùng lúc; không nối thêm chương ngoại lệ. Mọi commit đổi blob đã khóa phải review lại trước cập nhật lock. CI không thay quyền người dùng; production gate riêng.

## 2. Phạm vi cố định

- P0 nền tảng và P1 solo: tutorial, đảo, xây/thu hoạch, sinh học, ấp/lai, rồng/skill/gear cơ bản, PvE đơn giản, túi, quest/achievement, phần thưởng hiện hành. 53 baseline + 15 contract lookup; kiểm phase, subflag, HQ, quyền, unlock và prerequisite từng record. Không tự mở action chỉ vì catalog được resolve.
- P2 nghiên cứu/map/khám phá, P3 PvP/liên minh/chợ/xã hội, P4 LiveOps lớn: OFF. 12 module thử nghiệm OFF, DIR09–12 OFF, cả 6 content flags (E1/E2/E3/EX/Primordial/hybrid) OFF; gated story, title, local challenge không tự mở. Không chat, giao tiếp hoặc cạnh tranh liên UID qua P2. Không IAP live, paid diamond/power/random; F2P alpha/beta, cosmetic-first sau gate soft launch riêng. Showcase P1 local-only có gate riêng, hiện off.
- HQ1–25, 2–4 phiên/ngày 5–10 phút, mục tiêu HQ25 ≥180 ngày theo sàn; hai alias release duy nhất. Không reset progress, tăng giá, tự thêm nguồn/sink, loot hoặc chế độ ranked. Không production, chưa runtime.

## 3. Quyết định đóng cho P1 (không còn lựa chọn A/B)

| ID / vấn đề | Dùng trong P1 | Không dùng / gate |
|---|---|---|
| DIR09 / D24.11 | 1 cấp = 1 bậc, `target_step=1`; `building_levels` alias release | 2 bậc, 8% window, bảng mỗi bậc chỉ experiment_round2 |
| DIR10 / D24.12 | `hq_levels` alias release, giá cố định theo version, sàn HQ25 giữ nguyên | công thức giá theo thu nhập cửa sổ |
| DIR11 / D04.28 | Vật phẩm tăng tốc theo eligibility, hoàn thành miễn phí theo `builder_rules`; **không triển khai xong ngay bằng kim cương** vì `diamond_finish_requires_profile_flag=DIR11` và false | không nội suy/ngoại suy giá hoặc tự dùng giới hạn 48h/340; đề xuất chỉ experiment |
| DIR12 / D13 | 20 màn PvE gốc, cap thưởng theo catalog; HP/ATK 004/008/016/020 hiệu chỉnh trong enemies, giữ 012 | Tháp Thử thách vô hạn và thưởng riêng |
| Gold / D24.08 | Mỏ vàng Lv1–17 giữ nguyên; Lv18–25 tăng 4%/cấp từ rate Lv17, capacity theo buffer hiện hành; dùng building_levels alias release | Không trừ vàng đã sở hữu, thuế, phí bắt buộc, gold cap hoặc sink thử nghiệm |
| GCD1.6–1.7 | Chỉ nguồn/sink D11, catalog đã pin | tournament/landmark/archive/phí skill/trị thương/exertion, dịch vụ chống lạm phát |
| GCD1.8–1.9 / gear | Chi phí cường hóa theo thời đại của `equipment_rules`, vàng base × era; đá và pity theo catalog. 11 recipe P1, kiểm gate cả input/output | rarity-only quote, phí ghép mới, quote 1.9, nguồn/thưởng tuần thử nghiệm, research P2 |
| GCD1.10 | Không shop/IAP live; 41 SKU chỉ thử nghiệm | SKU, gói, tiền thật, paid diamond |
| Health / D06 | Không chết, nghỉ và no ≥50 hồi health 5/h, conservation −1/h sàn30, combat min40; preserved freeze | paid treatment, clinic, thuốc/hồi phục tức thì mới, battle exertion trial |
| Food / D11.45 | Một food; farm/nguồn đã pin; không mua food NPC hoặc đổi trực tiếp sáu tài nguyên. Auto-feed giữ reserve, ITM_087 growth-only | NPC food quote và market P3 |
| Item supply | Chỉ nguồn/thưởng/recipe/drop hiện hành hợp lệ phase/HQ; entitlement/claim unique; 5 mốc sách tuần, không tổng thưởng trùng | candidate daily reward theo HQ, item supply/giá tăng, 41 craft candidate; không grant item P2 hoặc evolution đang khóa |
| Skill / D10 | Biết tối đa8, ô 2/3/4/5 ở Lv1/10/25/40; sách 1/2/3/5 cho cấp 2/3/4/5, 100%, không pity; hai mẫu combat/work, một bộ hiệu lực, giữ snapshot/cooldown | API lưu/áp mẫu chưa có trong action inventory; block UI mutation này tới promotion, không tự thêm endpoint |
| Roster / D05 | Active cap4–40 từ HQ release; owned12–1000 từ progression_rules; move/swap idle 300s, tối thiểu active1, representative active; hatch reserve owned, honor cap giảm, claim active nếu còn chỗ nếu không preserved; preserved đóng băng biology/XP/job, không cảnh3D, cooldown tuyệt đối vẫn trôi | không tăng cap vô hạn/auto-release; curation/memorial là candidate riêng |
| Battle / D13/D23 | BATTLE_TX_V1, 10Hz/180s/team5, 64KiB replay, prepare commit→CPU không DB→finalize commit, server snapshot/seed/reservation/lease/fence, max1 battle/UID, retry cùng ID không reroll, abort không tính thua; reward UTC finalize | 15s lease/120s deadline/3 attempts và latency cần nghiệm thu, không tuyên bố performance; P3 settlement riêng |
| Đảo / CA02, IMP | HQ mở trần diện tích, mở đất bằng job/cost/claim; EXP_001 init complete; farm2 HQ10, mine2 HQ18, kho không nhân bản | không đổi mốc/hệ số; không lấy bảng thử nghiệm |
| Builder / queue | Thợ3 Journey hoặc HQ4; max5; 2 queue P1, 3 node queue P2 off; cancel started floor50% paid, queued release 100% reservation | không mint queued refund; không cấp thêm slot |
| Nguyên tố / genetics | 1 primary + tối đa2 phụ, không tác động sinh học/công việc, E2 giữ cá thể; E3/Primordial lineage/mastery theo D08/CA03/10/13/15 chỉ khi gate sau; mastery cap min(10,6+số lần tiến hóa thành công), thắng/thua10/4, memory max(cũ,floor(EXP/2)) | không mở evolution/hybrid từ tag P1 |
| UX / camera | Rồng 3D, camera 2.5D cố định; DRAGON_DISCLOSURE_V1 simple 3 nhóm, detail 5 tab sau tutorial; max2 tips/phiên, không tự chi/equip/giấu điều kiện | target và LQA chưa nghiệm thu; SHOWCASE_V1 own local image 2 actions, runtime off, không upload/reward |
| Online / region | Server authoritative, tiến trình theo timestamp, không offline new mutation; reconnect giữ exact request đã gửi, sync trước resume, không silent takeover | V4 wire và mobile model là ứng viên; no live region/latency claim |

Các trạng thái trên cố định **phạm vi P1**, không tuyên bố đã chốt toàn bộ 1.150 quyết định, hoặc API đủ thực thi. Chỉ sửa hai catalog số liệu nêu trên và cập nhật pin; giữ flags, giá, HQ, cap, quyền tài sản và không triển khai runtime.

## 4. Chọn nhóm công việc và đúng nguồn

| Công việc | Domain chính | Contract/bổ trợ cần đọc |
|---|---|---|
| P0 session, persistence, security | D01, D23 | [Client architecture](GDD-2.0/03-Tech/CLIENT_ARCHITECTURE.md), [GSD](GSD-1.0/README.md), [H02](GDD-2.0/06-UX-UI/handoff/H02-Data-Model.md), [legal](GDD-2.0/04-Business-LiveOps/LEGAL_COMPLIANCE.md); P0 wire chưa chốt, không tự dựng API |
| Tutorial, đảo, xây, tài nguyên | D02–04, D06, D11, D24 | release aliases, builder_rules, biology_rules, [H08](GDD-2.0/06-UX-UI/handoff/H08-Cross-Cutting.md); đọc detail theo §3 |
| Rồng, ấp/lai, sở hữu | D05–09, D20 | [ROSTER_V1](GDD-2.0/01-Gameplay/D05-Dragon-Roster-Preservation.md), progression_rules, egg_storage_rules, breeding, genetics; content flags |
| Skill, gear, item, quest | D05, D10, D19–20, D24 | skill_learning_rules, equipment_rules, items, recipes, reward_tables, screen_actions; block action thiếu contract |
| PvE và giao dịch | D13, D23–24 | [BATTLE_TX_V1](GDD-2.0/03-Tech/D23-Battle-Transaction-Contract.md), mutation_contract, pve_stages; Game Feel §5 (combo/đóng góp candidate), combat_spatial_ai là experiment, không overlay sân/AI |
| Client UI/Art/Audio | D21–22 | [UX](GDD-2.0/06-UX-UI/README.md), [disclosure](GDD-2.0/06-UX-UI/DRAGON-DISCLOSURE-P1.md), [showcase](GDD-2.0/06-UX-UI/SHOWCASE-P1.md), [Animation](GDD-2.0/07-Animation/README.md), [L10N](GDD-2.0/04-Business-LiveOps/LOCALIZATION-MULTILINGUAL.md); [Technical Art](GDD-2.0/02-World-Art-Audio/TECH_ART_UNITY.md), [Game Feel](GDD-2.0/06-UX-UI/GAME_FEEL_SPECS.md), vfx_specs contract-only; asset spec ≠ approved |
| Kinh doanh/gate | D01, D24 | [BUS](GDD-2.0/04-Business-LiveOps/MONETIZATION-SOCIAL-ROADMAP.md), [FEASIBILITY](GDD-2.0/00-Product/FEASIBILITY-V1.md), [READINESS](GDD-2.0/00-Product/DRAVIO-READINESS-V3.md), [LIVEOPS](GDD-2.0/04-Business-LiveOps/LIVEOPS.md); không activation |

<details>
<summary>Domain index D01–D24 (D12/D14–18 là thiết kế phase sau)</summary>

| Domain | Đặc tả |
|---|---|
| D01 | [D01-Account.md](GDD-2.0/01-Gameplay/D01-Account.md) |
| D02 | [D02-Tutorial.md](GDD-2.0/01-Gameplay/D02-Tutorial.md) |
| D03 | [D03-Island.md](GDD-2.0/01-Gameplay/D03-Island.md) |
| D04 | [D04-Buildings.md](GDD-2.0/01-Gameplay/D04-Buildings.md) |
| D05 | [D05-Dragons.md](GDD-2.0/01-Gameplay/D05-Dragons.md) |
| D06 | [D06-Biology.md](GDD-2.0/01-Gameplay/D06-Biology.md) |
| D07 | [D07-Genetics.md](GDD-2.0/01-Gameplay/D07-Genetics.md) |
| D08 | [D08-Evolution.md](GDD-2.0/01-Gameplay/D08-Evolution.md) |
| D09 | [D09-Elements.md](GDD-2.0/01-Gameplay/D09-Elements.md) |
| D10 | [D10-Skills.md](GDD-2.0/01-Gameplay/D10-Skills.md) |
| D11 | [D11-Economy.md](GDD-2.0/01-Gameplay/D11-Economy.md) |
| D12 | [D12-Research.md](GDD-2.0/01-Gameplay/D12-Research.md) |
| D13 | [D13-Combat.md](GDD-2.0/01-Gameplay/D13-Combat.md) |
| D14 | [D14-Defense.md](GDD-2.0/01-Gameplay/D14-Defense.md) |
| D15 | [D15-WorldMap.md](GDD-2.0/01-Gameplay/D15-WorldMap.md) |
| D16 | [D16-Alliance.md](GDD-2.0/01-Gameplay/D16-Alliance.md) |
| D17 | [D17-Trade.md](GDD-2.0/01-Gameplay/D17-Trade.md) |
| D18 | [D18-IslandSkin.md](GDD-2.0/01-Gameplay/D18-IslandSkin.md) |
| D19 | [D19-Items.md](GDD-2.0/01-Gameplay/D19-Items.md) |
| D20 | [D20-Progression.md](GDD-2.0/01-Gameplay/D20-Progression.md) |
| D21 | [D21-Interface.md](GDD-2.0/03-Tech/D21-Interface.md) |
| D22 | [D22-Audio.md](GDD-2.0/02-World-Art-Audio/D22-Audio.md) |
| D23 | [D23-Server.md](GDD-2.0/03-Tech/D23-Server.md) |
| D24 | [D24-Balance.md](GDD-2.0/01-Gameplay/D24-Balance.md) |

</details>

## 5. Kiểm tra trước code / sửa spec

```sh
node GameData/resolve-implementation.mjs --list
node GameData/resolve-implementation.mjs --catalog hq_levels
node GameData/resolve-implementation.mjs --contract screen_actions
node GameData/GCD-1.0/validate-p1-freeze.mjs
node GameData/check-all.mjs
node GameData/check-release-readiness.mjs
```

Resolver fail closed theo role, SHA và profile. Freeze guard kiểm nguồn đã khóa, trạng thái deferred và invariants của release; không thay runtime validation. `--require-alpha` vẫn fail khi chưa có evidence. Khi sửa spec, phải cập nhật cùng PR: decision ID, nguồn hiện hành, catalog/manifest nếu thay số liệu, test và freeze lock đã review; không auto-repin để qua CI. Không dùng lịch sử làm override.

## 6. Backlog và gate ngoài baseline P1

Không có lựa chọn giá/cơ chế treo cho 4 DIR, 5 vòng GCD, trị thương, enhancement, NPC food hoặc item supply: quyết định là **giữ baseline, không promote**. Việc chuyển sang mô hình khác cần PR + phê duyệt riêng sau evidence. Các phần sau có owner theo nhóm công việc và điều kiện mở, không nằm trong đường đọc triển khai hiện tại:

| Nhóm | Trạng thái / nguồn | Điều kiện mở |
|---|---|---|
| P1 API | [Wire V4](GDD-2.0/03-Tech/P1-WIRE-V4-RESOLUTION.md), [schema](../GameData/design/p1-wire-v4.schema.json): 34 shape + 4 candidate, không phải DTO authority; P0 session/preview/template gaps | review semantics, catalog action/error, generated DTO, raw JSON, auth, integration; block action thiếu |
| Locale/reconnect | [International](GDD-2.0/00-Product/INTERNATIONAL-ROSTER-RECONNECT-V1.md), projection 776 rows/1258 keys mỗi locale (schema4; 112 error rows + 72 UI rows), shared bundle_id; 140 story keys gated riêng | native LQA, inventory màn thực, Android/device, auth/retry |
| Economy/asset/quality | [Closure ledger](GDD-2.0/00-Product/P1-CLOSURE-V1.md), [READINESS V3](GDD-2.0/00-Product/DRAVIO-READINESS-V3.md), [QUALITY V2](GDD-2.0/00-Product/QUALITY-GATE-V2.md), [SYSTEM REVIEW V2](GDD-2.0/00-Product/SYSTEM-REVIEW-V2.md), [SCHEMA V2](GDD-2.0/00-Product/GAMEDATA-SCHEMA-V2.md) | reachable full-engine PvE, economy/jobs (hiệu chỉnh số liệu offline chưa đủ), art/license/LOD, E1, retention, replay, region, privacy/legal, integration; không hạ tiêu chí |
| P2 | D12/D15, research 52 node/110 cấp, map HQ3 không bench, per UID stock; 47 mapped/5 blocked effects | typed effects và isolation, user phase approval |
| P3/P4 | D14/D16–18, [league](GDD-2.0/04-Business-LiveOps/DRAVIO-LEAGUE-V1.md), [Chat](GDD-2.0/08-Chat/README.md), [Alliance boss contract](GDD-2.0/01-Gameplay/D16-Alliance-Boss-Contract.md), seasonal/market/social proposals | separate gates, no cross UID through P2, no production |
| Historical | [DIR](GDD-2.0/00-Product/DIR-2026-12-06-Direction.md), [CA](GCD-1.0/CONSISTENCY-1.3.md), [IMP](GDD-2.0/01-Gameplay/IMP-2026-12-05-Improvements.md), [CHANGELOG](GDD-2.0/CHANGELOG.md), [GBD](GBD-1.0/README.md) | trace only; no import |

Scope freeze không thay approval runtime. Đọc các gate theo công việc thực tế, không đọc chéo backlog như luật P1.
