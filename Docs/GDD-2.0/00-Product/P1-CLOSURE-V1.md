# P1 CLOSURE V1 — việc còn tồn tại sau #84–86

2026-12-07. Scope: repo thiết kế Wings to Light, sửa dữ liệu và lỗi kiểm tra offline. Không Unity/backend/migration/chi phí/production; không kích hoạt P2–P4 hoặc content flags. [CURRENT](../../CURRENT.md), manifest và READINESS_V3 là authority. Không coi PR merge hoặc CI pass là Alpha.

## A. Sửa được trong thiết kế

| ID | Điểm còn thiếu / sai | Thay đổi | Evidence / giới hạn |
|---|---|---|---|
| C01 | Item description còn hỗn hợp vi/en | 73 mô tả P1 viết theo item action, skill scroll, stage cap, preview; ghép vào projection | validate-p1-localization-v2.mjs; native LQA còn thiếu |
| C02 | Locale pack riêng có thể trộn snapshot | bundle_id SHA256 chung keys/en/vi, hash riêng từng pack, kiểm key parity và source pins | kiểm offline, chưa client cache |
| C03 | Story ghi feature P1 nhưng role gated_design | 5 chương, 25 quest, 140 keys/locale tách riêng, kiểm role và không đưa vào projection | không mở story.claim hoặc grant; cần promotion riêng |
| C04 | Thiếu preview cancel/use và save/apply skill templates | 4 candidate request/response schemas riêng proposed_actions; no changes pinned screen_actions | validate-p1-wire-v4.mjs; 34 hiện hành + 4 proposed, chưa runtime; no added permissions |
| C05 | Reconnect callback có thể bỏ qua barrier session replaced | model giữ barrier, explicit verified session change, sync trước resume, reject stale/cross-UID response; giữ original ID cùng UID | validate-international-roster-reconnect-v1.mjs; chỉ model, chưa Android/Auth |

Còn localizable UI copy ngoài các pack: story đang gated, notification copy/UX extension/đối thoại tutorial/audio/font/formatting cần inventory theo **màn hình P1 thực sự được triển khai**, không dịch backlog hoặc các chuỗi không được cấp quyền. Error keys vi/en từ schema V2 giữ nguyên. Không khẳng định toàn game tiếng Anh hoàn chỉnh.

## B. Việc không thể kết luận bằng giấy

| Gate | Evidence hiện còn thiếu | Điều kiện / bước kiểm tiếp |
|---|---|---|
| API & auth/DB | 48 acceptance scenarios chưa chạy, request/response shape candidate không phải DTO đã chốt | review promotion, generate DTO, RLS, atomicity, concurrency, 100 retries, provider reconciliation, stale revision, raw JSON/cross-language tests |
| PvE | prototype có zero wins PVE_004/020 | full engine + actual reachable F2P rosters, 100 seeds/cell, held-out and player tests; không nerf boss chỉ theo prototype |
| Economy | budget model không phải mô phỏng sinh học/job/reward đầy đủ | integrate actual production, claims, hatch/breed, gear, optional sinks, validate HQ25 ≥180d, no inflation claim before evidence |
| Roster long loop | 24 demand illustrations, không đo hành vi | 50/200/1000 owned search/breed/release/lineage playtest, real ancestry index/storage and release economy; no forced release or extra reward |
| 15 phút đầu | tutorial baseline and optional training candidate, chưa người dùng | actual low-device first-session funnel, timing, comprehension, offline/reconnect; optional training no rewards/mutation |
| Asset/E1 | 312 spec_only, no approved assets baseline; E1 flags off | representative mesh/rig/animation/LOD/license, performance + progression; do not scale or activate before evidence |
| Replay / latency | unmeasured | codec cross-language/64KiB, region/CPU/DB/network metrics, local/staging mixed load 100 users; no automatic cost increase |
| International | 962 keys per locale in composed selected packs, 140 gated story separately; native LQA/market/privacy/trademark/legal unresolved | test real P1 UI en/vi, fit/fonts/terms; qualified legal review before launch incl VN classification |
| PvP/defense | proposed 2700-battle matrix not run | P3 off; do not spend P1 time, validate spatial strategy only before P3 promotion |
| Release | readiness report BLOCKED | verified evidence registry and user approval; no production activation |

All gates continue in [DRAVIO_READINESS_V3](DRAVIO-READINESS-V3.md). Avoid another speculative redesign pass: once these small design/data repairs pass CI, the remaining high-value work requires an executable build and explicit implementation scope approval. No claim of completed runtime, legal or gameplay QA.
