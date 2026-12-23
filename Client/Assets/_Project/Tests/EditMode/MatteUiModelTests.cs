using System.Linq;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Phần mô hình của đợt chuẩn hóa giao diện lì ấm: dòng danh tính, nhóm biểu tượng thưởng, thứ tự thẻ xây.</summary>
    public sealed class MatteUiModelTests
    {
        const long Now = 1_800_000_000;

        [Test]
        public void Identity_is_always_three_parts_and_a_custom_name_keeps_its_species_in_the_title()
        {
            var state = FakeIsland.Create(Now);
            foreach (var dragon in state.Dragons)
            {
                var vm = DragonPresenter.Profile(state, dragon, Now, Lang.Vi, P1Rules.Default);
                Assert.AreEqual(3, vm.IdentityText.Split('·').Length, vm.IdentityText);
                StringAssert.StartsWith(vm.Card.NameText, vm.TitleText);
                if (vm.Card.SpeciesText != vm.Card.NameText) StringAssert.EndsWith(vm.Card.SpeciesText, vm.TitleText);
                else Assert.AreEqual(vm.Card.NameText, vm.TitleText);
            }
        }

        [Test]
        public void Rewards_that_are_not_resources_name_an_icon_group()
        {
            var quests = P1Rules.Default.Quests;
            RewardVM Of(QuestReward.Kind kind, string id) =>
                QuestPresenter.Reward(new QuestReward { Type = kind, Id = id, Qty = 1 }, Lang.Vi, quests);
            Assert.AreEqual("leader_xp", Of(QuestReward.Kind.Resource, "leader_xp").Category);
            Assert.IsNull(Of(QuestReward.Kind.Resource, "gold").Category);
            Assert.AreEqual("skill_book", Of(QuestReward.Kind.Item, "ITM_001").Category);
            Assert.AreEqual("speedup", Of(QuestReward.Kind.Item, "ITM_002").Category);
            Assert.AreEqual("egg", Of(QuestReward.Kind.Egg, "DRG_021").Category);
        }

        [Test]
        public void Build_cards_run_from_buildable_to_short_of_resources_to_locked_or_full()
        {
            var state = FakeIsland.Create(Now);
            foreach (var tab in CatalogPresenter.Catalog(state, null, Lang.Vi, P1Rules.Default.Buildings).Tabs)
            {
                var cards = CatalogPresenter.Catalog(state, tab.Id, Lang.Vi, P1Rules.Default.Buildings).Cards;
                int Group(CatalogCardVM c) => c.State != CatalogCardState.Open ? 2 : c.BlockText == null ? 0 : 1;
                CollectionAssert.IsOrdered(cards.Select(Group).ToArray(), tab.Id);
            }
        }
    }
}
