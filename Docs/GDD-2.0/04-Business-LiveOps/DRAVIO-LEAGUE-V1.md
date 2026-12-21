# DRAVIO LEAGUE V1 — giải phân tầng, rank theo mùa, di sản trọn đời

2026-12-07. User duyệt đưa thiết kế giải đấu phân tầng vào GDD và merge tài liệu; không duyệt kích hoạt PvP, production, chi phí hay thay đổi quyền sở hữu. [Candidate configuration](../../../GameData/design/dravio-league-v1.json), ngoài pinned runtime catalog. P3 gate riêng, mặc định false. D14 raid/loot và rating cũ giữ nguyên; league là mode cạnh tranh **không loot**, chưa có engine/schema runtime. P0–P2 không cross UID, không leaderboard/league infra; P1 chỉ mục tiêu cá nhân. Không bán lợi thế, ticket rank, reroll đối thủ hay quyền dự giải.

## 1. Tầng giải và rank

| Division | HQ hoàn tất | Cạnh tranh |
|---|---|---|
| L01 Mầm Non / Sprout | 1–5 | chỉ HQ5 đủ gate PvP; HQ1–4 practice cá nhân |
| L02 Tiên Phong / Vanguard | 6–10 | rank độc lập |
| L03 Tinh Anh / Elite | 11–15 | rank độc lập |
| L04 Huyền Thoại / Legend | 16–20 | rank độc lập |
| L05 Thần Long / Divine Dragon | 21–25 | rank độc lập |

Trong mỗi tầng: Đồng/Bạc/Vàng/Bạch Kim/Kim Cương (IV→I), Cao Thủ, Thách Đấu. Candidate rating 1000, K24, floor0; thresholds 0/800/1000/1200/1400/1600, top 1% eligible pool và rating ≥1800, ≥20 trận, pool ≥100 mới có Challenger. Rank cutoff floor(pool*0.01), deterministic tie rating, unique finalized wins vs distinct opponents, earlier attainment then stable pseudonymous ID. No challenger if insufficient pool; no fake accounts. Subdivisions split finite tier interval into four equal integer ranges; Master uncapped until challenger qualification. Không coi numerical thresholds đã cân bằng; đo distribution/placement/smurf trước khi promote.

HQ dùng highest completed HQ, không hạ tier do đổi layout/đồ/rồng hoặc rollback client. Khi HQ vượt tầng trong mùa, server chặn admission ở tier cũ, finish snapshot đã admitted; seal standing cũ, carry lịch sử, provisional placement tier mới. Candidate carry floor max(1000, softReset(old_rating)), không thưởng lặp tier. Không giữ cấp thấp rồi farm người mới: match power envelope từ toàn account eligible roster/equipment/progression/history; không chỉ đội đang chọn; flag anomalies, no deliberate downrank, wait/offer practice instead of cross-tier mismatch. Fairness cohort age/account, repeat pair, collusion, bot/alt controls; no private data exposed. Nếu sparse pool không đủ đối thủ, không ép upgrade hoặc nạp. No manual combat, fixed teams and tactical choices before start; exact league battle mode, eligibility, power metric and scoring need full-engine review.

## 2. Mùa 28 ngày

UTC half-open [start,end). Candidate days 1–3 placement (5 games, late entrants can place throughout season), days 4–21 rank, 22–28 rank final week (no bonus or pressure). No mandatory daily matches, streak penalty, energy sale, pay-to-rank. Snapshot season/division/config at admission, no admission after end. Drain/abort admitted jobs under future separate league settlement protocol; finish eligible terminal match once before closing snapshot; retry cannot move match to later season or mint twice. Old standing archived, reward entitlement unique season+UID, chosen best eligible cosmetic only; tier switch doesn't duplicate reward. Cosmetic entitlement remains claimable per approved retention; no loss from brief absence. Soft reset round(1000+(rating-1000)*.5), bounded nonnegative; preserve achievement history, rank badge of season, all owned dragons/genome/lineage/island/resources/items/gear/skills/XP/HQ. No economic reward, power, material or resource mint, no loot loss. User can ignore rank entirely. No reset of D14 raid rating until separately approved.

## 3. Logical pools not physical servers

Start one region deployment, no extra infrastructure P1. Regional legal/data residency/privacy constraints first, same division and approved power/rating range. Pool ID only competition membership, UID and storage stay unchanged. Regroup at season boundary by actual active population, latency and fair matchmaking; no merge storage, no moving accounts or ownership. Keep past leaderboards immutable with pseudonyms and approved retention/deletion, no cross UID through P2. Avoid cross-region data transfer by default. No physical migration without separate backup/reconcile/rollback/security review. Pool below 100: no Challenger, compatible same-region/division pools may match if approved; extend wait or personal unranked practice, not cross-tier widening. Pool counts not MAU promise.

## 4. Long-term attachment

Đài Vinh Danh và cosmetic uy tín không cộng chỉ số: [G3.03](../05-Production/P3-IAP-GUARDRAILS-V1.md#g303-vinh-danh-không-phá-cân-bằng).

P1 solo: personal island goals, care, Codex, lineage, PvE, achievements, optional personal thematic goals. Do not introduce seasonal rank or new daily compulsory chores. P2 exploration/research only when approved. P3 optional league, alliance/social separate gates; PvP spatial proof in INTERNATIONAL_ROSTER_RECONNECT_V1 remains required for island defense, not assumed necessary for separate arena prototype until mode chosen. P4 events candidate. Rotation themes Sprout/Ember/Harvest/Frost reuse existing assets and accessible content; no guaranteed new species or new asset each month. Cosmetic-first; no real-money IAP before separate soft launch gate. Returners keep all possessions, no decay of owned dragons or penalty for skipped season; no power compensation or pay-to-catch-up. Day7/30/90/180/365 retention and returning cohorts measure voluntarily chosen goals, not promises.

## 5. Verification / no activation

Offline validator checks all HQ1–25 exactly one division, gate HQ5+, boundaries, reset and no cross-tier descent, unique reward scenario, season end boundary, low population challenger guard and locked policy. It does not implement PvP or simulate true matchmaking. Before promotion: choose arena/raid distinction, server-authoritative BATTLE_TX settlement separate from P1, anti-cheat/anti-collusion, actual full-engine/power metric, matchmaker load, queue and rank distribution, fair late entry, tier transition and duplicate claims, cross-account RLS, cosmetics/locale/art/UX, region/legal/age and player tests. No new flag added to implementation-profile; existing phase, content, prices, raid balance unchanged. No Unity/backend work required for this design.
