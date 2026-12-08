# GSD 1.0 — hợp đồng đặc tả hành động (candidate)

Dữ liệu [screen_actions](../../GameData/GCD-1.0/screen_actions.json), [error_catalog](../../GameData/GCD-1.0/error_catalog.json), [mutation_contract](../../GameData/GCD-1.0/mutation_contract.json), [acceptance_cases](../../GameData/GCD-1.0/acceptance_cases.json). Tham chiếu UX/perf hiện có; không thay thế ux_specs.json.

- Mỗi thao tác có nhãn, màn, endpoint dự kiến, trường request, guard, lỗi, pending, retry. Các endpoint là đề xuất, không phải API đã chạy.
- 33 ca kiểm thử được đặc tả theo given/when/then, chưa chạy integration. Không tính PASS cho ca chưa chạy.
- Còn thiếu wireframe từng trạng thái, màn phụ gen/account, phần P2–P4 và server implementation.

## Consistency 1.3

Thêm `gear_view` với 10 thao tác, 7 mã lỗi và 13 ca kiểm thử hồi quy. Các hành động khảm/nâng rarity thuộc P2; kiểm tra phía server, không chỉ UI. Tất cả 33 ca vẫn ở trạng thái specified_not_run. [Audit](../GCD-1.0/CONSISTENCY-1.3.md).

## GSD 1.5

30 màn, 103 thao tác, 59 lỗi, 42 ca acceptance chưa chạy. [Wireframe HTML](Dravio-Wireframes-1.5.html) tải file và mở trình duyệt; [tọa độ JSON](../../GameData/GCD-1.0/wireframes.json). Bố cục thô, chưa phải Unity.

**Nguồn chính:** [UX/UI 06](../GDD-2.0/06-UX-UI/README.md) có 68 wireframe chi tiết. HTML GSD chỉ là 30 mẫu panel để xem action contract, không phải danh mục UX đầy đủ. **Wireframe GSD không phải nguồn chuẩn**: khi dựng giao diện Unity (kể cả giao cho AI), chỉ dùng 06-UX-UI và [handoff H01–H08](../GDD-2.0/06-UX-UI/handoff/README.md#nguồn-bố-cục-chuẩn-duy-nhất). Tên màn alias ghi trong wireframes.json.


## Đồng bộ phạm vi UI/chat

41 mã màn trong ui_screens (30 gốc + 11 chat), 157 action trong screen_actions, 106 mã lỗi trong error_catalog; 40 mã màn và 55 action UX mở rộng vẫn riêng, không trùng. Tổng 81 mã màn. 30 wireframe JSON GSD là tập con, không phải tổng UI. 23 wireframe chat ánh xạ trạng thái/tab; P3a/b tắt. Chưa chạy integration; 54 action chat giữ payload mô tả, `payload_review_required`, không dùng request_fields rỗng để triển khai. Xem [CURRENT](../CURRENT.md).


## BATTLE_TX_V1

Hợp đồng [battle ba pha](../GDD-2.0/03-Tech/D23-Battle-Transaction-Contract.md) trong mutation_contract, UI_pve_resolve hỗ trợ pending/terminal và BATTLE_BUSY/BATTLE_ABORTED (tổng error_catalog 108). 157 action, 81 mã màn không đổi. Không dùng receipt pending làm grant; runtime chưa triển khai, các ca fault injection chưa chạy trên DB.


## ROSTER_V1 / SHOWCASE_V1

Hiện hành: 41 màn GSD + 40 màn UX = 81, 158 action GSD (gồm roster_move), 112 mã lỗi; UX extension 57 action (55 cũ + 2 local Showcase P1). Không thêm screen/endpoint server cho Showcase. [SHOWCASE_V1](../GDD-2.0/06-UX-UI/SHOWCASE-P1.md) là preview/ảnh cục bộ, gate riêng; runtime chưa triển khai. Các số liệu cũ phía trên là snapshot lịch sử.
