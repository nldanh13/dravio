# AN02 — Bộ clip

**Trạng thái:** đề xuất. 10 clip lõi theo ART_BIBLE §6 và `art_assets.json`; 3 clip mở rộng làm trong P1 (AN.Q2 đã chốt). Mọi clip **tại chỗ** (in-place, không root motion): code di chuyển `root`, clip chỉ lo dáng. Mọi mốc thời gian là bội số 0,1 giây để trùng bước 10 Hz của trận (D13.48), trừ marker bước chân. Keyframe chi tiết: [AN07](AN07-Dragon-Keyframes.md) (rồng), [AN08](AN08-Human-Enemy-Keyframes.md) (người, quái, boss).

## 1. Clip lõi của rồng (mỗi rig một bộ, dùng chung cả họ)
| Clip | Lặp | Dài (s) | Marker sự kiện | Mô tả chuyển động | Ràng buộc từ GDD |
|---|---|---:|---|---|---|
| `idle` | Có | 3,0 | — | Thở (ngực phồng 2%), đuôi đung đưa, đầu nhìn quanh nhẹ | Dùng cả trên đảo và chờ trong trận |
| `walk` | Có | 0,6–1,2 (1 chu kỳ, theo họ) | `ev_foot_l`, `ev_foot_r` | Dáng đi theo họ (§3), không trượt chân | Tốc độ phát = tốc độ di chuyển / bước chuẩn, kẹp 0,8–1,25× |
| `sleep` | Có | 4,0 | — | Nằm cuộn, thở chậm | Vào/ra bằng crossfade 0,5 s từ `idle` |
| `eat` | Không (lặp được) | 0,8 | `ev_bite` 0,3 | Cúi, đớp, nhai | Phản hồi cho ăn ≤ 800 ms (UX06) |
| `work` | Có | 2,0 | `ev_work` 0,6 và 1,6 | Động tác dùng sức chung (đẩy, đập, kéo); loại việc phân biệt bằng prop/VFX | Một clip cho build/production/cargo/gather |
| `attack` | Không | 1,0 | `ev_contact` 0,5 | Chuẩn bị 0–0,4 → ra đòn 0,4–0,5 → hồi 0,5–1,0 rồi về `idle` | Windup 0,4 + commit 0,1 (`basic_attacks.json`) |
| `skill` | Không | 1,0 | `ev_cast` 0,0, `ev_release` 0,6 | Tụ lực 0–0,5 (mở miệng/bung cánh) → phóng 0,5–0,6 → hồi 0,6–1,0 | Windup 0,5 + commit 0,1 + recovery 0,4 (`skills.json`, 39 kỹ năng chủ động) |
| `hit` | Không, **additive** | 0,3 | — | Giật lùi thân trên, nhắm mắt | Cộng lên clip đang chạy, không cắt `attack` |
| `defeat` | Không, giữ khung cuối | 1,2 | `ev_down` 0,8 | Lảo đảo rồi nằm gục, kiệt sức | Rồng không chết (D06); không máu, không gãy |
| `hatch` | Không | 2,0 | `ev_break` 0,4, `ev_reveal` 1,0 | Vỏ nứt, rồng con chui ra, lắc đầu, ngẩng lên | Khớp cue `hatch` 2 s (`audio_vfx.json` AV_001) |

## 2. Clip mở rộng (AN.Q2 đã chốt: làm trong P1)
| Clip | Lặp | Dài (s) | Khi nào phát | Lý do |
|---|---|---:|---|---|
| `happy` | Không | 1,5 | Vừa ăn no, vừa nở, chơi với rồng khác | Tâm trạng chỉ là hình ảnh (D06 §3), cần một clip để thể hiện |
| `tired` | Có | 3,0 | Năng lượng < 20 hoặc đói 0–9 (bảo tồn) | Cho người chơi thấy vì sao rồng ngừng làm (D06.06, `energy_stop_below`) |
| `victory` | Không | 1,5 | Rồng còn đứng khi trận kết thúc thắng | Kết thúc trận rõ ràng |

Ngoài 13 clip, các biến thể "sống" khác (ngáp, gãi, nhìn quanh, đi cùng bạn) làm bằng **lớp procedural** (AN03 §4), không thêm clip.

## 3. Khác biệt theo họ (tham số cho script sinh clip)
| Rig | Dáng `walk` | Chu kỳ walk (s) | `attack` (ATK_00x) | `skill` | Trọng lượng |
|---|---|---:|---|---|---|
| QWL | 4 nhịp, chân lệch pha 0 / 0,5 / 0,25 / 0,75, thân nảy nhẹ | 0,8 | Cắn: chồm đầu, hàm khép ở 0,5 | Ngẩng đầu, sừng lá phát sáng, phóng từ `sk_mouth` | Nhẹ: ít khung lắng |
| QWG | Như QWL, cánh gập, nhún vai | 1,0 | Vồ: bung cánh 0–0,4, lao tới | Bung cánh rộng, đập một nhịp ở 0,6 | Vừa |
| HQD | 4 nhịp chậm, hạ trọng tâm khi đặt chân, rung nhẹ ở `ev_foot` | 1,2 | Húc: lùi người 0–0,4, húc đầu | Dậm hai chân trước ở 0,6 | Nặng: 2–3 khung lắng sau mỗi va chạm |
| SRP | Sóng sin chạy dọc 14 đốt, lệch pha 1/14 chu kỳ mỗi đốt | 1,2 | Quật đuôi (tầm 2 ô): cuộn người 0–0,4, quật | Dựng thân chữ S, mào xòe | Uyển chuyển, không dừng gắt |
| FBP | 2 nhịp, đầu gật theo bước | 0,6 | Mổ: rụt cổ 0–0,4, mổ nhanh | Xòe cánh nhỏ và mào | Nhẹ, nhanh |
| AQD | Vây chèo đối pha, đuôi lắc ngang | 1,0 | Quất vây: xoay người, vây quét ngang | Ngẩng đầu, đuôi chèo hất lên | Mềm, có quán tính đuôi |

## 4. Clip của địch
Địch không ngủ, ăn, làm việc hay nở. Mỗi rig địch có bộ chiến đấu: `idle`, `walk`, `attack`, `skill`, `hit`, `defeat`. Boss thêm `telegraph` (lặp 0,5 s, tư thế gồng/tụ lực) phát suốt thời gian `telegraph_seconds` của pha (1,5–2,0 s, `boss_profiles.json`). Địch dùng rig rồng (QWL, QWG, HQD, SRP, FBP, AQD) dùng chung clip chiến đấu của rig đó. Ánh xạ từng địch: `animation_specs.json` → `enemy_rig_map`.

## 5. Prop và vật thể có animation
| Vật thể | Cách làm | Ghi chú |
|---|---|---|
| Vỏ trứng | Mesh 3 mảnh, animation rung (giây 5 trong tân thủ, D02-Detail bước 5) và vỡ (`ev_break`) | Khớp `hatch` của rồng |
| Prop công việc | Rổ, khúc gỗ, khối đá gắn `sk_mouth` hoặc lưng | Phân biệt cargo/gather/build mà không cần clip riêng |
| Công trình | Không rig: tween scale/đổ bóng khi xây, giàn giáo hiện 300 ms (UX06 ≤ 500 ms), cờ/cối xay quay bằng shader | Không dùng Animator cho công trình |
| Cây, nước, sóng | Shader đỉnh (vertex shader), không xương | Rẻ trên máy yếu |

## 6. Ước tính số lượng
| Hạng mục | Số clip |
|---|---:|
| 6 rig rồng × 13 clip | 78 |
| 3 rig địch × 6 clip | 18 |
| Boss `telegraph` (theo rig của 5 boss) | ≤ 5 |
| Vỏ trứng | 2 |
| Thủ lĩnh, thợ xây, NPC (rig `HUM`, [AN06](AN06-Characters-Interactions.md)) | 16 |
| **Tổng** | **≈ 119** |

Ước dung lượng sau nén: khoảng 119 clip × trung bình 1,6 s × ~25 KB/s ≈ 4–5 MB, dưới mục tiêu 8 MB của AN05 và rất xa trần 40 MB của D21.
