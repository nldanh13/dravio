using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class JourneyTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        static IslandState AfterTutorial(out FakeServer server, System.Func<long> clock)
        {
            var s = FakeIsland.CreateNew(Now);
            s.Account.TutorialDone = true;
            s.Buildings.Add(new BuildingState
            {
                Id = TutorialPresenter.FarmId, TypeId = TutorialPresenter.FarmType, Level = 1, X = 36, Y = 30,
                RatePerHourMilli = 180_000, BufferCap = 1440, LastSettledAt = Now - 3600,
            });
            server = new FakeServer(s, R, clock);
            return s;
        }

        [Test]
        public void Starter_path_survives_restart_and_pays_once()
        {
            long now = Now;
            var s = AfterTutorial(out var server, () => now);
            long gold = s.Balance("gold"), wood = s.Balance("wood");
            Assert.IsFalse(server.Resolve("early", JourneyPresenter.Tree, null).Accepted);
            var road = server.Resolve("road", JourneyPresenter.Road, null);
            Assert.IsTrue(road.Accepted);
            FakeServer.Apply(s, road);
            Assert.AreEqual(5, s.Quests.Lifetime["road_placed"]);
            Assert.IsFalse(server.Resolve("repeat", JourneyPresenter.Road, null).Accepted);
            FakeServer.Apply(s, server.Resolve("tree", JourneyPresenter.Tree, null));
            Assert.AreEqual(gold - 100, s.Balance("gold"));
            s = IslandSnapshotCodec.Decode(IslandSnapshotCodec.Encode(s));
            using var restarted = new FakeServer(s, R, () => now);
            restarted.AdvanceTo(now + 29);
            Assert.IsFalse(s.Account.TutorialFlags.Contains("road_and_obstacle"));
            restarted.AdvanceTo(now + 30);
            restarted.AdvanceTo(now + 60);
            Assert.IsTrue(s.Account.TutorialFlags.Contains("road_and_obstacle"));
            Assert.AreEqual(wood + 200, s.Balance("wood"));
            Assert.AreEqual(gold + 50, s.Balance("gold"));
        }

        [Test]
        public void Hq_release_upgrades_through_25_and_stops()
        {
            long now = Now;
            var s = AfterTutorial(out var server, () => now);
            foreach (var b in R.Buildings.All)
                for (int i = 1; i <= 25; i++) Assert.AreEqual(i, b.Level(i).Level);
            for (int i = 2; i <= 25; i++)
            {
                var next = R.Buildings.Get(BuildingCatalog.Hq).Level(i);
                foreach (var c in next.CostEachStep) s.Balances[c.res] = c.amount;
                var receipt = server.Resolve("upgrade" + i, BuildingPresenter.UpgradeEndpoint, "B_HQ");
                Assert.IsTrue(receipt.Accepted, receipt.ErrorCode);
                FakeServer.Apply(s, receipt);
                now += next.SecondsEachStep;
                server.AdvanceTo(now);
                Assert.AreEqual(i, s.Account.HqLevel);
            }
            Assert.AreEqual("LEVEL_INVALID", server.Resolve("over", BuildingPresenter.UpgradeEndpoint, "B_HQ").ErrorCode);
            foreach (var stage in R.Pve.Stages)
            {
                if (stage.Previous != null) Assert.IsNotNull(PvePresenter.LockReason(s, stage, Lang.En));
                if (stage.Previous != null) s.Pve.FirstWins.Add(stage.Previous);
                Assert.IsNull(PvePresenter.LockReason(s, stage, Lang.En), stage.Id);
            }
        }

        [Test]
        public void Sample_island_has_finished_journey()
        {
            Assert.IsNull(JourneyPresenter.Card(FakeIsland.Create(Now), Lang.Vi, R.Quests));
        }

        [Test]
        public void Card_shows_one_goal_with_reward_and_go()
        {
            var s = AfterTutorial(out _, () => Now);
            var vm = JourneyPresenter.Card(s, Lang.Vi, R.Quests);
            Assert.AreEqual(1, vm.Number);
            Assert.AreEqual("Bước 1/10 · Thu hoạch nông trại lần 2", vm.StepText);
            StringAssert.Contains("200", vm.RewardText);
            Assert.AreEqual("Hành trình 1/10", vm.ChipText);
            Assert.AreEqual("building?id=" + TutorialPresenter.FarmId, vm.Go.Target);

            s.Account.TutorialDone = false;
            Assert.IsNull(JourneyPresenter.Card(s, Lang.Vi, R.Quests), "chưa xong hướng dẫn thì chưa hiện");
        }

        [Test]
        public void Second_farm_collect_completes_step_1_once()
        {
            var s = AfterTutorial(out var server, () => Now);
            long gold = s.Balance("gold");
            var r = server.Resolve("c1", BuildingPresenter.CollectEndpoint, TutorialPresenter.FarmId);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            FakeServer.Apply(s, r);
            Assert.AreEqual(gold + 200, s.Balance("gold"));
            var vm = JourneyPresenter.Card(s, Lang.En, R.Quests);
            Assert.AreEqual(2, vm.Number);
            Assert.AreEqual(JourneyPresenter.Road, vm.Go.Target);

            s.Buildings.Find(b => b.Id == TutorialPresenter.FarmId).LastSettledAt = Now - 3600;
            FakeServer.Apply(s, server.Resolve("c2", BuildingPresenter.CollectEndpoint, TutorialPresenter.FarmId));
            Assert.AreEqual(gold + 200, s.Balance("gold"), "thưởng một lần");
        }

        [Test]
        public void Step_10_falls_back_to_hq4_when_p2_off()
        {
            var s = AfterTutorial(out _, () => Now);
            foreach (var d in JourneyCatalog.Steps) if (d.Number < 10) s.Account.TutorialFlags.Add(d.CompletionEvent);
            var vm = JourneyPresenter.Card(s, Lang.Vi, R.Quests);
            Assert.AreEqual("Bước 10/10 · Nâng Nhà chính lên cấp 4", vm.StepText);
            Assert.AreEqual("Thợ xây thứ 3", vm.RewardText);
            Assert.AreEqual("building?id=B_HQ&tab=up", vm.Go.Target);
        }

        [Test]
        public void Hud_tutorial_mode_shows_only_gold_and_food()
        {
            var s = FakeIsland.CreateNew(Now);
            var vm = IslandPresenter.Hud(s, Now, Lang.Vi, R);
            Assert.IsTrue(vm.TutorialMode);
            Assert.AreEqual(2, vm.Resources.Count);
            Assert.AreEqual("gold", vm.Resources[0].ResourceId);
            Assert.IsTrue(vm.Main.TrueForAll(b => !b.Visible));
            Assert.IsTrue(vm.Side.TrueForAll(b => !b.Visible));
            Assert.IsFalse(IslandPresenter.Hud(FakeIsland.Create(Now), Now, Lang.Vi, R).TutorialMode);
        }
    }
}
