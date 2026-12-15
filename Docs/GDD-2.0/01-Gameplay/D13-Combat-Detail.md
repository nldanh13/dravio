# D13 chi tiết — Engine trận một lần gọi

**Trạng thái:** đặc tả triển khai. Các luật engine ghi ENGINE_V1 (thứ tự cùng bước, di chuyển, khiên, khống chế, phản ứng, pipeline chỉ số, codec) đã được chủ dự án duyệt ngày 2026-12-15. Cụ thể hóa D13, DIR.01 và dữ liệu `combat_rules.json`, `basic_attacks.json`, `skills.json`, `skill_effect_specs.json`, `statuses.json`, `element_rules.json`, `enemies.json`, `pve_stages.json`. Khi tài liệu này khác dữ liệu JSON đã duyệt, JSON và D13 thắng; mục nào ghi **[Đề xuất]** là con số hoặc quy tắc mới chưa có trong dữ liệu.

## 1. Phạm vi
- Dùng cho PvE bản đầu (20 màn, Tháp Thử thách khi bật) và sau này cho PvP/boss (D13.01).
- Chạy trọn trận trong một lần gọi `battle.resolve` bình thường trên Edge Function; prepare RPC commit, mô phỏng thuần không DB, finalize RPC commit rồi trả kết quả/replay. [BATTLE_TX_V1](../03-Tech/D23-Battle-Transaction-Contract.md) áp dụng cả pending, lease, fence và recovery.
- Không có lệnh trong trận (`allow_manual_commands: false`).

## 2. Hằng số
| Khóa | Giá trị | Nguồn |
|---|---|---|
| Bước mô phỏng | 10 bước/giây (`tick_hz`) | combat_rules |
| Thời lượng tối đa | 180 giây = 1.800 bước | combat_rules |
| Đội tối đa | 5 | combat_rules |
| Nhật ký tối đa | 65.536 byte | combat_rules |
| CPU mục tiêu | < 500 ms mỗi trận | combat_rules |
| Lượng tử hóa thời gian | `ceil(giây × 10)` bước | combat_rules |
| Chiều sâu chuỗi phản ứng | 3; tối đa 32 sự kiện con mỗi bước | combat_rules, D13.28 |
| Chí mạng | tỷ lệ tối đa 35%, hệ số tối đa 1,75 | combat_rules |
| Khiên | tối đa 25% HP tối đa | combat_rules |
| Khống chế cứng | tối đa 3 giây trong mỗi cửa sổ 10 giây | combat_rules |
| Kháng / xuyên nguyên tố | trần 60% / 20% | combat_rules, element_rules |
| Tốc độ di chuyển | `speed / 10` ô mỗi giây = `speed × 10` milli-ô mỗi bước (ví dụ speed 11 → 110 milli-ô/bước) | ENGINE_V1 §2 |
| Chí mạng mặc định | 5% tỷ lệ, hệ số 1,5 cho mọi loài | ENGINE_V1 §5 |

## 3. Số học xác định
Cùng đầu vào và cùng engine/config version phải ra cùng kết quả trên mọi máy chủ (D13.50).
- **Không dùng số thực trong logic.** Mọi giá trị dùng số nguyên cố định ×1000 (milli): HP, sát thương, vị trí (milli-ô), hệ số. Làm tròn: nửa lên, chỉ ở các điểm ghi trong §6.
- **RNG (`seed_v1`):** `xoshiro128**` khởi tạo từ `HMAC-SHA256(server_secret, battle_id)` lấy 128 bit đầu. Retry dùng lại cùng seed. Seed không gửi về client và không ghi log (D23.09). Mỗi lần rút ghi thứ tự rút cố định theo §5, không rút "thừa" khi không cần.
- **Thứ tự duyệt thực thể:** bên công trước, rồi bên thủ; trong một bên theo `position` rồi `entity_id`.
- Đóng gói engine thành một mô-đun thuần (không I/O, không đồng hồ, không `Math.random`) có `engine_version`; ghi `engine_version` và `config_version` vào kết quả trận.

## 4. Đầu vào
```
BattleInput {
  battle_id, request_id, engine_version, config_version,
  mode: "pve" | "tower" | "pvp" | "boss",
  encounter_id,                     // PVE_xxx hoặc tầng tháp
  team: [ DragonSnapshot × 1..5 ],  // máy chủ tạo từ DB, client chỉ gửi dragon_id
  tactics: [ { dragon_id, target_priority, skill_order[] } × n ],
  enemies: [ EnemySnapshot ]        // từ encounter + cấp
}
DragonSnapshot {
  entity_id, position(0..4), level, rarity, age_stage,
  stats { hp, atk, def, speed },    // đã gồm cấp, độ hiếm, gen, gear, công nghệ (không đếm trùng, D20.27)
  elements { primary, secondary[0..2], affinity, mastery_level },
  basic_attack_id, skills_equipped[], skill_levels{}, statuses_immune[]
}
```
Client chỉ gửi `dragon_id`, `position`, `tactics`, `encounter_id`, `request_id`. Mọi chỉ số do máy chủ đọc và khóa (D13.08).

**Kiểm tra trước khi tính (từ chối kèm mã lỗi, không tiêu lượt):** rồng thuộc người chơi, không bận nhiệm vụ khác, đủ tuổi và sức khỏe theo `unlock_requirements` của màn, chiến thuật hợp lệ (D13.18), màn đã mở, còn lượt nếu là tháp.

## 5. Vòng lặp một bước
Mỗi bước `t` (0 → 1.799):
1. **Hết hiệu ứng:** gỡ trạng thái và khiên hết hạn ở bước `t`.
2. **Sát thương theo thời gian:** áp Bỏng (STS_001) cho mọi thực thể theo thứ tự duyệt.
3. **Chọn mục tiêu:** thực thể không bị khống chế và không đang thi triển chọn lại mục tiêu nếu mục tiêu cũ đã gục hoặc ra ngoài tầm theo chiến thuật (§7).
4. **Quyết định hành động:** theo `skill_order` của chiến thuật: kỹ năng đầu tiên hết hồi chiêu và có mục tiêu hợp lệ trong tầm thì bắt đầu thi triển; nếu không thì đòn thường nếu tới nhịp; nếu không trong tầm thì di chuyển.
5. **Di chuyển:** tiến về mục tiêu theo đường thẳng trên lưới chiến trường (§8).
6. **Commit:** hành động nào tới mốc `commit` ở bước này thì tính hiệu ứng (§6). Rút RNG theo thứ tự: trúng/trượt (nếu bị Chói) → chí mạng → kích hoạt trạng thái nguyên tố.
7. **Phản ứng nguyên tố:** xử lý hàng đợi phản ứng, tối đa chiều sâu 3 và 32 sự kiện con; vượt thì bỏ phần còn lại và ghi `chain_truncated`.
8. **Gục:** thực thể HP ≤ 0 bị loại (D13.10), hủy thi triển đang dở.
9. **Kết thúc:** kiểm tra điều kiện thắng (§9).

**Quy tắc cùng bước (ENGINE_V1 §1):** mọi commit trong bước `t` tính trên trạng thái khống chế, khiên và HP chụp ở đầu pha 6. Trạng thái, khống chế và khiên do commit sinh ra được xếp hàng và áp sau khi mọi commit của bước đã tính, nên khống chế tới cùng bước với một commit chỉ có hiệu lực từ bước `t+1`. Sát thương trong pha 6 vẫn cộng dồn theo thứ tự duyệt, nhưng gục chỉ xét ở pha 8, đồng thời cho mọi thực thể. Kết quả không phụ thuộc thứ tự duyệt.

## 6. Công thức sát thương
Với đòn có hệ số `coef` (đòn thường lấy `damage_coefficient`, kỹ năng lấy `values_by_level[level-1]`):

1. Gốc: `base = max(1, round(ATK × coef × 100 / (100 + DEF)))` (combat_rules).
2. Tách phần: `neutral = base × 0,6`, `elemental = base × 0,4` (element_rules). Rồng không có nguyên tố nào áp dụng thì toàn bộ là trung tính.
3. Phần nguyên tố:
   - Nguyên tố của đòn: chủ đạo chiếm tối thiểu 50% phần nguyên tố; tối đa 1 nguyên tố phụ hoạt động mỗi đòn (element_rules).
   - `elemental × matchup[nguyên tố đòn][nguyên tố chủ đạo mục tiêu]` (elements.json: 0,8 / 1 / 1,2).
   - `× (1 + mastery_bonus%)` theo cấp thành thạo (0–20%).
   - `× (1 − max(0, kháng − xuyên))`; kháng 15% nếu trùng chủ đạo mục tiêu, 10% nếu trùng phụ; kháng tối đa 60%, xuyên tối đa 20%.
   - `× (1 + đồng đội cùng nguyên tố%)`: 2 rồng 3%, 3 rồng 5%, 4–5 rồng 6% (element_rules `team_synergy_pct`).
   - Nhân hệ số phản ứng nếu có (§10).
4. Tổng: `dmg = neutral + elemental`.
5. Chí mạng: tỷ lệ từ chỉ số (trần 35%), hệ số (trần 1,75). Áp sau bước 4.
6. Trạng thái của người đánh và mục tiêu: Suy yếu (−10% ATK), Chói (+15 điểm % trượt).
7. Khiên hấp thụ trước, phần còn lại trừ HP. Làm tròn nửa lên một lần ở cuối mỗi đòn, tối thiểu 1 nếu trúng.

**Khiên (ENGINE_V1 §3):** mỗi thực thể có một khiên. Khiên mới đặt lượng = `min(25% HP tối đa, max(lượng còn lại, lượng mới))` và hạn = hạn của khiên mới, không cộng dồn. Lượng khiên làm tròn xuống về HP nguyên khi áp. Khiên hết hạn ở bước `t` bị gỡ ở pha 1 nên không đỡ đòn của bước `t`.

**Pipeline chỉ số (ENGINE_V1 §5):** gốc theo loài và cấp → độ hiếm → gen → tuổi → trang bị → công nghệ (P2, bằng 0). Cộng phần trăm trong cùng nhóm, nhân giữa các nhóm, không đếm trùng (D20.27). Sức khỏe không đổi chỉ số. Hai nguyên tố phụ ngang ái lực thì chọn id nhỏ hơn.

Hồi máu dùng `max_hp_percent` hoặc `atk_multiplier` theo `skill_effect_specs`, không vượt HP tối đa, không hồi sinh (D13.24).

## 7. Chọn mục tiêu theo chiến thuật
| `target_priority` | Quy tắc | Phá hòa |
|---|---|---|
| `nearest` | Khoảng cách Chebyshev nhỏ nhất | `position` rồi `entity_id` |
| `lowest_hp` | HP hiện tại thấp nhất theo tỷ lệ % | Gần nhất, rồi như trên |
| `strongest` | ATK hiện tại cao nhất | Gần nhất, rồi như trên |
| `protect_ally` | Kẻ địch đang nhắm đồng đội có HP % thấp nhất; nếu không có thì `nearest` | Như trên |

Kỹ năng có `target_selection` riêng (`self`, `lowest_hp_ally`, `radius_2_tiles`, `cone_3_tiles`, `attacker`, `enemy_priority`) thì dùng quy tắc của kỹ năng; `enemy_priority` dùng ưu tiên chiến thuật. Không có mục tiêu hợp lệ: `do_not_cast` (không tiêu hồi chiêu).

Địch dùng `ai_target` và `target_tie_break` của `enemies.json`.

## 8. Chiến trường và di chuyển
- Lưới `width_tiles × height_tiles` của màn (mặc định 12×8), vị trí xuất phát `player_positions` và `enemy_positions`, chướng ngại `obstacles`.
- Di chuyển đường thẳng về phía mục tiêu; nếu ô kế bị chướng ngại hoặc thực thể khác chiếm, thử theo thứ tự +45°, −45°, +90°, −90°; vẫn kẹt thì đứng yên bước đó. Đi chéo qua góc chỉ hợp lệ khi cả hai ô kề cạnh trống. Không dùng A* trong bản đầu vì chiến trường nhỏ và ít chướng ngại.
- Cập nhật chiếm ô tuần tự theo thứ tự duyệt §3: thực thể đi sau thấy ô thực thể đi trước vừa chiếm (ENGINE_V1 §2).
- Va chạm nhẹ: hai thực thể không đứng chung một ô ở cuối bước (D13.15).
- Rồng bay và bơi dùng cùng quy tắc trên chiến trường PvE bản đầu; khác biệt theo hình thái để P2 (D13.16).
- Tầm tính bằng khoảng cách Chebyshev theo milli-ô.

## 9. Kết thúc trận
| Chế độ | Thắng | Thua |
|---|---|---|
| PvE (`all_enemies_defeated`) | Mọi địch gục | Toàn đội gục, hoặc hết 180 giây |
| Boss | Boss gục (theo `boss_phase_config`) | Như trên |
| Tháp | Như PvE | Như PvE; không thưởng nếu hết lượt có thưởng trong ngày |
| PvP (P3) | Hạ nhà chính hoặc ≥ 60% điểm mục tiêu chức năng trong 180 giây (D13.33) | Ngược lại |

Hai phe cùng hết thực thể trong một bước tính là thua cho người chơi (không thưởng, không mất gì).

Chỉ finalize transaction B ghi kết quả cùng thưởng, mở đúng reservation, ledger/outbox và terminal receipt; không giữ transaction A khi mô phỏng. Lỗi hạ tầng terminal abort không tính thua; retry dùng snapshot/seed/version cũ. Thua không mất rồng, không mất trang bị.

## 10. Trạng thái và phản ứng
- 9 trạng thái nguyên tố trong `statuses.json`, quy tắc `refresh_no_magnitude_stack`: áp lại thì làm mới thời gian, không cộng độ lớn.
- Kích hoạt: mỗi đòn có phần nguyên tố rút RNG theo `proc_percent` của trạng thái gắn với nguyên tố đó.
- Khống chế cứng (Trói, Đóng băng từ REA_002): cộng dồn tối đa 3 giây trong cửa sổ 10 giây; vượt thì phần thừa bị cắt và mục tiêu miễn khống chế tới hết cửa sổ (D13.26). Cửa sổ mở tại bước khống chế cứng đầu tiên trúng mục tiêu; cửa sổ mới chỉ mở sau khi cửa sổ cũ hết. Trói và Đóng băng trùng nhau tính hợp thời gian, khoảng trùng chỉ đếm một lần (ENGINE_V1 §4).
- 6 phản ứng `REA_001`–`REA_006` (element_rules): kiểm tra khi đòn nguyên tố trúng mục tiêu đang mang trạng thái tương ứng; phản ứng có `consume_status` thì gỡ trạng thái. Nhiều phản ứng cùng khớp một đòn thì chỉ phản ứng có `reaction_id` nhỏ nhất kích hoạt. Phản ứng sinh ra không kích hoạt lại phản ứng trên chính mục tiêu đó trong cùng bước. Lan (spread) tới người nhận theo thứ tự duyệt, thời gian kế thừa bằng thời gian còn lại của trạng thái gốc.

## 11. Nhật ký phát lại
Mục tiêu ≤ 64 KB với trận 5 đấu 5, 180 giây. Định dạng `replay_v1`: nhị phân varint, mã hóa base64 khi trả về JSON; vượt 65.536 byte thì trả `summary` thay replay, không đổi kết quả. Snapshot dùng `snapshot_v1` (JSON chuẩn hóa khóa sắp xếp, số nguyên, `snapshot_hash` SHA-256):

**Đầu nhật ký:** `engine_version`, `config_version`, `battle_id`, danh sách thực thể (id, phe, loài/địch, vị trí đầu, HP tối đa), kết quả, số bước.

**Bản ghi sự kiện** (varint, sắp theo bước):
| Mã | Sự kiện | Trường |
|---|---|---|
| 1 | Di chuyển xong một đoạn | bước, thực thể, x, y |
| 2 | Bắt đầu thi triển | bước, thực thể, skill_id (0 = đòn thường), mục tiêu |
| 3 | Trúng | bước, nguồn, đích, sát thương, cờ (chí mạng, trượt, khiên) |
| 4 | Hồi máu / khiên | bước, nguồn, đích, lượng |
| 5 | Trạng thái | bước, đích, status_id, bật/tắt |
| 6 | Phản ứng | bước, đích, reaction_id |
| 7 | Gục | bước, thực thể |
| 8 | Kết thúc | bước, kết quả |

- Dùng [hợp đồng replay trong battle.resolve](../03-Tech/D23-Battle-Transaction-Contract.md) cho delta tick, tọa độ, khóa cast/hit, nội suy và fallback summary.
- Mục tiêu 65.536 byte áp dụng trước lớp vận chuyển base64. Đo kích thước thực trên trace 5v5 đủ 180 giây.
- Báo cáo trận (D13.44) lưu riêng: kết quả, đội, thưởng, 3 mốc nổi bật; nhật ký đầy đủ giữ theo thời hạn lưu báo cáo (D23.38: 30 ngày).

## 12. Ngân sách CPU
- Độ phức tạp mỗi bước: O(n²) chọn mục tiêu với n ≤ 10 (PvE) → khoảng 100 phép so sánh × 1.800 bước = 180.000 phép, cộng sát thương. Ước tính dưới 20 ms trên Deno **[Đề xuất, cần đo P0]**.
- Đo bằng bộ trận chuẩn: 20 màn PvE × 3 đội mẫu × 10 seed; ghi p50/p95/p99 thời gian CPU và kích thước nhật ký.
- Vượt ngân sách: tối ưu CPU và giảm chi tiết replay không đổi kết quả; không tự giảm tick 10 Hz. Đổi engine/tick cần version/approval riêng. Đo riêng transaction A/B và pool wait theo BATTLE_TX_V1.

## 13. Phát lại trên Unity
- Tốc độ 1×/2×/4× và bỏ qua (D13.47). Bỏ qua thì hiện ngay màn kết quả.
- Unity không tính lại gì; chỉ nội suy vị trí và chạy animation (`attack`, `skill`, `hit`, `defeat`) theo nhật ký.
- Tắt app giữa phát lại không đổi kết quả; mở lại có thể xem báo cáo hoặc phát lại từ đầu.

## 14. Kiểm thử bắt buộc
1. Cùng `BattleInput` + seed + `engine_version` → nhật ký giống từng byte (1.000 trận ngẫu nhiên).
2. Retry cùng `request_id` trả pending hoặc terminal receipt đúng, không cộng thưởng lần hai; stale worker không finalize.
3. Rồng bận, chưa đủ tuổi, sức khỏe dưới 40, chiến thuật sai → từ chối trước khi tính.
4. Trận 5 đấu 5 dài 180 giây: CPU < 500 ms, nhật ký < 64 KB.
5. Khống chế không vượt 3 giây/10 giây; khiên không vượt 25% HP; chí mạng không vượt trần.
6. Chuỗi phản ứng dừng ở chiều sâu 3 và 32 sự kiện.
7. Phát lại 1×/2×/4× và bỏ qua hiển thị đúng kết quả máy chủ.
8. Tỷ lệ thắng mỗi màn với đội đề xuất nằm trong mục tiêu [KPI](../03-Tech/KPI_ANALYTICS.md) (70–90% lần đầu) và thời lượng 30–90 giây (`target_pve_seconds`).

## 15. Việc còn mở
- Đã chốt 2026-12-15 (ENGINE_V1, [đề xuất đã duyệt](../../../Backend/vs2/ENGINE_CONTRACT_PROPOSAL.md)): chí mạng mặc định 5% / 1,5 cho mọi loài; kháng nguyên tố của địch với `element_affinity` 80 coi như kháng chủ đạo 15%.
- Pha boss (`boss_phase_config`) đang rỗng ở các màn đầu; cần đặc tả khi làm 5 boss.

## COMBAT_SIM_V2 / COMBAT_READINESS_V1
[QUALITY_GATE_V2](../00-Product/QUALITY-GATE-V2.md): ma trận 7 profile × đội đề xuất/5 × seed, phân timeout/defeat/win, DPS hữu hiệu và HP còn. Prototype còn thiếu gear, tactics và nhiều effect; không đổi boss HP/180s/win condition. Readiness ứng viên dự báo 90/135/180s chỉ khi mô hình đủ hiệu chỉnh, không chặn vào trận, không tiết lộ seed/kết quả server, không upsell. Sau commit giải thích nguyên nhân timeout; nếu không đủ dữ liệu, chỉ hiển thị dữ kiện đã đo.
