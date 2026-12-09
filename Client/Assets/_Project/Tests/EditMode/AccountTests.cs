using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class AccountTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Guest_view_offers_link_providers()
        {
            var s = FakeIsland.Create(Now);
            var vm = AccountPresenter.View(s, Lang.Vi);
            Assert.IsTrue(vm.Guest);
            Assert.AreEqual("Chưa liên kết · dữ liệu chỉ ở máy này", vm.StatusText);
            Assert.AreEqual("7F3A9C21…1F08", vm.UidText);
            Assert.AreEqual("Việt Nam", vm.RegionText);
            Assert.AreEqual("Liên kết tài khoản", vm.Link.LabelText);
            Assert.AreEqual(2, vm.ProviderOptions.Count);
            Assert.AreEqual("provider=google&proof=fake_proof", vm.ProviderOptions[0].Payload);

            s.Online = false;
            Assert.IsFalse(AccountPresenter.View(s, Lang.Vi).Link.Enabled);
        }

        [Test]
        public void Link_receipt_switches_to_linked_view()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            var a = AccountPresenter.View(s, Lang.Vi).ProviderOptions[0];
            var r = server.Resolve("l1", a.Endpoint, a.TargetId, a.Payload);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            Assert.IsTrue(AccountPresenter.View(s, Lang.Vi).Guest, "chưa áp biên nhận thì vẫn là khách");
            FakeServer.Apply(s, r);
            var vm = AccountPresenter.View(s, Lang.Vi);
            Assert.IsFalse(vm.Guest);
            Assert.AreEqual("Google · n•••@gmail.com", vm.StatusText);
            Assert.IsNull(vm.Link);
            Assert.AreEqual("NOT_READY", server.Resolve("l2", a.Endpoint, null, a.Payload).ErrorCode);
            Assert.AreEqual("FEATURE_LOCKED", new FakeServer(FakeIsland.Create(Now), R, () => Now).Resolve("l3", a.Endpoint, null, "provider=google&proof=x").ErrorCode);
        }

        [Test]
        public void Reminder_rules()
        {
            var s = FakeIsland.Create(Now);
            long start = Now - 120;
            Assert.IsTrue(AccountPresenter.ShowReminder(s, Now, start, false, -1, 0), "Nhà chính 4 ≥ 3");
            Assert.IsFalse(AccountPresenter.ShowReminder(s, Now, Now - 30, false, -1, 0), "60 giây đầu phiên");
            Assert.IsFalse(AccountPresenter.ShowReminder(s, Now, start, true, -1, 0), "có hộp thoại khác");
            Assert.IsFalse(AccountPresenter.ShowReminder(s, Now, start, false, QuestProgress.Day(Now), 0), "đã chạm hôm nay");
            Assert.IsTrue(AccountPresenter.ShowReminder(s, Now, start, false, QuestProgress.Day(Now) - 1, 0), "ngày mới hiện lại");
            Assert.IsFalse(AccountPresenter.ShowReminder(s, Now, start, false, -1, Now + 10), "Để sau 7 ngày");
            s.Account.HqLevel = 2;
            s.Account.CreatedAt = Now - 3600;
            Assert.IsFalse(AccountPresenter.ShowReminder(s, Now, start, false, -1, 0), "chưa đủ 24 giờ và Nhà chính < 3");
            s.Account.CreatedAt = Now - 86400;
            Assert.IsTrue(AccountPresenter.ShowReminder(s, Now, start, false, -1, 0));
            s.Account.LinkedProvider = "google";
            Assert.IsFalse(AccountPresenter.ShowReminder(s, Now, start, false, -1, 0), "đã liên kết");
        }

        [Test]
        public void Mask_email()
        {
            Assert.AreEqual("t•••@gmail.com", AccountPresenter.MaskEmail("thuthu@gmail.com"));
            Assert.AreEqual("", AccountPresenter.MaskEmail(null));
        }
    }
}
