# S70 · `research` — Học viện (P2, đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 F1](../UX08-Element-Inventory.md#f1-research-p2--w48). Hình: [W48](../wireframes/W48.png). Luật: [D12-Research-Detail §2, §5, §9, §11](../../01-Gameplay/D12-Research-Detail.md), D21.24–25, `research.json`. Thao tác: `UI_research_tree`, `UI_research_start`, `UI_research_queue`.

## 1. Luật hiển thị lấy từ dữ liệu
| Mục | Giá trị |
|---|---|
| Thời đại | I Khởi nguyên (NC 1, Học viện từ NC 3) · II Khai phá (NC 5) · III Phát triển (NC 10) · IV Thịnh vượng (NC 18) · V Đỉnh cao (NC 25) |
| Nhánh | 4 cột mỗi thời đại; nút **U** (mở khóa, khung vàng vuông) và **S** (chỉ số, tròn, "cấp 2/3") |
| Slot | 1; slot 2 là nút "Slot nghiên cứu thứ hai" (Kinh tế III) |
| Đặt trước | 1 nút mỗi slot; giữ chỗ, không trừ tài nguyên; phần vượt ngưỡng bảo vệ vẫn có thể bị cướp (P3) |
| Giảm thời gian | Cộng dồn, trần 70%; rồi trợ giúp liên minh, tăng tốc, ngưỡng miễn phí |
| Hủy đang chạy | Hoàn 50%; hủy đặt trước: giải phóng 100% |
| Kim cương | Chỉ để tăng tốc; không bao giờ bắt buộc |

## 2. Bố cục
Thanh trên: ← · "Học viện" · tab thời đại I–V (thời đại kế mờ, chạm xem trước; thời đại sau nữa khóa) · "Tổng hợp" · ×. Dưới thanh: **thanh slot** (C-12) 1–2 ô 72 dp: tên nút, đếm ngược, ⏩ Tăng tốc, "Xong miễn phí" khi dưới ngưỡng; ô đặt trước nhỏ bên phải mỗi slot. Giữa: 4 cột nhánh 360 dp, thẻ nút 320 × 96 nối mũi tên tiền đề; cuộn dọc. Phải (khi chọn nút): thẻ chi tiết 560 dp đè lên cột 4.

## 3. Trạng thái nút
| Trạng thái | Hình |
|---|---|
| Đã xong | ✓, nền đậm |
| Đang chạy | Vòng tiến độ |
| Đặt trước | Đồng hồ cát |
| Đủ điều kiện | Sáng |
| Thiếu điều kiện | Tối + 🔒 |
| Xem trước thời đại kế | Mờ 50%, không chạm hành động |

## 4. Thẻ chi tiết
Hiệu ứng cấp này → cấp sau ("Sản lượng thức ăn +5% → +10%"); chi phí từng tài nguyên với số đang có (đỏ + ✕ nếu thiếu); thời gian gốc → thực, liệt kê từng khoản giảm; điều kiện ✓/✕ (chạm → nhảy tới nút tiền đề); nút **Nghiên cứu** (slot trống) hoặc **Đặt trước** (slot bận, chưa có đặt trước) hoặc khóa "Slot đã có đặt trước".

## 5. Luồng
| Việc | Kết quả |
|---|---|
| Nghiên cứu | `confirm_cost` → `UI_research_start`; nút chuyển vòng tiến độ |
| Đặt trước | Không hỏi xác nhận (không trừ tài nguyên) → `UI_research_queue` |
| Hủy đang chạy | ⋯ trên slot → C-15 "Hủy và nhận lại {x} (50%)?" |
| Hủy đặt trước | ⋯ → hủy ngay, toast "Đã bỏ đặt trước" |
| Chờ tài nguyên | Slot hiện "Bị chặn · thiếu {x}" + **Tới nguồn**; tự chạy khi đủ |
| Tổng hợp | Danh sách chỉ số "+15% / trần 30%"; chạm → lọc cây về các nút liên quan |

## 6. Ngoài màn
Chấm đỏ trên Học viện khi slot trống hoặc có nút xong. Thông báo đẩy nghiên cứu mặc định **tắt**. Không có nhãn "nên làm".

## 7. Chấp nhận
1. Mỗi nút hiện đủ: cấp, tiền đề, giá, thời gian thực.
2. Đặt trước không bao giờ trừ tài nguyên khi đặt.
3. Không có đường mua slot.
