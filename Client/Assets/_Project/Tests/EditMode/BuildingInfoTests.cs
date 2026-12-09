using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Tab Thông tin theo loại công trình (S23 §4): bảng ngưỡng bảo vệ của Kho (UX09 §1.2), dòng Tổ rồng, deeplink island?focus.</summary>
    public class BuildingInfoTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Warehouse_shows_balance_and_protection_for_four_basic_resources()
        {
            var s = FakeIsland.Create(Now);
            var vm = BuildingPresenter.Panel(s, "B_STORE", Now, Lang.Vi, R.Buildings);
            CollectionAssert.AreEqual(new[] { "gold", "food", "wood", "stone" }, vm.Storage.ConvertAll(r => r.ResourceId));
            // Kho cấp 3 bảo vệ 1.822 mỗi loại + protection_base 1.000.
            Assert.AreEqual(2822, BuildingPresenter.Protection(s, "gold", R.Buildings));
            var gold = vm.Storage[0];
            Assert.AreEqual("9.850", gold.BalanceText);
            Assert.AreEqual("2.822", gold.ProtectedText);
            Assert.IsFalse(gold.Safe);
            Assert.IsTrue(vm.Storage[3].Safe, "đá 640 nằm trong ngưỡng");
            Assert.AreEqual("Ngưỡng = 1.000 gốc + 1.822 từ kho", vm.StorageBreakdownText);
            Assert.IsNotEmpty(vm.StorageNoteText);
            Assert.AreEqual("", vm.EffectText, "bảng thay dòng hiệu ứng ở tab Thông tin");
            // Tinh thể và kim cương không có dòng; Kho không bảo vệ tinh thể.
            Assert.AreEqual(100, BuildingPresenter.Protection(s, "crystal", R.Buildings));
            Assert.AreEqual(0, BuildingPresenter.Protection(s, "diamond", R.Buildings));
        }

        [Test]
        public void Other_buildings_have_no_storage_table()
        {
            var s = FakeIsland.Create(Now);
            Assert.IsEmpty(BuildingPresenter.Panel(s, "B_FARM", Now, Lang.Vi, R.Buildings).Storage);
            Assert.IsNull(BuildingPresenter.Panel(s, "B_FARM", Now, Lang.Vi, R.Buildings).Hatch);
        }

        [Test]
        public void Nest_shows_roster_and_egg_storage_with_hatch_shortcut()
        {
            var s = FakeIsland.Create(Now);
            var vm = BuildingPresenter.Panel(s, "B_NEST", Now, Lang.En, R.Buildings);
            Assert.AreEqual(2, vm.InfoLines.Count);
            Assert.AreEqual($"Active dragons {s.Dragons.Count}/{s.ActiveCap}", vm.InfoLines[0]);
            Assert.AreEqual($"Eggs {s.StoredEggs}/{SpeciesCatalog.EggCap(s.NestLevel)}", vm.InfoLines[1]);
            Assert.AreEqual("hatch", vm.Hatch.Target);
        }

        [Test]
        public void Island_focus_resolves_building_type_job_and_dragon()
        {
            var s = FakeIsland.Create(Now);
            Assert.AreEqual("building?id=B_STORE", IslandPresenter.FocusLink(s, "building:" + BuildingCatalog.Warehouse));
            Assert.AreEqual("building?id=B_FARM", IslandPresenter.FocusLink(s, "building:B_FARM"));
            Assert.AreEqual("building?id=B_HQ", IslandPresenter.FocusLink(s, "job:JOB_1"));
            Assert.AreEqual("dragon_panel?id=DRG_A1", IslandPresenter.FocusLink(s, "dragon:DRG_A1"));
            Assert.AreEqual("", IslandPresenter.FocusLink(s, null));
            Assert.IsNull(IslandPresenter.FocusLink(s, "building:BLD_099"));
            Assert.IsNull(IslandPresenter.FocusLink(s, "dragon:DRG_P1"), "rồng bảo tồn không ở trên đảo");
            Assert.IsNull(IslandPresenter.FocusLink(s, "nonsense"));
        }
    }
}
