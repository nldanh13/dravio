using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class CraftTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Catalog_has_p1_instant_recipes()
        {
            Assert.AreEqual(11, R.Craft.All.Count);
            var ess = R.Craft.Get("REC_001");
            Assert.AreEqual("BLD_003", ess.Station);
            Assert.AreEqual("ITM_007", ess.OutItem);
            Assert.AreEqual(10, ess.BatchMax);
            Assert.IsTrue(R.Craft.All.All(r => r.Gold >= 0), "không công thức nào tốn kim cương");
        }

        [Test]
        public void Screen_lists_stations_rows_and_detail()
        {
            var s = FakeIsland.Create(Now);
            var vm = CraftPresenter.Screen(s, null, null, null, 1, Lang.Vi, R);
            CollectionAssert.AreEqual(new[] { "BLD_001", "BLD_003" }, vm.Stations.Select(x => x.Id).ToArray());
            Assert.AreEqual("Nhà chính", vm.Stations[0].LabelText);
            Assert.AreEqual(10, vm.Rows.Count);
            var first = vm.Rows[0];
            Assert.AreEqual("Nanh Gỗ I", first.NameText);
            Assert.AreEqual("Làm được ×3", first.CanMakeText);
            Assert.IsNull(vm.Rows.Single(r => r.RecipeId == "REC_008").CanMakeText);

            var d = vm.Detail;
            Assert.AreEqual("Nanh Gỗ I ×1", d.OutputText);
            Assert.AreEqual("Phổ thông", d.RarityText);
            Assert.AreEqual("Tấn công +8", d.StatText);
            Assert.AreEqual("Chỉ số cố định, không có chỉ số phụ", d.SubText);
            Assert.AreEqual("Quặng thô 2 · có 12", d.Inputs[0].Text);
            Assert.AreEqual("Vàng 100 · có 9.850", d.Inputs[2].Text);
            Assert.AreEqual(3, d.MaxQty);
            Assert.IsTrue(d.Confirm.Enabled);

            var can = CraftPresenter.Screen(s, "BLD_001", "can", null, 1, Lang.Vi, R);
            CollectionAssert.AreEquivalent(new[] { "REC_002", "REC_003", "REC_006", "REC_011" }, can.Rows.Select(x => x.RecipeId).ToArray());
            var items = CraftPresenter.Screen(s, "BLD_001", "item", null, 1, Lang.Vi, R);
            Assert.AreEqual("Không có công thức nào ở mục này", items.EmptyText);
        }

        [Test]
        public void Qty_is_capped_by_batch_and_materials()
        {
            var s = FakeIsland.Create(Now);
            var d = CraftPresenter.Screen(s, null, null, "REC_002", 9, Lang.Vi, R).Detail;
            Assert.AreEqual(3, d.Qty, "chỉ đủ nguyên liệu 3 lần");
            Assert.AreEqual("Quặng thô 6 · có 12", d.Inputs[0].Text);
            s.Inventory["ITM_010"] = 100;
            s.Inventory["ITM_011"] = 100;
            d = CraftPresenter.Screen(s, null, null, "REC_002", 50, Lang.Vi, R).Detail;
            Assert.AreEqual(10, d.MaxQty, "batch_max");
            Assert.AreEqual(10, d.Qty);
        }

        [Test]
        public void Missing_materials_block_and_point_to_source()
        {
            var s = FakeIsland.Create(Now);
            var vm = CraftPresenter.Screen(s, null, null, "REC_001", 1, Lang.Vi, R);
            Assert.AreEqual("BLD_003", vm.Stations.Single(x => x.Selected).Id, "mở theo công thức thì chọn đúng trạm");
            var line = vm.Detail.Inputs[0];
            Assert.IsTrue(line.Short);
            Assert.AreEqual("thiếu 6", line.ShortText);
            Assert.IsNotNull(line.SourceTarget);
            Assert.IsFalse(vm.Detail.Confirm.Enabled);
            Assert.AreEqual("Thiếu nguyên liệu", vm.Detail.Confirm.LabelText);
        }

        [Test]
        public void Confirm_spends_inputs_and_creates_gear()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            int gearBefore = s.Gear.Count;
            var a = CraftPresenter.Screen(s, null, null, "REC_002", 2, Lang.Vi, R).Detail.Confirm;
            var r = server.Resolve("c1", a.Endpoint, a.TargetId, a.Payload);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            FakeServer.Apply(s, r);
            Assert.AreEqual(8, s.Inventory["ITM_010"]);
            Assert.AreEqual(1, s.Inventory["ITM_011"]);
            Assert.AreEqual(9650, s.Balance("gold"));
            Assert.AreEqual(gearBefore + 2, s.Gear.Count);
            Assert.IsTrue(s.Gear.Skip(gearBefore).All(g => g.DefId == "GEA_001" && g.Enhance == 0 && g.DragonId == null));

            Assert.AreEqual("INSUFFICIENT", server.Resolve("c2", CraftPresenter.ConfirmEndpoint, null, "recipe_id=REC_002&quantity=2&preview_id=local").ErrorCode);
            Assert.AreEqual("INVALID_QUANTITY", server.Resolve("c3", CraftPresenter.ConfirmEndpoint, null, "recipe_id=REC_002&quantity=11&preview_id=local").ErrorCode);
            Assert.AreEqual("PREVIEW_EXPIRED", server.Resolve("c4", CraftPresenter.ConfirmEndpoint, null, "recipe_id=REC_002&quantity=1&preview_id=old").ErrorCode);
        }

        [Test]
        public void Bag_and_building_link_to_craft()
        {
            var s = FakeIsland.Create(Now);
            var ore = BagPresenter.Detail(s, "ITM_010", Now, Lang.Vi, R);
            Assert.AreEqual("Dùng để chế tạo", ore.Action.LabelText);
            Assert.AreEqual("craft?recipe=REC_002", ore.Action.Target);
            var nest = s.Buildings.First(b => b.TypeId == "BLD_003");
            Assert.AreEqual("craft?station=BLD_003", BuildingPresenter.Panel(s, nest.Id, Now, Lang.Vi, R.Buildings).Craft.Target);
        }
    }
}
