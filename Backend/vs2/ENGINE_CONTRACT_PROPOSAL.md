# ENGINE_V1: 6 nhóm luật engine trận PvE (P1)

**Trạng thái: chủ dự án đã duyệt nguyên bộ ngày 2026-12-15 (ENGINE_V1).** Các giá trị đã được ghi vào D13 Detail cùng PR này và lock đã cập nhật; catalog và manifest không đổi. Nó trả lời bảng "Reviewable engine contract checklist" trong [INTEGRATION_GAPS.md](INTEGRATION_GAPS.md) bằng một giá trị cụ thể cho mỗi trường. Khi được duyệt, PR triển khai sẽ: ghi các giá trị này vào D13 Detail (bỏ nhãn **[Đề xuất]** tương ứng), thêm golden trace cho từng lựa chọn, rồi lắp engine từ các component đã có trong `lib/`.

Nguyên tắc chọn: ưu tiên quy tắc **đã viết sẵn** trong [D13 Detail](../../Docs/GDD-2.0/01-Gameplay/D13-Combat-Detail.md) §2–§15; khi D13 im lặng, chọn phương án không phụ thuộc thứ tự duyệt và dễ kiểm bằng oracle số nguyên.

## 1. Thứ tự pha trong một bước (`tick_phase_order`)

| Quyết định | Đề xuất |
|---|---|
| Thứ tự pha | Giữ nguyên D13 Detail §5: hết hiệu ứng → DoT → chọn mục tiêu → quyết định → di chuyển → commit → phản ứng → gục → kết thúc. |
| Khống chế cứng tới cùng bước với commit của mục tiêu | **Commit trước, khống chế có hiệu lực từ bước t+1.** Mọi commit trong bước t được tính trên trạng thái khống chế chụp ở đầu pha commit; hiệu ứng áp ra trong pha commit chỉ được ghi vào hàng đợi và áp sau khi mọi commit của bước đã tính. Kết quả không phụ thuộc thứ tự duyệt thực thể. Hết `blocked_same_tick_order`. |
| Gục cùng bước | Gục xử lý đồng thời ở pha 8: hai bên hạ nhau cùng bước thì cả hai gục; đòn đã commit trong bước vẫn trúng. |
| Hai phe hết cùng bước | Tính **thua** cho người chơi (không thưởng, không mất gì, theo D13 §9 "thua không mất gì"). |

Golden trace: A commit đúng bước bị B trói; đảo thứ tự duyệt cho cùng kết quả; hai rồng hạ nhau cùng bước.

## 2. Di chuyển (`movement_units`, `occupancy_update_order`, `blocked_path_policy`)

| Quyết định | Đề xuất |
|---|---|
| Đơn vị | Vị trí theo milli-ô. Mỗi bước di chuyển `speed × 10` milli-ô (= `speed/10` ô/giây ở 10 Hz, D13 §2). Số nguyên, không cần cắt. |
| Thứ tự cập nhật chiếm ô | Tuần tự theo thứ tự duyệt của D13 §3 (bên công trước, rồi `position`, rồi `entity_id`). Thực thể đi sau thấy ô thực thể đi trước vừa chiếm. Giữ ứng viên hiện có trong `lib/straight-movement.mjs`. |
| Bị chặn | Thử thẳng → lệch +45° → −45° → +90° → −90°; vẫn kẹt thì đứng yên bước đó (D13 §8). Không A*. |
| Góc vuông | Đi chéo qua góc chỉ hợp lệ khi cả hai ô kề cạnh đều trống. |

Golden trace: hai thực thể tranh một ô; góc vuông; tốc độ lẻ (speed 11); đúng biên tầm đánh.

## 3. Khiên (`shield_overlap_policy`, `shield_rounding`)

| Quyết định | Đề xuất |
|---|---|
| Chồng khiên | Mỗi thực thể có **một** khiên. Khiên mới: lượng = `min(trần 25% HP tối đa, max(lượng còn lại, lượng mới))`, hạn = hạn của khiên mới. Không cộng dồn. Hết `blocked_overlap`. |
| Thứ tự trong bước | Khiên hết hạn ở bước t bị gỡ ở pha 1, nên không đỡ sát thương của bước t. |
| Làm tròn | Lượng khiên tính bằng milli, làm tròn xuống về HP nguyên khi áp. Sát thương trừ khiên trước, phần thừa trừ HP; tối thiểu 1 nếu trúng (D13 §6 bước 7). |

Golden trace: hai khiên chồng; khiên hết hạn và sát thương cùng bước; hấp thụ trọn; overkill.

## 4. Khống chế và phản ứng (`cc_window_anchor`, `cc_overlap_policy`, `reaction_order`, `reaction_chain_policy`)

| Quyết định | Đề xuất |
|---|---|
| Neo cửa sổ 10 giây | Mở tại bước khống chế cứng đầu tiên trúng mục tiêu; cửa sổ mới chỉ mở sau khi cửa sổ cũ hết. |
| Chồng Trói/Đóng băng | Tính **hợp** thời gian (khoảng trùng chỉ đếm một lần). Áp lại thì làm mới thời gian theo `refresh_no_magnitude_stack`. Phần vượt 3 giây bị cắt, mục tiêu miễn khống chế tới hết cửa sổ (D13 §10). |
| Nhiều phản ứng khớp cùng một đòn | Chỉ phản ứng có `reaction_id` nhỏ nhất kích hoạt (`MULTIPLE_MATCH_ORDER` = id tăng dần, tối đa 1 mỗi đòn). |
| Chuỗi | Chiều sâu 3, tối đa 32 sự kiện con mỗi bước, vượt thì ghi `chain_truncated` (D13 §5). Phản ứng sinh ra không tự kích hoạt phản ứng trên chính mục tiêu đó trong cùng bước. |
| Lan (spread) | Người nhận theo thứ tự duyệt; thời gian kế thừa = thời gian còn lại của trạng thái gốc, không làm mới. |

Golden trace: biên cửa sổ; làm mới/kéo dài; hai nguyên tố cùng khớp; lan sang nhiều mục tiêu.

## 5. Pipeline chỉ số (`stat_pipeline`, `enemy_affinity_resistance`, `crit_defaults`, `final_rounding`)

| Quyết định | Đề xuất |
|---|---|
| Thứ tự chỉ số | Gốc theo loài và cấp → độ hiếm → gen → tuổi → trang bị → (công nghệ: P2, bằng 0). Cộng phần trăm trong cùng nhóm, nhân giữa các nhóm, không đếm trùng (D20.27). Snapshot chỉ do server dựng từ DB. |
| Sức khỏe | Không ảnh hưởng chỉ số; chỉ là điều kiện vào trận (≥ 40, CURRENT §3). |
| Chí mạng mặc định | 5% tỷ lệ, hệ số 1,5 cho mọi loài (D13 §15), trần 35% / 1,75. |
| Kháng nguyên tố của địch | `element_affinity` 80 → kháng chủ đạo 15% (D13 §15). |
| Hai nguyên tố phụ ngang nhau | Chọn nguyên tố có id nhỏ hơn. |
| Làm tròn | Mọi phép tính milli, làm tròn nửa lên **một lần** ở cuối mỗi đòn (D13 §3, §6). |

Golden trace: cùng snapshot qua oracle số học độc lập; hòa nguyên tố phụ; biến thiên cấp/tuổi/trang bị.

## 6. Phiên bản codec (`snapshot_codec_version`, `seed_derivation_version`, `replay_codec_version`)

| Quyết định | Đề xuất |
|---|---|
| Snapshot | `snapshot_v1`: JSON chuẩn hóa (khóa sắp xếp, UTF-8, số nguyên), `snapshot_hash` = SHA-256. Bất biến sau prepare. |
| Seed | `seed_v1`: `xoshiro128**` khởi tạo bằng 128 bit đầu của `HMAC-SHA256(server_secret, battle_id)` (D13 §3). Retry dùng lại cùng seed. Seed không rời server, không vào log. |
| Replay | `replay_v1`: nhị phân varint theo bảng sự kiện D13 §11, base64 khi trả JSON, ≤ 65.536 byte trước base64. Vượt trần thì trả `summary` thay replay, không đổi kết quả. |

Golden trace: restart/retry ra cùng kết quả; seed không có trong DTO/log; trận 5v5 đủ 180 giây ≤ 64 KiB.

## Sau khi duyệt

1. PR hợp đồng: cập nhật D13 Detail và INTEGRATION_GAPS, golden trace, lock nếu file bị khóa thay đổi.
2. PR engine: mô-đun thuần `lib/battle-engine.mjs` ghép các component sẵn có, chạy 1.000 trận xác định từng byte (D13 §14.1), đo CPU/kích thước replay.
3. PR nối transaction B: kết quả engine đi vào đường quyết toán riêng tư đã có, rồi mở HTTP `battle.resolve` cho fixture.

Không tuyên bố cân bằng hay tỷ lệ thắng cho tới khi có bộ đo D13 §12.
