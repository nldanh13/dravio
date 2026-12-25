# S34 · `skills` — Kỹ năng (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 C5](../UX08-Element-Inventory.md#c5-skills--w07-w31). Hình: [W07](../wireframes/W07.png), [W31](../wireframes/W31.png). Luật: [D10-Detail](../../01-Gameplay/D10-Skills-Detail.md), D21.21, `combat_rules.json`.

## 1. Mục đích
Học, trang bị, nâng cấp kỹ năng của một rồng; so sánh khách quan. **Không** gợi ý kỹ năng, không tự trang bị, không tự đổi bộ; hai bộ lưu sẵn áp thủ công (D10.29–30, D21.21).

## 2. Luật hiển thị lấy từ dữ liệu
| Mục | Giá trị | Hiện ở |
|---|---|---|
| Số ô trang bị | 2 (cấp 1) · 3 (cấp 10) · 4 (cấp 25) · 5 (cấp 40) | Ô khóa: "Mở ở cấp 10" |
| Đã học tối đa | 8, tính cả bẩm sinh | "Đã học 6/8" |
| Ô dùng chung | Chủ động, thụ động, kích hoạt; chiến đấu và công việc | Thẻ ghi loại |
| Đổi kỹ năng | Miễn phí, chỉ khi rồng ở đảo | Khi rồng đi xa/trong trận: khóa "Rồng không ở đảo" |
| Nâng Lv2/3/4/5 | 1/2/3/5 sách | Số hiện có / giá |

## 3. Bố cục
Thanh trên: ← · "Kỹ năng · {tên rồng}" · "📕 {n} sách" · ×. Trái (≈ 330 dp): hàng 5 ô trang bị (96 dp, ô khóa có ổ khóa), dưới là lưới kỹ năng đã học (80 dp, tối đa 8) + ô "📕 Học" viền đứt. Phải (≈ 360 dp): thẻ chi tiết kỹ năng đang chọn. Dưới phải: nút phụ (Trang bị/Tháo) và nút chính (Nâng cấp).

## 4. Thẻ chi tiết
| Dòng | Nội dung |
|---|---|
| Đầu | Biểu tượng 64, tên, "Cấp 3/5", chip loại (Chủ động/Thụ động/Kích hoạt), chip ngữ cảnh (Chiến đấu/Công việc) |
| Hiệu ứng | Mô tả một câu + bảng nhỏ: hệ số, hồi chiêu, phạm vi (ví dụ "nón 3 ô") |
| Cấp kế | Cột "Hiện tại" và "Cấp 4" — số tăng tô lục ▲ |
| Nâng | Hiện số sách đang có, giá cố định và cấp sau khi nâng. |
| Nguồn | "Bẩm sinh" / "Học từ cuộn" / "Giảng dạy" |

## 5. Tương tác
| Hành động | Cách | Kết quả |
|---|---|---|
| Trang bị | Chạm ô trống → chạm kỹ năng; hoặc chọn kỹ năng → "Trang bị" (vào ô trống đầu tiên); hoặc kéo kỹ năng vào ô | `UI_skills_equip` gửi **cả danh sách ô** mới |
| Đổi chỗ | Kéo ô sang ô | `UI_skills_equip` |
| Tháo | Chọn kỹ năng đang ở ô → "Tháo"; hoặc kéo ra ngoài | `UI_skills_equip` |
| So sánh | Chọn một ô có kỹ năng, rồi **giữ** một kỹ năng khác | Thẻ đổi thành 2 cột, chỉ số khác tô đậm |
| Học | "📕 Học" → hộp chọn cuộn (W31) | `UI_skills_learn`; học tức thời, 100%, **không tự trang bị** |
| Giảng dạy (đề xuất) | Trong hộp học, tab "Giảng dạy": chọn rồng thầy cùng họ có kỹ năng Lv3+; giá "● 300 × hệ số thời đại" | Thao tác mới `UI_skills_teach` |
| Nâng cấp | Nút chính; xem trước tự tải (`UI_skills_preview`) | Tỷ lệ < 100% → `confirm_cost`; = 100% → gửi ngay |

**Phí luyện kỹ năng (module thí nghiệm `skill_training_fee`, mặc định tắt):** khi bật, khối nâng cấp thêm dòng "Phí luyện {g} ● · chỉ trừ khi thành công" với `g = ceil(gốc × hệ số thời đại)`, gốc 50/150/400/1.000 cho cấp 2/3/4/5, hệ số thời đại 1/2/4,5/17/53. Thiếu vàng thì nút khóa trước khi tung (không cho thử rồi mới báo). Học lần đầu, đổi ô vẫn miễn phí. Xem trước dùng `skill.upgrade_preview` (C16_03).

Kết quả nâng: thành công → biểu tượng sáng, cấp tăng, âm "thành công"; trượt → "Chưa thành. Lần sau {x}%." (không hoạt ảnh buồn), số sách đã dùng trừ đúng.

## 6. Trạng thái
`locked` (rồng không ở đảo; ô chưa mở) · `ready` · `insufficient` (thiếu sách: nút "Thiếu {n} sách" → C-16 nguồn sách) · đang chờ server.

## 7. Câu chữ
| Khóa | Tiếng Việt |
|---|---|
| `ui.skills.slot_locked` | Mở ở cấp {n} |
| `ui.skills.known` | Đã học {n}/8 |
| `ui.skills.learn` | Học |
| `ui.skills.upgrade_info` | {owned}/{required} sách |
| `ui.skills.fail` | Chưa thành. Lần sau {p}%. |
| `ui.skills.away` | Rồng không ở đảo |

## 8. Trường hợp biên
1. Đã học 8 và có cuộn mới: ô "Học" khóa "Đã đủ 8 kỹ năng"; không có chức năng quên kỹ năng ở P1.
2. Kỹ năng trùng trong danh sách ô gửi đi: client không cho tạo; server vẫn kiểm `DUPLICATE_SKILL`.
3. Rồng lên cấp 10 khi đang mở màn: ô thứ 3 mở với hiệu ứng nhẹ, toast "Mở ô kỹ năng thứ 3".

## 9. Chấp nhận
1. Không có nút hay nhãn nào gợi ý "nên dùng kỹ năng nào".
2. Học kỹ năng không làm thay đổi ô trang bị.
3. Đủ sách tăng đúng một cấp. Retry nhận cùng receipt.

Người chơi có thể lưu hai mẫu ô Chiến đấu và Lao động cho từng rồng, áp dụng thủ công một chạm trên đảo. Chỉ một bộ có hiệu lực. Kiểm tra quyền sở hữu, ô đã mở, kỹ năng tương thích và trạng thái khóa trước khi thay toàn bộ ô trong một giao dịch. Giữ cooldown và snapshot công việc/trận đã bắt đầu. Dữ liệu cũ giữ bộ hiện hành, tạo mẫu khi người chơi lưu.
