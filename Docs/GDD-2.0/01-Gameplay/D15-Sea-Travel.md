# D15 — Di chuyển trên biển và các yếu tố biển (SEA_TRAVEL_V1, ứng viên P2)

**Thuộc [D15 Bản đồ thế giới](D15-WorldMap.md).** Trang này gom lại một chỗ: đoàn rồng đi trên biển thế nào, và yếu tố biển nào có tác động thật tới gameplay, yếu tố nào chỉ là cảnh. Phần hình ảnh và màn hình ở [hải đồ S72 §14](../06-UX-UI/screens/S72-world-map-design.md#14-hải-đồ-đi-biển-cho-đúng) (W80, W81).

**Trạng thái:** P2, đang tắt (`mission_rules.enabled = false`). §2 và §3 chỉ diễn giải luật và dữ liệu đã có (D15.11–15, D15.36–37, `mission_rules`, `world_routes`, `dragon_profiles.movement_mode`), không đổi số. §4 **Hải lưu** được người dùng duyệt ngày 2026-12-08 (chỉ hải lưu cố định; thời tiết vẫn là cảnh). Dữ liệu ở `mission_rules.sea_current` (`SEA_CURRENT_V1`, `enabled = false`), bật riêng sau khi P2 mở. Không đổi tốc độ gốc, giá hay nguồn tài nguyên. Kiểm bằng `GameData/GCD-1.0/validate-sea-travel.mjs`.

## 1. Tóm tắt

- Trên biển, đoàn **không lái tự do**. Máy chủ chọn đường theo các tuyến biển cố định (luồng có phao), đổi phương thức ở bến của mỗi đảo, rồi chốt giờ tới lúc gửi đoàn.
- Mỗi loài rồng có một cách đi: **bay** (10 loài), **bơi** (5 loài) hoặc **đi bộ** (15 loài). Ai không tự qua được biển thì được **người lái đò chở qua, miễn phí** (Bà Lái Đò Mây và các người lái đò của bà). Không ai bị kẹt, không có tàu để mua.
- Biển tác động tới game qua 5 thứ: đoàn gồm rồng gì, luồng và bến, hải đồ chưa mở, điểm nguy hiểm có biểu tượng, và hải lưu cố định (Dòng Ấm). Gió, sóng, thủy triều, bão, độ sâu, ngày đêm **chỉ là cảnh**.

## 2. Cách di chuyển trên biển

### 2.1 Cách đi của từng loài

Lấy từ `dragon_profiles.json` (`movement_mode`). Mỗi loài chỉ có một cách đi. Cả 30 loài đều có ở P1, không gắn với gói trả tiền nào.

| Cách đi | Số loài | Loài (nguồn) | Trên chặng biển | Trên chặng đất |
|---|---|---|---|---|
| 🕊 Bay | 10 | Rồng Lửa, Mây, Sét, Bình Minh, Hoàng Hôn (PvE 005–009); Rồng Gió, Tuyết, Chớp, Nắng, Sương (quest 001–005) | Tự bay, 30 ô/giờ | Tự bay, 30 ô/giờ |
| 🌊 Bơi | 5 | Rồng Nước, San Hô, Sóng, Hàn Hải, Vực Sâu (quest 006–010) | Tự bơi, 24 ô/giờ | Lên vận chuyển NPC, 24 |
| 🐾 Đi bộ | 15 | Rồng Mộc (tutorial), Rêu, Dương Xỉ, Nấm, Cổ Thụ, Đá, Quặng, Núi Lửa, Sa Thạch, Băng Sơn, Dòng Sông, Lốc, Tinh Vân, Nguyệt, Hắc Xà | Lên thuyền NPC, 24 | Đi bộ 18 hoặc NPC 24, máy chủ chọn nhanh hơn (luôn là NPC) |

Nguyên tố không đổi tốc độ (D15.15, D09.34). Rồng Dòng Sông có tên gợi nước nhưng dữ liệu ghi là đi bộ (thân rắn); giữ nguyên, ghi ở §8.

### 2.2 Chọn phương thức cho từng chặng

Dữ liệu: 15 tuyến biển cho phép bay, bơi, vận chuyển NPC; 11 tuyến đất cho phép đi bộ, bay, vận chuyển NPC (`world_routes.allowed_modes`). Tốc độ ở `travel_speed_tiles_per_hour`. Máy chủ làm cho **từng chặng** như sau:

1. Nếu mọi rồng trong đoàn tự đi được trên địa hình đó, tốc độ đoàn là tốc độ của rồng chậm nhất (`team_speed`).
2. Vận chuyển NPC luôn có trên mọi tuyến (`npc_transport_available = true`), cả đoàn đi chung ở 24 ô/giờ.
3. Máy chủ lấy cách nào có giờ tới sớm hơn (`route_policy`: ETA nhỏ nhất). Có rồng không tự đi được thì chỉ còn cách 2.

| Đoàn | Chặng biển | Chặng đất |
|---|---|---|
| Toàn rồng bay | Bay 30 | Bay 30 |
| Bay + bơi | Bơi 24 (theo rồng bơi) | NPC 24 |
| Toàn rồng bơi | Bơi 24 | NPC 24 |
| Có rồng đi bộ | Thuyền NPC 24 | NPC 24 |

Hệ quả: khi tắt hải lưu, **chỉ đoàn toàn rồng bay là nhanh hơn**, vì bơi và thuyền NPC đều 24 ô/giờ nên rồng bơi chưa có lợi gì trên biển. Hải lưu ở §4 sửa điểm này mà không vượt rồng bay.

Vận chuyển NPC là **người lái đò chở rồng**: trên chặng biển, rồng nằm trên đò, người lái đò chèo theo luồng. Trên chặng đất (chỉ gặp khi đoàn có rồng bơi), đội của người lái đò kéo đò trên con lăn (đề xuất art). Cả hai chỉ là hình ảnh của một phương thức (D15.12). Trong UI người chơi thấy "Đò" thay cho "Thuyền NPC"; khóa dữ liệu vẫn là `npc_transport`.

### 2.3 Một chuyến đi biển

Theo trạng thái trong `mission_rules.states`:

| Trạng thái | Người chơi thấy trên hải đồ | Luật |
|---|---|---|
| `preparing` | Xem trước hải trình (W81): đường vàng, bảng chặng, phương thức từng chặng, tổng phút, giờ tới, năng lượng giữ để về | `UI_world_map_preview` trả đường chính xác; đường chốt theo version bản đồ |
| `outbound` | Đoàn rời bến gỗ của Bến Khởi Hành. Biểu tượng đổi theo chặng: cánh, sóng, thuyền, chân | Client nội suy dọc spline, máy chủ giữ thời điểm thật |
| Qua bến giữa đường | Hoạt cảnh lên/xuống thuyền hoặc cất cánh dưới 1 giây | **Không cộng thêm thời gian** vào giờ tới; đổi phương thức chỉ là hình |
| `arrived` → `working` | Đoàn cập bến của đảo đích, nhận quyền khai thác nếu đến trước | D15.23, khóa nguyên tử |
| `returning` | Đi ngược lại, phương thức tính lại theo chiều về | Đầy tải, cạn mỏ, giữ năng lượng về, hết 8 giờ, thu hồi, mất quyền (`stop_conditions`) |
| `completed` | Đoàn cập Bến Khởi Hành, hàng vào kho | Nhập một lần, giải phóng cả đoàn (D15.28) |

Biển không làm tốn thêm năng lượng, không làm đói hay giảm sức khỏe nhanh hơn trên đất. Năng lượng tính theo giờ như mọi chuyến.

### 2.4 Thu hồi khi đang ở giữa biển

- Đoàn quay đầu ngay tại vị trí đang có trên chặng, đi ngược chặng đó rồi theo đường ngắn nhất về bến (D15.27). Không dịch chuyển tức thời, không kẹt giữa biển, không mất hàng đã lấy.
- Phương thức của phần đường về được tính lại theo chiều về (khi bật hải lưu, chiều về về tây thường chậm hơn chiều đi; xem trước thu hồi hiện giờ về mới).
- Alpha chỉ có thu hồi, chưa cho đổi đích giữa đường (D15.36).

### 2.5 Offline, mất mạng, đổi bản đồ

- Đăng xuất: đoàn vẫn đi và làm theo timestamp, không tự mở chuyến mới (D15.34).
- Mất mạng: hải đồ chỉ đọc, không xếp lệnh để tự gửi sau (D15.35).
- Đổi version bản đồ: đoàn đang đi hoàn thành theo đường đã chốt, hoặc máy chủ thu hồi miễn phí, không mất hàng (D15.48).

### 2.6 Vận chuyển NPC: người lái đò chở rồng

- Theo ý người dùng (2026-12-09): phương tiện qua biển là **người lái đò chở rồng**, không phải tàu hay thuyền buồm. Người đứng đầu là Bà Lái Đò Mây trong [LORE](../02-World-Art-Audio/LORE.md) (chủ đò đưa rồng không bay vượt biển); mỗi đoàn có một người lái đò riêng, đón ở bến đi và trả ở bến tới.
- Đò chở được cả đoàn (tối đa 3 rồng khai thác, 5 rồng chiến đấu); rồng lớn thì đò dài hơn, chỉ khác hình.
- Người lái đò có vài câu thoại ngắn ở bến (chào, "ngồi vững nhé", "xuôi Dòng Ấm hôm nay"); không có nhiệm vụ, quà hay hảo cảm.
- **Miễn phí, không giới hạn số chuyến, không chiếm ô đoàn, không hỏng, không chìm.** Không có công trình, tàu, vé hay nâng cấp phải mua (D15.12). Không có kim cương để đi nhanh hơn (D15.16).
- Đồ trang trí cho đò (màu đò, đèn lồng, cờ) chỉ có thể xét sau cổng soft launch theo mô hình cosmetic-first; không đổi tốc độ. Hiện không có SKU nào.

## 3. Các yếu tố biển và tác động tới game

Luật gốc: địa hình và thời tiết chủ yếu là hình ảnh; nguy hiểm thật chỉ ở điểm có biểu tượng rõ; không có ngẫu nhiên làm mất rồng (D15.37). Bảng dưới áp luật đó cho từng yếu tố.

| Yếu tố | Tác động gameplay? | Luật | Vì sao |
|---|---|---|---|
| Cách đi của loài | **Có** | §2.1–2.2: quyết định tốc độ và phương thức từng chặng | Cho lý do chọn đội hình, không cần trả tiền |
| Luồng và bến | **Có** | Chỉ đi theo 15 tuyến biển cố định; đổi phương thức ở bến; đường máy chủ chọn (D15.13) | Biết trước, công bằng, dễ kiểm |
| Hải đồ chưa mở (sương biển) | **Có** | Điểm chưa khám phá không lộ tên, loại, tồn kho; mở khi tới hoặc do thám (D15.06, D15.31) | Động lực khám phá |
| Điểm nguy hiểm trên biển (xoáy nước, rạn ngầm, sinh vật biển) | **Có, chỉ khi là điểm có biểu tượng** | Là POI riêng, người chơi tự chọn làm đích, trận PvE theo `encounter`; **tuyến không bao giờ đi xuyên qua**. REG_001 hiện chưa có điểm loại này | Nguy hiểm phải thấy trước và tự chọn (D15.30, D15.37) |
| Hải lưu | **Có** (đã duyệt, cờ riêng) | §4: cố định theo tuyến và chiều đi, hiện trong xem trước, chốt khi gửi | Biển có "tính cách" mà không ngẫu nhiên |
| Độ sâu nước | Không | Ba dải màu quanh đảo (§14.1 S72) | Chỉ để đọc bản đồ |
| Rạn, đá, xác tàu trang trí | Không | Rải ngoài luồng, chú giải ghi "chỉ cảnh" | Có chất biển, không cản đường |
| Gió, sóng | Không | Hoạt cảnh mặt nước, buồm | D15.37 |
| Thủy triều | Không | Chỉ đổi mép cát theo giờ, không mở hay đóng điểm | Nếu có tác dụng sẽ ép người chơi canh giờ, trái nhịp 2–4 phiên/ngày |
| Bão | Không | Có thể đổi bầu trời trong sự kiện LiveOps; không đóng tuyến, không làm chậm, không làm hỏng thuyền | Không phạt người chơi vắng mặt |
| Ngày đêm | Không | Đèn trên thuyền và bến ban đêm (D15.38) | Không ép chơi đêm |
| Nước mặn với sinh học rồng | Không | Không tốn thêm năng lượng, no, sức khỏe | Giữ sinh học D06 như trên đất |

## 4. Hải lưu (SEA_CURRENT_V1, đã duyệt, đang tắt)

### 4.1 Luật

- Quần đảo có một dòng ấm chảy từ tây sang đông dọc chuỗi đảo (tên đề xuất **Dòng Ấm**, khớp LORE "biển ấm"; cần duyệt cùng LORE).
- Mỗi chặng biển có hệ số `c` là thành phần hướng đông của chặng theo chiều đi: `c = Δx / độ dài`, từ −1 (đi thẳng về tây) tới +1 (đi thẳng về đông). Chặng đất có `c = 0`.
- Tốc độ trên chặng biển:
  - Bơi: `24 × (1 + 0,20 · c)`, tức 19,2 tới 28,8 ô/giờ.
  - Thuyền NPC: `24 × (1 + 0,10 · c)`, tức 21,6 tới 26,4 ô/giờ.
  - Bay: không đổi, 30 (bay trên mặt nước).
- Máy chủ vẫn chọn cách nhanh nhất cho từng chặng (§2.2). Đoàn bơi đi ngược dòng sẽ tự lên thuyền NPC, nên **không đoàn nào chậm hơn đoàn đi thuyền**.
- Dữ liệu: `mission_rules.sea_current` gồm `enabled = false`, `direction = east`, `swim_bp = 2000`, `npc_transport_bp = 1000`, `fly_bp = walk_bp = 0`.
- Hệ số tính một lần từ tọa độ và ghim theo version bản đồ. Không đổi theo giờ, ngày hay mùa. Xem trước hiện, gửi rồi thì chốt.

### 4.2 Kết quả trên dữ liệu REG_001

Tính bằng `validate-sea-travel.mjs` trên 24 điểm và 26 tuyến hiện có. "Thuyền" là đoàn có rồng đi bộ. Đơn vị phút; "khứ hồi" so với khi không có hải lưu.

| Điểm | Bay (đi / về) | Bơi: không hải lưu → có hải lưu (đi / về) | Thuyền: có hải lưu (đi / về) | Khứ hồi bơi | Khứ hồi thuyền |
|---|---|---|---|---|---|
| Bãi quả Lộc (POI_001) | 4 / 4 | 5 / 5 → 4,2 / 5,6 | 4,5 / 5,6 | −2,8% | +1,0% |
| Rừng Gió Nhẹ (POI_005) | 18,5 / 18,5 | 23,1 / 23,1 → 19,7 / 25,3 | 21,3 / 25,3 | −2,5% | +0,8% |
| Mỏ tinh thể Lam (POI_009) | 30,8 / 30,8 | 38,5 / 38,5 → 35,1 / 40,7 | 36,7 / 40,7 | −1,5% | +0,5% |
| Rừng Bóng Núi (POI_015) | 60,6 / 60,6 | 75,7 / 75,7 → 68,9 / 80,1 | 72,1 / 80,1 | −1,6% | +0,5% |
| Đảo Hội Ngộ (POI_024) | 72,6 / 72,6 | 90,7 / 90,7 → 83,0 / 95,6 | 86,6 / 95,6 | −1,5% | +0,4% |

Trên cả 23 điểm: khứ hồi đoàn bơi nhanh hơn 1,3–2,8%, đoàn thuyền chậm hơn 0,4–1,0%, đoàn bay không đổi. Chiều đi luôn nhanh hơn chiều về.

### 4.3 Tác động kinh tế và nhịp chơi

- **Không thêm nguồn hay chỗ tiêu tài nguyên.** Sản lượng mỗi giờ, sức tải, 8 giờ làm tối đa, tồn kho và hồi mỏ giữ nguyên. Hải lưu chỉ dời giờ tới vài phút.
- Lệch lớn nhất là 2,7 phút khứ hồi (đoàn bơi tới Đảo Hội Ngộ, nhanh hơn). Với 2–4 phiên mỗi ngày, mỗi ô đoàn vẫn chạy cùng số chuyến mỗi ngày, nên tổng tài nguyên vào kho không đổi và mốc HQ25 ≥ 180 ngày không bị ảnh hưởng.
- **Không P2W:** rồng bơi lấy từ quest 006–010 miễn phí; không có cách trả tiền để đổi dòng hay đi nhanh hơn.
- Rồng bơi có chỗ đứng riêng trên biển (chiều đi nhanh hơn thuyền tới 20%) nhưng vẫn chậm hơn rồng bay.

### 4.4 Hiển thị

- Hải đồ: mũi tên mờ trên mặt nước chỉ hướng dòng, chú giải "Dòng Ấm: bơi và thuyền nhanh hơn khi đi về đông".
- Bảng chặng W81 thêm cột **Dòng**: "↗ thuận", "↙ ngược" hoặc "—". Tổng phút và giờ tới lấy từ máy chủ như cũ.
- Xem trước thu hồi hiện giờ về đã tính dòng.
- W81 vẽ trạng thái đã bật: đoàn có rồng đi bộ tới Rừng Gió Nhẹ đi 3 chặng thuận dòng, 13,6 + 2,3 + 5,4 = 21 phút (tắt hải lưu là 23 phút như bảng §2 của S72).

### 4.5 Phương án đã cân nhắc và không chọn

- **Biển động theo ngày** (lặng, gió thuận, sóng lớn đổi giờ tới tới 15%, báo trước 24 giờ): người dùng không chọn. Làm người chơi canh ngày "biển lặng", thêm biến số cho mô phỏng kinh tế, và trái D15.37.
- **Bão đóng tuyến, thuyền chìm, rồng bị thương trên biển:** trái D15.37 và luật rồng không chết.
- **Tàu riêng của người chơi, nâng cấp tàu:** trái D15.12, dễ thành bán sức mạnh.

## 5. Không làm

- Không lái tự do, không vẽ đường tùy ý (D15.13).
- Không có yếu tố ngẫu nhiên nào trên biển làm chậm, làm mất hàng hay mất rồng (D15.37).
- Không có tàu, vé, phí hay kim cương để qua biển nhanh hơn (D15.12, D15.16).
- Không hiện thuyền hay đoàn của người chơi khác trên biển (D15.05).
- Không có tài nguyên mới lấy từ biển (ngọc trai, cá) trong P2; muốn thêm phải qua quyết định kinh tế D11 riêng.

## 6. Phase và cờ

| Phần | Phase | Cờ |
|---|---|---|
| Di chuyển trên biển §2, yếu tố §3 | P2 | `mission_rules.enabled = false`; mở theo cổng P2 và HQ ≥ 3 |
| Hải lưu §4 | P2, đã duyệt | `mission_rules.sea_current.enabled = false`; bật riêng sau khi P2 mở |
| Điểm nguy hiểm trên biển | P2, vùng sau | Chưa có POI trong REG_001 |
| Đồ trang trí thuyền | Sau soft launch | Không có SKU |

## 7. Chấp nhận

1. Mọi loài trong 30 loài tới được cả 24 điểm và về được Bến Khởi Hành (mọi tuyến đều có vận chuyển NPC).
2. Đoàn có rồng đi bộ đi biển bằng thuyền NPC; đoàn toàn rồng bay không bao giờ bị ép đi thuyền.
3. Đổi phương thức ở bến không cộng thêm thời gian; tổng phút khớp bảng §2 của S72 khi hải lưu tắt.
4. Thu hồi giữa biển: đoàn quay về từ vị trí đang có, giữ hàng, không dịch chuyển tức thời.
5. Không yếu tố thời tiết, thủy triều hay bão nào làm đổi giờ tới.
6. Khi bật hải lưu: không đoàn nào chậm hơn đoàn đi thuyền trên cùng đường; khứ hồi lệch không quá ±5% so với khi tắt; đoàn bay không đổi.

## 8. Điểm cần chốt

1. Tên **Dòng Ấm** cần duyệt cùng LORE.
2. Rồng Dòng Sông là thân rắn đi bộ, không bơi. Giữ theo dữ liệu; nếu muốn đổi sang bơi thì là thay đổi catalog P1 riêng.
3. Hình đò kéo trên con lăn ở chặng đất là đề xuất art.
