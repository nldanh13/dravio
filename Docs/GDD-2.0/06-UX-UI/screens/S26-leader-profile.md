# S26 · `leader_profile` — Hồ sơ thủ lĩnh (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 B8](../UX08-Element-Inventory.md#b8-leader_profile--w23). Hình: [W23](../wireframes/W23.png). Luật: [D01-Account-Detail §6, §9](../../01-Gameplay/D01-Account-Detail.md), D11.48.

## 1. Luật hiển thị
| Mục | Giá trị |
|---|---|
| Cấp | Trần 50; EXP cấp n→n+1 = `floor(200 × n^1,25)`; chỉ từ nhiệm vụ và thành tựu; không có chỉ số chiến đấu |
| Đạt trần | Thanh ghi "Tối đa" |
| Danh hiệu | 50 thành tựu, sở hữu vĩnh viễn, đeo tối đa 1 hoặc ẩn; `combat_buff: 0` |
| Hồ sơ công khai | Tên, avatar, mẫu, cấp, danh hiệu, 2 ô mỹ phẩm, huy hiệu thời đại; **không** hiện tài nguyên, rồng chi tiết, cây nghiên cứu |
| Lịch sử | Sự kiện kinh tế lớn 30 ngày (D11.48) |

## 2. Bố cục
Thanh trên: ← · "Thủ lĩnh" · ×. Tab Hồ sơ · Danh hiệu · Lịch sử.

**Hồ sơ:** trái ảnh thủ lĩnh (320 dp cao) + hai ô mỹ phẩm; phải: tên + ✎, danh hiệu đang đeo, "Cấp 12" + thanh EXP "1.240/1.788", lưới 2 × 2 (Số rồng · Nhà chính · Codex % · Ngày chơi), mã người chơi rút gọn + sao chép, nút **Tiến trình** (→ S54), chip "Xem như người khác thấy".

**Danh hiệu:** lưới ô 160 dp: đã mở (đeo/không), chưa mở (bóng + điều kiện "Sở hữu 10 loài · 7/10"); có quà chưa nhận: chấm + **Nhận** / **Nhận tất cả**.

**Lịch sử:** dòng 72 dp: thời điểm · loại (biên nhận lớn, hoàn trả, bù lỗi; P3: bị cướp) · số. Lọc theo loại. Không có biểu đồ hay dự báo.

## 3. Tương tác
| Việc | Kết quả |
|---|---|
| ✎ Đổi tên | Hộp: 3–16 ký tự có dấu, kiểm tra trùng/từ cấm, lần đầu miễn phí **[Đề xuất]**; thao tác mới `UI_leader_rename` |
| Đeo danh hiệu | Chạm ô → **Đeo** / **Bỏ đeo**; thao tác mới `UI_leader_title_equip` |
| Nhận quà danh hiệu | thao tác mới `UI_leader_title_claim`; kho đầy → hộp thư |

## 4. Chấp nhận
1. Không phần tử nào gợi ý cấp thủ lĩnh làm rồng mạnh hơn.
2. Xem như người khác thấy không lộ tài nguyên.
