# Dravio — GDD 2.0: Bộ thiết kế gameplay

**Bản đặc tả baseline hoàn thành ngày 2026-12-05.** 1.150 mục (1.148 ID đánh số và 2 lựa chọn độc lập), 24/24 nhóm; giữ nguyên 547 quyết định có sẵn trên main, bổ sung 603 quyết định theo ủy quyền. Đây là thiết kế hoàn thành phạm vi quyết định, chưa phải game đã triển khai hoặc cân bằng kiểm chứng.

## Cấu trúc thư mục
|Thư mục|Nội dung|
|---|---|
|[00-Product](00-Product/README.md)|Định hướng sản phẩm (ưu tiên cao nhất), tầm nhìn, người chơi mục tiêu|
|`01-Gameplay`|D01–D20, D24 và Cải tiến 2026-12-05|
|[02-World-Art-Audio](02-World-Art-Audio/README.md)|D22 Âm thanh, cốt truyện, art bible|
|[03-Tech](03-Tech/README.md)|D21 Giao diện và hiệu năng, D23 Máy chủ, analytics, chống gian lận|
|[04-Business-LiveOps](04-Business-LiveOps/README.md)|Kiếm tiền, LiveOps, phát hành, pháp lý, hỗ trợ|
|[05-Production](05-Production/README.md)|Kế hoạch sản xuất, rủi ro, playtest|
|[06-UX-UI](06-UX-UI/README.md)|Khung UX/UI: kiến trúc thông tin, 48 màn, luồng, hệ thống thiết kế, trạng thái và lỗi, wireframe|
|[07-Animation](07-Animation/README.md)|Thiết kế animation: 9 rig, bộ clip, state machine, đồng bộ trận 10 bước/giây, VFX, ngân sách và pipeline sinh bằng code|
|[08-Chat](08-Chat/README.md)|Khung chat và bạn bè: kênh thế giới, liên minh, nhóm, tin riêng, hệ thống; quản lý bạn bè; 23 wireframe; kiểm duyệt và bảo vệ trẻ em; backend Supabase Realtime|

Mỗi README thư mục liệt kê tài liệu và trạng thái. Người mới đọc trước [Tóm tắt một trang](00-Product/ONE_PAGER.md). Mã nhóm D01–D24 giữ nguyên khi đổi thư mục.

## Thứ tự ưu tiên và nguồn đúng
Khi hai tài liệu nói khác nhau, tài liệu đứng trên thắng:

1. [Định hướng sản phẩm DIR](00-Product/DIR-2026-12-06-Direction.md) (người dùng chốt).
2. [Consistency Audit 1.3](../GCD-1.0/CONSISTENCY-1.3.md) và các quyết định người dùng duyệt sau đó (ghi trong CHANGELOG).
3. [Cải tiến 2026-12-05](01-Gameplay/IMP-2026-12-05-Improvements.md).
4. Đặc tả nhóm `Dxx-*.md` (bảng truy vết quyết định).
5. Đặc tả chi tiết `Dxx-*-Detail.md` và dữ liệu GameData (GCD). Dữ liệu JSON là bản máy đọc của đặc tả; lệch thì sửa JSON theo đặc tả trừ khi Consistency Audit đã chốt khác.
6. Tài liệu đề xuất trong 00, 02, 04, 05 (chưa duyệt).
7. [DESIGN_DECISIONS.md](DESIGN_DECISIONS.md), [CHECKPOINT](CHECKPOINT_2026-12-04.md): chỉ dùng truy vết lịch sử.

| Chủ đề | Nguồn đúng |
|---|---|
| Số liệu cân bằng (giá, thời gian, sản lượng) | [NUMBERS_BASELINE](Appendix/NUMBERS_BASELINE.md) và `GameData/GCD-1.0/*` theo profile `release_candidate`; profile `experiment_round2` (DIR.09–12) chưa dùng cho phát hành |
| Hồ sơ từng loài rồng (tên tiếng Anh, giải phẫu, màu, hành vi) | `GameData/GCD-1.0/dragon_profiles.json` |
| Thông số UX và hiệu năng | [D21 chi tiết](03-Tech/D21-Interface-Detail.md), `ux_specs.json`, `perf_budgets.json` |
| Hợp đồng thao tác, mã lỗi | [GSD](../GSD-1.0/README.md): `screen_actions.json`, `error_catalog.json`, `mutation_contract.json` |
| Engine trận | [D13 chi tiết](01-Gameplay/D13-Combat-Detail.md), `combat_rules.json` |
| Schema, endpoint, hồ sơ khu vực | [D23 chi tiết](03-Tech/D23-Server-Detail.md) |
| Nhiệm vụ, thành tựu, codex | [D20 chi tiết](01-Gameplay/D20-Progression-Detail.md), `quests.json`, `achievements.json`, `reward_tables.json` |
| Bằng chứng cân bằng và gate | [GBD](../GBD-1.0/README.md) |

## Đọc theo thứ tự
- [MASTER_GDD.md](MASTER_GDD.md): tầm nhìn, vòng lặp, giao diện, liên kết các hệ thống và tiêu chuẩn kỹ thuật.
- Đặc tả gameplay từng nhóm bên dưới: mục tiêu, cơ chế, luồng, ngoại lệ, dự liệu UI/kỹ thuật, kiểm thử, truy vết từng quyết định.
- [Định hướng 2026-12-06](00-Product/DIR-2026-12-06-Direction.md): 8 định hướng sản phẩm người dùng chốt; ưu tiên cao nhất khi mâu thuẫn.
- [Cải tiến 2026-12-05](01-Gameplay/IMP-2026-12-05-Improvements.md): đặc tả chi tiết 11 cải tiến đã duyệt (luồng, bảng số đề xuất, UI, ngoại lệ, kiểm thử).
- [Nghiên cứu tham khảo 2026-12-05](Research/RESEARCH_2026-12-05.md): đối chiếu D01–D11 với số liệu ngành, game cùng thể loại, quy định pháp lý và tài liệu kỹ thuật.
- [Bảng số liệu gốc](Appendix/NUMBERS_BASELINE.md): chi phí, thời gian, sản lượng, ngưỡng bảo vệ dùng chung cho mọi tài liệu `*-Detail.md`, sinh từ [baseline.py](Simulations/Numbers/baseline.py).
- [DESIGN_DECISIONS.md](DESIGN_DECISIONS.md): sổ 1.150 mục và phương án, dùng truy vết, không thay thế đặc tả.
- [Phụ lục mô phỏng](Appendix/UI-Simulations.md): hình và HTML minh họa tương tác.
- [Checkpoint gốc](CHECKPOINT_2026-12-04.md): bản sao lịch sử 267 quyết định, giữ nguyên.

|Nhóm|Đặc tả|Đã chốt|Trạng thái|
|---|---|---:|---|
|D01|[Tài khoản và thủ lĩnh](01-Gameplay/D01-Account.md) · [chi tiết](01-Gameplay/D01-Account-Detail.md)|50 + 1|Hoàn thành lựa chọn|
|D02|[Tân thủ](01-Gameplay/D02-Tutorial.md) · [chi tiết](01-Gameplay/D02-Tutorial-Detail.md)|18|Hoàn thành lựa chọn|
|D03|[Hòn đảo](01-Gameplay/D03-Island.md) · [chi tiết](01-Gameplay/D03-Island-Detail.md)|30|Hoàn thành lựa chọn|
|D04|[Công trình](01-Gameplay/D04-Buildings.md) · [chi tiết](01-Gameplay/D04-Buildings-Detail.md)|50|Hoàn thành lựa chọn|
|D05|[Rồng](01-Gameplay/D05-Dragons.md) · [chi tiết](01-Gameplay/D05-Dragons-Detail.md)|50|Hoàn thành lựa chọn|
|D06|[Sinh học](01-Gameplay/D06-Biology.md) · [chi tiết](01-Gameplay/D06-Biology-Detail.md)|50|Hoàn thành lựa chọn|
|D07|[Di truyền](01-Gameplay/D07-Genetics.md) · [chi tiết](01-Gameplay/D07-Genetics-Detail.md)|50|Hoàn thành lựa chọn|
|D08|[Tiến hóa](01-Gameplay/D08-Evolution.md) · [chi tiết](01-Gameplay/D08-Evolution-Detail.md)|50|Hoàn thành lựa chọn|
|D09|[Nguyên tố](01-Gameplay/D09-Elements.md) · [chi tiết](01-Gameplay/D09-Elements-Detail.md)|50|Hoàn thành lựa chọn|
|D10|[Kỹ năng](01-Gameplay/D10-Skills.md) · [chi tiết](01-Gameplay/D10-Skills-Detail.md)|50|Hoàn thành lựa chọn|
|D11|[Kinh tế](01-Gameplay/D11-Economy.md) · [chi tiết](01-Gameplay/D11-Economy-Detail.md)|50|Hoàn thành lựa chọn|
|D12|[Nghiên cứu](01-Gameplay/D12-Research.md) · [chi tiết](01-Gameplay/D12-Research-Detail.md)|50|Hoàn thành (47 có sẵn + 3 ủy quyền)|
|D13|[Chiến đấu](01-Gameplay/D13-Combat.md) · [chi tiết](01-Gameplay/D13-Combat-Detail.md)|50|Hoàn thành theo ủy quyền|
|D14|[Phòng thủ](01-Gameplay/D14-Defense.md)|50|Hoàn thành theo ủy quyền|
|D15|[Bản đồ](01-Gameplay/D15-WorldMap.md)|50|Hoàn thành theo ủy quyền|
|D16|[Liên minh](01-Gameplay/D16-Alliance.md)|50|Hoàn thành theo ủy quyền|
|D17|[Giao thương](01-Gameplay/D17-Trade.md)|50|Hoàn thành theo ủy quyền|
|D18|[Island Skin](01-Gameplay/D18-IslandSkin.md)|50|Hoàn thành theo ủy quyền|
|D19|[Vật phẩm](01-Gameplay/D19-Items.md)|50|Hoàn thành theo ủy quyền|
|D20|[Tiến trình](01-Gameplay/D20-Progression.md) · [chi tiết](01-Gameplay/D20-Progression-Detail.md)|50|Hoàn thành theo ủy quyền|
|D21|[Giao diện](03-Tech/D21-Interface.md) · [chi tiết](03-Tech/D21-Interface-Detail.md) · [cách đo](03-Tech/D21-Interface-Measurement.md)|50|Hoàn thành theo ủy quyền|
|D22|[Âm thanh](02-World-Art-Audio/D22-Audio.md)|50|Hoàn thành theo ủy quyền|
|D23|[Máy chủ](03-Tech/D23-Server.md) · [chi tiết](03-Tech/D23-Server-Detail.md)|50|Hoàn thành theo ủy quyền|
|D24|[Cân bằng](01-Gameplay/D24-Balance.md)|50|Hoàn thành theo ủy quyền|

## Quy ước trạng thái
- **Đã chốt:** quyết định có sẵn; lựa chọn mới nhất của người dùng ưu tiên nếu thay đổi.
- **Ủy quyền:** 603 quyết định do trợ lý chọn theo yêu cầu người dùng làm toàn bộ; không cần chọn lại A–E. Baseline được hiệu chỉnh khi playtest; không coi thông số mới là số đo thực tế.
- **Diễn giải:** cụ thể hóa lựa chọn thành cơ chế gameplay, không thêm thông số chính thức.
- **Triển khai/UI/kiểm thử:** đặc tả logic, thuật toán, tên dữ liệu và mockup phục vụ triển khai; đối chiếu repo, đo và kiểm thử trước áp dụng.
- **Cần kiểm chứng:** thông số cân bằng, nội dung chi tiết, art/audio, schema thực tế, hiệu năng và pháp lý theo khu vực.

Các đặc tả mở rộng D01/D08/D09/D10 được tái dựng từ tóm tắt quyết định hội thoại và checkpoint cũ; D11 từ hội thoại/tóm tắt. Không có bản chép nguyên văn đầy đủ mọi lượt và mọi mockup gốc. Các mô phỏng lịch sử có nhãn, không phải tài sản Unity cuối. Chưa đối chiếu toàn bộ Unity/DB, chưa kiểm thử Android.

## Tiếp tục triển khai
Đi theo [roadmap P0–P4 và release gates](01-Gameplay/D24-Balance.md) từ dưới lên: kiểm toán repo/schema hiện hành → nền dữ liệu/phiên/ledger/job → vòng đảo/rồng → công nghệ/map/PvE → phòng thủ/xã hội → tối ưu, playtest và phát hành có kiểm soát. [D23](03-Tech/D23-Server.md) chứa schema logic/API contract, kiểm thử và mục tiêu tải. Không có thay đổi code/schema/backend/APK trong lần hoàn thiện GDD. Không tự động phát sinh chi phí hoặc bật PvP/market khi chưa đạt gate.
