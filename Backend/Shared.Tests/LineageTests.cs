using System.Linq;
using WingsToLight.Core.Navigation;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class LineageTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        static IslandState Family()
        {
            var s = FakeIsland.Create(Now);
            var child = s.Dragon("DRG_A5");
            child.ParentIds = new[] { "DRG_A4", "DRG_A6" };
            child.KnownGenes.Clear();
            child.KnownGenes["base_color"] = "palette_a+palette_b";
            child.KnownGenes["tail"] = "standard";
            child.KnownGenes["speed"] = "7";
            var parent = s.Dragon("DRG_A4");
            parent.KnownGenes.Clear();
            parent.KnownGenes["base_color"] = "palette_a";
            parent.KnownGenes["tail"] = "standard";
            parent.KnownGenes["speed"] = "7";
            parent.KnownGenes["horn"] = "variant";
            return s;
        }

        static DragonGenesVM Genes(IslandState s, string id, Lang lang = Lang.Vi) =>
            DragonTabsPresenter.Genes(s, s.Dragon(id), Now, lang, R);

        [Test]
        public void Both_directions_show_only_matching_known_appearance()
        {
            var s = Family();
            var child = Genes(s, "DRG_A5");
            Assert.AreEqual("dragon_profile?id=DRG_A4&tab=genes", child.Parents[0].Target);
            Assert.AreEqual("Giống nhau ở Đuôi", child.Parents[0].SharedText);
            Assert.AreEqual("Bảng màu A + Bảng màu B", child.Genes.Single(g => g.GeneId == "base_color").ValueText);
            Assert.AreEqual(20, child.UnknownCount);
            Assert.IsFalse(child.Genes.Any(g => g.GeneId == "horn"));
            CollectionAssert.AreEqual(new[] { "base_color", "tail" },
                DragonTabsPresenter.Appearance(s.Dragon("DRG_A5"), Lang.Vi).Select(c => c.GeneId));
            Assert.IsFalse(child.Breed.Enabled);
            Assert.IsNull(child.ParentsPair.Endpoint);
            Assert.AreEqual("breed?a=DRG_A4&b=DRG_A6", child.ParentsPair.Target);
            var parent = Genes(s, "DRG_A4", Lang.En);
            var link = parent.Children.Single();
            Assert.AreEqual("dragon_profile?id=DRG_A5&tab=genes", link.Target);
            Assert.AreEqual("Shared traits · Tail", link.SharedText);
            Assert.IsNull(parent.ParentsPair);
            Assert.AreEqual("Palette A + Palette B", Genes(s, "DRG_A5", Lang.En).Genes.Single(g => g.GeneId == "base_color").ValueText);
            Assert.AreEqual(3, s.Dragon("DRG_A5").KnownGenes.Count);
            s.Account.TutorialDone = false;
            Assert.IsNull(Genes(s, "DRG_A5").ParentsPair);
        }

        [TestCase("DRG_A4", "DRG_A5")]
        [TestCase("DRG_A5", "DRG_A4")]
        public void Sanctuary_relatives_open_only_read_only_profiles(string preservedId, string focusId)
        {
            var s = Family();
            var relative = s.Dragon(preservedId);
            s.Dragons.Remove(relative);
            s.Preserved.Add(relative);
            var vm = Genes(s, focusId);
            var card = vm.Parents.Concat(vm.Children).Single(c => c.DragonId == preservedId);
            Assert.AreEqual("Bảo tồn", card.TagText);
            Assert.AreEqual("dragon_profile?id=" + preservedId, card.Target);
            Assert.IsNull(card.SharedText);
            Assert.IsNull(vm.ParentsPair);
            if (focusId == "DRG_A5")
            {
                var node = DragonTabsPresenter.Pedigree(s, focusId, 2, Lang.Vi, R).Nodes.Single(n => n.DragonId == preservedId);
                Assert.IsTrue(node.Preserved);
                Assert.IsFalse(node.Released);
                Assert.AreEqual(card.Target, node.Target);
            }
        }

        [Test]
        public void Large_families_show_newest_first_and_only_build_the_requested_page()
        {
            var s = Family();
            var parent = s.Dragon("DRG_A4");
            int size = DragonTabsPresenter.ChildrenPerPage;
            for (int i = 1; i <= size; i++)
                s.Preserved.Add(new DragonState
                {
                    Id = "DRG_PRES_" + i, SpeciesName = parent.SpeciesName, BornAt = Now + i,
                    ParentIds = new[] { "DRG_A4", "DRG_A6" },
                });
            var first = Genes(s, parent.Id);
            Assert.AreEqual(size + 1, first.ChildCount);
            Assert.AreEqual(size, first.Children.Count);
            Assert.AreEqual("DRG_PRES_" + size, first.Children[0].DragonId);
            var last = DragonTabsPresenter.Genes(s, parent, Now, Lang.Vi, R, int.MaxValue);
            Assert.AreEqual(1, last.ChildrenPage);
            Assert.AreEqual("DRG_A5", last.Children.Single().DragonId);
        }

        [Test]
        public void Released_ancestor_links_only_to_discovered_species()
        {
            var s = FakeIsland.Create(Now);
            PedigreeNodeVM Ancestor() => DragonTabsPresenter.Pedigree(s, "DRG_A5", 2, Lang.Vi, R).Nodes.Single(n => n.DragonId == "DRG_L1");
            var released = Ancestor();
            Assert.IsTrue(released.Released);
            Assert.AreEqual("codex?species=DRG_011", released.Target);
            var detail = CodexPresenter.Screen(s, DeepLink.Parse(released.Target).Arg("species"), null, null, Lang.Vi, R).Detail;
            Assert.AreEqual(CodexState.Seen, detail.State);
            Assert.IsNull(detail.NicheText);
            s.CodexSeen.Remove("DRG_011");
            var unknown = Ancestor();
            Assert.IsNull(unknown.Target);
            Assert.IsNull(unknown.ElementId);
            Assert.AreEqual("???", unknown.SpeciesText);
            Assert.AreEqual("???", unknown.NameText);
            var card = Genes(s, "DRG_A5").Parents[0];
            Assert.IsNull(card.ElementId);
            Assert.AreEqual("???", card.SpeciesText);
        }

        [Test]
        public void Sparse_branches_fit_actual_leaves_and_ignore_path_cycles()
        {
            var s = Family();
            var child = s.Dragon("DRG_A5");
            child.ParentIds = new[] { null, "DRG_A4" };
            s.Dragon("DRG_A4").ParentIds = new[] { "DRG_A5", "DRG_A6" };
            var vm = DragonTabsPresenter.Pedigree(s, child.Id, 99, Lang.En, R);
            Assert.AreEqual(DragonTabsPresenter.PedigreeMaxDepth, vm.Depth);
            Assert.AreEqual(1, vm.RowCount);
            Assert.AreEqual(3, vm.Nodes.Count);
            Assert.IsTrue(vm.Nodes.All(n => n.Row == 0));
            var other = vm.Nodes.Single(n => n.DragonId == "DRG_A6");
            Assert.AreEqual(3, other.Slot);
            Assert.AreEqual("dragon_profile?id=DRG_A6&tab=genes", other.Target);
            Assert.IsNull(vm.Expand);
            Assert.IsNull(Genes(s, child.Id).ParentsPair);

            child.ParentIds = new[] { "DRG_A4", "DRG_A4" };
            Assert.IsNull(Genes(s, child.Id).ParentsPair);
            child.ParentIds = new[] { "DRG_A4", "DRG_A1" };
            s.Dragon("DRG_A1").ParentIds = new[] { "DRG_A6" };
            vm = DragonTabsPresenter.Pedigree(s, child.Id, 2, Lang.En, R);
            Assert.AreEqual(2, vm.RowCount);
            Assert.AreEqual(.5f, vm.Nodes.Single(n => n.Generation == 0).Row);
            Assert.AreEqual(2, vm.Nodes.Count(n => n.DragonId == "DRG_A6"), "same ancestor in separate branches");
        }
    }
}
