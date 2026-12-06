# D12 — Nghiên cứu

**Đặc tả gameplay đang xây dựng | 2026-12-05 | 50/50 quyết định (47 trực tiếp, 3 ủy quyền).** D12.01–10 giữ theo checkpoint trên main; D12.11–17 do người dùng chọn trực tiếp trong hội thoại; D12.18–47 người dùng chốt theo đề xuất trong thread, đánh số lại sau D12.17 và đã bỏ các câu trùng với D12.11–17. Các con số, tên nhánh và giao diện là đề xuất, chưa phải luật. Tham khảo: [Nghiên cứu tham khảo 2026-12-05 §9](../Research/RESEARCH_2026-12-05.md). **Đặc tả chi tiết và số liệu:** [D12-Research-Detail.md](D12-Research-Detail.md).

## 1. Mô hình nghiên cứu — D12.01 D
Nghiên cứu tổ chức thành **cây theo thời đại**, khớp kiến trúc theo thời đại của D04.01 và mốc nhà chính. Mỗi thời đại có các **nhánh theo nhóm**: kinh tế, rồng, chiến đấu, khám phá (bốn nhánh đã chốt tại D12.12). Người chơi thấy rõ "đang ở thời đại nào" và những gì sẽ mở ở thời đại sau.

- Thời đại mới mở theo cấp nhà chính; nghiên cứu trong thời đại không vượt mốc nhà chính.
- Trong một thời đại, người chơi tự chọn thứ tự nhánh (tự chủ); một số nút có tiên quyết trong cùng nhánh.
- Không reset cây, không nghiên cứu theo mùa.

~~~mermaid
flowchart LR
 subgraph T1[Thời đại 1]
  E1[Kinh tế] --> E2[...]
  R1[Rồng] --> R2[...]
 end
 subgraph T2[Thời đại 2]
  E3[Kinh tế] --> E4[...]
  R3[Rồng] --> R4[...]
  C3[Chiến đấu]
 end
 T1 -->|Nhà chính đạt mốc| T2
~~~
Tên nút và các cạnh chỉ minh họa; số thời đại chốt là 5 theo D12.11.

**D12.06 C đã chốt:** ưu tiên nút **mở khóa** (công trình chuyên biệt, slot, tính năng, hàng chờ) xen giữa các nút tăng chỉ số; tránh chuỗi dài +1%/+2% khó cảm nhận. Các nút tăng chỉ số tuân thủ trần và chống đếm trùng của D04.41, D09.42, D10.44.

## 2. Nơi nghiên cứu — D12.02 B
Một công trình **Học viện** duy nhất, đúng tinh thần D04.42 (không mỗi tính năng một tòa nhà). Học viện có cấp, không vượt cấp nhà chính (D04.10). Không có phòng nghiên cứu chuyên ngành riêng. Baseline Học viện 3×3 từ nhà chính 3 theo D12.49; giảm nhẹ thời gian theo D12.35, số liệu kiểm thử D24.

## 3. Số nghiên cứu chạy cùng lúc — D12.03 D
Bắt đầu với **1 slot nghiên cứu**. **Slot thứ 2 mở bằng tiến trình** (nút Kinh tế III theo D12.21), không bán bằng kim cương. Tối đa 2 slot. Hàng chờ nghiên cứu theo quy tắc chung D04.34–35 và D11.41–43 (đặt trước 100% khi xếp hàng, trừ khi bắt đầu, hủy trước khi bắt đầu giải phóng toàn bộ, sau khi bắt đầu hoàn 50%).

## 4. Chi phí nghiên cứu — D12.04 D
Chi phí theo nhóm để mọi tài nguyên cơ bản đều có chỗ dùng (đề xuất ánh xạ):

| Nhóm | Tài nguyên chính |
|---|---|
| Kinh tế | Gỗ, đá |
| Rồng | Thức ăn, vàng |
| Chiến đấu | Vàng, đá |
| Khám phá | Gỗ, thức ăn |
| Nút cao cấp | Thêm tinh thể |
| Nút hiếm | Thêm vật phẩm đặc biệt (từ khám phá, sự kiện, thành tựu) |

Không bắt buộc kim cương. Chi phí trừ khi bắt đầu (D11.41). Bảng giá cụ thể chốt ở D24.

## 5. Thời gian và tăng tốc — D12.05 C
Thời gian tăng theo thời đại và độ sâu nút. Tăng tốc bằng vật phẩm hoặc kim cương; **hoàn thành miễn phí khi thời gian còn lại dưới ngưỡng**, ngưỡng tăng theo cấp nhà chính, giống D04.28–29. Liên minh giúp giảm thời gian nghiên cứu để D16 quyết định. Đường cong thời gian tham khảo khuyến nghị §4 của báo cáo nghiên cứu: phút ở đầu game, giờ ở giữa, tối đa khoảng 1–2 ngày ở cuối.

## 6. Hiệu ứng nút — D12.06 C
Cây xen kẽ hai loại nút. **Nút mở khóa** mở công trình, slot, tính năng hoặc cấp mới, là cột mốc chính của mỗi nhánh. **Nút chỉ số** cộng % nhưng mỗi nút đủ lớn để cảm nhận (đề xuất ≥5%), không làm chuỗi +1%. Đề xuất mỗi nhánh trong một thời đại có ít nhất một nút mở khóa. Trần tổng chỉ số và quy tắc không cộng trùng với công trình/kỹ năng do D24 cân bằng.

## 7. Nghiên cứu và rồng — D12.07 C
Nhánh Rồng mở hoặc nâng các hệ đã nhắc trong D07/D08: phân tích gen (D07.41), slot ấp thêm (D07.47), điều kiện tiến hóa liên quan nghiên cứu (D08.04). Rồng không phải phân công vào Học viện và không tăng tốc nghiên cứu, nên không thêm việc phải quản lý.

## 8. Không có nút loại trừ — D12.08 A
Mọi nút đều mở được theo thời gian, không chọn một bỏ một. Sự lựa chọn hướng đi nằm ở chuyên môn công trình (D04.31) và nhánh tiến hóa (D08), tránh người chơi hối hận vì chọn sai.

## 9. Nâng cấp Học viện — D12.09 B
Nâng cấp Học viện không làm dừng nghiên cứu đang chạy; nghiên cứu tiếp tục theo chỉ số cấp cũ đến khi xong, giống luật công trình D04.26. Cấp mới chỉ áp cho nghiên cứu bắt đầu sau khi nâng xong.

## 10. Giao diện cây — D12.10 C
Tab theo thời đại; trong tab nhóm theo nhánh (kinh tế, rồng, chiến đấu, khám phá). Nút mở khóa có khung nổi bật. Chọn nút hiện chi phí, thời gian, hiệu ứng và tiên quyết còn thiếu (bấm để nhảy tới). Không gợi ý tự động hay đánh dấu "nên làm", nhất quán D10.47. Thiết kế cho màn ngang điện thoại.

## 11. Thời đại và nhánh — D12.11 B, D12.12 C
Chốt 5 thời đại, 4 nhánh mỗi thời đại; tổng 20 nhóm nội dung trong một cây chung. Mở thời đại theo nhà chính; không reset cây, không tự hoàn thành công nghệ, vẫn nghiên cứu được thời đại cũ nếu đáp ứng điều kiện. Tên và mốc đề xuất dưới đây tận dụng tiến trình đảo D03–D04, chưa là mốc nghiên cứu đã chốt.

| Thời đại (tên đề xuất) | Nhà chính (mốc đề xuất) | Đảo theo D03–D04 |
|---|---:|---:|
| I — Khởi nguyên | 1 | 32 × 32 |
| II — Khai phá | 5 | 40 × 40 |
| III — Phát triển | 10 | 48 × 48 |
| IV — Thịnh vượng | 18 | 56 × 56 |
| V — Đỉnh cao | 25 | 64 × 64 |

Bốn nhánh đã chốt: **Kinh tế, Rồng, Chiến đấu, Khám phá**. Phạm vi diễn giải: Kinh tế (sản xuất, xây dựng, lưu trữ, khai thác); Rồng (sinh học, di truyền, tiến hóa, điều kiện học kỹ năng); Chiến đấu (tấn công, phòng thủ, chiến thuật, bổ trợ nguyên tố); Khám phá (di chuyển, vận chuyển, thám hiểm). Danh sách công nghệ cụ thể chưa chốt. Không tăng cấp kỹ năng trực tiếp bằng nghiên cứu (D10.12), không bổ trợ nguyên tố phi chiến đấu (D09), không cấp sức mạnh riêng cho thủ lĩnh (D01), không chuyển đổi tài nguyên (D11). D12.07 C vẫn không phân công rồng vào Học viện. Học viện duy nhất, tối đa hai slot, slot thứ hai mở qua tiến trình, không bán.

## 12. Quy mô và cấp công nghệ — D12.13 E, D12.14 E
Không áp số lượng công nghệ cố định cho từng nhóm. Phân bổ theo nhu cầu thực tế, ưu tiên nút mở khóa có ý nghĩa xen kẽ nút chỉ số, tránh tạo nội dung chỉ để đủ số. Có thể bổ sung công nghệ qua phiên bản mà vẫn giữ năm thời đại và bốn nhánh hiện hành. Ví dụ phân bổ từ mô phỏng (không phải chỉ tiêu sản xuất):

| Thời đại | Kinh tế | Rồng | Chiến đấu | Khám phá | Tổng |
|---|---:|---:|---:|---:|---:|
| I | 4 | 3 | 3 | 2 | 12 |
| II | 5 | 5 | 4 | 3 | 17 |
| III | 6 | 7 | 6 | 5 | 24 |
| IV | 6 | 8 | 7 | 6 | 27 |
| V | 5 | 7 | 8 | 7 | 27 |
| Tổng | 26 | 30 | 28 | 23 | 107 |

Số cấp tùy chức năng/thời đại/giới hạn. Nút mở tính năng, công trình, slot thường một cấp; nút chỉ số có thể nhiều cấp (ví dụ 3–5, chưa chốt). Không lấy cấp nhà chính/Học viện làm cấp công nghệ, không tự tăng cấp công nghệ khi nâng Học viện. Đề xuất mỗi ID có bảng cấp, hiệu quả, giá và điều kiện tương ứng; người chơi lưu cấp hiện tại. Nâng từng cấp phải qua nghiên cứu theo quy tắc chi phí/thời gian; minh họa tức thời không phải gameplay thật.

## 13. Điều kiện và liên kết — D12.15 E, D12.16 E
Điều kiện cấu hình theo từng công nghệ/cấp: thời đại, nhà chính, Học viện, công nghệ tiền đề, cấp công trình liên quan, phát triển rồng, thành tựu, khám phá và điều kiện đặc biệt. Công nghệ cơ bản nên ít điều kiện; không bắt buộc đủ mọi nhóm. Chọn nút hiển thị điều kiện đạt/chưa đạt và liên kết đến tiền đề theo D12.10; không gợi ý tự động. Đủ điều kiện mở khóa không đồng nghĩa đủ chi phí hoặc slot.

Cho phép tiền đề cùng nhánh, khác nhánh, thời đại trước và nhiều tiền đề. Ví dụ giả định: công nghệ Khai thác nâng cao yêu cầu Kỹ thuật khai thác (Kinh tế), Chuyên môn lao động (Rồng), Kỹ thuật vận chuyển (Khám phá). Không tạo phụ thuộc vòng lặp hoặc yêu cầu hoàn thành toàn bộ nhánh không liên quan. Mọi nút có đường mở hợp lệ, không loại trừ vĩnh viễn D12.08. Đề xuất kiểm tra cả phụ thuộc chéo với điều kiện công trình/rồng và không đặt tiền đề không thể đạt do thứ tự mở thời đại.

~~~mermaid
flowchart LR
 A[Kỹ thuật khai thác] --> D[Khai thác nâng cao]
 B[Chuyên môn lao động] --> D
 C[Kỹ thuật vận chuyển] --> D
 D --> E[Kiểm tra chi phí và slot]
~~~
Sơ đồ chỉ là ví dụ, không chốt tên nút.

## 14. Tăng trưởng chi phí — D12.17 E
Chi phí theo cấu hình chung, phụ thuộc thời đại, cấp công nghệ, chức năng, giá trị mở khóa, lợi ích và cân bằng kinh tế. Giữ D12.04 về nhóm tài nguyên, thêm tinh thể cho nút cao cấp và vật phẩm đặc biệt cho nút hiếm khi phù hợp; không bắt buộc kim cương. Không tăng giá riêng vì tài khoản giàu, không AI định giá động. Chi phí và thời lượng là công cụ riêng; Thời lượng tối đa theo D12.18. Điều chỉnh bảng giá theo phiên bản; chính sách job đang chạy/đặt trước khi đổi cấu hình chưa chốt. D12.05 tăng tốc và ngưỡng miễn phí giữ nguyên; D11.41–43 và mục 3 về đặt trước/thanh toán/hủy giữ nguyên.

Ví dụ minh họa mô phỏng nhánh Kinh tế: gỗ = làm tròn(5.000 × 1,8^(thời đại−1) × 1,5^(cấp đích−1) × hệ số loại), hệ số loại 1 cho chỉ số hoặc 1,5 cho mở khóa; đá = 80% gỗ; tinh thể = 5% gỗ ở thời đại III trở lên. Tất cả hệ số, ánh xạ tài nguyên và mốc tinh thể chỉ là ví dụ, không đưa vào cân bằng thật. Giá chính thức D24.

## 15. Dữ liệu, UI và kiểm thử bổ sung — đề xuất
Một danh mục chung, không sao chép cây cho từng tài khoản. Mỗi công nghệ có ID, era_id, branch_id, cấp tối đa, điều kiện, tiền đề và bảng hiệu quả/giá theo cấp/phiên bản. Trạng thái người chơi lưu cấp hiện tại, job và hàng chờ; suy ra thời đại từ cấp nhà chính khi phù hợp. Dùng bộ kiểm tra điều kiện chung, đánh giá lại khi dữ liệu liên quan đổi hoặc khi yêu cầu; đồ thị phụ thuộc có hướng không chu trình (DAG) kiểm tra lúc phát hành cấu hình; không quét toàn cây mỗi giây. Tính trước bảng giá; server kiểm tra phiên/quyền/điều kiện/slot/số dư và giao dịch nguyên tử. Không tạo backend riêng cho 20 nhóm. UI tab 5 thời đại và 4 nhánh, hiển thị rõ cấp công nghệ, yêu cầu còn thiếu, giá, thời gian, hiệu ứng; giữ nguyên không gợi ý tự động.

Kiểm thử bổ sung:
- 5 thời đại, 4 nhánh; mở thời đại không hoàn thành nút hoặc mất tiến trình cũ.
- Số nút/cấp có thể khác theo nhóm và chức năng; nâng Học viện không nâng công nghệ.
- Điều kiện đa nhóm chỉ yêu cầu theo cấu hình; kiểm tra lại lúc bắt đầu; đủ điều kiện vẫn kiểm tra slot/chi phí.
- Phụ thuộc chéo nhánh/thời đại hợp lệ; cấu hình vòng lặp hoặc không có đường mở phải bị phát hiện trước phát hành.
- Cùng công nghệ/cấp/phiên bản có giá như nhau cho mọi tài khoản hợp lệ; không bắt buộc kim cương; retry không khấu trừ hai lần.
- Không hồi quy D12.03, .05, .07–10 và các giới hạn gameplay D01/D09/D10/D11.
Chưa kiểm thử thực tế Unity/backend.

## 16. Thời lượng, slot và hàng chờ — D12.18 C, D12.19 B, D12.20 B, D12.21 C
- **Thời gian gốc tối đa** một cấp công nghệ là **48 giờ**, trước các khoản giảm của D12.23, D12.35, D12.38. Đường cong tham khảo báo cáo nghiên cứu §4: phút ở thời đại I, giờ ở giữa, tối đa 1–2 ngày ở thời đại V. Bảng chính thức D24.
- Nghiên cứu **độc lập hoàn toàn với thợ xây** và hàng chờ xây: bắt đầu nghiên cứu không chiếm thợ; nâng Học viện vẫn dùng thợ như mọi công trình (D12.09). Nghiên cứu có thể mở thêm sức chứa hàng chờ xây (D04.34).
- Mỗi slot cho **đặt trước 1 công nghệ/cấp**. Tài nguyên giữ chỗ khi đặt, trừ khi bắt đầu; hủy trước bắt đầu giải phóng toàn bộ, sau bắt đầu hoàn 50% (D04.35). Nút đặt trước tự bắt đầu khi slot trống, kể cả khi offline (máy chủ tính, D12.34).
- **Slot thứ 2** là một nút mở khóa nhánh Kinh tế ở thời đại III (cụ thể hóa D12.03). Không bán slot.

## 17. Thưởng, bắt kịp và thông báo — D12.22 B, D12.23 B, D12.24 B
- Hoàn thành mọi công nghệ (mọi cấp) của một thời đại nhận **một trang trí đảo hoặc danh hiệu** của thời đại đó, không tác dụng sức mạnh (D04.41). Không bắt buộc để lên thời đại sau.
- Công nghệ ở **thời đại thấp hơn** thời đại hiện tại giảm thời gian (đề xuất 50%, chốt D24); chi phí giữ nguyên. Giảm này áp trước ngưỡng miễn phí D12.05.
- Nghiên cứu xong có **thông báo đẩy, mặc định tắt**; trong game luôn có chấm đỏ trên Học viện. Không tính vào giới hạn D11.49 vì người chơi chủ động bật.

## 18. Nội dung 4 nhánh — D12.25 C, D12.26 B, D12.27 B, D12.28 B
Cụ thể hóa phạm vi bốn nhánh của §11; danh mục và số cấp vẫn theo D12.13–14.

|Nhánh|Nút mở khóa|Nút chỉ số|
|---|---|---|
|Kinh tế (D12.25 C)|Chuyên môn công trình D04.31, sức chứa hàng chờ xây D04.34, slot nghiên cứu 2 (thời đại III)|Sản lượng, sức chứa kho, tốc độ khai thác D11.32|
|Rồng (D12.26 B)|Phân tích gen D07.41, slot ấp D07.47, điều kiện tiến hóa D08.04, điều kiện học kỹ năng|Tốc độ ấp, hồi năng lượng|
|Khám phá (D12.27 B)|Vùng bản đồ, loại nguồn mới (chi tiết D15)|Sức tải/vận chuyển D11.31, tốc độ di chuyển|
|Chiến đấu (D12.28 B)|Mỗi thời đại ít nhất 1 khả năng mới (ví dụ đội hình, loại phòng thủ)|Tấn công, phòng thủ có trần|

Chỉ số chiến đấu của rồng chỉ nằm ở nhánh Chiến đấu. Khám phá không tăng số chuyến khai thác đồng thời (trần 5, D11.30). Nội dung chi tiết nhánh Chiến đấu chốt ở D13/D14.

## 19. Trần chỉ số và tổng hợp — D12.29 B, D12.47 B
Mỗi loại chỉ số có **trần riêng** cho phần đến từ nghiên cứu (ví dụ sản lượng tối đa +50%; số cụ thể D24). Các cấp/nút cùng loại **cộng dồn**, không nhân. Phần nghiên cứu cộng với công trình/kỹ năng theo quy tắc không đếm trùng D04.41, D09.42, D10.44. **Trang tổng hợp** hiện từng chỉ số "đang có X% / trần Y%", bấm để nhảy tới công nghệ liên quan chưa nghiên cứu.

## 20. Người mới, liên minh và áp hiệu ứng — D12.30 B, D12.31 B, D12.32 B, D12.33 B
- Chuỗi "Hành trình đầu tiên" có một bước **nghiên cứu công nghệ đầu tiên**: miễn phí, xong ngay.
- **Công nghệ liên minh là cây riêng** (chi tiết D16). Cây cá nhân không có công nghệ nào yêu cầu liên minh, nên khi mô-đun liên minh bị tắt theo khu vực (GEN-REGION-COMPLIANCE) người chơi vẫn nghiên cứu trọn vẹn.
- Khi xong: chỉ số liên tục (sản lượng, sức chứa, hồi năng lượng) **áp ngay**; việc đã bắt đầu (xây, ấp, chuyến khai thác) **giữ chỉ số lúc bắt đầu**, giống D12.09.
- Lịch sử chỉ là cấp hiện tại trên cây; không nhật ký riêng (D11.48).

## 21. Máy chủ và thời gian — D12.34 A, D12.44 A, D12.45 A
- Bổ sung §15: máy chủ lưu mỗi slot job đang chạy, thời điểm bắt đầu/kết thúc và nút đặt trước. Khi người chơi mở game hoặc gửi lệnh, máy chủ **tính lười**: job đến giờ thì đánh dấu xong, áp hiệu ứng tại thời điểm kết thúc, rồi bắt đầu nút đặt trước từ đúng thời điểm đó. Không cần tác vụ quét định kỳ (D11.50).
- Ở khu vực giới hạn giờ chơi (ví dụ hồ sơ `vn`, người dưới 18 tuổi 60 phút/ngày theo NĐ 147/2024), nghiên cứu **vẫn chạy theo thời gian thực**; không tính năng nghiên cứu nào phải tắt theo khu vực.
- Đếm ngược hiển thị theo **giờ máy chủ**; đổi giờ điện thoại không ảnh hưởng.

## 22. Học viện, chiến đấu và tài nguyên giữ chỗ — D12.35 C, D12.36 B, D12.37 C
- Mỗi cấp Học viện **giảm nhẹ thời gian** nghiên cứu (đề xuất 2–3% mỗi cấp, có trần). Không nâng cấp công nghệ (D12.14), không thay mốc nhà chính của thời đại (D12.11); cấp Học viện vẫn có thể là điều kiện của từng công nghệ (D12.15).
- Chiến đấu **không bao giờ** làm dừng, chậm hay mất tiến độ nghiên cứu, kể cả khi Học viện bị phá (phần công trình do D14).
- Tài nguyên **giữ chỗ** cho nút đặt trước vẫn nằm trong kho và có thể bị cướp theo D11. Thiếu thì nút đặt trước **chờ** đến khi đủ; không tự hủy. Tài nguyên của job đang chạy đã trừ nên không bị cướp. Chặn mánh đặt trước để giấu tài nguyên rồi hủy sau trận.

## 23. Sự kiện, hiển thị, tăng tốc và vật phẩm — D12.38 B, D12.39 B, D12.40 B, D12.41 B
- **Sự kiện định kỳ** giảm thời gian nghiên cứu (ví dụ −20% cuối tuần); không giảm giá kim cương hay vật phẩm tăng tốc. Lịch ở D20. Cộng dồn với D12.23, D12.35 trong trần chung về thời gian.
- Người khác chỉ thấy **huy hiệu thời đại** trên hồ sơ; không thấy chi tiết cây hay chỉ số.
- Nghiên cứu **dùng chung vật phẩm tăng tốc** với xây dựng (D04.28).
- **Tinh thể** và **vật phẩm đặc biệt** của D12.04 có từ khai thác, nhiệm vụ, sự kiện; cửa hàng bán nhưng **giới hạn mỗi ngày** (số D24). Người chơi miễn phí vẫn đi hết cây.

## 24. Hiển thị cây và hủy — D12.42 A, D12.43 B, D12.46 B
- **Không có công nghệ ẩn**: mọi công nghệ của thời đại đã mở đều hiện cùng điều kiện (D12.15).
- **Xem trước thời đại kế tiếp** dạng mờ: thấy tên, hiệu ứng, chi phí; không bắt đầu hay đặt trước được.
- Hủy job đang chạy **hỏi xác nhận một lần**, hiện số tài nguyên được hoàn (50%); hủy nút đặt trước không cần xác nhận.

## 25. Kiểm thử bổ sung (D12.18–47)
- Không cấp công nghệ nào có thời gian gốc vượt 48 giờ.
- Bắt đầu nghiên cứu khi mọi thợ xây bận vẫn thành công.
- Nút đặt trước tự bắt đầu khi offline; hủy trả đúng 100%/50%; offline nhiều ngày cho kết quả như chạy liên tục.
- Giảm thời gian thời đại cũ/Học viện/sự kiện áp trước ngưỡng miễn phí, không vượt trần; không giảm chi phí.
- Tổng phần nghiên cứu của một chỉ số không vượt trần; cộng dồn, không nhân.
- Tắt mô-đun liên minh không khóa công nghệ nào trong cây cá nhân.
- Bị tấn công không đổi thời điểm kết thúc; bị cướp làm thiếu tài nguyên giữ chỗ thì nút chờ, không âm kho.
- Đổi giờ máy không làm nghiên cứu xong sớm; hồ sơ giới hạn giờ chơi vẫn xong đúng giờ khi đã thoát.
- Hồ sơ công khai không lộ công nghệ; giới hạn mua tinh thể mỗi ngày do máy chủ kiểm; thời đại xem trước không bắt đầu được.

## 26. Kiểm thử đề xuất (D12.01–10)
- Nút ở thời đại chưa mở không bắt đầu được, kèm lý do.
- Slot thứ 2 chỉ mở bằng tiến trình; không có API mua slot.
- Đặt trước, hủy trước/sau bắt đầu trả đúng quy tắc D11.
- Ngưỡng miễn phí áp đúng theo cấp nhà chính; retry không trừ hai lần.
- Nút tăng chỉ số không vượt trần tổng, không cộng trùng với công trình/kỹ năng.
- Nâng Học viện khi đang nghiên cứu: nghiên cứu không dừng, dùng chỉ số cấp cũ.
- Không tồn tại cặp nút loại trừ; mọi nút đều có đường mở.

## 27. Hoàn thiện bottom-up — D12.48–50 (ủy quyền)

Giữ nguyên 47 lựa chọn trên main, bổ sung ba quyết định theo quyền giao ngày 2026-12-05. Các số mới là baseline thiết kế thử nghiệm; không phải thông số đã đo. Tên/mốc thời đại dùng bảng mục 11: I/II/III/IV/V ứng với nhà chính 1/5/10/18/25. Học viện mở ở nhà chính 3, footprint 3×3. Slot thứ hai do **nút Kinh tế III**, không tự mở chỉ vì cấp Học viện; mỗi slot có 1 active + tối đa 1 đặt trước, không thêm queue 4 ngoài cap đó. Thợ xây và nghiên cứu độc lập. Nếu chưa đủ tiền giữ chỗ do loot thì chờ; không mua slot.

**Danh mục khởi điểm** (U = mở khóa 1 cấp; S = chỉ số mặc định 3 cấp, +5% mỗi cấp trước cap, trừ node khác cấu hình; không ép đủ 107 nút minh họa). ID ổn định dạng era-branch-slug; chỉ mở nội dung hợp lệ và không khóa cơ chế lõi:
| Thời đại | Kinh tế | Rồng | Chiến đấu | Khám phá |
|---|---|---|---|---|
| I | Canh tác S (cấp đầu miễn phí/tức thời theo D12.30), khai khoáng vàng S, kỹ thuật xây S, bảo quản S | Dinh dưỡng S, phân tích gen cơ bản U, hồi năng lượng S | Tấn công S, phòng thủ S, thao luyện đội hình U (chế độ thử, không khóa lệnh cơ bản) | Thăm dò địa hình S, sức tải S |
| II | Sản lượng gỗ S, sản lượng đá S, chuyên môn công trình U, hàng chờ xây thêm U | Slot ấp thứ hai U, phân tích phả hệ nâng cao U | Kháng chiến đấu S, chuyên môn tháp canh U | Tốc độ hành trình S, tiếp cận di tích II U |
| III | Tinh thể S, **slot nghiên cứu thứ hai U**, tốc độ khai thác S, ngưỡng bảo vệ S | Phân tích tiềm năng U, hàng chờ tiến hóa thêm U, hiệu quả chăm sóc S | Hộ vệ S, tháp hộ vệ U, gia cố công trình S | Vận chuyển nâng cao S, di tích III U |
| IV | Hiệu suất công trình S, sức chứa đệm S | Dự báo gen nâng cao U, slot ấp thứ ba U | Xuyên kháng S, trạm hỗ trợ phòng thủ U | Sức tải nâng cao S, di tích IV U |
| V | Tối ưu sản xuất S, bảo vệ tinh thể S | Phân tích di truyền hoàn chỉnh U, hàng chờ tiến hóa thêm U | Kháng hiệu ứng S, thử thách boss nâng cao U | Thám hiểm cao cấp U, vận chuyển cao cấp S |

Mỗi thời đại chiến đấu có ít nhất một nút U. Nhánh Rồng chỉ chăm sóc/di truyền/tiến hóa/mở hệ đã cho phép, không cộng combat. Khai thác thuộc Kinh tế, sức tải/vận chuyển và mở vùng thuộc Khám phá. Tiền đề liên ngành ví dụ Vận chuyển nâng cao yêu cầu sức tải và tốc độ hành trình; tốc độ khai thác yêu cầu kỹ thuật khai khoáng và chuyên môn lao động phù hợp, không đòi toàn bộ nhánh. Không nguyên tố phi chiến đấu, không tăng cấp skill trực tiếp, không leader buff. Mọi công nghệ đều có đường mở; tính năng vùng tắt có đường tương đương. Không tạo công nghệ ẩn.

**Thời lượng baseline D24:** I 1–30 phút, II 30 phút–2 giờ, III 2–8 giờ, IV 8–24 giờ, V 12–48 giờ, trừ công nghệ đầu miễn phí tức thời D12.30. Giảm bắt kịp 50% cho thời đại thấp hơn, Học viện 2% mỗi cấp sau cấp 1 tối đa 30%, sự kiện định kỳ giảm 20% theo D20; tổng giảm thời gian cơ sở tối đa 70% trước hỗ trợ/tăng tốc, giá giữ nguyên. Đây là baseline thử nghiệm, không tính lại active. Tăng tốc chung với xây, ngưỡng miễn phí theo D04.29, liên minh D16. Chi phí theo D12.04/.17. Hiệu ứng liên tục áp từ thời điểm hoàn thành, job đã start giữ snapshot. Thưởng hoàn tất thời đại mỹ phẩm/title một lần, không sức mạnh.

**Luồng:** chọn cấp đích → kiểm tra tiền đề, thời đại, slot và chi phí → đặt trước trong kho hoặc bắt đầu và khấu trừ → job end_at → hoàn thành nguyên tử, hiệu ứng/claim và slot → xử lý nút đặt trước hợp lệ. Active và đặt trước không chạy công nghệ trùng; hủy active xác nhận hoàn 50%, hủy đặt trước giải phóng còn lại. Không cần đăng nhập để tiếp tục; chiến đấu không ngắt job; push hoàn thành opt-in riêng D12.24. UI thời đại kế tiếp mờ không đặt trước được, trang tổng hợp stat/trần, hồ sơ công khai chỉ era badge. Skin không đổi hiệu suất hay tọa độ Học viện.

**Kỹ thuật và test bổ sung:** catalog version bất biến, ID ổn định, DAG check trước publish, quyền sở hữu giữ nguyên, active giữ version, đặt trước thiếu điều kiện/đổi giá chờ xác nhận. Kiểm tra retry, cap 1 reserve/slot, cap 2 active, slot 2 chỉ qua node Kinh tế III, thời gian gốc ≤48h, giảm không cộng trùng, tắt vùng không khóa tech, không lộ tree người khác, đổi skin không đổi job. Chưa chạy runtime test; D24 điều chỉnh bằng mô phỏng/playtest.

## 28. Truy vết
|ID|Chọn|Nội dung|
|---|---|---|
|D12.01|D|Cây nghiên cứu theo thời đại, mỗi thời đại có nhánh theo nhóm (kinh tế, rồng, chiến đấu, khám phá); mở thời đại theo nhà chính.|
|D12.02|B|Một Học viện duy nhất; không phòng nghiên cứu chuyên ngành riêng.|
|D12.03|D|Một slot nghiên cứu, mở slot thứ hai bằng tiến trình; không bán slot.|
|D12.04|D|Chi phí theo nhóm tài nguyên, thêm tinh thể cho nút cao cấp và vật phẩm đặc biệt cho nút hiếm; không bắt buộc kim cương.|
|D12.05|C|Tăng tốc bằng vật phẩm/kim cương, miễn phí khi thời gian còn lại dưới ngưỡng theo nhà chính; liên minh giúp để D16.|
|D12.06|C|Xen kẽ nút mở khóa (công trình, slot, tính năng) và nút cộng chỉ số; ưu tiên nút mở khóa, tránh chuỗi +% nhỏ.|
|D12.07|C|Nghiên cứu mở/nâng hệ rồng (phân tích gen D07.41, slot ấp D07.47, điều kiện tiến hóa D08.04); rồng không trực tiếp làm việc nghiên cứu.|
|D12.08|A|Không có nút loại trừ; mọi nút đều mở được dần.|
|D12.09|B|Nâng cấp Học viện không dừng nghiên cứu đang chạy; nghiên cứu theo cấp cũ đến khi xong (giống D04.26).|
|D12.10|C|Giao diện tab theo thời đại, nhóm theo nhánh, đánh dấu rõ nút mở khóa và tiên quyết còn thiếu; không gợi ý tự động (D10.47).|
|D12.11|B|Năm thời đại công nghệ; mở theo tiến trình nhà chính; tiếp tục nghiên cứu thời đại cũ, không reset. Tên và mốc mở cụ thể chưa chốt.|
|D12.12|C|Bốn nhánh trong mỗi thời đại: kinh tế, rồng, chiến đấu, khám phá.|
|D12.13|E|Số lượng công nghệ thích ứng theo nội dung, nhu cầu mở khóa, đặc điểm nhánh và thời đại; không ép các nhóm bằng nhau.|
|D12.14|E|Số cấp công nghệ theo chức năng, thời đại và giới hạn; nút mở khóa thường một cấp, nút chỉ số có thể nhiều cấp; độc lập cấp Học viện/nhà chính.|
|D12.15|E|Điều kiện thích ứng theo công nghệ: nhà chính, Học viện, thời đại, tiền đề, công trình liên quan, rồng, thành tựu, khám phá và điều kiện đặc biệt; không bắt buộc mọi nhóm, không khóa vĩnh viễn.|
|D12.16|E|Liên kết tiền đề thích ứng cùng nhánh, khác nhánh, khác thời đại, nhiều tiền đề; không phụ thuộc vòng lặp, mọi công nghệ có đường mở hợp lệ.|
|D12.17|E|Chi phí thích ứng theo thời đại, cấp, chức năng, giá trị mở khóa/hiệu quả và cân bằng kinh tế; cấu hình chung theo phiên bản, không định giá theo tài sản cá nhân; giữ D12.04 không bắt buộc kim cương.|
|D12.18|C|Thời gian gốc tối đa một cấp công nghệ 48 giờ (trước các khoản giảm); phút ở đầu game, giờ ở giữa.|
|D12.19|B|Nghiên cứu độc lập hoàn toàn với thợ xây và hàng chờ xây; Học viện có slot riêng.|
|D12.20|B|Mỗi slot đặt trước 1 công nghệ; giữ chỗ tài nguyên như hàng chờ xây D04.35; tự bắt đầu khi slot trống, kể cả offline.|
|D12.21|C|Slot thứ 2 mở bằng một nút mở khóa nhánh Kinh tế ở thời đại III.|
|D12.22|B|Hoàn thành mọi công nghệ của một thời đại thưởng trang trí đảo hoặc danh hiệu, không tăng sức mạnh.|
|D12.23|B|Công nghệ ở thời đại thấp hơn thời đại hiện tại giảm thời gian nghiên cứu (đề xuất 50%); chi phí giữ nguyên.|
|D12.24|B|Thông báo đẩy khi nghiên cứu xong, mặc định tắt, người chơi tự bật; không tính vào giới hạn D11.49.|
|D12.25|C|Kinh tế: mở chuyên môn công trình (D04.31), sức chứa hàng chờ xây (D04.34), slot 2; chỉ số sản lượng, sức chứa kho, tốc độ khai thác.|
|D12.26|B|Rồng: mở hệ D12.07 và chỉ số chăm sóc (tốc độ ấp, hồi năng lượng); không chỉ số chiến đấu.|
|D12.27|B|Khám phá: sức tải/vận chuyển và mở vùng bản đồ, loại nguồn mới (chi tiết D15); giữ trần 5 chuyến D11.30.|
|D12.28|B|Chiến đấu (tấn công, phòng thủ, chiến thuật): chỉ chốt khung, mỗi thời đại mở ít nhất 1 khả năng mới và chỉ số có trần; chi tiết D13/D14.|
|D12.29|B|Trần theo từng loại chỉ số (ví dụ sản lượng tối đa +50% từ nghiên cứu); cộng dồn, không nhân; không đếm trùng (D04.41).|
|D12.30|B|Công nghệ đầu tiên là một bước của chuỗi "Hành trình đầu tiên": miễn phí, xong ngay.|
|D12.31|B|Cây công nghệ liên minh riêng (chi tiết D16); cây cá nhân không phụ thuộc liên minh.|
|D12.32|B|Chỉ số liên tục áp ngay khi xong; việc đã bắt đầu (xây, ấp, chuyến khai thác) giữ chỉ số lúc bắt đầu.|
|D12.33|B|Lịch sử là trạng thái cấp trên cây; không nhật ký riêng (D11.48).|
|D12.34|A|Máy chủ lưu job và thời điểm bắt đầu/kết thúc, tính hoàn thành khi có yêu cầu (tính lười); nút đặt trước tính cùng cách.|
|D12.35|C|Mỗi cấp Học viện giảm nhẹ thời gian nghiên cứu (có trần); không nâng cấp công nghệ, không thay mốc nhà chính của thời đại.|
|D12.36|B|Chiến đấu không làm dừng, chậm hay mất tiến độ nghiên cứu.|
|D12.37|C|Tài nguyên giữ chỗ cho nút đặt trước vẫn trong kho, có thể bị cướp; thiếu thì nút đặt trước chờ đến khi đủ.|
|D12.38|B|Sự kiện định kỳ giảm thời gian nghiên cứu (ví dụ −20% cuối tuần), không giảm giá kim cương; lịch ở D20.|
|D12.39|B|Người khác chỉ thấy thời đại hiện tại (huy hiệu hồ sơ), không thấy chi tiết cây.|
|D12.40|B|Dùng chung vật phẩm tăng tốc với xây dựng (D04.28).|
|D12.41|B|Tinh thể và vật phẩm đặc biệt có từ khai thác, nhiệm vụ, sự kiện; mua được nhưng giới hạn mỗi ngày.|
|D12.42|A|Không có công nghệ ẩn; mọi công nghệ của thời đại đã mở đều hiện rõ cùng điều kiện.|
|D12.43|B|Xem trước thời đại kế tiếp dạng mờ, không bắt đầu hay đặt trước được.|
|D12.44|A|Ở khu vực giới hạn giờ chơi, nghiên cứu vẫn chạy theo thời gian thực; giới hạn chỉ tính thời gian đăng nhập.|
|D12.45|A|Đếm ngược hiển thị theo giờ máy chủ; lệch thì lấy máy chủ làm chuẩn.|
|D12.46|B|Hủy job đang chạy hỏi xác nhận một lần, hiện số tài nguyên hoàn (50%, D04.35); hủy đặt trước không cần xác nhận.|
|D12.47|B|Trang tổng hợp chỉ số từ nghiên cứu so với trần theo từng loại.|
|D12.48|Ủy quyền|Thêm/đổi công nghệ bằng config version bất biến; giữ quyền sở hữu/cấp đã đạt, active giữ giá/time/effect snapshot hợp lệ; đặt trước giữ báo giá cũ nếu còn tương thích, nếu không cần xác nhận lại và giải phóng phần giữ chỗ khi hủy.|
|D12.49|Ủy quyền|Baseline năm thời đại theo nhà chính 1/5/10/18/25; Học viện 3×3 từ nhà chính 3; danh mục U/S theo mục 27 và D24, giới hạn thời gian gốc 48h, cấp/giá/hiệu quả qua playtest; slot 2 do nút Kinh tế III, mỗi slot đặt trước 1.|
|D12.50|Ủy quyền|Học viện truy cập từ công trình hoặc menu quản lý; hiện cấp/tiền đề/slot/đặt trước/so sánh cap, không gợi ý tự động; skin D18 không tác động nghiên cứu; server điều kiện/DAG/job/effect chung, chỉ Unity hiển thị.|

## Consistency 1.3

Danh mục 52 nút (12/10/12/9/9 theo thời đại), tách gỗ và đá, bổ sung hàng chờ xây IV và V theo D04.34. 2 ô cơ bản, 3 mở ở II, 4 ở IV, 5 ở V; chỉ khi P2 bật. Chi tiết và tiên quyết trong D12-Research-Detail và research.json.
