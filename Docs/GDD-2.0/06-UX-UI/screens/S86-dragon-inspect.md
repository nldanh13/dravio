# S86 · `dragon_inspect` — Xem rồng của người khác (P3, đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Luật: D01-Detail §9 (hồ sơ công khai không có rồng chi tiết), D07 (gen ẩn không rời máy chủ), D14.41, D17.28. Thao tác: `UI_lineup_inspect_dragon`, `UI_dragon_inspect_codex`.

Đây là hồ sơ rồng **chỉ đọc, rút gọn**. Chỉ mở được từ một ngữ cảnh có đội hình (S85) hoặc từ hợp đồng lai/chợ (S74, khi người bán chọn công khai). Không có lối mở từ hồ sơ người chơi (S84), để hồ sơ công khai không thành nơi soi đàn rồng của người khác.

## 1. So với hồ sơ rồng của mình (S32)

| Phần | Hồ sơ của mình (S32) | `dragon_inspect` |
|---|---|---|
| Mô hình 3D xoay | Có | Có (cùng LOD, không hoạt ảnh nhàn rỗi dài) |
| Loài, hình thái, độ hiếm, nguyên tố | Có | Có |
| Cấp | Có + XP | Chỉ cấp |
| Giai đoạn tuổi | Có | Có (Sơ sinh/Thiếu niên/Trưởng thành), không thời gian |
| Sinh học (no, năng lượng, sức khỏe) | Có | **Không** |
| Chỉ số chiến đấu | 6 chỉ số chi tiết | **Một số "Sức mạnh"** |
| Gen | Gen đã biết | **Không** (trừ hợp đồng lai: gen người bán chọn công khai, D07.45) |
| Bố mẹ, phả hệ | Có | Không |
| Kỹ năng | Ô, cấp, chi tiết | Ô + cấp; chạm xem mô tả **chung** của kỹ năng (catalog) |
| Trang bị | Đầy đủ | Độ hiếm, cấp cường hóa; không chỉ số phụ, không ngọc |
| Tiến hóa | Nhánh, lượt | Chỉ bậc hiện tại (E1…EX) |
| Tên riêng | Có | Chỉ khi là bạn bè/cùng hội; còn lại tên loài |
| Nút thao tác | Cho ăn, lai, tiến hóa… | **Không có**; chỉ "Xem trong Codex" |

## 2. Bố cục (W74)

L3, khung K4 bỏ cột tab dọc: mô hình 248 × 312 bên trái; phải là một khối cuộn duy nhất (không chia tab, vì ít dữ liệu).

| Mã | Loại | Nội dung | Cỡ | Vị trí | Trạng thái | Khi chạm |
|---|---|---|---|---|---|---|
| `dinsp.top` | thanh trên | ← · "{tên loài}" · "của {tên chủ}" · × | 72 | trên | — | Back / đóng |
| `dinsp.model` | mô hình | Rồng đúng hình thái, tuổi, skin | 248 × 312 | trái | Asset chưa tải: hình bóng | Kéo xoay |
| `dinsp.prev` / `dinsp.next` | C-02 | ‹ › qua rồng khác **trong cùng đội hình** | 48 | hai bên mô hình | Ẩn khi mở từ chợ | — |
| `dinsp.identity` | chip + chữ | Nguyên tố · loài · độ hiếm (chữ) · giai đoạn tuổi · "E{bậc}" | 16 sp | phải trên | — | Chip: chú giải |
| `dinsp.level` | chữ | "Cấp {n}" | 18 sp | phải | — | — |
| `dinsp.power` | chữ số | "Sức mạnh {n}" | 18 sp | phải | — | Giữ: "Sức mạnh gộp cấp, chỉ số, kỹ năng và trang bị" |
| `dinsp.skills` | 5 ô | Biểu tượng + cấp | 64 | phải | Trống: viền đứt | Thẻ mô tả kỹ năng từ catalog (giá trị theo cấp hiển thị) |
| `dinsp.gear` | 3 ô | Biểu tượng, viền độ hiếm, "+{cường hóa}" | 64 | phải | Trống · khóa theo cấp | Tên món (không chỉ số phụ) |
| `dinsp.genes` | lưới chip | Chỉ ở hợp đồng lai: gen người bán công khai | 48 | phải | Ẩn ở mọi ngữ cảnh khác | Giữ: mô tả gen |
| `dinsp.codex` | C-01b | "Xem trong Codex" | 48 | DP | Loài mình chưa biết: vẫn mở, codex chuyển sang "đã thấy" | `UI_dragon_inspect_codex` → `codex?species=` |

## 3. Luồng

Mở từ `lineup.pos[i]` → dữ liệu đã có trong phản hồi đội hình (S85 §6), **không gọi mạng thêm** trừ khi cần gen ở hợp đồng lai (`market.contract_public_genes`).
Xem rồng loài mình chưa gặp ghi nhận codex "đã thấy" (máy chủ ghi khi trả đội hình; không tạo lệnh ghi riêng từ client).

## 4. Chấp nhận

1. Không có nút nào gây thay đổi tài sản.
2. Sinh học, phả hệ, chỉ số phụ không hiện ở bất kỳ ngữ cảnh nào.
3. ‹ › chỉ đi trong đội hình đang xem.
