# D15 — Di chuyển trên biển và các yếu tố biển (SEA_TRAVEL_V1, P2)

**Thuộc [D15 Bản đồ thế giới](D15-WorldMap.md).** Trang này nói đoàn rồng đi trên biển thế nào, và yếu tố biển nào có tác động tới gameplay. Phần hình ảnh và màn hình ở [hải đồ S72 §14](../06-UX-UI/screens/S72-world-map-design.md#14-hải-đồ-đi-biển-cho-đúng) (W80, W81).

**Quyết định người dùng 2026-12-09:** "tất cả các rồng đều bay được", bỏ bơi, đi bộ, đò và hải lưu khi đi xa. Thay D15.11, D15.12, D15.14. Dữ liệu: `mission_rules.travel_speed_tiles_per_hour = { fly: 30 }`, `world_routes.allowed_modes = ["fly"]`. P2 vẫn tắt (`mission_rules.enabled = false`). Kiểm bằng `GameData/GCD-1.0/validate-sea-travel.mjs`.

## 1. Tóm tắt

- **Mọi rồng bay** qua biển và qua đất, cùng 30 ô/giờ. Không có bơi, đi bộ, đò hay thuyền khi đi xa.
- Đoàn **không bay tự do**: máy chủ chọn đường theo 26 tuyến cố định (16 tuyến biển, 10 tuyến đất), chốt giờ tới lúc gửi (D15.13).
- Biển **không làm đổi giờ tới**. Gió, sóng, thủy triều, bão, dòng chảy, độ sâu và ngày đêm chỉ là cảnh. Biển chỉ tác động qua hải đồ chưa mở và điểm nguy hiểm có biểu tượng mà người chơi tự chọn làm đích.

## 2. Cách đoàn bay trên biển

### 2.1 Luật

| Mục | Luật |
|---|---|
| Ai bay | Cả 30 loài, kể cả loài không có cánh trong `dragon_profiles` (rồng thân rắn, rồng biển, rồng bốn chân không cánh). `movement_mode` chỉ còn dùng cho dáng đi trên đảo và hoạt cảnh |
| Tốc độ | 30 ô/giờ cho mọi đoàn, mọi chặng. Không còn "theo rồng chậm nhất" vì mọi rồng bay như nhau |
| Thời gian đi | `tổng độ dài các chặng / 30`. Bonus kỹ năng và nghiên cứu (`travel_speed_pct`, `expedition_travel_speed`) vẫn áp, giới hạn bởi `tech_bonus_cap` |
| Nguyên tố | Không tăng tốc (D15.15) |
| Đường đi | Máy chủ chọn đường ngắn nhất trên đồ thị tuyến; xem trước trả đường chính xác; không tự đổi đường |
| Bến | Không còn là nơi đổi phương thức. Bến gỗ ở mép đảo chỉ là chỗ cất cánh và hạ cánh trong hoạt cảnh |
| Năng lượng, đói, sức khỏe | Như mọi chuyến; bay qua biển không tốn thêm |
| Mua bán | Không có tàu, đò, vé, phí hay kim cương để đi nhanh hơn (D15.12, D15.16) |

### 2.2 Một chuyến bay qua biển

| Trạng thái | Người chơi thấy trên hải đồ | Luật |
|---|---|---|
| `preparing` | Xem trước hải trình (W81): đường vàng, bảng chặng, tổng phút, giờ tới, năng lượng giữ để về | `UI_world_map_preview` |
| `outbound` | Đoàn cất cánh từ Bến Khởi Hành, bay theo luồng, bóng đổ trên mặt nước | Client nội suy dọc spline, máy chủ giữ thời điểm thật |
| `arrived` → `working` | Đoàn hạ cánh xuống đảo đích, nhận quyền khai thác nếu đến trước | D15.23 |
| `returning` | Bay ngược lại theo đường ngắn nhất | `stop_conditions` |
| `completed` | Hạ cánh ở Bến Khởi Hành, hàng vào kho | D15.28 |

### 2.3 Thu hồi, offline, đổi bản đồ

- Thu hồi giữa biển: đoàn quay đầu tại chỗ, bay ngược chặng đang đi rồi theo đường ngắn nhất về bến. Không dịch chuyển tức thời, không mất hàng (D15.27). Alpha chỉ có thu hồi (D15.36).
- Đăng xuất: đoàn vẫn bay và làm theo timestamp (D15.34). Mất mạng: chỉ đọc (D15.35). Đổi version bản đồ: hoàn thành theo đường cũ hoặc thu hồi miễn phí (D15.48).

### 2.4 Hình ảnh cho rồng không cánh

20 loài không có cánh trong dữ liệu (`anatomy.wings = 0`, họ QWL, HQD, SRP, AQD) bay theo kiểu **rồng phương Đông** (người dùng duyệt 2026-12-09): không vỗ cánh, thân uốn sóng từ ngực ra đuôi, chân thu sát bụng, vệt mây mỏng dưới thân (rồng biển: vệt gợn nước sáng). Đặc tả keyframe ba clip `glide_takeoff`, `glide_loop`, `glide_land` ở [AN11](../07-Animation/AN11-Extended-Clips.md#glide_takeoff-glide_loop-glide_land--lượn-bay-cho-rồng-không-cánh-d1511-người-dùng-duyệt-2026-12-09). Rồng có cánh (QWG, FBP) giữ `fly_*`. **Chưa có ba clip này trong game thì chưa mở bản đồ P2.**

## 3. Các yếu tố biển và tác động tới game

| Yếu tố | Tác động gameplay? | Luật |
|---|---|---|
| Luồng (tuyến biển) | **Có** | Đoàn chỉ bay theo 16 tuyến biển cố định; độ dài tuyến quyết định thời gian (D15.13) |
| Hải đồ chưa mở | **Có** | Điểm chưa khám phá không lộ tên, loại, tồn kho; mở khi tới hoặc do thám (D15.06, D15.31) |
| Điểm nguy hiểm trên biển (xoáy nước, rạn ngầm, sinh vật biển) | **Có, chỉ khi là điểm có biểu tượng** | POI riêng, người chơi tự chọn làm đích, trận PvE theo `encounter`; tuyến không bao giờ đi xuyên qua. REG_001 chưa có điểm loại này |
| Dòng chảy, gió, sóng | Không | Hoạt cảnh mặt nước, bóng đổ rung nhẹ |
| Thủy triều | Không | Chỉ đổi mép cát, không mở hay đóng điểm |
| Bão | Không | Có thể đổi bầu trời trong sự kiện LiveOps; không đóng tuyến, không làm chậm |
| Độ sâu, rạn, xác tàu trang trí | Không | Ba dải màu nước quanh đảo, rạn rải ngoài luồng (S72 §14.1) |
| Ngày đêm | Không | D15.38 |

## 4. Kinh tế và nhịp chơi

- Không thêm nguồn hay chỗ tiêu tài nguyên; sản lượng mỗi giờ, sức tải, 8 giờ làm tối đa, tồn kho và hồi mỏ giữ nguyên.
- Đoàn trước đây đi thuyền (24 ô/giờ) nay bay 30 ô/giờ, nên đường đi ngắn hơn 20%: mỏ gần nhất từ 5 xuống 4 phút, Đảo Hội Ngộ từ 91 xuống 73 phút một chiều. Với 2–4 phiên mỗi ngày, mỗi ô đoàn vẫn chạy cùng số chuyến, nên tổng tài nguyên vào kho gần như không đổi và mốc HQ25 ≥ 180 ngày không bị ảnh hưởng. Các mô phỏng HQ trong `check-all` không dùng tốc độ hành trình.
- 0 P2W: không có gì để mua cho việc đi biển.
- Hệ quả thiết kế: rồng có cánh không còn lợi thế đi xa. Chọn đội hình dựa vào sức tải và tốc độ khai thác (D11.31–32).

## 5. Không làm

- Không bay tự do, không vẽ đường tùy ý (D15.13).
- Không có yếu tố ngẫu nhiên nào trên biển làm chậm, làm mất hàng hay mất rồng (D15.37).
- Không có tàu, đò, vé, phí hay kim cương (D15.12, D15.16).
- Không hiện đoàn của người chơi khác (D15.05).
- Không có tài nguyên mới lấy từ biển trong P2.

## 6. Phase và cờ

| Phần | Phase | Cờ |
|---|---|---|
| Bay trên biển §2, yếu tố §3 | P2 | `mission_rules.enabled = false`; mở theo cổng P2 và HQ ≥ 3 |
| Điểm nguy hiểm trên biển | P2, vùng sau | Chưa có POI trong REG_001 |

## 7. Chấp nhận

1. Mọi loài trong 30 loài tới được cả 24 điểm và về Bến Khởi Hành bằng cách bay.
2. Mọi đoàn tới cùng một điểm có cùng thời gian đi khi không có bonus; tổng phút khớp cột Bay ở bảng §2 của S72.
3. Không yếu tố biển hay thời tiết nào làm đổi giờ tới.
4. Thu hồi giữa biển: đoàn quay về từ vị trí đang có, giữ hàng.
5. Mọi rig rồng có clip bay trên bản đồ (`fly_*` hoặc `glide_*`) trước khi P2 mở.

## 8. Điểm cần chốt

1. Ba clip `glide_*` đã có đặc tả ở AN11 nhưng chưa nhập vào `animation_specs`/`animation_keyframes` và chưa có VFX vệt mây; làm cùng đợt art P2.
2. `dragon_profiles.movement_mode` giữ nguyên cho dáng đi trên đảo; nếu muốn mọi rồng bay cả trên đảo thì là thay đổi catalog P1 riêng.
