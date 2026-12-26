using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class SystemTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void System_views_use_lifecycle_copy_and_one_button()
        {
            var m = SystemPresenter.View(SystemKind.Maintenance, Now, Lang.Vi, t => "21:30", false);
            Assert.AreEqual("Máy chủ đang bảo trì", m.TitleText);
            Assert.AreEqual("Hệ thống đang bảo trì. Dự kiến mở lại lúc 21:30.", m.BodyText);
            Assert.AreEqual("Thử lại", m.Primary.LabelText);
            Assert.AreEqual("sys.primary", m.Primary.UxId);
            StringAssert.Contains("(time not announced)", SystemPresenter.View(SystemKind.Maintenance, 0, Lang.En, t => "x", false).BodyText);

            Assert.AreEqual("Vào lại trên máy này", SystemPresenter.View(SystemKind.SessionReplaced, 0, Lang.Vi, null, false).Primary.LabelText);
            Assert.AreEqual("Update", SystemPresenter.View(SystemKind.ForceUpdate, 0, Lang.En, null, false).Primary.LabelText);
            var off = SystemPresenter.View(SystemKind.OfflineFull, 0, Lang.Vi, null, true);
            Assert.AreEqual("Mất kết nối mạng", off.TitleText);
            Assert.IsTrue(off.Primary.Pending);
            Assert.AreEqual("offline_full", off.ScreenId);
        }

        [Test]
        public void Offline_full_after_30s_and_backoff()
        {
            Assert.IsFalse(SystemPresenter.ShouldShowOffline(false, Now, Now + 29));
            Assert.IsTrue(SystemPresenter.ShouldShowOffline(false, Now, Now + 30));
            Assert.IsFalse(SystemPresenter.ShouldShowOffline(true, Now, Now + 60));
            Assert.AreEqual(new[] { 5, 10, 20, 30, 30 },
                new[] { SystemPresenter.RetryDelay(0), SystemPresenter.RetryDelay(1), SystemPresenter.RetryDelay(2), SystemPresenter.RetryDelay(3), SystemPresenter.RetryDelay(9) });
            Assert.AreEqual(SystemKind.SessionReplaced, SystemPresenter.FromError("SESSION_REPLACED"));
            Assert.IsNull(SystemPresenter.FromError("OFFLINE"));
        }

        [Test]
        public void Welcome_back_only_after_4h_with_max_3_lines()
        {
            var s = FakeIsland.Create(Now);
            Assert.IsNull(SystemPresenter.WelcomeBack(s, Now, 0, Lang.Vi, R), "lần đầu mở");
            Assert.IsNull(SystemPresenter.WelcomeBack(s, Now, Now - 4 * 3600, Lang.Vi, R), "vắng đúng 4 giờ");

            var vm = SystemPresenter.WelcomeBack(s, Now, Now - 5 * 3600, Lang.Vi, R);
            Assert.IsNotNull(vm);
            Assert.AreEqual("Khi bạn vắng mặt", vm.TitleText);
            Assert.LessOrEqual(vm.Lines.Count, 3);
            int ready = BuildingPresenter.CountReady(s, Now);
            Assert.Greater(ready, 0);
            Assert.AreEqual($"{ready} công trình đầy hàng", vm.Lines[0].Text);
            Assert.AreEqual("wb.line[1]", vm.Lines[0].UxId);
            Assert.AreEqual("Ấp trứng đã xong", vm.Lines[1].Text);
            Assert.AreEqual("Thu hoạch tất cả", vm.Primary.LabelText);
            Assert.AreEqual("UI_island_harvest_all", vm.Primary.Endpoint);
        }

        [Test]
        public void Welcome_back_without_full_buildings_goes_home()
        {
            var s = FakeIsland.Create(Now);
            s.Buildings.RemoveAll(b => BuildingPresenter.BufferNow(b, Now) >= 1);
            foreach (var d in s.Dragons) d.Satiety = 100;
            var vm = SystemPresenter.WelcomeBack(s, Now, Now - 5 * 3600, Lang.En, R);
            Assert.AreEqual(1, vm.Lines.Count);
            Assert.AreEqual("Incubation finished", vm.Lines[0].Text);
            Assert.AreEqual("Back to island", vm.Primary.LabelText);
            Assert.IsNull(vm.Primary.Endpoint);

            s.Jobs.Clear();
            Assert.IsNull(SystemPresenter.WelcomeBack(s, Now, Now - 5 * 3600, Lang.En, R), "không có gì đáng nói");
        }
    }
}
