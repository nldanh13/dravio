# D10 — Kỹ năng rồng: đặc tả chi tiết và số liệu

**Tài liệu bổ trợ cho [D10-Skills.md](D10-Skills.md) | 2026-12-05.** Không thêm quyết định mới. Tài liệu diễn giải D10.01–50 và cải tiến sách kỹ năng (D10.23) thành số ô, giới hạn học, chi phí học, giá cố định theo cấp đích, kỹ năng mẫu 5 cấp, thời gian hồi chiêu, giới hạn chuỗi, dữ liệu và kiểm thử. Mọi con số là **baseline thử nghiệm** theo D10, D13 và D24, cân chỉnh bằng mô phỏng và playtest.

---

## 1. Ô và giới hạn (D10.01–07, D10.26–30)

| Cấp rồng | 1 | 10 | 25 | 40 |
|---|---:|---:|---:|---:|
| Số ô trang bị | 2 | 3 | 4 | 5 (trần chung) |

| Thông số | Giá trị |
|---|---|
| Kỹ năng đã học tối đa | 8 (kỹ năng bẩm sinh cũng tính) |
| Ô dùng chung | Chủ động, thụ động, kích hoạt; chiến đấu và công việc (D10.27) |
| Đòn đánh cơ bản | Không chiếm ô |
| Đổi kỹ năng | Miễn phí, tại đảo, không trong trận hay viễn chinh (D10.28) |
| Bộ kỹ năng | 1 bộ đang dùng, 2 mẫu lưu (D10.29–30) |
| Kỹ năng bẩm sinh khi nở | 1 (loài); 2 nếu có huyết thống hoặc đột biến kỹ năng (D07 chi tiết §5) |

Vì một bộ dùng cho mọi ngữ cảnh, người chơi tự quyết rồng nào chuyên chiến đấu, rồng nào chuyên công việc. Một rồng 5 ô có thể giữ 3 kỹ năng chiến đấu và 2 kỹ năng công việc.

---

## 2. Học kỹ năng (D10.06–10)

| Nguồn | Cách học | Chi phí |
|---|---|---|
| Bẩm sinh | Có từ lúc nở, Lv1 (D10.24) | |
| Cuộn kỹ năng | Dùng 1 cuộn của kỹ năng đó | Cuộn từ PvE, khám phá, sự kiện, thành tựu |
| Giảng dạy | Rồng đã có kỹ năng Lv3+ dạy rồng khác cùng họ hình thái | 300 vàng × hệ số thời đại; rồng dạy không mất gì |
| Thức tỉnh | Điều kiện riêng (ví dụ 100 trận thắng) | Miễn phí |

Học tức thời, thành công 100%, không tự trang bị (D10.08–10). Hệ số thời đại: I 1; II 2; III 4,5; IV 17; V 53.

---

## 3. Nâng cấp (D10.11–24; IMP §4)

Sách trong túi tích lũy tới giá cố định 1/2/3/5 cho Lv2/3/4/5. Thanh tiến độ hiển thị số sách đang có trên giá cấp đích. Khi đủ, xác nhận trừ sách và tăng đúng một cấp trong cùng giao dịch, thành công 100%. Retry dùng lại request_id. Thiếu sách hoặc cấp đích đã đổi thì trả lại trạng thái hiện hành. Không lưu pity kỹ năng.

### 3.3 Nguồn sách (IMP §4)
| Nguồn | Sách/tuần |
|---|---:|
| Nhiệm vụ ngày (1/ngày) | 7 |
| Rương tuần | 5 |
| PvE, khám phá (trung bình, có trần ngày) | 3 |
| **Người chơi miễn phí đều đặn** | **15** |
| Cửa hàng: tối đa 3/ngày, giá 20/40/60 kim cương | +21 |

Một kỹ năng cần tổng cộng 11 sách. Thời gian đạt đủ phụ thuộc lịch nhận thưởng.

---

## 4. Kỹ năng mẫu (5 cấp)

Mỗi cấp tăng hiệu quả khoảng 10%; Lv5 mạnh hơn Lv1 khoảng 40–45%. Không mở chức năng mới ở Lv5 (D10.22).

| Kỹ năng | Loại | Lv1 | Lv2 | Lv3 | Lv4 | Lv5 | Hồi chiêu |
|---|---|---|---|---|---|---|---|
| Hơi thở rực | Chủ động, tấn công, hình nón 3 ô | 150% tấn công | 165% | 180% | 195% | 215% | 12 → 10 giây |
| Vảy cứng | Thụ động, phòng thủ | Phòng thủ +6% | +7% | +8% | +9% | +10% | |
| Tiếng gầm | Chủ động, khống chế, vùng 2 ô | Làm chậm 30% trong 2 giây | 2,25 giây | 2,5 giây | 2,75 giây | 3 giây | 15 giây |
| Nhựa sống | Chủ động, hồi phục, 1 đồng đội máu thấp nhất | Hồi 12% máu tối đa | 13,5% | 15% | 16,5% | 18% | 20 → 16 giây |
| Phản đòn | Kích hoạt khi bị đánh | 15% phản lại 20% sát thương | 22% | 24% | 27% | 30% | Nội bộ 5 giây |
| Cần mẫn | Thụ động, công việc | Hỗ trợ sản xuất +5% | +6% | +7% | +8% | +10% | |
| Tay thợ | Thụ động, công việc | Hỗ trợ xây +5% | +6% | +7% | +8% | +10% | |
| Lưng rộng | Thụ động, công việc | Sức tải +6% | +7% | +8% | +9% | +10% | |

Kỹ năng không gắn nguyên tố (D09.40). Phần nguyên tố của sát thương do rồng tạo ra theo [D09 chi tiết §2](D09-Elements-Detail.md).

---

## 5. Kích hoạt, hồi chiêu và chuỗi (D10.31–40)

| Thông số | Giá trị |
|---|---|
| Thanh mana, năng lượng kỹ năng | Không có (D10.31) |
| Hồi chiêu chủ động | 6–30 giây theo cấu hình; giảm hồi chiêu không đưa xuống dưới 30% thời gian gốc và 1 giây (D24.32) |
| Chí mạng | Tỷ lệ tối đa 35%, hệ số tối đa ×1,75 (D24.32) |
| Khiên từ kỹ năng | Tối đa 25% máu tối đa; khống chế cứng tối đa 3 giây trong cửa sổ 10 giây (D24.35) |
| Kích hoạt điều kiện | Thời gian chờ nội bộ tối thiểu 3 giây |
| Bắt đầu tính hồi chiêu | Khi đòn kết thúc thực thi |
| Tháo kỹ năng | Không reset hồi chiêu (D10.30) |
| Chuỗi liên kết | Độ sâu tối đa 3; tối đa 32 sự kiện con mỗi tick mỗi trận, vượt thì dừng chuỗi mới (D13) |
| Đồng thời | 1 kỹ năng chủ động đang vận mỗi rồng; thụ động và hiệu ứng tồn tại chạy song song |
| Bị ngắt (Tê, D09 chi tiết §6) | Kỹ năng đang vận dừng; hồi chiêu tính 50% |

---

## 6. Ngân sách sức mạnh (D10.41–42)
Mỗi kỹ năng có điểm ngân sách cố định ở Lv1, tính khi cấu hình:
`ngân_sách ≈ hiệu_quả × số_mục_tiêu × hệ_số_khống_chế / hồi_chiêu`
Kỹ năng cùng nhóm (tấn công đơn, tấn công vùng, hồi phục…) phải nằm trong ±10% điểm của nhóm. Bảng chuẩn ở D24.

## 7. Dữ liệu
| Bảng | Cột chính |
|---|---|
| `skill_def` | skill_id, tags (json), trigger, base_cd_s, levels (json 5 cấp), budget |
| `skill_upgrade_rule` | target_level, books |
| `dragon_skill` | dragon_id, skill_id, level, learned_at, source |
| `dragon_skill_slot` | dragon_id, slot_idx, skill_id |

| `shop_daily_limit` | player_id, date, item_id, bought |

## 8. Kiểm thử chấp nhận
- Số ô đúng theo cấp: 2/3/4/5; không quá 8 kỹ năng đã học.
- Nâng Lv5: 5 sách tăng đúng một cấp, gửi lại cùng request_id không trừ lần hai.

- Mua sách thứ 4 trong ngày bị từ chối; giá 20/40/60.
- Con nở có kỹ năng bẩm sinh Lv1, không mang bảo hộ của bố mẹ.
- Đổi kỹ năng trong lúc viễn chinh bị từ chối.
- Chuỗi kích hoạt không vượt độ sâu 3 và 32 sự kiện con mỗi tick.
- Hồi chiêu sau mọi khoản giảm không dưới 30% gốc và 1 giây.
