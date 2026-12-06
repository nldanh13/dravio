# GSD 1.0 — hợp đồng đặc tả hành động (candidate)

Dữ liệu [screen_actions](../../GameData/GCD-1.0/screen_actions.json), [error_catalog](../../GameData/GCD-1.0/error_catalog.json), [mutation_contract](../../GameData/GCD-1.0/mutation_contract.json), [acceptance_cases](../../GameData/GCD-1.0/acceptance_cases.json). Tham chiếu UX/perf hiện có; không thay thế ux_specs.json.

- Mỗi thao tác có nhãn, màn, endpoint dự kiến, trường request, guard, lỗi, pending, retry. Các endpoint là đề xuất, không phải API đã chạy.
- 33 ca kiểm thử được đặc tả theo given/when/then, chưa chạy integration. Không tính PASS cho ca chưa chạy.
- Còn thiếu wireframe từng trạng thái, màn phụ gen/account, phần P2–P4 và server implementation.

## Consistency 1.3

Thêm `gear_view` với 10 thao tác, 7 mã lỗi và 13 ca kiểm thử hồi quy. Các hành động khảm/nâng rarity thuộc P2; kiểm tra phía server, không chỉ UI. Tất cả 33 ca vẫn ở trạng thái specified_not_run. [Audit](../GCD-1.0/CONSISTENCY-1.3.md).

## GSD 1.5

30 màn, 103 thao tác, 59 lỗi, 42 ca acceptance chưa chạy. [Wireframe HTML](Dravio-Wireframes-1.5.html) tải file và mở trình duyệt; [tọa độ JSON](../../GameData/GCD-1.0/wireframes.json). Bố cục thô, chưa phải Unity.

**Nguồn chính:** [UX/UI 06](../GDD-2.0/06-UX-UI/README.md) có 68 wireframe chi tiết. HTML GSD chỉ là 30 mẫu panel để xem action contract, không phải danh mục UX đầy đủ. Tên màn alias ghi trong wireframes.json.
