# Cải tiến 2026-12-05 — Đặc tả chi tiết

**Trạng thái:** 11 cải tiến đã được người dùng duyệt về hướng (PR #245). Tài liệu này cụ thể hóa luồng, luật, giao diện, ngoại lệ và kiểm thử. **Mọi con số trong bảng là đề xuất ban đầu để cân chỉnh**, chốt chính thức ở D24 Cân bằng sau khi chơi thử. Phần đã chốt là luật (cái gì được, cái gì không), không phải số.

Nguyên tắc chung cho cả 11 mục:
1. **Không mất gì vì hệ thống.** Đầy, thiếu, quên, mất kết nối đều không làm mất tài sản; tệ nhất là phải chờ.
2. **Không chặn bằng hộp thoại.** Nhắc nhở là thẻ nhỏ, đóng được; xác nhận chỉ dùng cho thao tác không hoàn tác.
3. **Luôn nói lý do.** Nút bị khóa phải ghi vì sao và cách mở.
4. **F2P đến được đích, trả phí chỉ nhanh hơn.** Mọi thứ bán bằng kim cương đều có đường kiếm bằng chơi.
5. **Không farm được.** Mọi phần thưởng lặp lại có trần hoặc chỉ nhận một lần.

| # | Cải tiến | ID | Mục |
|---|---|---|---|
| 1 | Thợ xây thứ ba qua nhiệm vụ | D04.14 | §1 |
| 2 | Slot bố cục tạm khóa | D03.25 | §2 |
| 3 | Lượt tiến hóa thêm có nguồn F2P | D08.43–44 | §3 |
| 4 | Sách kỹ năng có nguồn F2P | D10.23 | §4 |
| 5 | Thả rồng về tự nhiên | D05.18 | §5 |
| 6 | Trần rồng trên đảo | D05.20 | §6 |
| 7 | Nông trại và mỏ vàng thứ hai | D11.25 | §7 |
| 8 | Hành trình đầu tiên | D02.18 | §8 |
| 9 | Sinh học tối giản | D06.01–02 | §9 |
| 10 | Ký ức nguyên tố | D09.17 | §10 |
| 11 | Nhắc liên kết và xung đột dữ liệu | D01.02 | §11 |

---

## 1. Thợ xây thứ ba (D04.14)

**Mục tiêu:** người F2P có đủ thợ để luôn chạy song song một dự án dài và hai dự án ngắn, không phải chờ vô ích.

**Luật**
| Thợ | Cách mở | Thời điểm dự kiến |
|---|---|---|
| 1–2 | Có sẵn từ đầu | Phút 0 |
| 3 | Thưởng bước cuối "Hành trình đầu tiên" (§8) | ~45–60 phút chơi |
| 4 | Kim cương (giá đề xuất 250) | Bất kỳ lúc nào |
| 5 | Kim cương (giá đề xuất 750) | Sau khi có thợ 4 |

- Thợ 3 cũng mở được nếu người chơi **ẩn** chuỗi nhiệm vụ: khi nhà chính đạt cấp 4, thợ 3 tự mở kèm thông báo nhỏ. Không ai bị kẹt ở 2 thợ vì bỏ qua gợi ý.
- Thợ 3 không phụ thuộc kim cương miễn phí, nên không "ăn" kim cương mà người chơi tích được.
- Thợ đã mở là vĩnh viễn; không có thợ thuê theo thời gian.

**Giao diện:** thanh thợ hiện `2/5`. Ô thợ 3 khóa ghi "Hoàn thành Hành trình đầu tiên hoặc nhà chính cấp 4". Ô 4–5 ghi giá kim cương; bấm mở hộp xác nhận một bước (không hoàn tác).

**Kiểm thử:** hoàn thành chuỗi → đúng 3 thợ, không nhân đôi khi mạng chập; ẩn chuỗi rồi lên nhà chính 4 → có thợ 3; đã có thợ 3 từ chuỗi thì lên cấp 4 không cho thêm.

---

## 2. Slot bố cục tạm khóa (D03.25)

**Cập nhật bottom-up:** [D14.35](D14-Defense.md) đã quyết định slot 3/4/5 mở miễn phí ở nhà chính 10/18/25. Quy tắc khóa dưới đây là lịch sử giai đoạn chưa mở D14; áp dụng feature flag khi module chưa phát hành. Không sửa các ID lịch sử.

**Mục tiêu:** không bán thứ chưa có giá trị. Bố cục thứ 3 trở đi chủ yếu phục vụ phòng thủ PvP (D14), chưa thiết kế.

**Luật**
- Bản đầu: 2 bố cục miễn phí, cooldown đổi 24h (D03.26).
- Slot 3–5 hiện **khóa xám**, ghi "Mở cùng hệ thống phòng thủ". Không có nút mua, không có giá.
- Khi D14 chốt, quyết định cách mở (kim cương, tiến trình, hoặc kết hợp). Ghi chú ràng buộc cho D14: ít nhất một slot phải mở được bằng tiến trình F2P.
- Người chơi đã có dữ liệu không bị ảnh hưởng vì trước đó chưa từng bán slot.

**Kiểm thử:** không gọi được API mua slot 3–5; UI không hiện giá; lưu bố cục thứ 3 bị từ chối kèm lý do.

---

## 3. Lượt tiến hóa thêm (D08.43–44)

**Mục tiêu:** giới hạn lượt tiến hóa trọn đời (D08.40) vẫn giữ ý nghĩa chiến lược, nhưng người F2P cũng mở rộng được.

**Vật phẩm:** *Tinh hoa Tiến hóa* (tên đề xuất). Dùng 1 cái cho 1 rồng = +1 lượt tiến hóa trọn đời của rồng đó.

**Bảng đề xuất**
| Thông số | Giá trị đề xuất |
|---|---|
| Lượt nền mỗi rồng | Theo loài/tiềm năng (D08.40), ví dụ 3 |
| Mở rộng tối đa mỗi rồng (trần chung) | +3 |
| Trong đó mua bằng kim cương tối đa | +1 mỗi rồng |
| Phần còn lại (+2) | Chỉ bằng Tinh hoa kiếm được khi chơi |

**Nguồn F2P**
| Nguồn | Lượng | Tần suất |
|---|---|---|
| Rương tuần (hoàn thành 5 nhiệm vụ tuần) | 3 mảnh | Mỗi tuần |
| Thành tựu tiến hóa (lần đầu đạt mỗi bậc) | 1 Tinh hoa | Một lần mỗi mốc |
| Sự kiện | 1–2 Tinh hoa | Theo sự kiện |
| Codex nhánh mới (D08.48) | 2 mảnh | Một lần mỗi nhánh |

10 mảnh = 1 Tinh hoa, ghép tự động. Người F2P đều đặn có khoảng 1 Tinh hoa mỗi 2–3 tuần, đủ mở rộng cho rồng chủ lực.

**Luật chống lạm dụng:** Tinh hoa gắn tài khoản, không giao dịch. Lượt đã mở rộng không truyền cho con (D08.45). Thả rồng (§5) không hoàn Tinh hoa đã dùng; trước khi thả, màn xem trước cảnh báo "rồng này đã dùng X Tinh hoa".

**Giao diện:** hồ sơ tiến hóa hiện `Lượt: 2/3 (+1 mở rộng, còn 2 có thể mở)`. Nút "Mở rộng" ưu tiên dùng Tinh hoa trong túi; chỉ khi không có mới hiện tùy chọn kim cương, và ẩn hẳn khi đã mua đủ +1.

**Kiểm thử:** mua kim cương lần 2 cho cùng rồng bị từ chối; dùng Tinh hoa sau khi đã mua vẫn được tới +3; ghép mảnh đúng 10:1; retry không trừ hai lần.

---

## 4. Sách kỹ năng (D10.23)

**Mục tiêu:** nâng kỹ năng có nhịp đều và đoán trước được, không thành gacha.

**Chi phí đề xuất (D10.14):**
| Nâng lên | Sách mỗi lần thử | Xác suất nền | Thất bại tối đa trước khi chắc chắn (D10.17) |
|---|---:|---:|---:|
| Lv2 | 1 | 100% | 0 |
| Lv3 | 2 | 80% | 1 |
| Lv4 | 3 | 60% | 2 |
| Lv5 | 5 | 40% | 3 |

Trường hợp xấu nhất từ Lv1 lên Lv5: 1 + 2×2 + 3×3 + 5×4 = **34 sách**. Trung bình khoảng 21 sách.

**Nguồn F2P bảo đảm**
| Nguồn | Sách | Ghi chú |
|---|---:|---|
| Nhiệm vụ ngày (hoàn thành 3/5) | 1 | Mỗi ngày |
| Rương tuần | 5 | Mỗi tuần |
| PvE/khám phá | Rơi ngẫu nhiên, trung bình ~3/tuần | Có trần mỗi ngày |
| Thành tựu | 1–5 | Một lần |

Tổng F2P đều đặn khoảng 15 sách/tuần, tức **một kỹ năng mục tiêu lên Lv5 trong khoảng 1,5–2 tuần**.

**Shop:** bán tối đa **3 sách mỗi ngày** (giá tăng dần, ví dụ 20/40/60 kim cương), không có gói lớn. Người trả phí nhanh hơn khoảng gấp đôi, không vượt xa.

**Giao diện nâng cấp:** hiện rõ "Xác suất 60% · Bảo hộ 1/2 · Chắc chắn thành công sau tối đa 2 lần thất bại nữa". Thất bại có hiệu ứng nhẹ và thanh bảo hộ tăng, không màn đỏ "THẤT BẠI".

**Kiểm thử:** sau đúng số lần thất bại tối đa, lần tiếp theo 100%; mua quá 3 sách/ngày bị từ chối; reset bảo hộ chỉ khi thành công.

---

## 5. Thả rồng về tự nhiên (D05.18)

**Mục tiêu:** cho người chơi lối ra khi lai tạo không giới hạn (D07.27) làm đàn quá đông, mà không tạo cảm giác "giết rồng" hay vòng farm.

**Điều kiện thả được**
| Không thả được khi | Lý do hiển thị |
|---|---|
| Là rồng duy nhất | "Đảo cần ít nhất một rồng" |
| Là rồng đại diện | "Đổi rồng đại diện trước" |
| Đang nhiệm vụ, viễn chinh, sinh sản, tiến hóa, ấp | "Rồng đang bận: [việc]" |
| Đang trong hợp đồng lai với người chơi khác (D07.45) | "Đang có hợp đồng lai" |
| Là Rồng Mộc đầu tiên | Đề xuất **không cho thả** vì là bạn đồng hành cốt truyện |

**Luồng**
1. Hồ sơ rồng → nút "Thả về tự nhiên" (trong menu phụ, không nằm cạnh nút thường dùng).
2. Màn xem trước: ảnh rồng, phần nhận lại, những gì được giữ, cảnh báo đặc biệt (đã dùng Tinh hoa, có đột biến, độ hiếm cao).
3. Xác nhận: rồng thường bấm một lần; rồng Epic trở lên, có đột biến hoặc đã dùng Tinh hoa thì **giữ nút 2 giây**.
4. Cảnh rồng bay ra biển, khoảng 3 giây, bỏ qua được. Thông điệp nhẹ: "[Tên] đã trở về với tự nhiên."

**Phần nhận lại (đề xuất)**
| Giai đoạn | Thức ăn | Vàng | Khác |
|---|---:|---:|---|
| Rồng non | 10% chi phí lai trung bình | 5% | — |
| Thiếu niên | 15% | 10% | — |
| Trưởng thành | 20% | 15% | Sách kỹ năng: 1 mỗi kỹ năng Lv3 trở lên |

Luôn nhỏ hơn chi phí lai, nên lai rồi thả không bao giờ có lời. Không hoàn kim cương, Tinh hoa hay vật phẩm đã tiêu.

**Được giữ:** mục codex, phả hệ (cá thể vẫn hiện trong cây, gắn nhãn "đã về tự nhiên", bố mẹ/con vẫn tham chiếu được), danh hiệu đã mở. Trang bị tự tháo về túi đồ.

**Không hoàn tác.** Không có "thùng rác 30 ngày" vì sẽ thành kho chứa rồng ngoài trần.

**Kiểm thử:** từng trường hợp không thả được trả đúng lý do; trang bị về túi; phả hệ còn ID; thả liên tục không vượt trần thưởng ngày (đề xuất tối đa 20 lần/ngày có thưởng).

---

## 6. Trần rồng trên đảo (D05.20)

**Mục tiêu:** giữ được D05.19 (mọi rồng có mặt đều hiện 3D) trên máy yếu, và tạo mục tiêu nâng nhà chính.

**Luật**
- Trần tính **mọi rồng sở hữu**, kể cả đang đi xa, để không lách bằng viễn chinh.
- Trứng chưa nở **không** tính vào trần.
- Đảo đầy: **vẫn lai được**, trứng mới vào kho trứng (không hư, D07.49). Chỉ **không bắt đầu ấp**.
- Nâng nhà chính không bao giờ làm giảm trần. Cấu hình phiên bản mới làm giảm trần thì giữ nguyên rồng đang có (chỉ chặn ấp thêm).

**Bảng trần đề xuất** (chốt sau khi đo FPS trên máy Android tầm thấp)
| Nhà chính | 1 | 3 | 5 | 8 | 10 | 13 | 15 | 18 | 20 | 23 | 25 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Trần rồng | 4 | 6 | 10 | 13 | 16 | 20 | 23 | 28 | 31 | 35 | 40 |

Ngân sách hiệu năng tham khảo: 40 rồng với LOD 3 mức, chỉ khoảng 8–12 con ở LOD0 cùng lúc trong khung hình.

**Giao diện**
- Thanh trên màn ấp: `Rồng 15/16`. Khi đầy, nút ấp đổi thành "Đảo đầy" kèm hai gợi ý: "Nâng nhà chính lên cấp 13 (+4 chỗ)" và "Thả bớt rồng".
- Không có pop-up tự bật khi đầy; chỉ một chấm đỏ nhỏ trên biểu tượng tổ rồng.

**Kiểm thử:** đảo đầy vẫn lai và có trứng; không ấp được, kèm lý do; rồng đi viễn chinh vẫn tính; thả một rồng thì ấp tiếp được ngay.

---

## 7. Nông trại và mỏ vàng thứ hai (D11.25)

**Mục tiêu:** cảm giác thành phố lớn dần, đáp ứng nhu cầu thức ăn khi đàn rồng đông và vàng cho nâng cấp cuối game.

**Luật**
| Công trình | Mở khóa | Cấp khởi đầu | Chi phí xây |
|---|---|---|---|
| Nông trại #2 | Nhà chính 10 | 1 | Như nông trại #1 ở cấp 1, nhân hệ số thời đại |
| Mỏ vàng #2 | Nhà chính 18 | 1 | Như mỏ vàng #1 ở cấp 1, nhân hệ số thời đại |

- Công trình thứ hai là bản sao đầy đủ: cấp riêng, đệm nội bộ riêng, một rồng hỗ trợ riêng (D11.19), nâng cấp riêng, chuyên môn riêng.
- Gợi ý "nâng nhanh": chi phí nâng #2 lên tới cấp của #1 giảm 30%, để không phải cày lại từ đầu (đề xuất).
- "Thu hoạch tất cả" gom cả hai.
- Kho vẫn một mỗi loại. Gỗ, đá, tinh thể vẫn một công trình; nguồn bổ sung là khai thác thế giới (D11.26–33).

**Kiểm thử:** chưa đủ cấp nhà chính thì không xây được, kèm lý do; hai nông trại chạy độc lập; mỗi cái tối đa một rồng; không xây được cái thứ ba.

---

## 8. Hành trình đầu tiên (D02.18)

**Cập nhật D12.30/D20.11:** giữ 10 bước gốc và thợ 3 ở bước 10; thêm bước Học viện ở nhà chính 3 rồi nghiên cứu đầu tiên miễn phí/tức thời. Bước bổ sung là phần của Hành trình đầu tiên, không dời mốc thưởng thợ. Cấp đủ vật liệu xây Học viện bằng phần thưởng một lần nếu cần sau khi mô phỏng ngân sách.

**Mục tiêu:** sau tân thủ, người chơi luôn biết việc tiếp theo trong giờ đầu, nhưng không bị ép.

**Chuỗi 10 bước đề xuất** (mỗi bước thưởng đủ để làm bước kế tiếp ngay)
| # | Mục tiêu | Dạy điều gì | Thưởng |
|---|---|---|---|
| 1 | Thu hoạch nông trại lần hai | Sản xuất tự động | 200 vàng |
| 2 | Lát 5 ô đường | Đường đi | 100 gỗ |
| 3 | Dọn một chướng ngại | Dọn dẹp, nhận tài nguyên | 150 vàng |
| 4 | Xây xưởng gỗ | Công trình kinh tế | 200 đá |
| 5 | Xây mỏ đá | Công trình kinh tế | 300 vàng |
| 6 | Gán Rồng Mộc hỗ trợ một dự án xây | Rồng hỗ trợ | Trứng thứ hai |
| 7 | Ấp trứng thứ hai | Ấp thật (không phải 7 giây) | 300 thức ăn |
| 8 | Nâng nhà chính lên cấp 2 | Trục tiến trình | 500 vàng, 300 gỗ |
| 9 | Xây kho cơ bản | Ngưỡng bảo vệ | 20 kim cương |
| 10 | Nâng nhà chính lên cấp 3 | Mở rộng | **Thợ xây thứ ba** |

**Giao diện**
- Một thẻ nhỏ ở góc trái dưới, chỉ hiện **một mục tiêu**. Bấm vào thì camera di tới đối tượng liên quan; không có mũi tên nhấp nháy, không làm tối màn hình.
- Có nút "Ẩn". Ẩn thì chuỗi vẫn ghi nhận tiến độ ngầm; mở lại từ menu nhiệm vụ.
- Bước nào người chơi đã tự làm trước thì tự đánh dấu xong và trao thưởng ngay.
- Kết thúc chuỗi: thẻ đổi thành "Nhiệm vụ ngày" bình thường.

**Kiểm thử:** làm sai thứ tự vẫn ghi nhận; ẩn rồi lên nhà chính 4 vẫn có thợ 3 (§1); thưởng không nhận hai lần; không thể kẹt vì thiếu tài nguyên ở bất kỳ bước nào.

---

## 9. Sinh học tối giản (D06.01–02)

**Mục tiêu:** giữ cảm giác rồng sống động nhưng máy chủ nhẹ, người chơi chỉ cần quan tâm ba thứ.

**Phân chia dữ liệu**
| Dữ liệu | Ở đâu | Lưu? | Hậu quả gameplay |
|---|---|---|---|
| No (0–100) | Máy chủ | Có, theo timestamp | Có: đói giảm hiệu quả công việc, chậm hồi phục |
| Năng lượng (0–100) | Máy chủ | Có | Có: hết thì nghỉ (D04.22, D11.21) |
| Sức khỏe (0–100) | Máy chủ | Có | Có: thấp thì không nhận nhiệm vụ nặng, không sinh sản |
| Tuổi/tăng trưởng | Máy chủ | Có | Có: mở hoạt động theo tuổi |
| Tính cách | Máy chủ, tĩnh | Một lần lúc nở | Không, chỉ chọn kiểu hành vi |
| Quan hệ xã hội | Máy chủ, danh sách nhỏ | Chỉ ghi ở sự kiện | Không |
| Tâm trạng | **Unity suy ra** | Không | Không |
| Hành vi rảnh (chơi, đi dạo, giao tiếp) | **Unity** | Không | Không |

**Suy ra tâm trạng (Unity)**
| Điều kiện | Tâm trạng | Biểu hiện |
|---|---|---|
| No < 25 | Đói | Lục lọi, nhìn về nông trại |
| Năng lượng < 20 | Mệt | Ngáp, đi chậm, tìm chỗ nằm |
| Sức khỏe < 40 | Yếu | Nằm nghỉ, ít di chuyển |
| Vừa được cho ăn (< 2 phút) | Vui | Vẫy đuôi, bay vòng |
| Ban đêm và năng lượng < 60 | Buồn ngủ | Cuộn tròn |
| Còn lại | Bình thường | Hành vi theo tính cách |

Thứ tự ưu tiên từ trên xuống. Tính cách chỉ đổi kiểu biểu hiện (rồng nhút nhát đói thì nép vào tổ, rồng hiếu động đói thì chạy quanh).

**Quan hệ xã hội được ghi khi:** cùng ổ (anh chị em), bố mẹ–con, bạn đời (đã lai với nhau), cùng đội viễn chinh từ 10 chuyến (đề xuất). Tối đa 8 quan hệ mỗi rồng. Unity dùng để cho các rồng có quan hệ hay đi cùng nhau.

**Chấp nhận:** hai thiết bị có thể thấy hành vi rảnh khác nhau. Mọi thứ có hậu quả (no, năng lượng, sức khỏe) luôn khớp vì do máy chủ giữ.

**Kiểm thử:** offline 3 ngày → no/năng lượng/sức khỏe tính đúng theo timestamp, không chết; tâm trạng không có trong payload máy chủ; đổi tính cách không đổi chỉ số.

---

## 10. Ký ức nguyên tố (D09.17)

**Mục tiêu:** tiến hóa hoặc đột biến làm mất nguyên tố không khiến người chơi thấy mất trắng công luyện.

**Công thức**
```
Khi mất nguyên tố X:   ký_ức[X] = max(ký_ức[X], floor(thành_thạo[X] × 0,5))
Khi nhận lại X:         thành_thạo[X] = ký_ức[X]; ký_ức[X] = 0
```

**Ví dụ**
| Sự kiện | Thành thạo Hỏa | Ký ức Hỏa |
|---|---:|---:|
| Đang có Hỏa | 800 | 0 |
| Tiến hóa mất Hỏa | — | 400 |
| Đột biến nhận lại Hỏa | 400 | 0 |
| Luyện thêm | 600 | 0 |
| Mất Hỏa lần nữa | — | 300 (max của 0 và 300) |

Mất/nhận lặp lại không bao giờ cho nhiều hơn mức đã luyện, nên không farm được.

**Giới hạn:** ký ức không chuyển sang nguyên tố khác, không truyền cho con, không tính vào trần 6 nguyên tố. Mất do hoàn nguyên (D08.11) cũng áp dụng.

**Giao diện:** tab nguyên tố hiện nguyên tố đã mất dạng mờ: "Hỏa · ký ức 400". Không có thông báo riêng (D09.49).

---

## 11. Nhắc liên kết và xung đột dữ liệu (D01.02)

**Mục tiêu:** giảm rủi ro mất tài khoản khách mà không làm phiền.

**Lịch nhắc**
| Thời điểm | Cách nhắc |
|---|---|
| Sau ~24 giờ chơi **hoặc** nhà chính cấp 3, tùy cái đến trước | Thẻ nhỏ góc trên phải: "Liên kết để giữ vương quốc an toàn · nhận 100 kim cương" |
| Mỗi ngày tiếp theo | Tối đa 1 lần, khi vừa thu hoạch xong (lúc rảnh tay) |
| Bấm "Để sau 7 ngày" | Tắt 7 ngày |
| Khi tài khoản có tài sản trả phí | Thêm dòng nhắc trong màn shop, không phải pop-up |

**Không bao giờ nhắc:** trong 60 giây đầu khi mở game, giữa trận, lúc đang ấp/tiến hóa/xem cảnh phim, sau khi vừa thua.

**Xung đột khi liên kết vào tài khoản đã có dữ liệu**
1. Màn so sánh hai bản cạnh nhau: tên thủ lĩnh, cấp nhà chính, số rồng, kim cương, lần chơi cuối.
2. Người chơi chọn "Giữ bản này". Xác nhận bước hai: "Bản kia sẽ được cất 30 ngày rồi xóa."
3. Bản không chọn được **cất ẩn 30 ngày**, khôi phục được qua Cài đặt → Tài khoản. Sau 30 ngày mới xóa.
4. Không gộp tài nguyên hay rồng giữa hai bản.
5. Kim cương đã mua ở bản không chọn: cảnh báo đỏ ở bước 2 kèm số lượng, để không ai vô tình bỏ tiền đã nạp.

**Kiểm thử:** không có pop-up nhắc trong các thời điểm cấm; chọn nhầm khôi phục được trong 30 ngày; thưởng liên kết chỉ một lần dù liên kết, hủy, liên kết lại.

---

## Dữ liệu đề xuất (chưa phải schema)
`builder_unlocks`, `layout_slots(locked_reason)`, `evolution_expansions(source: shop|earned)`, `skill_book_shop_daily`, `dragon_releases`, `island_capacity_config(version)`, `first_journey_progress`, `dragon_bio_state(hunger, energy, health, last_eval_at)`, `dragon_social_links(max 8)`, `element_memory`, `link_reminder_state`, `account_archive(expires_at)`. Mọi thao tác có idempotency key; máy chủ có thẩm quyền.
