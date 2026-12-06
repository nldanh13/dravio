# S36 · `hatch` và S39 · `hatch_reveal` — Ấp trứng (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 C7, C8](../UX08-Element-Inventory.md#c7-hatch--w09). Hình: [W09](../wireframes/W09.png), [W33](../wireframes/W33.png). Kho trứng: [UX09 §2](../UX09-Storage-Inventory.md#2-kho-trứng-và-ô-ấp). Luật: [D07-Detail §6](../../01-Gameplay/D07-Genetics-Detail.md), `egg_storage_rules.json`, D21.19.

## 1. Luật hiển thị lấy từ dữ liệu
| Mục | Giá trị |
|---|---|
| Thời gian ấp | 30 phút × hệ số độ hiếm (1/2/4/8/16/24/32) × hệ số cỡ (1/1,5/2), chặn 30 phút–24 giờ; trứng tân thủ 7 giây |
| Ô ấp | 1 ban đầu; +1 nghiên cứu "Slot ấp thứ hai" (Rồng II); +1 "Slot ấp thứ ba" (Rồng IV). **Chốt: tối đa 3 ô** theo `egg_storage_rules.json` (`max_hatch_slots: 3`). D07-Detail §6.2 còn dòng "Tổ rồng cấp 15 và 25" (tổng 5); UI không vẽ ô 4–5. Cần sửa D07-Detail §6.2 cho khớp |
| Kho trứng | 6 → 26 |
| Active đầy | Vẫn ấp/nhận nếu owned còn chỗ; claim vào khu bảo tồn |
| Thông tin trứng trước khi nở | Loài (trứng hoang/PvE) hoặc "?" (trứng lai), độ hiếm, cỡ, thời gian |

## 2. Bố cục
Thanh trên: ← · "Ấp trứng" · "Đàn 12/20 · Kho trứng 4/8" · ×. Hàng trên: ô ấp (120 × 96 dp mỗi ô). Hàng dưới: kho trứng cuộn ngang (64 dp mỗi trứng) + nút sắp xếp. Phải dưới: thẻ trứng đang chọn (loài/họ, độ hiếm, cỡ, thời gian, nguồn). Nút chính DP: **Ấp**.

## 3. Ô ấp — các trạng thái
| Trạng thái | Hiện | Chạm |
|---|---|---|
| Trống | Viền đứt "+ Ô trống" | Chọn ô này làm đích |
| Đang ấp | Trứng, vòng tiến độ, "12:40"; trứng rung nhẹ 5 giây cuối | Thẻ chi tiết + **Tăng tốc** (vật phẩm, nếu loại tăng tốc áp cho ấp) |
| Xong | Trứng nứt sáng, nút **Nhận rồng** | `UI_hatch_claim` |
| Xong nhưng active đầy | Nhận rồng | Rồng vào bảo tồn; honor owned reservation |
| Khóa | Ổ khóa + nguồn mở ("Nghiên cứu Rồng II") | Toast |

## 4. Luồng ấp
1. Chọn trứng trong kho (viền vàng) → thẻ phải tự gọi `UI_hatch_preview` (khung xương tải ≤ 300 ms).
2. Ấp vào ô trống đầu tiên, hoặc ô người chơi đã chọn.
3. Nút **Ấp** → `UI_hatch_start` (không cần xác nhận: không tốn tài nguyên).
4. `PREVIEW_EXPIRED` → tải lại xem trước tại chỗ, giữ lựa chọn.

## 5. `hatch_reveal`
| Giây | Hình | Ghi chú |
|---|---|---|
| 0–1,5 | Trứng rung, vết nứt lan | Bỏ qua sau 0,5 giây |
| 1,5–2,5 | Vỏ vỡ, ánh sáng màu nguyên tố | Giảm chuyển động: mờ dần thẳng tới kết quả |
| 2,5–3 | Rồng non hiện, quay về camera, kêu | Âm theo hồ sơ loài |
| Kết quả | Thẻ: tên loài, độ hiếm (chữ), nguyên tố, họ; chip "Mới trong Codex" nếu lần đầu | Không hiện chỉ số ẩn; khoảng tiềm năng ("Tấn công 4–8") theo D07-Detail §7 |

Nút: **Đặt tên** (hộp nhập, gợi ý tên ngẫu nhiên) · **Về đảo** (chính) · **Xem hồ sơ**. Thao tác mới: `UI_dragon_rename`.

## 6. Trạng thái màn
`empty` (kho trống: "Chưa có trứng. Trứng kiếm từ PvE lần đầu thắng và lai tạo." + Tới PvE) · `active` · `ready` · `cap_full`.

## 7. Câu chữ
`ui.hatch.caps` "Sở hữu {a}/{b} · Hoạt động {active}/{active_cap} · Kho trứng {c}/{d}" · `ui.hatch.start` "Ấp" · `ui.hatch.claim` "Nhận rồng" · `ui.hatch.cap_full` "Sức chứa sở hữu đã đầy ({a}/{b}). Trứng vẫn an toàn." · `ui.reveal.new_codex` "Mới trong Codex".

## 8. Chấp nhận
1. Ấp trứng từ Việc cần làm ≤ 3 chạm.
2. Active đầy vẫn ấp và nhận bảo tồn; chỉ owned + pending hatch reservations đầy mới khóa Ấp, không khóa claim đã reserve. Trứng không mất, không gợi ý thả.
3. Hoạt cảnh nở bỏ qua được và không quá 3 giây.


ROSTER_V1: preview hiển thị đích dự kiến, server quyết định active/preserved khi claim; nếu cap giảm vẫn honor reservation. [Đặc tả](../../01-Gameplay/D05-Dragon-Roster-Preservation.md).
