using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class RewardTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        static QuestReward Res(string id, long q) => new QuestReward { Type = QuestReward.Kind.Resource, Id = id, Qty = q };
        static QuestReward Item(string id, long q) => new QuestReward { Type = QuestReward.Kind.Item, Id = id, Qty = q };

        [Test]
        public void Popup_marks_unseen_items_new()
        {
            var s = FakeIsland.Create(Now);
            s.SeenItems.Add("ITM_011");
            var vm = RewardPresenter.Popup(s, new[] { Res("gold", 1200), Item("ITM_011", 2), Item("ITM_002", 1) }, Lang.Vi, R.Quests);
            Assert.AreEqual("Phần thưởng", vm.TitleText);
            Assert.AreEqual(3, vm.Cells.Count);
            Assert.AreEqual("reward.grid[1]", vm.Cells[0].UxId);
            Assert.IsTrue(vm.Cells[0].Reward.IsResource);
            Assert.IsFalse(vm.Cells[0].IsNew, "tài nguyên không có nhãn Mới");
            Assert.IsFalse(vm.Cells[1].IsNew, "đã xem");
            Assert.IsTrue(vm.Cells[2].IsNew);
            Assert.IsFalse(vm.Scroll);
            Assert.AreEqual("Nhận", vm.Claim.LabelText);
        }

        [Test]
        public void Only_epic_eggs_stop_the_player_and_same_rewards_merge()
        {
            var s = FakeIsland.Create(Now);
            var gold = Res("gold", 100);
            var plain = RewardPresenter.Popup(s, new[] { gold, Item("ITM_002", 1), Res("gold", 50) }, Lang.Vi, R.Quests);
            Assert.IsFalse(plain.NeedsPopup);
            Assert.AreEqual(2, plain.Cells.Count);
            Assert.AreEqual("150", plain.Cells[0].Reward.AmountText);
            Assert.AreEqual(100, gold.Qty, "không sửa biên nhận");
            foreach (var sp in R.Species.All)
            {
                var egg = new QuestReward { Type = QuestReward.Kind.Egg, Id = sp.Id, Qty = 1 };
                Assert.AreEqual(SpeciesCatalog.RarityIndex(sp.BaseRarity) >= 3,
                    RewardPresenter.Popup(s, new[] { gold, egg }, Lang.Vi, R.Quests).NeedsPopup, sp.Id);
            }
        }

        [Test]
        public void Popup_scrolls_past_8_cells()
        {
            var s = FakeIsland.Create(Now);
            var list = new QuestReward[9];
            for (int i = 0; i < 9; i++) list[i] = Res("r" + i, i + 1);
            Assert.IsTrue(RewardPresenter.Popup(s, list, Lang.En, R.Quests).Scroll);
            Assert.IsFalse(RewardPresenter.Popup(s, new QuestReward[8] { list[0], list[1], list[2], list[3], list[4], list[5], list[6], list[7] }, Lang.En, R.Quests).Scroll);
        }
    }
}
