using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class GearTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        static FakeReceipt Send(FakeServer server, IslandState s, string req, ActionVM a)
        {
            var r = server.Resolve(req, a.Endpoint, a.TargetId, a.Payload);
            FakeServer.Apply(s, r);
            return r;
        }

        [Test]
        public void Catalog_values_and_pity()
        {
            Assert.AreEqual(10, R.Gear.All.Count, "chỉ trang bị P1");
            Assert.AreEqual(9.44, GearCatalog.Value(R.Gear.Get("GEA_001"), 3), 1e-9);
            Assert.AreEqual(100, GearCatalog.Chance(5, 0));
            Assert.AreEqual(90, GearCatalog.Chance(6, 0));
            Assert.AreEqual(100, GearCatalog.Chance(6, 1), "trượt 1 lần ở +6 thì chắc chắn");
            Assert.AreEqual(66, GearCatalog.Chance(10, 1));
            Assert.AreEqual(100, GearCatalog.Chance(10, 3));
        }

        [Test]
        public void Screen_shows_slots_bag_and_compare()
        {
            var s = FakeIsland.Create(Now);
            var vm = GearPresenter.Screen(s, "DRG_A4", 0, null, Lang.Vi, R);
            Assert.AreEqual("Trang bị · Rồng Sét", vm.TitleText);
            Assert.AreEqual(3, vm.Presets.Count);
            Assert.AreEqual("Bộ 1", vm.Presets[0].LabelText);
            Assert.IsFalse(vm.Slots[1].Locked, "cấp 15 mở ô phòng thủ");
            Assert.IsTrue(vm.Slots[2].Locked);
            Assert.AreEqual("Mở ở cấp 25", vm.Slots[2].LockText);
            Assert.AreEqual("+5", vm.Slots[1].LevelText);
            CollectionAssert.AreEqual(new[] { "G_2", "G_1", "G_5", "G_4" }, vm.Items.Select(x => x.GearId).ToArray());
            Assert.AreEqual("Đang mặc", vm.Items[0].WornText);
            Assert.AreEqual("Đang mặc: Rồng Hoàng Hôn", vm.Items[1].WornText);
            Assert.AreEqual("G_2", vm.SelectedGearId);
            Assert.AreEqual("Tháo", vm.Primary.LabelText);
            Assert.AreEqual("Tấn công rồng 100 → 100", vm.DeltaText);

            vm = GearPresenter.Screen(s, "DRG_A4", 0, "G_5", Lang.Vi, R);
            Assert.AreEqual("Tấn công rồng 100 → 97 ▼", vm.DeltaText);
            Assert.AreEqual(-1, vm.DeltaSign);
            Assert.AreEqual("Mặc", vm.Primary.LabelText);
            Assert.IsTrue(vm.Primary.Enabled);
            Assert.AreEqual("Nanh Mây I +6", vm.Current.NameText);
            Assert.AreEqual("Tấn công +8,48", vm.Chosen.StatText);

            vm = GearPresenter.Screen(s, "DRG_A4", 0, "G_4", Lang.Vi, R);
            Assert.IsFalse(vm.Primary.Enabled, "Nanh Bạc I không hợp họ FAM_002");
            Assert.AreEqual(Loc.Get("error.GEAR_INCOMPATIBLE", Lang.Vi), vm.Primary.DisabledReasonText);

            vm = GearPresenter.Screen(s, "DRG_A4", 0, "G_1", Lang.Vi, R);
            Assert.AreEqual("Tháo từ Rồng Hoàng Hôn và mặc cho Rồng Sét?", vm.MoveConfirmText);
            Assert.AreEqual("Tấn công rồng 100 → 98 ▼", vm.DeltaText);

            var en = GearPresenter.Screen(s, "DRG_A4", 1, null, Lang.En, R);
            Assert.AreEqual("Gear · Thunder Dragon", en.TitleText);
            Assert.AreEqual("Unequip", en.Primary.LabelText);
        }

        [Test]
        public void Locked_slot_and_low_level_block_equip()
        {
            var s = FakeIsland.Create(Now);
            var vm = GearPresenter.Screen(s, "DRG_A5", 0, "G_4", Lang.Vi, R);
            Assert.IsTrue(vm.Slots[0].Locked, "cấp 2 chưa mở ô tấn công");
            Assert.IsFalse(vm.Primary.Enabled);
            Assert.AreEqual("Mở ở cấp 5", vm.Primary.DisabledReasonText);
        }

        [Test]
        public void Equip_moves_from_other_dragon_and_updates_presets()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            var vm = GearPresenter.Screen(s, "DRG_A4", 0, "G_1", Lang.Vi, R);
            var r = Send(server, s, "eq1", vm.Primary);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            Assert.AreEqual("DRG_A4", s.GearById("G_1").DragonId);
            Assert.IsNull(s.GearById("G_2").DragonId, "món cũ về túi");
            Assert.AreEqual("G_1", s.Dragon("DRG_A4").GearPresets[0][0]);
            Assert.IsNull(s.Dragon("DRG_A6").GearPresets[0][0]);

            vm = GearPresenter.Screen(s, "DRG_A4", 0, null, Lang.Vi, R);
            Assert.AreEqual("G_1", vm.SelectedGearId);
            r = Send(server, s, "uq1", vm.Primary);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            Assert.IsNull(s.GearById("G_1").DragonId);
            Assert.AreEqual("GEAR_NOT_EQUIPPED", server.Resolve("uq2", GearPresenter.UnequipEndpoint, "DRG_A4", "dragon_id=DRG_A4&slot=attack").ErrorCode);
            Assert.AreEqual("GEAR_INCOMPATIBLE", server.Resolve("eq2", GearPresenter.EquipEndpoint, "DRG_A4", "dragon_id=DRG_A4&gear_id=G_4&slot=attack").ErrorCode);
        }

        [Test]
        public void Preset_with_missing_item_applies_with_empty_slot()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            var vm = GearPresenter.Screen(s, "DRG_A4", 0, null, Lang.Vi, R);
            StringAssert.EndsWith("gear_ids=G_5,,", vm.Presets[1].Payload);
            var r = Send(server, s, "ps1", vm.Presets[1]);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            var d = s.Dragon("DRG_A4");
            Assert.AreEqual(1, d.ActivePreset);
            Assert.AreEqual("DRG_A4", s.GearById("G_5").DragonId);
            Assert.IsNull(s.GearById("G_2").DragonId);
            Assert.IsNull(s.GearById("G_3").DragonId, "ô phòng thủ của bộ 2 trống");
            Assert.AreEqual("G_2", d.GearPresets[0][0], "bộ 1 giữ nguyên");
        }

        [Test]
        public void Enhance_failure_keeps_level_and_pity_guarantees()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            var g = s.GearById("G_2");
            var e = GearPresenter.EnhanceDialog(s, g, R.Gear.Get(g.DefId), Lang.Vi);
            Assert.AreEqual("Cường hóa Nanh Mây I +6 → +7", e.TitleText);
            Assert.AreEqual("Tỷ lệ 80%", e.ChanceText);
            Assert.AreEqual("Đã trượt 0 lần · chắc chắn thành sau 1 lần nữa", e.PityText);
            long gold = s.Balance("gold"), stones = s.Inventory["ITM_088"];
            int attempts = 0;
            while (g.Enhance == 6)
            {
                Assert.LessOrEqual(g.Fails, 1);
                e = GearPresenter.EnhanceDialog(s, g, R.Gear.Get(g.DefId), Lang.Vi);
                var r = Send(server, s, "enh" + attempts++, e.Confirm);
                Assert.IsTrue(r.Accepted, r.ErrorCode);
                Assert.GreaterOrEqual(g.Enhance, 6, "trượt không mất cấp");
            }
            Assert.LessOrEqual(attempts, 2);
            Assert.AreEqual(7, g.Enhance);
            Assert.AreEqual(0, g.Fails);
            Assert.AreEqual(gold - 2000 * attempts, s.Balance("gold"));
            Assert.AreEqual(stones - 3 * attempts, s.Inventory["ITM_088"]);
            Assert.AreEqual("PREVIEW_EXPIRED", server.Resolve("x", GearPresenter.EnhanceEndpoint, "G_2", "gear_id=G_2&target_level=8&preview_id=old").ErrorCode);
            Assert.AreEqual("LEVEL_INVALID", server.Resolve("y", GearPresenter.EnhanceEndpoint, "G_2", "gear_id=G_2&target_level=9&preview_id=local").ErrorCode);
        }

        [Test]
        public void Empty_store_shows_pve_source()
        {
            var s = FakeIsland.Create(Now);
            s.Gear.Clear();
            var vm = GearPresenter.Screen(s, "DRG_A1", 0, null, Lang.Vi, R);
            Assert.IsTrue(vm.Empty);
            Assert.AreEqual("Trang bị kiếm từ PvE", vm.ListEmptyText);
            Assert.AreEqual("pve", vm.GoPve.Target);
            Assert.IsNull(vm.Enhance);
            Assert.IsFalse(vm.Primary.Enabled);
        }
    }
}
