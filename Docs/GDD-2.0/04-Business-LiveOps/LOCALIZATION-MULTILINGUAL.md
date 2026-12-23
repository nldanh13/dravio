# Wings to Light — Đặc tả ngôn ngữ đa quốc gia (L10N 1.0)

**Ngày:** 2026-12-06. **Trạng thái:** đề xuất thiết kế, chưa triển khai bản dịch hoặc runtime. Bổ trợ [LOCALIZATION](LOCALIZATION.md), D21.41–42, D22.45, [S55](../06-UX-UI/screens/S55-settings.md), [H08](../06-UX-UI/handoff/H08-Cross-Cutting.md), D11.45–50, D17.29, [Chat](../08-Chat/README.md). Khi mâu thuẫn, DIR và quyết định GDD hiện hành ưu tiên. Tài liệu này không mở thêm quốc gia phát hành, không thay đổi flag P1–P4, quyền tài khoản, tiền tệ, giá, cân bằng hoặc quy định khu vực. Chỉ tiếng Việt và Anh thuộc phạm vi ra mắt đã thiết kế; chưa khẳng định hai bộ dịch đã đầy đủ.

## 1. Mục tiêu và phạm vi

Người chơi được chọn ngôn ngữ giao diện độc lập với quốc gia/khu vực, múi giờ, tài khoản và ngôn ngữ chat. Dùng cùng một game, cùng catalog, cùng IDs và luật máy chủ; không duy trì bản game riêng theo ngôn ngữ. Văn bản có thể dịch mà không sửa logic hay xây lại toàn bộ dữ liệu. Ngôn ngữ không thay đổi sức mạnh, tỷ lệ, số dư, EXP, tài sản hay quyền truy cập khu vực.

Phạm vi: HUD, cài đặt, tân thủ, rồng/gen/tiến hóa/kỹ năng, sinh học/cho ăn/trị thương, công trình, PvE/PvP, nghiên cứu, nhiệm vụ, kho, chế tạo, Shop/Chợ, thông báo, thư, lỗi, trợ năng, hướng dẫn, nội dung sự kiện, văn bản pháp lý/hỗ trợ và trang cửa hàng ứng dụng. Nội dung P2–P4 chỉ cần đủ bản dịch khi phase đó được mở. Không lồng tiếng dài trong alpha; tên do người chơi nhập và chat tự do không phải chuỗi bản dịch.

## 2. Danh mục ngôn ngữ đề xuất

Sử dụng tag BCP 47; tag locale là cấu hình trình bày, không phải quốc tịch. Danh sách 18 locale (2 nền + 16 ứng viên), gồm cả hai biến thể chữ Hoa và hai biến thể Tây Ban Nha. Sắp xếp lộ trình dự kiến dựa trên khả năng chuẩn bị nội dung và mở rộng thị trường, không phải kết quả nghiên cứu nhu cầu đã đo.

| Đợt | Locale | Tên tự gọi trên màn chọn | Tên tiếng Việt | Chữ / hướng | Trạng thái |
|---|---|---|---|---|---|
| A | vi-VN | Tiếng Việt | Tiếng Việt | Latin / LTR | Nền, chờ LQA |
| A | en-US | English | Tiếng Anh | Latin / LTR | Nền, chờ LQA |
| B | pt-BR | Português (Brasil) | Bồ Đào Nha (Brazil) | Latin / LTR | Ứng viên |
| B | tr-TR | Türkçe | Thổ Nhĩ Kỳ | Latin / LTR | Ứng viên |
| B | es-419 | Español (Latinoamérica) | Tây Ban Nha (Mỹ Latinh) | Latin / LTR | Ứng viên |
| B | id-ID | Bahasa Indonesia | Indonesia | Latin / LTR | Ứng viên |
| B | th-TH | ไทย | Thái | Thai / LTR | Ứng viên |
| C | ms-MY | Bahasa Melayu | Mã Lai | Latin / LTR | Ứng viên |
| C | fil-PH | Filipino | Filipino | Latin / LTR | Ứng viên |
| C | es-ES | Español (España) | Tây Ban Nha (Tây Ban Nha) | Latin / LTR | Ứng viên |
| C | fr-FR | Français | Pháp | Latin / LTR | Ứng viên |
| C | de-DE | Deutsch | Đức | Latin / LTR | Ứng viên |
| C | ja-JP | 日本語 | Nhật | Japanese / LTR | Ứng viên |
| C | ko-KR | 한국어 | Hàn | Hangul / LTR | Ứng viên |
| C | zh-Hans | 简体中文 | Trung giản thể | Han giản thể / LTR | Ứng viên |
| C | zh-Hant | 繁體中文 | Trung phồn thể | Han phồn thể / LTR | Ứng viên |
| D | ar | العربية | Ả Rập | Arabic / RTL | Ứng viên, cần RTL |
| D | hi-IN | हिन्दी | Hindi | Devanagari / LTR | Ứng viên, cần shaping |

Sau A, chọn từng locale theo dữ liệu người chơi, khả năng hỗ trợ, chất lượng bản dịch, font, kiểm duyệt và điều kiện phát hành. Không suy diễn hỗ trợ chữ Hoa là được phép phát hành ở mọi thị trường. Không bật locale chỉ vì đã có máy dịch. Có thể mở một locale UI mà chat tự do của ngôn ngữ đó vẫn khóa nếu chưa có kiểm duyệt thích hợp.

## 3. Chọn và đổi ngôn ngữ — S55

- Trước lần đăng nhập đầu: gói UI tối thiểu Việt/Anh kèm app; đọc ngôn ngữ máy, chuẩn hóa locale, chọn bản tương thích đã phát hành, nếu không có thì English. Cho đổi ngôn ngữ từ màn khởi động, không cần hoàn thành tutorial.
- Cài đặt → Ngôn ngữ: Theo thiết bị / danh sách locale khả dụng, tên tự gọi, tên bằng ngôn ngữ hiện tại, dấu chọn, dung lượng cần tải nếu chưa có, tiến độ, trạng thái offline/thử lại. Không dùng quốc kỳ thay cho ngôn ngữ. Các ứng viên chưa phát hành không hiện nút chọn.
- Lưu preference cục bộ theo D21.43; đề xuất đồng bộ riêng tùy chọn notification_locale lên máy chủ khi có tài khoản để gửi thông báo đúng ngôn ngữ, không bắt buộc đồng bộ UI giữa thiết bị. Máy mới mặc định theo máy; không thay region/shard, giờ UTC, tuổi hay quyền.
- Chọn → kiểm manifest/version/font/hash → tải vào staging nếu cần → validate → áp dụng nguyên tử gói chữ/font → cập nhật UI đang hiển thị và lưu preference. Không khởi động lại, không reset scene/job/timer/camera/đội hình. Giữ input do người chơi nhập, selection và vị trí cuộn theo ID; không reset tutorial.
- Nếu đang ở confirm mua/hủy/thả hoặc thao tác có hậu quả: giữ cùng quote/ID/số tiền, làm mới phần chữ, kiểm hạn quote; nếu đổi giá hoặc hết hạn yêu cầu preview lại theo luật cũ. Không phát sinh mutation do đổi ngôn ngữ.
- Offline chọn gói đã cache tương thích; nếu thiếu hoặc lỗi thì giữ ngôn ngữ đang dùng, báo lỗi trong gói cũ, cho thử lại. Không lưu preference mới khi chưa áp dụng xong.
- Không đổi ngôn ngữ tự động theo IP, địa điểm hoặc nội dung chat.

Wireframe (logic, chưa dựng asset):
```
[Cài đặt]    Ngôn ngữ / Language
( ) Theo thiết bị / System
(*) Tiếng Việt                         Đang dùng
( ) English                            Đã tải
( ) Português (Brasil)                 Tải gói
[Trạng thái / tiến độ tải / thử lại]
```
Dòng Portuguese chỉ xuất hiện sau khi locale được duyệt phát hành.

## 4. Cấu trúc dữ liệu và khóa

Đề xuất đường dẫn khi triển khai, chưa tạo pack thật:
```
Localization/
  manifest.json
  source/vi-VN.json
  packs/en-US.json
  packs/pt-BR.json
  glossary.json
  context.json
  qa/
```
Manifest: locale, native_name, direction, script, fallback, pack_version, content_version, schema_version, minimum_app_version, hash SHA-256, bytes, status, font_asset_ids, required_namespaces. Server/build chỉ cung cấp danh sách phiên bản được duyệt; client xác minh manifest đáng tin cậy, kích thước/hash và schema, tải HTTPS vào staging. Không cho pack ghi đường dẫn tùy ý, thực thi code hay nhúng HTML. Giữ gói tốt trước đó cho rollback; cache theo locale+version; không xóa bản đang dùng.

Key bất biến, không dùng bản dịch làm ID; giữ các khóa đã dùng trong D21/H08 thay vì đổi hàng loạt:

| Nhóm | Ví dụ |
|---|---|
| UI | ui.hud.harvest_all, ui.settings.language |
| Lý do khóa | ui.reason.FEATURE_LOCKED |
| Catalog | dragon.DRG_002.name, item.ITM_001.name, building.BLD_001.name |
| Tiến hóa/skill/gear | evolution.<id>.name, skill.<id>.desc, gear.<id>.name |
| Research/quest | research.<id>.name, quest.<id>.desc (ID thực từ catalog) |
| Shop | shop.SHOP_SKILL_BOOK.name, shop.<offer_id>.description |
| Lỗi | error.<ERROR_CODE> |
| Thông báo/thư | notification.hatch_complete, mail.<template_id>.body |
| Chat nhanh | chat.quick.<id> |
| Trợ năng | a11y.<ux_id>.label |

Mỗi key chứa message, context, placeholder schema, giới hạn bố cục/ghi chú, source_revision, translation_status (draft/reviewed/approved/obsolete). Không nhập ID giả từ ví dụ vào catalog. Tên bản gốc từ name_vi; nếu có name_en trong dragon_profiles thì tận dụng nhưng duyệt thuật ngữ. Dữ liệu release không thêm giá/số lượng vào string cố định; giá, thời gian, odds, level, cap và số lượng lấy từ máy chủ/catalog để format, không dịch thành số khác.

Ví dụ record Việt:
```json
{"key":"ui.shop.purchase_confirm","message":"Mua {count} {item_name} với giá {price} {currency_name}?","params":{"count":"integer","item_name":"text","price":"formatted_integer","currency_name":"text"},"context":"Hộp xác nhận Shop; giá đầy đủ từ quote, không rút gọn","status":"draft"}
```
Bản Anh cùng key: "Buy {count} {item_name} for {price} {currency_name}?" Đây là mẫu kỹ thuật; khi item có biến thể số ít/số nhiều, resolver phải chọn dạng đúng hoặc dịch cả câu theo plural, không mặc định nối s.

## 5. Resolver, định dạng và fallback

- Locale canonicalization theo BCP 47; alias hệ điều hành có mapping rõ (vi→vi-VN, en→en-US, pt-BR→pt-BR; es-MX→es-419, es-ES→es-ES, zh-CN/zh-SG→zh-Hans, zh-TW/zh-HK→zh-Hant; ưu tiên script được chỉ định rõ). Không tự thay chữ Hoa giữa hai script như fallback; không coi pt-PT và pt-BR đồng nhất. Chỉ chọn locale đã được duyệt; nếu không khớp mapping, về en-US.
- Chuỗi fallback cho key thông thường: locale đang dùng → English đã duyệt → Vietnamese gốc → câu lỗi chung trong gói core. Catalog chưa dịch được có thể về name_vi ở môi trường dev theo H08, nhưng là thiếu coverage ở release. Không hiện khóa thô hoặc placeholder chưa thay. Lỗi giao dịch quan trọng, xác nhận, quyền riêng tư và pháp lý phải có bản duyệt đúng locale trước mở; nếu thiếu khi chạy, dùng ngôn ngữ dự phòng an toàn cho lỗi, khóa thao tác nhạy cảm nếu không thể giải thích rõ. Không dịch tự động điều khoản trong runtime.
- Dùng thư viện định dạng locale tương thích CLDR/ICU; message template với named args, plural/select theo ngôn ngữ, không ghép fragment bằng code. Kiểm parse template và arg schema từng branch; escape input người chơi, không chèn rich text tùy ý.
- Đếm ngược từ server timestamp/clock offset, duration độc lập timezone. Giờ/ngày trình bày theo locale và giờ địa phương; hiển thị rõ reset 00:00 UTC và ngày địa phương tương ứng, không đổi reset. Không đổi lịch tuần từ locale; UTC là luật máy chủ.
- Tài nguyên luôn integer; hiển thị đầy đủ trong confirm/receipt/kho, HUD mới rút gọn làm tròn xuống theo H08. Số compact K/M giữ quy ước hiện tại, dùng ký hiệu thập phân theo locale; quy tắc 万/億 nếu muốn mở là đề xuất riêng, không tự đổi. Không parse text hiển thị làm giá; nhập quantity dạng số có validate integer và miền giá trị; máy chủ xác nhận lại.
- Ví dụ 1.234.567 (vi-VN), 1,234,567 (en-US), 1.234.567 (de-DE), 1 234 567 (fr-FR); số hiển thị thực theo thư viện/phiên bản. Đơn vị tài nguyên dịch, không quy đổi tỷ giá. Khi tiền thật được duyệt riêng, giá hiển thị từ nền tảng, không tự đặt giá theo locale.
- Tên người chơi/rồng tự đặt giữ nguyên, hiển thị bidi isolation, giới hạn theo grapheme và luật an toàn; không dùng như key, không biến đổi ID hoặc tự dịch.

## 6. Thuật ngữ gốc Việt–Anh (mẫu cần duyệt)

| Thuật ngữ | English | Ghi chú |
|---|---|---|
| Vàng | Gold | resource gold |
| Thức ăn | Food | một tài nguyên duy nhất |
| Gỗ | Wood | wood |
| Đá | Stone | stone |
| Tinh thể | Crystal | crystal, khác Bụi tinh thể |
| Kim cương | Diamond | diamond |
| Nhà chính | Headquarters | HQ ở chỗ hẹp |
| Nông trại | Farm | công trình |
| Học viện | Academy | nghiên cứu |
| Nhà trị thương | Healing Sanctuary | module ứng viên tắt |
| Rồng Mộc | Wood Dragon | cần đối chiếu name_en chính thức |
| Sức khỏe | Health | sinh học, không phải Combat HP |
| Độ no | Hunger meter | mô tả rõ điểm cao là no; ưu tiên thuật ngữ Satiety nếu glossary duyệt |
| Năng lượng | Energy | sinh học |
| Tiến hóa | Evolution | không phải cấp |
| Lai giống | Breeding | không dùng mating ở UI trẻ em |
| Cường hóa | Enhancement | khác nâng độ hiếm |
| Chế tạo | Crafting | recipe |
| Nghiên cứu | Research | Học viện |
| Shop / Cửa hàng | Shop | hệ thống |
| Chợ | Market | giữa người chơi |
| Sách kỹ năng | Skill Book | ITM_001 |
| Đá mài | Whetstone | ITM_019 |
| Đá cường hóa | Enhancement Stone | ITM_088 |
| Bụi tinh thể | Crystal Dust | ITM_018 |
| Tinh hoa tiến hóa | Evolution Essence | ITM_007 |

Glossary chính thức và name_en catalog thắng mẫu trên nếu khác; chọn một tên sau review, tái sử dụng thống nhất. Tên độ hiếm theo UX05/Glossary; không đổi thứ tự Common → Uncommon → Rare → Epic → Legendary → Mythic → Primordial. Văn phong rõ ràng, ngắn, không gây áp lực, dịch nghĩa tên rồng tự nhiên theo LORE. Bản dịch không thêm lợi ích/điều kiện/khuyến mãi không có trong nguồn.

## 7. Font, layout và trợ năng

Nhóm font ứng viên: Latin mở rộng (đủ dấu Việt/Thổ), Thai (dấu xếp đúng), Japanese/Korean/Han giản-phồn (glyph theo script/ngôn ngữ), Arabic (joining, bidi), Devanagari (shaping). Chọn font có license nhúng và kiểm chứng trên renderer thực, không mặc định font Latin hỗ trợ hết. Dùng font fallback theo locale, atlas theo nhóm chữ, tải tùy chọn; cache không phụ thuộc region. Không gửi font hoặc pack cần thiết sang mạng khi chưa xác nhận tải. Kiểm tra thiếu glyph, dấu bị cắt, ligature, line breaking Thai/CJK không phụ thuộc khoảng trắng, combining marks, ký tự emoji được phép và văn bản trộn RTL/LTR.

Thiết kế chịu +30% độ dài theo D21; dùng pseudolocale +30–50%, 100/125/150/200% text scale, reflow hoặc cuộn thay vì thu nhỏ dưới giới hạn trợ năng. Vùng chạm ≥48 dp, cách ≥8 dp, nút chính 64 dp, label và số giá không cắt. Mỗi biểu tượng có a11y label dịch; screen reader phát locale phù hợp. RTL mirror menu, tab, layout logic start/end, chevron điều hướng; không mirror bản đồ tọa độ, cảnh 3D, số giá, icon hướng gameplay, tiến trình trận nếu làm sai nghĩa. Kiểm tra Arabic mixed digits, Latin tên người dùng, dấu câu và chiều đọc. RTL/Indic là gate riêng, chưa tuyên bố hỗ trợ renderer.

Ngân sách pack đề xuất: text core mỗi locale ≤1 MB nén, tải font/asset chữ tách riêng có kích thước hiển thị, không tự preload toàn bộ 18 locale. Đo trên thiết bị mục tiêu; font nặng có thể vượt ngân sách và cần phân nhóm, không cắt glyph tùy tiện. Không dùng ảnh chứa chữ cho nội dung thay đổi thường xuyên; asset chữ tĩnh có variant và alt text.

## 8. Chat, thông báo, hỗ trợ và khu vực

- Tách ui_locale, chat_language, region_policy, timezone, notification_locale. UI locale không cấp quyền vào phòng, đổi shard, giảm kiểm duyệt, hoặc thay giới hạn tuổi. Giữ CH01–CH06, vi/en moderation hiện có; mở chat tự do ngôn ngữ mới chỉ khi có lọc/đội hỗ trợ, báo cáo, kiểm thử và quyền vùng tương ứng. Chưa đạt thì dùng tin nhanh nếu luật vùng cho phép.
- Tin nhanh/hệ thống lưu template ID+args và hiện theo locale người nhận. Nội dung chat do người dùng nhập giữ nguyên, không gửi sang dịch vụ dịch ngoài, không tự dịch; dịch chat trực tiếp nếu có là tính năng riêng cần duyệt privacy/moderation.
- Push/email/inbox dùng template version và locale đã chọn hợp lệ; giữ giờ yên lặng/cap, không gửi lặp khi đổi ngôn ngữ. Thông báo lịch sử không đổi nội dung receipt; render từ key/args phù hợp version hoặc snapshot gốc khi cần đối soát.
- Hỗ trợ người chơi và pháp lý theo ngôn ngữ/khu vực được phê duyệt; tách locale khỏi policy; bản điều khoản phải đúng khu vực/phiên bản và có duyệt của người phụ trách. Cửa hàng ứng dụng dùng bản mô tả, screenshot text và từ khóa đã duyệt, không dịch claim vượt chức năng hiện tại.

## 9. Pipeline dịch và gate phát hành

1. Trích toàn bộ key từ UI/catalog/error/template đang bật; tạo report nguồn, duplicate, missing và orphan. Gán context ảnh/chức năng, glossary và tham số.
2. Người viết khóa nguồn Việt trước release 1 tuần theo LOCALIZATION; thay nội dung thì bump source_revision, đánh dấu bản dịch cũ cần duyệt; không đổi ID.
3. Dịch từng locale, người bản ngữ duyệt; AI/máy dịch chỉ làm nháp, không tự commit bản dịch đã duyệt. Không đưa chat/dữ liệu người chơi vào công cụ dịch.
4. CI validate JSON, Unicode, duplicate, namespace, tham số/type/plural, tham chiếu catalog, không key thô, format giá, font coverage và manifest compatibility; build pseudolocale. Kiểm thuật ngữ, không dịch ID, markup allowlist, kiểm link nội bộ.
5. LQA trên thiết bị thực, chụp các trạng thái screen: tân thủ, lỗi/mất mạng, Shop, Chợ, chuyển ngôn ngữ trong transaction, chữ 200%, chữ RTL/Thai/CJK/Indic. Duyệt ngôn ngữ bởi reviewer và kỹ thuật. Không bật nếu thiếu một gate.
6. Release gói có version, rollback tương thích, không đổi game balance. Theo dõi missing-key aggregate (key/locale/version, không log text người dùng), pack download failure, font miss, layout overflow, hỗ trợ và tỷ lệ chọn locale. Không tự bật dựa trên analytics.

Gate đề xuất: 100% key bắt buộc của phase bật (bao gồm lỗi, xác nhận và pháp lý), 0 lỗi nghiêm trọng về giá/quyền/giao dịch, 0 placeholder/schema lỗi, 0 glyph thiếu trong tập test, 0 cắt chữ ở nút bắt buộc, kiểm offline và rollback pass. 100% danh mục khả dụng có tên/mô tả duyệt. Không chấp nhận fallback như bằng chứng dịch hoàn chỉnh. LQA checklist theo locale phải có người duyệt và build/config version.

| ID | Ca kiểm thử | Kết quả yêu cầu |
|---|---|---|
| L01 | Máy vi/en và locale không hỗ trợ | chọn gói khả dụng, English dự phòng |
| L02 | Đổi locale khi đang xây/ấp/điều trị | thời điểm kết thúc và tài sản không đổi |
| L03 | Đổi locale khi mở Shop quote | giá/qty/quote giữ nguyên; hết hạn thì preview lại |
| L04 | Mất mạng giữa tải / hash sai | giữ pack cũ, không hỏng preference |
| L05 | Cache offline, restart và đổi thiết bị | chọn đúng pack; không ảnh hưởng login |
| L06 | Template thiếu arg, duplicate, plural sai | CI fail |
| L07 | 0/1/2/5/11/100 và số lớn | plural/format đúng, số server không đổi |
| L08 | Reset UTC, DST, timezone khác | countdown/giới hạn không đổi |
| L09 | Pseudo +50%, text 200%, safe area | không mất nút, reflow/scroll |
| L10 | Thai/CJK/Arabic/Indic, trộn tên Latin | glyph/shaping/bidi và hitbox đúng |
| L11 | Gói mới không tương thích hoặc rollback | giữ app hoạt động với gói core |
| L12 | Locale mới chưa có moderation | chat tự do không được mở trái gate |
| L13 | Đổi locale khác region | không né quyền, tuổi, phí hoặc pháp lý |
| L14 | Thư, tin nhanh, push | đúng template ngôn ngữ người nhận, không gửi lặp |
| L15 | Catalog source name thay đổi | translation stale, yêu cầu duyệt |
| L16 | Thiếu chữ pháp lý/confirm | chặn release/nhạy cảm, không commit bất ngờ |

## 10. Phạm vi công việc sau duyệt

Tạo manifest và danh mục key thực tế từ GCD/GSD/UX; chuẩn hóa vi-VN và en-US, mapping catalog, glossary bản chính, screen/context, gói font và pipeline CI; triển khai resolver/setting/push, kiểm 16 ca trên. Sau A, chọn B/C/D theo dữ liệu. Các con số ngân sách, 18 locale, đợt mở và thiết kế package là đề xuất, không phải chức năng đã tích hợp. Không tạo 18 bộ dịch giả, không cam kết thị trường phát hành hoặc triển khai tự động.

## LORE_IDENTITY_V1
Tên loài en có thể là coined nature-inspired name + subtitle dễ hiểu; giữ catalog ID/key bất biến, tên hiện tại là fallback. LQA với nhóm en trước rollout, kiểm trùng nhãn hiệu/game và cách phát âm; chưa đổi tên chính thức. Xem [LORE](../02-World-Art-Audio/LORE.md).

## ERROR_L10N_V1 / research keys
112 error codes có `message_key`, vi/en draft, parameter_keys và alias kiểm tra; canonical `research.TEC_###.name`/description, giữ legacy IDs. Không coi draft là LQA approved hay dịch toàn game. [Đặc tả](../00-Product/GAMEDATA-SCHEMA-V2.md).
