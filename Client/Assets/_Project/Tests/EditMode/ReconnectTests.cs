using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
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
            Assert.IsNull(SystemPresenter.View(SystemKind.SessionReplaced, 0, Lang.Vi, t => "", false).Secondary);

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
