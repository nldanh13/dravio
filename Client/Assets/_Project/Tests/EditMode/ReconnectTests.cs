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
    }
}
