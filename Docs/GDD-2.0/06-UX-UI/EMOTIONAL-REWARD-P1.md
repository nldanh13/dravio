# EMOTIONAL_REWARD_V1 — Phần thưởng cảm xúc cho Art/UI P1

**Trạng thái:** hướng thiết kế cho Art/UI P1, ứng viên. Không thêm action, endpoint, chỉ số, giá hay flag. Có spec asset không có nghĩa là asset đã được duyệt. Luật vẫn theo [CURRENT](../../CURRENT.md). Chi tiết dữ liệu trận theo [Game Feel §5](GAME_FEEL_SPECS.md#5-chuẩn-bị-đội-và-phân-tích-kết-quả-p1-ux-candidate).

## 1. Vì sao cần

Wings to Light có hai giới hạn có chủ ý:
- **Người chơi không điều khiển tay trong trận.** Máy chủ tính trận, máy khách chỉ chiếu lại.
- **Trần sức mạnh chặt.** Hệ số độ hiếm chỉ từ 1,00 tới 1,25, không bán sức mạnh, không có "điểm lực chiến".

Vì vậy niềm vui không đến từ tay nhanh hay chỉ số tăng vọt. Nó phải đến từ ba chỗ: **thấy quyết định của mình có tác dụng** (xếp đội, chọn nguyên tố), **thấy đội của mình đã làm được gì** (sau trận), và **tự hào khi ngắm con rồng mình có** (độ hiếm thể hiện ra ngoại hình). Art/UI phải ưu tiên ba khoảnh khắc này hơn các hiệu ứng trang trí chung.

## 2. Ba khoảnh khắc ưu tiên

| # | Khoảnh khắc | Màn | Người chơi cần cảm thấy |
|---|---|---|---|
| 1 | Nhìn thấy khả năng phản ứng nguyên tố khi xếp đội | [S41](screens/S41-pve-prep.md) | "Mình vừa nghĩ ra một kết hợp hay" |
| 2 | Xem đội đã đóng góp gì và phản ứng nào đã nổ | [S43](screens/S43-pve-result.md) | "Kết hợp đó đã có tác dụng thật" |
| 3 | Ngắm rồng hiếm trên đảo, trong thẻ và lúc nở | Đảo, thẻ rồng, [S32](screens/S32-dragon-profile.md), [S36](screens/S36-hatch.md) | "Con này đặc biệt, nó là của mình" |

## 3. Phản ứng nguyên tố ở màn xếp đội (S41)

Dữ liệu: `element_rules.reactions` (REA_001–REA_006). Điều kiện hiển thị và cách tính giữ nguyên Game Feel §5: chỉ dựa trên đội hợp lệ và đòn có nguyên tố mà server xác nhận dùng được trong snapshot.

**Cách trình bày:**
- Khi một cặp trong đội có thể tạo phản ứng, nối hai ô vị trí bằng **một dải sáng mảnh** mang màu hai nguyên tố, giữa dải có biểu tượng phản ứng.
- Thẻ gợi ý (tối đa 2) có: hai icon nguyên tố → icon phản ứng, tên phản ứng, một dòng tác dụng ("Đóng băng kẻ địch 1 giây"), và nhãn **"Có thể"**. Không ghi tỉ lệ thắng.
- Lúc kéo một rồng vào ô và **vừa mở ra** một phản ứng mới: dải sáng chạy từ ô này sang ô kia trong 300 ms, kèm âm "khớp" ngắn. Đây là phần thưởng chính của màn này, nên phải rõ hơn mọi chuyển động khác trên S41.
- Chip "Mạnh hơn ▲ / Yếu hơn ▼ / Ngang" của §5 giữ nguyên. Dải phản ứng là lớp thêm, không thay nó.

**Không làm:** không tự xếp đội, không gợi ý mua, không dự báo thắng, không hiện phản ứng mà engine chưa hỗ trợ như thể đã hoạt động (dùng câu "Chưa hỗ trợ trong bản thử nghiệm").

## 4. Bảng thống kê sau trận (S43)

Dữ liệu: receipt bất biến của BATTLE_TX_V1, phần `contributions` (ứng viên V4). Quy tắc đếm giữ nguyên Game Feel §5.

**Cách trình bày:**
- **Hàng đóng góp:** tối đa 5 hàng theo slot, mỗi hàng có chân dung rồng và các thanh ngang nhỏ (sát thương gây ra, nhận vào, hồi máu, khiên chặn), cùng một thang đo. Mặc định là tổng quan, chạm một lần để mở chi tiết.
- **Thẻ "Phản ứng đã kích hoạt"** nằm ngay dưới tiêu đề Thắng/Thua khi receipt có ít nhất một phản ứng được áp dụng thật: icon phản ứng, số lần, chân dung rồng kích hoạt. Thẻ xuất hiện với một nhịp sáng ngắn (200 ms) và âm nhấn. Đây là cầu nối trực tiếp với lựa chọn ở S41.
- Nút "Xem lại khoảnh khắc" trên thẻ phản ứng mở replay S42 tại tick của phản ứng đầu tiên. Đây chỉ là tua replay phía máy khách, không gửi lại resolve.
- Khi thua: nếu có phản ứng đã nổ, vẫn hiện thẻ phản ứng để người chơi thấy hướng đi đúng, rồi mới tới gợi ý khách quan hiện có.

**Không làm:** không chấm MVP, không gộp thành điểm sức mạnh, không quy lỗi cho rồng nào. Khi không có dữ liệu thì ghi "Chưa có dữ liệu", không hiện số 0 giả.

## 5. Ngoại hình theo độ hiếm

Độ hiếm thuộc về cá thể (D05). Ngoại hình theo độ hiếm **chỉ để nhìn**: không đổi chỉ số, hitbox hay kích thước, không bán, không gắn với tiền thật. Nhãn chữ độ hiếm vẫn luôn có, ánh sáng chỉ là tín hiệu phụ ([UX05 §1.4](UX05-Design-System.md#14-độ-hiếm)).

| Độ hiếm | Trên đảo (3D) | Thẻ và hồ sơ | Lúc nở (S36) |
|---|---|---|---|
| Common–Rare | Không thêm gì | Viền màu | Mặc định |
| Epic | Rim light nhẹ màu độ hiếm (tham số shader, không thêm mesh) | Viền + ánh lướt qua mỗi 8 giây | Vỏ trứng nứt có ánh tím |
| Legendary | Rim light + vệt sáng mờ dưới chân (decal) | Viền + ánh lướt mỗi 6 giây | Ánh sáng tỏa trước khi nở, âm riêng, hiện chữ "Huyền thoại" |
| Mythic | Như Legendary + ít đốm sáng bay quanh ngực (`sk_chest`), màu theo nguyên tố chính | Viền động chậm | Như Legendary, thêm vòng sáng và một nhịp camera đẩy gần |
| Primordial | **Chỉ là spec, đang tắt** (content flag Primordial OFF). Hào quang riêng và vệt bay khi rồng lượn | Viền động riêng | Chuỗi nở riêng |

**Giới hạn hiệu năng** (mục tiêu thiết kế, phải đo trên máy thật theo `perf_budgets`):
- Máy yếu (low): chỉ có rim light, không decal, không hạt.
- Máy trung (mid): có decal. Hạt sáng chỉ cho tối đa 6 rồng đang trong khung hình cùng lúc, rồng thứ 7 trở đi quay về rim light.
- Máy mạnh (high): đầy đủ.
- Chế độ giảm chuyển động: tắt ánh lướt, viền động và hạt, giữ màu tĩnh.
- Không tăng budget để cứu hiệu ứng. Nếu vượt, cắt hạt trước rồi tới decal.

**Mâu thuẫn cần chốt:** màu Primordial đang khác nhau giữa UX05 ("Vàng ánh `#F2C94C`") và D05-Detail ("Cầu vồng"). Tài liệu này không tự chọn. Vì Primordial đang tắt nên việc này không chặn P1.

## 6. Chấp nhận

1. Trên S41, người chơi thấy được phản ứng có thể xảy ra mà không phải mở thêm màn nào. Gợi ý không bao giờ khẳng định chắc chắn.
2. Trên S43, mọi phản ứng được hiển thị đều khớp event đã áp dụng trong receipt, và skip, replay hay retry đều hiện cùng một số liệu.
3. Ngoại hình độ hiếm không làm đổi chỉ số, giá hay quyền gì, và có đường hạ cấp cho máy yếu và cho chế độ giảm chuyển động.
4. Không thêm action, endpoint, flag hay nguồn thưởng nào.
