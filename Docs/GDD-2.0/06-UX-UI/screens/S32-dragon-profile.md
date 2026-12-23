# S31–S33 · `dragon_panel`, `dragon_profile`, `genetics_view` (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 C2–C4](../UX08-Element-Inventory.md#c2-dragon_panel--w25). Hình: [W25](../wireframes/W25.png), [W06](../wireframes/W06.png), [W26](../wireframes/W26.png)–[W30](../wireframes/W30.png). Luật: D05, D06, D07, D09, D21.13–18, D21.23.

---

## 1. `dragon_panel` (chạm rồng trên đảo)

Panel L2 cao 194 dp. Trái: tên + cấp + chip nguyên tố. Giữa: 3 thanh sinh học (C-11) và "Đang làm: …". Phải: **Giao việc** · **Hồ sơ** (48) và nút chính **Cho ăn** (64).

| Tình huống | Nút chính | Ghi chú |
|---|---|---|
| No < 75 | Cho ăn · "🍖 78 → no 100" | Số thức ăn tính theo tuổi |
| No ≥ 75 | Bồi dưỡng · "🍖 30 → +30 XP" | Cho ăn khi đã no cho EXP, luôn thủ công (D06-Detail §2.4) |
| Đang ngủ bảo tồn (no < 10) | Cho ăn (nhấn mạnh) | Dòng "Đang ngủ để giữ sức · sức khỏe −1/giờ" |
| Mệt (năng lượng < 20) | Cho nghỉ | Nút phụ "Đánh thức" nếu năng lượng ≥ 40 (hiệu quả 100%) hoặc < 40 (hiệu quả 75%, nói rõ) |
| Đang tiến hóa | Xem tiến hóa | Cho ăn khóa: "No đóng băng khi tiến hóa" |

**Giao việc** mở lớp chọn trên đảo: các công trình có thể nhận rồng sáng lên kèm % tăng tốc theo sao năng lực (D05-Detail §5); chạm một công trình để gán. Rồng non không gán vào xây được (trừ nông trại tân thủ), tooltip nói lý do. Thao tác mới: `UI_dragon_assign_task`, `UI_dragon_rest`, `UI_dragon_wake`.

---

## 2. `dragon_profile`

### 2.1 Bố cục
**DRAGON_DISCLOSURE_V1:** mặc định hồ sơ Đơn giản: tab Tổng quan với 3 nhóm (danh tính/cấp, chăm sóc/việc, một CTA theo ngữ cảnh). Sau tutorial_done cột tab hiện ở cả hai chế độ; chế độ Chi tiết thêm chỉ số chiến đấu vào Tổng quan. Mở tab khác không đổi lựa chọn đã nhớ. Rồng bảo tồn không có cột tab. Không khóa theo HQ/ngày. Xem [đặc tả](../DRAGON-DISCLOSURE-P1.md). Các tab giữ guard hiện hành; mọi preview/confirm đầy đủ điều kiện.

Thanh trên: ← · tên rồng · số dư thức ăn · nút đổi chế độ ("Chi tiết rồng" / "Thu gọn") · ⋯ · ×. Trái (248 dp, cố định, không cuộn theo nội dung): thẻ chân dung có viền độ hiếm, ‹ › hai bên để đổi rồng, dưới là danh tính và cấp + XP. Giữa: cột tab dọc (132 dp rộng, 56 dp mỗi tab), hiện ở cả hai chế độ sau tutorial_done. Phải: nội dung tab, cuộn riêng; trong tutorial và với rồng bảo tồn thì nội dung chiếm luôn chỗ cột tab. Nút chính DP. Ô nội dung (kỹ năng, trang bị, bố mẹ) cùng một kiểu thẻ có nền và viền; ô khóa mờ đi chứ không chìm vào nền.

Menu ⋯: **Đổi tên** · **Đặt làm rồng đại diện** (chờ 24 giờ giữa hai lần đổi, D05-Detail §8) · **Tự cho ăn** (công tắc toàn đàn, dẫn tới cài đặt §2.7) · **Thả về tự nhiên**.

### 2.2 Tab Tổng quan (W06)
| Khối | Nội dung chi tiết |
|---|---|
| Danh tính | Chip nguyên tố chủ · tên loài · độ hiếm (chữ) · giai đoạn tuổi; non/thiếu niên có "Lớn lên sau 1g 12p" + nút **Tăng tốc lớn** (vật phẩm Xúc tác tăng trưởng, tối đa −50% tổng, D06-Detail §5.1) |
| Cấp | Thanh XP "1.240 / 3.100"; trần cấp hiện "Cấp tối đa hiện tại 20" khi chạm |
| Sinh học | 3 hàng C-11 có vạch ngưỡng (no 25 và 10; năng lượng 20) và chữ trạng thái: "Bình thường", "Đói — hiệu quả 50%", "Bảo tồn — đang ngủ", "Mệt — đang nghỉ" |
| Năng lực công việc | 4 hàng sao 1–5: Hỗ trợ xây · Hỗ trợ sản xuất · Sức tải · Tốc độ khai thác; chạm hàng → "+20% tốc độ xây" |
| Chỉ số chiến đấu | HP, Tấn công, Phòng thủ, Tốc độ, Chí mạng, Kháng; giữ để xem nguồn (gen, cấp, gear) |
| Việc | "Đang làm: hỗ trợ xây Nhà chính · 03:12" + **Gọi về** |

Không có dự báo tiêu hao hay tăng trưởng dài hạn (D21.15).

### 2.3 Tab Di truyền (W26)
- **Gen đã biết:** chip; gen chưa biết là "?"; giữ chip để đọc mô tả. Không bao giờ hiện gen ẩn chưa khám phá (genome chỉ ở server).
- **Bố mẹ:** hai thẻ nhỏ; bố/mẹ đã thả hiện mờ "đã thả"; rồng hoang dã ghi "Hoang dã".
- **Xem phả hệ** → `genetics_view`.
- **Nguyên tố:** chip lớn chủ và phụ (tối đa 3 tổng); bảng affinity · thành thạo · kháng mỗi nguyên tố liên quan (D21.23). Không có lịch sử nguyên tố.
- Nút chính **Lai tạo** (khóa: "Chưa trưởng thành", "Đang bận", "Sức khỏe thấp").

### 2.4 Tab Kỹ năng (W27)
5 ô đang trang bị (96 dp) với cấp; "Đã học 6/8"; nút chính **Quản lý kỹ năng** → `skills`. Chạm một ô → thẻ nổi xem nhanh kỹ năng.

### 2.5 Tab Trang bị (W28)
3 bộ (preset) dạng tab; 3 ô (Tấn công cấp 5 · Phòng thủ cấp 15 · Hỗ trợ cấp 25); tổng chỉ số từ trang bị; nút chính **Quản lý trang bị** → `gear_view`.

### 2.6 Tab Tiến hóa (W29)
Bậc hiện tại; các nhánh kế dạng thẻ (mở/khóa + điều kiện ngắn); "Lượt tiến hóa còn 4/6"; đang tiến hóa: thanh tiến độ và giờ xong; xong: nút **Nhận**. Nút chính **Tiến hóa** → `evolve` với nhánh đã chọn.

### 2.7 Hộp Tự cho ăn (toàn đàn, D06-Detail §2.4)
Công tắc Bật (mặc định) · "Cho ăn khi no dưới" (thanh 10–50, mặc định 25) · "Cho ăn đến" (50–100, mặc định 75) · "Dự trữ không đụng tới: 20% ngưỡng bảo vệ thức ăn" (chỉ đọc) · dòng "Bồi dưỡng EXP luôn thủ công". Thao tác mới: `UI_dragon_autofeed_settings`.

### 2.8 Thả về tự nhiên (D05-Detail §7)
`confirm_irreversible`:
- Tiêu đề "Thả {tên} về tự nhiên?"
- Nhận: "🍖 1.800 · ● 900" (+ "1 vật phẩm nhỏ ngẫu nhiên" nếu Rare trở lên).
- Không hoàn: kim cương, Tinh hoa Tiến hóa, sách kỹ năng đã dùng.
- Giữ: "Codex và phả hệ vẫn giữ".
- Trang bị đang mặc tự về túi.
- Xác nhận bằng **giữ nút 2 giây**. Khóa nếu rồng đang bận, đang tiến hóa, là rồng đại diện, hoặc là con cuối cùng. Thao tác mới: `UI_dragon_release`.

### 2.9 Trạng thái màn
`ready` · `busy` (thao tác ghi khóa, nút nói lý do) · `locked` (tab chưa mở: hiện ổ khóa và điều kiện) · `insufficient` · đang chờ server (nút quay).

---

## 3. `genetics_view` — phả hệ (W30)
- Cây ngang, rồng hiện tại bên trái; mỗi nút 160 × 48 dp: chip nguyên tố, tên, loài.
- Mặc định tải **2 đời** (bố mẹ, ông bà). Nút **+ Tải đời trước** cạnh nút cuối mỗi nhánh (D21.18). Tối đa giữ 5 đời trong bộ nhớ; nhánh cũ hơn thu lại.
- Rồng đã thả: mờ + "đã thả"; chạm hiện thẻ codex, không mở hồ sơ.
- Pinch zoom và kéo được; nút "Về giữa".
- Chú giải góc trái dưới.

---

## 3a. Trị thương có phí (module thí nghiệm, mặc định tắt)

Theo `treatment_rules.json` và `season_economy_actions.json` (C16_01–02), cờ `paid_treatment`. Khi cờ tắt: không có nút nào. Khi bật:

| Mục | Giá trị |
|---|---|
| Điều kiện | NC ≥ 3; rồng rảnh trên đảo, không tiến hóa, không đi xa; sức khỏe < 100; no ≥ 50 |
| Hồi tự nhiên | Giữ nguyên, **miễn phí**: 5 điểm/giờ khi no ≥ 50 |
| Mỗi lần | 1–30 điểm; chờ 4 giờ giữa hai lần; tối đa 2 lần/rồng/ngày UTC |
| Giá mỗi điểm | Vàng `ceil((2 + floor(cấp/5)) × hệ số thời đại × hệ số cỡ)`; thức ăn `ceil((1 + floor(cấp/10)) × hệ số cỡ)`; không dùng kim cương |
| Kết quả | Hồi sức khỏe sinh học ngay; không cộng EXP, năng lượng hay no; không liên quan HP trận |

Giao diện: trong tab Tổng quan, dưới thanh sức khỏe, nút phụ **Trị thương** (48) chỉ hiện khi đủ điều kiện. Hộp: C-23 số điểm (mặc định = số còn thiếu, tối đa 30), dòng "Hồi tự nhiên miễn phí: đầy sau {t}" luôn hiện **trước** giá, giá vàng + thức ăn, "Lần này {n}/2 hôm nay". **Trị thương** → `treatment.commit` (thao tác mới `UI_dragon_treat`). Không có tự động mua.

## 4. Câu chữ chính
| Khóa | Tiếng Việt |
|---|---|
| `ui.dprof.tab.overview` / `.genes` / `.skills` / `.gear` / `.evo` | Tổng quan / Di truyền / Kỹ năng / Trang bị / Tiến hóa |
| `ui.dprof.feed` | Cho ăn |
| `ui.dprof.nurture` | Bồi dưỡng |
| `ui.dprof.grow_in` | Lớn lên sau {thời gian} |
| `ui.dprof.bio.hungry` | Đói — hiệu quả 50% |
| `ui.dprof.bio.conserve` | Bảo tồn — đang ngủ |
| `ui.dprof.bio.tired` | Mệt — đang nghỉ |
| `ui.dprof.release.title` | Thả {tên} về tự nhiên? |
| `ui.dprof.release.keep` | Codex và phả hệ vẫn giữ. |
| `ui.dprof.rep.cooldown` | Đổi rồng đại diện sau {thời gian} |
| `ui.dprof.treat.free` | Hồi tự nhiên miễn phí: đầy sau {thời gian} |

## 5. Trường hợp biên
1. Rồng đổi giai đoạn tuổi khi đang mở hồ sơ: mô hình đổi cỡ với hiệu ứng 600 ms, toast "{tên} đã lớn".
2. Đổi rồng bằng ‹ › khi đang ở tab bị khóa với rồng mới: chuyển về Tổng quan.
3. Rồng vừa bị thả ở máy khác: mở hồ sơ trả `NOT_OWNED` → đóng màn, toast, danh sách làm mới.

## 6. Chấp nhận
1. Mọi lý do chặn (đói, mệt, bận, tuổi) hiện bằng chữ ngay trên nút bị khóa.
2. Không có số dự báo nào trên tab Sinh học (D21.15).
3. Thả rồng không thể xảy ra bằng một chạm nhầm (giữ 2 giây).


## SHOWCASE_V1 — Chia sẻ rồng (P1)

Menu ⋯ thêm Chia sẻ rồng khi đủ gate. Dùng preview của cá thể own (kể cả preserved), chỉ tên loài catalog/form/rarity/cấp/tuổi/nguyên tố và đột biến đã khám phá, không tên tự đặt/gen ẩn/ID/owner. Preview 720×900 → native share hoặc hủy; không kích hoạt rồng bảo tồn, không mutation, không reward. UI_dragon_profile_showcase local. [SHOWCASE_V1](../SHOWCASE-P1.md); W06 cũ cần LQA/visual update.

DRAGON_DISCLOSURE_V1: tuổi và cấp có nhãn riêng; tip tối đa 1/context, 2/phiên, có thể bỏ qua. Không auto equip; preserved read-only, Showcase không đổi whitelist. W06/W26–29 là minh họa cũ cần prototype/LQA lại.
