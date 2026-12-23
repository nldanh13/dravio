# D12 — Nghiên cứu: đặc tả chi tiết

**Tài liệu bổ trợ cho [D12-Research.md](D12-Research.md) | 2026-12-05.** Tài liệu này không thêm quyết định mới. Nó diễn giải D12.01–50 và D24.13–15 thành công thức, danh mục nút khởi điểm, luồng trạng thái, lệnh máy chủ, dữ liệu, giao diện và trường hợp biên. Tên nút theo danh mục D12 §27; hiệu ứng từng cấp, giá và thời gian là **baseline thử nghiệm**, cân chỉnh bằng mô phỏng và playtest (D24). Số liệu kinh tế dùng chung [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md).

Đã đối chiếu các ràng buộc từ D04 (D04.26, .28–29, .31, .34–35), D07.41, D07.47, D08.04, D10.12, D11 (D11.02–05, .30–32, .39–43, .48–50) và GEN-REGION-COMPLIANCE.

---

## 1. Mục tiêu trải nghiệm

| Mục tiêu | Cách D12 đáp ứng | Quyết định |
|---|---|---|
| Mỗi lần mở game đều có việc để làm | Phiên chơi trung vị 5–6 phút, khoảng 4 phiên/ngày. Thời đại I xong trong 1 phiên; thời đại II–III xong giữa 2 phiên; thời đại IV–V chạy qua đêm. Đặt trước 1 nút nên Học viện không trống khi offline | D12.18, .20 |
| Tiến trình có ý nghĩa, cảm nhận được | Ưu tiên nút mở khóa; nút chỉ số tối thiểu 5% mỗi cấp; có trần hiển thị | D12.06, .29, .47 |
| Tự chủ, không bị dắt | Không gợi ý tự động, không nút loại trừ, không công nghệ ẩn, thấy trước thời đại kế | D12.08, .10, .42, .43 |
| Không phạt, không làm phiền | Chiến đấu không ảnh hưởng nghiên cứu, thông báo đẩy mặc định tắt | D12.24, .36 |
| Trả tiền không mua sức mạnh tuyệt đối | Không bán slot, không bắt buộc kim cương, giới hạn mua tinh thể theo ngày, sự kiện không giảm giá kim cương | D12.03, .04, .38, .41 |
| Nhiều mục tiêu song song | 4 nhánh, 2 slot, nhiều tiền đề chéo nhánh: một nhánh bị chặn thì vẫn còn nhánh khác ("mật độ mục tiêu") | D12.12, .16, .21 |

**Bài học từ game tham khảo**
- **Rise of Kingdoms**: cây Kinh tế/Quân sự rất dài; người chơi miễn phí "rất khó" mở hết trong nhiều tháng đến nhiều năm, nên phải dùng tài khoản phụ hoặc tăng tốc. Wings to Light tránh điều này bằng trần 48 giờ mỗi cấp, giảm thời gian cho thời đại cũ, và danh mục khởi điểm nhỏ (49 nút) mà mỗi thời đại xong trong vài ngày sau khi mở (§3.4); cây dài thêm qua bản cập nhật có phiên bản (D12.48).
- **Clash of Clans**: phòng thí nghiệm chạy riêng, không chiếm thợ, điều mà D12.19 cũng chọn. Supercell nhiều lần phải cắt giảm thời gian và chi phí vì cuối game quá dài (nâng phòng thí nghiệm cấp 12 vẫn mất 11 ngày 12 giờ). Wings to Light đặt trần ngay từ đầu, thay vì cắt giảm về sau.
- **Mật độ mục tiêu** (ironSource): người chơi bỏ game khi bị kẹt; nhiều mục tiêu song song giúp giữ chân. Điều này ủng hộ việc dùng 4 nhánh, 2 slot và tiền đề chéo.

---

## 2. Thời đại và nhịp mở khóa (D12.11, D12.49)

| Thời đại | Nhà chính | Nút khởi điểm (S + U) | Thời gian gốc mỗi cấp (D24) | Slot | Tài nguyên | Nút mở khóa tiêu biểu |
|---|---:|---:|---|---:|---|---|
| I Khởi nguyên | 1 (Học viện từ nhà chính 3) | 12 (10 + 2) | 1–30 phút | 1 | Cơ bản | Phân tích gen cơ bản, thao luyện đội hình |
| II Khai phá | 5 | 10 (4 + 6) | 30 phút–2 giờ | 1 | Cơ bản | Chuyên môn công trình, hàng chờ xây thêm, slot ấp thứ hai |
| III Phát triển | 10 | 12 (7 + 5) | 2–8 giờ | **2** | Thêm tinh thể 5% | Slot nghiên cứu thứ hai, tháp hộ vệ, di tích III |
| IV Thịnh vượng | 18 | 9 (4 + 5) | 8–24 giờ | 2 | Như trên, vật phẩm cho nút hiếm | Slot ấp thứ ba, trạm hỗ trợ phòng thủ |
| V Đỉnh cao | 25 | 9 (4 + 5) | 12–48 giờ | 2 | Như trên | Phân tích di truyền hoàn chỉnh, thám hiểm cao cấp |

- Mỗi slot có 1 nghiên cứu đang chạy và tối đa 1 đặt trước (D12.20, D12.49).
- Slot 2 là nút "Slot nghiên cứu thứ hai" (Kinh tế III, §4.3); chỉ cần thời đại III, không tự mở vì cấp Học viện (D12.21, D12.49).

---

## 3. Công thức

### 3.1 Thời gian gốc (D24.14)
```
T_gốc(nút, cấp) = min(trần(thời đại), T_min(thời đại) × 1,6^(cấp − 1) × hệ_số_loại)
hệ_số_loại = 1,0 (S, chỉ số) | 1,5 (U, mở khóa)
T_min = I: 1 phút | II: 30 phút | III: 2 giờ | IV: 8 giờ | V: 16 giờ
trần  = I: 30 phút | II: 2 giờ | III: 8 giờ | IV: 24 giờ | V: 48 giờ
```
Riêng cấp 1 của "Canh tác" (nút đầu tiên trong Hành trình đầu tiên) có thời gian 0 và miễn phí (D12.30).

### 3.2 Giảm thời gian (D12.23, .35, .38; D24.14)
```
giảm_tổng = min(70%, giảm_Học_viện + giảm_thời_đại_cũ + giảm_sự_kiện)
giảm_Học_viện    = 2% × (cấp Học viện − 1), tối đa 30%
giảm_thời_đại_cũ = 50% nếu thời đại của nút < thời đại hiện tại, ngược lại 0
giảm_sự_kiện     = 20% cuối tuần đầu mỗi tháng UTC, khi bắt đầu (D20.35)
T_thực = làm_tròn_lên_phút(T_gốc × (1 − giảm_tổng))
```
- Các khoản giảm **cộng dồn rồi chặn trần 70%**, không nhân với nhau, trước trợ giúp liên minh và tăng tốc.
- T_thực được **khóa lúc bắt đầu** (D12.32): sự kiện bắt đầu hay kết thúc giữa chừng không đổi thời điểm xong.
- Trợ giúp liên minh (D16.16) và vật phẩm tăng tốc (D19.28) áp sau; ngưỡng miễn phí (D12.05, D04.29) áp sau cùng.

**Ví dụ**: nút chỉ số thời đại II, cấp 3, Học viện cấp 9, người chơi đang ở thời đại III, có sự kiện:
T_gốc = 30 phút × 1,6² = 76,8 phút → giảm = 16% + 50% + 20% = 86%, chặn còn 70% → T_thực = 24 phút.

### 3.3 Chi phí (D24.13)
```
tổng_giá(cấp) = giá_cấp1(thời đại, loại) × 1,5^(cấp − 1)
tài nguyên chính 55%, tài nguyên phụ 45% của tổng_giá
tinh_thể = +5% tổng_giá từ thời đại III
giá_cấp1: S ở mức sàn khung D24, U bằng 2,5 lần S
```
| Thời đại | Khung giá cấp 1 (D24) | S cấp 1 | S cấp 3 | U |
|---|---|---|---|---|
| I | 200–1.000 | 1 phút: 110 + 90 | 3 phút: 248 + 202 | 2 phút: 275 + 225 |
| II | 1.000–4.000 | 30 phút: 550 + 450 | 1 giờ 17 phút: 1.240 + 1.010 | 45 phút: 1.380 + 1.130 |
| III | 4.000–15.000 | 2 giờ: 2.200 + 1.800 + 200 tinh thể | 5 giờ 7 phút: 4.950 + 4.050 + 450 tinh thể | 3 giờ: 5.500 + 4.500 + 500 tinh thể |
| IV | 15.000–60.000 | 8 giờ: 8.250 + 6.750 + 750 tinh thể | 20 giờ 29 phút: 18.600 + 15.200 + 1.690 tinh thể | 12 giờ: 20.600 + 16.900 + 1.880 tinh thể |
| V | 60.000–200.000 | 16 giờ: 33.000 + 27.000 + 3.000 tinh thể | 40 giờ 58 phút: 74.300 + 60.800 + 6.750 tinh thể | 24 giờ: 82.500 + 67.500 + 7.500 tinh thể |

| Nhánh | Tài nguyên chính | Tài nguyên phụ |
|---|---|---|
| Kinh tế | Gỗ | Đá |
| Rồng | Thức ăn | Vàng |
| Chiến đấu | Vàng | Đá |
| Khám phá | Gỗ | Thức ăn |

- Nút hiếm ở thời đại IV–V cần thêm 1–3 vật phẩm đặc biệt (D12.04); vật phẩm nghiên cứu đặc biệt mua tối đa 1/ngày/loại (D24.16).
- Không bao giờ cần kim cương; kim cương chỉ để tăng tốc.
- Chi phí trừ **lúc bắt đầu** (D11.41). Cùng nút, cùng cấp, cùng phiên bản thì mọi tài khoản trả như nhau (D12.17).
- Kiểm tra: chi phí lớn nhất (V, S cấp 3, 135.000) nhỏ hơn ngưỡng bảo vệ ở nhà chính 25 (1,55 triệu), nên người chơi tích đủ mà không bị cướp.

**Rủi ro cân bằng cần simulator D24**: với khung D24, nghiên cứu liên tục 2 slot ở đầu thời đại III (nhà chính 10–13) cần khoảng 75–120% sản lượng cơ bản, cao hơn mục tiêu 25–35%. Nghĩa là nghiên cứu thời đại III bị giới hạn bởi tài nguyên chứ không bởi thời gian, cho đến khoảng nhà chính 15–17. Cuối thời đại IV–V tỷ lệ về khoảng 20–30%. Không tự đổi khung D24; đề xuất D24 xem lại khi chạy mô phỏng.

### 3.4 Ước lượng tổng thời gian (danh mục khởi điểm, chưa giảm)
S có 3 cấp (1 + 1,6 + 2,56 = 5,16 × T_min), U có 1 cấp (1,5 × T_min).

| Thời đại | S | U | Tổng giờ | Slot | Số ngày nếu chạy liên tục |
|---|---:|---:|---:|---:|---:|
| I | 10 | 2 | ~0.89 | 1 | ~0.04 |
| II | 4 | 6 | ~14.82 | 1 | ~0.62 |
| III | 7 | 5 | ~87.24 | 2 | ~1.82 |
| IV | 4 | 5 | ~225.12 | 2 | ~4.69 |
| V | 4 | 5 | ~450.24 | 2 | ~9.38 |
| Tổng | 29 | 23 | ~778.31 | | **~16.54 ngày** |

Thời đại mở theo nhà chính (tuần đến tháng), nên mỗi thời đại xong trong vài ngày sau khi mở và giữa các thời đại Học viện có thể trống. Giảm thời đại cũ 50% làm người vào muộn bắt kịp nhanh. Muốn Học viện luôn có việc thì thêm nút qua bản cập nhật có phiên bản (D12.48), không kéo dài nút hiện có.

---

## 4. Danh mục nút khởi điểm (D12 §27, D12.49)

ID ổn định dạng `thời đại-nhánh-tên` (D12.49). S: 3 cấp, +5% mỗi cấp; U: 1 cấp. Tiền đề chỉ ghi khi có.

### 4.1 Thời đại I
| ID | Nhánh | Tên | Loại | Hiệu ứng | Tiền đề |
|---|---|---|---|---|---|
| i-kt-canh-tac | Kinh tế | Canh tác | S | Sản lượng thức ăn +5/10/15%. Cấp 1 miễn phí, xong ngay (D12.30) | |
| i-kt-khai-khoang-vang | Kinh tế | Khai khoáng vàng | S | Sản lượng vàng +5/10/15% | Canh tác c1 |
| i-kt-ky-thuat-xay | Kinh tế | Kỹ thuật xây | S | Tốc độ xây +5/10/15% | Canh tác c1 |
| i-kt-bao-quan | Kinh tế | Bảo quản | S | Đệm nội bộ +1/2/3 giờ (trần 24 giờ, D24.09) | Canh tác c1 |
| i-r-dinh-duong | Rồng | Dinh dưỡng | S | No giảm chậm hơn 5/10/15% | |
| i-r-phan-tich-gen | Rồng | Phân tích gen cơ bản | U | Phân tích gen cấp 1: hiện 1 đặc điểm chưa biết, không đổi genome (D07.41) | Có 1 rồng trưởng thành |
| i-r-hoi-nang-luong | Rồng | Hồi năng lượng | S | Hồi năng lượng +5/10/15% | |
| i-cd-tan-cong | Chiến đấu | Tấn công | S | Tấn công +5/10/15% | |
| i-cd-phong-thu | Chiến đấu | Phòng thủ | S | Phòng thủ +5/10/15% | |
| i-cd-thao-luyen | Chiến đấu | Thao luyện đội hình | U | Chế độ thử đội hình; không khóa lệnh cơ bản | |
| i-kp-tham-do | Khám phá | Thăm dò địa hình | S | Tầm quét điểm tài nguyên +1/2/3 ô | |
| i-kp-suc-tai | Khám phá | Sức tải | S | Sức tải đoàn khai thác +5/10/15% | |

### 4.2 Thời đại II
| ID | Nhánh | Tên | Loại | Hiệu ứng | Tiền đề |
|---|---|---|---|---|---|
| ii-kt-san-luong-go-da | Kinh tế | Sản lượng gỗ | S | Sản lượng gỗ +5/10/15%; giữ ID cũ | Khai khoáng vàng c2 |
| ii-kt-san-luong-da | Kinh tế | Sản lượng đá | S | Sản lượng đá +5/10/15% | Khai khoáng vàng c2 |
| ii-kt-chuyen-mon | Kinh tế | Chuyên môn công trình | U | Mở chuyên môn công trình (D04.31) | Kỹ thuật xây c1 |
| ii-kt-hang-cho-xay | Kinh tế | Hàng chờ xây thêm | U | Hàng chờ xây +1 (D04.34) | Kỹ thuật xây c2 |
| ii-r-slot-ap-2 | Rồng | Slot ấp thứ hai | U | Slot ấp +1 (D07.47) | Dinh dưỡng c1 |
| ii-r-pha-he | Rồng | Phân tích phả hệ nâng cao | U | Phân tích gen cấp 2: hiện allele lặn | Phân tích gen cơ bản |
| ii-cd-khang | Chiến đấu | Kháng chiến đấu | S | Kháng nguyên tố +3/6/9 điểm (trong trần 60%, D24.34) | Phòng thủ c1 |
| ii-cd-thap-canh | Chiến đấu | Chuyên môn tháp canh | U | Mở chuyên môn cho tháp canh (D14) | Phòng thủ c1 |
| ii-kp-toc-do-hanh-trinh | Khám phá | Tốc độ hành trình | S | Tốc độ di chuyển đoàn +5/10/15% | Thăm dò c1 |
| ii-kp-di-tich-2 | Khám phá | Tiếp cận di tích II | U | Mở di tích vùng II (D15) | Thăm dò c2 |

Tổng 10 dòng. Consistency 1.3 chọn tách gỗ và đá; giữ ID cũ cho gỗ trước khi có dữ liệu production.

### 4.3 Thời đại III–V (tên theo D12 §27, hiệu ứng tóm tắt)
| Thời đại | Kinh tế | Rồng | Chiến đấu | Khám phá |
|---|---|---|---|---|
| III | Tinh thể S (+5/10/15%); **Slot nghiên cứu thứ hai U**; Tốc độ khai thác S; Ngưỡng bảo vệ S (+5/10/15%) | Phân tích tiềm năng U; Hàng chờ tiến hóa thêm U; Hiệu quả chăm sóc S (ấp, lớn nhanh +5/10/15%) | Hộ vệ S; Tháp hộ vệ U; Gia cố công trình S | Vận chuyển nâng cao S (cần Sức tải và Tốc độ hành trình); Di tích III U |
| IV | Hiệu suất công trình S (tốc độ xây +5/10/15%); Sức chứa đệm S (+1/2/3 giờ); Hàng chờ xây IV U (+1) | Dự báo gen nâng cao U; Slot ấp thứ ba U | Xuyên kháng S; Trạm hỗ trợ phòng thủ U | Sức tải nâng cao S; Di tích IV U |
| V | Tối ưu sản xuất S (mọi sản lượng +5/10/15%, trong trần từng loại); Bảo vệ tinh thể S; Hàng chờ xây V U (+1) | Phân tích di truyền hoàn chỉnh U; Hàng chờ tiến hóa thêm U | Kháng hiệu ứng S; Thử thách boss nâng cao U | Thám hiểm cao cấp U; Vận chuyển cao cấp S |

Nhánh Rồng chỉ chăm sóc, di truyền, tiến hóa; không cộng chỉ số chiến đấu, không tăng cấp kỹ năng (D10.12, D12 §27). Tiến hóa và học kỹ năng không bị khóa sau nút nào.

### 4.4 Trần chỉ số từ nghiên cứu (D24.15)
| Chỉ số | Trần từ nghiên cứu | Tổng các nút khởi điểm |
|---|---:|---:|
| Sản lượng từng tài nguyên | +30% | +30% (một nút riêng + Tối ưu sản xuất) |
| Tốc độ xây | +30% | +30% (Kỹ thuật xây + Hiệu suất công trình) |
| Ngưỡng bảo vệ | +30% | +15% |
| Đệm nội bộ | +6 giờ (trong trần 24 giờ) | +6 giờ |
| Sức tải đoàn | +30% | +30% (Sức tải + Sức tải nâng cao) |
| Tấn công, phòng thủ | +30% mỗi chỉ số | +15% |
| Giảm thời gian nghiên cứu (§3.2) | 70% tổng, Học viện tối đa 30% | |

Tổng bổ trợ sản xuất từ mọi nguồn (rồng, nghiên cứu, sự kiện) không vượt +100% (D24.15).

---

## 5. Trạng thái của một slot

~~~mermaid
stateDiagram-v2
 [*] --> Trống
 Trống --> ĐangChạy: Bắt đầu (trừ chi phí)
 ĐangChạy --> ĐangChạy_CóĐặtTrước: Đặt trước 1 nút (giữ chỗ)
 ĐangChạy_CóĐặtTrước --> ĐangChạy: Hủy đặt trước (giải phóng 100%)
 ĐangChạy --> Trống: Xong / hủy (hoàn 50%)
 ĐangChạy_CóĐặtTrước --> ĐangChạy: Xong / hủy, nút đặt trước đủ tài nguyên nên tự bắt đầu
 ĐangChạy_CóĐặtTrước --> ChờTàiNguyên: Xong, nút đặt trước thiếu tài nguyên
 ChờTàiNguyên --> ĐangChạy: Đủ tài nguyên (tự bắt đầu)
 ChờTàiNguyên --> Trống: Người chơi hủy
~~~

| Trạng thái | Ý nghĩa | Tài nguyên |
|---|---|---|
| Trống | Không có job | |
| Đang chạy | Có job, thời điểm kết thúc đã khóa | Đã trừ, không bị cướp (D11.42) |
| Đặt trước | Một nút chờ sau job hiện tại | Vẫn thuộc số dư; phần **vượt ngưỡng bảo vệ** có thể bị cướp (D11.39, D11.42, D12.37) |
| Chờ tài nguyên | Đến lượt nhưng thiếu, ví dụ vì bị cướp | Không giữ chỗ thêm, tự bắt đầu khi đủ (D11.43) |

---

## 6. Lệnh và kiểm tra trên máy chủ

Mọi lệnh có `request_id` để chống gửi lặp. Gửi lại cùng `request_id` thì nhận lại kết quả cũ, không trừ hai lần.

| Lệnh | Kiểm tra | Kết quả | Lỗi |
|---|---|---|---|
| `research.start(slot, tech, level)` | Slot trống, đúng thời đại, đủ điều kiện (D12.15), tiền đề, cấp = cấp hiện tại + 1, đủ tài nguyên | Trừ chi phí, lưu `start_at`, `end_at` | `SLOT_BUSY`, `ERA_LOCKED`, `REQ_MISSING`, `PREREQ_MISSING`, `LEVEL_INVALID`, `INSUFFICIENT` |
| `research.queue(slot, tech, level)` | Slot đang chạy, chưa có đặt trước, các điều kiện như trên với giả định job hiện tại đã xong | Giữ chỗ | `QUEUE_FULL`, như trên |
| `research.cancel(slot)` | Có job | Hoàn 50%; nếu có đặt trước thì bắt đầu ngay | `NO_JOB` |
| `research.unqueue(slot)` | Có đặt trước | Giải phóng 100% | `NO_QUEUE` |
| `research.speedup(slot, item | gems)` | Có job, vật phẩm hoặc kim cương hợp lệ | Lùi `end_at` | `NO_JOB`, `INSUFFICIENT` |
| `research.finish_free(slot)` | Thời gian còn lại ≤ ngưỡng (D04.29) | Xong ngay | `ABOVE_THRESHOLD` |
| `research.state()` | | Chạy tính lười (§7), trả về trạng thái | |

Không có lệnh mua slot, mua nút hay đặt lại cây.

---

## 7. Tính lười (D12.34)

```
function settle(player, now):
  for slot in player.research_slots:
    loop:
      if slot.job and slot.job.end_at <= now:
        apply_effect(slot.job, at = slot.job.end_at)        # chỉ số liên tục có hiệu lực từ end_at
        t = slot.job.end_at; slot.job = null
        if slot.queued:
          if can_pay(slot.queued, at = t): start(slot.queued, start_at = t); slot.queued = null
          else: slot.state = WAITING_RESOURCES; break
        else: break
      else if slot.state == WAITING_RESOURCES and can_pay(slot.queued, at = now):
        start(slot.queued, start_at = now); slot.queued = null
      else: break
```
- `settle` chạy khi người chơi mở game, trước mọi lệnh, và trước khi tính sản lượng hay cướp. Nhờ vậy hiệu ứng như "kho +15%" được áp đúng thời điểm khi tính lại D11.
- Offline nhiều ngày cũng chỉ cần 1 vòng lặp cho mỗi slot, không cần tác vụ quét định kỳ.
- Thời gian dùng đồng hồ máy chủ (D12.45). Máy chỉ hiển thị `end_at − now_server`.

---

## 8. Dữ liệu

**Danh mục chung, có phiên bản** (D12.17, §15 của D12-Research):
```json
{
  "catalog_version": 3,
  "techs": [{
    "id": "ii-kt-hang-cho-xay", "era": 2, "branch": "economy", "kind": "unlock", "max_level": 1,
    "prereqs": [{"id": "i-kt-ky-thuat-xay", "level": 2}],
    "requirements": [],
    "levels": [{"level": 1, "time_s": 2700,
                "cost": {"wood": 1375, "stone": 1125},
                "effects": [{"type": "build_queue_capacity", "add": 1}]}]
  }]
}
```
**Trạng thái người chơi** (Supabase, mỗi bảng một khóa chính):
| Bảng | Cột chính |
|---|---|
| `player_tech` | player_id, tech_id, level, completed_at |
| `research_slot` | player_id, slot_idx, tech_id, level, start_at, end_at, catalog_version, queued_tech_id, queued_level, state |
| `request_log` | player_id, request_id, result (giữ 24 giờ) |

- Lúc phát hành cấu hình, kiểm tra đồ thị tiền đề không có chu trình (DAG) và mọi nút đều có đường mở.
- Hồ sơ công khai chỉ đọc `max(era)` từ `player_tech` (D12.39).

---

## 9. Giao diện

| Màn | Nội dung |
|---|---|
| Cây | Tab 5 thời đại; tab kế tiếp hiển thị mờ (D12.43). Mỗi tab có 4 cột nhánh. Nút mở khóa có khung vàng; nút chỉ số tròn và hiện "cấp 2/3" |
| Trạng thái nút | Đã xong (✓), đang chạy (vòng tiến độ), đặt trước (đồng hồ cát), đủ điều kiện (sáng), thiếu điều kiện (tối, có biểu tượng khóa), xem trước (mờ) |
| Chi tiết nút | Hiệu ứng cấp này → cấp sau; chi phí, kèm số đang có (đỏ nếu thiếu); thời gian gốc và thực, ghi rõ từng khoản giảm; điều kiện ✓/✗, bấm để nhảy tới; nút Bắt đầu hoặc Đặt trước |
| Thanh slot | 1–2 slot ở đầu màn hình, đếm ngược theo giờ máy chủ; nút tăng tốc; nút "Xong miễn phí" khi dưới ngưỡng |
| Tổng hợp | Mỗi chỉ số hiện "+15% / trần 30%", bấm để lọc các nút liên quan (D12.47) |
| Hủy | Hộp xác nhận một lần: "Hủy và nhận lại 2.475 gỗ, 2.025 đá (50%)?" (D12.46) |
| Ngoài cây | Chấm đỏ trên Học viện khi có slot trống hoặc job đã xong. Thông báo đẩy mặc định tắt (D12.24) |

Màn hình ngang điện thoại, mọi vùng bấm tối thiểu 44 pt. Không có nhãn "nên làm" (D12.10).

---

## 10. Liên kết với hệ khác

| Hệ | D12 cung cấp | D12 nhận |
|---|---|---|
| D04 Công trình | Hàng chờ xây +, chuyên môn | Học viện dùng thợ để nâng; luật D04.26, D04.35 |
| D07 Di truyền | Phân tích gen, slot ấp | Điều kiện "có rồng trưởng thành" |
| D08 Tiến hóa | Hàng chờ tiến hóa thêm; không khóa tiến hóa | Điều kiện "có rồng cấp X" cho nút hiếm |
| D10 Kỹ năng | Không gì; học và nâng kỹ năng không qua nghiên cứu | Không bao giờ tăng cấp kỹ năng |
| D11 Kinh tế | Sản lượng, kho, khai thác | Chi phí, cướp theo D11.39–43 |
| D13/D14 | Khả năng, chỉ số chiến đấu có trần | Nội dung nhánh Chiến đấu |
| D15 Bản đồ | Vùng, loại nguồn mới | Nội dung nhánh Khám phá |
| D16 Liên minh | (Cây riêng) | Trợ giúp 1% hoặc 30 giây mỗi thành viên, tổng tối đa 10% (D16.16) |
| D20 Tiến trình | Huy hiệu thời đại, nhiệm vụ đầu | Lịch sự kiện, mốc thời đại |
| GEN-REGION-COMPLIANCE | Không có tính năng nào cần tắt theo khu vực | Giới hạn giờ chơi chỉ tính lúc đăng nhập (D12.44) |

---

## 11. Trường hợp biên

1. **Lên thời đại mới khi đang nghiên cứu nút thời đại cũ**: thời gian đã khóa lúc bắt đầu nên không giảm thêm. Giảm 50% chỉ áp cho lần bắt đầu sau.
2. **Nâng Học viện xong giữa chừng**: không đổi job đang chạy (D12.09).
3. **Đặt trước nút có tiền đề là chính job đang chạy**: cho phép, vì lúc kiểm tra coi job hiện tại là đã xong.
4. **Hủy job đang chạy trong khi có đặt trước**: nút đặt trước bắt đầu ngay, nếu không đủ tiền đề thì bị trả lại 100%.
5. **Bị cướp làm thiếu tài nguyên của nút đặt trước**: chuyển sang chờ tài nguyên, không âm kho, không tự hủy.
6. **Đổi phiên bản cấu hình khi job đang chạy**: job giữ giá, thời gian, hiệu ứng theo `catalog_version` lúc bắt đầu; đặt trước giữ báo giá cũ nếu còn tương thích, nếu không thì chờ người chơi xác nhận lại (D12.48).
7. **Nút bị xóa hay đổi tiền đề qua cập nhật**: người chơi giữ cấp đã có, không mất hiệu ứng (D12.48).
8. **Hai máy cùng gửi lệnh bắt đầu**: khóa theo hàng `research_slot`; lệnh thứ hai nhận `SLOT_BUSY`.
9. **Tăng tốc vượt quá thời gian còn lại**: không hoàn phần vật phẩm thừa. Giao diện cảnh báo trước khi dùng.
10. **Tắt mô-đun liên minh theo khu vực**: không có nút nào bị khóa. Cây liên minh bị ẩn.
11. **Hồ sơ giới hạn giờ chơi hết giờ**: job vẫn xong đúng giờ; lần đăng nhập sau `settle` sẽ cộng hiệu ứng.
12. **Hệ thống sản lượng đọc chỉ số giữa hai lần `settle`**: luôn gọi `settle` trước, nên kho được tính lại đúng từ `end_at`.
13. **Kho bị giảm sức chứa**: không có nút nào làm giảm sức chứa, nên không phát sinh tài nguyên vượt kho.
14. **Đổi giờ trên điện thoại**: không ảnh hưởng, đồng hồ chỉ hiển thị.

---

## 12. Số liệu đo lường (D24.44)
Đề xuất ghi lại, không gắn danh tính: thời điểm hoàn thành mỗi thời đại tính từ lúc vào thời đại; tỷ lệ thời gian Học viện trống; tỷ lệ job được tăng tốc và nguồn tăng tốc (vật phẩm hay kim cương); top 10 nút bị hủy. Ngưỡng cảnh báo cân bằng: Học viện trống hơn 30% thời gian ở thời đại I–II (thời gian quá ngắn), hoặc hơn 40% job thời đại IV–V được tăng tốc bằng kim cương (thời gian quá dài).

## 13. Rủi ro và cách giảm
| Rủi ro | Cách giảm |
|---|---|
| Cuối game quá dài, như các game 4X | Trần 48 giờ mỗi cấp, giảm thời gian thời đại cũ, theo dõi §12 |
| Chỉ số cộng dồn làm vỡ kinh tế | Trần theo từng loại chỉ số, không nhân, không đếm trùng |
| Đặt trước để giấu tài nguyên | Phần đặt trước vẫn bị cướp như số dư (D11.42) |
| Lạm dụng tăng tốc trả tiền | Giới hạn tinh thể theo ngày; không bán slot; sự kiện không giảm giá kim cương |
| Tiền đề chéo nhánh gây kẹt | Kiểm tra DAG lúc phát hành cấu hình; danh mục khởi điểm chỉ có tiền đề chéo ở Vận chuyển nâng cao |
| Thời đại III thiếu tài nguyên (§3.3) | Simulator D24 trước khi khóa cấu hình |

## 14. Nguồn
- [Allclash: Rise of Kingdoms Academy research guide](https://www.allclash.com/rise-of-kingdoms-academy-research-guide-best-path/)
- [Supercell: Cost and time reductions, December 2023](https://supercell.com/en/games/clashofclans/blog/news/cost-and-time-reductions-december-2023/)
- [ironSource LevelUp: Density of goals](https://medium.com/ironsource-levelup/density-of-goals-2620113518bc)
- [Báo cáo nghiên cứu tham khảo 2026-12-05](../Research/RESEARCH_2026-12-05.md) (số liệu phiên chơi GameAnalytics, 4X trên Game Developer)

Chưa kiểm thử trên Unity hay backend. Tài liệu này chỉ là thiết kế.

## Đồng bộ Consistency 1.3

52 nút (29 S, 23 U), thời đại I–V lần lượt 12/10/12/9/9. Hai nút hàng chờ bổ sung thực hiện D04.34. Số giờ trên tính từ catalog, không bao gồm buff, chờ tài nguyên, khoảng trống lịch chơi, cạnh tranh slot hay các tiền đề. [Audit](../../GCD-1.0/CONSISTENCY-1.3.md). P2 vẫn tắt.

## RESEARCH_SCHEMA_V2
[Đặc tả](../00-Product/GAMEDATA-SCHEMA-V2.md): 52 canonical TEC IDs, giữ legacy key và references; 47 mapped design-only, 5 effect ambiguous bị block. Cumulative level, cap theo luật domain, không parse effect_vi. P2 vẫn tắt, không đổi giá/cấp/time. Chưa cutover storage hoặc apply runtime.

## ACADEMY_CORE_P1 (ứng viên)
27 nodes /53 levels, prerequisite closure, HQ3 BLD_009, preserve HQ4 free third builder fallback. [SYSTEM_REVIEW_V2](../00-Product/SYSTEM-REVIEW-V2.md). P2 hiện hành chưa đổi; cần scope promotion, hatch cap reconciliation và integrated economy test.
