# D03 — Hòn đảo: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D03-Island.md](D03-Island.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D03.01–30 thành số liệu mở rộng, chướng ngại, đường, bố cục, trang trí, ngân sách hiệu năng, dữ liệu và kiểm thử. Số liệu kinh tế dùng [bảng số liệu gốc](../Appendix/NUMBERS_BASELINE.md). Mọi con số là **baseline thử nghiệm**, cân chỉnh theo D24 bằng mô phỏng và playtest; nơi D13–D24 đã ghi số thì lấy theo đó.

---

## 1. Mở rộng đảo (D03.03–07)

| Lần | Kích thước | Ô mới | Điều kiện | Chi phí | Thời gian | Thợ |
|---|---|---:|---|---|---|---|
| Ban đầu | 32 × 32 | 1.024 | | | | |
| 1 | 40 × 40 | +576 | Nhà chính 5 | 1.210 vàng, 972 gỗ, 729 đá | 30 phút | 1 |
| 2 | 48 × 48 | +704 | Nhà chính 10 | 4.870 vàng, 3.890 gỗ, 2.920 đá, 97 tinh thể | 4 giờ | 1 |
| 3 | 56 × 56 | +832 | Nhà chính 18 | 44.900 vàng, 35.900 gỗ, 26.900 đá, 897 tinh thể | 12 giờ | 1 |
| 4 | 64 × 64 | +960 | Nhà chính 25 | 313.000 vàng, 250.000 gỗ, 188.000 đá, 6.260 tinh thể | 24 giờ | 1 |

- Chi phí mỗi lần mở rộng bằng công thức gốc của nhà chính ở cấp vừa đạt: vàng `400 × 1,32^(n−1)`, gỗ 80%, đá 60% (không áp phần tăng giá cuối game DIR.10), để mở rộng là phần thưởng có giá trị nhưng không vượt mặt nhà chính.
- Đang mở rộng: vùng mới hiện viền nhấp nháy nhẹ; vẫn xây và đặt trong vùng cũ bình thường.
- Tâm và tọa độ cũ giữ nguyên (D03.04). Tọa độ lưu theo tâm: ô (0, 0) là tâm đảo, phạm vi từ −16..15 đến −32..31.

---

## 2. Chướng ngại (D03.08–14)

### 2.1 Loại và số liệu thời đại I
| Loại | Ô chiếm | Chi phí dọn | Thời gian | Nhận |
|---|---|---:|---|---|
| Bụi rậm | 1 × 1 | 50 vàng | 30 giây | 80 thức ăn |
| Cây đổ | 1 × 1 | 50 vàng | 30 giây | 100 gỗ |
| Cây cổ thụ | 2 × 2 | 150 vàng | 2 phút | 350 gỗ |
| Đá lớn | 2 × 2 | 150 vàng | 2 phút | 280 đá |
| Tảng đá khổng lồ | 3 × 3 | 400 vàng | 5 phút | 800 đá |

**Hệ số theo thời đại** (nhân cả chi phí và phần nhận; thời gian giữ nguyên):
| Thời đại | I | II | III | IV | V |
|---|---:|---:|---:|---:|---:|
| Hệ số | 1 | 2 | 4,5 | 17 | 53 |

Hệ số bám sản lượng mỏ vàng ở cấp nhà chính mở thời đại (120 → 232 → 532 → 2.000 → 6.373 mỗi giờ, D24.08), nên một lần dọn bụi hay cây đổ luôn bằng khoảng 25 phút sản lượng vàng, và phần thưởng bằng khoảng 1 giờ sản lượng gỗ, đá hay thức ăn.

### 2.2 Giới hạn và tái sinh
| Kích thước đảo | Giới hạn ô chướng ngại (3%) | Ban đầu |
|---|---:|---|
| 32 × 32 | 30 | 14 vật thể = 23 ô: 6 cây đổ, 5 bụi rậm, 3 đá lớn |
| 40 × 40 | 48 | Vùng mới sinh thêm chướng ngại đến 50% giới hạn |
| 48 × 48 | 69 | Như trên |
| 56 × 56 | 94 | Như trên |
| 64 × 64 | 122 | Như trên |

- Tái sinh: mỗi lần hẹn giờ ngẫu nhiên trong khoảng 12–48 giờ (D03.10), sinh **1 vật thể** ở ô trống hợp lệ cách công trình hay đường ít nhất 1 ô, chỉ khi tổng ô chướng ngại cộng footprint của vật thể mới vẫn ≤ 3%. Tỷ lệ loại: bụi 35%, cây đổ 35%, cây cổ thụ 12%, đá lớn 12%, tảng đá khổng lồ 6%.
- Trung bình khoảng 0,8 vật thể mỗi ngày.
- Dọn đồng thời không giới hạn, không dùng thợ (D03.14).

---

## 3. Đường (D03.15–20)

| Thời đại | Vật liệu mặc định | Giá mỗi ô (vàng) |
|---|---|---:|
| I | Đất nện | 10 |
| II | Sỏi | 25 |
| III | Đá lát | 60 |
| IV | Gạch | 200 |
| V | Đá cẩm thạch | 600 |

- Giá được tính khi lát ô **mới**. Thu hồi rồi đặt lại không tốn tiền (D03.20). Đường của thời đại cũ có thể đổi sang vật liệu mới với giá bằng 50% giá ô mới.
- Kéo tay để lát: đường xem trước hiện số ô mới và tổng giá; nhả tay thì xác nhận (D03.17). Một lần kéo tối đa 64 ô.
- Ô đường không chặn công trình khi đặt bằng chế độ chỉnh sửa; công trình đặt lên đường thì đường đó tự thu hồi vào kho.
- Tìm đường: trên đường chi phí di chuyển 1,0; ngoài đường 1,6. Rồng ưu tiên đường nhưng không bắt buộc (D03.15).

---

## 4. Bố cục (D03.21–26)

| Thông số | Giá trị |
|---|---|
| Số bố cục | 5: 2 có sẵn; ô 3 mở ở nhà chính 10, ô 4 ở 18, ô 5 ở 25; tất cả miễn phí (D14.35) |
| Bố cục hoạt động | 1 |
| Thời gian chờ đổi bố cục | 24 giờ (D03.26) |
| Chỉnh bố cục không hoạt động | Không giới hạn, không thời gian chờ |
| Cất tạm | Từng công trình hoặc "Cất tất cả" trong chế độ chỉnh sửa |
| Công trình đang cất | **Vẫn sản xuất và tích đệm** như bình thường (đề xuất, để không phạt việc sắp xếp) |
| Đang xây hoặc nâng | Di chuyển được; tiến độ không đổi |
| Khi bị tấn công | Dùng snapshot bố cục hoạt động lúc trận bắt đầu (D14) |

**Kiểm tra khi lưu**: mọi công trình nằm trong vùng đã mở, không chồng footprint, mọi công trình chức năng đều được đặt. Bố cục nháp thiếu công trình thì không cho áp dụng, và hiện danh sách còn thiếu.

---

## 5. Trang trí (D03.27–29)

| Nhóm | Ví dụ | Giá ví dụ | Nguồn |
|---|---|---|---|
| Cơ bản | Hàng rào hoa, đèn lồng, ghế đá | 200–2.000 vàng | Cửa hàng, mở theo nhà chính |
| Theo thời đại | Cột đá cổ (II), đài phun nước (III) | 5.000–50.000 vàng | Mở theo nhà chính |
| Đặc biệt | Tượng rồng, cây phát sáng | 50–300 kim cương | Cửa hàng (D19) |
| Thành tựu, sự kiện | Cờ thời đại (D12.22), cổng lễ hội | Không bán | Thưởng |

Không có cap số lượng riêng (D03.29). Ngân sách hiệu năng ở §6 chỉ hiện cảnh báo, không chặn.

---

## 6. Camera và ngân sách hiệu năng

| Hạng mục | Giá trị đề xuất |
|---|---|
| Kích thước ô trong Unity | 1 m |
| Zoom | Từ nhìn toàn đảo đến khoảng 12 × 7 ô trên màn hình ngang |
| Pan | Kéo một ngón; dừng mềm ở mép vùng đã mở cộng 4 ô bãi biển |
| Vật thể tối đa khuyến nghị (công trình, trang trí, chướng ngại) | 400 ở đảo 64 × 64; khi vượt 350 thì hiện cảnh báo "Máy có thể chậm" |
| Rồng hiện 3D | Theo trần rồng (tối đa 40; IMP §6, D23.45); 8–12 con ở LOD0 |
| Mục tiêu khung hình | 30 FPS ổn định trên Android tầm thấp; 60 FPS trên máy tầm trung |
| Draw call mục tiêu | ≤ 150 ở góc nhìn toàn đảo (gộp mesh tĩnh, instancing) |

---

## 7. Dữ liệu

| Bảng | Cột chính |
|---|---|
| `island` | player_id, size (32/40/48/56/64), expansion_job (start_at, end_at), active_layout_id, layout_switched_at |
| `layout` | layout_id, player_id, slot (1–5), is_draft |
| `placement` | layout_id, object_id, object_type, x, y, rotation, stored (bool) |
| `road_tile` | layout_id, x, y, material |
| `obstacle` | player_id, obstacle_id, type, x, y, clear_job_end_at |
| `obstacle_timer` | player_id, next_spawn_at |
| `owned_decor` | player_id, decor_id, count |

Máy chủ chỉ lưu tọa độ ô; không lưu vị trí di chuyển của rồng hay thủ lĩnh (D01.48).

## 8. Lệnh máy chủ

| Lệnh | Kiểm tra | Lỗi |
|---|---|---|
| `island.expand()` | Đủ cấp nhà chính, tài nguyên, 1 thợ rảnh | `HQ_LOW`, `INSUFFICIENT`, `NO_BUILDER` |
| `obstacle.clear(id)` | Tồn tại, chưa đang dọn, đủ vàng | `NOT_FOUND`, `BUSY`, `INSUFFICIENT` |
| `road.place(tiles[])` | Trong vùng mở, không chồng công trình, đủ vàng cho ô mới | `OUT_OF_BOUNDS`, `OVERLAP` |
| `layout.save(slot, placements)` | Slot đã mở, mọi điều kiện §4 | `LAYOUT_INVALID` (kèm danh sách) |
| `layout.activate(slot)` | Đủ 24 giờ từ lần đổi trước; không trong trận | `COOLDOWN` (kèm thời gian còn) |

## 9. Trường hợp biên
1. **Chướng ngại tái sinh trong lúc người chơi đang ở chế độ chỉnh sửa**: hoãn sinh đến khi thoát chế độ chỉnh sửa.
2. **Vùng mở rộng mới có chướng ngại chồng lên đường hay trang trí đang cất**: chỉ sinh ở ô trống.
3. **Mở rộng xong khi bố cục thứ 2 đang là nháp**: nháp được dùng vùng mới.
4. **Đổi bố cục khi có công trình đang xây**: công trình đi theo, tiến độ giữ nguyên.
5. **Island Skin đổi vật liệu đường**: chỉ đổi hình ảnh, không đổi giá đã trả (D03.30).

## 10. Kiểm thử chấp nhận
- 4 lần mở rộng đúng kích thước 40/48/56/64, giữ tọa độ; không có lần thứ 5.
- Tổng ô chướng ngại không bao giờ vượt 3% (30/48/69/94/122), kể cả khi tái sinh cùng lúc với mở rộng.
- Dọn 10 chướng ngại cùng lúc không dùng thợ; phần thưởng nhận đúng một lần.
- Thu hồi 20 ô đường rồi đặt lại: không trừ vàng.
- Đổi bố cục trước 24 giờ bị từ chối, kèm thời gian còn lại.
- Công trình cất tạm vẫn tích đệm sản xuất.
- 400 vật thể và 40 rồng trên Android tầm thấp: ≥ 30 FPS.

## Consistency 1.3

Cấp nhà chính chỉ mở quyền mở rộng (`max_unlock_grid`), diện tích sử dụng lấy từ lần EXP hoàn thành đã claim. EXP_001 hoàn thành khi tạo đảo; EXP_002–005 yêu cầu job/chi phí và lần trước. Không tăng diện tích tự động khi nâng HQ. [Audit](../../GCD-1.0/CONSISTENCY-1.3.md).
