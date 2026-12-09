// Sinh từ GameData/GCD-1.0/story_chapters.json và story_quests.json. Không sửa tay.
// Gói bản địa hóa chưa có chữ cốt truyện: tên, tóm tắt, thoại chỉ có tiếng Việt (bản en dùng chung).
using System;
using System.Collections.Generic;

namespace Dravio.Domain.State
{
    public sealed class StoryChapterDef
    {
        public string Id;
        public string Name, Npc, Summary;
        /// <summary>Chỉ gợi ý, không khóa (mandatory_for_hq: false).</summary>
        public int RecommendedHq;
        public string[] QuestIds;
        public int Number => int.Parse(Id.Substring(4));
    }

    public sealed class StoryQuestDef
    {
        public string Id, ChapterId;
        public string Name, Description, DialogueStart, DialogueComplete;
        public string Event;
        public long Threshold;
        public string Previous;
        public QuestReward[] Rewards;
    }

    /// <summary>Hành trình đảo P1: 5 chương × 5 nhiệm vụ, không bắt buộc, tính cả việc đã làm trước (S27 §1).</summary>
    public sealed class StoryCatalog
    {
        public const string ClaimEndpoint = "UI_story_claim";
        public readonly List<StoryChapterDef> Chapters = new List<StoryChapterDef>();
        readonly Dictionary<string, StoryQuestDef> _quests = new Dictionary<string, StoryQuestDef>(StringComparer.Ordinal);

        public static readonly StoryCatalog P1 = Create();

        public StoryQuestDef Get(string id) => id != null && _quests.TryGetValue(id, out var d) ? d : null;
        public StoryChapterDef Chapter(string id) => Chapters.Find(c => c.Id == id);

        static QuestReward Res(string id, long n) => new QuestReward { Type = QuestReward.Kind.Resource, Id = id, Qty = n };
        static QuestReward Item(string id, long n) => new QuestReward { Type = QuestReward.Kind.Item, Id = id, Qty = n };

        void Chapter(string id, string name, string npc, string summary, int hq, string[] quests) =>
            Chapters.Add(new StoryChapterDef { Id = id, Name = name, Npc = npc, Summary = summary, RecommendedHq = hq, QuestIds = quests });

        void Quest(string id, string chapter, string name, string desc, string start, string complete, string ev, long threshold, string prev, QuestReward[] rewards) =>
            _quests[id] = new StoryQuestDef { Id = id, ChapterId = chapter, Name = name, Description = desc, DialogueStart = start, DialogueComplete = complete, Event = ev, Threshold = threshold, Previous = prev, Rewards = rewards };

        static StoryCatalog Create()
        {
            var c = new StoryCatalog();
            c.Chapter("CHP_001", "Mầm sống", "Người giữ bến", "Hòn đảo cần nền móng để đàn rồng có chỗ trở về.", 3, new[] { "STQ_001", "STQ_002", "STQ_003", "STQ_004", "STQ_005" });
            c.Chapter("CHP_002", "Bờ đá", "Thợ đá", "Những vết khắc dẫn tới một tổ cổ.", 5, new[] { "STQ_006", "STQ_007", "STQ_008", "STQ_009", "STQ_010" });
            c.Chapter("CHP_003", "Hang sương", "Người ghi chép", "Ánh sáng dưới hang hé lộ nguồn tinh thể.", 10, new[] { "STQ_011", "STQ_012", "STQ_013", "STQ_014", "STQ_015" });
            c.Chapter("CHP_004", "Đỉnh gió", "Người canh đỉnh", "Những ngọn gió giữ đường đến di tích.", 18, new[] { "STQ_016", "STQ_017", "STQ_018", "STQ_019", "STQ_020" });
            c.Chapter("CHP_005", "Di tích", "Người giữ di tích", "Hộ Thần chỉ thử lòng người giữ đảo, không cần bị hủy diệt.", 25, new[] { "STQ_021", "STQ_022", "STQ_023", "STQ_024", "STQ_025" });
            c.Quest("STQ_001", "CHP_001", "Gom thức ăn đầu tiên", "Thu hoạch để có thức ăn chăm đàn.", "Hòn đảo cần nền móng để đàn rồng có chỗ trở về.", "Đủ thức ăn rồi. Mầm sống cần được chăm từng ngày.", "collect_food", 200, null, new[] { Res("gold", 100), Res("leader_xp", 75) });
            c.Quest("STQ_002", "CHP_001", "Dựng những mái nhà", "Hoàn thành bốn cấp công trình.", "Hoàn thành bốn cấp công trình.", "Những mái nhà đầu tiên đã đứng vững.", "build_steps", 4, "STQ_001", new[] { Res("gold", 100), Res("leader_xp", 75) });
            c.Quest("STQ_003", "CHP_001", "Bến mới", "Nâng nhà chính lên cấp 3.", "Nâng nhà chính lên cấp 3.", "Từ đây ta có thể mở rộng công việc.", "hq_level", 3, "STQ_002", new[] { Res("gold", 100), Res("leader_xp", 75) });
            c.Quest("STQ_004", "CHP_001", "Tiếng gọi trong rừng", "Vượt hai thử thách đầu.", "Vượt hai thử thách đầu.", "Khu rừng yên ổn hơn rồi.", "pve_first_wins", 2, "STQ_003", new[] { Res("gold", 100), Res("leader_xp", 75) });
            c.Quest("STQ_005", "CHP_001", "Người bạn thứ hai", "Nhận hai rồng đã ấp.", "Nhận hai rồng đã ấp.", "Đàn rồng không còn chỉ có một cá thể.", "hatch_eggs", 2, "STQ_004", new[] { Res("gold", 100), Res("leader_xp", 75), Item("ITM_001", 1) });
            c.Quest("STQ_006", "CHP_002", "Đá cho nền móng", "Thu đá từ mỏ.", "Những vết khắc dẫn tới một tổ cổ.", "Đá đã đủ cho nền đảo.", "collect_stone", 2000, "STQ_005", new[] { Res("gold", 200), Res("leader_xp", 150) });
            c.Quest("STQ_007", "CHP_002", "Cánh cửa thời đại II", "Nâng nhà chính.", "Nâng nhà chính.", "Thời đại mới mở ra nhiều công việc.", "hq_level", 5, "STQ_006", new[] { Res("gold", 200), Res("leader_xp", 150) });
            c.Quest("STQ_008", "CHP_002", "Đàn rồng lớn lên", "Bồi dưỡng rồng.", "Bồi dưỡng rồng.", "Đàn rồng đã có thêm sức.", "feed_food", 4000, "STQ_007", new[] { Res("gold", 200), Res("leader_xp", 150) });
            c.Quest("STQ_009", "CHP_002", "Trụ đá thức tỉnh", "Vượt thử thách bờ đá.", "Vượt thử thách bờ đá.", "Trụ đá đã ngừng rung chuyển.", "pve_first_wins", 8, "STQ_008", new[] { Res("gold", 200), Res("leader_xp", 150) });
            c.Quest("STQ_010", "CHP_002", "Đảo vững vàng", "Hoàn thành cấp công trình.", "Hoàn thành cấp công trình.", "Hòn đảo có nền móng chắc chắn.", "build_steps", 15, "STQ_009", new[] { Res("gold", 200), Res("leader_xp", 150), Item("ITM_001", 1) });
            c.Quest("STQ_011", "CHP_003", "Ánh tinh thể", "Mở thời đại III.", "Ánh sáng dưới hang hé lộ nguồn tinh thể.", "Mỏ tinh thể có thể hoạt động.", "hq_level", 10, "STQ_010", new[] { Res("gold", 300), Res("leader_xp", 225) });
            c.Quest("STQ_012", "CHP_003", "Gỗ cho chuyến đi", "Thu hoạch gỗ.", "Thu hoạch gỗ.", "Kho gỗ đã sẵn sàng.", "collect_wood", 10000, "STQ_011", new[] { Res("gold", 300), Res("leader_xp", 225) });
            c.Quest("STQ_013", "CHP_003", "Vực nước ngầm", "Vượt thử thách hang.", "Vượt thử thách hang.", "Vực nước ngầm không còn cản đường.", "pve_first_wins", 12, "STQ_012", new[] { Res("gold", 300), Res("leader_xp", 225) });
            c.Quest("STQ_014", "CHP_003", "Đàn trưởng thành", "Bồi dưỡng đội rồng.", "Bồi dưỡng đội rồng.", "Đội rồng đã đủ kinh nghiệm.", "feed_food", 20000, "STQ_013", new[] { Res("gold", 300), Res("leader_xp", 225) });
            c.Quest("STQ_015", "CHP_003", "Nền tảng mới", "Nâng cấp đảo.", "Nâng cấp đảo.", "Những công trình mới thay đổi đường chân trời.", "build_steps", 30, "STQ_014", new[] { Res("gold", 300), Res("leader_xp", 225), Item("ITM_001", 1) });
            c.Quest("STQ_016", "CHP_004", "Đảo trên cao", "Mở thời đại IV.", "Những ngọn gió giữ đường đến di tích.", "Hòn đảo bước vào thời thịnh vượng.", "hq_level", 18, "STQ_015", new[] { Res("gold", 400), Res("leader_xp", 300) });
            c.Quest("STQ_017", "CHP_004", "Kho vàng", "Thu vàng.", "Thu vàng.", "Vàng là công cụ, không phải đích đến.", "collect_gold", 60000, "STQ_016", new[] { Res("gold", 400), Res("leader_xp", 300) });
            c.Quest("STQ_018", "CHP_004", "Bóng núi", "Vượt boss đỉnh gió.", "Vượt boss đỉnh gió.", "Bóng Núi đã chấp nhận chúng ta.", "pve_first_wins", 16, "STQ_017", new[] { Res("gold", 400), Res("leader_xp", 300) });
            c.Quest("STQ_019", "CHP_004", "Vững như núi", "Thu đá.", "Thu đá.", "Đường đá đã nối liền các khu.", "collect_stone", 40000, "STQ_018", new[] { Res("gold", 400), Res("leader_xp", 300) });
            c.Quest("STQ_020", "CHP_004", "Đảo thịnh vượng", "Hoàn thành cấp công trình.", "Hoàn thành cấp công trình.", "Đàn rồng có một nơi trở về.", "build_steps", 50, "STQ_019", new[] { Res("gold", 400), Res("leader_xp", 300), Item("ITM_001", 1) });
            c.Quest("STQ_021", "CHP_005", "Đường vào di tích", "Nâng nhà chính.", "Hộ Thần chỉ thử lòng người giữ đảo, không cần bị hủy diệt.", "Cổng di tích đã hiện ra.", "hq_level", 21, "STQ_020", new[] { Res("gold", 500), Res("leader_xp", 375) });
            c.Quest("STQ_022", "CHP_005", "Sân cổ", "Vượt 19 màn.", "Vượt 19 màn.", "Chỉ còn thử thách cuối.", "pve_first_wins", 19, "STQ_021", new[] { Res("gold", 500), Res("leader_xp", 375) });
            c.Quest("STQ_023", "CHP_005", "Đỉnh cao", "Nâng nhà chính tối đa.", "Nâng nhà chính tối đa.", "Nhà chính đã đạt cấp tối đa.", "hq_level", 25, "STQ_022", new[] { Res("gold", 500), Res("leader_xp", 375) });
            c.Quest("STQ_024", "CHP_005", "Lời hứa với đảo", "Vượt Hộ Thần.", "Vượt Hộ Thần.", "Hộ Thần đã công nhận người giữ đảo.", "pve_first_wins", 20, "STQ_023", new[] { Res("gold", 500), Res("leader_xp", 375) });
            c.Quest("STQ_025", "CHP_005", "Ngôi nhà lâu dài", "Hoàn thành công việc xây.", "Hoàn thành công việc xây.", "Hành trình vẫn tiếp tục cùng đàn rồng.", "build_steps", 75, "STQ_024", new[] { Res("gold", 500), Res("leader_xp", 375), Item("ITM_001", 1) });
            return c;
        }
    }
}
