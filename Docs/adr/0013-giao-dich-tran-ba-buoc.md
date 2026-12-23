# 0013. Giao dịch trận ba bước, tính trận ngoài transaction

- Trạng thái: Đang áp dụng (BATTLE_TX_V1)
- Ngày: 2026-12-21
- Phạm vi: `Backend/vs2`, `Backend/IslandServer`, [D23-Battle-Transaction-Contract](../GDD-2.0/03-Tech/D23-Battle-Transaction-Contract.md)

## Bối cảnh
Một trận PvE có thể tốn tới 180 giây mô phỏng. Giữ transaction DB trong lúc tính làm khóa hàng và cạn kết nối. Gửi lại cùng lệnh không được tạo kết quả mới.

## Quyết định
- Bước 1 (commit): giữ đội, ghi snapshot, seed, lease và fence.
- Bước 2: CPU tính trận, không chạm DB, 10 bước/giây.
- Bước 3 (commit): kiểm lease/fence, ghi kết quả và thưởng theo giờ UTC lúc kết thúc.
- Mỗi tài khoản tối đa một trận. Thử lại cùng ID trả lại kết quả cũ. Hủy giữa chừng không tính thua. Replay tối đa 64 KiB.

## Đừng gỡ nếu chưa
Có bằng chứng tải cho một mô hình khác. Không gộp ba bước thành một transaction.

## Nguồn
[CURRENT](../CURRENT.md) §3 dòng "Trận đấu", `Backend/vs2/lib/battle-lifecycle.mjs`, `Backend/vs2/lib/battle-engine.mjs`.
