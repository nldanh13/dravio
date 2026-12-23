# S04–S08 · Vào game lần đầu: khu vực, xác thực, thủ lĩnh, hướng dẫn (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 A3–A6](../UX08-Element-Inventory.md#a3-region_gate--w58). Hình: [W58](../wireframes/W58.png)–[W62](../wireframes/W62.png). Luật: [D01-Detail §3](../../01-Gameplay/D01-Account-Detail.md), [D02-Tutorial-Detail](../../01-Gameplay/D02-Tutorial-Detail.md).

## 1. S04 `region_gate`
Hộp L3 giữa màn. Tiêu đề "Chào mừng tới Wings to Light"; chữ nhỏ "Khu vực: Việt Nam" (lấy từ quốc gia cửa hàng, không hỏi). Năm sinh: bánh xe chọn, **mặc định trống**. Hai ô tích Điều khoản và Chính sách, **mặc định chưa tích**, mỗi ô có link "(đọc)". **Bắt đầu** khóa tới khi đủ ba mục; chạm nút khóa → rung nhẹ mục còn thiếu.

Năm sinh cho tuổi < 13 (global) **[Đề xuất theo chính sách cửa hàng]**: "Bạn cần lớn hơn để chơi." — không cho chọn lại năm khác trong phiên này.

**Bản Closed Testing (23/12/2026).** Năm sinh là ô nhập 4 số, chỉ kiểm tra trên máy, không lưu và không gửi. Nút **Xem** mở toàn văn ngay trong app và giữ nguyên các ô đã tích. Màn này hiện trước mọi kết nối mạng. Phiên bản điều khoản đã đồng ý chỉ nhớ trên máy vì chưa có hợp đồng gửi lên máy chủ. Bỏ dòng khu vực vì chưa có nguồn dữ liệu.

## 2. S05 `vn_phone_verify` và S06 `guardian_consent` (chỉ hồ sơ `vn`)
1. Giải thích 1–2 câu vì sao cần số điện thoại + link Chính sách.
2. Ô số (+84, bàn phím số) → **Gửi mã** (đếm 60 giây trước khi gửi lại).
3. 6 ô OTP tự nhảy, dán được; đủ 6 số tự xác nhận. Sai: rung ô + "Mã chưa đúng, còn {n} lần". Sai 5 lần: khóa 15 phút **[Đề xuất]**.
4. Dưới 16 tuổi → S06: "Bạn dưới 16 tuổi nên cần phụ huynh xác nhận"; cùng luồng với số của phụ huynh.

## 3. S07 `leader_create` (bước 2 hướng dẫn)
Hai thẻ mẫu 240 × 320 (nam, nữ), chạm chọn (viền vàng, mẫu quay nhẹ). Ô tên 3–16 ký tự có dấu + 🎲 "Tên ngẫu nhiên". Lỗi hiện dưới ô, chữ đỏ + "!": "Tên cần 3–16 ký tự", "Tên đã có người dùng", "Tên chứa từ không phù hợp". **Xác nhận** → cờ `leader_created`.

## 4. S08 `tutorial` (lớp phủ)
| # | Bước | Lớp phủ | Câu (≤ 60 ký tự) |
|---|---|---|---|
| 1 | Cập đảo (15 giây) | Không phủ; "Bỏ qua" sau 3 giây | — |
| 2 | Chọn mẫu, đặt tên | S07 | — |
| 3 | Tìm trứng | Lỗ sáng quanh bụi cây phát sáng, bàn tay | **Không có chữ** (D02.02) |
| 4 | Mang về tổ | Kéo trứng vào tổ (hoặc chạm tổ) | — |
| 5 | Ấp 7 giây | Vòng tiến độ, trứng rung ở giây 5 | — |
| 6 | Rồng Mộc nở | Hoạt cảnh S39 rút gọn | "Chào! Tớ ngủ lâu quá… Đảo này giờ là nhà của chúng ta!" |
| 7 | Xây nông trại | Lỗ sáng ô cố định cạnh nhà chính → xác nhận; xong ngay | "Chạm ô sáng để xây nông trại nhé, tớ phụ một tay!" |
| 8 | Thu hoạch đầu | Lỗ sáng bong bóng thức ăn | "Có thức ăn rồi! Chạm nông trại để thu hoạch nhé." |
| 9 | Cho ăn | Kéo thức ăn vào Rồng Mộc (−50) → cấp 2 | "Tớ đói rồi! Chạm vào tớ để cho ăn nhé." |
| 10 | Tự do | Gỡ phủ; thẻ Hành trình đầu tiên hiện | "Đảo còn rộng lắm. Mình đi khám phá thôi!" |

Quy tắc: nền mờ 60%, một lỗ sáng; chạm ngoài lỗ → bàn tay rung, không âm lỗi; không có "Bỏ qua hướng dẫn"; thoát app giữa chừng → mở lại đúng bước theo cờ server. HUD chỉ hiện dần theo bước (UX01 §5). Câu hiện trước khi người chơi chạm nên phải nói việc cần làm, không khen trước. Câu không đè lên lỗ sáng; đích ngoài khung thì camera quay về đích, quá 8 giây vẫn không thấy thì nhả cảm ứng.

## 5. Thẻ "Hành trình đầu tiên"
Thẻ 272 × 96 dp góc trái dưới, ngay trên thẻ mục tiêu (Nhiệm vụ · Việc cần làm · Hành trình): "Bước {n}/10 · {mục tiêu}" + thưởng + **Đi tới** (camera di tới đối tượng). Mặc định thẻ thu thành chữ "Hành trình 4/10" ở cuối thẻ mục tiêu (chạm để mở); nút "Ẩn" thu lại. Xong bước: thẻ lóe 400 ms, thưởng bay về HUD, bước kế hiện. Ẩn chuỗi: tiến độ vẫn ghi ngầm. **Chốt bước 10:** Học viện là công trình P2 (`buildings.json`), nên khi P2 tắt bước 10 đổi thành "Nâng Nhà chính lên cấp 4" với cùng phần thưởng (thợ xây thứ 3, khớp IMP §1); Học viện hiện trong danh mục xây ở trạng thái khóa "Sắp có" ([mục lục §3](README.md#3-các-điểm-đã-chốt)). Mười bước theo [D02-Detail §4](../../01-Gameplay/D02-Tutorial-Detail.md#4-hành-trình-đầu-tiên--10-bước-với-số-liệu).

## 6. Chấp nhận
1. Phần bắt buộc ≤ 2,5 phút khi bỏ cảnh mở đầu.
2. Không bước nào có hơn một đích chạm.
3. Mở lại app ở bất kỳ bước nào tiếp tục đúng chỗ.
