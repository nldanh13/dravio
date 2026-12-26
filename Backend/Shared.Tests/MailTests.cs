using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class MailTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Reward_tab_rows_show_unread_expiry_waiting_and_claimed_last()
        {
            var s = FakeIsland.Create(Now);
            var vm = MailPresenter.Screen(s, "reward", null, Now, Lang.Vi, R);
            CollectionAssert.AreEqual(new[] { "MAIL_1", "MAIL_2", "MAIL_3", "MAIL_5" }, vm.Rows.Select(r => r.MailId).ToArray());
            Assert.IsTrue(vm.Rows[0].Unread);
            Assert.AreEqual("Còn 7 ngày", vm.Rows[0].ExpiresText);
            Assert.IsFalse(vm.Rows[0].ExpiresSoon);
            Assert.AreEqual("Còn 2 ngày", vm.Rows[1].ExpiresText);
            Assert.IsTrue(vm.Rows[1].ExpiresSoon, "≤ 3 ngày thì cảnh báo");
            Assert.AreEqual(MailRowState.Waiting, vm.Rows[2].State);
            Assert.AreEqual("Chờ chỗ trống", vm.Rows[2].WaitingText);
            Assert.IsNull(vm.Rows[2].ExpiresText, "thư chờ chỗ không hết hạn");
            Assert.AreEqual(MailRowState.Claimed, vm.Rows[3].State);
            Assert.AreEqual("MAIL_1", vm.Detail.MailId, "mặc định mở thư đầu");
            Assert.AreEqual("entitlement_ids=MAIL_1,MAIL_2", vm.ClaimAll.Payload, "chỉ thư an toàn");
            Assert.AreEqual(3, MailPresenter.UnclaimedCount(s, Now));
            Assert.AreEqual(1, vm.Tabs.Single(t => t.Id == "notice").Count);
        }

        [Test]
        public void Waiting_mail_claim_is_locked_with_reason_and_nest_link()
        {
            var s = FakeIsland.Create(Now);
            var vm = MailPresenter.Screen(s, "reward", "MAIL_3", Now, Lang.Vi, R);
            Assert.IsFalse(vm.Detail.Claim.Enabled);
            Assert.AreEqual("Kho trứng đầy", vm.Detail.Claim.DisabledReasonText);
            Assert.AreEqual("building?id=B_NEST", vm.Detail.GoFree.Target);
        }

        [Test]
        public void Claim_all_takes_safe_mail_only_and_never_twice()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            long gold = s.Balance("gold"), diamond = s.Balance("diamond");
            var vm = MailPresenter.Screen(s, "reward", null, Now, Lang.Vi, R);
            var r = server.Resolve("all", MailPresenter.ClaimAllEndpoint, null, vm.ClaimAll.Payload);
            Assert.IsTrue(r.Accepted);
            FakeServer.Apply(s, r);
            CollectionAssert.AreEquivalent(new[] { "MAIL_1", "MAIL_2" }, r.MailClaimed);
            Assert.AreEqual(gold + 60, s.Balance("gold"));
            Assert.AreEqual(diamond + 50, s.Balance("diamond"));
            Assert.AreEqual(2, s.Inventory["ITM_003"] - 2, "fixture có 2, thêm 2");
            Assert.IsNull(s.MailById("MAIL_3").ClaimedAt, "thư chờ chỗ không bị nhận");
            Assert.AreEqual("ALREADY_CLAIMED", server.Resolve("again", MailPresenter.ClaimEndpoint, "MAIL_1").ErrorCode);
            Assert.AreEqual("FEATURE_LOCKED", server.Resolve("wait", MailPresenter.ClaimEndpoint, "MAIL_3").ErrorCode);
            Assert.AreEqual(1, MailPresenter.UnclaimedCount(s, Now));
            Assert.IsNull(MailPresenter.Screen(s, "reward", null, Now, Lang.Vi, R).ClaimAll, "hết thư an toàn thì ẩn");
        }
    }
}
