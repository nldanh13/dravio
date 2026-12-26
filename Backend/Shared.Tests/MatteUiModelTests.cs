using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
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

        [Test]
        public void Result_rows_carry_the_name_and_element_recorded_in_the_battle()
        {
            var state = FakeIsland.Create(Now);
            var dragon = state.Dragons[0];
            var outcome = new BattleOutcome { StageId = "PVE_001", EnemyHpMax = 10 };
            outcome.Team.Add(dragon.Id);
            outcome.HpMax[dragon.Id] = 10;
            outcome.Log.Add(new BattleEvent { Tick = 1, Actor = dragon.Id, Target = "enemy", Amount = 4 });
            var row = PvePresenter.Result(state, outcome, Now, Lang.Vi, P1Rules.Default).Contributions.Single();
            Assert.IsNull(row.NameText, "bản ghi cũ không có chân dung thì không đoán");
            Assert.IsNull(row.ElementId);
            outcome.Portraits = DemoReplay.Capture(state, outcome);
            row = PvePresenter.Result(state, outcome, Now, Lang.Vi, P1Rules.Default).Contributions.Single();
            Assert.AreEqual(DragonPresenter.DisplayName(dragon, Lang.Vi), row.NameText);
            Assert.AreEqual(dragon.ElementPrimary, row.ElementId);
            StringAssert.EndsWith(row.NameText, row.Label);
        }
    }
}
