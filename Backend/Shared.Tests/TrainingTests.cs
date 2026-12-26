using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public sealed class TrainingTests
    {
        const string Child = FakeIsland.GrowthChildId;
        const string Scroll = "ITM_021", Breath = "SKL_001";
        static readonly P1Rules Rules = P1Rules.Default;
        IslandState island;
        DragonState dragon;
        FakeServer server;
        long now;

        [SetUp]
        public void CreateJuvenile()
        {
            now = 1800000000;
            island = FakeIsland.CreateGrowth(now);
            dragon = island.Dragon(Child);
            server = new FakeServer(island, Rules, () => now);
            now = DemoGrowth.NextAt(dragon);
            server.AdvanceTo(now);
            Assert.AreEqual(AgeStage.Juvenile, dragon.Age);
        }

        SkillsScreenVM Screen(string selected = null) =>
            SkillsPresenter.Screen(island, Child, selected, Lang.En, Rules, now);

        static ActionVM ScrollAction(SkillsScreenVM screen) =>
            screen.LearnOptions.Single(x => x.ItemId == Scroll).Learn;

        bool Current(SkillsScreenVM shown, ActionVM action, int move = 0, long epoch = 1) =>
            SkillsPresenter.Current(island, epoch, shown, action, Lang.En, Rules, now, move);

        FakeReceipt Submit(string id, ActionVM action)
        {
            var receipt = server.Resolve(id, action.Endpoint, action.TargetId, action.Payload);
            Assert.IsTrue(receipt.Accepted, receipt.ErrorCode);
            FakeServer.Apply(island, receipt);
            Assert.AreSame(receipt, server.Resolve(id, action.Endpoint, action.TargetId, action.Payload));
            FakeServer.Apply(island, receipt);
            return receipt;
        }

        [Test]
        public void Juvenile_learns_without_equipping_and_cannot_spend_twice()
        {
            var shown = Screen();
            long gold = island.Balance("gold");
            var action = ScrollAction(shown);
            Assert.IsTrue(Current(shown, action));
            Submit("learn", action);
            var skill = dragon.Skills.Single(k => k.Id == Breath);
            Assert.AreEqual(0, skill.Slot);
            Assert.AreEqual(1, skill.Level);
            Assert.IsFalse(island.Inventory.ContainsKey(Scroll) && island.Inventory[Scroll] > 0);
            Assert.IsFalse(Current(shown, action));
            var equip = Screen(Breath);
            Assert.IsTrue(Current(equip, equip.Equip));
            Submit("equip", equip.Equip);
            Assert.AreEqual(2, skill.Slot);
            Assert.AreEqual(1, dragon.Skills.Single(k => k.Innate).Slot);
            island.Inventory[SkillCatalog.BookItem] = 11;
            foreach (int cost in new[] { 1, 2, 3, 5 })
            {
                long balance = SkillsPresenter.Books(island);
                var preview = Screen(Breath);
                Assert.IsTrue(Current(preview, preview.Upgrade));
                Submit("up-" + cost, preview.Upgrade);
                Assert.AreEqual(balance - cost, SkillsPresenter.Books(island));
                Assert.IsFalse(Current(preview, preview.Upgrade));
            }
            Assert.AreEqual(5, skill.Level);
            Assert.IsFalse(Screen(Breath).Upgrade.Enabled);
            Assert.AreEqual(0, SkillsPresenter.Books(island));
            Assert.AreEqual(gold, island.Balance("gold"));
            Assert.AreEqual("REQUEST_CONFLICT", server.Resolve("learn", equip.Equip.Endpoint, Child, equip.Equip.Payload).ErrorCode);
        }

        [Test]
        public void Full_slots_support_swap_and_replacement_without_forgetting()
        {
            var innate = dragon.Skills.Single(k => k.Innate);
            dragon.Skills.Add(new DragonSkill { Id = Breath, Level = 1, Slot = 2 });
            dragon.Skills.Add(new DragonSkill { Id = "SKL_002", Level = 2 });
            var before = Screen(Breath);
            var swap = SkillsPresenter.Move(island, Child, Breath, 1, Lang.En, now);
            Assert.IsTrue(Current(before, swap, 1));
            Submit("move", swap);
            Assert.IsFalse(Current(before, swap, 1));
            CollectionAssert.AreEqual(new[] { Breath, innate.Id }, SkillsPresenter.SlotIds(dragon));
            Assert.IsFalse(Screen("SKL_002").Equip.Enabled);
            var replace = SkillsPresenter.Move(island, Child, "SKL_002", 2, Lang.En, now);
            Assert.IsTrue(Current(Screen("SKL_002"), replace, 2));
            Submit("replace", replace);
            CollectionAssert.AreEqual(new[] { Breath, "SKL_002" }, SkillsPresenter.SlotIds(dragon));
            Assert.AreEqual(0, innate.Slot);
            Assert.AreEqual(3, dragon.Skills.Count);
            Assert.IsNull(SkillsPresenter.Move(island, Child, Breath, 3, Lang.En, now));
            Assert.IsNull(SkillsPresenter.Move(island, Child, "SKL_003", 2, Lang.En, now));
        }

        [Test]
        public void Reviews_reject_stale_inventory_epoch_pending_and_removed_dragons()
        {
            var shown = Screen();
            var learn = ScrollAction(shown);
            Assert.IsTrue(Current(shown, learn));
            island.Inventory[Scroll]++;
            Assert.IsFalse(Current(shown, learn));
            island.Inventory[Scroll]--;
            island.Inventory[SkillCatalog.BookItem]++;
            Assert.IsFalse(Current(shown, shown.Upgrade));
            island.Inventory[SkillCatalog.BookItem]--;
            island.SessionEpoch++;
            Assert.IsFalse(Current(shown, learn));
            island.SessionEpoch--;
            island.Pending.Add("pve");
            Assert.IsFalse(Current(shown, shown.Upgrade));
            Assert.IsFalse(Screen().LearnSlot.Enabled);
            island.Pending.Clear();
            island.Online = false;
            Assert.IsFalse(Current(shown, learn));
            Assert.AreEqual("OFFLINE", server.Resolve("offline", learn.Endpoint, Child, learn.Payload).ErrorCode);
            island.Online = true;
            island.Dragons.Remove(dragon);
            island.Preserved.Add(dragon);
            Assert.IsFalse(Current(shown, shown.Equip));
            Assert.AreEqual("NOT_OWNED", server.Resolve("missing", learn.Endpoint, Child, learn.Payload).ErrorCode);
        }

        [Test]
        public void Only_idle_dragons_can_study_and_malformed_orders_do_nothing()
        {
            var shown = Screen();
            var learn = ScrollAction(shown);
            dragon.Task = new DragonTask { Kind = "build", EndAt = now + 90 };
            Assert.IsFalse(Current(shown, learn));
            Assert.IsFalse(Screen().LearnSlot.Enabled);
            Assert.IsTrue(Screen().Equip.Enabled, "D10.27 allows changing slots during local work");
            Assert.AreEqual("BUSY", server.Resolve("busy", learn.Endpoint, Child, learn.Payload).ErrorCode);
            dragon.Task.Kind = "away_mission";
            Assert.IsFalse(Screen().Equip.Enabled);
            dragon.Task = null;
            Assert.AreEqual("TARGET_INVALID", server.Resolve("target", learn.Endpoint, "DRG_A4", learn.Payload).ErrorCode);
            Assert.AreEqual("TARGET_INVALID", server.Resolve("extra", learn.Endpoint, Child, learn.Payload + "&scroll_id=ITM_022").ErrorCode);
            Assert.AreEqual("SLOT_CAP", server.Resolve("empty", shown.Equip.Endpoint, Child, "dragon_id=" + Child).ErrorCode);
            Assert.AreEqual(1, island.Inventory[Scroll]);
            Assert.AreEqual(1, dragon.Skills.Count);
        }
    }
}
