# C07–C26 — Nội dung gameplay

## C07–C08: nguyên tố, hiệu ứng, kỹ năng
[Elements](../../GameData/elements.json), [Statuses](../../GameData/statuses.json), [Skills](../../GameData/skills.json), [Combat rules](../../GameData/combat_rules.json). Skill không yêu cầu nguyên tố; skill ID không đổi khi tiến hóa. Cùng nhóm là sidegrade có khoảng cách, cooldown và mục tiêu khác nhau; cần benchmark để tránh skill vô nghĩa hoặc trội tuyệt đối.

| ID | Kỹ năng | Loại | Hiệu quả Lv1–5 | Hồi chiêu |
|---|---|---|---|---|
| SK001 | Hơi thở rực | active | damage_atk_pct: 150/165/180/195/215 | 12/12/11/11/10s |
| SK002 | Vảy cứng | passive | def_pct: 6/7/8/9/10 | 0/0/0/0/0s |
| SK003 | Tiếng gầm | active | slow_duration_s: 2/2.25/2.5/2.75/3 | 15/15/15/15/15s |
| SK004 | Nhựa sống | active | heal_max_hp_pct: 12/13.5/15/16.5/18 | 20/19/18/17/16s |
| SK005 | Phản đòn | trigger | reflect_damage_pct: 20/22/24/27/30 | 5/5/5/5/5s |
| SK006 | Cần mẫn | passive | produce_bonus_pct: 5/6/7/8/10 | 0/0/0/0/0s |
| SK007 | Tay thợ | passive | build_bonus_pct: 5/6/7/8/10 | 0/0/0/0/0s |
| SK008 | Lưng rộng | passive | cargo_bonus_pct: 6/7/8/9/10 | 0/0/0/0/0s |
| SK009 | Vuốt xé | active | damage_atk_pct: 125/138/150/163/175 | 10/10/9/9/8s |
| SK010 | Húc sừng | active | damage_atk_pct: 130/143/156/169/182 | 10/10/9/9/8s |
| SK011 | Quật đuôi | active | damage_atk_pct: 135/149/162/176/189 | 11/11/10/10/9s |
| SK012 | Nanh sắc | active | damage_atk_pct: 140/154/168/182/196 | 11/11/10/10/9s |
| SK013 | Đâm bổ | active | damage_atk_pct: 145/160/174/189/203 | 12/12/11/11/10s |
| SK014 | Chém cánh | active | damage_atk_pct: 150/165/180/195/210 | 12/12/11/11/10s |
| SK015 | Đòn xuyên | active | damage_atk_pct: 155/171/186/202/217 | 13/13/12/12/11s |
| SK016 | Móng xoáy | active | damage_atk_pct: 160/176/192/208/224 | 13/13/12/12/11s |
| SK017 | Đòn phản kích | active | damage_atk_pct: 165/182/198/215/231 | 14/14/13/13/12s |
| SK018 | Cắn chớp | active | damage_atk_pct: 170/187/204/221/238 | 14/14/13/13/12s |
| SK019 | Vẫy cánh | active | damage_atk_pct: 105/116/126/137/147 | 16/16/15/15/14s |
| SK020 | Địa chấn | active | damage_atk_pct: 72/79/86/94/101 | 17/17/16/16/15s |
| SK021 | Sóng xung kích | active | damage_atk_pct: 57/63/68/74/80 | 18/18/17/17/16s |
| SK022 | Vòng móng | active | damage_atk_pct: 111/122/133/144/155 | 19/19/18/18/17s |
| SK023 | Mưa gai | active | damage_atk_pct: 78/86/94/101/109 | 16/16/15/15/14s |
| SK024 | Lốc bụi | active | damage_atk_pct: 63/69/76/82/88 | 17/17/16/16/15s |
| SK025 | Dậm đất | active | damage_atk_pct: 117/129/140/152/164 | 18/18/17/17/16s |
| SK026 | Cung đuôi | active | damage_atk_pct: 84/92/101/109/118 | 19/19/18/18/17s |
| SK027 | Hồi sức | active | heal_max_hp_pct: 12/13.2/14.4/15.6/16.8 | 18/17/16/15/14s |
| SK028 | Tiếp sức | active | heal_max_hp_pct: 13/14.3/15.6/16.9/18.2 | 20/19/18/17/16s |
| SK029 | Dưỡng thương | active | heal_max_hp_pct: 14/15.4/16.8/18.2/19.6 | 22/21/20/19/18s |
| SK030 | Khúc hồi sinh | active | heal_max_hp_pct: 15/16.5/18/19.5/21 | 24/23/22/21/20s |
| SK031 | Lá chắn | active | shield_max_hp_pct: 12/13.2/14.4/15.6/16.8 | 18/17/16/15/14s |
| SK032 | Vòm bảo hộ | active | shield_max_hp_pct: 13/14.3/15.6/16.9/18.2 | 20/19/18/17/16s |
| SK033 | Giáp linh | active | shield_max_hp_pct: 14/15.4/16.8/18.2/19.6 | 22/21/20/19/18s |
| SK034 | Màng che | active | shield_max_hp_pct: 15/16.5/18/19.5/21 | 24/23/22/21/20s |
| SK035 | Áp chế | active | slow_pct: 20/22/24/26/28 | 14/13/12/11/10s |
| SK036 | Ghìm chân | active | slow_pct: 21/23.1/25.2/27.3/29.4 | 16/15/14/13/12s |
| SK037 | Quét chân | active | slow_pct: 22/24.2/26.4/28.6/30.8 | 18/17/16/15/14s |
| SK038 | Tiếng rít | active | slow_pct: 23/25.3/27.6/29.9/32.2 | 20/19/18/17/16s |
| SK039 | Móng cứng | passive | atk_pct: 6/6.6/7.2/7.8/8.4 | 0/0/0/0/0s |
| SK040 | Hơi thở sâu | passive | atk_pct: 7/7.7/8.4/9.1/9.8 | 0/0/0/0/0s |
| SK041 | Tinh chuẩn | passive | atk_pct: 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0s |
| SK042 | Sức bật | passive | atk_pct: 9/9.9/10.8/11.7/12.6 | 0/0/0/0/0s |
| SK043 | Thể lực | passive | hp_pct: 6/6.6/7.2/7.8/8.4 | 0/0/0/0/0s |
| SK044 | Huyết mạch bền | passive | hp_pct: 7/7.7/8.4/9.1/9.8 | 0/0/0/0/0s |
| SK045 | Tim khỏe | passive | hp_pct: 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0s |
| SK046 | Da dày | passive | hp_pct: 9/9.9/10.8/11.7/12.6 | 0/0/0/0/0s |
| SK047 | Nhanh nhẹn | passive | speed_pct: 5/5.5/6/6.5/7 | 0/0/0/0/0s |
| SK048 | Bước nhẹ | passive | speed_pct: 6/6.6/7.2/7.8/8.4 | 0/0/0/0/0s |
| SK049 | Sải cánh | passive | speed_pct: 7/7.7/8.4/9.1/9.8 | 0/0/0/0/0s |
| SK050 | Phản xạ | passive | speed_pct: 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0s |
| SK051 | Hồi phục khi nguy | trigger | heal_max_hp_pct: 4/4.4/4.8/5.2/5.6 | 12/11/10/9/8s |
| SK052 | Sức sống | trigger | heal_max_hp_pct: 4/4.4/4.8/5.2/5.6 | 14/13/12/11/10s |
| SK053 | Bền bỉ | trigger | heal_max_hp_pct: 4/4.4/4.8/5.2/5.6 | 16/15/14/13/12s |
| SK054 | Giữ nhịp | trigger | heal_max_hp_pct: 4/4.4/4.8/5.2/5.6 | 18/17/16/15/14s |
| SK055 | Đào sâu | passive | gather_bonus_pct: 5/5.5/6/6.5/7 | 0/0/0/0/0s |
| SK056 | Tìm mạch | passive | gather_bonus_pct: 6/6.6/7.2/7.8/8.4 | 0/0/0/0/0s |
| SK057 | Thu gom | passive | gather_bonus_pct: 7/7.7/8.4/9.1/9.8 | 0/0/0/0/0s |
| SK058 | Khai thác khéo | passive | gather_bonus_pct: 8/8.8/9.6/10.4/11.2 | 0/0/0/0/0s |
| SK059 | Thanh tẩy | active | cleanse_count: 1/1/1/1/1 | 18/17/16/15/14s |
| SK060 | Gột rửa | active | cleanse_count: 1/1/1/1/1 | 20/19/18/17/16s |
| SK061 | Trấn an | active | cleanse_count: 1/1/1/1/1 | 22/21/20/19/18s |
| SK062 | Xua nhiễu | active | cleanse_count: 1/1/1/1/1 | 24/23/22/21/20s |

## C09–C12: công trình và tài nguyên
[Buildings](../../GameData/buildings.json), [Specializations](../../GameData/building_specializations.json), [Resources](../../GameData/resources.json). Mỗi loại có footprint, mốc mở, chi phí theo level, sản lượng, bảo vệ, thời gian. BLD015 đường lát là loại bố cục, không phải công trình chức năng lên cấp. 14 công trình chức năng/nhà, 1 đường. Học viện P2, 3 loại phòng thủ P3.

| ID | Công trình | Ô | HQ | Giai đoạn |
|---|---|---|---:|---|
| BLD001 | Nhà chính | 5×5 | 1 | core |
| BLD002 | Nhà thợ xây | 2×2 | 1 | core |
| BLD003 | Tổ rồng | 3×3 | 1 | core |
| BLD004 | Nông trại | 3×3 | 1 | core |
| BLD005 | Xưởng gỗ | 3×3 | 1 | core |
| BLD006 | Mỏ đá | 3×3 | 1 | core |
| BLD007 | Mỏ vàng | 3×3 | 1 | core |
| BLD008 | Kho cơ bản | 3×3 | 1 | core |
| BLD009 | Học viện | 3×3 | 3 | P2 |
| BLD010 | Công trình tinh thể | 3×3 | 10 | core |
| BLD011 | Kho tinh thể | 2×2 | 10 | core |
| BLD012 | Tháp canh | 2×2 | 5 | P3 |
| BLD013 | Tháp hộ vệ | 3×3 | 10 | P3 |
| BLD014 | Trạm hỗ trợ | 3×3 | 18 | P3 |
| BLD015 | Đường lát | 1×1 | 1 | core |

## C13–C16: vật phẩm, gear, chế tạo, nghiên cứu
[Items](../../GameData/items.json), [Equipment](../../GameData/equipment.json), [Recipes](../../GameData/recipes.json), [Upgrade rules](../../GameData/upgrade_rules.json), [Research](../../GameData/research.json). Mỗi item định danh và công dụng; gear không hiện 3D, không durability. Không coi research là tiên quyết P1. Research 49 nút: theo danh mục thực tế D12 chi tiết (Thời đại II gộp sản lượng gỗ/đá), 1/3 cấp, DAG, chi phí và thời gian riêng từng cấp, miễn phí Canh tác cấp 1. Mọi tech bonus theo trần D24, không nhân trùng. P2 mới mở slot 2 bằng nút Kinh tế III.

## C17–C21: chiến đấu, boss, PvE, bản đồ
[Enemies](../../GameData/enemies.json), [Bosses](../../GameData/bosses.json), [PvE](../../GameData/pve.json), [Regions](../../GameData/regions.json), [Nodes](../../GameData/world_nodes.json), [POIs](../../GameData/world_pois.json), [Routes](../../GameData/world_routes.json). Map P2 không cần cho PvE core. 20 màn, 5 boss; server mô phỏng một lần; giới hạn lặp chung toàn tài khoản. Nguồn mỏ có stock, khóa, respawn và tuyến thời gian. Không có mỏ gem.

| Màn | Tên | HQ | Đội địch (ID:cấp) |
|---|---|---:|---|
| PVE001 | Bờ cỏ – Lối vào | 1 | EN001:2 |
| PVE002 | Bờ cỏ – Đường mòn | 2 | EN002:3 |
| PVE003 | Bờ cỏ – Vệ binh | 3 | EN003:4 |
| PVE004 | Bờ cỏ – Thử thách | 4 | BOSS001:9 |
| PVE005 | Vịnh cát – Lối vào | 5 | EN005:6, EN006:6 |
| PVE006 | Vịnh cát – Đường mòn | 6 | EN006:7, EN007:7 |
| PVE007 | Vịnh cát – Vệ binh | 7 | EN007:8, EN008:8 |
| PVE008 | Vịnh cát – Thử thách | 8 | BOSS002:17 |
| PVE009 | Rừng thấp – Lối vào | 9 | EN009:10, EN010:10, EN011:10 |
| PVE010 | Rừng thấp – Đường mòn | 10 | EN010:11, EN011:11, EN012:11 |
| PVE011 | Rừng thấp – Vệ binh | 11 | EN011:12, EN012:12, EN013:12 |
| PVE012 | Rừng thấp – Thử thách | 12 | BOSS003:25, EN012:13 |
| PVE013 | Hang cổ – Lối vào | 13 | EN013:14, EN014:14, EN015:14, EN016:14 |
| PVE014 | Hang cổ – Đường mòn | 14 | EN014:15, EN015:15, EN016:15, EN017:15 |
| PVE015 | Hang cổ – Vệ binh | 15 | EN015:16, EN016:16, EN017:16, EN018:16 |
| PVE016 | Hang cổ – Thử thách | 16 | BOSS004:33, EN016:17 |
| PVE017 | Đỉnh đảo – Lối vào | 18 | EN017:18, EN018:18, EN019:18, EN020:18, EN001:18 |
| PVE018 | Đỉnh đảo – Đường mòn | 20 | EN018:19, EN019:19, EN020:19, EN001:19, EN002:19 |
| PVE019 | Đỉnh đảo – Vệ binh | 23 | EN019:20, EN020:20, EN001:20, EN002:20, EN003:20 |
| PVE020 | Đỉnh đảo – Thử thách | 25 | BOSS005:41, EN020:21 |

## C23–C26: nhiệm vụ, thành tựu, loot, trang trí
[Quests](../../GameData/quests.json), [Achievements](../../GameData/achievements.json), [Titles](../../GameData/titles.json), [Loot](../../GameData/loot_tables.json), [Weekly rewards](../../GameData/weekly_rewards.json), [Decorations](../../GameData/decorations.json), [Skins](../../GameData/island_skins.json), [Cosmetics](../../GameData/cosmetics.json). Claim một lần hoặc counter UTC có trần. Mảnh Tinh hoa, sách, vảy cổ nguồn cố định F2P, không bán thật. Daily/achievement P2; reward core có thể dùng read model claim nhỏ không cần module quest đầy đủ. Trang trí và mỹ phẩm không cộng chỉ số; skin giữ grid, collision, size. EX có nguồn ấn theo từng loài; vảy cổ có nguồn hàng tuần giới hạn. Tất cả số thưởng cần kiểm chứng vòng farm.
