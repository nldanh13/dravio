# S38 · `evolve` — Tiến hóa (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 C10](../UX08-Element-Inventory.md#c10-evolve--w11). Hình: [W11](../wireframes/W11.png), [W29](../wireframes/W29.png). Luật: [D08-Detail](../../01-Gameplay/D08-Evolution-Detail.md), D21.20, `evolution_rules.json`.

## 1. Luật hiển thị lấy từ dữ liệu
| Mục | Giá trị |
|---|---|
| Bậc | E1 (cấp 15) · E2 (30) · E3 (42) · EX (45) + điều kiện tuổi, thời đại, locus, huyết thống |
| Giá/thời gian | E1 1.500 🍖 + 1.000 ● · 4 giờ; E2 12.000 + 6.000 + 200 ⬢ · 12 giờ; E3 80.000 + 50.000 + 1.500 + 1 Vảy cổ · 24 giờ; EX 200.000 + 120.000 + 4.000 + 3 Vảy cổ + vật phẩm nhánh · 48 giờ |
| Thành công | E1–E3 100%; EX 40% → +10 điểm mỗi lần trượt → 100% ở lần 7 |
| Đang chạy | 1 mỗi tài khoản; hàng chờ 1 (tối đa 3 qua nghiên cứu) |
| Tăng tốc | **Không có** (D08.30) |
| Lượt | 3 nền, tối đa 6 (Tinh hoa Tiến hóa; tối đa +1 bằng ◇ 300) |
| Giữ | Cấp, EXP, kỹ năng, kích thước; trần cấp +2 |
| Hủy / EX trượt | Hoàn 50% tài nguyên, 100% vật phẩm; không tốn lượt |
| Đổi nhánh | 50% giá bậc, 12 giờ, chờ 7 ngày, tốn 1 lượt |
| Hoàn nguyên | 25% giá + 1 Đá hoàn nguyên, 6 giờ, chờ 7 ngày, không tốn lượt |

## 2. Bố cục
Thanh trên: ← · "Tiến hóa · {rồng}" · "Lượt còn {n}/{max}" · ×. Hàng trên: cây nhánh ngang (thẻ 56 dp cao). Giữa trái: mô hình trước → sau (kéo xoay cả hai đồng thời). Phải: khối yêu cầu và chi phí. Nút chính DP.

## 3. Cây nhánh
Thẻ mỗi nhánh: tên nhánh, chip vai trò (Chiến đấu/Phòng thủ/Hỗ trợ/Khám phá/Sản xuất), trạng thái: **đã đạt ✓** · **đang chọn** (viền vàng) · **mở** · **khóa 🔒** (chạm → danh sách điều kiện thiếu). EX có viền tím và chip "40% · có bảo hộ".

## 4. Khối phải (từ `evolution.preview`)
1. **Yêu cầu** ✓/✕: cấp, tuổi, thời đại, locus, huyết thống, vật phẩm (✕ chạm được → nguồn).
2. **Thay đổi:** bảng chỉ số trước → sau theo nhánh (ví dụ Chiến đấu: Tấn công +16%); nguyên tố giữ/thêm/thay; trần cấp +2.
3. **Giữ nguyên:** "cấp, EXP, kỹ năng, kích thước" (dòng cố định).
4. **Chi phí, thời gian.** Dòng "Không thể tăng tốc sau khi bắt đầu".
5. **Xác suất** (chỉ EX): "Lần này 60% · đã trượt 2 · chắc chắn ở lần 7"; trượt thì "hoàn 50% tài nguyên, 100% vật phẩm, không tốn lượt".
6. **Lượt:** "Dùng 1 lượt · còn 4 → 3"; khi hết: "Hết lượt · Thêm lượt" (hộp: dùng Tinh hoa, hoặc ◇ 300 nếu chưa dùng).

## 5. Nút chính theo trạng thái
| Trạng thái | Nút | Thao tác |
|---|---|---|
| `locked` | "Chưa đủ điều kiện" (khóa) | — |
| Đủ, không có tiến hóa khác chạy | **Tiến hóa** → `confirm_cost` | `UI_evolve_confirm` |
| Đủ, đang có tiến hóa khác | **Xếp hàng** (đặt trước 100%) | `UI_evolve_confirm` vào hàng chờ |
| `active` | Thanh tiến độ + giờ xong; ⋯ **Hủy** (C-15 "Hoàn 50% tài nguyên, 100% vật phẩm") | thao tác hủy mới `UI_evolve_cancel` |
| `ready` | **Nhận** | `UI_evolve_claim` → `hatch_reveal` dạng tiến hóa |
| `failed` (EX) | Thẻ "Lần này chưa thành. Bảo hộ {k}/7" + **Thử lại** | — |
| `pity` | Như đủ, với xác suất tăng | — |

Menu ⋯ ngoài lúc chạy: **Đổi nhánh** · **Hoàn nguyên** (hai hộp riêng, đều có chờ 7 ngày hiện rõ). Thao tác mới: `UI_evolve_change_branch`, `UI_evolve_revert`, `UI_evolve_add_attempt`.

## 6. Câu chữ
`ui.evo.keep` "Giữ nguyên: cấp, EXP, kỹ năng, kích thước" · `ui.evo.no_speedup` "Không thể tăng tốc sau khi bắt đầu" · `ui.evo.attempts` "Lượt còn {n}/{max}" · `ui.evo.ex_chance` "Lần này {p}% · đã trượt {k} · chắc chắn ở lần 7" · `ui.evo.fail` "Lần này chưa thành. Hoàn 50% tài nguyên và toàn bộ vật phẩm. Không tốn lượt."

## 7. Trường hợp biên
1. Rồng bị gán vào việc khi đang ở màn này: nút đổi "Rồng đang bận · Gọi về".
2. Mục hàng chờ bị chặn (thiếu tài nguyên): hiện "Bị chặn · thiếu {x}" theo pattern C-12; tự chạy lại khi đủ.
3. Sinh học đóng băng trong lúc tiến hóa: hồ sơ rồng hiện "Đang tiến hóa — no không giảm".

## 8. Chấp nhận
1. Không có nút tăng tốc hay nút kim cương thay điều kiện.
2. Dòng "Giữ nguyên" luôn hiện trước khi xác nhận.
3. EX trượt không trừ lượt và hiện đúng xác suất lần kế.
