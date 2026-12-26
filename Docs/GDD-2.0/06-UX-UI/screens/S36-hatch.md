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
Lớp phủ toàn màn, nền tối 65% chặn mọi chạm xuống dưới. Chỉ mở sau biên nhận `UI_hatch_claim` thành công. Tổng 2,5 giây, nhịp nằm ở `HatchRevealPlan`.

| Giây | Hình | Ghi chú |
|---|---|---|
| 0–1,2 | Trứng giữa màn lắc đúng 2 nhịp, vết nứt hiện ở nhịp sau | Chạm bất kỳ đâu hoặc Back: tua thẳng tới kết quả |
| 1,3–1,8 | Vỏ vỡ, ánh vàng ấm bung một lần, chân dung rồng con hiện giữa màn | Âm nở + rung; 0,35 giây sau là âm chúc mừng |
| 1,8–2,5 | Chân dung nhường sang trái, thẻ thông tin rồi hàng nút hiện | Vết nứt của Epic trở lên mang màu độ hiếm |
| Kết quả | Tên loài, độ hiếm (chữ), chip nguyên tố có biểu tượng, "Mới trong Sách rồng" nếu lần đầu, nơi rồng vào (Đàn hoạt động / Khu bảo tồn), họ; rồng lai thêm cha mẹ và tối đa 3 gen đã lộ | Không hiện chỉ số ẩn. Đích lấy từ biên nhận, không tự suy |

**Loài lần đầu có (chủ dự án yêu cầu 2026-12-26).** Thay bảng trên bằng cảnh ra mắt khoảng 6 giây theo [AN12 §8.2](../../07-Animation/AN12-Life-Social-Clips.md), chạm để tua bất cứ lúc nào. Trời, hạt và cảnh sau lưng rồng theo chín nguyên tố; mốc giây nằm ở `Debut`. 0–2,3: hạt bị hút vào trứng, trứng lắc ba nhịp · 2,3: vỏ vỡ, bóng đen hiện ra · 3,05: lên màu từ chân · 3,7: rồng cất tiếng, tên loài và số loài đã có hiện lớn · 5,3: nhường chỗ cho thẻ. Loài đã có vẫn dùng bản 2,5 giây.

Giảm chuyển động: bỏ trứng, lắc và chớp sáng, vào thẳng kết quả và chỉ mờ dần 0,15 giây.

Nút: **Về đảo** (phụ) · **Xem rồng** (chính, mở hồ sơ rồng vừa nở, kể cả rồng ở Khu bảo tồn). Lai tiếp, tab Gen và Nuôi rồng đi từ màn Ấp trứng hoặc hồ sơ.

**Đặt tên (từng chặn, đã duyệt).** `UI_dragon_rename` / `dragon.rename` chỉ là tên đề xuất trong `ux_action_additions.json` (trạng thái `ux_decision_pending_gsd_import`), chưa có trong `screen_actions.json`, wire V4 hay máy chủ. Client không vẽ ô đặt tên cho tới khi action được duyệt. **Đã duyệt 2026-12-24 (chủ dự án):** đổi tên miễn phí, không giới hạn lần, 3–16 ký tự như tên thủ lĩnh, để trống là tên loài; mở từ hồ sơ rồng (S32).

## 6. Trạng thái màn
`empty` (kho trống: "Chưa có trứng. Trứng kiếm từ PvE lần đầu thắng và lai tạo." + Tới PvE) · `active` · `ready` · `cap_full`.

## 7. Câu chữ
`ui.hatch.caps` "Sở hữu {a}/{b} · Hoạt động {active}/{active_cap} · Kho trứng {c}/{d}" · `ui.hatch.start` "Ấp" · `ui.hatch.claim` "Nhận rồng" · `ui.hatch.cap_full` "Sức chứa sở hữu đã đầy ({a}/{b}). Trứng vẫn an toàn." · `ui.reveal.new_codex` "Mới trong Codex".

## 8. Chấp nhận
1. Ấp trứng từ Việc cần làm ≤ 3 chạm.
2. Active đầy vẫn ấp và nhận bảo tồn; chỉ owned + pending hatch reservations đầy mới khóa Ấp, không khóa claim đã reserve. Trứng không mất, không gợi ý thả.
3. Hoạt cảnh nở bỏ qua được và không quá 3 giây; riêng loài lần đầu có thì không quá 6 giây.


ROSTER_V1: preview hiển thị đích dự kiến, server quyết định active/preserved khi claim; nếu cap giảm vẫn honor reservation. [Đặc tả](../../01-Gameplay/D05-Dragon-Roster-Preservation.md).
