# UX04 — Luồng người dùng

**Thuộc [khung UX/UI](README.md).** Mỗi luồng có: sơ đồ, số chạm tối đa (đếm từ đảo, không panel mở, theo [D21-Detail §6](../03-Tech/D21-Interface-Detail.md#6-số-chạm-cho-thao-tác-lõi-d2148)), nhánh lỗi và điểm đo. Mã màn theo [UX02](UX02-Screen-Inventory.md).

| Mã | Luồng | Chạm tối đa |
|---|---|---:|
| F-01 | Lần đầu mở game tới hết tân thủ | theo bước |
| F-02 | Mở game lần sau | 0 |
| F-03 | Phiên 5 phút điển hình | ≤ 20 |
| F-04 | Xây và nâng cấp công trình | 3–4 |
| F-05 | Chăm sóc đàn | 1–2 |
| F-06 | Ấp trứng và nhận rồng | 3 + 1 |
| F-07 | Lai tạo | 6 |
| F-08 | Tiến hóa | 5 |
| F-09 | Kỹ năng | 4–5 |
| F-10 | Trang bị và cường hóa | 5 |
| F-11 | PvE | 3 (đánh lại) |
| F-12 | Nhận thưởng nhiệm vụ, hộp thư | 2 |
| F-13 | Liên kết tài khoản | 3–6 |
| F-14 | Xóa tài khoản | 5 |
| F-15 | Tuân thủ `vn` | — |
| F-16 | Mất mạng và kết nối lại | 0–1 |
| F-17 | Phiên bị thay | 1 |
| F-18 | Hành trình đảo (cốt truyện) | 3 |
| F-19 | Chế tạo | 4 |
| F-20 | Dọn chướng ngại, mở rộng đảo, lát đường | 2–3 |
| F-21 | Đổi chuyên môn công trình | 4 |
| F-22 | Thả rồng | 4 + giữ 2 giây |
| F-23 | Khi bạn vắng mặt | 1 |
| F-24 | Trị thương (module tắt) | 4 |
| F-25 | Nghiên cứu (P2) | 4 |
| F-26 | Viễn chinh (P2) | 5 |
| F-27 | Phòng thủ và đột kích (P3) | 5–6 |
| F-28 | Liên minh: trợ giúp, đóng góp (P3) | 2–4 |
| F-29 | Chợ: mua, bán (P3) | 4–5 |
| F-30 | Giải đấu mùa (P3, module tắt) | 3 |
| F-31 | Sự kiện có thời hạn | 2 |

---

## F-01 — Lần đầu mở game

~~~mermaid
flowchart TD
  A[boot] --> B[region_gate: năm sinh + đồng ý]
  B -->|global| D[tutorial: cập đảo]
  B -->|vn| C[vn_phone_verify] --> C2{Dưới 16?}
  C2 -->|có| C3[guardian_consent] --> D
  C2 -->|không| D
  D --> E[leader_create] --> F[Tìm trứng → Mang về tổ → Ấp 7 giây]
  F --> G[Rồng Mộc nở] --> H[Xây nông trại miễn phí]
  H --> I[Thu hoạch đầu] --> J[Cho ăn → rồng cấp 2]
  J --> K[island + thẻ Hành trình đầu tiên]
~~~

- Tổng thời gian mục tiêu ~2,5 phút cho bước 1–10 (D02-Detail). Đo: `tutorial_step_completed` cho từng bước, tỷ lệ rơi mỗi bước ([KPI_ANALYTICS](../03-Tech/KPI_ANALYTICS.md)).
- Thoát giữa chừng: mở lại tiếp đúng bước (cờ server).
- Lỗi mạng giữa tân thủ: banner + bàn tay chỉ dừng; khi có mạng, tiếp bước hiện tại.

## F-02 — Mở game lần sau

`boot` (≤ 3 giây khung đầu) → `island` tương tác được ≤ 6 giây → nếu vắng > 4 giờ: `welcome_back` → chấm số trên "Việc cần làm". 0 chạm bắt buộc trước khi chơi; không có quảng cáo, không popup sự kiện chồng nhau (tối đa 1 hộp ở lúc vào: ưu tiên `welcome_back` > thẻ nhắc liên kết > thông báo sự kiện).

## F-03 — Phiên 5 phút điển hình

| # | Việc | Chạm | Cộng dồn |
|---|---|---:|---:|
| 1 | Mở "Việc cần làm" | 1 | 1 |
| 2 | Thu hoạch tất cả | 1 | 2 |
| 3 | Cho ăn tất cả | 1 | 3 |
| 4 | Nhận rồng ấp xong (dòng Nhận → Nhận rồng → Về đảo) | 3 | 6 |
| 5 | Dòng "Thợ rảnh" → panel công trình → Nâng cấp | 2 | 8 |
| 6 | Xếp bậc thứ hai: chạm công trình khác → Nâng cấp | 2 | 10 |
| 7 | Ấp trứng mới: Việc cần làm → Ấp → Ấp | 3 | 13 |
| 8 | PvE: nút PvE → Chuẩn bị → Đánh → Bỏ qua → Đánh lại → Bỏ qua → Về đảo | 7 | 20 |

Đạt ngân sách ≤ 20 chạm (D21-Detail §6). Đo: `session_taps` mỗi phiên, trung vị ≤ 20.

## F-04 — Xây và nâng cấp

~~~mermaid
flowchart LR
  I((island)) -->|Xây| C[build_catalog] -->|chọn thẻ| P[placement] -->|Đặt| R{receipt}
  I -->|chạm công trình| B[building] -->|Nâng cấp| R
  R -->|ok| T[thanh thợ đếm ngược, toast]
  R -->|NO_BUILDER| N[Toast + nút "Xem thợ" tới việc sớm xong nhất]
  R -->|INSUFFICIENT| S[C-16: thiếu bao nhiêu, nguồn kiếm]
  R -->|CELL_OCCUPIED| P
~~~

Xây mới: 4 chạm (Xây → thẻ → kéo/đặt → Đặt). Nâng cấp: 2–3 chạm. Việc ≤ 5 phút xong ngay miễn phí (D02).

## F-05 — Chăm sóc đàn

- Cho ăn cả đàn: Việc cần làm → Cho ăn tất cả (2 chạm) hoặc Rồng → Cho ăn tất cả (2 chạm).
- Cho ăn một con: chạm rồng → Cho ăn (2 chạm). Số lượng mặc định = đủ tới no 100 hoặc hết thức ăn khả dụng (giữ phần dự trữ theo `respect_food_reserve`).
- `INSUFFICIENT_FOOD`: toast "Không đủ thức ăn khả dụng" + nút "Thu hoạch" nếu nông trại có hàng.

## F-06 — Ấp trứng

~~~mermaid
flowchart LR
  A[Việc cần làm: Ô ấp trống] --> B[hatch] --> C[chọn trứng → preview] --> D[Ấp] --> E[ô chạy, giờ xong]
  E -->|xong| F[Việc cần làm: Nhận] --> G[Nhận rồng] --> H[hatch_reveal] --> I[Đặt tên / Về đảo]
  D -->|DRAGON_CAP_FULL| X[Sở hữu đầy; giữ trứng, xem mốc HQ tiếp]
~~~

`PREVIEW_EXPIRED`: tự gọi lại preview, hiện "Thông tin đã thay đổi, hãy xem lại" ngay trên thẻ, giữ nguyên lựa chọn.

## F-07 — Lai tạo

Hồ sơ rồng → Lai tạo (bố đã chọn sẵn) → chọn mẹ → xem trước tự tải → Bắt đầu lai → xác nhận. 6 chạm từ đảo (chạm rồng, Hồ sơ, Lai tạo, chọn mẹ, Bắt đầu, Xác nhận). Lỗi điều kiện (`AGE_LOCKED`, `KINSHIP_BLOCKED`, `BIOLOGY_LOW`, `EGG_CAP_FULL`) được báo **trước** khi chạm nhờ làm mờ ứng viên; server vẫn kiểm lại.

## F-08 — Tiến hóa

Chạm rồng → Hồ sơ → tab Tiến hóa → chọn nhánh (xem trước tự tải) → Tiến hóa → Xác nhận (6 chạm; 5 nếu chỉ có một nhánh vì nhánh chọn sẵn). Khi xong: Việc cần làm → Nhận → `hatch_reveal` dạng tiến hóa.

## F-09 — Kỹ năng

Học: Hồ sơ → Kỹ năng → chọn cuộn sách → Học (4). Trang bị: chạm ô → chạm kỹ năng (2 trong màn). Nâng cấp: chọn kỹ năng → Nâng cấp (xem trước tự tải) → Xác nhận nếu có tỷ lệ < 100%.

## F-10 — Trang bị và cường hóa

Hồ sơ → Trang bị → chạm ô → chọn món (so sánh hiện ngay) → Mặc (5). Cường hóa: chọn món → Cường hóa → hộp giá/tỷ lệ → Xác nhận → kết quả (thành công: số tăng chạy; trượt: "Chưa thành công. Bảo hộ sau {n} lần.").

## F-11 — PvE

~~~mermaid
flowchart LR
  I((island)) -->|PvE| M[pve] -->|chọn màn| P[pve_prep: đội lần trước] -->|Đánh| W{battle.resolve}
  W -->|ok| R[battle_replay] -->|hết / Bỏ qua| S[pve_result]
  S -->|Đánh lại| P
  S -->|Màn kế| P
  S -->|Về đảo| I
  W -->|LINEUP_INVALID / DRAGON_INELIGIBLE| P
  W -->|VERSION_MISMATCH| U[Đồng bộ cấu hình rồi thử lại 1 lần tự động]
~~~

Đánh lại đội cũ: PvE → màn → Đánh = 3 chạm. Mất mạng sau khi gửi: kết nối lại hỏi kết quả theo `request_id`; trận không bị đánh hai lần.

## F-12 — Nhận thưởng

Nhiệm vụ → Nhận tất cả (2). Hộp thư → Nhận tất cả (2). Kết quả gom vào một `reward_popup` (C-18), không một popup cho mỗi thư.

## F-13 — Liên kết tài khoản

`link_reminder` → Liên kết → chọn Google → (OS đăng nhập) → xong: toast + quà (3 chạm). Xung đột: hai thẻ → chọn → gõ "GIỮ" / giữ 3 giây (thêm 3). Theo D01-Detail §2.3.

## F-14 — Xóa tài khoản

Cài đặt → Tài khoản → Xóa tài khoản → đọc → gõ "XÓA" → Xác nhận (5 chạm + gõ). Đăng xuất về `boot`. Đăng nhập lại trong 7 ngày: hộp "Tài khoản đang chờ xóa. Hủy xóa?" (Hủy xóa / Tiếp tục xóa). Theo [D23-Server-Detail](../03-Tech/D23-Server-Detail.md).

## F-15 — Tuân thủ `vn`

~~~mermaid
flowchart TD
  A[Đang chơi, dưới 18] -->|mỗi 30 phút| B[toast "Bạn đã chơi 30 phút"]
  A -->|còn 5 phút| C[toast + đồng hồ nhỏ cạnh avatar]
  A -->|hết 60 phút| D[playtime_limit: lưu, liệt kê việc đang chạy, giờ mở lại]
  D --> E[Đóng game; đăng nhập lại trước giờ mở → thẳng playtime_limit]
~~~

Không khóa giữa trận phát lại: nếu hết giờ khi đang phát lại, cho xem hết trận (kết quả đã có), rồi mới hiện `playtime_limit`.

## F-16 — Mất mạng

| Thời gian mất | Người chơi thấy | Thao tác |
|---|---|---|
| 0–2 giây | Không gì | Thao tác đang chờ tiếp tục chờ |
| 2–30 giây | Banner vàng "Đang kết nối lại…" ở trên | Xem được; nút ghi khóa với nhãn "Chờ mạng" |
| > 30 giây | `offline_full`: "Mất kết nối" + **Thử lại** | Giữ màn cũ phía sau mờ |
| Có mạng lại | Banner xanh "Đã kết nối" 2 giây; đồng bộ revision | Thao tác chưa có receipt gửi lại cùng `request_id` |

## F-17 — Phiên bị thay

Máy A nhận `SESSION_REPLACED` → `session_replaced` (L5, khóa tất cả) → **Vào lại trên máy này** → `boot` (máy B bị thay). Không mất công việc nào (D21.37).

## F-18 — Hành trình đảo

~~~mermaid
flowchart LR
  I((island)) -->|Nhiệm vụ| Q[quest] -->|tab Hành trình| S[story]
  S -->|dòng nhận được| C{story.claim} -->|ok| D[NPC nói lời hoàn thành → C-18]
  S -->|dòng đang làm: Đi tới| G[điểm vào sâu theo progress_event_id]
  C -->|ALREADY_CLAIMED| R[làm mới dòng, hiện ✓]
~~~

Nhận: Nhiệm vụ → Hành trình → Nhận = 3 chạm. Không có hộp xác nhận (xem [chốt](screens/README.md#3-các-điểm-đã-chốt)). Việc cần làm có dòng "Hành trình có thưởng" đưa thẳng tới chương có thưởng (2 chạm).

## F-19 — Chế tạo

Chạm Nhà chính → Chế tạo → chọn công thức (xem trước tự tải) → Chế tạo → Xác nhận = 5 chạm; từ thẻ thiếu vật phẩm (C-16) → "Chế tạo" mở sẵn công thức = 3 chạm. `PREVIEW_EXPIRED` → tải lại tại chỗ. `INSUFFICIENT` → dòng thiếu tô đỏ, nút khóa. Đặc tả: [S28](screens/S28-craft.md).

## F-20 — Dọn chướng ngại, mở rộng đảo, lát đường

- Dọn: chạm cây đổ/đá → panel nhỏ (giá, thời gian, thưởng) → Dọn = 2 chạm; không cần thợ.
- Mở rộng: chạm vùng mờ ở mép đảo → panel (cấp NC cần, giá) → Mở rộng → Xác nhận = 3 chạm.
- Đường: Xây → tab Đường → chạm hoặc kéo qua các ô (10 vàng/ô, trừ khi thả tay) → Xong. Đặc tả: [S20](screens/S20-island.md), [S24](screens/S24-build-placement.md).

## F-21 — Đổi chuyên môn công trình

Chạm công trình → tab Chuyên môn → chọn thẻ khác (giá 20% giá nâng cấp, 2 hoặc 6 giờ) → Đổi chuyên môn → Xác nhận = 5 chạm. Lần chọn đầu miễn phí, tức thời (4 chạm). Chuyên môn cũ chạy tới khi đổi xong. Đặc tả: [S23 §7](screens/S23-building.md#7-tab-chuyên-môn).

## F-22 — Thả rồng

Chạm rồng → Hồ sơ → ⋯ → Thả về tự nhiên → hộp C-15 (thức ăn, vàng nhận về; "Codex và phả hệ vẫn giữ") → **giữ nút 2 giây**. Rồng đang làm việc, đi xa, tiến hóa hay là rồng đại diện: mục ⋯ khóa với lý do. Đặc tả: [S32](screens/S32-dragon-profile.md).

## F-23 — Khi bạn vắng mặt

Mở game sau > 4 giờ → đảo dựng xong → hộp "Khi bạn vắng mặt" (3 dòng) → **Thu hoạch tất cả** = 1 chạm → hộp đóng, số bay về HUD. Không có dòng nào thì không hiện hộp. Đặc tả: [S13](screens/S13-welcome-back.md).

## F-24 — Trị thương (module thí nghiệm, tắt)

Chạm rồng → Hồ sơ → Trị thương (chỉ hiện khi đủ điều kiện) → chỉnh số điểm → Trị thương = 4 chạm. Hộp luôn hiện "Hồi tự nhiên miễn phí: đầy sau {t}" trước giá. Hết lượt hôm nay hoặc đang chờ 4 giờ: nút khóa với giờ mở lại.

## F-25 — Nghiên cứu (P2)

~~~mermaid
flowchart LR
  I((island)) -->|Học viện| R[research] -->|chọn nút| D[thẻ chi tiết] -->|Nghiên cứu| C[confirm_cost] --> S{research.start}
  D -->|slot bận: Đặt trước| Q{research.queue}
  S -->|SLOT_BUSY| D
  S -->|PREREQ_MISSING| P[nhảy tới nút tiền đề]
  Q -->|xong job trước, thiếu tài nguyên| B[slot "Bị chặn · thiếu x"]
~~~

Bắt đầu: chạm Học viện → Nghiên cứu (mở cây) → nút → Nghiên cứu → Xác nhận = 5 chạm; đặt trước 4 chạm (không xác nhận).

## F-26 — Viễn chinh (P2)

~~~mermaid
flowchart LR
  I((island)) -->|Quần đảo| W[world_map] -->|chạm điểm| P[panel điểm] -->|Gửi đoàn| E[expedition: chọn loại, rồng] --> V{mission.preview}
  V -->|đường, ETA, sức tải| X[Xuất phát → xác nhận] --> S{mission.start}
  S -->|ROUTE_BLOCKED / NODE_OCCUPIED| P
  S -->|ok| T[chip đoàn: đi → làm → về]
  T -->|xong| C[Nhận hàng]
~~~

Gửi đoàn: Quần đảo → điểm → Gửi đoàn → chọn rồng → Xuất phát → Xác nhận = 6 chạm; lần sau đoàn cũ nạp sẵn (5). Nhận hàng: Việc cần làm → Nhận (2).

## F-27 — Phòng thủ và đột kích (P3)

- Phòng thủ: Phòng thủ → tab bố cục → gán hộ vệ → Lưu bố cục (4); đổi bố cục đang dùng thêm Xác nhận, chờ 24 giờ cho lần sau.
- Đột kích: Quần đảo → Đột kích → chọn đối thủ (5 thẻ) → chuẩn bị (đội cũ nạp sẵn) → Đột kích → Xác nhận (6) → phát lại → kết quả. `SHIELD_ACTIVE` khi vừa chọn: thẻ chuyển xám, tự làm mới khi hết 60 giây.

## F-28 — Liên minh (P3)

Trợ giúp: Liên minh → tab Trợ giúp → Giúp tất cả (3; 2 nếu từ dòng Việc cần làm). Đóng góp: tab Dự án → Đóng góp → số lượng → Xác nhận (4). Chưa liên kết tài khoản: chạm Liên minh mở hộp yêu cầu liên kết (F-13), không vào được màn.

## F-29 — Chợ (P3)

Mua: Chợ → chọn tin → số lượng (xem trước tự tải) → Mua → Xác nhận (5). Bán: tab Bán → tài nguyên → số lượng + giá → Đăng → Xác nhận (5). `PRICE_CHANGED`: hộp hiện giá mới, cần xác nhận lại.

## F-30 — Giải đấu mùa (P3, module tắt)

Đăng ký (giai đoạn đăng ký): Giải đấu → tích đồng ý chung kết tự động → Đăng ký → Xác nhận (4). Vòng loại: Giải đấu → Thách đấu → Xác nhận (3) → phát lại → kết quả. Không có đối thủ hợp lệ: không trừ lượt, báo "Chưa có đối thủ, thử lại sau".

## F-31 — Sự kiện có thời hạn

Banner đầu phiên → chạm → `events` → Nhận mốc (2). Hết hạn: 7 ngày nhận nốt, sau đó tự vào hộp thư; không có mất mát.



ROSTER_V1: active full không chặn hatch, claim vào preserved; chỉ owned cap chặn admission mới. Swap rồng active idle với preserved bằng một mutation, không tự thả.
