using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class LeaderTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Xp_table_matches_data()
        {
            Assert.AreEqual(50, AchievementCatalog.LeaderLevelMax);
            Assert.AreEqual(2277, AchievementCatalog.LeaderNextXp[6], "cấp 7 → 8");
            Assert.AreEqual(0, AchievementCatalog.LeaderNextXp[49], "cấp tối đa");
            Assert.AreEqual(53, R.Achievements.All.Count);
        }

        [Test]
        public void Profile_shows_level_stats_and_short_id()
        {
            var s = FakeIsland.Create(Now);
            var vm = LeaderPresenter.Screen(s, Now, Lang.Vi, R);
            Assert.AreEqual("Thủ lĩnh", vm.TitleText);
            Assert.AreEqual("Người bảo vệ đảo 1", vm.EquippedTitleText);
            Assert.AreEqual("Cấp 7", vm.LevelText);
            Assert.AreEqual("1.240/2.277", vm.XpText);
            CollectionAssert.AreEqual(new[] { "Số rồng", "Nhà chính", "Sách rồng", "Ngày chơi" }, vm.Stats.Select(x => x.LabelText).ToArray());
            Assert.AreEqual("7", vm.Stats[0].ValueText, "tính cả rồng bảo tồn");
            Assert.AreEqual("13 ngày", vm.Stats[3].ValueText);
            Assert.AreEqual("Mã người chơi: 7F3A9C21…1F08", vm.UidShortText);
            StringAssert.Contains("không làm rồng mạnh hơn", vm.NoteText);

            s.Account.LeaderNextXp = null;
            Assert.AreEqual("Tối đa", LeaderPresenter.Screen(s, Now, Lang.Vi, R).XpText);
            s.Account.EquippedTitle = null;
            Assert.AreEqual("Chưa đeo danh hiệu", LeaderPresenter.Screen(s, Now, Lang.Vi, R).EquippedTitleText);
        }

        [Test]
        public void Titles_sorted_owned_ready_locked_without_evolution()
        {
            var s = FakeIsland.Create(Now);
            var vm = LeaderPresenter.Screen(s, Now, Lang.Vi, R);
            Assert.AreEqual(43, vm.Titles.Count, "ẩn 10 thành tựu tiến hóa (hồ sơ phát hành tắt tiến hóa)");
            Assert.AreEqual("Đã có 2/43 danh hiệu", vm.TitlesHeadText);
            Assert.AreEqual(TitleState.Owned, vm.Titles[0].State);
            Assert.IsTrue(vm.Titles.Single(t => t.AchievementId == "ACH_041").Equipped);
            var ready = vm.Titles.Single(t => t.AchievementId == "ACH_002");
            Assert.AreEqual(TitleState.Ready, ready.State, "7 loài ≥ 6");
            Assert.AreEqual("Đã đạt", ready.ProgressText);
            var locked = vm.Titles.Single(t => t.AchievementId == "ACH_042");
            Assert.AreEqual(TitleState.Locked, locked.State);
            Assert.AreEqual("3/4", locked.ProgressText);
            int firstLocked = vm.Titles.FindIndex(t => t.State == TitleState.Locked);
            Assert.IsTrue(vm.Titles.Skip(firstLocked).All(t => t.State == TitleState.Locked));
        }
    }
}
