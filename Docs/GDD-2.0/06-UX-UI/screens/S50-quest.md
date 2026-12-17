# S50 · `quest` và S54 · `progress` — Nhiệm vụ và Tiến trình (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 E1, E2](../UX08-Element-Inventory.md#e1-quest--w15-w35). Hình: [W15](../wireframes/W15.png), [W35](../wireframes/W35.png), [W36](../wireframes/W36.png). Luật: [D20-Progression-Detail §3–4, §10](../../01-Gameplay/D20-Progression-Detail.md).

## 1. Luật hiển thị lấy từ dữ liệu
| Tab | Nội dung | Làm mới | Ghi chú UI |
|---|---|---|---|
| Chính | 100 nhiệm vụ `QST_001–100`, nhận một lần; hiện tối đa 3 đang mở | Không | Làm trước được ghi nhận: nhiệm vụ mới mở mà đã đạt thì vào thẳng `claimable` |
| Ngày | 5 nhiệm vụ, nhận 3 là đủ cho mốc | 00:00 UTC (07:00 giờ Việt Nam) | "Làm mới sau 3 giờ 12 phút" theo giờ máy; phần xong chưa nhận chuyển vào hộp thư 7 ngày |
| Tuần | 5 mốc + bảng tuần (nguyên liệu, cường hóa, sách PvE, di vật họ) | Thứ Hai 00:00 UTC | Không có chuỗi đăng nhập bị mất khi bỏ ngày |

> **Chốt:** nhãn `quest.reset` là "Làm mới sau {thời gian}", không ghi "00:00" vì giờ làm mới theo UTC (07:00 giờ Việt Nam). UX08 E1 đã sửa theo.

Tab thứ tư **Hành trình** mở màn cốt truyện [S27](S27-story.md) ngay trong khung Nhiệm vụ (chấm khi có nhiệm vụ cốt truyện nhận được).

## 2. Bố cục
Thanh trên: ← · "Nhiệm vụ" · **Nhận tất cả ({n})** (48, ẩn khi < 2) · ×. Dưới: tab Chính · Ngày · Tuần · Hành trình (chấm khi có cái nhận). Tab Ngày/Tuần: thanh điểm mốc (C-10) với 3–5 rương ở trên danh sách. Danh sách dòng 72 dp.

## 3. Dòng nhiệm vụ
| Vùng | Nội dung |
|---|---|
| Trái | Biểu tượng loại (xây, rồng, PvE, gen…) |
| Giữa | Mô tả ≤ 1 dòng; thanh "3/5"; điều kiện nhỏ nếu khóa ("Mở ở Nhà chính 4") |
| Phải-giữa | Thưởng (tối đa 3 biểu tượng + "+{n}") |
| Phải | `claimable`: **Nhận** (C-01, 64) · `active`: **Đi tới** (48) · `claimed`: ✓ mờ, xuống cuối · `locked`: 🔒 |

Thứ tự: nhận được → đang làm (tiến độ cao trước) → khóa → đã nhận.

## 4. Tương tác
| Việc | Kết quả |
|---|---|
| Nhận | `UI_quest_claim` → thưởng bay vào túi, trứng Sử thi trở lên mới mở C-18 ([S62](S60-dialogs.md)); dòng chuyển ✓ |
| Nhận tất cả | Gửi lần lượt từng `claim_key`, một lượt thưởng gộp (S62); một dòng lỗi không chặn các dòng khác |
| Đi tới | `UI_quest_track` → điểm vào sâu (ví dụ `island?focus=building:BLD_003`, `pve?stage=PVE_004`) |
| Rương mốc | Chạm khi đủ điểm → nhận; chưa đủ → xem trước nội dung |

## 5. `progress`
Thẻ "Nhà chính cấp {n+1}": điều kiện khách quan (cấp công trình tiền đề, nhiệm vụ chính) dạng ✓/✕ có "Đi tới"; danh sách "Mở ở cấp này" (công trình, tính năng, sức chứa rồng). Nút **Tới Nhà chính**. **Không** hiện thời gian dự kiến hay dự báo tài nguyên (D20.41, D11.47).

## 6. Câu chữ
`ui.quest.claim_all` "Nhận tất cả ({n})" · `ui.quest.reset_in` "Làm mới sau {t}" · `ui.quest.go` "Đi tới" · `ui.quest.locked` "Mở ở Nhà chính {n}" · `ui.progress.next` "Nhà chính cấp {n}" · `ui.progress.unlocks` "Mở ở cấp này".

## 7. Chấp nhận
1. Không có đếm ngược đỏ hay câu gây áp lực mất thưởng.
2. Nhiệm vụ đã đạt trước khi mở hiện ngay ở trạng thái nhận được.
3. Nhận tất cả với một lỗi vẫn nhận phần còn lại và báo đúng dòng lỗi.
