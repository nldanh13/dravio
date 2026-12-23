# Skin giao diện: slot, bảng màu và kiểm duyệt art

Tệp này sinh từ `Core/Skin/SkinCatalog.cs`, đừng sửa tay. Chạy `DRAVIO_WRITE_SKIN_DOC=1 dotnet test` trong `Client/DotnetTests` để sinh lại.

## Cách hoạt động

- Màn chỉ gọi slot (ví dụ `button.primary`), không biết ảnh cụ thể. Thiếu art thì game vẽ hình tạm bằng code.
- Một skin là thư mục `Client/Assets/_Project/Resources/Skins/<id>/` gồm `skin.txt` và các PNG đặt tên đúng mã slot (`icon.res.gold.png`).
- Thêm id skin vào `Resources/Skins/index.txt` để hiện trong nút Skin của thanh Dev.
- **Kiểm duyệt:** game chỉ dùng ảnh có dòng `approve` (người duyệt, ngày, kích thước khớp); ảnh chưa duyệt hoặc sai cỡ thì dùng hình tạm. `node Client/tools/check-skins.mjs` (chạy trong CI) còn so SHA-256: ảnh sửa sau khi duyệt hoặc chưa duyệt làm CI đỏ, nên art chưa duyệt không vào được main.
- Quy trình duyệt: người làm art thêm PNG → người duyệt xem ảnh trong game (nút Skin) → chạy `node Client/tools/check-skins.mjs --suggest <tên>` để lấy dòng `approve` → dán vào `skin.txt` trong cùng PR.
- Ảnh được phép ở 1×, 2× hoặc 3× kích thước slot. Khung 9-slice đặt border trong Sprite Editor đúng `border × hệ số`.
- Thanh Dev có nút "Slot" hiện tên slot trên mọi chỗ thay được, và nút "Skin" đổi skin rồi dựng lại giao diện.
- **Model 3D** (slot `model.*`): tệp `<slot>.fbx` cùng thư mục skin. Dòng duyệt ghi số tam giác LOD0 thay cho kích thước: `approve model.dragon.FAM_001 = sha256:<64 hex> tris:4210 by:<người duyệt> on:2026-12-11`. Game đếm tam giác lúc nạp; chưa duyệt, đổi số tam giác hoặc vượt ngân sách thì dùng mô hình dựng bằng code, và log ghi số tam giác đếm được để điền dòng duyệt. Game tự co giãn đều model theo cỡ ở bảng dưới; clip có tên kết thúc bằng `idle`, `work` (rồng) hoặc `hammer` (thợ xây) được phát trên đảo.

## skin.txt

```
name = Tên skin
color.brand = #F2C94C
tint.button.primary = #FFFFFF
approve icon.res.gold = sha256:<64 hex> 64x64 by:<người duyệt> on:2026-12-09
```

## Bảng màu

- `color.bg.panel`
- `color.bg.raised`
- `color.bg.scrim`
- `color.text.primary`
- `color.text.secondary`
- `color.text.tertiary`
- `color.text.on_brand`
- `color.text.on_scene`
- `color.brand`
- `color.success.bg`
- `color.success.text`
- `color.danger.bg`
- `color.danger.text`
- `color.warning`
- `color.info`
- `color.placeholder`
- `color.selected`
- `color.reward`
- `color.waiting`
- `color.skeleton`
- `color.unknown`
- `color.npc`
- `color.night`
- `color.down`
- `color.battle.bg`
- `color.battle.enemy`
- `color.boot.bg`
- `color.frame.wood`
- `color.frame.wood_dark`
- `color.frame.plank`
- `color.frame.lip`
- `color.frame.paper_warm`
- `color.button.edge`
- `color.backdrop.sea`
- `color.hatch.light`
- `color.quest.collect`
- `color.quest.build`
- `color.quest.dragon`
- `color.quest.pve`
- `color.quest.other`
- `color.item.skill`
- `color.item.evolution`
- `color.item.material`
- `color.item.speedup`
- `color.item.other`
- `color.res.gold`
- `color.res.food`
- `color.res.wood`
- `color.res.stone`
- `color.res.crystal`
- `color.res.diamond`
- `color.building.BLD_001`
- `color.building.BLD_003`
- `color.building.BLD_004`
- `color.building.BLD_005`
- `color.building.BLD_006`
- `color.building.BLD_007`
- `color.building.BLD_008`
- `color.building.BLD_002`
- `color.building.BLD_009`
- `color.building.BLD_010`
- `color.building.BLD_011`
- `color.building.BLD_012`
- `color.building.BLD_013`
- `color.building.BLD_014`
- `color.building.BLD_015`
- `color.building.BLD_016`
- `color.building.BLD_017`
- `color.building.other`
- `color.world.sea`
- `color.world.shallow`
- `color.world.sand`
- `color.world.ground`
- `color.world.lawn`
- `color.world.sun`
- `color.world.ambient`
- `color.world.sky`
- `color.world.place_ok`
- `color.world.place_bad`
- `color.world.glow`
- `color.world.leaves`
- `color.world.egg`
- `color.world.select`
- `color.world.pole`
- `color.world.moon`
- `color.world.ambient_night`
- `color.world.sky_night`
- `color.world.window_glow`
- `color.world.foam`
- `color.world.heart`
- `color.world.smoke`
- `color.world.harvest_glow`
- `color.world.harvest_spark`
- `color.world.core.basalt`
- `color.world.core.gold`
- `color.world.core.frost`
- `color.world.core.alert`
- `color.world.core.protected`
- `color.world.core.jade`
- `color.world.ambient_sky`
- `color.world.ambient_equator`
- `color.world.ambient_equator_night`
- `color.world.ambient_ground`
- `color.world.ambient_ground_night`
- `color.world.fog`
- `color.world.fog_night`
- `color.world.detail_grass`
- `color.world.detail_grass_light`
- `color.world.detail_flower`
- `color.world.detail_petal`
- `color.world.detail_pebble`
- `color.world.mat.trim`
- `color.world.mat.door`
- `color.world.mat.window`
- `color.world.mat.stone`
- `color.world.mat.wood`
- `color.world.mat.straw`
- `color.world.mat.crop`
- `color.world.mat.leaf`
- `color.world.mat.gold`
- `color.world.mat.flag`
- `color.world.mat.metal`
- `color.world.mat.crystal`
- `color.world.mat.trunk`
- `color.world.mat.leaf2`
- `color.world.mat.bush`
- `color.world.mat.rock`
- `color.world.mat.flower`
- `color.world.mat.flower2`
- `color.world.drg.horn`
- `color.world.drg.eye`
- `color.world.hum.skin`
- `color.world.hum.hair`
- `color.world.hum.leader`
- `color.world.hum.leader_cape`
- `color.world.hum.builder`
- `color.world.hum.builder_pants`
- `color.world.hum.hat`
- `color.world.hum.tool`
- `color.world.hum.dark`
- `color.world.wall.BLD_001`
- `color.world.wall.BLD_003`
- `color.world.wall.BLD_004`
- `color.world.wall.BLD_005`
- `color.world.wall.BLD_006`
- `color.world.wall.BLD_007`
- `color.world.wall.BLD_008`
- `color.world.wall.BLD_002`
- `color.world.wall.BLD_009`
- `color.world.wall.BLD_010`
- `color.world.wall.BLD_011`
- `color.world.wall.BLD_012`
- `color.world.wall.BLD_013`
- `color.world.wall.BLD_014`
- `color.world.wall.BLD_015`
- `color.world.wall.BLD_016`
- `color.world.wall.BLD_017`
- `color.world.wall.other`
- `color.element.fire`
- `color.element.wood`
- `color.element.earth`
- `color.element.lightning`
- `color.element.water`
- `color.element.ice`
- `color.element.wind`
- `color.element.light`
- `color.element.dark`
- `color.rarity.Common`
- `color.rarity.Uncommon`
- `color.rarity.Rare`
- `color.rarity.Epic`
- `color.rarity.Legendary`
- `color.rarity.Mythic`
- `color.rarity.Primordial`
- `tint.<slot>`: màu nhân lên ảnh của slot (mặc định trắng)

## Font và cỡ chữ

Không bắt buộc; skin không khai báo thì giữ font tạm và cỡ chữ mặc định. Font để ở `Client/Assets/_Project/Resources/Fonts/` kèm giấy phép `OFL-<họ font>.txt`, phải đủ dấu tiếng Việt.

- `font.heading`: tên tệp font, không kèm đuôi
- `font.body`: tên tệp font, không kèm đuôi
- `font.body_bold`: tên tệp font, không kèm đuôi
- `size.title`: cỡ chữ sp, từ 12 đến 40
- `size.caption`: cỡ chữ sp, từ 12 đến 40
- `size.button`: cỡ chữ sp, từ 12 đến 40
- `size.card_name`: cỡ chữ sp, từ 12 đến 40

## Slot

| Slot | Loại | Cỡ 1× (px) | Border 9-slice | Dùng cho |
|---|---|---|---|---|
| `frame.panel` | Frame9 | 64 × 64 | 20 | Nền panel, hộp thoại, thẻ lớn (#1E2A33 α 0,92 khi chưa có art) |
| `frame.raised` | Frame9 | 48 × 48 | 12 | Thẻ/dòng nổi trên panel |
| `frame.chip` | Frame9 | 48 × 24 | 12 | Chip nhỏ (nguyên tố, trạng thái) |
| `frame.badge` | Frame9 | 20 × 20 | 10 | Huy hiệu số đỏ |
| `bar.track` | Frame9 | 32 × 12 | 6 | Rãnh thanh tiến độ |
| `bar.fill` | Frame9 | 32 × 12 | 6 | Phần đầy của thanh (nên trắng, game tô màu theo trạng thái) |
| `button.primary` | Frame9 | 96 × 64 | 12 | Nền nút primary |
| `button.secondary` | Frame9 | 96 × 48 | 12 | Nền nút secondary |
| `button.flat` | Frame9 | 96 × 48 | 12 | Nền nút flat |
| `button.icon` | Icon | 48 × 48 | — | Nền nút icon |
| `button.round` | Icon | 64 × 64 | — | Nền nút round |
| `button.danger` | Frame9 | 96 × 48 | 12 | Nền nút danger |
| `icon.res.gold` | Icon | 32 × 32 | — | Icon tài nguyên gold |
| `icon.res.food` | Icon | 32 × 32 | — | Icon tài nguyên food |
| `icon.res.wood` | Icon | 32 × 32 | — | Icon tài nguyên wood |
| `icon.res.stone` | Icon | 32 × 32 | — | Icon tài nguyên stone |
| `icon.res.crystal` | Icon | 32 × 32 | — | Icon tài nguyên crystal |
| `icon.res.diamond` | Icon | 32 × 32 | — | Icon tài nguyên diamond |
| `icon.element.fire` | Icon | 24 × 24 | — | Icon nguyên tố fire |
| `icon.element.wood` | Icon | 24 × 24 | — | Icon nguyên tố wood |
| `icon.element.earth` | Icon | 24 × 24 | — | Icon nguyên tố earth |
| `icon.element.lightning` | Icon | 24 × 24 | — | Icon nguyên tố lightning |
| `icon.element.water` | Icon | 24 × 24 | — | Icon nguyên tố water |
| `icon.element.ice` | Icon | 24 × 24 | — | Icon nguyên tố ice |
| `icon.element.wind` | Icon | 24 × 24 | — | Icon nguyên tố wind |
| `icon.element.light` | Icon | 24 × 24 | — | Icon nguyên tố light |
| `icon.element.dark` | Icon | 24 × 24 | — | Icon nguyên tố dark |
| `icon.hud.todo` | Icon | 32 × 32 | — | Icon nút HUD todo |
| `icon.hud.dragons` | Icon | 32 × 32 | — | Icon nút HUD dragons |
| `icon.hud.pve` | Icon | 32 × 32 | — | Icon nút HUD pve |
| `icon.hud.build` | Icon | 32 × 32 | — | Icon nút HUD build |
| `icon.hud.quest` | Icon | 32 × 32 | — | Icon nút HUD quest |
| `icon.hud.mail` | Icon | 32 × 32 | — | Icon nút HUD mail |
| `icon.hud.bag` | Icon | 32 × 32 | — | Icon nút HUD bag |
| `icon.hud.settings` | Icon | 32 × 32 | — | Icon nút HUD settings |
| `icon.hud.codex` | Icon | 32 × 32 | — | Icon nút HUD codex |
| `icon.hud.leader` | Icon | 32 × 32 | — | Icon nút HUD leader |
| `icon.hud.world` | Icon | 32 × 32 | — | Icon nút HUD world |
| `icon.tut.hand` | Icon | 72 × 72 | — | Bàn tay chỉ trong hướng dẫn, đầu ngón ở góc trên trái |
| `frame.rarity.Common` | Frame9 | 48 × 48 | 12 | Viền thẻ độ hiếm Common |
| `frame.rarity.Uncommon` | Frame9 | 48 × 48 | 12 | Viền thẻ độ hiếm Uncommon |
| `frame.rarity.Rare` | Frame9 | 48 × 48 | 12 | Viền thẻ độ hiếm Rare |
| `frame.rarity.Epic` | Frame9 | 48 × 48 | 12 | Viền thẻ độ hiếm Epic |
| `frame.rarity.Legendary` | Frame9 | 48 × 48 | 12 | Viền thẻ độ hiếm Legendary |
| `frame.rarity.Mythic` | Frame9 | 48 × 48 | 12 | Viền thẻ độ hiếm Mythic |
| `frame.rarity.Primordial` | Frame9 | 48 × 48 | 12 | Viền thẻ độ hiếm Primordial |
| `bg.screen` | Background | 768 × 432 | — | Nền chung màn L3 |
| `bg.screen.dragon_list` | Background | 768 × 432 | — | Nền riêng màn dragon_list |
| `bg.screen.dragon_profile` | Background | 768 × 432 | — | Nền riêng màn dragon_profile |
| `bg.screen.build_catalog` | Background | 768 × 432 | — | Nền riêng màn build_catalog |
| `bg.screen.quest` | Background | 768 × 432 | — | Nền riêng màn quest |
| `bg.screen.mail` | Background | 768 × 432 | — | Nền riêng màn mail |
| `bg.screen.bag` | Background | 768 × 432 | — | Nền riêng màn bag |
| `bg.screen.settings` | Background | 768 × 432 | — | Nền riêng màn settings |
| `bg.screen.pve` | Background | 768 × 432 | — | Nền riêng màn pve |
| `bg.screen.pve_prep` | Background | 768 × 432 | — | Nền riêng màn pve_prep |
| `bg.screen.hatch` | Background | 768 × 432 | — | Nền riêng màn hatch |
| `bg.screen.breed` | Background | 768 × 432 | — | Nền riêng màn breed |
| `bg.screen.skills` | Background | 768 × 432 | — | Nền riêng màn skills |
| `bg.screen.gear` | Background | 768 × 432 | — | Nền riêng màn gear |
| `bg.screen.genetics_view` | Background | 768 × 432 | — | Nền riêng màn genetics_view |
| `bg.screen.craft` | Background | 768 × 432 | — | Nền riêng màn craft |
| `bg.screen.story` | Background | 768 × 432 | — | Nền riêng màn story |
| `bg.screen.leader_profile` | Background | 768 × 432 | — | Nền riêng màn leader_profile |
| `bg.screen.account_view` | Background | 768 × 432 | — | Nền riêng màn account_view |
| `bg.screen.leader_create` | Background | 768 × 432 | — | Nền riêng màn leader_create |
| `bg.screen.battle_replay` | Background | 768 × 432 | — | Nền riêng màn battle_replay |
| `bg.screen.codex` | Background | 768 × 432 | — | Nền riêng màn codex |
| `bg.screen.progress` | Background | 768 × 432 | — | Nền riêng màn progress |
| `bg.screen.world_map` | Background | 768 × 432 | — | Nền riêng màn world_map |
| `bg.screen.dragon_growth` | Background | 768 × 432 | — | Nền riêng màn dragon_growth |
| `bg.screen.campaign` | Background | 768 × 432 | — | Nền riêng màn campaign |
| `bg.screen.battle_history` | Background | 768 × 432 | — | Nền riêng màn battle_history |
| `bg.screen.island_core` | Background | 768 × 432 | — | Nền riêng màn island_core |
| `bg.screen.account_delete` | Background | 768 × 432 | — | Nền riêng màn account_delete |
| `bg.screen.legal` | Background | 768 × 432 | — | Nền riêng màn legal |
| `illus.sys.force_update` | Illustration | 120 × 120 | — | Minh họa màn hệ thống force_update |
| `illus.sys.maintenance` | Illustration | 120 × 120 | — | Minh họa màn hệ thống maintenance |
| `illus.sys.session_replaced` | Illustration | 120 × 120 | — | Minh họa màn hệ thống session_replaced |
| `illus.sys.offline_full` | Illustration | 120 × 120 | — | Minh họa màn hệ thống offline_full |
| `illus.sys.takeover_required` | Illustration | 120 × 120 | — | Minh họa màn hệ thống takeover_required |
| `bg.boot` | Background | 768 × 432 | — | Nền tĩnh màn khởi động (boot) |
| `logo.dravio` | Illustration | 320 × 160 | — | Logo Dravio cao 160 trên màn khởi động |
| `portrait.leader.m` | Portrait | 248 × 312 | — | Thủ lĩnh mẫu nam |
| `portrait.leader.f` | Portrait | 248 × 312 | — | Thủ lĩnh mẫu nữ |
| `portrait.building.BLD_001` | Portrait | 112 × 112 | — | Ảnh công trình BLD_001 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_002` | Portrait | 112 × 112 | — | Ảnh công trình BLD_002 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_003` | Portrait | 112 × 112 | — | Ảnh công trình BLD_003 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_004` | Portrait | 112 × 112 | — | Ảnh công trình BLD_004 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_005` | Portrait | 112 × 112 | — | Ảnh công trình BLD_005 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_006` | Portrait | 112 × 112 | — | Ảnh công trình BLD_006 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_007` | Portrait | 112 × 112 | — | Ảnh công trình BLD_007 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_008` | Portrait | 112 × 112 | — | Ảnh công trình BLD_008 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_009` | Portrait | 112 × 112 | — | Ảnh công trình BLD_009 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_010` | Portrait | 112 × 112 | — | Ảnh công trình BLD_010 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_011` | Portrait | 112 × 112 | — | Ảnh công trình BLD_011 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_012` | Portrait | 112 × 112 | — | Ảnh công trình BLD_012 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_013` | Portrait | 112 × 112 | — | Ảnh công trình BLD_013 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_014` | Portrait | 112 × 112 | — | Ảnh công trình BLD_014 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_015` | Portrait | 112 × 112 | — | Ảnh công trình BLD_015 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_016` | Portrait | 112 × 112 | — | Ảnh công trình BLD_016 ở màn Xây và bảng công trình, nền trong suốt |
| `portrait.building.BLD_017` | Portrait | 112 × 112 | — | Ảnh công trình BLD_017 ở màn Xây và bảng công trình, nền trong suốt |
| `model.building.BLD_001` | Model | ≤ 5000 tam giác, vừa chân | — | Công trình BLD_001, vừa chân công trình |
| `model.building.BLD_003` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_003, vừa chân công trình |
| `model.building.BLD_004` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_004, vừa chân công trình |
| `model.building.BLD_005` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_005, vừa chân công trình |
| `model.building.BLD_006` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_006, vừa chân công trình |
| `model.building.BLD_007` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_007, vừa chân công trình |
| `model.building.BLD_008` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_008, vừa chân công trình |
| `model.building.BLD_002` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_002, vừa chân công trình |
| `model.building.BLD_009` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_009, vừa chân công trình |
| `model.building.BLD_010` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_010, vừa chân công trình |
| `model.building.BLD_011` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_011, vừa chân công trình |
| `model.building.BLD_012` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_012, vừa chân công trình |
| `model.building.BLD_013` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_013, vừa chân công trình |
| `model.building.BLD_014` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_014, vừa chân công trình |
| `model.building.BLD_015` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_015, vừa chân công trình |
| `model.building.BLD_016` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_016, vừa chân công trình |
| `model.building.BLD_017` | Model | ≤ 3000 tam giác, vừa chân | — | Công trình BLD_017, vừa chân công trình |
| `model.dragon.FAM_001` | Model | ≤ 4500 tam giác, 1.40 m | — | Rồng họ Lâm long (QWL), tuổi trưởng thành |
| `model.dragon.FAM_002` | Model | ≤ 4500 tam giác, 1.75 m | — | Rồng họ Dực long (QWG), tuổi trưởng thành |
| `model.dragon.FAM_003` | Model | ≤ 4500 tam giác, 2.31 m | — | Rồng họ Thạch long (HQD), tuổi trưởng thành |
| `model.dragon.FAM_004` | Model | ≤ 4500 tam giác, 1.96 m | — | Rồng họ Xà long (SRP), tuổi trưởng thành |
| `model.dragon.FAM_005` | Model | ≤ 4500 tam giác, 1.47 m | — | Rồng họ Vũ long (FBP), tuổi trưởng thành |
| `model.dragon.FAM_006` | Model | ≤ 4500 tam giác, 1.82 m | — | Rồng họ Hải long (AQD), tuổi trưởng thành |
| `model.hum.leader.m` | Model | ≤ 2500 tam giác, 0.90 m | — | Thủ lĩnh nam (rig HUM) |
| `model.hum.leader.f` | Model | ≤ 2500 tam giác, 0.90 m | — | Thủ lĩnh nữ (rig HUM) |
| `model.hum.builder` | Model | ≤ 2000 tam giác, 0.90 m | — | Thợ xây (rig HUM) |
| `portrait.species.{species_id}` | Portrait | 256 × 256 | — | Chân dung loài rồng (DRG_001…) |
