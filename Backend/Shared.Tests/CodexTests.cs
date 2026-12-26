using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class CodexTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Grid_groups_by_family_and_hides_unknown()
        {
            var s = FakeIsland.Create(Now);
            var vm = CodexPresenter.Screen(s, null, null, null, Lang.Vi, R);
            Assert.AreEqual("Đã mở 7/30 loài", vm.ProgressText, "6 loài đang có + 1 đã thả");
            Assert.AreEqual(6, vm.Groups.Count);
            Assert.AreEqual("Lâm long", vm.Groups[0].HeaderText);
            var cells = vm.Groups.SelectMany(g => g.Cells).ToList();
            Assert.AreEqual(30, cells.Count);
            var unknown = cells.Single(c => c.SpeciesId == "DRG_003");
            Assert.AreEqual(CodexState.Unknown, unknown.State);
            Assert.AreEqual("???", unknown.NameText);
            Assert.IsNull(unknown.ElementId, "chưa biết không lộ nguyên tố");
            Assert.AreEqual("×1", cells.Single(c => c.SpeciesId == "DRG_001").BadgeText);
            Assert.AreEqual("Đã thả", cells.Single(c => c.SpeciesId == "DRG_002").BadgeText);
            Assert.AreEqual(CodexState.Seen, cells.Single(c => c.SpeciesId == "DRG_005").State);
        }

        [Test]
        public void Detail_depends_on_state()
        {
            var s = FakeIsland.Create(Now);
            var owned = CodexPresenter.Screen(s, "DRG_001", null, null, Lang.Vi, R).Detail;
            Assert.AreEqual("Rồng Mộc", owned.TitleText);
            Assert.AreEqual("Đang có 1", owned.StateText);
            Assert.AreEqual("Sở trường: Hồi phục ổn định", owned.NicheText);
            Assert.AreEqual("Nơi gặp: Hướng dẫn đầu game", owned.WhereText);
            Assert.AreEqual("dragon_list", owned.ViewDragons.Target);

            var seen = CodexPresenter.Screen(s, "DRG_005", null, null, Lang.Vi, R).Detail;
            Assert.AreEqual("Đã thấy", seen.StateText);
            Assert.IsNull(seen.NicheText, "đã thấy: không chỉ số/sở trường");
            Assert.AreEqual("Nơi gặp: Thắng màn 4 lần đầu", seen.WhereText);
            Assert.IsNull(seen.ViewDragons);

            var unknownOpen = CodexPresenter.Screen(s, "DRG_003", null, null, Lang.Vi, R).Detail;
            Assert.AreEqual("Chưa gặp loài này.", unknownOpen.StateText);
            Assert.AreEqual("Gợi ý: Thắng màn 2 lần đầu", unknownOpen.WhereText);
            var unknownLocked = CodexPresenter.Screen(s, "DRG_020", null, null, Lang.Vi, R).Detail;
            Assert.IsNull(unknownLocked.WhereText, "màn 19 còn khóa: không gợi ý");
        }

        [Test]
        public void Filters_and_release_keep_state()
        {
            var s = FakeIsland.Create(Now);
            var dragons = CodexPresenter.Screen(s, null, "FAM_002", null, Lang.Vi, R);
            Assert.AreEqual(1, dragons.Groups.Count);
            Assert.AreEqual("Họ: Dực long", dragons.FamilyFilterText);
            var fire = CodexPresenter.Screen(s, null, null, "fire", Lang.Vi, R);
            Assert.IsTrue(fire.Groups.SelectMany(g => g.Cells).All(c => c.ElementId == "fire"));
            Assert.AreEqual("Nguyên tố: Hỏa", fire.ElementFilterText);

            s.Dragons.RemoveAll(d => d.SpeciesId == "DRG_001");
            var after = CodexPresenter.Screen(s, "DRG_001", null, null, Lang.Vi, R);
            Assert.AreEqual(CodexState.OwnedBefore, after.Detail.State, "thả rồng không làm codex lùi");
            Assert.AreEqual("Đã mở 7/30 loài", after.ProgressText);
        }
    }
}
