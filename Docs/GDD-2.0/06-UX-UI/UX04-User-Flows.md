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
  D -->|DRAGON_CAP_FULL| X[Nút khóa + lý do + "Nâng Tổ rồng"]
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
