# S37 · `breed` — Lai tạo (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 C9](../UX08-Element-Inventory.md#c9-breed--w10). Hình: [W10](../wireframes/W10.png). Luật: [D07-Detail §4](../../01-Gameplay/D07-Genetics-Detail.md), D21.17.

## 1. Luật hiển thị lấy từ dữ liệu
| Mục | Giá trị | Hiện ở |
|---|---|---|
| Điều kiện mỗi bố/mẹ | Trưởng thành; no ≥ 50, năng lượng ≥ 40, sức khỏe ≥ 80; hết hồi phục; không bận | Ứng viên mờ + lý do đầu tiên không đạt |
| Tương thích | Cùng họ hình thái (khác họ chỉ khi có quy tắc lai) | Khi đã chọn một bên, ứng viên khác họ ẩn |
| Cận huyết | Cấm bố mẹ–con, anh chị em, chung tổ tiên trong 2 đời | Mờ + "Huyết thống gần" |
| Giá | (500 thức ăn + 300 vàng) × hệ số độ hiếm TB × hệ số thời đại | Khối giá |
| Thời gian | 30 phút × hệ số độ hiếm × cỡ, 30 phút–24 giờ | Khối giá |
| Hồi phục bố mẹ | 6–24 giờ | "Bố mẹ nghỉ {thời gian} sau khi lai" |
| Kết quả | Đúng 1 trứng, 100%; gen khóa lúc bắt đầu | Dòng "Chắc chắn ra 1 trứng" |
| Kho trứng | Giữ chỗ 1 ô khi bắt đầu; đầy thì không lai | Nút khóa |

## 2. Bố cục
Thanh trên: ← · "Lai tạo" · "Kho trứng 4/8" · ×. Trái: hai ô lớn Bố · + · Mẹ (144 × 168 dp). Phải: khối dự báo. Dưới: hàng ứng viên cuộn ngang (64 dp), có lọc giới tính/họ/nguyên tố. Nút chính DP **Bắt đầu lai**.

## 3. Khối dự báo (từ `breed.preview`)
- **Có thể nở ra:** tối đa 5 dòng loài/biến thể với thanh % và số %; dòng nào chưa từng thấy trong codex ghi "???" kèm %.
- **Độ hiếm con:** phân bố % theo bậc (thanh xếp chồng có nhãn chữ).
- **Nguyên tố con:** khả năng mỗi nguyên tố.
- **Gen đã biết có thể truyền:** chip; gen chưa phân tích không xuất hiện (D07.42).
- Câu cố định: "Xác suất dựa trên gen đã biết. Không đảm bảo."
- Giá, thời gian, hồi phục.

## 4. Luồng
1. Vào từ hồ sơ rồng: bố/mẹ đã điền sẵn rồng đó.
2. Chạm ứng viên → điền vào ô trống; chạm ô đã điền → bỏ.
3. Đủ cặp → tự gọi `UI_breed_preview` (khung xương ≤ 300 ms).
4. **Bắt đầu lai** → `confirm_cost` (giá, thời gian, "Bố mẹ bận {t} và nghỉ {h} sau đó", "Giữ 1 ô kho trứng") → `UI_breed_confirm`.
5. Đang lai: Tổ rồng hiện thanh tiến độ; ô kho trứng giữ chỗ "Đang lai · 3g 12p"; xong → trứng vào kho, dòng "Việc cần làm".

## 5. Lỗi đặc thù
`PAIR_INVALID` · `AGE_LOCKED` · `KINSHIP_BLOCKED` · `BIOLOGY_LOW` · `EGG_CAP_FULL` · `BUSY` — đều được chặn **trước** ở client bằng ứng viên mờ; nếu server vẫn trả lỗi (trạng thái đổi), làm mới ứng viên và hiện câu ở UX06 §2.

## 6. Câu chữ
`ui.breed.disclaimer` "Xác suất dựa trên gen đã biết. Không đảm bảo." · `ui.breed.sure_egg` "Chắc chắn ra 1 trứng" · `ui.breed.rest` "Bố mẹ nghỉ {t} sau khi lai" · lý do mờ: "Chưa trưởng thành", "Cần nghỉ thêm {t}", "Đói", "Mệt", "Sức khỏe thấp", "Huyết thống gần", "Khác họ", "Đang bận".

## 7. Chấp nhận
1. Mọi ứng viên không hợp lệ đều hiện lý do trước khi chạm.
2. Dự báo không bao giờ dùng gen chưa mở.
3. Không có nút trả kim cương để bỏ điều kiện.
