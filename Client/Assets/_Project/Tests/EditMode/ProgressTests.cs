using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>S54 Tiến trình Nhà chính (D20.41, H05 §6).</summary>
    public class ProgressTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Next_hq_shows_cost_conditions_and_unlocks()
        {
            var s = FakeIsland.Create(Now);
            s.Jobs.RemoveAll(j => j.TargetId == "B_HQ");
            var vm = ProgressPresenter.Screen(s, Now, Lang.Vi, R);
            Assert.AreEqual("Tiến trình", vm.TitleText);
            Assert.AreEqual("Nhà chính cấp 4", vm.CurrentText);
            Assert.AreEqual("Mốc kế tiếp: Nhà chính cấp 5", vm.NextText);
            Assert.AreEqual(3, vm.Cost.Count);
            Assert.AreEqual("gold", vm.Cost[0].ResourceId);
            Assert.AreEqual(920, vm.Cost[0].Need);
            Assert.IsNull(vm.JobText);
            Assert.IsTrue(vm.Conditions.Exists(c => c.Text.StartsWith("Thợ rảnh")));
            Assert.AreEqual("Mở khóa ở cấp 5", vm.UnlocksHeadText);
            var texts = vm.Unlocks.ConvertAll(u => u.Text);
            CollectionAssert.Contains(texts, "Đàn hoạt động 6 → 10");
            CollectionAssert.Contains(texts, "Sức chứa sở hữu 24 → 50");
            CollectionAssert.Contains(texts, "Mở rộng đảo 40 × 40");
            CollectionAssert.Contains(texts, "Công trình khác lên tối đa cấp 5");
            Assert.AreEqual("building?id=B_HQ", vm.GoHq.Target);
            Assert.AreEqual("Tới Nhà chính", vm.GoHq.LabelText);
            foreach (var t in texts) StringAssert.DoesNotContain("giờ nữa", t, "không dự báo kinh tế");
        }

        [Test]
        public void Short_resources_and_running_job()
        {
            var s = FakeIsland.Create(Now);
            s.Balances["stone"] = 10;
            var vm = ProgressPresenter.Screen(s, Now, Lang.En, R);
            Assert.IsTrue(vm.Cost.Find(c => c.ResourceId == "stone").IsShort);
            Assert.IsTrue(vm.Conditions.Exists(c => !c.Met && c.Text == "Not enough resources"));
            Assert.IsNotNull(vm.JobText, "fixture đang nâng Nhà chính");
            Assert.IsFalse(vm.Conditions.Exists(c => c.Text.StartsWith("Free builders")), "đang nâng thì không cần thợ mới");
        }

        [Test]
        public void Max_level_has_no_next()
        {
            var s = FakeIsland.Create(Now);
            s.Account.HqLevel = 12;
            var vm = ProgressPresenter.Screen(s, Now, Lang.Vi, R);
            Assert.IsNotNull(vm.MaxText);
            Assert.IsNull(vm.NextText);
            Assert.AreEqual(0, vm.Unlocks.Count);
            Assert.IsNotNull(vm.GoHq);
        }

        [Test]
        public void Building_unlocks_appear_at_their_level()
        {
            var s = FakeIsland.Create(Now);
            s.Account.HqLevel = 9;
            var texts = ProgressPresenter.Screen(s, Now, Lang.Vi, R).Unlocks.ConvertAll(u => u.Text);
            Assert.IsTrue(texts.Exists(t => t.StartsWith("Công trình mới: ")), string.Join(";", texts));
            CollectionAssert.Contains(texts, "Mở rộng đảo 48 × 48");
        }
    }
}
