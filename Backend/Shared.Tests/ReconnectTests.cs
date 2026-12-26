using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    /// <summary>MOBILE_RECONNECT_V1 §4 và Backend/vs2/CLIENT_HANDOFF: cổng gửi lệnh, đồng bộ, gửi lại đúng request_id.</summary>
    public class ReconnectTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void One_unresolved_mutation_at_a_time()
        {
            var s = FakeIsland.Create(Now);
            Assert.IsNull(SystemPresenter.MutationBlock(s, "feed:DRG_A2"));
            s.Pending.Add("feed:DRG_A2");
            Assert.AreEqual("", SystemPresenter.MutationBlock(s, "feed:DRG_A2"), "cùng khóa: bỏ qua lặng lẽ");
            Assert.AreEqual("ui.toast.wait_previous", SystemPresenter.MutationBlock(s, "feed:DRG_A3"));
            s.Pending.Clear();
            s.Online = false;
            Assert.AreEqual("error.OFFLINE", SystemPresenter.MutationBlock(s, "feed:DRG_A2"), "không xếp hàng ngoại tuyến");
            s.Online = true;
            s.Syncing = true;
            Assert.AreEqual("ui.reason.syncing", SystemPresenter.MutationBlock(s, "feed:DRG_A2"));
            Assert.AreEqual("Đang chờ kết quả thao tác trước", Loc.Get("ui.toast.wait_previous", Lang.Vi));
        }

        [Test]
        public void Syncing_locks_write_buttons()
        {
            var s = FakeIsland.Create(Now);
            s.Syncing = true;
            var feed = DragonPresenter.Profile(s, s.Dragon("DRG_A2"), Now, Lang.Vi, R).Feed;
            Assert.IsFalse(feed.Enabled);
            Assert.AreEqual("Đang đồng bộ", feed.LabelText);
            Assert.AreEqual("Syncing", DragonPresenter.Profile(s, s.Dragon("DRG_A2"), Now, Lang.En, R).Feed.DisabledReasonText);
            s.Syncing = false;
            Assert.IsTrue(DragonPresenter.Profile(s, s.Dragon("DRG_A2"), Now, Lang.Vi, R).Feed.Enabled);
        }

        [Test]
        public void Retry_with_same_request_id_does_not_apply_twice()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            long food = s.Balance("food");
            var r1 = server.Resolve("req-1", "UI_dragon_profile_feed", "DRG_A2");
            FakeServer.Apply(s, r1);
            long after = s.Balance("food");
            Assert.Less(after, food);
            // Phản hồi bị mất: client gửi lại đúng request_id, máy chủ trả biên nhận cũ.
            var r2 = server.Resolve("req-1", "UI_dragon_profile_feed", "DRG_A2");
            Assert.AreSame(r1, r2);
        }

        [Test]
        public void Battle_busy_and_aborted_use_sync_modal()
        {
            Assert.IsTrue(SystemPresenter.IsSyncModal("BATTLE_BUSY"));
            Assert.IsTrue(SystemPresenter.IsSyncModal("BATTLE_ABORTED"));
            Assert.IsFalse(SystemPresenter.IsSyncModal("NOT_OWNED"));
            Assert.AreEqual("Đồng bộ lại", Loc.Get("error.BATTLE_ABORTED.cta", Lang.Vi));
            StringAssert.Contains("Không mất lượt", Loc.Get("error.BATTLE_ABORTED", Lang.Vi));
            Assert.AreEqual("Battle not completed", Loc.Get("ui.sync_error.title.BATTLE_ABORTED", Lang.En));
        }

        [Test]
        public void Pending_battle_is_not_terminal_and_blocks_another()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now) { BattlePendingPolls = 1 };
            string pay = PvePresenter.Payload("PVE_001", new[] { "DRG_A2", "DRG_A3" }, "nearest", R);
            long gold = s.Balance("gold");
            var p = server.Resolve("b1", PvePresenter.ResolveEndpoint, "PVE_001", pay);
            Assert.IsTrue(p.Pending);
            Assert.AreEqual(1000, p.RetryAfterMs);
            Assert.IsNull(p.Battle, "pending không có kết quả, thưởng hay nhật ký");
            FakeServer.Apply(s, p);
            Assert.AreEqual(gold, s.Balance("gold"));
            Assert.AreEqual("BATTLE_BUSY", server.Resolve("b2", PvePresenter.ResolveEndpoint, "PVE_001", pay).ErrorCode);

            var done = server.Resolve("b1", PvePresenter.ResolveEndpoint, "PVE_001", pay);
            Assert.IsFalse(done.Pending);
            Assert.IsTrue(done.Accepted, done.ErrorCode);
            Assert.IsNotNull(done.Battle);
            Assert.AreSame(done, server.Resolve("b1", PvePresenter.ResolveEndpoint, "PVE_001", pay), "kết quả cuối được giữ cho lần gửi lại");
        }

        [Test]
        public void Campaign_retries_with_jitter_until_30_seconds_not_three_attempts()
        {
            var policy = new CampaignReconnect();
            Assert.IsFalse(policy.CanRetry(100));
            policy.Failed(100, .5);
            Assert.IsFalse(policy.CanRetry(100.9));
            Assert.IsTrue(policy.CanRetry(101));
            policy.Failed(101, .5);
            Assert.IsFalse(policy.CanRetry(102.9));
            Assert.IsTrue(policy.CanRetry(103));
            policy.Failed(103, .5);
            Assert.IsTrue(policy.CanRetry(107));
            policy.Failed(107, .5);
            Assert.IsTrue(policy.CanRetry(115), "fourth retry still allowed");
            policy.Failed(115, .5);
            Assert.IsTrue(policy.CanRetry(123));
            policy.Failed(123, .5);
            Assert.IsTrue(policy.InGrace(129.99));
            Assert.IsFalse(policy.CanRetry(130));
            Assert.IsTrue(policy.Expired(130));
            policy.Reset();
            Assert.IsFalse(policy.Expired(999));
            policy.Failed(999, 0);
            Assert.That(CampaignReconnect.Delay(0, 0), Is.EqualTo(.85).Within(.0001));
            Assert.That(CampaignReconnect.Delay(0, 1), Is.EqualTo(1.15).Within(.0001));
            Assert.That(CampaignReconnect.Delay(99, 1), Is.EqualTo(8));
            Assert.IsFalse(policy.CanRetry(999.8));
            Assert.IsTrue(policy.CanRetry(1000));
        }

        [Test]
        public void Staging_backoff_is_exactly_two_four_eight_seconds()
        {
            var policy = new CampaignReconnect();
            policy.Failed(100, 0, stagingP1: true);
            Assert.IsFalse(policy.CanRetry(101.99));
            Assert.IsTrue(policy.CanRetry(102));
            policy.Failed(102, 1, stagingP1: true);
            Assert.IsFalse(policy.CanRetry(105.99));
            Assert.IsTrue(policy.CanRetry(106));
            policy.Failed(106, .5, stagingP1: true);
            Assert.IsFalse(policy.CanRetry(113.99));
            Assert.IsTrue(policy.CanRetry(114));
            policy.Failed(114, .5, stagingP1: true);
            Assert.IsTrue(policy.CanRetry(122));
        }

        [Test]
        public void Admission_refusals_never_offer_takeover_or_transient_retry()
        {
            Assert.IsTrue(CampaignReconnect.Transient("DISCONNECTED"));
            Assert.IsTrue(CampaignReconnect.Transient("SERVER_BUSY"));
            foreach (var code in new[] { "SESSION_IN_USE", "AUTH_REQUIRED", "SYNC_BLOCKED", "CLIENT_UPDATE_REQUIRED", "SAVE_INVALID" })
                Assert.IsFalse(CampaignReconnect.Transient(code), code);
            var kind = SystemPresenter.FromError("SESSION_IN_USE");
            Assert.AreEqual(SystemKind.SessionInUse, kind);
            var vm = SystemPresenter.View(kind.Value, 0, Lang.Vi, null, false);
            Assert.AreEqual("Tài khoản đang mở ở phiên khác", vm.TitleText);
            Assert.AreEqual(Loc.Get("ui.btn.retry", Lang.Vi), vm.Primary.LabelText);
            Assert.IsNull(vm.Primary.Endpoint);
            Assert.AreEqual("Thoát", vm.Secondary.LabelText, "nút phụ chỉ thoát game, không mời chiếm phiên");
            Assert.IsNull(vm.Secondary.Endpoint);
            StringAssert.Contains("will not take it over", SystemPresenter.View(kind.Value, 0, Lang.En, null, false).BodyText);
            Assert.AreEqual(SystemKind.AuthRequired, SystemPresenter.FromError("AUTH_REQUIRED"));
            Assert.AreEqual(SystemKind.SyncBlocked, SystemPresenter.FromError("SYNC_BLOCKED"));
        }

        [Test]
        public void Takeover_needs_explicit_confirm_and_previous_epoch()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            var vm = SystemPresenter.View(SystemKind.TakeoverRequired, 0, Lang.Vi, t => "", false);
            Assert.AreEqual("Tài khoản mở ở máy khác", vm.TitleText);
            Assert.AreEqual("Dùng máy này", vm.Primary.LabelText);
            Assert.AreEqual("Thoát", vm.Secondary.LabelText);
            var en = SystemPresenter.View(SystemKind.TakeoverRequired, 0, Lang.En, t => "", false);
            Assert.AreEqual("Account open elsewhere", en.TitleText);
            Assert.AreEqual("Use this device", en.Primary.LabelText);
            StringAssert.Contains("ends the session on the other device", en.BodyText);
            Assert.AreEqual("takeover_required", vm.ScreenId);
            var replaced = SystemPresenter.View(SystemKind.SessionReplaced, 0, Lang.Vi, t => "", false).Secondary;
            Assert.AreEqual("Thoát", replaced.LabelText);
            Assert.IsNull(replaced.Endpoint);

            Assert.AreEqual("SESSION_REPLACED", server.Resolve("t0", SystemPresenter.TakeoverEndpoint, null,
                SystemPresenter.TakeoverPayload(7)).ErrorCode, "epoch cũ sai");
            Assert.AreEqual("REQUEST_CONFLICT", server.Resolve("t1", SystemPresenter.TakeoverEndpoint, null,
                "expected_previous_epoch=1").ErrorCode, "thiếu confirm");
            var r = server.Resolve("t2", SystemPresenter.TakeoverEndpoint, null, SystemPresenter.TakeoverPayload(s.SessionEpoch));
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            FakeServer.Apply(s, r);
            Assert.AreEqual(2, s.SessionEpoch);
        }
    }
}
