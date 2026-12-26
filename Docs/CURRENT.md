# Wings to Light — CURRENT: P1 spec freeze 1.0

Tên hiển thị của game là **Wings to Light** ở mọi ngôn ngữ (đổi từ tên cũ ngày 23/12/2026). Từ ngày 26/12/2026 mã nguồn cũng bỏ tên cũ: namespace `WingsToLight`, biến môi trường `WINGS_*`, bảng và thư mục `wings_*`, gói Android `com.wingstolight.game`. Không thêm lại tên cũ.

**Đây là điểm vào duy nhất cho việc lập trình và kiểm thử P0–P1.** Trang này không có nghĩa là đã được duyệt production, Alpha hay cân bằng cuối.

Trang này chốt phạm vi của profile `release_candidate` tính từ commit 11f52f3. Trong cùng đợt freeze, chỉ hiệu chỉnh số liệu boss và sản lượng vàng cuối game, không bật nội dung nào đang tắt. Bản này thay toàn bộ chuỗi cập nhật CURRENT trước đây, không cộng dồn. [Lịch sử trước freeze](CURRENT-HISTORY-2026-12-07.md) chỉ dùng để truy vết. [Manifest](../GameData/implementation-profile.json) là nguồn cấu hình duy nhất. [Freeze lock](../GameData/p1-freeze.json) chỉ khóa nội dung file, không chứa bảng giá hay luật thứ hai.

Người mới nên đọc `Docs/DOC-NHANH.md` (Đọc nhanh Wings to Light) trước. Trang đó có bảng giải thích các viết tắt dùng ở đây.

## 1. Cách đọc bắt buộc

1. Đọc §2 và §3 để biết phạm vi và các quyết định đã chốt. Sau đó chọn đúng nhóm công việc ở §4 và chỉ mở tài liệu liên quan tới việc đó, không cần đọc toàn bộ lịch sử.
2. Đọc đặc tả nhóm (domain) và bản chi tiết để hiểu ý nghĩa. Lấy số liệu, ID, role và flag từ manifest qua resolver. Không được: suy giá từ văn xuôi, đọc JSON theo glob, dùng overlay, chọn file theo timestamp, hay coi nhãn P1 là đã được mở. Contract là đặc tả, không phải cấu hình runtime.
3. Nếu bản chi tiết khác §3 thì làm theo §3. Nếu nguồn cấu hình mâu thuẫn với quy tắc hiện hành, hoặc thiếu thông tin, thì **chặn đúng hành động bị ảnh hưởng** và ghi lại ID, nguồn, tác động. Không tự chọn. Backlog ở §6 không phải nguồn quyền.
4. Muốn đổi một quyết định đã freeze thì phải mở PR ghi rõ quyết định và tác động, sửa trực tiếp mục hiện hành, và cập nhật cùng lúc nguồn, catalog, manifest, test và lock. Không nối thêm chương ngoại lệ. Commit nào đổi một file đã khóa thì phải được review trước khi cập nhật lock. CI không thay quyền quyết định của người dùng. Production có cổng riêng.

## 2. Phạm vi cố định

**Có trong P0 và P1 (chơi một mình):** tutorial, đảo, xây và thu hoạch, sinh học, ấp và lai, rồng cùng skill và gear cơ bản, PvE đơn giản, túi đồ, quest và achievement, phần thưởng hiện hành. Gồm 53 catalog baseline và 15 contract tra cứu. Với từng record vẫn phải kiểm phase, subflag, HQ, quyền, điều kiện mở và điều kiện tiên quyết. Một catalog resolve được không có nghĩa là hành động trong đó được mở.

**Đang tắt:**
- P2 (nghiên cứu, bản đồ, khám phá), P3 (PvP, liên minh, chợ, xã hội) và P4 (LiveOps lớn).
- 12 module thử nghiệm, DIR09–12, và cả 6 content flag (E1, E2, E3, EX, Primordial, hybrid).
- Story có gate, danh hiệu (title) và thử thách cục bộ không tự mở.
- Không có chat, giao tiếp hay cạnh tranh giữa các UID cho tới hết P2.
- Không IAP thật, không kim cương trả tiền, không bán sức mạnh, không vật phẩm ngẫu nhiên trả tiền. Alpha và beta là F2P. Bán đồ trang trí chỉ tính sau cổng soft launch riêng.
- Showcase P1 chỉ chạy cục bộ, có gate riêng, hiện đang tắt.

**Nhịp và giới hạn:** HQ1–25, mỗi ngày 2–4 phiên, mỗi phiên 5–10 phút, lên HQ25 mất ít nhất 180 ngày. Chỉ có hai alias release. Không reset tiến trình, không tăng giá, không tự thêm nguồn hay chỗ tiêu tài nguyên, loot hay chế độ ranked. Chưa production, chưa có runtime.

## 3. Quyết định đã chốt cho P1 (không còn lựa chọn A/B)

| ID / vấn đề | Dùng trong P1 | Không dùng hoặc còn gate |
|---|---|---|
| DIR09 / D24.11 | Mỗi lần lên cấp công trình là 1 bậc (`target_step=1`). Dùng alias release `building_levels`. | Phương án 2 bậc, cửa sổ 8% và bảng giá theo bậc chỉ nằm trong `experiment_round2`. |
| DIR10 / D24.12 | Dùng alias release `hq_levels`. Giá cố định theo phiên bản, giữ nguyên mốc HQ25. Nâng nhà chính 10 lên 11 cần 48 tinh thể. | Công thức giá theo thu nhập trong cửa sổ thời gian. |
| DIR11 / D04.28 | Vật phẩm tăng tốc dùng theo điều kiện hợp lệ. Hoàn thành miễn phí theo `builder_rules`. **Không cho dùng kim cương để xong ngay**, vì `diamond_finish_requires_profile_flag=DIR11` và flag này đang false. | Không nội suy hay ngoại suy giá, không tự dùng giới hạn 48h/340. Các đề xuất chỉ là thử nghiệm. |
| DIR12 / D13 | 20 màn PvE gốc, giới hạn thưởng theo catalog. HP và ATK của màn 004, 008, 016, 020 được hiệu chỉnh trong `enemies`, màn 012 giữ nguyên. Màn 011, 013, 014, 015, 017, 018, 019 có 5 địch, cấp địch giữ nguyên. | Tháp Thử thách vô hạn và phần thưởng riêng của nó. |
| Vàng / D24.08 | Mỏ vàng cấp 1–17 giữ nguyên. Cấp 18–25 tăng 4% mỗi cấp tính từ sản lượng cấp 17, sức chứa theo buffer hiện hành. Dùng alias release `building_levels`. | Không trừ vàng người chơi đang có, không thuế, không phí bắt buộc, không trần vàng, không chỗ tiêu thử nghiệm. |
| GCD1.6–1.7 | Chỉ dùng nguồn và chỗ tiêu của D11 cùng catalog đã pin. | Tournament, landmark, archive, phí skill, phí trị thương, exertion, dịch vụ chống lạm phát. |
| GCD1.8–1.9 / gear | Chi phí cường hóa theo thời đại trong `equipment_rules`, bằng vàng gốc nhân hệ số thời đại. Đá và pity theo catalog. Có 11 công thức P1, phải kiểm gate cho cả nguyên liệu và thành phẩm. | Báo giá chỉ theo độ hiếm, phí ghép mới, báo giá 1.9, nguồn và thưởng tuần thử nghiệm, nghiên cứu P2. |
| GCD1.10 | Không có shop hay IAP thật. 41 SKU chỉ để thử nghiệm. | SKU, gói, tiền thật, kim cương trả tiền. |
| Sức khỏe / D06 | Rồng không chết. Khi nghỉ và no từ 50 trở lên, health hồi 5 mỗi giờ. Ở trạng thái conservation thì giảm 1 mỗi giờ, sàn 30. Muốn vào trận cần tối thiểu 40. Rồng preserved thì health đóng băng. | Chữa trả phí, phòng khám, thuốc hay hồi phục tức thì mới, thử nghiệm mệt sau trận. |
| Thức ăn / D11.45 | Chỉ có một loại thức ăn. Farm và nguồn đã pin. Không mua thức ăn từ NPC, không đổi trực tiếp từ sáu tài nguyên. Cho ăn tự động giữ lại phần dự trữ. Tự tay cho ăn thì 1 thức ăn cho 1 EXP, kể cả khi đã no (bồi dưỡng), dừng ở trần cấp. ITM_087 chỉ dùng để lớn. | Báo giá thức ăn NPC và chợ P3. |
| Nguồn vật phẩm | Chỉ dùng nguồn, thưởng, công thức và drop hiện hành, hợp lệ theo phase và HQ. Quyền nhận và lượt nhận là duy nhất. Sách kỹ năng tuần có 5 mốc, không cộng trùng thưởng. | Thưởng ngày theo HQ còn là ứng viên, tăng nguồn hay giá vật phẩm, 41 công thức chế tạo ứng viên. Không cấp vật phẩm P2 hay vật phẩm tiến hóa đang khóa. |
| Skill / D10 | Mỗi rồng biết tối đa 8 skill. Có 2, 3, 4, 5 ô ở Lv1, 10, 25, 40. Sách 1, 2, 3, 5 quyển để lên cấp 2, 3, 4, 5, tỉ lệ 100%, không pity. Có hai mẫu (chiến đấu và làm việc), một bộ đang hiệu lực, giữ snapshot và cooldown. | API lưu và áp mẫu chưa có trong danh sách action, nên chặn phần UI thay đổi mẫu cho tới khi được duyệt. Không tự thêm endpoint. |
| Roster / D05 | Số rồng active từ 4 tới 40 theo HQ release. Số rồng sở hữu từ 12 tới 1000 theo `progression_rules`. Chuyển hoặc đổi chỗ khi rồng rảnh, chờ 300 giây, luôn còn ít nhất 1 active, rồng đại diện phải active. Khi nở, giữ chỗ trong số sở hữu. Nếu trần giảm thì vẫn tôn trọng rồng đang có. Rồng mới vào active nếu còn chỗ, nếu không thì vào preserved. Rồng preserved đóng băng sinh học, XP và công việc, không hiện 3D trên đảo, nhưng cooldown tuyệt đối vẫn chạy. | Không tăng trần vô hạn, không tự thả rồng. Phần sắp xếp bộ sưu tập và tưởng niệm là ứng viên riêng. |
| Trận đấu / D13, D23 | Dùng BATTLE_TX_V1: 10 bước/giây, tối đa 180 giây, đội 5 rồng, replay tối đa 64 KiB. Chuẩn bị (commit), rồi CPU tính trận không chạm DB, rồi kết thúc (commit). Máy chủ giữ snapshot, seed, giữ chỗ, lease và fence. Mỗi UID tối đa 1 trận. Thử lại cùng ID không quay lại kết quả mới. Hủy giữa chừng không tính thua. Thưởng tính theo giờ UTC lúc kết thúc. | Lease 15 giây, hạn 120 giây và 3 lần thử cần nghiệm thu, chưa được tuyên bố hiệu năng. Quyết toán P3 làm riêng. |
| Hộp thư / D11.12 | Tối đa 100 thư. Thư có tài nguyên hết hạn sau 14 ngày và tự nhập kho, không mất tài sản. Kho không bao giờ đầy (sức chứa là ngưỡng bảo vệ), nên tài nguyên luôn nhập thẳng kho, không chuyển vào hộp thư. Vật phẩm, chữ: 30 ngày. Chi tiết ở D11-Detail §6.1. | Hộp thư làm kho phụ, mốc 7 hoặc 30 ngày cũ cho thư tài nguyên. |
| Đảo / CA02, IMP | HQ mở trần diện tích. Mở đất bằng job có chi phí và lượt nhận. EXP_001 coi như đã xong lúc khởi tạo. Farm thứ hai ở HQ10, mỏ thứ hai ở HQ18, kho không nhân bản. | Không đổi mốc hay hệ số, không lấy bảng thử nghiệm. |
| Thợ xây / hàng chờ | Thợ thứ ba mở qua Journey hoặc HQ4, tối đa 5 thợ. P1 có 2 hàng chờ. Hàng chờ 3 nút của P2 đang tắt. Hủy việc đã bắt đầu hoàn 50% phần đã trả, làm tròn xuống. Hủy việc đang chờ trả lại 100% phần giữ chỗ. | Không tạo tiền hoàn từ việc đang chờ, không cấp thêm ô. |
| Nguyên tố / di truyền | 1 nguyên tố chính và tối đa 2 phụ, không ảnh hưởng sinh học hay công việc. E2 vẫn giữ cá thể. E3, dòng Primordial và mastery theo D08/CA03/10/13/15 chỉ áp dụng khi qua gate sau. Mastery tối đa bằng min(10, 6 + số lần tiến hóa thành công). Thắng cộng 10, thua cộng 4. Ký ức nguyên tố là max(giá trị cũ, floor(EXP/2)). | Không mở tiến hóa hay hybrid chỉ vì có nhãn P1. |
| UX / camera | Rồng 3D, camera 2.5D cố định. DRAGON_DISCLOSURE_V1: dạng đơn giản 3 nhóm, dạng chi tiết 5 tab sau tutorial. Tối đa 2 gợi ý mỗi phiên. Không tự chi tiền, tự trang bị hay giấu điều kiện. | Mục tiêu và LQA chưa nghiệm thu. SHOWCASE_V1 chỉ dùng ảnh cục bộ của chính người chơi, có 2 thao tác, runtime đang tắt, không upload, không thưởng. |
| Online / khu vực | Máy chủ có thẩm quyền, tiến trình tính theo timestamp, không cho thay đổi mới khi offline. Khi kết nối lại, giữ đúng request đã gửi, đồng bộ trước rồi mới chơi tiếp, không âm thầm chiếm phiên. | Wire V4 và mô hình mobile còn là ứng viên. Chưa có khu vực chạy thật, không tuyên bố độ trễ. |

Bảng trên chỉ cố định **phạm vi P1**. Nó không có nghĩa là đã chốt toàn bộ 1.150 quyết định, hay API đã đủ để làm. Trong đợt freeze chỉ sửa hai catalog số liệu nêu trên và cập nhật pin. Giữ nguyên flag, giá, HQ, trần và quyền tài sản. Không triển khai runtime.

## 4. Chọn nhóm công việc và đúng nguồn

| Công việc | Domain chính | Contract và tài liệu cần đọc thêm |
|---|---|---|
| P0: phiên, lưu trữ, bảo mật | D01, D23 | [Client architecture](GDD-2.0/03-Tech/CLIENT_ARCHITECTURE.md), [GSD](GSD-1.0/README.md), [H02](GDD-2.0/06-UX-UI/handoff/H02-Data-Model.md), [legal](GDD-2.0/04-Business-LiveOps/LEGAL_COMPLIANCE.md). Ưu tiên [Vertical Slice](GDD-2.0/05-Production/PRODUCTION_PLAN.md): 3 session + 11 API lõi + 10 thao tác tutorial có DTO local integration; chưa auth/DB/runtime, không tự dựng API ngoài scope. |
| Tutorial, đảo, xây, tài nguyên | D02–04, D06, D11, D24 | Alias release, `builder_rules`, `biology_rules`, [H08](GDD-2.0/06-UX-UI/handoff/H08-Cross-Cutting.md). Đọc bản chi tiết theo §3. |
| Rồng, ấp và lai, sở hữu | D05–09, D20 | [ROSTER_V1](GDD-2.0/01-Gameplay/D05-Dragon-Roster-Preservation.md), `progression_rules`, `egg_storage_rules`, breeding, genetics, content flag. |
| Skill, gear, vật phẩm, quest | D05, D10, D19–20, D24 | `skill_learning_rules`, `equipment_rules`, items, recipes, `reward_tables`, `screen_actions`. Chặn action nào thiếu contract. |
| PvE và giao dịch trận | D13, D23–24 | [BATTLE_TX_V1](GDD-2.0/03-Tech/D23-Battle-Transaction-Contract.md), `mutation_contract`, `pve_stages`. Game Feel §5 (combo, đóng góp) còn là ứng viên. `combat_spatial_ai` là thử nghiệm, không overlay sân hay AI. |
| Client UI, art, audio | D21–22 | [UX](GDD-2.0/06-UX-UI/README.md), [disclosure](GDD-2.0/06-UX-UI/DRAGON-DISCLOSURE-P1.md), [showcase](GDD-2.0/06-UX-UI/SHOWCASE-P1.md), [Animation](GDD-2.0/07-Animation/README.md), [L10N](GDD-2.0/04-Business-LiveOps/LOCALIZATION-MULTILINGUAL.md), [Technical Art](GDD-2.0/02-World-Art-Audio/TECH_ART_UNITY.md), [Game Feel](GDD-2.0/06-UX-UI/GAME_FEEL_SPECS.md). `vfx_specs` chỉ là contract. Có spec asset không có nghĩa là asset đã được duyệt. |
| Kinh doanh và gate | D01, D24 | [BUS](GDD-2.0/04-Business-LiveOps/MONETIZATION-SOCIAL-ROADMAP.md), [FEASIBILITY](GDD-2.0/00-Product/FEASIBILITY-V1.md), [READINESS](GDD-2.0/00-Product/WINGS-READINESS-V3.md), [LIVEOPS](GDD-2.0/04-Business-LiveOps/LIVEOPS.md), [mô hình kiếm tiền V2](GDD-2.0/04-Business-LiveOps/MONETIZATION-V2.md). Không kích hoạt gì. |

<details>
<summary>Domain index D01–D24 (D12/D14–18 là thiết kế phase sau)</summary>

| Domain | Đặc tả |
|---|---|
| D01 | [D01-Account.md](GDD-2.0/01-Gameplay/D01-Account.md) |
| D02 | [D02-Tutorial.md](GDD-2.0/01-Gameplay/D02-Tutorial.md) |
| D03 | [D03-Island.md](GDD-2.0/01-Gameplay/D03-Island.md) |
| D04 | [D04-Buildings.md](GDD-2.0/01-Gameplay/D04-Buildings.md) |
| D05 | [D05-Dragons.md](GDD-2.0/01-Gameplay/D05-Dragons.md) |
| D06 | [D06-Biology.md](GDD-2.0/01-Gameplay/D06-Biology.md) |
| D07 | [D07-Genetics.md](GDD-2.0/01-Gameplay/D07-Genetics.md) |
| D08 | [D08-Evolution.md](GDD-2.0/01-Gameplay/D08-Evolution.md) |
| D09 | [D09-Elements.md](GDD-2.0/01-Gameplay/D09-Elements.md) |
| D10 | [D10-Skills.md](GDD-2.0/01-Gameplay/D10-Skills.md) |
| D11 | [D11-Economy.md](GDD-2.0/01-Gameplay/D11-Economy.md) |
| D12 | [D12-Research.md](GDD-2.0/01-Gameplay/D12-Research.md) |
| D13 | [D13-Combat.md](GDD-2.0/01-Gameplay/D13-Combat.md) |
| D14 | [D14-Defense.md](GDD-2.0/01-Gameplay/D14-Defense.md) |
| D15 | [D15-WorldMap.md](GDD-2.0/01-Gameplay/D15-WorldMap.md) |
| D16 | [D16-Alliance.md](GDD-2.0/01-Gameplay/D16-Alliance.md) |
| D17 | [D17-Trade.md](GDD-2.0/01-Gameplay/D17-Trade.md) |
| D18 | [D18-IslandSkin.md](GDD-2.0/01-Gameplay/D18-IslandSkin.md) |
| D19 | [D19-Items.md](GDD-2.0/01-Gameplay/D19-Items.md) |
| D20 | [D20-Progression.md](GDD-2.0/01-Gameplay/D20-Progression.md) |
| D21 | [D21-Interface.md](GDD-2.0/03-Tech/D21-Interface.md) |
| D22 | [D22-Audio.md](GDD-2.0/02-World-Art-Audio/D22-Audio.md) |
| D23 | [D23-Server.md](GDD-2.0/03-Tech/D23-Server.md) |
| D24 | [D24-Balance.md](GDD-2.0/01-Gameplay/D24-Balance.md) |

</details>

## 5. Kiểm tra trước khi code hoặc sửa spec

```sh
node GameData/resolve-implementation.mjs --list
node GameData/resolve-implementation.mjs --catalog hq_levels
node GameData/resolve-implementation.mjs --contract screen_actions
node GameData/GCD-1.0/validate-p1-freeze.mjs
node GameData/check-all.mjs
node GameData/check-release-readiness.mjs
```

Resolver dừng lại (fail closed) nếu role, SHA hoặc profile không khớp. Freeze guard kiểm các nguồn đã khóa, trạng thái deferred và các bất biến của bản release. Nó không thay cho kiểm tra lúc runtime. `--require-alpha` vẫn báo lỗi chừng nào chưa có bằng chứng thật.

Khi sửa spec, cùng một PR phải cập nhật: ID quyết định, nguồn hiện hành, catalog và manifest nếu đổi số liệu, test, và freeze lock đã review. Không tự pin lại chỉ để qua CI. Không dùng lịch sử làm luật ghi đè.

## 6. Backlog và các gate ngoài baseline P1

Không còn lựa chọn giá hay cơ chế nào đang treo cho 4 DIR, 5 vòng GCD, trị thương, cường hóa, thức ăn NPC hay nguồn vật phẩm. Quyết định là **giữ baseline, không promote**. Muốn chuyển sang mô hình khác thì cần PR và phê duyệt riêng sau khi có bằng chứng.

Các phần dưới đây có người phụ trách theo nhóm công việc và có điều kiện mở riêng. Chúng không nằm trong đường đọc để triển khai hiện tại:

| Nhóm | Trạng thái và nguồn | Điều kiện mở |
|---|---|---|
| API P0–P1 | [Wire V4](GDD-2.0/03-Tech/P1-WIRE-V4-RESOLUTION.md), [schema](../GameData/design/p1-wire-v4.schema.json): 34 shape và 4 ứng viên. [Slice wire](../GameData/design/vertical-slice-wire-v1.json) chọn 11 trong 34 + 3 session + 10 thao tác tutorial; đủ mapping 11/11 bước, [generator](../GameData/generate-vertical-slice-dtos.mjs) sinh TS/C# và schema. Đây là hợp đồng local review, không phải promotion toàn bộ P1 hoặc quyền runtime. | 6 DTO bổ trợ (4 preview/template + 2 commit liên quan) ngoài slice, chưa pin screen_actions. P0 provider/region/account/legal, semantics tutorial và full P1 snapshot vẫn cần review; mapping region không thay bằng chứng pháp lý. Kiểm raw JSON, cross-language, auth, RLS, transaction, device; không nối UI chưa đạt gate. |
| Ngôn ngữ và kết nối lại | [International](GDD-2.0/00-Product/INTERNATIONAL-ROSTER-RECONNECT-V1.md): mỗi ngôn ngữ có 776 dòng và 1258 khóa (schema 4, gồm 112 dòng lỗi và 72 dòng UI), dùng chung `bundle_id`. 140 khóa story có gate riêng. | LQA bản xứ, kiểm kê màn thật, thử trên Android và thiết bị thật, xác thực và thử lại. |
| Kinh tế, asset, chất lượng | [Closure ledger](GDD-2.0/00-Product/P1-CLOSURE-V1.md), [READINESS V3](GDD-2.0/00-Product/WINGS-READINESS-V3.md), [QUALITY V2](GDD-2.0/00-Product/QUALITY-GATE-V2.md), [SYSTEM REVIEW V2](GDD-2.0/00-Product/SYSTEM-REVIEW-V2.md), [SCHEMA V2](GDD-2.0/00-Product/GAMEDATA-SCHEMA-V2.md) | PvE chạy được với engine đầy đủ, kinh tế và job (hiệu chỉnh số liệu offline là chưa đủ), art, giấy phép, LOD, E1, giữ chân người chơi, replay, khu vực, quyền riêng tư, pháp lý, tích hợp. Không hạ tiêu chí. |
| P2 | D12, D15. Nghiên cứu 52 nút, 110 cấp. Bản đồ mở ở HQ3, chưa benchmark, kho theo từng UID. 47 hiệu ứng đã ánh xạ, 5 bị chặn. | Hiệu ứng có kiểu rõ ràng và tách biệt, người dùng duyệt mở phase. |
| P3/P4 | D14, D16–18, [league](GDD-2.0/04-Business-LiveOps/WINGS-LEAGUE-V1.md), [Chat](GDD-2.0/08-Chat/README.md), [Alliance boss contract](GDD-2.0/01-Gameplay/D16-Alliance-Boss-Contract.md), các đề xuất theo mùa, chợ, xã hội. | Gate riêng, không tương tác giữa UID cho tới hết P2, không production. Đang tạm dừng viết thêm tài liệu cho tới khi P1 có bản chơi được. |
| Lịch sử | [DIR](GDD-2.0/00-Product/DIR-2026-12-06-Direction.md), [CA](GCD-1.0/CONSISTENCY-1.3.md), [IMP](GDD-2.0/01-Gameplay/IMP-2026-12-05-Improvements.md), [CHANGELOG](GDD-2.0/CHANGELOG.md), [GBD](GBD-1.0/README.md) | Chỉ để truy vết, không dùng làm luật. |

Freeze phạm vi không thay cho phê duyệt runtime. Đọc các gate theo công việc thực tế đang làm, không coi backlog là luật P1.
