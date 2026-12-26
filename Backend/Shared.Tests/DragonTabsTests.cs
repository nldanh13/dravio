using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class DragonTabsTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Genes_tab_shows_known_only_parents_and_elements()
        {
            var s = FakeIsland.Create(Now);
            var vm = DragonTabsPresenter.Genes(s, s.Dragon("DRG_A1"), Now, Lang.Vi, R);
            Assert.AreEqual("Gen đã biết 5/23", vm.KnownHeadText);
            Assert.AreEqual(18, vm.UnknownCount);
            var horn = vm.Genes.Single(g => g.GeneId == "horn");
            Assert.AreEqual("Sừng", horn.NameText);
            Assert.AreEqual("Biến thể", horn.ValueText);
            Assert.AreEqual("7/10", vm.Genes.Single(g => g.GeneId == "build").ValueText);
            Assert.IsTrue(vm.Parents.All(p => p.TagText == "Hoang dã"), "rồng gốc không có bố mẹ");
            Assert.AreEqual("genetics_view?id=DRG_A1", vm.Tree.Target);
            Assert.AreEqual(1, vm.Elements.Count);
            Assert.AreEqual("+15%", vm.Elements[0].ResistText);
            Assert.IsFalse(vm.Breed.Enabled, "A1 đang bận");

            var a6 = DragonTabsPresenter.Genes(s, s.Dragon("DRG_A6"), Now, Lang.Vi, R);
            Assert.AreEqual(2, a6.Elements.Count);
            Assert.AreEqual("+10%", a6.Elements[1].ResistText);
        }

        [Test]
        public void Parents_show_released_and_wild()
        {
            var s = FakeIsland.Create(Now);
            var vm = DragonTabsPresenter.Genes(s, s.Dragon("DRG_A5"), Now, Lang.Vi, R);
            Assert.AreEqual("Đá Xám", vm.Parents[0].NameText);
            Assert.AreEqual("Đã thả", vm.Parents[0].TagText);
            Assert.IsNull(vm.Parents[0].Target, "đã thả: không mở hồ sơ");
            Assert.AreEqual("Rồng Sa Thạch", vm.Parents[1].NameText);
            Assert.IsNull(vm.Parents[1].TagText);
        }

        [Test]
        public void Skills_and_gear_tabs_summarize()
        {
            var s = FakeIsland.Create(Now);
            var sk = DragonTabsPresenter.Skills(s, s.Dragon("DRG_A1"), Lang.Vi, R);
            Assert.AreEqual(5, sk.Slots.Count);
            Assert.AreEqual("skills?id=DRG_A1", sk.Manage.Target);
            var gear = DragonTabsPresenter.Gear(s, s.Dragon("DRG_A4"), Lang.Vi, R);
            Assert.AreEqual(3, gear.Presets.Count);
            Assert.IsTrue(gear.Presets[0].Selected);
            Assert.AreEqual("Từ trang bị: Tấn công +11,04 · Phòng thủ +7,8", gear.TotalText);
            Assert.AreEqual("gear?id=DRG_A4", gear.Manage.Target);
            Assert.AreEqual("Chưa mặc trang bị nào", DragonTabsPresenter.Gear(s, s.Dragon("DRG_A1"), Lang.Vi, R).TotalText);
        }

        [Test]
        public void Pedigree_loads_two_generations_then_expands()
        {
            var s = FakeIsland.Create(Now);
            var vm = DragonTabsPresenter.Pedigree(s, "DRG_A5", 2, Lang.Vi, R);
            Assert.AreEqual("Phả hệ · Rồng Băng Sơn", vm.TitleText);
            CollectionAssert.AreEquivalent(new[] { "DRG_A5", "DRG_L1", "DRG_L2", "DRG_L3", "DRG_L4" }, vm.Nodes.Select(n => n.DragonId).ToArray());
            var l3 = vm.Nodes.Single(n => n.DragonId == "DRG_L3");
            Assert.AreEqual(2, l3.Generation);
            Assert.AreEqual(0, l3.Slot);
            Assert.IsTrue(l3.CanExpand);
            Assert.IsTrue(l3.Released);
            Assert.IsNotNull(vm.Expand);

            var more = DragonTabsPresenter.Pedigree(s, "DRG_A5", 3, Lang.Vi, R);
            Assert.AreEqual(7, more.Nodes.Count);
            Assert.IsNull(more.Expand, "không còn đời trước");
            Assert.AreEqual(1, more.Nodes.Single(n => n.DragonId == "DRG_L6").Slot);

            var founder = DragonTabsPresenter.Pedigree(s, "DRG_A1", 2, Lang.Vi, R);
            Assert.AreEqual(1, founder.Nodes.Count);
            Assert.IsTrue(founder.Nodes[0].Wild);
        }
    }
}
