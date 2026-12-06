# S85 · `lineup_inspect` — Xem đội hình người khác (P3, đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Luật: D14.03, D14.17, D14.41 (báo cáo cho biết đội đối phương, không dữ liệu riêng), D13 (5 vị trí), `tournament_rules.json` (đội hình chụp), `pvp_rules.json`. Thao tác: `UI_lineup_inspect_open`, `UI_lineup_inspect_dragon`.

## 1. Khi nào có

| Ngữ cảnh | Đội hình được xem | Nguồn |
|---|---|---|
| Chuẩn bị đột kích (S80 bước 2) | Hộ vệ của đảo đối thủ **tại snapshot** | `raid.preview` |
| Báo cáo phòng thủ / đột kích (hộp thư tab Báo cáo) | Đội tấn công hoặc hộ vệ đã gặp | `battles.report` |
| Giải đấu: chọn đối thủ, bảng đấu (S82) | Đội hình đã chụp của đối thủ | `tournament.lineup_snapshot` |
| Boss liên minh, bảng đóng góp (S73) | Đội của thành viên đã đánh | `alliance.boss_log` |
| Phát lại trận (S42) | Hai đội | log trận |

Không có lối xem đội hình của người lạ ngoài các ngữ cảnh trên. Đội hình luôn là **ảnh chụp** gắn với trận hoặc giải, không phải trạng thái hiện tại của rồng người kia.

## 2. Luật hiển thị

| Được hiện | Không hiện |
|---|---|
| 5 vị trí: loài, hình thái, cấp, độ hiếm (chữ), nguyên tố chủ + phụ, biểu tượng 5 kỹ năng đang trang bị + cấp, biểu tượng 3 trang bị (độ hiếm + cấp cường hóa), sức mạnh đội | Gen, chỉ số sinh học, tuổi chính xác, chỉ số phụ của trang bị, pity, tên riêng do người chơi đặt (chỉ hiện ở ngữ cảnh bạn bè/hội) |
| Chiến thuật mục tiêu (ở giải đấu, vì là luật công khai của trận) | Việc rồng đang làm ở đảo |

## 3. Bố cục (W73)

L3 toàn màn, khung K5. Thanh trên: ← · "Đội hình của {tên}" · ngữ cảnh ("Giải Lửa Đỏ · vòng 3", "Báo cáo 06/12 14:20") · ×.
Giữa: 5 thẻ vị trí 220 × 280 dp cùng bố cục với `prep.pos` (S41) để người chơi so được bằng mắt. Phải 560 dp: khối "So với đội của bạn" (tùy chọn) và khối khắc chế.

```
┌ ← Đội hình của Hạ Vy · Giải Lửa Đỏ · vòng 3                         × ┐
│ [Avatar] Hạ Vy  Cấp 32 · [Thẻ hội]        Sức mạnh đội 18.420         │
│ ┌──1──┐ ┌──2──┐ ┌──3──┐ ┌──4──┐ ┌──5──┐   │ Khắc chế                 │
│ │ mô  │ │     │ │     │ │     │ │     │   │ Đội này mạnh Lửa, yếu    │
│ │ hình│ │     │ │     │ │     │ │     │   │ Nước. 3/5 rồng Lửa.      │
│ │Cấp30│ │     │ │     │ │     │ │     │   │ ─────────────────────── │
│ │🔥🌿 │ │     │ │     │ │     │ │     │   │ So với đội của bạn  [▾]  │
│ │◇◇◇◇◇│ │     │ │     │ │     │ │     │   │ Bạn 16.900 · Họ 18.420   │
│ └─────┘ └─────┘ └─────┘ └─────┘ └─────┘   │                          │
│ Chiến thuật: Gần nhất                      [Chuẩn bị đội của tôi]     │
└───────────────────────────────────────────────────────────────────────┘
```

## 4. Phần tử

| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `lineup.owner` | C-04 nhỏ + chữ | Avatar, tên, cấp, thẻ hội | 48 | trên trái | — | `player_card` |
| `lineup.power` | chữ số | "Sức mạnh đội {n}" | 18 sp | trên phải | — | Giữ: giải thích cách tính |
| `lineup.pos[0..4]` | thẻ | Mô hình nhỏ (ảnh chân dung), loài, "Cấp {n}", chip nguyên tố, viền độ hiếm, 5 ô kỹ năng 32 dp, 3 ô trang bị 32 dp | 220 × 280 | giữa | trống ("Trống") · có | `UI_lineup_inspect_dragon` → `dragon_inspect` |
| `lineup.tactics` | chữ | "Chiến thuật: {tên}" | 16 sp | dưới | Ẩn khi ngữ cảnh không công khai | — |
| `lineup.counter` | thẻ | Tóm tắt khắc chế bằng chữ + biểu tượng nguyên tố (không chỉ dựa màu) | 560 rộng | phải | — | — |
| `lineup.compare` | thẻ gập | So sức mạnh và nguyên tố với đội đã lưu gần nhất của mình cho cùng ngữ cảnh | 560 rộng | phải | Gập mặc định | Mở/gập |
| `lineup.prepare` | C-01 | "Chuẩn bị đội của tôi" | 64 | DP | Ẩn ở báo cáo, phát lại | Về màn chuẩn bị của ngữ cảnh (S80 bước 2 / S82 đội hình) |

## 5. Luồng và trạng thái

`UI_lineup_inspect_open` (`context`, `ref_id` = `battle_id` / `snapshot_id` / `preview_id`) → khung xương → điền. Đội hình của trận cũ hơn thời hạn lưu báo cáo: "Báo cáo đã hết hạn lưu".
Lỗi: `TARGET_INVALID` (trận/snapshot không còn), `PREVIEW_EXPIRED` (đột kích: tìm lại đối thủ), `OFFLINE`.

## 6. Dữ liệu

`lineup.get_public(context, ref_id)` → `owner {player_ref, display_name, avatar_model, leader_level, alliance_tag?}`, `power`, `tactics?`, `slots[5] {species_id, form_id, level, rarity, element_primary, element_secondary[], skills[5] {skill_id, level}, gear[3] {definition_id, rarity, enhance}}`, `snapshot_at`.
Mô hình và tên lấy từ catalog (`C:dragons`, `C:evolutions`, `C:skills`, `C:equipment`), không gửi chuỗi tên từ máy chủ.

## 7. Chấp nhận

1. Vị trí và kích thước thẻ trùng `prep.pos` để người chơi so được.
2. Phản hồi không có trường gen, sinh học, chỉ số phụ trang bị (kiểm bằng schema).
3. Ghi rõ thời điểm chụp ("Đội hình lúc {giờ}") ở mọi ngữ cảnh.
