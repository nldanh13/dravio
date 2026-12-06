# AN03 — State machine

**Trạng thái:** đề xuất. Máy chủ giữ trạng thái chính thức (no, năng lượng, nhiệm vụ, tuổi, tiến hóa; D06.01, D06.50). Unity dùng state machine cục bộ để chọn clip và hành vi rảnh; hai máy có thể thấy hành vi rảnh khác nhau (D06 §1).

## 1. Trên đảo
### 1.1 Đầu vào
| Nguồn | Trường | Ví dụ |
|---|---|---|
| Máy chủ | `TaskState` | rảnh, xây, sản xuất, chở hàng, thu thập, tiến hóa, trong trận |
| Máy chủ | Dải đói (`hunger_bands`) | ≥ 25 bình thường, 10–24 giảm hiệu quả, 0–9 bảo tồn |
| Máy chủ | Năng lượng | < 20 dừng việc (`energy_stop_below`) |
| Máy chủ | Pha ngày đêm (`day_night_seconds`) | Đêm ưu tiên ngủ |
| Unity | Tính cách (tĩnh, từ gen D07.18) | Hiếu động → hay chơi, đi xa; điềm tĩnh → hay nằm |
| Unity | Sự kiện người chơi | Chạm rồng, cho ăn, gọi |

### 1.2 Thứ tự ưu tiên trạng thái
Mỗi lần đánh giá (tối đa 5 lần/giây mỗi rồng, D21-Detail §7.3) chọn trạng thái cao nhất thỏa điều kiện:

| Ưu tiên | Trạng thái | Điều kiện | Clip |
|---:|---|---|---|
| 1 | `Evolving` | `TaskState` = tiến hóa | `sleep` + VFX kén sáng lặp (§3) |
| 2 | `Feeding` | Vừa có receipt cho ăn | `eat` (phát ngay khi bấm, trước receipt; AN04 §6) |
| 3 | `Exhausted` | Năng lượng < 20 hoặc đói 0–9 | `tired` (nếu không có clip mở rộng: `sleep` với nhịp 0,8×) |
| 4 | `Working` | Có nhiệm vụ | Đi tới công trình (`walk`) → `work` |
| 5 | `Sleeping` | Đêm, rảnh, năng lượng < 60 (`auto_rotation_min_energy`) | Đi tới habitat → `sleep` |
| 6 | `Autonomous` | Rảnh | Chọn ngẫu nhiên theo tính cách: đi dạo, nằm, nhìn quanh, chơi (`happy`), tương tác với rồng khác hoặc thủ lĩnh ([AN06 §4](AN06-Characters-Interactions.md)) |
| 7 | `Idle` | Mặc định | `idle` |

Trạng thái `Feeding` và phản hồi chạm là tức thời; các trạng thái khác đổi khi giá trị máy chủ đổi, không theo từng khung.

### 1.3 Thời gian chuyển (crossfade)
| Từ → tới | Crossfade (s) | Ghi chú |
|---|---:|---|
| `idle` ↔ `walk` | 0,2 | |
| bất kỳ → `eat` | 0,15 | Để phản hồi ≤ 1 khung bắt đầu |
| `idle` ↔ `sleep` | 0,5 | Thay cho clip nằm xuống riêng |
| bất kỳ → `work` | 0,25 | Chỉ khi đã đứng tại vị trí làm việc |
| bất kỳ → `tired` | 0,4 | |
| `happy` → trước đó | 0,25 | `happy` là one-shot chen vào |

### 1.4 Di chuyển
- Đường đi tính bằng code trên lưới đảo; `root` di chuyển theo đường, clip `walk` phát với tốc độ = vận tốc / (chiều dài bước × `stage_scale`). Ngoài khoảng 0,8–1,25× thì đổi vận tốc chứ không kéo giãn clip (tránh trượt chân).
- Quay đầu: xoay `root` tối đa 180°/s, không có clip quay riêng.
- Rồng con có bước ngắn hơn (scale 0,35), nên tự đi chậm hơn với cùng nhịp chân.

## 2. Trong trận phát lại
Trận đã có kết quả trước khi phát (DIR.01). State machine trận không ra quyết định, chỉ đọc nhật ký sự kiện.

```mermaid
stateDiagram-v2
  [*] --> Spawn
  Spawn --> Ready: 0,5 s xuất hiện
  Ready --> Move: sự kiện di chuyển
  Move --> Ready: tới ô đích
  Ready --> Attack: đòn thường
  Ready --> Skill: kỹ năng chủ động
  Attack --> Ready: hết clip
  Skill --> Ready: hết clip
  Ready --> Telegraph: boss vào pha
  Telegraph --> Ready: hết telegraph_seconds
  Ready --> Defeated: HP = 0
  Attack --> Defeated: HP = 0
  Skill --> Defeated: HP = 0
  Ready --> Victory: trận thắng
  Defeated --> [*]
  Victory --> [*]
```

`hit` là lớp additive ở mọi trạng thái trừ `Defeated`. Chi tiết ánh xạ tick → clip ở [AN04](AN04-Combat-VFX-UI.md).

## 3. Chuỗi đặc biệt
### 3.1 Ấp nở
| Thời điểm | Sự kiện | Hình ảnh |
|---|---|---|
| Trong lúc ấp | Đếm ngược theo giờ máy chủ | Trứng lắc nhẹ mỗi 4 s (vỏ trứng, không phải rồng) |
| Tân thủ giây 5 / 7 (D02-Detail) | Sắp nở | Trứng rung mạnh |
| Receipt `egg_hatched` | Máy chủ đã tạo rồng | Rồng sơ sinh (scale 0,35) phát `hatch` 2,0 s; vỏ vỡ ở `ev_break` 0,4; VFX + âm cue `hatch` |
| Sau `hatch` | | `happy` (nếu có) → `idle`; camera giữ tiêu điểm 1 s |

Không phát `hatch` trước khi có receipt; nếu receipt chậm > 1 s, trứng rung lặp và nút hiện vòng tiến trình (D21-Detail §5).

### 3.2 Tiến hóa
> Clip riêng và thời gian chi tiết: [AN12 §2](AN12-Life-Social-Clips.md#2-khoảnh-khắc-tiến-hóa) (`evolve_enter`, `evolve_cocoon`, `evolve_burst`, `evolve_pose`) thay `sleep`/`happy` trong bảng dưới. Trạng thái `Exhausted`, biến thể `Idle` theo tính cách: [AN12 §4–5, §9](AN12-Life-Social-Clips.md#9-thay-đổi-trong-state-machine-an03).

Khi tiến hóa, nhiệm vụ dừng và sinh học đóng băng (D08.28–29, `evolution_freeze`).

| Pha | Hình ảnh | Thời lượng |
|---|---|---|
| Bắt đầu | Cue `evolution_start`; rồng về `sleep`, kén ánh sáng màu nguyên tố bao quanh | 1 s rồi lặp kén |
| Đang tiến hóa | Kén lặp (shader, không particle), rồng thở chậm | Suốt thời gian chờ |
| Thành công | Cue `evolution_success`: kén co lại, **trắng sáng 0,1 s ở mốc 0,5 s, đổi mô-đun mesh/texture đúng khung này**, kén tan; rồng `happy` | 1 s + 1,5 s |
| Thất bại | Cue `evolution_fail`: kén tan, rồng về `idle`, không đổi hình | 1 s |

Kích thước và khung xương giữ nguyên (D08.13), nên đổi mô-đun không cần đổi rig hay clip.

### 3.3 Lớn lên
Đổi giai đoạn tuổi (`stage_transition_requires_server_tick`) phát VFX nhỏ 1 s, tween scale `root` và offset đầu/chân (AN01 §4) trong 0,6 s.

## 4. Lớp procedural (chỉ ≤ 10 rồng gần camera, hạng máy trung/cao)
| Lớp | Cách làm | Chi phí |
|---|---|---|
| Nhìn | Xoay `head`/`neck_02` hướng tới camera, rồng khác hoặc điểm chạm; giới hạn 40° | LateUpdate, 2 xương |
| Chớp mắt | Đổi UV/texture mắt mỗi 3–6 s ngẫu nhiên | Không xương |
| Thở theo tuổi | Đã có trong `idle`; nhịp chỉnh bằng tốc độ phát | Không thêm |
| Ngáp, gãi, rũ người | Chèn `happy`/clip lõi ở tốc độ khác, hoặc 1–2 xương xoay theo đường cong | Hiếm, theo tính cách |

Ở máy thấp tắt lớp nhìn và chớp mắt cho rồng ngoài 10 con gần nhất.

## 5. Gợi ý triển khai Unity
- Một `AnimatorController` cho mỗi rig, dùng `AnimatorOverrideController` khi loài cần biến thể clip; không tạo controller cho từng loài.
- Tham số tối thiểu: `State` (int), `Speed` (float), trigger `Attack`, `Skill`, `Hit`, `Eat`. Layer 0 là trạng thái, layer 1 additive cho `hit`.
- Mọi Animator chạy bình thường để Unity tự chia đa luồng; ngoài khung nhìn: `cullingMode = CullCompletely` (AN09 AN-D04). Chỉ khi đo ở A0 thấy CPU animation > 5 ms mới bật giảm tần số rồng xa: tắt `Animator.enabled`, gọi `Animator.Update(dt)` thủ công ở 15/10 Hz, chia lượt qua các khung.
- Gọi tham số Animator bằng hash (`Animator.StringToHash`), không bằng chuỗi; layer `hit` về trọng số 0 khi không dùng để Unity bỏ qua.
- UI không dùng Animator (D21-Detail §7.4); chuyển động UI theo token của UX05.
