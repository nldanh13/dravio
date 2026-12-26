using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class CatalogTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;
        static BuildingCatalog Cat => R.Buildings;

        [Test]
        public void Tabs_hide_empty_groups_and_default_to_production()
        {
            var vm = CatalogPresenter.Catalog(FakeIsland.Create(Now), null, Lang.Vi, Cat);
            CollectionAssert.AreEqual(new[] { "production", "dragon", "storage" }, vm.Tabs.Select(t => t.Id).ToArray());
            Assert.AreEqual("production", vm.Tab);
            Assert.AreEqual("Thợ rảnh 1/2", vm.BuildersText);
        }

        [Test]
        public void Cards_sort_buildable_then_short_then_locked()
        {
            var s = FakeIsland.Create(Now);
            var cards = CatalogPresenter.Catalog(s, "production", Lang.Vi, Cat).Cards;
            // Nông trại thứ hai mở ở NC10 → khóa lý do NC; mỏ tinh thể NC10 khóa.
            var crystal = cards.First(c => c.TypeId == "BLD_010");
            Assert.AreEqual(CatalogCardState.Locked, crystal.State);
            Assert.AreEqual("Nhà chính 10", crystal.LockText);
            var ranks = cards.Select(c => c.SortRank).ToArray();
            CollectionAssert.IsOrdered(ranks, "xây được → thiếu → khóa → đã đủ");
            var farm = cards.First(c => c.TypeId == "BLD_004");
            Assert.AreEqual(CatalogCardState.Full, farm.State);
            Assert.AreEqual("Đã xây 1/2", farm.CountText);
            Assert.IsFalse(farm.CanPlace);

            var nest = CatalogPresenter.Catalog(s, "dragon", Lang.Vi, Cat).Cards.Single();
            Assert.AreEqual(CatalogCardState.Owned, nest.State);
        }

        [Test]
        public void Place_block_reports_outside_and_overlap()
        {
            var s = FakeIsland.Create(Now);
            Assert.AreEqual("Ngoài đảo", CatalogPresenter.PlaceBlock(s, Cat, 3, 5, 5, Lang.Vi));
            Assert.AreEqual("Chồng lên Nhà chính", CatalogPresenter.PlaceBlock(s, Cat, 3, 31, 31, Lang.Vi));
            Assert.IsNull(CatalogPresenter.PlaceBlock(s, Cat, 3, 16, 16, Lang.Vi));
            Assert.IsTrue(CatalogPresenter.NearestFree(s, Cat, 3, 31, 31, out int x, out int y));
            Assert.IsNull(CatalogPresenter.PlaceBlock(s, Cat, 3, x, y, Lang.Vi));
        }

        [Test]
        public void Placement_confirm_locked_with_reason_when_invalid()
        {
            var s = FakeIsland.Create(Now);
            s.Buildings.RemoveAll(b => b.TypeId == "BLD_005");
            var bad = CatalogPresenter.Placement(s, Cat, "BLD_005", 31, 31, Lang.Vi);
            Assert.IsFalse(bad.Valid);
            Assert.AreEqual("× Chồng lên Nhà chính", bad.ReasonText);
            Assert.IsFalse(bad.Confirm.Enabled);
            var ok = CatalogPresenter.Placement(s, Cat, "BLD_005", 16, 16, Lang.Vi);
            Assert.IsTrue(ok.Valid, ok.ReasonText);
            Assert.IsTrue(ok.Confirm.Enabled, ok.Confirm.DisabledReasonText);
        }

        [Test]
        public void Build_creates_level0_building_with_job_then_level1()
        {
            var s = FakeIsland.Create(Now);
            s.Buildings.RemoveAll(b => b.TypeId == "BLD_005");
            long t = Now;
            var server = new FakeServer(s, R, () => t);
            long gold = s.Balance("gold");
            var r = server.Resolve("b1", CatalogPresenter.BuildEndpoint, "BLD_005", CatalogPresenter.BuildPayload("BLD_005", 16, 16, 90));
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            FakeServer.Apply(s, r);
            Assert.AreEqual(gold - 150, s.Balance("gold"));
            var b = s.Buildings.Single(x => x.TypeId == "BLD_005");
            Assert.AreEqual(0, b.Level);
            Assert.AreEqual(90, b.Rotation);
            Assert.AreEqual(0, BuildingPresenter.FreeBuilders(s));

            var again = server.Resolve("b2", CatalogPresenter.BuildEndpoint, "BLD_005", CatalogPresenter.BuildPayload("BLD_005", 20, 16, 0));
            Assert.AreEqual("FEATURE_LOCKED", again.ErrorCode, "xưởng gỗ chỉ được 1");

            t = Now + 120;
            server.AdvanceTo(t);
            Assert.AreEqual(1, b.Level);
            Assert.AreEqual(100_000, b.RatePerHourMilli);
        }

        [Test]
        public void Build_rejects_occupied_cell()
        {
            var s = FakeIsland.Create(Now);
            s.Buildings.RemoveAll(b => b.TypeId == "BLD_005");
            var r = new FakeServer(s, R, () => Now).Resolve("b1", CatalogPresenter.BuildEndpoint, "BLD_005",
                CatalogPresenter.BuildPayload("BLD_005", 31, 31, 0));
            Assert.AreEqual("CELL_OCCUPIED", r.ErrorCode);
        }
    }
}
