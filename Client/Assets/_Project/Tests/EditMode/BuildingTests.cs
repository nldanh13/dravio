using System.Linq;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class BuildingTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;
        static BuildingCatalog Cat => R.Buildings;

        static BuildingState Farm(long producedSeconds) => new BuildingState
        {
            Id = "B", TypeId = "BLD_004", Level = 1, RatePerHourMilli = 180_000, BufferCap = 1440,
            LastSettledAt = Now - producedSeconds,
        };

        [Test]
        public void Catalog_copies_release_numbers()
        {
            var farm1 = Cat.Get("BLD_004").Level(1);
            Assert.AreEqual(180, farm1.RatePerHour);
            Assert.AreEqual(1440, farm1.Capacity);
            var hq5 = Cat.Get(BuildingCatalog.Hq).Level(5);
            Assert.AreEqual(4, hq5.MinHq);
            Assert.AreEqual(1800, hq5.SecondsEachStep);
            Assert.IsTrue(hq5.CostEachStep.Contains(("gold", 920L)));
        }

        [Test]
        public void Buffer_now_follows_h02_formula_and_caps()
        {
            Assert.AreEqual(0, BuildingPresenter.BufferNow(Farm(0), Now));
            Assert.AreEqual(180, BuildingPresenter.BufferNow(Farm(3600), Now));
            Assert.AreEqual(1440, BuildingPresenter.BufferNow(Farm(100 * 3600), Now), "không vượt sức chứa");
            var b = Farm(0);
            b.CarryMilli = 999;
            Assert.AreEqual(0, BuildingPresenter.BufferNow(b, Now), "làm tròn xuống theo milli");
            Assert.AreEqual(Now + 8 * 3600, BuildingPresenter.FullAt(Farm(0), Now));
        }

        [Test]
        public void Upgrade_block_reasons_follow_h03_order()
        {
            var s = FakeIsland.Create(Now);
            string Block(string id) => BuildingPresenter.UpgradeBlock(s, s.Building(id), Cat, Lang.Vi);
            Assert.AreEqual("Đang nâng cấp", Block("B_HQ"));
            Assert.AreEqual("Cần Nhà chính 6", Block("B_FARM"));
            Assert.IsNull(Block("B_QUARRY"));
            s.Balances["gold"] = 0;
            Assert.AreEqual("Không đủ tài nguyên.", Block("B_QUARRY"));
            s.Account.BuildersOwned = 1;
            Assert.AreEqual("Không có thợ rảnh.", Block("B_QUARRY"), "thiếu thợ báo trước thiếu tài nguyên");
        }

        [Test]
        public void Panel_shows_collect_only_with_buffer_and_progress_when_job_runs()
        {
            var s = FakeIsland.Create(Now);
            var farm = BuildingPresenter.Panel(s, "B_FARM", Now, Lang.Vi, Cat);
            Assert.IsNotNull(farm.Collect);
            Assert.AreEqual("Thu hoạch 3.340", farm.Collect.LabelText);
            StringAssert.Contains("Đã đầy", farm.BufferText);
            Assert.IsFalse(farm.Upgrade.Enabled);

            var store = BuildingPresenter.Panel(s, "B_STORE", Now, Lang.Vi, Cat);
            Assert.IsNull(store.Collect);
            Assert.IsFalse(store.HasBuffer);

            var hq = BuildingPresenter.Panel(s, "B_HQ", Now, Lang.Vi, Cat);
            Assert.IsNotNull(hq.Job);
            Assert.IsTrue(hq.Job.HasProgress, "The Demo job has both start and end times.");
            Assert.AreEqual("building?id=B_HQ&tab=up", hq.Primary.Target);
            Assert.AreEqual("Nhà chính · Cấp 4", hq.TitleText);
        }

        [Test]
        public void Collect_receipt_moves_buffer_into_balance_once()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            long food = s.Balance("food");
            var r = server.Resolve("c1", BuildingPresenter.CollectEndpoint, "B_FARM");
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(3340, r.CollectedAmount);
            FakeServer.Apply(s, r);
            Assert.AreEqual(food + 3340, s.Balance("food"));
            Assert.AreEqual(0, BuildingPresenter.BufferNow(s.Building("B_FARM"), Now));
            Assert.AreSame(r, server.Resolve("c1", BuildingPresenter.CollectEndpoint, "B_FARM"));

            var bad = server.Resolve("c2", BuildingPresenter.CollectEndpoint, "B_STORE");
            Assert.AreEqual("NOT_PRODUCER", bad.ErrorCode);
        }

        [Test]
        public void Harvest_all_collects_every_ready_producer()
        {
            var s = FakeIsland.Create(Now);
            Assert.AreEqual(4, BuildingPresenter.CountReady(s, Now));
            var r = new FakeServer(s, R, () => Now).Resolve("h1", "UI_island_harvest_all", null);
            FakeServer.Apply(s, r);
            Assert.AreEqual(4, r.BuildingsCollected);
            Assert.AreEqual(0, BuildingPresenter.CountReady(s, Now));
            Assert.IsFalse(IslandPresenter.Todo(s, Now, Lang.Vi, R).Rows.Any(x => x.UxId == "todo.row.harvest"));
        }

        [Test]
        public void Upgrade_spends_cost_takes_builder_then_levels_up_at_end()
        {
            var s = FakeIsland.Create(Now);
            long t = Now;
            var server = new FakeServer(s, R, () => t);
            long gold = s.Balance("gold");
            var r = server.Resolve("u1", BuildingPresenter.UpgradeEndpoint, "B_QUARRY");
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            FakeServer.Apply(s, r);
            Assert.AreEqual(gold - 414, s.Balance("gold"));
            Assert.AreEqual(0, BuildingPresenter.FreeBuilders(s));

            var second = server.Resolve("u2", BuildingPresenter.UpgradeEndpoint, "B_STORE");
            Assert.AreEqual("NO_BUILDER", second.ErrorCode);

            Assert.IsEmpty(server.AdvanceTo(Now + 234));
            t = Now + 235;
            var done = server.AdvanceTo(t);
            Assert.AreEqual(1, done.Count);
            var q = s.Building("B_QUARRY");
            Assert.AreEqual(4, q.Level);
            Assert.AreEqual(131_000, q.RatePerHourMilli);
            Assert.AreEqual(1205, q.BufferCap);
            Assert.AreEqual(1, BuildingPresenter.FreeBuilders(s));
        }

        [Test]
        public void Hq_completion_raises_account_hq_level()
        {
            var s = FakeIsland.Create(Now);
            var job = s.BuildJobOn("B_HQ");
            new FakeServer(s, R).AdvanceTo(job.EndAt);
            Assert.AreEqual(5, s.Account.HqLevel);
            Assert.AreEqual(5, s.Building("B_HQ").Level);
        }

        [Test]
        public void Builder_slot_opens_its_building()
        {
            var s = FakeIsland.Create(Now);
            var slot = IslandPresenter.Hud(s, Now, Lang.Vi, R).Builders[0];
            var link = Dravio.Core.Navigation.DeepLink.Parse(slot.Target);
            Assert.IsTrue(link.TryIslandFocus(out var kind, out var id));
            Assert.AreEqual("job", kind);
            Assert.AreEqual(slot.JobId, id);
            Assert.AreEqual("building?id=B_HQ", IslandPresenter.FocusLink(s, link.Arg("focus")));
            s.Jobs.RemoveAll(j => j.Id == id);
            Assert.IsNull(IslandPresenter.FocusLink(s, link.Arg("focus")), "Stale job must not focus an unrelated building");
        }
    }
}
