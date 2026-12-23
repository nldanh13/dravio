# UX01 — Nguyên tắc và kiến trúc thông tin

**Thuộc [khung UX/UI](README.md).** Nguồn luật: D21.01–50, DIR.03 (phiên 5–10 phút, 2–4 lần/ngày).

---

## 1. Sáu nguyên tắc UX

Mỗi nguyên tắc có một câu kiểm tra. Khi duyệt một màn, trả lời đủ sáu câu.

| # | Nguyên tắc | Câu kiểm tra | Nguồn |
|---|---|---|---|
| N1 | **Đảo là nhà.** Mọi thứ bắt đầu và kết thúc ở cảnh đảo; panel mở lên trên đảo, không thay đảo. | Từ màn này về đảo mất mấy chạm? (≤ 2) | D21.01, D21.05 |
| N2 | **Một việc chính mỗi màn.** Mỗi panel có đúng một nút chính 64 dp; việc phụ gom vào menu. | Nút chính của màn là gì? | D21.06 |
| N3 | **Phiên ngắn có ích.** Vào game là thấy ngay việc cần làm; phiên điển hình ≤ 20 chạm. | Người chơi có biết làm gì trong 10 giây đầu không? | DIR.03, D21-Detail §6 |
| N4 | **Server là sự thật.** Không hiện thành công trước receipt; mọi thao tác ghi có trạng thái chờ và chống chạm đôi. | Khi mạng chậm 3 giây, màn trông thế nào? | D21.35–37 |
| N5 | **Giải thích, không chặn câm.** Nút bị khóa luôn nói lý do và việc hợp lệ kế tiếp. | Nút khóa này nói gì? | D21.19, `error_message_rule` |
| N6 | **Tôn trọng người chơi.** Không dark pattern, không ép quảng cáo, không đếm ngược gây áp lực, nút đóng luôn thấy. | Có gì khiến người chơi lo mất tài sản nếu thoát? | D21.32, D21.39, D20.45 |

---

## 2. Mô hình lớp hiển thị

Sáu lớp, từ dưới lên. Mỗi lớp nên là một Canvas riêng khi dựng (D21-Detail §7.4) để thay đổi ở lớp này không dựng lại lớp khác.

| Lớp | Tên | Chứa | Số lượng cùng lúc | Chặn chạm xuống dưới |
|---|---|---|---|---|
| L0 | Cảnh | Đảo 3D, rồng, công trình, bong bóng thu hoạch | 1 | Không |
| L1 | HUD | Thanh tài nguyên, avatar, 4 nút chính, thanh thợ, menu phụ | 1 | Chỉ ở vùng nút |
| L2 | Panel ngữ cảnh | Panel trượt từ dưới, cao ≤ 45% màn | 1 | Chỉ vùng panel; chạm nền đóng panel |
| L3 | Màn toàn phần | Hồ sơ rồng, Ấp, Lai, Tiến hóa, Kỹ năng, Trang bị, Túi, PvE, Nhiệm vụ, Hộp thư, Codex, Cài đặt | Ngăn xếp tối đa 2 | Có; tắt camera 3D phía sau |
| L4 | Hộp thoại | Xác nhận, xem trước giá, thẻ nhắc liên kết | 1 (không chồng modal, D21.06) | Có, có nền mờ |
| L5 | Hệ thống | Toast, banner mất mạng, màn khóa phiên, bảo trì, hết giờ chơi | Toast ≤ 2, banner 1 | Banner không chặn; màn khóa chặn tất cả |

**Luật chồng:** Mở L3 từ L2 thì đóng L2. Mở L3 từ L3 thì đẩy vào ngăn xếp; **ngăn xếp tối đa 2 màn**. Khi đã có 2 màn, màn mới **thay màn trên cùng** chứ không đẩy thêm. Vì vậy lúc nào cũng chỉ có tối đa 2 màn L3 và 1 hộp L4 chồng lên đảo, và từ bất kỳ đâu chỉ cần tối đa 2 lần Back (cộng 1 lần đóng hộp thoại nếu có) để về đảo. Nút × trên thanh trên luôn về thẳng đảo. L4 chỉ mở trên L2 hoặc L3, không mở L4 trên L4. Nếu một hộp thoại hệ thống (L5) cần hiện khi L4 đang mở, đóng L4 trước (thao tác chưa gửi coi như hủy).

---

### 2.1 Chuỗi rồng → trận (NAV_SHALLOW_V1)

Chuỗi dễ bị lạc nhất là Đảo → Hồ sơ rồng → Kỹ năng → Trang bị → Chuẩn bị trận. Luật riêng cho chuỗi này:

| Đang ở | Mở | Ngăn xếp sau khi mở | Back từ màn mới |
|---|---|---|---|
| Đảo | Hồ sơ rồng (S32) | [S32] | Về đảo |
| S32 | Kỹ năng (S34) hoặc Trang bị (S35) | [S32, S34] hoặc [S32, S35] | Về S32 |
| S34 | S35 (hoặc ngược lại) | [S32, S35]: **thay** màn trên cùng | Về S32 |
| S32, S34 hoặc S35 | Chuẩn bị trận (S41) | [S32, S41]: **thay** màn trên cùng | Về S32 |
| S41 | Hồ sơ một rồng trong đội | [S41, S32 của rồng đó] nếu mở từ màn PvE; nếu S32 đã có trong ngăn xếp thì pop về S32 đó (H01 §6 luật 2) | Về S41 |

- Thanh trên của S34, S35, S41 có breadcrumb một cấp, ví dụ "← {tên rồng}", để người chơi luôn biết Back sẽ về đâu.
- S34 và S35 có hai nút chuyển nhanh "Kỹ năng ⇄ Trang bị" ở thanh trên, đổi màn tại chỗ (thay, không đẩy).
- Khi màn bị thay, trạng thái chưa gửi (đội đang xếp, bộ lọc) được giữ trong bộ nhớ phiên để quay lại không mất.
- Chấp nhận: đo trên 5 người chơi thử, đi hết chuỗi và quay về đảo không cần quá 3 thao tác; không ai mô tả bị "lạc" ở bước nào.

## 3. Bản đồ điều hướng

~~~mermaid
flowchart LR
  BOOT[boot: Khởi động] --> LOGIN{Đã có phiên?}
  LOGIN -->|chưa| REG[region_gate: Khu vực và tuổi]
  REG --> TUT[tutorial: Hướng dẫn trên đảo]
  LOGIN -->|có| ISL
  TUT --> ISL((island: Đảo))

  ISL -->|Chạm rồng| DP[dragon_profile]
  ISL -->|Chạm công trình| BP[building: panel]
  ISL -->|Nút Việc cần làm| TODO[todo: Việc cần làm]
  ISL -->|Nút Rồng| DL[dragon_list]
  ISL -->|Nút PvE| PVE[pve: Bản đồ màn]
  ISL -->|Nút Xây| BC[build_catalog]
  ISL -->|Avatar| LP[leader_profile]
  ISL -->|Menu phụ| Q[quest] & MB[mail] & BAG[bag] & CX[codex] & ST[settings]
  ISL -->|Chạm số dư| RL[resource_ledger]

  TODO -->|dòng| DP & BP & HT[hatch] & PVE & Q
  DL --> DP
  DP --> SK[skills] & GE[genetics_view] & EV[evolve] & GV[gear_view] & BR[breed]
  BP -->|Tổ rồng| HT
  BP -->|Học viện P2| RS[research]
  BC --> PLC[placement: Chế độ đặt]
  PVE --> PREP[pve_prep] --> BTL[battle_replay] --> RES[pve_result]
  ST --> ACC[account_view] --> DEL[account_delete]
  ACC --> LNK[account_link]
  Q -->|tab Hành trình| STO[story]
  BP -->|Nhà chính, Tổ rồng| CR[craft]
  BAG -->|nguyên liệu| CR
  ISL -.->|P2: Quần đảo| WM[world_map] -.-> EXP[expedition]
  WM -.->|P3| RAID[raid] -.-> PREP
  ISL -.->|P3| DEF[defense] & AL[alliance] & MK[market]
  BR -.->|P3| BCT[breed_contract]
~~~

Nét đứt là màn phase sau (đang tắt; nút ẩn hẳn khi tắt). Đặc tả từng màn ở [screens/](screens/README.md).

### 3.1 Nút "Quay lại"
- Nút Back hệ thống Android và nút ← trên màn có cùng hành vi: đóng lớp trên cùng (L4 → L3 → L2).
- Đang ở đảo, không có panel: Back mở hộp "Thoát game?" (Thoát / Ở lại). Không thoát ngay.
- Đang trong chế độ đặt công trình: Back hủy thao tác đặt, không hỏi (thao tác chưa gửi server).
- Đang phát lại trận: Back = "Bỏ qua" (kết quả đã có ở server, không mất gì).
- Đang chờ server (nút đang quay): Back vẫn đóng màn; thao tác vẫn chạy, receipt về thì hiện toast.

### 3.2 Điểm vào sâu (deep link nội bộ)
Mọi điểm vào sâu là một chuỗi `screen_id?tham_số`, dùng chung cho "Việc cần làm", nhiệm vụ, hộp thư, thông báo đẩy:

| Chuỗi | Hành vi |
|---|---|
| `island?focus=building:<id>` | Camera bay tới công trình (≤ 400 ms, không giật, D21.07), mở panel |
| `island?focus=dragon:<id>` | Camera tới rồng, mở panel rồng |
| `dragon_profile?id=<id>&tab=<tab>` | Mở hồ sơ đúng tab |
| `hatch?slot=<n>` | Mở Ấp trứng, cuộn tới ô |
| `pve?stage=<id>` | Mở bản đồ PvE, chọn sẵn màn |
| `quest?tab=daily` | Mở Nhiệm vụ đúng tab |
| `mail?id=<id>` | Mở Hộp thư, mở thư |
| `story?chapter=<id>` | Mở Hành trình đảo đúng chương |
| `craft?recipe=<id>` | Mở Chế tạo, chọn sẵn công thức |

Nếu đích bị khóa (tính năng tắt, đối tượng không còn), mở màn cha và hiện toast lý do. Không bao giờ mở màn trống.

---

## 4. HUD đảo

Theo [D21-Interface-Detail §1.1](../03-Tech/D21-Interface-Detail.md#11-bản-đồ-hud-trên-đảo). Wireframe: [W01](wireframes/README.md).

~~~text
┌──────────────────────────────────────────────────────────────────────────────┐
│(Avt) ─ Vàng 12,4K  Thức ăn 3,2K  Gỗ 980  Đá 540  KC 85 ─ ─ Thợ ●●○ ─      ⚙ │
│Đã lưu · 23:42 (bản dev, chữ mờ)                                          🎒 │
│                                                                          ≡● │
│                       ( cảnh đảo, không che )                               │
│[Thợ 1: Nhà chính 2 · 03:12]                                                  │
│─ 📜 ✔⁵ Hành trình 2/10 ─                              (PvE)   (Rồng)   (Xây)  │
└──────────────────────────────────────────────────────────────────────────────┘
~~~

- **Vùng trên:** chỉ đọc. Avatar mở `leader_profile`; mỗi số dư chạm được mở `resource_ledger` (số chính xác, sức chứa, phần được bảo vệ).
- **Ít hộp bọc:** HUD không đóng khung từng nút. Nút phụ là chính biểu tượng (bóng đổ mềm, vùng chạm ẩn 48 dp); dải tài nguyên, viên Thợ và thẻ mục tiêu là dải mảnh 30–40 dp bán trong suốt, không viền 9 mảnh. Lề 8 dp tính từ vùng an toàn để cụm nút ép sát bốn góc.
- **Vùng trên = trạng thái:** avatar 56 dp, dải tài nguyên mảnh 30 dp sát mép trên (số 16 sp đậm), ngay sau là **Thợ ●●○** (chấm xanh = thợ rảnh, chấm mờ = ô khóa; chạm mở `build_catalog`, ô khóa báo điều kiện mở). Không dùng biểu tượng búa của nút Xây.
- **Phải trên:** bánh răng Cài đặt nhỏ sát góc; dưới nó chỉ Túi đồ và nút **≡** mở ngăn kéo Hộp thư · Codex (tầng 2; huy hiệu của hai nút cộng dồn lên ≡). Nhãn chữ chỉ hiện khi chạm giữ. Tính năng chưa mở thì **ẩn nút**, không để nút chết (D21.31).
- **Dưới trái = mục tiêu:** một thẻ duy nhất gồm Nhiệm vụ · Việc cần làm (huy hiệu số tròn) · "Hành trình n/10". Chạm chữ hành trình mở thẻ đầy đủ ngay phía trên; thẻ việc đang chạy cũng xếp phía trên. Người chơi hỏi "giờ làm gì?" chỉ nhìn một chỗ.
- **Dưới phải:** một hàng thẳng nút tròn 48 dp, nhãn 12 sp đậm có viền nâu: PvE · Rồng · **Xây** (sát góc, chỗ ngón cái phải chạm dễ nhất). Bản dev có thêm Quần đảo ở đầu hàng.
- **Bản dev:** "Đã lưu · giờ" chỉ là một dòng chữ 12 sp mờ dưới avatar, không khung.

### 4.1 "Việc cần làm" (`todo`)
Danh sách tự sinh ở client từ trạng thái đã đồng bộ, không gọi server. Thứ tự ưu tiên cố định:

| Ưu tiên | Loại dòng | Điều kiện | Nút trên dòng | Đích |
|---|---|---|---|---|
| 1 | Thu hoạch | Có công trình sản xuất đầy ≥ 50% | **Thu hoạch tất cả** (gọi `building.collect_all` ngay) | Ở lại |
| 2 | Rồng đói | Có rồng no < 25 | **Cho ăn tất cả** (gọi `dragon.feed_all`) | Ở lại |
| 3 | Nhận | Ấp xong, tiến hóa xong, nhiệm vụ nhận được | Nhận | Màn tương ứng |
| 4 | Thợ rảnh | Ô thợ rảnh và có việc nâng cấp đủ tài nguyên | Xem | `island?focus=building` |
| 5 | Ô ấp trống | Có trứng và ô ấp trống | Ấp | `hatch` |
| 6 | PvE | Còn lượt nhận thưởng hôm nay | Đánh | `pve` |
| 7 | Hộp thư | Có thư chưa nhận | Mở | `mail` |

- Tối đa 7 dòng, mỗi loại 1 dòng (gom số: "3 rồng đói").
- Chấm số trên nút = số dòng ưu tiên 1–3. Không có gì thì nút vẫn hiện, mở ra thấy "Đảo đang ổn. Quay lại sau 25 phút để thu hoạch." (thời điểm gần nhất có việc).
- Phiên 5 phút điển hình: mở game → Việc cần làm → Thu hoạch tất cả → Cho ăn tất cả → Nhận ấp → Xem thợ rảnh → nâng cấp → PvE 2 trận. Đếm chạm ở [UX04 F-03](UX04-User-Flows.md#f-03--phiên-5-phút-điển-hình).

---

## 5. Mở khóa giao diện theo tiến trình

Người mới không thấy hết. Nút và tab chỉ hiện khi tính năng mở; lần đầu hiện kèm chấm "Mới" và một câu giới thiệu (không phải hướng dẫn bắt buộc).

| Mốc | Hiện thêm | Nguồn |
|---|---|---|
| Bước tân thủ 1–10 | Chỉ HUD tài nguyên (vàng, thức ăn), không nút chính; tay chỉ hướng dẫn | D02, `tutorial_steps.json` |
| Xong tân thủ | Việc cần làm, Rồng, Xây, thanh thợ, Nhiệm vụ, Cài đặt; thẻ "Hành trình đầu tiên" | TUT_011 |
| Có trứng thứ hai | Mục Ấp trong Việc cần làm | TUT_021 |
| Nhà chính 2 | Túi, Hộp thư | [Đề xuất] |
| Nhà chính 3 | PvE, Codex, Học viện (P2 nếu bật) | TUT_026, D12.49 |
| Rồng trưởng thành thứ hai | Lai tạo trong hồ sơ rồng | D07 |
| Rồng đạt điều kiện tiến hóa | Tab Tiến hóa sáng lên | D08 |

Bảng này là đề xuất UX; mốc mở khóa thật lấy từ `feature_flags` và cấu hình tiến trình. Client đọc cờ, không tự quyết.

---

## 6. Mô hình phiên

| Thời điểm | Người chơi thấy | Mục tiêu |
|---|---|---|
| 0–3 giây | Logo, thanh tải | Khung hình đầu ≤ 3 giây |
| 3–10 giây | Đảo với trạng thái mới nhất; bong bóng thu hoạch nổi; chấm số trên "Việc cần làm" | Tương tác được ≤ 6 giây (lần sau) |
| 10 giây – 5 phút | Vòng thu hoạch, cho ăn, nâng cấp, ấp, PvE | ≤ 20 chạm |
| Rời game | Không có hộp "bạn chắc chứ?" ngoài nút Back ở đảo; việc chạy tiếp ở server | Không lo mất tài sản |
| Quay lại | Hộp "Khi bạn vắng mặt" chỉ hiện nếu vắng > 4 giờ, tóm tắt 3 dòng, một nút "Thu hoạch tất cả" | Không spam |
