# H01 — Khung: mẫu khung, lớp và cây node

**Thuộc [bàn giao lập trình](README.md).** Tài liệu này nói **mỗi màn dựng bằng khung nào** và **cây node bên trong khung** đặt tên ra sao, để lập trình viên dựng một lần rồi dùng lại. Kích thước theo dp, khung tham chiếu 768 × 432 dp (1920 × 1080 px, 1 dp = 2,5 px). Thành phần `C-xx` theo [UX05](../UX05-Design-System.md#2-thư-viện-thành-phần); mã phần tử theo [UX08](../UX08-Element-Inventory.md).

## 1. Lớp hiển thị (thứ tự vẽ từ dưới lên)

| Lớp | Tên node gốc | Chứa | Chặn chạm lớp dưới | Back hệ thống |
|---|---|---|---|---|
| L0 | `Layer0_Scene` | Cảnh đảo 3D, camera | — | — |
| L1 | `Layer1_HUD` | HUD đảo, chế độ đặt (`placement`), lớp hướng dẫn | Chỉ vùng có nút | Hộp thoát |
| L2 | `Layer2_Panel` | Panel ngữ cảnh đáy màn (`building`, `dragon_panel`, `todo`) | Chỉ vùng panel; chạm cảnh đóng panel | Đóng panel |
| L3 | `Layer3_Screen` | Màn toàn phần (ngăn xếp, tối đa 2 màn; màn thứ 3 thay màn trên cùng, [UX01 §2.1](../UX01-Principles-IA.md#21-chuỗi-rồng--trận-nav_shallow_v1)) | Có | Pop một màn |
| L4 | `Layer4_Dialog` | Hộp thoại, toast, C-18 | Có (nền mờ 60%) | Đóng hộp (trừ C-15 đang giữ) |
| L5 | `Layer5_System` | Banner mạng, màn hệ thống | Màn hệ thống: có; banner: không | Không làm gì |

Router giữ một ngăn xếp `ScreenStack` cho L3 và một hàng đợi `DialogQueue` cho L4 (một hộp mỗi lúc; C-17 toast tối đa 2). L5 thay thế mọi thứ khi bật.

## 2. Bảy mẫu khung

Mỗi màn chọn **một** mẫu. Vùng nội dung (`Body`) là nơi gắn dữ liệu; thanh trên, tab, nút chính dùng chung.

| Mã | Tên | Bố cục (dp) | Dùng cho |
|---|---|---|---|
| **K1** | HUD đảo | Toàn màn trong suốt; góc TT avatar 64; TP 6 ô tài nguyên 112 × 40; phải giữa cột 5 nút 48; DT ô thợ 3 × 64; DP 4 nút tròn 64 + nhãn | `island` |
| **K2** | Panel đáy | Rộng 100%, cao 45% (≈ 194 dp) hoặc 140 dp (bản nhỏ); thanh đầu 56 (tên + tab ngang + ×); thân 2 cột 60/40; nút chính 64 ở DP | `building`, `dragon_panel`, `todo`, panel chướng ngại |
| **K3** | Màn danh sách + chi tiết | Thanh trên 56; tab ngang 56 (tùy chọn); trái danh sách/lưới 40–60%; phải thẻ chi tiết 224 dp (560 px); nút chính 64 ở DP | `dragon_list`, `bag`, `codex`, `mail`, `quest`, `story`, `craft`, `pve`, `build_catalog` |
| **K4** | Màn hồ sơ | Thanh trên 56; trái mô hình 3D 248 × 312; giữa cột tab dọc 132 × 56/tab; phải nội dung cuộn; nút chính 64 ở DP | `dragon_profile`, `leader_profile`, `settings` (không có mô hình) |
| **K5** | Màn thao tác | Thanh trên 56; trên ô/cây (ô ấp, cây nhánh, 5 ô đội); dưới hàng cuộn ngang ứng viên 64–72; phải khối dự báo; nút chính 64 | `hatch`, `breed`, `evolve`, `skills`, `gear_view`, `pve_prep`, `research` |
| **K6** | Hộp thoại | Giữa màn, rộng 208–256 dp, cao theo nội dung ≤ 144 dp; tiêu đề, thân, hàng nút (phụ trái 48, chính phải 64) | `confirm_cost`, `confirm_irreversible`, `reward_popup`, `exit_confirm`, `welcome_back`, `pve_result`, hộp dùng vật phẩm |
| **K7** | Màn hệ thống | Nền tối toàn màn, minh họa 48 dp, tiêu đề, thân ≤ 3 dòng, một nút 64 dưới giữa | `boot`, `force_update`, `maintenance`, `session_replaced`, `offline_full`, `playtime_limit`, `region_gate`, `vn_phone_verify`, `guardian_consent`, `leader_create` |

Riêng `battle_replay` (cảnh trận toàn màn + lớp UI mỏng) và `placement` (đè lên L1) là khung đặc biệt, mô tả ở [H05](H05-Bind-Combat-Progress.md) và [H03](H03-Bind-Island.md).

## 3. Cây node chuẩn của một màn L3

```
Screen_<screen_id>                 (root, an toàn theo safe-area, khóa ngang)
├─ TopBar                          44 dp (hàng 40 + lề 4)
│  ├─ Back            chữ ‹, chạm 48 (*.top.back) — chỉ hiện khi sâu hơn một tầng; màn mở từ đảo chỉ có ×
│  ├─ Title           20 sp        (*.top.title)
│  ├─ TopRight        chip/nút phụ (*.top.balance, lọc, Nhận tất cả…)
│  └─ Close           chữ ×, chạm 48 (*.top.close)
├─ TabBar (tùy)                    C-07, 56 dp; ngang (K3) hoặc dọc (K4)
├─ Body                            vùng gắn dữ liệu, theo mẫu K3/K4/K5
│  ├─ ListPane / Slots / Model
│  └─ DetailPane
├─ PrimaryAction                   C-01 64 dp, neo DP, cách mép 16 dp
├─ SecondaryActions                C-01b 48 dp, trái nút chính, cách 8 dp
├─ EmptyState                      C-25, ẩn khi có dữ liệu
├─ Skeleton                        C-26, hiện khi dữ liệu > 300 ms chưa về
└─ OfflineMask                     không chặn đọc; đổi nhãn nút ghi thành "Chờ mạng"
```

Quy tắc tên: node lá trùng mã UX08 (ví dụ `hatch.slot[2]` → node `Slot_2` dưới `Body/Slots`, gắn thuộc tính `ux_id = "hatch.slot[2]"` để test tự động tìm được).

## 4. Mẫu khung cho từng màn

| Màn | Mẫu | Tab | Vùng trái / trên | Vùng phải / dưới | Nút chính |
|---|---|---|---|---|---|
| `boot` | K7 | — | Logo, thanh tải | Mẹo, phiên bản | Thử lại (khi lỗi) |
| `region_gate`, `vn_phone_verify`, `guardian_consent`, `leader_create` | K7 | — | Form | — | Bắt đầu / Xác nhận |
| `tutorial` | lớp phủ trên K1 | — | Lỗ sáng + tay | Bong bóng | — |
| `island` | K1 | — | Cảnh | HUD | 4 nút tròn |
| `todo` | K2 | — | Danh sách dòng 72 | — | Nút trên từng dòng |
| `resource_ledger` | K6 nhỏ neo dưới thanh tài nguyên | — | 6 dòng | — | Tới Kho |
| `building` | K2 | Thông tin · Nâng cấp · Chuyên môn | Hình, hiệu ứng, đệm, việc | Giá, yêu cầu | Thu hoạch / Nâng cấp / Đổi chuyên môn |
| `build_catalog` | K3 (lưới 5 cột) | Sản xuất · Rồng · Kho · Trang trí · Đường | Lưới thẻ | — | — |
| `placement` | đè L1 | — | Bóng công trình | Thanh dưới | Đặt |
| `leader_profile` | K4 | Hồ sơ · Danh hiệu · Lịch sử | Chân dung | Nội dung tab | Tiến trình |
| `story` | K3 | (trong `quest`) | 5 thẻ chương | NPC + 5 dòng | Nhận trên dòng |
| `craft` | K3 | Trạm | Danh sách công thức | Thẻ công thức | Chế tạo |
| `dragon_list` | K3 (lưới) | — | Lưới thẻ rồng | (không có chi tiết; chạm mở hồ sơ) | Cho ăn tất cả |
| `dragon_panel` | K2 | — | Tên, 3 thanh sinh học, việc | Nút | Cho ăn |
| `dragon_profile` | K4 | 5 tab dọc | Mô hình | Nội dung tab | Theo tab |
| `genetics_view` | K3 không chi tiết | — | Cây phả hệ cuộn 2 chiều | — | — |
| `skills` | K5 | — | 5 ô + lưới 8 | Thẻ chi tiết | Nâng cấp |
| `gear_view` | K5 | Bộ 1–3 | 3 ô + lưới túi | So sánh | Mặc/Tháo |
| `hatch` | K5 | — | Ô ấp | Kho trứng + thẻ | Ấp |
| `hatch_reveal` | K6 toàn màn | — | Hoạt cảnh | Thẻ kết quả | Về đảo |
| `breed` | K5 | — | Bố · Mẹ | Dự báo | Bắt đầu lai |
| `evolve` | K5 | — | Cây nhánh + mô hình trước/sau | Yêu cầu, chi phí | Tiến hóa |
| `pve` | K3 (bản đồ) | Vùng | Bản đồ nút màn | Thẻ màn | Chuẩn bị |
| `pve_prep` | K5 | — | 5 ô vị trí + hàng rồng | Kẻ địch, chiến thuật | Đánh |
| `battle_replay` | đặc biệt | — | Cảnh trận | 5 thẻ rồng | Bỏ qua |
| `pve_result` | K6 | — | Tiêu đề, thưởng | — | Màn kế / Đánh lại |
| `quest` | K3 | Chính · Ngày · Tuần · Hành trình | Danh sách dòng | — | Nhận trên dòng |
| `progress` | K3 | — | Thẻ NC kế | Mở khóa | Tới Nhà chính |
| `mail` | K3 | Phần thưởng · Báo cáo · Thông báo | Danh sách thư | Nội dung thư | Nhận |
| `bag` | K3 | 7 tab dọc | Lưới ô 96 | Thẻ chi tiết | Theo loại |
| `codex` | K3 | Loài · Tiến hóa | Lưới theo họ | Thẻ chi tiết | Nhận mốc |
| `settings` | K4 không mô hình | 8 tab dọc | — | Dòng cài đặt 72 | — |
| `account_view`, `account_link`, `account_delete` | K3 / K6 | — | Thẻ trạng thái | — | Liên kết / Xóa |
| Hộp dùng chung | K6 | — | — | — | Theo hành động |
| P2–P4 | Xem [H07](H07-Bind-P2-P4.md) | | | | |

## 5. Thành phần tái sử dụng cần dựng trước

Thứ tự gợi ý (màn nào cũng cần): C-01/C-01b/C-02 nút · C-07 tab · C-09 dòng · C-08 thẻ · C-10 thanh · C-13 đếm ngược · C-14/C-15 hộp xác nhận · C-16 thẻ thiếu · C-17 toast · C-18 thưởng · C-23 bộ chọn số · C-25 trống · C-26 khung xương. Mỗi thành phần nhận **một view-model** (H02 §5) chứ không đọc kho dữ liệu trực tiếp, để test được bằng dữ liệu giả.

## 6. Điều hướng và điểm vào sâu

Router nhận chuỗi `screen_id?k=v&k2=v2` ([UX01 §3.2](../UX01-Principles-IA.md#32-điểm-vào-sâu-deep-link-nội-bộ)). Luật:
1. Đích bị cờ tắt hoặc đối tượng không còn → mở màn cha + toast lý do; không mở màn trống.
2. Đã có màn cùng `screen_id` trong ngăn xếp → pop về màn đó và áp tham số mới, không đẩy bản sao.
3. Mở màn L3 từ đảo đóng panel L2 đang mở.
4. Thông báo đẩy mang chuỗi này trong payload `deeplink`.
