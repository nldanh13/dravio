# UX09 — Các kho: tài nguyên, trứng, túi đồ, trang bị, đàn rồng

**Thuộc [khung UX/UI](README.md).** Mỗi nơi giữ tài sản của người chơi được đặc tả cùng một khuôn: **dữ liệu hiện · cách xếp và lọc · giới hạn · khi đầy · thao tác**. Luật gốc: D11 (tài nguyên), D07 và `egg_storage_rules.json` (trứng), D19 (vật phẩm), D05 và `equipment_rules.json` (trang bị).

| Kho | Ở đâu | Có giới hạn? | Khi đầy |
|---|---|---|---|
| Sáu tài nguyên | HUD + panel Kho | Không có trần cứng; có **ngưỡng bảo vệ** | Vẫn nhận hết; phần vượt ngưỡng có thể bị cướp khi PvP mở (D11.36–39) |
| Đệm công trình sản xuất | Panel công trình | Có (tối đa 24 giờ sản lượng) | Ngừng sản xuất tới khi thu hoạch |
| Kho trứng | Màn Ấp trứng | 6–26 ô | Không lai được; trứng kiếm thêm vào hộp thư chờ, không mất |
| Ô ấp | Màn Ấp trứng | 1–3 ô | Trứng chờ trong kho |
| Đàn rồng | Danh sách rồng | Theo cấp Tổ rồng | Không ấp/nhận rồng; trứng giữ nguyên |
| Túi đồ (vật phẩm xếp chồng) | Màn Túi | Không giới hạn số lượng (D19.05) | Không bao giờ đầy |
| Trang bị (từng món riêng) | Túi tab Trang bị + màn Trang bị | Giới hạn hợp lý, quá thì vào hộp thư chờ (D19.05) | Không mất món nào |
| Hộp thư | Màn Hộp thư | Thư có hạn | Thư hết hạn báo trước 3 ngày |

---

## 1. Sáu tài nguyên

### 1.1 Trên HUD (D21.02, D21.42, D11.47)
- Chỉ sáu số dư rút gọn (C-03). **Không** cảnh báo, không màu "đầy", không phần vượt, không dự báo trên HUD (D11.47).
- Chạm một số → `resource_ledger`: hộp nhỏ hiện **số chính xác** của cả sáu tài nguyên (nhóm hàng nghìn) và một dòng "Ngưỡng bảo vệ xem ở Kho" có nút **Tới Kho** (`island?focus=building:BLD_008`). Không có sản lượng/giờ hay biểu đồ.

### 1.2 Panel Kho cơ bản (BLD_008) và Kho tinh thể (BLD_011)

~~~text
┌──────────────────────────── Kho cơ bản · Cấp 10 ──────────────────── [×] ┐
│ [Thông tin] [Nâng cấp] [Chuyên môn 🔒]                                    │
│  Tài nguyên   Số dư     Ngưỡng bảo vệ   Phần vượt ngưỡng                  │
│  ● Vàng       60.000    22.343          37.657  (có thể bị cướp khi PvP)  │
│  🍖 Thức ăn    30.000    22.343           7.657                            │
│  ▮ Gỗ         18.000    22.343               0                            │
│  ◆ Đá         25.000    22.343           2.657                            │
│  Ngưỡng = 7.450 từ nhà chính + 14.893 từ kho                              │
│                                               [ Nâng cấp (64 dp) ]       │
└────────────────────────────────────────────────────────────────────────────┘
~~~

- Ví dụ số theo [D11-Detail §5.1](../01-Gameplay/D11-Economy-Detail.md#51-ví-dụ-ở-nhà-chính-10-kho-10).
- Cột "Phần vượt ngưỡng" **chỉ hiện khi PvP đã mở** (P3). Ở P1 bảng chỉ có Số dư và Ngưỡng bảo vệ, kèm câu "Tài nguyên trong ngưỡng không bao giờ bị mất".
- Kim cương không có dòng: không bị cướp (D11.39).
- Kho tinh thể: một dòng Tinh thể, cùng bố cục.
- Tab **Chuyên môn** (mở bằng nghiên cứu, D04-Detail §5): hai thẻ A "Ưu tiên" (chọn 1 tài nguyên, +20%) và B "Cân bằng" (cả 4, +8%); đổi bất cứ lúc nào, không tốn phí.
- Lịch sử kinh tế lớn (bị cướp, hoàn trả, biên nhận kim cương; 30 ngày, D11.48) ở **Hồ sơ thủ lĩnh**, không ở Kho.

### 1.3 Đệm công trình sản xuất
Panel công trình (UX03 §8): thanh đệm "180 / 240" và thời điểm đầy ("Đầy lúc 14:20"). Đầy thì bong bóng thu hoạch hiện trên công trình; thông báo đẩy theo D11.49 (gộp tối đa 1 lần/ngày khi offline).

---

## 2. Kho trứng và ô ấp

Nằm trong màn `hatch` (UX03 §15, wireframe W09).

| Mục | Giá trị | Nguồn |
|---|---|---|
| Ô kho trứng | 6 ban đầu, +1 mỗi 2 cấp Tổ rồng, tối đa 26; chuyên môn Tổ rồng +4/+8 | `egg_storage_rules.json` |
| Ô ấp | 1, thêm 2 bằng nghiên cứu, tối đa 3 | như trên |
| Hạn trứng | Không hết hạn | như trên |
| Active đầy | Vẫn ấp; claim preserved nếu không có active slot | `active_cap_full_blocks_hatch=false` |
| Owned đầy | Chặn start mới, giữ trứng; honor reserved claim | `no_hatch_when_owned_cap_full` |
| Kho trứng đầy | Không bắt đầu lai được; trứng kiếm thêm vào **hộp thư chờ** | `no_breed_when_egg_storage_full`, `overflow_earned_egg_to_pending_entitlement` |
| Đang lai | Giữ chỗ 1 ô kho trứng từ lúc bắt đầu | `reserve_egg_slot_on_breed_start` |

**Thẻ trứng** (C-08 biến thể trứng): hình trứng theo họ, nhãn loài (hoặc "?" nếu trứng lai chưa xác định), độ hiếm, thời gian ấp, nguồn (PvE, lai, nhiệm vụ). Ô giữ chỗ cho lai hiện trứng mờ "Đang lai · 3g 12p".

**Sắp xếp:** Mới nhất (mặc định), Độ hiếm, Thời gian ấp ngắn nhất. **Lọc:** họ, nguyên tố.

**Thao tác:** chọn trứng → xem trước → **Ấp**. Không có nút bán hay hủy trứng ở P1.

---

## 3. Túi đồ

Màn `bag` (UX03 §24). Tài nguyên không nằm trong túi (D19.01).

### 3.1 Tab và nhóm vật phẩm

Theo các `kind` trong `items.json` (88 vật phẩm ở GCD 1.4):

| Tab | `kind` | Ví dụ | Thao tác trên thẻ chi tiết |
|---|---|---|---|
| Tất cả | mọi loại | — | theo loại |
| Kỹ năng | `skill_scroll`, `skill_book` | Cuộn kỹ năng, Sách kỹ năng | **Dùng cho rồng** → mở `skills` với cuộn đã chọn |
| Tiến hóa | `evolution_branch_material`, `evolution_fragment`, `evolution_essence`, `evolution_reset` | Tinh chất Lửa | **Xem nơi dùng** → `evolve` của rồng phù hợp |
| Nguyên liệu | `material`, `enhance_material`, `socket_*`, `blueprint` | Đá cường hóa, Ngọc | **Xem nơi dùng** |
| Tăng tốc | `speedup`, `growth_speedup` | Tăng tốc 5 phút | **Sử dụng** (chọn việc đang chạy) |
| Trang bị | gear instance | Móng Rừng +4 | **Mặc cho rồng**, **Phân rã** |
| Khác | `cosmetic` | — | **Xem** |

### 3.2 Bố cục
- Thanh trên: tiêu đề, ô tìm tên, nút **Sắp xếp** (Loại · Mới nhất · Độ hiếm · Số lượng).
- Cột tab dọc bên trái (7 tab × 56 dp không vừa chiều cao, nên cột tab **cuộn được**; tab đang chọn luôn trong khung).
- Lưới ô 96 dp, 6–7 cột; số lượng ở góc dưới phải ("×12"); vật phẩm mới có chấm "Mới".
- Thẻ chi tiết bên phải (rộng 560 dp): tên, độ hiếm, mô tả ≤ 3 dòng, số lượng, **Nguồn kiếm** (danh sách, mỗi dòng có "Đi tới"), nút hành động.

### 3.3 Dùng vật phẩm (`item.use`, có xác nhận)
Hộp `bag_use`: bộ chọn số lượng (C-23), chọn mục tiêu nếu cần (ví dụ việc đang chạy cho tăng tốc), dòng kết quả xem trước ("Việc Nhà chính xong sớm 15 phút"), nút **Sử dụng**.

### 3.4 Trống
Mỗi tab có câu trống riêng: "Chưa có cuộn kỹ năng. Kiếm từ PvE lần đầu thắng." + nút **Tới PvE**.

---

## 4. Trang bị

- Danh sách trang bị là tab **Trang bị** trong Túi và cột phải của `gear_view` (UX03 §14, W08); cùng dữ liệu, cùng thẻ.
- **Thẻ trang bị:** biểu tượng ô (tấn công/phòng thủ/hỗ trợ), tên, độ hiếm (viền + nhãn), cấp cường hóa "+4", số ô khảm (●○), dấu "Đang mặc · Lá Xanh" nếu rồng khác đang dùng.
- **Lọc:** ô, độ hiếm, đang mặc/chưa mặc. **Sắp xếp:** sức mạnh, độ hiếm, cường hóa, mới nhất.
- **Phân rã** (`salvage`, đề xuất): hoàn 25% nguyên liệu, không hoàn vàng/kim cương; luôn có xem trước và `confirm_irreversible`. Món đang mặc không phân rã được (nút khóa có lý do).
- **Nâng độ hiếm:** chọn 3 món cùng ô cùng độ hiếm; giữ mức cường hóa cao nhất; ngọc đã khảm trả về túi; chọn rõ món đầu ra trước khi xác nhận.
- Mỗi rồng có 3 bộ (preset), 1 bộ đang dùng. Một món chỉ mặc trên một rồng; chọn món đang ở rồng khác thì hỏi "Tháo từ {rồng} và mặc?".

---

## 5. Đàn rồng

- Sức chứa "12/20" luôn hiện ở thanh trên `dragon_list` và `hatch`.
- Đầy: nút Ấp và Nhận rồng khóa với lý do; dòng "Việc cần làm" đổi thành "Đàn đã đầy · Nâng Tổ rồng".
- Thả rồng (nếu có ở P2): `confirm_irreversible`, nói rõ codex và phả hệ vẫn giữ (D20-Detail §6).

---

## 6. Hộp thư như kho chờ

Phần thưởng không vào được (kho trứng đầy, trang bị vượt giới hạn) đi vào **Hộp thư** tab Phần thưởng, không mất. Thư loại này có nhãn "Chờ chỗ trống" và nút **Nhận** khóa với lý do cho tới khi có chỗ. Thư đang chờ chỗ **không hết hạn**; hạn 30 ngày đếm từ lúc có chỗ ([S51](screens/S51-mail.md)). Thư có hạn hiện "Còn {n} ngày"; báo trước 3 ngày bằng chấm trên nút Hộp thư.


Khu bảo tồn ROSTER_V1: owned 12–1.000, active 4–40; không thêm kho vật phẩm/công trình, không phí. Tách trứng khỏi rồng đã nở. Thả tự nguyện, không dùng làm đường bắt buộc để ấp.
