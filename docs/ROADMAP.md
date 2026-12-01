# Dravio — Hiện trạng và lộ trình

Cập nhật: 25/11/2026 (G0 được tác giả xác nhận; G1 PR1–PR3 đã merge; G1 PR4 phần A — sửa lỗi, phần B — renderer). Nguồn: GDD 3.1 trang 21 (giai đoạn) và trang 23 (epic TD-01…TD-09).

## Chuyển hướng Online-only (01/12/2026)

[ADR Online-only](online/ONLINE_ONLY.md) là quyết định mới, ưu tiên hơn mô tả offline-first bên dưới. O04A: phiên online + ví + nhận vàng máy chủ. O04B: roster rồng có chủ sở hữu, cấp Emberling một lần, đổi tên qua command API; tăng trưởng và chăm sóc tiếp theo. O04C: chăm sóc và tăng trưởng server; O04D1: Khởi Nguyên, khám phá, di chuyển, kho và sản xuất; O04D2: trứng Starter và ấp theo đồng hồ server; O04D3: lai tạo/di truyền; O04E: renderer + gameplay online; O05: kiểm thử đa thiết bị và tải. Các mốc offline lịch sử không còn là mục tiêu phát hành.

## Online integration candidate — 02/12/2026 (Vietnam time)
- Branch: `integration/dravio-online`, based on PR #32 head `b812b4135f2837e3cc91716139c134c4a8a8f1dd`, all PRs #21–32 in its ancestry. Prior main `b33ec7a3dc98b4a74857fe92d143475028fc0d96` is preserved. No production merge; #18–20 superseded.
- CI #32 run 46700900604: install/typecheck/lint/Vitest/mock HTTP load/build passed. Integration changes require their own CI.
- Seoul staging schema: 13 applied migrations, archived in `docs/online/sql/` with manifest checks. Archive integrity is not a fresh-instance replay test.
- Features: verified account/one active play generation, server-owned wallet, four land species, care, origin habitats, starter incubator, land breeding, Ancient Fantasy 2.5D and Emberling 3D prototype.
- Unfinished: live Auth and real two-device HTTP/browser tests; full email delivery (OTP feature disabled), real simultaneous load and capacity; fresh schema replay; bounded roster, persistent action receipts, economy/food/genetics/tutorial parity and final art/mobile checks.
- **Not a public release.** No paid service upgrade, no credentials or test player data committed.

## Hiện trạng so với GDD

| Epic | Phạm vi P0 trong GDD | Đã có | Còn thiếu |
| --- | --- | --- | --- |
| TD-01 Core | repository, schema, pure engine, commands, RNG/clock, save | Repo, TS strict, CI, RNG có seed, clock + cap 24h + high-water mark, `GameState`, command bus (requestId, lỗi có kiểu), domain events, validate runtime, persistence IndexedDB + Dravio Save Schema v4 + migration theo schemaVersion + 2 backup + import/export checksum (ADR 0006, 0007, 0009, 0013), thời gian online/offline theo vòng đời trang, chống ghi đè đa tab bằng Web Locks/lease + compare-and-swap (ADR 0010) | Scheduler cho jobs |
| TD-02 World | graph, 3 realm, suitability, capacity, renderer | 7 microhabitat, `suitability` 0–100 với hard gate, `ZoneState`, sức chứa 5/zone, ngân sách sản xuất, mở khóa 3 microhabitat Khởi Nguyên (ADR 0008, 0009), world graph dữ liệu + `canTravel` (ADR 0010) | Nối graph vào lệnh di chuyển khi mở realm (G2); nền sinh cảnh từ AI 2 |
| TD-03 Dragons | 16 catalog, behavior, feeding, phenotype, inventory | Catalog 16 loài (ID + kinh tế v2), anatomy/diet/sinh cảnh G0, kiểu hình và stage dẫn xuất, sprite Emberling prototype | Utility AI đầy đủ (play/social/explore), sprite 15 loài còn lại, animation khung hình từ AI 2 |
| TD-04 Genetics | recipes, preview, breeding, lineage, pity | Luật tương thích, huyết thống, preview = phân phối engine, roll lai, biến thể + pity 200, phí/thời gian ấp | Tổ ấp (`BreedingEgg`, gõ/boost, cooldown 10 phút), phả hệ đầy đủ, UI Punnett |
| TD-05 Care | hazards, shelter, case workflow, recovery, tutorial | — | Toàn bộ |
| TD-06 Progression | expedition, research, Codex, achievements, economy | Công thức vàng/s, giá bán, offline 75%, nâng cấp, gói trứng | Thám hiểm, nghiên cứu, Codex 64 ô, 12 achievement, tutorial onboarding |
| TD-07 Sharing | passport PNG | — | Xuất PNG hộ chiếu |
| TD-08 Release (P1) | polish, native bridge, a11y, CI, packaging | CI cơ bản | PlatformBridge, Electron, Capacitor |
| TD-09 Social (P1/P2) | — | — | Không làm trước khi P0 ổn định |

## Lộ trình đề xuất (theo cổng nghiệm thu)

### G0 — Discovery ✅ hoàn thành 25/11/2026 (ADR 0005)
Nguồn: G0 Decision Pack 1.0 (`docs/g0/`, ADR 0003). Chỉ đánh dấu những gì đã kiểm chứng bằng test trong repo.
- [x] Khung dự án + engine thuần cho luật đã chốt
- [x] Anatomy/ngưỡng sinh cảnh 16 loài từ `g0Biology.ts` (`draft: false`), 7 microhabitat, `suitability`; test Vitest qua
- [x] Trả lời 6 điểm của ADR 0002 → ADR 0003; mỗi câu trả lời có test (`tests/unit/g0Decisions.test.ts`)
- [x] Prototype mỹ thuật Emberling 3 stage × 4 biến thể tích hợp qua manifest, hiển thị trên trang demo
- [x] Tác giả duyệt phong cách Emberling làm prototype G0; thêm huy hiệu hình học cho biến thể để nhận diện ở 64 px không dựa vào màu (ADR 0005)
- [x] 3 scenario mẫu có đặc tả (`docs/g0/SCENARIOS.md`); phần S03 preview G1 đã thành test
- [x] Tác giả xác nhận thiết bị test (ưu tiên Windows + Chromium ở G1) và trần ngân sách 2/10/12 triệu VNĐ (`docs/g0/QA_BUDGET.md`, ADR 0005)

Điểm lệch giữa tài liệu: `docs/g0/INTEGRATION_NOTES.md`.

### G1 — Vertical slice (1 vùng đất, 4 Common)
Kịch bản nghiệm thu chạy trên gameplay thật: S01 qua PR1–PR4 (phần engine của S01 đã có test ở PR1), S02 bản giản lược ở PR6 (đầy đủ ở G2). Kiểm thử ưu tiên Windows + Chromium, ghi cấu hình thực tế.
Thứ tự PR đề xuất, mỗi PR một lát cắt có test:
1. [x] `GameState` + command bus (`advanceTime`, `feed` + `consumeFood`, `pet`, `renameDragon`) + validate runtime + domain events — ADR 0004, `tests/unit/gameState.test.ts`. Trứng tutorial: PR5 (ADR 0013). Nhận bonus offline ×2: hoãn, gắn quảng cáo (ADR 0013 mục 6)
2. [x] Persistence: IndexedDB, autosave 30s, export/import JSON + checksum, backup — ADR 0006, `tests/unit/persistence.test.ts`, Dravio Save Schema v1 (ADR 0007), kiểm trên Chromium 158 headless (Linux). Windows + Chromium trên thiết bị thật: chưa kiểm thử
3. [x] Zone đất Khởi Nguyên: suitability, sức chứa 5, ngân sách sản xuất — ADR 0008, `tests/unit/zones.test.ts`, lệnh `moveDragon`/`setProductionSlot`/`unlockHabitat` (miễn phí, cần khám phá; ADR 0009, Dravio Save Schema v2). Khám phá ghi nhận qua lệnh `surveyHabitat` (PR5, ADR 0013). Chưa có: mua nâng cấp sức chứa. Windows + Chromium trên thiết bị thật: chưa kiểm thử
4. Canvas renderer 2.5D + steering + FSM hành vi cơ bản; thả thức ăn (0,8s / 12s / XP mỗi 8s)
   - [x] Phần A, PR sửa lỗi riêng (ADR 0010): thời gian online chỉ khi tab hiện, ẩn/ngủ tính offline; lease `localStorage` khi thiếu Web Locks + compare-and-swap slot `main`; validate sức chứa P0/zone/microhabitat/suitability/tham chiếu sản xuất; world graph; kiểm thử đóng trình duyệt đột ngột (SIGKILL) trên Chromium 158 headless (Linux). Windows + Chromium trên thiết bị thật: chưa kiểm thử
   - [x] Phần B, PR riêng (ADR 0011): Canvas 2.5D Khu Khởi Nguyên, FSM idle/wander/eat/rest/sleep/pet, steering theo giải phẫu, thả thức ăn → `consumeFood`, chọn/vuốt ve/đổi tên, chuột/cảm ứng/DPI/reduced motion; hợp đồng asset cho AI 2 (`docs/rendering/ASSET_CONTRACT.md`). Nền sinh cảnh và sprite 15 loài còn lại chờ AI 2. Đo trên Chromium 158 headless (Linux). Windows + Chromium trên thiết bị thật: chưa kiểm thử
5. [x] Tutorial 0–15 phút: 150 G, Emberling, trứng Sproutling, mốc Adult; chuỗi TUT_01–TUT_08 ghi nhận `DISC_EMBERLING_THERMAL` (TUT_04) và `DISC_AQUATIC_HABITAT` (TUT_06), có đường khám phá thay thế khi bỏ hướng dẫn (ADR 0009) — ADR 0013, `tests/unit/tutorial.test.ts`, Dravio Save Schema v4; lệnh `surveyHabitat`/`viewBiologyProfile`/`buyTutorialPack`/`claimPack`/`setTutorialStatus`; `ACH_FIRST_HATCH` + `ACH_FIRST_ADULT`. Hoãn: nhận thưởng offline ×2 (gắn quảng cáo, không mock). Kiểm trên Chromium 158 headless (Linux). Windows + Chromium trên thiết bị thật: chưa kiểm thử
6. Một ca chăm sóc dựng sẵn (Forecast → … → Closed rút gọn)
7. Xuất PNG Dragon Passport

### G2 — MVP (phạm vi gameplay lịch sử; chuyển sang online)
3 realm, 16 loài, tổ ấp, 3 thiên tai, 4 loại chăm sóc, thám hiểm, nghiên cứu, Codex, achievement, kinh tế đầy đủ, offline receipt.
- Art: hoạt ảnh đào hang (burrow) cho Sproutling — clip đề xuất 1.800 ms, tư thế đào riêng, hiệu ứng bụi đất; chỉ làm cùng cơ chế hang G2 (ADR 0102 mục 4).

### G3 → G7
Theo GDD trang 21: cân bằng + `simulate:economy` (1.000 seed/chiến lược), Companion/Zen, Web/Steam 1.0, Connect P1, Mobile, P2.
