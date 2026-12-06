# S40 · `pve` — Bản đồ màn (đặc tả sâu)

**Thuộc [khung UX/UI](../README.md).** Phần tử: [UX08 D1](../UX08-Element-Inventory.md#d1-pve--w12). Hình: [W12](../wireframes/W12.png). Luật: [D13-Combat-Detail](../../01-Gameplay/D13-Combat-Detail.md), `pve_stages.json` (20 màn PVE_001–020), D21.27.

## 1. Mục đích và đường vào
Chọn màn PvE và vào chuẩn bị. Vào từ nút PvE ở HUD (S20), dòng Việc cần làm "Màn kế tiếp", nhiệm vụ "Đi tới", nguồn vật phẩm ("Kiếm ở màn 7"). Điểm vào sâu `pve?stage=PVE_007` cuộn tới và chọn sẵn màn đó.

## 2. Dữ liệu dùng từ `pve_stages.json`
| Trường | Hiện thành |
|---|---|
| `name_vi`, `description_vi` | Tiêu đề và một câu mô tả |
| `unlock_hq`, `previous_stage_id`, `unlock_requirements` | Khóa: "Nhà chính {n}" hoặc "Thắng màn {m} trước"; tuổi tối thiểu, sức khỏe ≥ 40 hiện ở pve_prep |
| `enemy_lineup` | Chip kẻ địch: biểu tượng + nguyên tố (chữ) + cấp |
| `recommended_dragon_level`, `recommended_team_size`, `recommended_roles` | "Gợi ý: cấp 21 · 2 rồng · vai trò bất kỳ" + chữ nhỏ "gợi ý, không bắt buộc" |
| `first_win` | Thưởng lần đầu (vàng, thức ăn, vật phẩm, **trứng** {loài}, XP mỗi rồng); đã nhận thì gạch và ✓ |
| `repeat_win`, `repeat_reward_cap_account_per_day` = 3, phạm vi `account_all_pve_stages` | "Thưởng lặp · còn {n}/3 hôm nay (chung mọi màn)" |
| `win_condition`, `timeout_seconds` = 180 | "Hạ hết kẻ địch trong 3 phút" |
| `on_defeat` | Dòng cố định "Thua không mất rồng hay tài nguyên" |
| `boss_phase_config` | Chip "Trùm · {n} giai đoạn" |

## 3. Bố cục
Thanh trên: ← · "PvE" · tab vùng (C-07) · ×. Trái 62%: bản đồ cuộn ngang, nút màn tròn 64 dp nối đường chấm, nhãn số dưới nút. Phải ≈ 280 dp: thẻ màn chọn. DP: **Chuẩn bị** (64) + phía trên là **Đánh nhanh với đội cũ** (48, chỉ khi màn đã từng đánh).

## 4. Trạng thái nút màn
| Trạng thái | Hình | Ghi chú |
|---|---|---|
| Đã thắng | Nút đầy + ✓ | Có thể còn thưởng lặp |
| Kế tiếp | Viền vàng + nháy nhẹ 1,2 giây | Tự chọn khi mở màn |
| Khóa | Xám + 🔒 + "NC {n}" | Chạm → thẻ hiện điều kiện, nút khóa |
| Trùm | Viền đỏ + biểu tượng sừng (không chỉ màu) | |
| Sắp mở (P2) | Mờ, không chạm | Màn của phase sau |

## 5. Luồng
1. Mở màn → cuộn tới màn kế tiếp, thẻ phải hiện màn đó (0 chạm).
2. **Chuẩn bị** → S41 với đội lần trước nạp sẵn.
3. **Đánh nhanh** → `UI_pve_resolve` với đội cũ → S42. Nếu đội cũ không còn hợp lệ (rồng bận/đói): nút đổi thành "Đội cũ thiếu {n} rồng" và mở S41.
4. Hết thưởng lặp: vẫn đánh được; thẻ ghi "Hết thưởng lặp hôm nay · vẫn nhận XP?" theo `repeat_win` (nếu dữ liệu không cho XP thì ghi "Không có thưởng").

## 6. Câu chữ
`ui.pve.suggest` "Gợi ý: cấp {lv} · {n} rồng · {roles}" · `ui.pve.not_required` "gợi ý, không bắt buộc" · `ui.pve.repeat_left` "Thưởng lặp còn {n}/3 hôm nay (chung mọi màn)" · `ui.pve.no_loss` "Thua không mất rồng hay tài nguyên" · `ui.pve.locked_hq` "Cần Nhà chính {n}" · `ui.pve.locked_prev` "Thắng màn {m} trước".

## 7. Chấp nhận
1. Đánh lại màn vừa đánh từ đảo ≤ 3 chạm (PvE → Đánh nhanh → kết quả).
2. Lượt thưởng lặp hiện là chung cho mọi màn, không phải theo từng màn.
3. Mọi màn khóa nói rõ điều kiện mở.
