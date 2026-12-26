using WingsToLight.Core.Text;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests.EditMode
{
    public class PaintedUiTests
    {
        [Test]
        public void Pve_item_rewards_never_show_their_code()
        {
            foreach (string id in new[] { "ITM_010", "ITM_UNKNOWN" })
                foreach (var lang in new[] { Lang.Vi, Lang.En })
                {
                    string text = QuestPresenter.RewardSummary(new[] { new QuestReward { Type = QuestReward.Kind.Item, Id = id, Qty = 2 } },
                        lang, P1Rules.Default.Quests);
                    StringAssert.DoesNotContain("ITM_", text);
                }
            StringAssert.Contains("Quặng thô", QuestPresenter.RewardSummary(
                new[] { new QuestReward { Type = QuestReward.Kind.Item, Id = "ITM_010", Qty = 2 } }, Lang.Vi, P1Rules.Default.Quests));
        }
    }
}
