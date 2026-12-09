# Dravio Client (Unity) — khung giao diện P1

Bước code đầu tiên của client: khung UI P1 cốt lõi chạy bằng **dữ liệu giả**, chưa nối mạng, chưa có cảnh 3D. Bố cục chỉ theo [06-UX-UI](../Docs/GDD-2.0/06-UX-UI/README.md) và bàn giao [H01–H08](../Docs/GDD-2.0/06-UX-UI/handoff/README.md); kiến trúc theo [CLIENT_ARCHITECTURE](../Docs/GDD-2.0/03-Tech/CLIENT_ARCHITECTURE.md).

## Mở và chạy

1. Unity Hub → **Add project from disk** → chọn thư mục `Client/` (thư mục chứa `Assets/`, `Packages/`, `ProjectSettings/`). `ProjectSettings/ProjectVersion.txt` ghi Unity 6.3 LTS (6000.3.0f1); máy cài bản 6000.3.x khác thì chọn bản đó trong Hub. Lần mở đầu Unity sinh thêm các file `ProjectSettings/*.asset` và `.meta`: hãy commit chúng.
2. Mở scene trống bất kỳ rồi bấm **Play**. `Bootstrap` tự dựng camera đảo, đèn, EventSystem, 6 lớp UI và nạp kho giả. Kéo chuột để trượt, cuộn chuột để zoom.
3. Game view đặt khung ngang 1920 × 1080 (hoặc 2400 × 1080 để thử màn dài).

Thanh công cụ dev ở trên giữa, dưới hàng tài nguyên (chỉ Editor và bản dev; nút **Dev** dưới avatar ẩn/hiện thanh): **Đêm** (viền panel 1 dp mờ dần), **EN/VI**, **Chữ 100–200%**, **Mất mạng**, **Kiểm tràn chữ** (chạy cả vi và en, ghi chi tiết vào Console). Phím Esc = nút Back Android.

## Có gì trong bản này

| Phần | Nguồn spec | Ghi chú |
|---|---|---|
| Router 6 lớp L0–L5, `ScreenStack` tối đa 2 màn (màn thứ ba thay màn trên cùng, mở lại cùng màn thì pop về), một panel L2, `DialogQueue` một hộp mỗi lúc, toast tối đa 2, banner mạng | H01 §1, §6; UX01 §2.1 | Back: L4 đóng hộp → L3 pop → L2 đóng → hỏi thoát |
| HUD đảo K1: avatar + vòng XP, ô tài nguyên (tinh thể ẩn tới NC10), cột 5 nút phụ, 3 ô thợ, 4 nút tròn | H03 §1, UX08 B1 | Nút chưa mở thì ẩn, không để nút chết |
| Việc cần làm K2, sổ tài nguyên K6 | H03 §3–4, UX08 B3–B4 | Dòng theo thứ tự bảng, trống thì C-25 |
| Cảnh đảo 3D giữ chỗ với camera 2.5D: FOV 20°, nghiêng 50°, lưới thoi xoay 45°, không xoay; kéo để trượt, cuộn chuột / chụm hai ngón để zoom liên tục xa (cả đảo 64 × 64) · vừa (vùng đã mở 32 × 32, mặc định) · gần (Nhà chính ~40% màn); chạm nhà mở panel, chạm nền ở mức xa thì zoom vào | UX10 §2–3 | Khối màu thay mô hình, bóng đĩa, một đèn từ trên–trái; shader Standard + Sprites/Default của built-in pipeline |
| Công trình trên cảnh (khối 3D theo footprint, giàn giáo khi nâng, nhãn cấp và bong bóng thu hoạch bám theo nhà), panel công trình K2 tab Thông tin · Nâng cấp: đệm "có / sức chứa · Đầy lúc", Thu hoạch {n}, so sánh cấp, giá cần/có, yêu cầu Nhà chính, lý do khóa theo thứ tự NC thấp → không thợ → thiếu tài nguyên | H03 §1, §5; H02 §4.1; UX08 B1, B4 | 7 công trình P1, số cấp 1–12 chép từ `building_levels_release` / `hq_levels_release`; máy chủ giả chốt việc nâng khi tới giờ. Chưa có tab Chuyên môn, Di chuyển, Hủy việc |
| Danh mục xây K3 (tab Sản xuất · Rồng · Kho, thẻ cuộn ngang, sắp xây được → thiếu → khóa) và chế độ đặt công trình trên lưới 3D (khối bóng lục/đỏ theo ngón tay lệch 48 dp, lý do "Chồng lên …"/"Ngoài đảo", Xoay · Hủy · Đặt) | S24 §1–2, H03 §6–7, UX08 B6–B7 | Tab Trang trí/Đường ẩn vì chưa có catalog; chưa tự trượt camera khi kéo sát mép, chưa có lát đường và di chuyển nhà |
| Rồng trên cảnh (khối giữ chỗ màu hệ, cỡ theo tuổi, đứng cạnh công trình đang làm hoặc nghỉ quanh Nhà chính, huy hiệu một trạng thái ưu tiên) và panel rồng K2: tên · cấp · chip hệ, 3 chỉ số no/năng lượng/sức khỏe, việc hiện tại, Hồ sơ, Giao việc, Cho ăn | H04 §1–2, UX08 C1–C2, UX10 §2 | Chạm rồng trong bán kính 24 dp, bỏ qua ở mức toàn đảo. "Giao việc" khóa kèm lý do: `screen_actions` chưa có lệnh giao việc (không bịa endpoint) |
| Nhiệm vụ K3: tab Chính · Ngày · Tuần (chấm khi có cái nhận), "Làm mới sau {t}" theo 00:00 UTC / thứ Hai, thanh mốc ngày với rương, dòng 72 (loại · mô tả · "a/b" · tối đa 3 thưởng + "+n" · Nhận / Đi tới / Đã nhận), Nhận tất cả ({n}) khi ≥ 2 | S50, H05 §5, UX08 E1 | 100 nhiệm vụ chính + DAILY/WEEKLY/WEEKLY_MATERIALS sinh từ `quests.json`, `reward_tables.json`; chuỗi chỉ hiện nhiệm vụ chưa nhận đầu tiên, tối đa 3 dòng đang làm. Chưa có: tab Hành trình (S27), hộp thưởng bay C-18 (dùng toast), bảng tuần `proposal` và di vật họ |
| Hộp thư K3: tab Phần thưởng · Thông báo (số chưa đọc), danh sách trái 40% dòng 72 (chưa đọc đậm + chấm, "Còn {n} ngày" cảnh báo khi ≤ 3, "Chờ chỗ trống", đã nhận mờ cuối), chi tiết phải 60% với thưởng và Nhận 64; thư chờ chỗ khóa có lý do + "Tới Tổ rồng"; Nhận tất cả chỉ thư an toàn | S51, H06 §6, UX08 E3, UX09 §6 | Mở thư đánh dấu đọc ngay (mail.read). Ẩn tab Báo cáo (P3). Chưa có "Xóa thư đã nhận": `screen_actions` không có lệnh xóa |
| Túi đồ K3: tab dọc Tất cả · Kỹ năng · Tiến hóa · Nguyên liệu · Tăng tốc (chấm "Mới"), lưới ô 96 (cuộn kỹ năng gom một nhóm), "Sắp xếp: Loại/Số lượng/Mới", thẻ chi tiết với nguồn kiếm "Đi tới" và nút theo `use_action`; hộp Sử dụng tăng tốc W39 (− n + Tối đa, chọn việc, xem trước, "Dư … sẽ mất" + "Chỉ dùng đủ") | S52, H06 §7, UX08 E4, UX09 §3 | 73 vật phẩm P1 sinh từ `item_details.json` + `items.json`. Thẻ chi tiết 280 thay 560 cho vừa khung 768. Chưa có ô tìm, tab Trang bị trong túi |
| Cài đặt K3: 8 tab dọc (Âm thanh · Hiển thị · Trợ năng · Thông báo · Ngôn ngữ · Tài khoản · Hỗ trợ · Pháp lý), dòng 72, đổi có hiệu lực ngay và lưu PlayerPrefs; cỡ chữ/tương phản dựng lại UI giữ màn; gửi báo lỗi `UI_settings_report_bug`; chân trang phiên bản app + dữ liệu | S55, H06 §8, UX08 E6 | Âm lượng chỉnh bằng −/+ bước 10 (chưa kéo thanh); chưa có màn Tài khoản (S56), FAQ/cộng đồng/trang pháp lý chưa có URL nên khóa có lý do; tùy chọn thông báo chưa đồng bộ máy chủ (`account.notification_prefs` chưa có lệnh) |
| PvE K3: bản đồ 20 màn (đường rắn 5 × 4, nút 64, trạng thái đã thắng/kế tiếp/mở/khóa kèm lý do), thẻ màn 280 (kẻ địch, gợi ý không bắt buộc, điều kiện thắng, thưởng lần đầu/lặp 3 lượt/ngày, "thua không mất gì"); chuẩn bị 5 ô Trước/Sau, hàng chọn kèm một lý do không dùng được, khắc chế ▲▼, chiến thuật đổi vòng, Điền đội lần trước; kết quả là hộp L4 với nút theo trường hợp; gửi `UI_pve_resolve` | S40, S41, S43, UX08 D1/D2/D4 | Chưa có màn xem trận S42: biên nhận về là hiện kết quả như khi bấm Bỏ qua; máy chủ giả tính thắng thua bằng điểm cấp × khắc chế, không phải luật trận thật |
| Ấp trứng K5: thanh trên Sở hữu · Hoạt động · Kho trứng; 1 ô ấp P1 (trống / đang ấp với đếm ngược / đã nở + Nhận rồng); kho trứng ô 64 sắp Mới nhất · Độ hiếm · Ấp nhanh nhất, trứng lai hiện "?"; thẻ trứng (độ hiếm bằng chữ, nguyên tố, cỡ, họ, thời gian ấp H02 §4.6, nguồn); Ấp khóa khi owned + đang ấp đầy, active đầy chỉ báo rồng vào khu bảo tồn; hộp rồng nở L4 (Mới trong Codex, Xem hồ sơ, Về đảo); gửi `UI_hatch_start`, `UI_hatch_claim` | S36, S39, H04 §7, UX09 §2, ROSTER_V1 | Chưa có hoạt cảnh nở (chờ art); chưa có Đặt tên (thiếu thao tác `UI_dragon_rename`); chưa có Tăng tốc ấp (chưa có thao tác tăng tốc cho việc ấp); xem trước tính tại chỗ, chưa gọi `UI_hatch_preview`; chưa lọc theo họ/nguyên tố; tên họ chỉ có tiếng Việt trong dữ liệu |
| Lai tạo K5: ô Bố · + · Mẹ 144 × 168, ứng viên mờ + một lý do (chưa trưởng thành · bận · cần nghỉ · đói · mệt · sức khỏe · huyết thống gần), chọn một bên thì chỉ hiện cùng họ; dự báo loài con ("???" nếu chưa có trong Codex), độ hiếm con, nguyên tố con, câu "không đảm bảo", giá (thiếu thì đỏ + ×), thời gian, hồi phục; hộp xác nhận giá → `UI_breed_confirm`; lai xong trứng (chưa lộ loài) vào ô đã giữ | S37, H04 §8, D07-Detail §4 | Dự báo tính tại chỗ từ breeding.json/genetics_rules, chưa gọi `UI_breed_preview`; độ hiếm con là bảng Phổ thông dời theo bậc TB (giả); chưa có chip gen đã biết (chưa có màn gen); chưa lọc giới tính/nguyên tố; chưa có lối vào từ hồ sơ rồng (tab Gen chưa dựng), hiện mở từ nhiệm vụ |
| Kỹ năng K5: 5 ô trang bị (ô khóa ghi "Mở ở cấp n"), lưới đã học (tối đa 8) + ô Học viền đứt; thẻ chi tiết hiện tại → cấp kế (hiệu ứng, hồi chiêu), loại, ngữ cảnh Chiến đấu/Công việc, nguồn; Trang bị/Tháo gửi cả danh sách ô `UI_skills_equip`; hộp học cuộn `UI_skills_learn` (100%, không tự trang bị); nâng cấp tốn sách cố định `UI_skills_upgrade`; lối vào từ tab Kỹ năng và tab Gen (Lai tạo) của hồ sơ rồng | S34, H04 §5, D10-Detail | Chưa có so sánh 2 cột (giữ để so), kéo thả đổi ô, giảng dạy (đề xuất), mẫu ô Chiến đấu/Lao động; chưa gọi `UI_skills_preview`; biểu tượng kỹ năng là khối màu chờ art |
| Codex K3: "Đã mở a/30 loài", lưới nhóm theo họ, 4 trạng thái (chưa biết bóng "???" không lộ tên/nguyên tố · đã thấy · từng sở hữu "Đã thả" · đang có "×n"), lọc Họ/Nguyên tố, thẻ chi tiết theo trạng thái (nơi gặp, sở trường, Xem rồng); gợi ý nơi gặp chỉ khi màn PvE đã mở | S53, H05 §8 | Tab Tiến hóa ẩn (hồ sơ phát hành tắt tiến hóa); mốc thưởng Codex chưa có thao tác nhận `UI_codex_claim` nên chưa dựng; chưa có lore (dữ liệu chưa có khóa `dragon.<id>.lore`); Xem rồng mở danh sách rồng chưa lọc theo loài; lọc độ hiếm bỏ vì mọi loài P1 đều Phổ thông |
| Trang bị K3: 3 ô dọc Tấn công/Phòng thủ/Hỗ trợ (ô khóa "Mở ở cấp n"), lưới túi lọc theo ô (nhãn "Đang mặc: {rồng}"), thẻ so sánh Đang mặc/Món chọn + dòng "Tấn công rồng a → b ▲▼"; Mặc/Tháo `UI_gear_view_equip`/`UI_gear_view_unequip` (món ở rồng khác hỏi "Tháo từ … và mặc cho …?" trước); tab Bộ 1/2/3 `UI_gear_view_preset_apply` (món mất thì ô trống); hộp cường hóa W32 (trước/sau, giá vàng + đá, số dư sau, tỷ lệ, "Đã trượt k lần · chắc chắn thành sau m lần nữa") `UI_gear_view_enhance`; trống: "Trang bị kiếm từ PvE" + Tới PvE; lối vào từ tab Trang bị của hồ sơ rồng | S35, H04 §6, D05-Detail §9 | Xem trước cường hóa tính tại chỗ, chưa gọi `UI_gear_view_enhance_preview` (preview_id giả "local"); menu ⋯ chưa hiện: khảm ngọc và nâng độ hiếm là P2, phân rã thiếu thao tác `UI_gear_salvage`; chưa có chỉ số phụ/ô khảm (món P1 không có); lưới 3 cột 88 thay 120 cho vừa khung 768; tên trang bị chỉ có tiếng Việt trong dữ liệu (bản en dùng chung); chưa lọc/sắp xếp |
| Chế tạo K3: tab trạm đã xây (Nhà chính · Tổ rồng), lọc Tất cả · Làm được · Trang bị · Vật phẩm, dòng công thức 72 ("● Làm được ×n" / "Cần Nhà chính n"); thẻ công thức: ô đầu ra 96, độ hiếm, chỉ số chính, dòng cố định/ngẫu nhiên, nguyên liệu "cần · có" (thiếu: đỏ ✕ "thiếu n", chạm → nguồn kiếm), bộ chọn − ×n + Tối đa (≤ batch_max và số làm được); Chế tạo → hộp xác nhận → `UI_craft_confirm`; lối vào từ panel Nhà chính/Tổ rồng (nút Chế tạo) và túi đồ ("Dùng để chế tạo") | S28, H05 §9 | Xem trước tính tại chỗ, chưa gọi `UI_craft_preview` (preview_id giả "local"); chưa có nút "Mặc cho rồng" sau khi chế tạo trang bị (chưa rõ chọn rồng nào); chưa có hiệu ứng lóe ô đầu ra; tên công thức chưa có trong gói bản địa hóa nên hiện tên đầu ra; thẻ phải 320 thay 224 (H01 K3) cho đủ chỗ nguyên liệu |
| Hành trình đảo K3: trái 5 thẻ chương 88 (✓ xong, mờ "Gợi ý Nhà chính n" nhưng vẫn mở được), phải đầu chương (chân dung NPC 96 giữ chỗ, tên, tóm tắt) + 5 dòng nhiệm vụ 72 (khóa "Sau: …" · thanh + Đi tới · Nhận · ✓), tính cả việc đã làm trước; bong bóng thoại ≤ 60 ký tự, chạm để qua; Nhận `UI_story_claim` không hộp xác nhận (S27 §5 chốt), hết chương thì báo "Hết chương n" và sang chương kế; lối vào từ tab "Hành trình" của màn Nhiệm vụ | S27, H05 §7 | Chữ cốt truyện (tên, tóm tắt, thoại) chỉ có tiếng Việt trong dữ liệu; chưa có chân dung NPC (chờ art); chưa có dòng Việc cần làm "Hành trình có thưởng" và chưa cộng vào huy hiệu Nhiệm vụ HUD; "Hết chương" là toast thay thẻ 1,5 giây; kho đầy khi nhận chưa chuyển hộp thư |
| Đàn rồng K3 lưới, hồ sơ rồng K4 | H04 §2–3, S32, DRAGON_DISCLOSURE_V1 | Mặc định Đơn giản; "Chi tiết rồng" sau tutorial_done, 5 tab dọc (Tổng quan đã dựng, 4 tab còn lại để bước sau) |
| Token màu/chữ/khoảng cách, panel `#1E2A33` α 0,92, viền đêm 1 dp `#B8C2C9` α 0,45 | UX05 §1 | Một chỗ duy nhất: `UI/Theme/Theme.cs` |
| `CommandBus` + máy chủ giả: chờ biên nhận mới đổi số dư, cùng request_id trả cùng biên nhận, lỗi theo `error_catalog` | H01 quy tắc vàng 2 | Thay bằng ApiClient khi có Network |
| Ảnh chân dung runtime: 1–2 ảnh/frame, cache LRU bộ nhớ + đĩa | Quyết định đã chốt; UX10 | Ảnh giữ chỗ; codec PNG tạm (UX10 chốt WebP/ETC2) |
| `UxId` = mã UX08 trên node lá, kiểm tràn chữ vi/en trên nút ≥ 48 dp | H08 §10, UX07 | |

Chưa làm (cố ý): mạng/Supabase Auth, catalog runtime, mô hình và art cảnh 3D, Addressables (`ui_core`, `island`, `dragons_<family>`, `combat`, `forms`), URP, các màn ngoài danh sách trên (mở sẽ hiện toast "chưa có trong bản khung"), mọi phần P2+.

## Cấu trúc

```
Assets/_Project/
  Core/      Dravio.Core   (không phụ thuộc Unity) Fmt, Loc, ScreenStack, DialogQueue, PortraitScheduler, LruIndex, đồng hồ
  Domain/    Dravio.Domain (không phụ thuộc Unity) kho trạng thái, view-model H02 §5, presenter, dữ liệu giả
  UI/        Dravio.UI     theme, bộ thành phần uGUI dựng bằng code, router, các màn, công cụ dev
  App/       Dravio.App    Bootstrap
  Tests/     EditMode (logic) + PlayMode (UI theo UxId)
DotnetTests/ chạy test EditMode bằng dotnet, không cần Unity
```

Thành phần chỉ đọc view-model; không gọi mạng, không tự cộng trừ số dư. Mọi chữ hiển thị đi qua `Loc` (khóa `ui.btn.*` và `error.*` chép từ gói `ui-copy-and-errors-vi-en-v1`; các khóa còn lại là bản nháp, cần LQA và đưa vào gói bản địa hóa).

## Quyết định kỹ thuật trong bản khung

- **uGUI**, không UI Toolkit: D21-Detail chỉ định TextMeshPro, CLIENT_ARCHITECTURE nói SafeArea "từ Canvas gốc".
- **Dựng node bằng code** thay prefab để review được bằng diff khi chưa có art; khi có prefab/atlas thì thay trong `UI/Kit/Ui.cs`, view-model và `UxId` giữ nguyên.
- **Chữ tạm dùng font dựng sẵn của Unity** (legacy `Text`, đủ dấu tiếng Việt). D21.46 chốt TextMeshPro + font OFL atlas tĩnh; đổi ở một chỗ `Ui.Font`/`Ui.Text` khi font được duyệt.
- Canvas tham chiếu 768 × 432 dp, khớp theo chiều cao: 1 đơn vị UI = 1 dp.
- Input cũ (`Input.GetKeyDown`) cho Back; chưa thêm gói Input System.

## Kiểm tra

```bash
cd Client/DotnetTests && dotnet test     # 121 test logic Core/Domain
```

Trong Unity: Window → General → Test Runner → EditMode và PlayMode. Chưa chạy trong Unity Editor hay trên máy Android; mới kiểm biên dịch với thư viện tham chiếu UnityEngine và chạy test logic bằng dotnet.
