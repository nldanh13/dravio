# Dravio

> Different Worlds. Connected by Life. — Những thế giới khác nhau, kết nối bằng sự sống.

Cozy Dragon Ecosystem & Sanctuary Simulation: mô phỏng hệ sinh thái rồng, di truyền, chăm sóc, cứu hộ, bảo tồn và kết nối cộng đồng. Định hướng đã chốt: Online-only, server-authoritative; Web → Steam → Android/iOS trên cùng một lõi. Xem [ADR Online-only](docs/online/ONLINE_ONLY.md).

Tài liệu thiết kế nguồn: [`docs/gdd/Dravio_GDD_3.1.docx`](docs/gdd/Dravio_GDD_3.1.docx). Lộ trình và hiện trạng: [`docs/ROADMAP.md`](docs/ROADMAP.md). Quyết định G0: [`docs/adr/0003-g0-decisions.md`](docs/adr/0003-g0-decisions.md), [`docs/g0/`](docs/g0/).

## Trạng thái

## Online integration candidate — 02/12/2026 (Vietnam time)
- Branch: `integration/dravio-online`, based on PR #32 head `b812b4135f2837e3cc91716139c134c4a8a8f1dd`, all PRs #21–32 in its ancestry. Prior main `b33ec7a3dc98b4a74857fe92d143475028fc0d96` is preserved. No production merge; #18–20 superseded.
- CI #32 run 46700900604: install/typecheck/lint/Vitest/mock HTTP load/build passed. Integration changes require their own CI.
- Seoul staging schema: 13 applied migrations, archived in `docs/online/sql/` with manifest checks. Archive integrity is not a fresh-instance replay test.
- Features: verified account/one active play generation, server-owned wallet, four land species, care, origin habitats, starter incubator, land breeding, Ancient Fantasy 2.5D and Emberling 3D prototype.
- Unfinished: live Auth and real two-device HTTP/browser tests; full email delivery (OTP feature disabled), real simultaneous load and capacity; fresh schema replay; bounded roster, persistent action receipts, economy/food/genetics/tutorial parity and final art/mobile checks.
- **Not a public release.** No paid service upgrade, no credentials or test player data committed.

Xem [cổng nghiệm thu online](docs/online/O06_INTEGRATION.md).


**Nhánh online thử nghiệm:** điểm vào ứng dụng là màn hình online, yêu cầu Supabase staging. G1 offline bên dưới là lịch sử prototype và engine phát triển, chưa phải gameplay online hoàn chỉnh. Cấu hình VITE_DRAVIO_SUPABASE_URL và VITE_DRAVIO_SUPABASE_PUBLISHABLE_KEY; không dùng secret/service-role key.

Giai đoạn **G1 — Vertical slice** (xem [`docs/ROADMAP.md`](docs/ROADMAP.md)). Đã có: engine thuần TypeScript (16 loài, sinh học G0, suitability, di truyền P0, kinh tế, RNG/clock), `GameState` + command bus, save IndexedDB (Dravio Save Schema v4, 2 backup, import/export checksum, migration), zone Khởi Nguyên với 3 microhabitat và mở khóa theo khám phá, quy tắc thời gian online/offline theo vòng đời trang, chống ghi đè save giữa nhiều tab, world graph dữ liệu. Cảnh 2.5D Canvas của Khu Khởi Nguyên: rồng sống theo FSM và steering, thả thức ăn, chọn, vuốt ve, đổi tên (G1 PR4); nền sinh cảnh còn tạm thời, chờ asset của AI 2. Hướng dẫn ba sinh cảnh TUT_01–TUT_08 với hồ sơ sinh học, khảo sát sinh cảnh, gói Starter Sproutling và hai thành tựu đầu (G1 PR5, ADR 0013). Chưa có ca chăm sóc (PR6), hộ chiếu (PR7). Kiểm thử trình duyệt: Chromium headless trên Linux; **Windows + Chromium trên thiết bị thật chưa kiểm thử**.

## Lệnh

| Lệnh | Mô tả |
| --- | --- |
| `npm run dev` | Chạy Vite dev server |
| `npm run build` | Typecheck + build production vào `dist/` |
| `npm run typecheck` | `tsc` strict |
| `npm run lint` | ESLint |
| `npm test` | Vitest (domain invariants) |

Các lệnh mục tiêu khác trong GDD (`test:e2e`, `simulate:economy`, `cap:sync`, `electron:*`) sẽ được thêm khi tới epic tương ứng.

## Cấu trúc

```
src/
  types/        hợp đồng kiểu dữ liệu (Phụ lục C), GameState
  data/         catalog bất biến: loài, sinh học G0, locus, gói, nâng cấp, chăm sóc, mở khóa sinh cảnh, world graph
  engine/
    core/       RNG có seed, clock, command bus, lỗi có kiểu, domain events, validate runtime
    genetics/   allele, kiểu hình, luật tương thích, preview/roll lai
    economy/    tốc độ vàng, giá bán, biến thể + pity, gói trứng
    world/      suitability, zone, bố trí, ngân sách sản xuất, mở khóa sinh cảnh
    biology/    bond (vuốt ve)
    inventory/  tên rồng
    progression/ tăng trưởng, stage
  persistence/  envelope + checksum, migration, IndexedDB 3 slot, autosave, import/export
  platform/     GameSession (nối engine + save cho trình duyệt), vòng đời trang, khóa người ghi
  rendering/    thế giới sống (FSM, steering), Canvas 2.5D, hợp đồng asset cho AI 2
  ui/           React: cảnh thế giới, zone, save
  i18n/         VI/EN cùng bộ key
tests/unit/     test các bất biến domain
tests/fixtures/ save thật của schema cũ cho test migration
docs/           GDD, roadmap, ADR
```

Nguyên tắc: engine thuần, UI chỉ gửi lệnh/đọc kết quả; không `Math.random` trong engine; không hardcode chuỗi hiển thị; giá trị dẫn xuất (stage, kiểu hình, vàng/s) không lưu trong save.
