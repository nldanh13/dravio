using System.Collections.Generic;

namespace WingsToLight.Domain.State
{
    public enum QuestTab { Main, Daily, Weekly }

    /// <summary>Một phần thưởng: tài nguyên (gold, diamond, leader_xp), vật phẩm ITM_x hoặc trứng một loài.</summary>
    public sealed class QuestReward
    {
        public enum Kind { Resource, Item, Egg }
        public Kind Type;
        public string Id;
        public long Qty;
    }

    public sealed class QuestDef
    {
        public string Id;
        public QuestTab Tab;
        /// <summary>progress_event_id (Chính) hoặc trigger (Ngày/Tuần).</summary>
        public string Event;
        public long Threshold;
        /// <summary>Nhiệm vụ trước trong chuỗi (previous_milestone_id), null nếu đầu chuỗi.</summary>
        public string Previous;
        /// <summary>Tên/mô tả từ localization; null với Ngày/Tuần (câu chữ dựng theo trigger).</summary>
        public Text2? Name, Description;
        public QuestReward[] Rewards;
        /// <summary>Chỉ mở khi máy chủ bật quà tuần thêm (<see cref="IslandState.MoreWeekly"/>).</summary>
        public bool Extra;
    }

    /// <summary>
    /// Nhiệm vụ P1 sinh từ GameData: <c>quests.json</c> (100 nhiệm vụ chính, 10 chuỗi), <c>reward_tables.json</c>
    /// DAILY (5 việc + rương DAILY_COMPLETE_3), WEEKLY (5 mốc) và WEEKLY_MATERIALS. Bảng tuần đánh dấu
    /// <c>proposal</c> (WEEKLY_ENHANCE, WEEKLY_PVE_BOOKS) nằm ngoài <see cref="Weekly"/> và chờ cờ máy chủ; WEEKLY_SCROLL_CHOICE ở
    /// <see cref="Scrolls"/>. Di vật họ chưa đưa vào vì chưa có chỗ dùng.
    /// </summary>
    public sealed class QuestCatalog
    {
        public const string ClaimEndpoint = "UI_quest_claim";

        public readonly List<QuestDef> Main = new List<QuestDef>();
        public readonly List<QuestDef> Daily = new List<QuestDef>();
        public readonly List<QuestDef> Weekly = new List<QuestDef>();
        /// <summary>Quà tuần chỉ mở theo cờ máy chủ, không nằm trong <see cref="Weekly"/>.</summary>
        public readonly List<QuestDef> Extra = new List<QuestDef>();
        public QuestDef DailyChestDef;
        public readonly Dictionary<string, Text2> ItemNames = new Dictionary<string, Text2>();
        public readonly Dictionary<string, Text2> SpeciesNames = new Dictionary<string, Text2>();
        readonly Dictionary<string, QuestDef> _byId = new Dictionary<string, QuestDef>();

        public static readonly QuestCatalog P1 = Create();

        public QuestDef Get(string id) => id != null && _byId.TryGetValue(id, out var q) ? q : null;

        static QuestCatalog Create()
        {
            var c = new QuestCatalog();
            c.Fill();
            return c;
        }

        static QuestReward R(string id, long qty) => new QuestReward { Type = QuestReward.Kind.Resource, Id = id, Qty = qty };
        static QuestReward I(string id, long qty) => new QuestReward { Type = QuestReward.Kind.Item, Id = id, Qty = qty };
        static QuestReward E(string species) => new QuestReward { Type = QuestReward.Kind.Egg, Id = species, Qty = 1 };

        void Add(List<QuestDef> list, QuestDef q)
        {
            list?.Add(q);
            _byId[q.Id] = q;
        }

        void AddMain(string id, string ev, long threshold, string previous, Text2 name, Text2 desc, QuestReward[] rewards) =>
            Add(Main, new QuestDef { Id = id, Tab = QuestTab.Main, Event = ev, Threshold = threshold, Previous = previous, Name = name, Description = desc, Rewards = rewards });

        void AddDaily(string id, string trigger, long threshold, QuestReward[] rewards) =>
            Add(Daily, new QuestDef { Id = id, Tab = QuestTab.Daily, Event = trigger, Threshold = threshold, Rewards = rewards });

        void DailyChest(string id, long required, QuestReward[] rewards)
        {
            DailyChestDef = new QuestDef { Id = id, Tab = QuestTab.Daily, Event = "daily_claimed", Threshold = required, Rewards = rewards };
            Add(null, DailyChestDef);
        }

        void AddExtra(string id, string trigger, long threshold, QuestReward[] rewards) =>
            Add(Extra, new QuestDef { Id = id, Tab = QuestTab.Weekly, Event = trigger, Threshold = threshold, Rewards = rewards, Extra = true });

        void AddWeekly(string id, string trigger, long threshold, QuestReward[] rewards) =>
            Add(Weekly, new QuestDef { Id = id, Tab = QuestTab.Weekly, Event = trigger, Threshold = threshold, Rewards = rewards });

        // Sinh bằng script từ quests.json, reward_tables.json, localization/core-vi-en-v1.json. Không sửa tay.
        void Fill()
        {
            AddMain("QST_001", "hq_level", 2, null, new Text2("Trứng mới — Rồng Gió", "A New Egg — Wind Dragon"), new Text2("Nâng nhà chính lên cấp 2 để nhận một trứng Rồng Gió.", "Upgrade your Main Hall to level 2 to receive a Wind Dragon egg."), new[] { R("gold", 100), R("leader_xp", 50), E("DRG_021") });
            AddMain("QST_002", "hq_level", 3, "QST_001", new Text2("Trứng mới — Rồng Tuyết", "A New Egg — Snow Dragon"), new Text2("Nâng nhà chính lên cấp 3 để nhận một trứng Rồng Tuyết.", "Upgrade your Main Hall to level 3 to receive a Snow Dragon egg."), new[] { R("gold", 100), R("leader_xp", 50), E("DRG_022") });
            AddMain("QST_003", "hq_level", 4, "QST_002", new Text2("Trứng mới — Rồng Chớp", "A New Egg — Lightning Dragon"), new Text2("Nâng nhà chính lên cấp 4 để nhận một trứng Rồng Chớp.", "Upgrade your Main Hall to level 4 to receive a Lightning Dragon egg."), new[] { R("gold", 100), R("leader_xp", 50), E("DRG_023") });
            AddMain("QST_004", "hq_level", 5, "QST_003", new Text2("Trứng mới — Rồng Nắng", "A New Egg — Sunlight Dragon"), new Text2("Nâng nhà chính lên cấp 5 để nhận một trứng Rồng Nắng.", "Upgrade your Main Hall to level 5 to receive a Sunlight Dragon egg."), new[] { R("gold", 100), R("leader_xp", 50), E("DRG_024") });
            AddMain("QST_005", "hq_level", 6, "QST_004", new Text2("Trứng mới — Rồng Sương", "A New Egg — Mist Dragon"), new Text2("Nâng nhà chính lên cấp 6 để nhận một trứng Rồng Sương.", "Upgrade your Main Hall to level 6 to receive a Mist Dragon egg."), new[] { R("gold", 100), R("leader_xp", 50), E("DRG_025") });
            AddMain("QST_006", "hq_level", 7, "QST_005", new Text2("Trứng mới — Rồng Nước", "A New Egg — Water Dragon"), new Text2("Nâng nhà chính lên cấp 7 để nhận một trứng Rồng Nước.", "Upgrade your Main Hall to level 7 to receive a Water Dragon egg."), new[] { R("gold", 100), R("leader_xp", 50), E("DRG_026") });
            AddMain("QST_007", "hq_level", 8, "QST_006", new Text2("Trứng mới — Rồng San Hô", "A New Egg — Coral Dragon"), new Text2("Nâng nhà chính lên cấp 8 để nhận một trứng Rồng San Hô.", "Upgrade your Main Hall to level 8 to receive a Coral Dragon egg."), new[] { R("gold", 100), R("leader_xp", 50), E("DRG_027") });
            AddMain("QST_008", "hq_level", 9, "QST_007", new Text2("Trứng mới — Rồng Sóng", "A New Egg — Wave Dragon"), new Text2("Nâng nhà chính lên cấp 9 để nhận một trứng Rồng Sóng.", "Upgrade your Main Hall to level 9 to receive a Wave Dragon egg."), new[] { R("gold", 100), R("leader_xp", 50), E("DRG_028") });
            AddMain("QST_009", "hq_level", 10, "QST_008", new Text2("Trứng mới — Rồng Hàn Hải", "A New Egg — Frostsea Dragon"), new Text2("Nâng nhà chính lên cấp 10 để nhận một trứng Rồng Hàn Hải.", "Upgrade your Main Hall to level 10 to receive a Frostsea Dragon egg."), new[] { R("gold", 100), R("leader_xp", 50), E("DRG_029") });
            AddMain("QST_010", "hq_level", 11, "QST_009", new Text2("Trứng mới — Rồng Vực Sâu", "A New Egg — Abyss Dragon"), new Text2("Nâng nhà chính lên cấp 11 để nhận một trứng Rồng Vực Sâu.", "Upgrade your Main Hall to level 11 to receive an Abyss Dragon egg."), new[] { R("gold", 100), R("leader_xp", 50), E("DRG_030") });
            AddMain("QST_011", "collect_gold", 100, null, new Text2("Kho vàng — Khởi đầu", "Gold Reserves — First Steps"), new Text2("Thu vàng tổng cộng 100 đơn vị kể từ khi tạo đảo.", "Collect a total of 100 gold since founding your island."), new[] { R("gold", 50), R("leader_xp", 25) });
            AddMain("QST_012", "collect_gold", 200, "QST_011", new Text2("Kho vàng — Làm quen", "Gold Reserves — Getting Started"), new Text2("Thu vàng tổng cộng 200 đơn vị kể từ khi tạo đảo.", "Collect a total of 200 gold since founding your island."), new[] { R("gold", 100), R("leader_xp", 50) });
            AddMain("QST_013", "collect_gold", 400, "QST_012", new Text2("Kho vàng — Vững bước", "Gold Reserves — Finding Your Feet"), new Text2("Thu vàng tổng cộng 400 đơn vị kể từ khi tạo đảo.", "Collect a total of 400 gold since founding your island."), new[] { R("gold", 150), R("leader_xp", 75), I("ITM_001", 1) });
            AddMain("QST_014", "collect_gold", 800, "QST_013", new Text2("Kho vàng — Gom góp", "Gold Reserves — Stockpiling"), new Text2("Thu vàng tổng cộng 800 đơn vị kể từ khi tạo đảo.", "Collect a total of 800 gold since founding your island."), new[] { R("gold", 200), R("leader_xp", 100) });
            AddMain("QST_015", "collect_gold", 1600, "QST_014", new Text2("Kho vàng — Mở rộng", "Gold Reserves — Expansion"), new Text2("Thu vàng tổng cộng 1.600 đơn vị kể từ khi tạo đảo.", "Collect a total of 1,600 gold since founding your island."), new[] { R("gold", 250), R("leader_xp", 125) });
            AddMain("QST_016", "collect_gold", 3200, "QST_015", new Text2("Kho vàng — Chăm chỉ", "Gold Reserves — Diligence"), new Text2("Thu vàng tổng cộng 3.200 đơn vị kể từ khi tạo đảo.", "Collect a total of 3,200 gold since founding your island."), new[] { R("gold", 300), R("leader_xp", 150), I("ITM_001", 1) });
            AddMain("QST_017", "collect_gold", 6400, "QST_016", new Text2("Kho vàng — Thành thạo", "Gold Reserves — Proficiency"), new Text2("Thu vàng tổng cộng 6.400 đơn vị kể từ khi tạo đảo.", "Collect a total of 6,400 gold since founding your island."), new[] { R("gold", 350), R("leader_xp", 175) });
            AddMain("QST_018", "collect_gold", 12800, "QST_017", new Text2("Kho vàng — Bền bỉ", "Gold Reserves — Perseverance"), new Text2("Thu vàng tổng cộng 12.800 đơn vị kể từ khi tạo đảo.", "Collect a total of 12,800 gold since founding your island."), new[] { R("gold", 400), R("leader_xp", 200) });
            AddMain("QST_019", "collect_gold", 25600, "QST_018", new Text2("Kho vàng — Chuyên nghiệp", "Gold Reserves — Expert"), new Text2("Thu vàng tổng cộng 25.600 đơn vị kể từ khi tạo đảo.", "Collect a total of 25,600 gold since founding your island."), new[] { R("gold", 450), R("leader_xp", 225), I("ITM_001", 1) });
            AddMain("QST_020", "collect_gold", 51200, "QST_019", new Text2("Kho vàng — Bậc thầy", "Gold Reserves — Master"), new Text2("Thu vàng tổng cộng 51.200 đơn vị kể từ khi tạo đảo.", "Collect a total of 51,200 gold since founding your island."), new[] { R("gold", 500), R("leader_xp", 250) });
            AddMain("QST_021", "collect_food", 100, null, new Text2("Mùa thu hoạch — Khởi đầu", "Harvest Season — First Steps"), new Text2("Thu thức ăn tổng cộng 100 đơn vị kể từ khi tạo đảo.", "Collect a total of 100 food since founding your island."), new[] { R("gold", 50), R("leader_xp", 25) });
            AddMain("QST_022", "collect_food", 200, "QST_021", new Text2("Mùa thu hoạch — Làm quen", "Harvest Season — Getting Started"), new Text2("Thu thức ăn tổng cộng 200 đơn vị kể từ khi tạo đảo.", "Collect a total of 200 food since founding your island."), new[] { R("gold", 100), R("leader_xp", 50) });
            AddMain("QST_023", "collect_food", 400, "QST_022", new Text2("Mùa thu hoạch — Vững bước", "Harvest Season — Finding Your Feet"), new Text2("Thu thức ăn tổng cộng 400 đơn vị kể từ khi tạo đảo.", "Collect a total of 400 food since founding your island."), new[] { R("gold", 150), R("leader_xp", 75), I("ITM_001", 1) });
            AddMain("QST_024", "collect_food", 800, "QST_023", new Text2("Mùa thu hoạch — Gom góp", "Harvest Season — Stockpiling"), new Text2("Thu thức ăn tổng cộng 800 đơn vị kể từ khi tạo đảo.", "Collect a total of 800 food since founding your island."), new[] { R("gold", 200), R("leader_xp", 100) });
            AddMain("QST_025", "collect_food", 1600, "QST_024", new Text2("Mùa thu hoạch — Mở rộng", "Harvest Season — Expansion"), new Text2("Thu thức ăn tổng cộng 1.600 đơn vị kể từ khi tạo đảo.", "Collect a total of 1,600 food since founding your island."), new[] { R("gold", 250), R("leader_xp", 125) });
            AddMain("QST_026", "collect_food", 3200, "QST_025", new Text2("Mùa thu hoạch — Chăm chỉ", "Harvest Season — Diligence"), new Text2("Thu thức ăn tổng cộng 3.200 đơn vị kể từ khi tạo đảo.", "Collect a total of 3,200 food since founding your island."), new[] { R("gold", 300), R("leader_xp", 150), I("ITM_001", 1) });
            AddMain("QST_027", "collect_food", 6400, "QST_026", new Text2("Mùa thu hoạch — Thành thạo", "Harvest Season — Proficiency"), new Text2("Thu thức ăn tổng cộng 6.400 đơn vị kể từ khi tạo đảo.", "Collect a total of 6,400 food since founding your island."), new[] { R("gold", 350), R("leader_xp", 175) });
            AddMain("QST_028", "collect_food", 12800, "QST_027", new Text2("Mùa thu hoạch — Bền bỉ", "Harvest Season — Perseverance"), new Text2("Thu thức ăn tổng cộng 12.800 đơn vị kể từ khi tạo đảo.", "Collect a total of 12,800 food since founding your island."), new[] { R("gold", 400), R("leader_xp", 200) });
            AddMain("QST_029", "collect_food", 25600, "QST_028", new Text2("Mùa thu hoạch — Chuyên nghiệp", "Harvest Season — Expert"), new Text2("Thu thức ăn tổng cộng 25.600 đơn vị kể từ khi tạo đảo.", "Collect a total of 25,600 food since founding your island."), new[] { R("gold", 450), R("leader_xp", 225), I("ITM_001", 1) });
            AddMain("QST_030", "collect_food", 51200, "QST_029", new Text2("Mùa thu hoạch — Bậc thầy", "Harvest Season — Master"), new Text2("Thu thức ăn tổng cộng 51.200 đơn vị kể từ khi tạo đảo.", "Collect a total of 51,200 food since founding your island."), new[] { R("gold", 500), R("leader_xp", 250) });
            AddMain("QST_031", "collect_wood", 100, null, new Text2("Vân gỗ — Khởi đầu", "Timber Stores — First Steps"), new Text2("Thu gỗ tổng cộng 100 đơn vị kể từ khi tạo đảo.", "Collect a total of 100 wood since founding your island."), new[] { R("gold", 50), R("leader_xp", 25) });
            AddMain("QST_032", "collect_wood", 200, "QST_031", new Text2("Vân gỗ — Làm quen", "Timber Stores — Getting Started"), new Text2("Thu gỗ tổng cộng 200 đơn vị kể từ khi tạo đảo.", "Collect a total of 200 wood since founding your island."), new[] { R("gold", 100), R("leader_xp", 50) });
            AddMain("QST_033", "collect_wood", 400, "QST_032", new Text2("Vân gỗ — Vững bước", "Timber Stores — Finding Your Feet"), new Text2("Thu gỗ tổng cộng 400 đơn vị kể từ khi tạo đảo.", "Collect a total of 400 wood since founding your island."), new[] { R("gold", 150), R("leader_xp", 75), I("ITM_001", 1) });
            AddMain("QST_034", "collect_wood", 800, "QST_033", new Text2("Vân gỗ — Gom góp", "Timber Stores — Stockpiling"), new Text2("Thu gỗ tổng cộng 800 đơn vị kể từ khi tạo đảo.", "Collect a total of 800 wood since founding your island."), new[] { R("gold", 200), R("leader_xp", 100) });
            AddMain("QST_035", "collect_wood", 1600, "QST_034", new Text2("Vân gỗ — Mở rộng", "Timber Stores — Expansion"), new Text2("Thu gỗ tổng cộng 1.600 đơn vị kể từ khi tạo đảo.", "Collect a total of 1,600 wood since founding your island."), new[] { R("gold", 250), R("leader_xp", 125) });
            AddMain("QST_036", "collect_wood", 3200, "QST_035", new Text2("Vân gỗ — Chăm chỉ", "Timber Stores — Diligence"), new Text2("Thu gỗ tổng cộng 3.200 đơn vị kể từ khi tạo đảo.", "Collect a total of 3,200 wood since founding your island."), new[] { R("gold", 300), R("leader_xp", 150), I("ITM_001", 1) });
            AddMain("QST_037", "collect_wood", 6400, "QST_036", new Text2("Vân gỗ — Thành thạo", "Timber Stores — Proficiency"), new Text2("Thu gỗ tổng cộng 6.400 đơn vị kể từ khi tạo đảo.", "Collect a total of 6,400 wood since founding your island."), new[] { R("gold", 350), R("leader_xp", 175) });
            AddMain("QST_038", "collect_wood", 12800, "QST_037", new Text2("Vân gỗ — Bền bỉ", "Timber Stores — Perseverance"), new Text2("Thu gỗ tổng cộng 12.800 đơn vị kể từ khi tạo đảo.", "Collect a total of 12,800 wood since founding your island."), new[] { R("gold", 400), R("leader_xp", 200) });
            AddMain("QST_039", "collect_wood", 25600, "QST_038", new Text2("Vân gỗ — Chuyên nghiệp", "Timber Stores — Expert"), new Text2("Thu gỗ tổng cộng 25.600 đơn vị kể từ khi tạo đảo.", "Collect a total of 25,600 wood since founding your island."), new[] { R("gold", 450), R("leader_xp", 225), I("ITM_001", 1) });
            AddMain("QST_040", "collect_wood", 51200, "QST_039", new Text2("Vân gỗ — Bậc thầy", "Timber Stores — Master"), new Text2("Thu gỗ tổng cộng 51.200 đơn vị kể từ khi tạo đảo.", "Collect a total of 51,200 wood since founding your island."), new[] { R("gold", 500), R("leader_xp", 250) });
            AddMain("QST_041", "collect_stone", 100, null, new Text2("Nền đá — Khởi đầu", "Stone Foundations — First Steps"), new Text2("Thu đá tổng cộng 100 đơn vị kể từ khi tạo đảo.", "Collect a total of 100 stone since founding your island."), new[] { R("gold", 50), R("leader_xp", 25) });
            AddMain("QST_042", "collect_stone", 200, "QST_041", new Text2("Nền đá — Làm quen", "Stone Foundations — Getting Started"), new Text2("Thu đá tổng cộng 200 đơn vị kể từ khi tạo đảo.", "Collect a total of 200 stone since founding your island."), new[] { R("gold", 100), R("leader_xp", 50) });
            AddMain("QST_043", "collect_stone", 400, "QST_042", new Text2("Nền đá — Vững bước", "Stone Foundations — Finding Your Feet"), new Text2("Thu đá tổng cộng 400 đơn vị kể từ khi tạo đảo.", "Collect a total of 400 stone since founding your island."), new[] { R("gold", 150), R("leader_xp", 75), I("ITM_001", 1) });
            AddMain("QST_044", "collect_stone", 800, "QST_043", new Text2("Nền đá — Gom góp", "Stone Foundations — Stockpiling"), new Text2("Thu đá tổng cộng 800 đơn vị kể từ khi tạo đảo.", "Collect a total of 800 stone since founding your island."), new[] { R("gold", 200), R("leader_xp", 100) });
            AddMain("QST_045", "collect_stone", 1600, "QST_044", new Text2("Nền đá — Mở rộng", "Stone Foundations — Expansion"), new Text2("Thu đá tổng cộng 1.600 đơn vị kể từ khi tạo đảo.", "Collect a total of 1,600 stone since founding your island."), new[] { R("gold", 250), R("leader_xp", 125) });
            AddMain("QST_046", "collect_stone", 3200, "QST_045", new Text2("Nền đá — Chăm chỉ", "Stone Foundations — Diligence"), new Text2("Thu đá tổng cộng 3.200 đơn vị kể từ khi tạo đảo.", "Collect a total of 3,200 stone since founding your island."), new[] { R("gold", 300), R("leader_xp", 150), I("ITM_001", 1) });
            AddMain("QST_047", "collect_stone", 6400, "QST_046", new Text2("Nền đá — Thành thạo", "Stone Foundations — Proficiency"), new Text2("Thu đá tổng cộng 6.400 đơn vị kể từ khi tạo đảo.", "Collect a total of 6,400 stone since founding your island."), new[] { R("gold", 350), R("leader_xp", 175) });
            AddMain("QST_048", "collect_stone", 12800, "QST_047", new Text2("Nền đá — Bền bỉ", "Stone Foundations — Perseverance"), new Text2("Thu đá tổng cộng 12.800 đơn vị kể từ khi tạo đảo.", "Collect a total of 12,800 stone since founding your island."), new[] { R("gold", 400), R("leader_xp", 200) });
            AddMain("QST_049", "collect_stone", 25600, "QST_048", new Text2("Nền đá — Chuyên nghiệp", "Stone Foundations — Expert"), new Text2("Thu đá tổng cộng 25.600 đơn vị kể từ khi tạo đảo.", "Collect a total of 25,600 stone since founding your island."), new[] { R("gold", 450), R("leader_xp", 225), I("ITM_001", 1) });
            AddMain("QST_050", "collect_stone", 51200, "QST_049", new Text2("Nền đá — Bậc thầy", "Stone Foundations — Master"), new Text2("Thu đá tổng cộng 51.200 đơn vị kể từ khi tạo đảo.", "Collect a total of 51,200 stone since founding your island."), new[] { R("gold", 500), R("leader_xp", 250) });
            AddMain("QST_051", "feed_food", 100, null, new Text2("Bữa ăn của đàn — Khởi đầu", "Feeding the Flock — First Steps"), new Text2("Cho rồng ăn tổng cộng 100 đơn vị kể từ khi tạo đảo.", "Feed your dragons a total of 100 food since founding your island."), new[] { R("gold", 50), R("leader_xp", 25) });
            AddMain("QST_052", "feed_food", 200, "QST_051", new Text2("Bữa ăn của đàn — Làm quen", "Feeding the Flock — Getting Started"), new Text2("Cho rồng ăn tổng cộng 200 đơn vị kể từ khi tạo đảo.", "Feed your dragons a total of 200 food since founding your island."), new[] { R("gold", 100), R("leader_xp", 50) });
            AddMain("QST_053", "feed_food", 400, "QST_052", new Text2("Bữa ăn của đàn — Vững bước", "Feeding the Flock — Finding Your Feet"), new Text2("Cho rồng ăn tổng cộng 400 đơn vị kể từ khi tạo đảo.", "Feed your dragons a total of 400 food since founding your island."), new[] { R("gold", 150), R("leader_xp", 75), I("ITM_001", 1) });
            AddMain("QST_054", "feed_food", 800, "QST_053", new Text2("Bữa ăn của đàn — Gom góp", "Feeding the Flock — Stockpiling"), new Text2("Cho rồng ăn tổng cộng 800 đơn vị kể từ khi tạo đảo.", "Feed your dragons a total of 800 food since founding your island."), new[] { R("gold", 200), R("leader_xp", 100) });
            AddMain("QST_055", "feed_food", 1600, "QST_054", new Text2("Bữa ăn của đàn — Mở rộng", "Feeding the Flock — Expansion"), new Text2("Cho rồng ăn tổng cộng 1.600 đơn vị kể từ khi tạo đảo.", "Feed your dragons a total of 1,600 food since founding your island."), new[] { R("gold", 250), R("leader_xp", 125) });
            AddMain("QST_056", "feed_food", 3200, "QST_055", new Text2("Bữa ăn của đàn — Chăm chỉ", "Feeding the Flock — Diligence"), new Text2("Cho rồng ăn tổng cộng 3.200 đơn vị kể từ khi tạo đảo.", "Feed your dragons a total of 3,200 food since founding your island."), new[] { R("gold", 300), R("leader_xp", 150), I("ITM_001", 1) });
            AddMain("QST_057", "feed_food", 6400, "QST_056", new Text2("Bữa ăn của đàn — Thành thạo", "Feeding the Flock — Proficiency"), new Text2("Cho rồng ăn tổng cộng 6.400 đơn vị kể từ khi tạo đảo.", "Feed your dragons a total of 6,400 food since founding your island."), new[] { R("gold", 350), R("leader_xp", 175) });
            AddMain("QST_058", "feed_food", 12800, "QST_057", new Text2("Bữa ăn của đàn — Bền bỉ", "Feeding the Flock — Perseverance"), new Text2("Cho rồng ăn tổng cộng 12.800 đơn vị kể từ khi tạo đảo.", "Feed your dragons a total of 12,800 food since founding your island."), new[] { R("gold", 400), R("leader_xp", 200) });
            AddMain("QST_059", "feed_food", 25600, "QST_058", new Text2("Bữa ăn của đàn — Chuyên nghiệp", "Feeding the Flock — Expert"), new Text2("Cho rồng ăn tổng cộng 25.600 đơn vị kể từ khi tạo đảo.", "Feed your dragons a total of 25,600 food since founding your island."), new[] { R("gold", 450), R("leader_xp", 225), I("ITM_001", 1) });
            AddMain("QST_060", "feed_food", 51200, "QST_059", new Text2("Bữa ăn của đàn — Bậc thầy", "Feeding the Flock — Master"), new Text2("Cho rồng ăn tổng cộng 51.200 đơn vị kể từ khi tạo đảo.", "Feed your dragons a total of 51,200 food since founding your island."), new[] { R("gold", 500), R("leader_xp", 250) });
            AddMain("QST_061", "build_steps", 2, null, new Text2("Dựng đảo — Khởi đầu", "Building the Island — First Steps"), new Text2("Hoàn thành công việc xây tổng cộng 2 cấp công trình kể từ khi tạo đảo.", "Complete a total of 2 building levels since founding your island."), new[] { R("gold", 50), R("leader_xp", 25) });
            AddMain("QST_062", "build_steps", 4, "QST_061", new Text2("Dựng đảo — Làm quen", "Building the Island — Getting Started"), new Text2("Hoàn thành công việc xây tổng cộng 4 cấp công trình kể từ khi tạo đảo.", "Complete a total of 4 building levels since founding your island."), new[] { R("gold", 100), R("leader_xp", 50) });
            AddMain("QST_063", "build_steps", 6, "QST_062", new Text2("Dựng đảo — Vững bước", "Building the Island — Finding Your Feet"), new Text2("Hoàn thành công việc xây tổng cộng 6 cấp công trình kể từ khi tạo đảo.", "Complete a total of 6 building levels since founding your island."), new[] { R("gold", 150), R("leader_xp", 75), I("ITM_001", 1) });
            AddMain("QST_064", "build_steps", 8, "QST_063", new Text2("Dựng đảo — Gom góp", "Building the Island — Stockpiling"), new Text2("Hoàn thành công việc xây tổng cộng 8 cấp công trình kể từ khi tạo đảo.", "Complete a total of 8 building levels since founding your island."), new[] { R("gold", 200), R("leader_xp", 100) });
            AddMain("QST_065", "build_steps", 10, "QST_064", new Text2("Dựng đảo — Mở rộng", "Building the Island — Expansion"), new Text2("Hoàn thành công việc xây tổng cộng 10 cấp công trình kể từ khi tạo đảo.", "Complete a total of 10 building levels since founding your island."), new[] { R("gold", 250), R("leader_xp", 125) });
            AddMain("QST_066", "build_steps", 12, "QST_065", new Text2("Dựng đảo — Chăm chỉ", "Building the Island — Diligence"), new Text2("Hoàn thành công việc xây tổng cộng 12 cấp công trình kể từ khi tạo đảo.", "Complete a total of 12 building levels since founding your island."), new[] { R("gold", 300), R("leader_xp", 150), I("ITM_001", 1) });
            AddMain("QST_067", "build_steps", 14, "QST_066", new Text2("Dựng đảo — Thành thạo", "Building the Island — Proficiency"), new Text2("Hoàn thành công việc xây tổng cộng 14 cấp công trình kể từ khi tạo đảo.", "Complete a total of 14 building levels since founding your island."), new[] { R("gold", 350), R("leader_xp", 175) });
            AddMain("QST_068", "build_steps", 16, "QST_067", new Text2("Dựng đảo — Bền bỉ", "Building the Island — Perseverance"), new Text2("Hoàn thành công việc xây tổng cộng 16 cấp công trình kể từ khi tạo đảo.", "Complete a total of 16 building levels since founding your island."), new[] { R("gold", 400), R("leader_xp", 200) });
            AddMain("QST_069", "build_steps", 18, "QST_068", new Text2("Dựng đảo — Chuyên nghiệp", "Building the Island — Expert"), new Text2("Hoàn thành công việc xây tổng cộng 18 cấp công trình kể từ khi tạo đảo.", "Complete a total of 18 building levels since founding your island."), new[] { R("gold", 450), R("leader_xp", 225), I("ITM_001", 1) });
            AddMain("QST_070", "build_steps", 20, "QST_069", new Text2("Dựng đảo — Bậc thầy", "Building the Island — Master"), new Text2("Hoàn thành công việc xây tổng cộng 20 cấp công trình kể từ khi tạo đảo.", "Complete a total of 20 building levels since founding your island."), new[] { R("gold", 500), R("leader_xp", 250) });
            AddMain("QST_071", "hatch_eggs", 1, null, new Text2("Mầm sống — Khởi đầu", "New Life — First Steps"), new Text2("Ấp và nhận rồng tổng cộng 1 trứng kể từ khi tạo đảo.", "Hatch and claim 1 dragon from an egg since founding your island."), new[] { R("gold", 50), R("leader_xp", 25) });
            AddMain("QST_072", "hatch_eggs", 2, "QST_071", new Text2("Mầm sống — Làm quen", "New Life — Getting Started"), new Text2("Ấp và nhận rồng tổng cộng 2 trứng kể từ khi tạo đảo.", "Hatch and claim a total of 2 dragons from eggs since founding your island."), new[] { R("gold", 100), R("leader_xp", 50) });
            AddMain("QST_073", "hatch_eggs", 3, "QST_072", new Text2("Mầm sống — Vững bước", "New Life — Finding Your Feet"), new Text2("Ấp và nhận rồng tổng cộng 3 trứng kể từ khi tạo đảo.", "Hatch and claim a total of 3 dragons from eggs since founding your island."), new[] { R("gold", 150), R("leader_xp", 75), I("ITM_001", 1) });
            AddMain("QST_074", "hatch_eggs", 4, "QST_073", new Text2("Mầm sống — Gom góp", "New Life — Stockpiling"), new Text2("Ấp và nhận rồng tổng cộng 4 trứng kể từ khi tạo đảo.", "Hatch and claim a total of 4 dragons from eggs since founding your island."), new[] { R("gold", 200), R("leader_xp", 100) });
            AddMain("QST_075", "hatch_eggs", 5, "QST_074", new Text2("Mầm sống — Mở rộng", "New Life — Expansion"), new Text2("Ấp và nhận rồng tổng cộng 5 trứng kể từ khi tạo đảo.", "Hatch and claim a total of 5 dragons from eggs since founding your island."), new[] { R("gold", 250), R("leader_xp", 125) });
            AddMain("QST_076", "hatch_eggs", 6, "QST_075", new Text2("Mầm sống — Chăm chỉ", "New Life — Diligence"), new Text2("Ấp và nhận rồng tổng cộng 6 trứng kể từ khi tạo đảo.", "Hatch and claim a total of 6 dragons from eggs since founding your island."), new[] { R("gold", 300), R("leader_xp", 150), I("ITM_001", 1) });
            AddMain("QST_077", "hatch_eggs", 7, "QST_076", new Text2("Mầm sống — Thành thạo", "New Life — Proficiency"), new Text2("Ấp và nhận rồng tổng cộng 7 trứng kể từ khi tạo đảo.", "Hatch and claim a total of 7 dragons from eggs since founding your island."), new[] { R("gold", 350), R("leader_xp", 175) });
            AddMain("QST_078", "hatch_eggs", 8, "QST_077", new Text2("Mầm sống — Bền bỉ", "New Life — Perseverance"), new Text2("Ấp và nhận rồng tổng cộng 8 trứng kể từ khi tạo đảo.", "Hatch and claim a total of 8 dragons from eggs since founding your island."), new[] { R("gold", 400), R("leader_xp", 200) });
            AddMain("QST_079", "hatch_eggs", 9, "QST_078", new Text2("Mầm sống — Chuyên nghiệp", "New Life — Expert"), new Text2("Ấp và nhận rồng tổng cộng 9 trứng kể từ khi tạo đảo.", "Hatch and claim a total of 9 dragons from eggs since founding your island."), new[] { R("gold", 450), R("leader_xp", 225), I("ITM_001", 1) });
            AddMain("QST_080", "hatch_eggs", 10, "QST_079", new Text2("Mầm sống — Bậc thầy", "New Life — Master"), new Text2("Ấp và nhận rồng tổng cộng 10 trứng kể từ khi tạo đảo.", "Hatch and claim a total of 10 dragons from eggs since founding your island."), new[] { R("gold", 500), R("leader_xp", 250) });
            AddMain("QST_081", "pve_first_wins", 2, null, new Text2("Bảo vệ đảo — Khởi đầu", "Island Defender — First Steps"), new Text2("Thắng lần đầu màn PvE tổng cộng 2 màn kể từ khi tạo đảo.", "Earn first-clear victories in 2 PvE stages since founding your island."), new[] { R("gold", 50), R("leader_xp", 25) });
            AddMain("QST_082", "pve_first_wins", 4, "QST_081", new Text2("Bảo vệ đảo — Làm quen", "Island Defender — Getting Started"), new Text2("Thắng lần đầu màn PvE tổng cộng 4 màn kể từ khi tạo đảo.", "Earn first-clear victories in 4 PvE stages since founding your island."), new[] { R("gold", 100), R("leader_xp", 50) });
            AddMain("QST_083", "pve_first_wins", 6, "QST_082", new Text2("Bảo vệ đảo — Vững bước", "Island Defender — Finding Your Feet"), new Text2("Thắng lần đầu màn PvE tổng cộng 6 màn kể từ khi tạo đảo.", "Earn first-clear victories in 6 PvE stages since founding your island."), new[] { R("gold", 150), R("leader_xp", 75), I("ITM_001", 1) });
            AddMain("QST_084", "pve_first_wins", 8, "QST_083", new Text2("Bảo vệ đảo — Gom góp", "Island Defender — Stockpiling"), new Text2("Thắng lần đầu màn PvE tổng cộng 8 màn kể từ khi tạo đảo.", "Earn first-clear victories in 8 PvE stages since founding your island."), new[] { R("gold", 200), R("leader_xp", 100) });
            AddMain("QST_085", "pve_first_wins", 10, "QST_084", new Text2("Bảo vệ đảo — Mở rộng", "Island Defender — Expansion"), new Text2("Thắng lần đầu màn PvE tổng cộng 10 màn kể từ khi tạo đảo.", "Earn first-clear victories in 10 PvE stages since founding your island."), new[] { R("gold", 250), R("leader_xp", 125) });
            AddMain("QST_086", "pve_first_wins", 12, "QST_085", new Text2("Bảo vệ đảo — Chăm chỉ", "Island Defender — Diligence"), new Text2("Thắng lần đầu màn PvE tổng cộng 12 màn kể từ khi tạo đảo.", "Earn first-clear victories in 12 PvE stages since founding your island."), new[] { R("gold", 300), R("leader_xp", 150), I("ITM_001", 1) });
            AddMain("QST_087", "pve_first_wins", 14, "QST_086", new Text2("Bảo vệ đảo — Thành thạo", "Island Defender — Proficiency"), new Text2("Thắng lần đầu màn PvE tổng cộng 14 màn kể từ khi tạo đảo.", "Earn first-clear victories in 14 PvE stages since founding your island."), new[] { R("gold", 350), R("leader_xp", 175) });
            AddMain("QST_088", "pve_first_wins", 16, "QST_087", new Text2("Bảo vệ đảo — Bền bỉ", "Island Defender — Perseverance"), new Text2("Thắng lần đầu màn PvE tổng cộng 16 màn kể từ khi tạo đảo.", "Earn first-clear victories in 16 PvE stages since founding your island."), new[] { R("gold", 400), R("leader_xp", 200) });
            AddMain("QST_089", "pve_first_wins", 18, "QST_088", new Text2("Bảo vệ đảo — Chuyên nghiệp", "Island Defender — Expert"), new Text2("Thắng lần đầu màn PvE tổng cộng 18 màn kể từ khi tạo đảo.", "Earn first-clear victories in 18 PvE stages since founding your island."), new[] { R("gold", 450), R("leader_xp", 225), I("ITM_001", 1) });
            AddMain("QST_090", "pve_first_wins", 20, "QST_089", new Text2("Bảo vệ đảo — Bậc thầy", "Island Defender — Master"), new Text2("Thắng lần đầu màn PvE tổng cộng 20 màn kể từ khi tạo đảo.", "Earn first-clear victories in 20 PvE stages since founding your island."), new[] { R("gold", 500), R("leader_xp", 250) });
            AddMain("QST_091", "breed_eggs", 1, null, new Text2("Dòng giống — Khởi đầu", "Bloodlines — First Steps"), new Text2("Hoàn thành lai và nhận trứng tổng cộng 1 trứng kể từ khi tạo đảo.", "Complete breeding and receive a total of 1 egg since founding your island."), new[] { R("gold", 50), R("leader_xp", 25) });
            AddMain("QST_092", "breed_eggs", 2, "QST_091", new Text2("Dòng giống — Làm quen", "Bloodlines — Getting Started"), new Text2("Hoàn thành lai và nhận trứng tổng cộng 2 trứng kể từ khi tạo đảo.", "Complete breeding and receive a total of 2 eggs since founding your island."), new[] { R("gold", 100), R("leader_xp", 50) });
            AddMain("QST_093", "breed_eggs", 3, "QST_092", new Text2("Dòng giống — Vững bước", "Bloodlines — Finding Your Feet"), new Text2("Hoàn thành lai và nhận trứng tổng cộng 3 trứng kể từ khi tạo đảo.", "Complete breeding and receive a total of 3 eggs since founding your island."), new[] { R("gold", 150), R("leader_xp", 75), I("ITM_001", 1) });
            AddMain("QST_094", "breed_eggs", 4, "QST_093", new Text2("Dòng giống — Gom góp", "Bloodlines — Stockpiling"), new Text2("Hoàn thành lai và nhận trứng tổng cộng 4 trứng kể từ khi tạo đảo.", "Complete breeding and receive a total of 4 eggs since founding your island."), new[] { R("gold", 200), R("leader_xp", 100) });
            AddMain("QST_095", "breed_eggs", 5, "QST_094", new Text2("Dòng giống — Mở rộng", "Bloodlines — Expansion"), new Text2("Hoàn thành lai và nhận trứng tổng cộng 5 trứng kể từ khi tạo đảo.", "Complete breeding and receive a total of 5 eggs since founding your island."), new[] { R("gold", 250), R("leader_xp", 125) });
            AddMain("QST_096", "breed_eggs", 6, "QST_095", new Text2("Dòng giống — Chăm chỉ", "Bloodlines — Diligence"), new Text2("Hoàn thành lai và nhận trứng tổng cộng 6 trứng kể từ khi tạo đảo.", "Complete breeding and receive a total of 6 eggs since founding your island."), new[] { R("gold", 300), R("leader_xp", 150), I("ITM_001", 1) });
            AddMain("QST_097", "breed_eggs", 7, "QST_096", new Text2("Dòng giống — Thành thạo", "Bloodlines — Proficiency"), new Text2("Hoàn thành lai và nhận trứng tổng cộng 7 trứng kể từ khi tạo đảo.", "Complete breeding and receive a total of 7 eggs since founding your island."), new[] { R("gold", 350), R("leader_xp", 175) });
            AddMain("QST_098", "breed_eggs", 8, "QST_097", new Text2("Dòng giống — Bền bỉ", "Bloodlines — Perseverance"), new Text2("Hoàn thành lai và nhận trứng tổng cộng 8 trứng kể từ khi tạo đảo.", "Complete breeding and receive a total of 8 eggs since founding your island."), new[] { R("gold", 400), R("leader_xp", 200) });
            AddMain("QST_099", "breed_eggs", 9, "QST_098", new Text2("Dòng giống — Chuyên nghiệp", "Bloodlines — Expert"), new Text2("Hoàn thành lai và nhận trứng tổng cộng 9 trứng kể từ khi tạo đảo.", "Complete breeding and receive a total of 9 eggs since founding your island."), new[] { R("gold", 450), R("leader_xp", 225), I("ITM_001", 1) });
            AddMain("QST_100", "breed_eggs", 10, "QST_099", new Text2("Dòng giống — Bậc thầy", "Bloodlines — Master"), new Text2("Hoàn thành lai và nhận trứng tổng cộng 10 trứng kể từ khi tạo đảo.", "Complete breeding and receive a total of 10 eggs since founding your island."), new[] { R("gold", 500), R("leader_xp", 250) });
            AddDaily("DLY_01", "collect_any", 3, new[] { R("gold", 20) });
            AddDaily("DLY_02", "feed_food", 100, new[] { R("gold", 20) });
            AddDaily("DLY_03", "build_steps_or_pve_win", 1, new[] { R("gold", 20) });
            AddDaily("DLY_04", "collect_food", 200, new[] { R("gold", 20) });
            AddDaily("DLY_05", "visit_dragon_profile", 1, new[] { R("gold", 20) });
            DailyChest("DAILY_COMPLETE_3", 3, new[] { R("gold", 100), I("ITM_001", 1) });
            AddWeekly("WKL_01", "daily_complete", 1, new[] { I("ITM_003", 1) });
            AddWeekly("WKL_02", "collect_any", 15, new[] { R("gold", 200) });
            AddWeekly("WKL_03", "feed_food", 500, new[] { I("ITM_006", 1) });
            AddWeekly("WKL_04", "build_steps_or_pve_win", 5, new[] { R("diamond", 10) });
            AddWeekly("WKL_05", "daily_complete", 5, new[] { I("ITM_001", 5) });
            AddWeekly("WEEKLY_MATERIALS", "daily_complete", 3, new[] { I("ITM_002", 3), I("ITM_003", 2), I("ITM_004", 1), I("ITM_005", 1), I("ITM_006", 2), I("ITM_087", 2) });
            AddExtra("WEEKLY_ENHANCE", "daily_complete", 3, new[] { I("ITM_088", 8) });
            AddExtra("WEEKLY_PVE_BOOKS", "rewarded_pve_wins", 3, new[] { I("ITM_001", 3) });
            // Tên vật phẩm, loài trứng trong phần thưởng (localization core-vi-en-v1).
            ItemNames["ITM_001"] = new Text2("Sách kỹ năng", "Skill Book");
            ItemNames["ITM_002"] = new Text2("Tăng tốc 1 phút", "1-Minute Speedup");
            ItemNames["ITM_003"] = new Text2("Tăng tốc 5 phút", "5-Minute Speedup");
            ItemNames["ITM_004"] = new Text2("Tăng tốc 15 phút", "15-Minute Speedup");
            ItemNames["ITM_005"] = new Text2("Tăng tốc 60 phút", "60-Minute Speedup");
            ItemNames["ITM_006"] = new Text2("Mảnh Tinh hoa", "Essence Fragment");
            ItemNames["ITM_087"] = new Text2("Xúc tác tăng trưởng", "Growth Catalyst");
            SpeciesNames["DRG_021"] = new Text2("Rồng Gió", "Wind Dragon");
            SpeciesNames["DRG_022"] = new Text2("Rồng Tuyết", "Snow Dragon");
            SpeciesNames["DRG_023"] = new Text2("Rồng Chớp", "Lightning Dragon");
            SpeciesNames["DRG_024"] = new Text2("Rồng Nắng", "Sunlight Dragon");
            SpeciesNames["DRG_025"] = new Text2("Rồng Sương", "Mist Dragon");
            SpeciesNames["DRG_026"] = new Text2("Rồng Nước", "Water Dragon");
            SpeciesNames["DRG_027"] = new Text2("Rồng San Hô", "Coral Dragon");
            SpeciesNames["DRG_028"] = new Text2("Rồng Sóng", "Wave Dragon");
            SpeciesNames["DRG_029"] = new Text2("Rồng Hàn Hải", "Frostsea Dragon");
            SpeciesNames["DRG_030"] = new Text2("Rồng Vực Sâu", "Abyss Dragon");
        }
    }
}
