// Sinh từ GameData/GCD-1.0/story_chapters.json và story_quests.json. Không sửa tay.
// Gói bản địa hóa chưa có chữ cốt truyện: tên, tóm tắt, thoại chỉ có tiếng Việt (bản en dùng chung).
using System;
using System.Collections.Generic;

namespace WingsToLight.Domain.State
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
        /// <summary>Lời Rồng Mộc, hiện sau thoại hoàn thành. Chỉ Thủ lĩnh nghe được.</summary>
        public string DialogueCompanion;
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

        void Quest(string id, string chapter, string name, string desc, string start, string complete, string companion, string ev, long threshold, string prev, QuestReward[] rewards) =>
            _quests[id] = new StoryQuestDef { Id = id, ChapterId = chapter, Name = name, Description = desc, DialogueStart = start, DialogueComplete = complete, DialogueCompanion = companion, Event = ev, Threshold = threshold, Previous = prev, Rewards = rewards };

        static StoryCatalog Create()
        {
            var c = new StoryCatalog();
            c.Chapter("CHP_001", "Chuyến đò trả trước", "Bà Mây", "Có người đã trả tiền đò cho bạn, từ rất lâu rồi.", 3, new[] { "STQ_001", "STQ_002", "STQ_003", "STQ_004", "STQ_005" });
            c.Chapter("CHP_002", "Hai dấu trên cột nhà", "Cả Đẽo", "Cột nhà có hai chữ ký. Một của người, một thì không.", 5, new[] { "STQ_006", "STQ_007", "STQ_008", "STQ_009", "STQ_010" });
            c.Chapter("CHP_003", "Trang sổ bị xé", "Thầy Lục", "Sổ gia phả thiếu đúng một trang. Trang chép về đảo này.", 10, new[] { "STQ_011", "STQ_012", "STQ_013", "STQ_014", "STQ_015" });
            c.Chapter("CHP_004", "Ngọn đèn trên di tích", "Ngàn", "Đêm nào di tích cũng sáng đèn. Ở đó đâu có ai.", 18, new[] { "STQ_016", "STQ_017", "STQ_018", "STQ_019", "STQ_020" });
            c.Chapter("CHP_005", "Ba tiếng chuông", "Giọng trong sương", "Có người đã đợi rất lâu, chỉ để hỏi bạn một câu.", 25, new[] { "STQ_021", "STQ_022", "STQ_023", "STQ_024", "STQ_025" });
            c.Quest("STQ_001", "CHP_001", "Bữa cơm đầu tiên", "Thu hoạch để có thức ăn chăm đàn.", "Tiền đò của Thủ lĩnh, có người trả rồi. Trả từ đời bà cố ta cơ. Ăn no đi đã, rồi ta kể.", "Bà cố dặn: chở người ấy tới hòn đảo có sẵn nhà. Ta cứ tưởng bà nói đùa.", "Có sẵn nhà thật mà. Có cả tổ nữa. Ai làm cho tớ thế nhỉ?", "collect_food", 200, null, new[] { Res("gold", 100), Res("leader_xp", 75) });
            c.Quest("STQ_002", "CHP_001", "Cánh cửa quá rộng", "Hoàn thành bốn cấp công trình.", "Nhà hoang bao đời mà cột kèo còn thơm mùi gỗ mới. Thủ lĩnh dựng thêm mái đi. Ta ngủ dưới đò cho chắc.", "Để ý cái cửa chưa? Nó rộng gấp ba cửa thường. Người thì cần gì cửa to thế.", "Tớ chui vừa! Lớn gấp mười chắc vẫn vừa.", "build_steps", 4, "STQ_001", new[] { Res("gold", 100), Res("leader_xp", 75) });
            c.Quest("STQ_003", "CHP_001", "Chiếc chuông dưới sàn", "Nâng nhà chính lên cấp 3.", "Sàn nhà chính có chỗ gõ nghe rỗng. Nâng nhà lên là biết ngay. Ta già rồi, ta không chui đâu.", "Một cái chuông đò! Trên chuông khắc: Về thì rung nhé. Chuông của nhà ta, sao lại nằm ở đây?", "Tiếng này tớ nghe rồi. Nghe từ hồi còn trong trứng.", "hq_level", 3, "STQ_002", new[] { Res("gold", 100), Res("leader_xp", 75) });
            c.Quest("STQ_004", "CHP_001", "Tiếng gọi trong rừng", "Vượt hai thử thách đầu.", "Chuông vừa kêu, cả khu rừng xôn xao. Lũ sói rêu xưa nay đâu có dữ. Chắc sương làm chúng sợ.", "Lạ chưa, chúng chạy vào chỗ sương dày nhất. Sợ sương thì ai lại trốn vào sương?", "Chúng không trốn. Chúng về canh cái gì ấy.", "pve_first_wins", 2, "STQ_003", new[] { Res("gold", 100), Res("leader_xp", 75) });
            c.Quest("STQ_005", "CHP_001", "Người bạn thứ hai", "Nhận hai rồng đã ấp.", "Rồng Mộc cứ lượn quanh tổ từ chiều. Làm bộ tình cờ đi ngang thôi. Có em rồi, đứa nào chẳng thế.", "Hai đứa ngủ chung một tổ rồi kìa. Tổ này còn chỗ cho cả chục đứa. Ai đan nó hẳn đã mong nhà đông.", "Tớ nhường em chỗ ấm rồi. Một nửa thôi nhé.", "hatch_eggs", 2, "STQ_004", new[] { Res("gold", 100), Res("leader_xp", 75), Item("ITM_001", 1) });
            c.Quest("STQ_006", "CHP_002", "Dấu đục của cụ tổ", "Thu đá từ mỏ.", "Tôi là Cả Đẽo, tới xem cây cột nhà. Dấu đục trên đó là của nhà tôi. Mà nhà tôi có ai ra đảo đâu!", "Đúng loại đá cụ tổ tôi hay dùng. Cụ từng ở đây mà giấu cả họ. Gan thật.", "Chú ấy nói chuyện với cột nhà. Cột không đáp đâu, tớ thử rồi.", "collect_stone", 2000, "STQ_005", new[] { Res("gold", 200), Res("leader_xp", 150) });
            c.Quest("STQ_007", "CHP_002", "Chữ ký thứ hai", "Nâng nhà chính.", "Nâng nhà lên đi, tôi soi cho rõ. Cột cái có tới hai dấu. Một của cụ tôi, một thì lạ hoắc.", "Dấu kia là vuốt rồng! Thợ với rồng ký chung một cây cột. Nhà này hai bên cùng dựng.", "Tớ ướm thử rồi. Vuốt tớ bé hơn. Bé hơn nhiều lắm.", "hq_level", 5, "STQ_006", new[] { Res("gold", 200), Res("leader_xp", 150) });
            c.Quest("STQ_008", "CHP_002", "Đàn rồng khuân đá", "Bồi dưỡng rồng.", "Tôi dạy đàn rồng khuân đá. Chúng dạy lại tôi cách ngủ trưa. Cho chúng ăn thêm đi, tôi thua rồi.", "Lớn trông thấy! Đứa giống nhau cái vảy, đứa giống cái nết. Bảo sao cụ tôi khắc cả đàn lên vách.", "Tớ dài thêm một đốt đuôi. Đo đi! Đo lại đi!", "feed_food", 4000, "STQ_007", new[] { Res("gold", 200), Res("leader_xp", 150) });
            c.Quest("STQ_009", "CHP_002", "Trụ đá thức tỉnh", "Vượt thử thách bờ đá.", "Trụ đá ngoài bờ cứ rung lên khi sương dày. Golem Cổ chắn ở đó, không cho ai qua. Nó canh cái gì vậy?", "Nó đâu có hỏng, nó đang làm đúng việc. Sau lưng nó khắc một hàng chữ. Đừng đánh thức bọn trẻ.", "Bọn trẻ nào cơ? Khoan. Là tớ à?", "pve_first_wins", 8, "STQ_008", new[] { Res("gold", 200), Res("leader_xp", 150) });
            c.Quest("STQ_010", "CHP_002", "Bản vẽ dưới chân trụ", "Hoàn thành cấp công trình.", "Dưới chân trụ có bản vẽ của cụ tôi. Cứ xây theo xem ra hình gì. Thợ mà không tò mò thì bỏ nghề.", "Ra rồi! Nhà ở giữa, xung quanh toàn là tổ. Cả hòn đảo này là một cái nôi.", "Nôi to thế này cơ mà. Vậy những bạn khác đâu?", "build_steps", 15, "STQ_009", new[] { Res("gold", 200), Res("leader_xp", 150), Item("ITM_001", 1) });
            c.Quest("STQ_011", "CHP_003", "Ánh tinh thể", "Mở thời đại III.", "Ta là Lục, giữ sổ gia phả sáu dòng rồng. Sổ bị xé đúng một trang. Trang đó chép về đảo này.", "Tinh thể dưới hang giữ được hình vân vảy. Mỗi vệt sáng là một con rồng từng sống. Sổ của ta hóa ra mỏng quá.", "Nhiều bạn thế. Sao chỉ mình tớ dậy sớm?", "hq_level", 10, "STQ_010", new[] { Res("gold", 300), Res("leader_xp", 225) });
            c.Quest("STQ_012", "CHP_003", "Giá sách cho vách hang", "Thu hoạch gỗ.", "Ta cần gỗ đóng giá, chép lại cả vách hang. Bà Mây bảo ta chép tới già cũng không xong. Ta già sẵn rồi, lo gì.", "Con nhận nửa vân của cha, nửa vân của mẹ. Vân của Rồng Mộc khớp một nửa trên vách. Nửa đó dẫn xuống vực.", "Nửa nào? Nửa có cái đuôi đẹp phải không?", "collect_wood", 10000, "STQ_011", new[] { Res("gold", 300), Res("leader_xp", 225) });
            c.Quest("STQ_013", "CHP_003", "Vực nước ngầm", "Vượt thử thách hang.", "Hải Vương giữ vực nước ngầm. Tính khí nó thất thường lắm. Ta sẽ cổ vũ, từ trên bờ.", "Đáy vực có cả một ổ trứng đang ngủ! Sương đọng quanh trứng, ấm như chăn. Bốn mươi năm nay ta chép sai rồi.", "Tớ nhớ ra rồi. Trong trứng không lạnh. Có ai đắp chăn cho tớ.", "pve_first_wins", 12, "STQ_012", new[] { Res("gold", 300), Res("leader_xp", 225) });
            c.Quest("STQ_014", "CHP_003", "Nét ẩn qua một đời", "Bồi dưỡng đội rồng.", "Có nét ẩn cả một đời, tới đời cháu mới hiện. Nuôi đàn cho lớn đi, ta muốn tận mắt xem. Chữ trong sổ không biết cựa quậy.", "Nhìn chúng, ta đọc được cả ông bà chúng. Không nét nào mất hẳn. Chúng chỉ ngủ thôi.", "Em kia ngáp giống hệt tớ! Thầy chép vào đi!", "feed_food", 20000, "STQ_013", new[] { Res("gold", 300), Res("leader_xp", 225) });
            c.Quest("STQ_015", "CHP_003", "Hình của sương", "Nâng cấp đảo.", "Bà Mây bảo sương là điềm gở. Ta cãi rằng sương chỉ là sương. Xây cao lên, để xem ai đúng.", "Cả hai đều sai. Nhìn từ trên cao, sương cuộn thành vòng. Như cái đuôi ôm quanh ổ.", "Tớ biết cái vòng ấy. Tớ từng ngủ ở giữa.", "build_steps", 30, "STQ_014", new[] { Res("gold", 300), Res("leader_xp", 225), Item("ITM_001", 1) });
            c.Quest("STQ_016", "CHP_004", "Ánh đèn đáp lại", "Mở thời đại IV.", "Tôi là Ngàn, gác đỉnh gió. Đêm nào trên di tích cũng có ánh đèn. Tôi ghi lại hết, chưa ai hỏi tới.", "Đảo mình lên đèn, ánh sáng kia đáp lại. Chớp ba lần, nghỉ, rồi ba lần. Đúng nhịp chuông đò của bà tôi.", "Nó đang đếm đấy. Đếm xem bọn mình đủ chưa.", "hq_level", 18, "STQ_015", new[] { Res("gold", 400), Res("leader_xp", 300) });
            c.Quest("STQ_017", "CHP_004", "Đồng vàng trả đò", "Thu vàng.", "Bà tôi còn giữ đồng vàng trả tiền đò. Tôi muốn so với vàng của đảo. Gom giúp tôi một mẻ.", "Khớp rồi. Vàng trả đò lấy từ chính đảo này. Người mời Thủ lĩnh chưa từng rời đảo.", "Vậy người ấy còn ở đây. Ngay gần mình thôi.", "collect_gold", 60000, "STQ_016", new[] { Res("gold", 400), Res("leader_xp", 300) });
            c.Quest("STQ_018", "CHP_004", "Bóng Núi", "Vượt boss đỉnh gió.", "Bóng Núi chặn đường lên. Tôi gác cạnh nó sáu năm rồi. Nó chỉ nhìn, như đang chờ ai.", "Nó tránh sang bên rồi cúi đầu. Không phải chào tôi đâu. Nó chào Rồng Mộc.", "Ơ, chào bạn. Mình quen nhau à?", "pve_first_wins", 16, "STQ_017", new[] { Res("gold", 400), Res("leader_xp", 300) });
            c.Quest("STQ_019", "CHP_004", "Dấu vuốt đi lên", "Thu đá.", "Đường lên di tích sập mất nhiều đoạn. Cả Đẽo nhận sửa, vừa làm vừa hát. Gom đá nhanh giúp tôi, khổ tai lắm.", "Đường thông rồi. Có dấu vuốt in trên đá, cỡ rất lớn. Chỉ có dấu đi lên, không có dấu đi xuống.", "Lên rồi ở lại luôn. Một mình. Lâu thế cơ à?", "collect_stone", 40000, "STQ_018", new[] { Res("gold", 400), Res("leader_xp", 300) });
            c.Quest("STQ_020", "CHP_004", "Bữa cơm đủ mặt", "Hoàn thành cấp công trình.", "Bà tôi, thầy Lục, chú Đẽo đều ở lại đảo. Lần đầu tôi thấy họ ngồi chung mâm. Xây thêm đi, sắp thiếu chỗ rồi.", "Đêm nay đảo sáng nhất từ trước tới giờ. Đèn trên di tích thôi chớp. Nó sáng hẳn, như cửa vừa mở.", "Tớ hơi run. Cậu đi cùng tớ nhé?", "build_steps", 50, "STQ_019", new[] { Res("gold", 400), Res("leader_xp", 300), Item("ITM_001", 1) });
            c.Quest("STQ_021", "CHP_005", "Ngươi đến để lấy gì", "Nâng nhà chính.", "Lâu lắm mới có tiếng chân trên bậc đá. Ngươi đến để lấy gì? Trứng, vàng, hay tiếng tăm?", "Ngươi không đáp, ngươi xây nhà. Đã từng có một người như thế. Cửa mở rồi, vào đi.", "Giọng này, tớ từng ngủ quên vì giọng này.", "hq_level", 21, "STQ_020", new[] { Res("gold", 500), Res("leader_xp", 375) });
            c.Quest("STQ_022", "CHP_005", "Những kẻ canh giấc", "Vượt 19 màn.", "Trong sân là những kẻ canh giấc ngủ. Chúng đã đuổi mọi kẻ chỉ đến để lấy. Cho ta xem ngươi có khác không.", "Rồng mệt, ngươi cho nghỉ. Rồng đói, ngươi cho ăn. Người ấy ngày xưa cũng vậy.", "Người ấy là ai? Kể tiếp đi mà!", "pve_first_wins", 19, "STQ_021", new[] { Res("gold", 500), Res("leader_xp", 375) });
            c.Quest("STQ_023", "CHP_005", "Ba tiếng chuông", "Nâng nhà chính tối đa.", "Người ấy dựng nhà để còn có chỗ về. Rồi biển dâng, người phải đưa dân đi. Ta ở lại, lấy sương ru bọn trẻ ngủ. Xây xong nhà thì rung chuông nhé.", "Ba tiếng chuông, ta nghe rõ rồi. Người ấy hẹn đúng ba tiếng. Lên đây, dắt theo đứa nhỏ của ta.", "Đứa nhỏ của ta? Là tớ sao?", "hq_level", 25, "STQ_022", new[] { Res("gold", 500), Res("leader_xp", 375) });
            c.Quest("STQ_024", "CHP_005", "Lời hứa với đảo", "Vượt Hộ Thần.", "Hộ Thần chỉ là áo đá ta mượn, đánh không đau đâu. Ta giữ sương lâu quá, quên cả cách buông. Cho ta tin rằng có thể buông. Đừng nương tay!", "Đủ rồi. Ngươi có đôi mắt của người ấy. Lời hứa đó, ngươi không hề biết mà vẫn giữ. Sương ơi, tan đi. Trời sáng rồi. Mộc à, lại đây với mẹ.", "Mẹ ơi. Con dậy rồi đây.", "pve_first_wins", 20, "STQ_023", new[] { Res("gold", 500), Res("leader_xp", 375) });
            c.Quest("STQ_025", "CHP_005", "Trang sổ viết tiếp", "Hoàn thành công việc xây.", "Ta đi ngủ một giấc, lần này tới lượt các con thức. Mà nhà vẫn còn thiếu một thứ. Thiếu chỗ cho những đứa sắp về.", "Cửa nhà vẫn rộng như ngày ấy. Tốt lắm. Trang sổ bị xé, từ nay ngươi viết tiếp. Đêm nào nhớ ta, cứ rung chuông.", "Suỵt, mẹ ngủ rồi. Mà cậu nghe không? Ngoài khơi có tiếng chuông đáp lại.", "build_steps", 75, "STQ_024", new[] { Res("gold", 500), Res("leader_xp", 375), Item("ITM_001", 1) });
            return c;
        }
    }
}
