# LiveOps — vận hành nội dung sau ra mắt

**Trạng thái:** đề xuất, cần duyệt. Dựa trên D20 (mùa PvP 28 ngày, sự kiện theo thời hạn, sự kiện cuối tuần đầu tháng giảm 20% thời gian), DIR.12 (Tháp Thử thách) và cờ tính năng D23. Lên nhà chính 25 mất khoảng 180 ngày (DIR.05), nên phải có nội dung mới đều đặn để người chơi giữa game không thấy trống.

## Vòng sự kiện tự động 28 ngày (LIVEOPS_28D_V1)

**Phạm vi:** ứng viên P4, mọi cờ tắt, chưa có runtime. Người dùng gỡ tạm dừng hẹp ngày 2026-12-08 chỉ cho phần này: 4 mẫu sự kiện, chỉ thưởng mỹ phẩm. Dữ liệu ở [liveops-28d-v1.json](../../../GameData/design/liveops-28d-v1.json), kiểm bằng `validate-liveops-28d-v1.mjs`. Phần còn lại của LiveOps (sự kiện lớn, sự kiện thủ công) vẫn tạm dừng.

Bốn mẫu cố định xoay vòng tự động, khớp tuyệt đối với [Sổ Hành Trình 28 ngày](MONETIZATION-V2.md) §2: bắt đầu 00:00 UTC thứ Hai, mỗi tuần một mẫu, không cần người vận hành bấm tay.

| Tuần | Sự kiện | Hành động tính (trigger hiện có) | Thưởng |
|---|---|---|---|
| 1 | Lễ hội Kiến Thiết | `build_steps`, `collect_gold/food/wood/stone` | 2 huy hiệu, 1 khung Showcase |
| 2 | Mùa Sinh Sôi | `feed_food`, `hatch_eggs`, `breed_eggs` | 2 huy hiệu, **1 món bộ sưu tập miễn phí** |
| 3 | Thử Thách Họ Rồng | `rewarded_pve_wins_with_family`*, 2 họ rồng xoay theo mùa | 3 huy hiệu |
| 4 | Hội Chợ Mùa | `daily_complete`*, `collect_gold/food/wood/stone` | 2 huy hiệu, **1 món bộ sưu tập miễn phí** |

\* Có trong danh mục trigger D20 nhưng chưa có luật trong `progress_event_rules`; cần thêm luật tiến độ trước runtime, không phải hành động mới.

**Không bắt cày thêm.** Điểm là số ngày UTC trong tuần có ít nhất một hành động hợp lệ, không phải số lượng. Mốc ở 2, 4 và 5 ngày, nên chơi 5 trong 7 ngày là đủ. Không có mini-game hay hành động mới, sự kiện chỉ đổi trọng tâm mỗi tuần. Mốc chưa nhận khi hết tuần được tự cấp ở lần đăng nhập sau.

**Nối với bộ sưu tập.** Mỗi mùa có một bộ 4 món ([V2](MONETIZATION-V2.md) §6): 2 món miễn phí từ tuần 2 và tuần 4, 1 món trong Sổ Hành Trình, 1 món ở Cửa hàng mùa hoặc Gói Đỡ Đầu.

**Ba hàng rào kỹ thuật.**
1. Chống nhận trùng: khóa `uid:event_template_id:utc_cycle:milestone`, chỉ đếm `event_id` máy chủ đã commit.
2. Không hồi tố: chỉ tính sự kiện phát sinh trong khung tuần UTC nửa mở [đầu tuần, đầu tuần sau). Việc làm trước đó không tính.
3. Không phát tài nguyên: thưởng chỉ là mỹ phẩm, nên không cần trần ngân sách 5–8% và không chạm sàn HQ25 ≥180 ngày.

**Hoãn khỏi đề xuất gốc (cần quyết định và mô phỏng riêng):**
- Thưởng thức ăn và sách kỹ năng ở tuần 2: là nguồn tài nguyên mới, luật freeze cấm thêm nguồn khi chưa mô phỏng.
- Tiến hóa ở tuần 2: mọi bậc tiến hóa đang tắt.
- Lọc theo nguyên tố ở tuần 3: chưa có luật tiến độ theo nguyên tố. Lọc theo họ rồng đã có nên dùng tạm.
- Đổi vàng ở tuần 4: CURRENT §3 (D24.08, GCD1.6–1.7) không cho thêm chỗ tiêu vàng thử nghiệm. Mô phỏng hiện tại kết thúc năm với khoảng 21,4–22,3 triệu vàng. Con số 66–68 triệu chỉ là trần tham chiếu của bài kiểm tra hồi quy.
- Thăm đảo và thả tim ở tuần 4: tương tác giữa người chơi, đang tạm dừng (P3).
- Giảm 20% thời gian xây hoặc nghiên cứu cuối tuần đầu tháng: không dùng trong vòng này.

Trước lần bật đầu và mỗi lần đổi mẫu, thử ranh giới kỳ, reconnect, nhận thưởng lặp và ảnh hưởng kinh tế trên staging. Khi lỗi, tắt mẫu và đối soát giao dịch đã ghi. Chỉ bổ sung sự kiện thủ công hoặc nội dung P2/P3 sau khi có nguồn lực và đạt gate trong [kế hoạch sản xuất](../05-Production/PRODUCTION_PLAN.md).
