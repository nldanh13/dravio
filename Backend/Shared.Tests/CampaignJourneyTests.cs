using System;
using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public sealed class CampaignJourneyTests
    {
        static readonly P1Rules Rules = P1Rules.Default;
        const string Uid = "bf809d42-04e5-4b7d-994e-d5763cf230bd";
        IslandState island;
        long now;
        int sequence;

        [SetUp]
        public void Start()
        {
            now = 1800000000;
            sequence = 0;
            island = FakeIsland.CreateCampaign(now, Uid);
        }

        // Each action creates a fresh resolver, like reopening the game with a saved island.
        FakeServer Server() => new FakeServer(island, Rules, () => now);

        void Advance(long when)
        {
            Assert.GreaterOrEqual(when, now);
            now = when;
            Server().AdvanceTo(now);
        }

        FakeReceipt Send(string endpoint, string id = null, string payload = null)
        {
            var server = Server();
            server.AdvanceTo(now);
            var r = server.Resolve((++sequence).ToString("x32"), endpoint, id, payload);
            Assert.IsTrue(r.Accepted, endpoint + " " + r.ErrorCode);
            FakeServer.Apply(island, r);
            island.NotifyChanged();
            return r;
        }

        FakeReceipt Press(ActionVM action)
        {
            Assert.IsTrue(action.Enabled, action.UxId + " " + action.DisabledReasonText);
            return Send(action.Endpoint, action.TargetId, action.Payload);
        }

        DragonState Tutorial()
        {
            for (int i = 0; i < TutorialPresenter.Steps.Length; i++)
            {
                var step = TutorialPresenter.Current(island, now, 15, Lang.Vi, Rules);
                Assert.IsNotNull(step);
                if (step.SecondsLeft > 0) Advance(now + step.SecondsLeft);
                if (step.Endpoint == null) Send(LeaderCreatePresenter.Endpoint, null, "template=m&name=Bảo An");
                else Send(step.Endpoint, step.TargetId, step.Payload);
            }
            Assert.IsTrue(island.Account.TutorialDone);
            return island.Dragons.Single();
        }

        DragonState Hatch(EggState egg)
        {
            var job = Press(HatchPresenter.Screen(island, egg.Id, null, now, Lang.En, Rules).Start).StartedJob;
            Advance(job.EndAt);
            var slot = HatchPresenter.Screen(island, null, null, now, Lang.En, Rules).Slots.Single();
            return Press(slot.Claim).NewDragon;
        }

        BattleOutcome Win(string stage, DragonState first, DragonState second = null)
        {
            var slots = new[] { first.Id, null, null, second?.Id, null };
            var result = Press(PvePresenter.Prep(island, stage, slots, "nearest", now, Lang.En, Rules).Fight).Battle;
            Assert.IsTrue(result.Win, stage);
            return result;
        }

        [Test]
        public void A_new_profile_can_build_raise_train_breed_and_equip_using_only_earned_rewards()
        {
            Assert.AreEqual(Uid, island.Account.Uid);
            Assert.IsEmpty(island.Dragons);
            Assert.IsEmpty(island.Inventory);
            Assert.IsEmpty(island.Pve.FirstWins);
            Assert.IsEmpty(island.Account.TitlesOwned);
            var first = Tutorial();
            Assert.AreEqual(2, first.Level);
            Assert.AreEqual(254, first.NextXp);
            Assert.AreEqual("SKL_004", first.Skills.Single().Id);
            Assert.AreEqual(1, first.Skills.Single().Slot);

            Advance(Send(BuildingPresenter.UpgradeEndpoint, "B_HQ").StartedJob.EndAt);
            var wood = Send(CatalogPresenter.BuildEndpoint, "BLD_005", CatalogPresenter.BuildPayload("BLD_005", 21, 23, 0));
            var stone = Send(CatalogPresenter.BuildEndpoint, "BLD_006", CatalogPresenter.BuildPayload("BLD_006", 25, 23, 0));
            Assert.AreNotEqual(wood.NewBuilding.Id, stone.NewBuilding.Id);
            Assert.AreNotEqual(wood.StartedJob.Id, stone.StartedJob.Id);
            Advance(Math.Max(wood.StartedJob.EndAt, stone.StartedJob.EndAt));
            Assert.AreEqual(1, wood.NewBuilding.Level);
            Assert.AreEqual(1, stone.NewBuilding.Level);
            Advance(Send(BuildingPresenter.UpgradeEndpoint, "B_HQ").StartedJob.EndAt);
            Assert.AreEqual(3, island.Account.HqLevel);
            Assert.AreEqual(Rules.ActiveCapAt(3), island.ActiveCap);

            Advance(DemoGrowth.NextAt(first));
            Assert.IsTrue(Win("PVE_001", first).FirstWin);
            var moss = island.Eggs.Single(e => e.Source == "pve");
            Assert.AreEqual("DRG_002", moss.SpeciesId);
            var training = SkillsPresenter.Screen(island, first.Id, null, Lang.En, Rules, now);
            Press(training.LearnOptions.Single(x => x.ItemId == "ITM_021").Learn);
            Press(SkillsPresenter.Screen(island, first.Id, "SKL_001", Lang.En, Rules, now).Equip);
            Press(SkillsPresenter.Screen(island, first.Id, "SKL_001", Lang.En, Rules, now).Upgrade);
            Assert.AreEqual(2, first.Skills.Single(x => x.Slot == 2).Level);
            Assert.AreEqual(0, SkillsPresenter.Books(island));
            Win("PVE_001", first);
            Win("PVE_001", first);
            var second = Hatch(moss);
            Assert.IsTrue(second.Skills.Single().Innate);
            Advance(DemoGrowth.NextAt(second));
            Win("PVE_002", first, second);
            Win("PVE_002", first, second);
            Win("PVE_003", first, second);
            Assert.AreEqual(0, island.Pve.RepeatLeft(now));
            Advance(DemoGrowth.NextAt(second));
            var breed = Press(BreedPresenter.Screen(island, first.Id, second.Id, now, Lang.En, Rules).Start).StartedJob;
            Advance(breed.EndAt);
            var child = Hatch(island.Egg(breed.EggId));
            CollectionAssert.AreEquivalent(new[] { first.Id, second.Id }, child.ParentIds);
            Assert.AreEqual(10, child.KnownGenes.Count);
            Assert.IsTrue(child.Skills.Single().Innate);

            var craft = CraftPresenter.Detail(island, Rules.Craft.Get("REC_002"), 1, Lang.En, Rules);
            var weapon = Press(craft.Confirm).NewGear.Single();
            Assert.IsNull(weapon.DragonId);
            for (int day = 0; first.Level < 5 && day < 10; day++)
            {
                Advance(QuestProgress.NextDayAt(now));
                Send("UI_island_harvest_all");
                foreach (var d in island.Dragons)
                    if (d.Satiety < 100) Press(DragonPresenter.Profile(island, d, now, Lang.En, Rules).Feed);
                for (int i = 0; i < PveCatalog.RepeatCapPerDay; i++) Win("PVE_003", first, second);
            }
            Assert.GreaterOrEqual(first.Level, 5);
            Press(GearPresenter.Screen(island, first.Id, 0, weapon.Id, Lang.En, Rules).Primary);
            Assert.AreEqual(first.Id, weapon.DragonId);
            Advance(QuestProgress.NextDayAt(now));
            Win("PVE_004", first, second);
            Win("PVE_004", first, second);
            Press(GearPresenter.EnhanceDialog(island, weapon, Rules.Gear.Get(weapon.DefId), Lang.En).Confirm);
            Assert.AreEqual(1, weapon.Enhance);
            Assert.AreEqual(Uid, island.Account.Uid);
        }

        [Test]
        public void Excess_earned_egg_waits_for_a_slot_then_may_be_claimed_only_once()
        {
            var first = Tutorial();
            Advance(DemoGrowth.NextAt(first));
            for (int i = 0; island.StoredEggs < BreedPresenter.EggCap(island); i++)
                island.Eggs.Add(new EggState { Id = "full" + i, SpeciesId = "DRG_021", Rarity = "Common" });
            Win("PVE_001", first);
            var m = island.Mail.Single();
            Assert.AreEqual(BreedPresenter.EggCap(island), island.StoredEggs);
            Assert.AreEqual("egg_storage_full", m.WaitingReason);
            Assert.IsNull(m.ExpiresAt);
            Assert.IsFalse(MailPresenter.SafeToClaim(m, now));
            Press(HatchPresenter.Screen(island, "full0", null, now, Lang.En, Rules).Start);
            Assert.IsTrue(MailPresenter.SafeToClaim(m, now));
            Assert.AreEqual(now + 30L * 86400, m.ExpiresAt);
            Send(MailPresenter.ClaimAllEndpoint, null, "entitlement_ids=" + m.Id + "," + m.Id);
            Assert.AreEqual(1, island.Eggs.Count(x => x.SpeciesId == "DRG_002" && x.Source != "journey"));
            Assert.AreEqual(BreedPresenter.EggCap(island), island.StoredEggs);
            Assert.AreEqual(1, island.Mail.Count);
            Assert.IsNotNull(m.ClaimedAt);
            Assert.AreEqual("ALREADY_CLAIMED", Server().Resolve("again", MailPresenter.ClaimEndpoint, m.Id).ErrorCode);
        }

        [Test]
        public void Removing_a_weapon_reduces_future_damage_and_preserves_the_recorded_hit()
        {
            island = FakeIsland.CreateBreeding(now);
            var d = island.Dragon("DRG_A4");
            var armor = island.GearById("G_3");
            string payload = PvePresenter.Payload("PVE_001", new[] { d.Id, null, null, null, null }, "nearest", Rules);
            BattleOutcome Play()
            {
                using var engine = new FakeServer(island, Rules, () => now, replaySeed: 123u);
                var receipt = engine.Resolve("same-seed", PvePresenter.ResolveEndpoint, null, payload);
                Assert.IsTrue(receipt.Accepted, receipt.ErrorCode);
                return receipt.Battle;
            }
            int Hit(BattleOutcome o) => o.Log.First(x => x.Actor == d.Id && x.Amount > 0).Amount;
            var equipped = Play();
            var attack = Hit(equipped);
            Press(GearPresenter.Screen(island, d.Id, 0, "G_2", Lang.En, Rules).Primary);
            Assert.Greater(attack, Hit(Play()));
            Assert.AreEqual(attack, Hit(equipped));
            Assert.AreEqual(d.Id, armor.DragonId);
        }

        [Test]
        public void A_job_finished_while_away_cannot_pay_into_a_new_week()
        {
            Tutorial();
            var r = Send(BuildingPresenter.UpgradeEndpoint, "B_HQ");
            long remaining = island.Balance("gold");
            FakeServer.Apply(island, r);
            Assert.AreEqual(remaining, island.Balance("gold"));
            Assert.AreEqual(1, island.Jobs.Count);
            Advance(QuestProgress.NextWeekAt(r.StartedJob.EndAt));
            Assert.AreEqual(1, island.Quests.Lifetime["build_steps"]);
            Assert.IsFalse(island.Quests.Weekly.ContainsKey("build_steps"));
            Assert.IsFalse(island.Quests.Daily.ContainsKey("build_steps"));
            Assert.IsTrue(island.Account.TutorialFlags.Contains("hq2"));
            long paid = island.Balance("gold");
            Advance(now + 10);
            Assert.AreEqual(paid, island.Balance("gold"));
        }
    }
}
