# S30 · `dragon_list` — Đàn rồng (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 C1](../UX08-Element-Inventory.md#c1-dragon_list--w05-w24). Hình: [W05](../wireframes/W05.png), [W24](../wireframes/W24.png). Luật: D05, ROSTER_V1 (active 4→40; owned 12→1.000), D06, D21.44.

## 1. Mục đích
Tìm trong bộ sưu tập tới 1.000 cá thể qua phân trang ≤50; xem đàn active tối đa 40, bảo tồn và yêu thích. Cho ăn chỉ active.

## 2. Bố cục
Màn toàn phần. Thanh trên: ← · "Sở hữu 120/180 · Hoạt động 20/20" · Sắp xếp ▾ · Lọc · 🔍 · ×. Nội dung: lưới thẻ 160 × 200 dp, **3 hàng, cuộn ngang** (ảo hóa: chỉ tạo thẻ thấy được + 1 cột mỗi bên, D21.44). Nút chính DP: **Cho ăn tất cả**.

## 3. Thẻ rồng
| Phần | Nội dung | Luật hiển thị |
|---|---|---|
| Chân dung | Ảnh rồng theo loài, bậc tiến hóa, giai đoạn tuổi | Non nhỏ hơn 35% (ART_BIBLE) |
| Tên | Tên đặt, tối đa 1 dòng, cắt "…" | — |
| Chip nguyên tố | Nguyên tố chủ (hình + màu) | Phụ không hiện ở thẻ |
| Cấp | "Cấp 14" | — |
| Viền | Màu độ hiếm | Nhãn chữ độ hiếm chỉ ở hồ sơ |
| Huy hiệu (tối đa 1) | Ưu tiên: Bảo tồn (ngủ) > Đói > Mệt > Đang tiến hóa > Bận (việc) > Đi xa | Chip chữ + biểu tượng |
| Ngôi sao | ★ nếu là rồng đại diện | Góc trên trái |

## 4. Sắp xếp và lọc
| Sắp xếp | Thứ tự |
|---|---|
| Cấp (mặc định) | Cao → thấp, rồi độ hiếm |
| Độ hiếm | Primordial → Common |
| Mới nhất | Ngày nở mới → cũ |
| Cần chăm trước | Bảo tồn, đói, mệt lên đầu |

Lọc (tấm dưới, W24): nguyên tố (9 chip, chọn nhiều) · giai đoạn tuổi (Non, Thiếu niên, Trưởng thành) · trạng thái (Rảnh, Bận, Đói, Mệt, Đang tiến hóa) · vai trò (nếu có trong hồ sơ loài). Nút "Xóa lọc", "Áp dụng ({n})". Bộ lọc lưu trong phiên, không lưu qua lần mở game.

Tìm: server query theo tên, debounce và cursor ổn định; không tải toàn bộ hồ sơ. Tab Tất cả / Hoạt động / Bảo tồn / Yêu thích. Lọc tại server theo mode.

## 5. Trạng thái
| Trạng thái | Hiện |
|---|---|
| Bình thường | Lưới |
| Lọc không ra gì | "Không có rồng nào khớp" + "Xóa lọc" |
| Active đầy | "Hoạt động 40/40 · Đổi chỗ" — không chặn ấp |
| Chưa có rồng (không xảy ra sau tân thủ) | — |

## 6. Cho ăn tất cả
Nút chỉ tính rồng active đủ điều kiện; không quét preserved. Nút hiện tổng thức ăn sẽ dùng ("🍖 220"), tính ở client theo D06-Detail §2.2 (1–3 thức ăn mỗi điểm no theo tuổi), đích no 75, giữ 20% dự trữ. Ẩn khi không rồng nào dưới 75. Gửi `UI_island_feed_all`; receipt cập nhật mọi thẻ cùng lúc.

## 7. Câu chữ
`ui.dlist.title` "Sở hữu {owned}/{owned_cap} · Hoạt động {active}/{active_cap}" · `ui.dlist.full` "Đầy" · `ui.dlist.empty_filter` "Không có rồng nào khớp" · huy hiệu: "Ngủ", "Đói", "Mệt", "Tiến hóa", "Bận", "Đi xa".

## 8. Chấp nhận
1. 1.000 owned, page ≤50, cuộn mượt 30 FPS trên máy hạng thấp; không tạo 1.000 rig, không cấp phát mỗi khung.
2. Mỗi thẻ có tối đa một huy hiệu, theo đúng thứ tự ưu tiên.
3. Chạm thẻ mở hồ sơ rồng; ‹ › trong hồ sơ đi theo đúng thứ tự đang sắp xếp/lọc.


## 9. Khu bảo tồn (ROSTER_V1)

Thẻ preserved có chip Bảo tồn, không hiện cảnh báo đói/mệt hay nút feed. Mở hồ sơ chỉ đọc; Đưa ra đảo nếu có suất, hoặc chọn một active idle hợp lệ để swap nguyên tử. Chuyển vào bảo tồn chỉ idle, không đại diện/active cuối/battle reservation; 300s cooldown sau move. Gửi `UI_dragon_profile_roster_move`, không tự sửa count/scene. Favorite là cờ bảo vệ dự kiến, chưa runtime. Wireframe W05/W24 cũ chỉ minh họa; cần LQA lại. [Đặc tả](../../01-Gameplay/D05-Dragon-Roster-Preservation.md).

## DRAGON_DISCLOSURE_V1 — thẻ tối giản
Giữ chân dung, tên, cấp, một trạng thái ưu tiên; rarity nhận biết khi inspect, không chỉ bằng màu. Không bảy thanh chỉ số. Chạm mở hồ sơ Đơn giản hoặc mode Chi tiết đã chọn; không tải full gen/gear. [Đặc tả](../DRAGON-DISCLOSURE-P1.md).
