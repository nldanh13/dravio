# GSD 1.0 — hợp đồng đặc tả hành động (candidate)

Dữ liệu [screen_actions](../../GameData/GCD-1.0/screen_actions.json), [error_catalog](../../GameData/GCD-1.0/error_catalog.json), [mutation_contract](../../GameData/GCD-1.0/mutation_contract.json), [acceptance_cases](../../GameData/GCD-1.0/acceptance_cases.json). Tham chiếu UX/perf hiện có; không thay thế ux_specs.json.

- Mỗi thao tác có nhãn, màn, endpoint dự kiến, trường request, guard, lỗi, pending, retry. Các endpoint là đề xuất, không phải API đã chạy.
- 20 ca kiểm thử được đặc tả theo given/when/then, chưa chạy integration. Không tính PASS cho ca chưa chạy.
- Còn thiếu wireframe từng trạng thái, màn phụ gear/gen/account, phần P2–P4 và server implementation.
