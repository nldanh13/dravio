using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    /// <summary>dragon.roster_move: Khu bảo tồn và đổi chỗ (D05-Dragon-Roster-Preservation, S30 §9).</summary>
    public class RosterTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        static WingsToLight.Domain.Fixtures.FakeReceipt Send(FakeServer server, IslandState s, string rid, WingsToLight.Domain.ViewModels.ActionVM a)
        {
            var r = server.Resolve(rid, a.Endpoint, a.TargetId, a.Payload);
            if (r.Accepted) FakeServer.Apply(s, r);
            return r;
        }

        [Test]
        public void List_tabs_show_owned_active_and_preserved()
        {
            var s = FakeIsland.Create(Now);
            var vm = DragonPresenter.List(s, Now, Lang.Vi, R);
            Assert.AreEqual("active", vm.Filter);
            Assert.AreEqual("Tất cả · 7/24", vm.Tabs[0].Label);
            Assert.AreEqual("Hoạt động · 6/8", vm.Tabs[1].Label);
            Assert.AreEqual("Bảo tồn · 1", vm.Tabs[2].Label);
            Assert.AreEqual(6, vm.Cards.Count);

            var p = DragonPresenter.List(s, Now, Lang.Vi, R, "preserved");
            Assert.AreEqual(1, p.Cards.Count);
            Assert.AreEqual("Bảo tồn", p.Cards[0].PreservedText);
            Assert.IsNull(p.Cards[0].TaskText);
            Assert.IsNull(p.FeedAll, "khu bảo tồn không có cho ăn");
            Assert.AreEqual(7, DragonPresenter.List(s, Now, Lang.En, R, "all").Cards.Count);
            Assert.AreEqual("Sanctuary · 1", DragonPresenter.List(s, Now, Lang.En, R).Tabs[2].Label);
        }

        [Test]
        public void List_search_matches_species_and_element_without_marks()
        {
            var s = FakeIsland.Create(Now);
            var fire = DragonPresenter.List(s, Now, Lang.Vi, R, "active", "rong lua");
            Assert.IsTrue(fire.Searching);
            Assert.AreEqual(new[] { "DRG_A2" }, fire.Cards.Select(c => c.DragonId).ToArray());
            Assert.AreEqual("DRG_A4", DragonPresenter.List(s, Now, Lang.Vi, R, "active", "thunder").Cards.Single().DragonId, "tên tiếng Anh");
            Assert.AreEqual("DRG_A5", DragonPresenter.List(s, Now, Lang.Vi, R, "active", "bang").Cards.Single().DragonId, "nguyên tố/loài không dấu");
            var none = DragonPresenter.List(s, Now, Lang.Vi, R, "active", "zzz");
            Assert.AreEqual(0, none.Cards.Count);
            Assert.AreEqual("Không có rồng nào khớp “zzz”", none.EmptyText);
            Assert.AreEqual(6, DragonPresenter.List(s, Now, Lang.Vi, R, "active", "  ").Cards.Count, "chỉ khoảng trắng: không lọc");
        }

        [Test]
        public void Idle_dragon_moves_to_sanctuary_with_cooldown()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            var a2 = s.Dragon("DRG_A2");
            int satiety = a2.Satiety;
            var vm = DragonPresenter.Profile(s, a2, Now, Lang.Vi, R);
            Assert.AreEqual("Chuyển vào Khu bảo tồn", vm.RosterMove.LabelText);
            Assert.IsTrue(vm.RosterMove.Enabled);
            var r = Send(server, s, "m1", vm.RosterMove);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            Assert.IsNull(s.Dragon("DRG_A2"));
            Assert.IsTrue(s.IsPreserved("DRG_A2"));
            Assert.AreEqual(5, s.Dragons.Count);
            Assert.AreEqual(7, s.OwnedCount, "sở hữu không đổi");
            Assert.AreEqual(satiety, s.AnyDragon("DRG_A2").Satiety, "không hồi no khi chuyển");

            var pv = DragonPresenter.Profile(s, s.AnyDragon("DRG_A2"), Now + 10, Lang.Vi, R);
            Assert.IsTrue(pv.Preserved);
            Assert.IsNull(pv.Feed, "hồ sơ bảo tồn chỉ đọc");
            Assert.IsNull(pv.TaskText);
            Assert.AreEqual("Đưa ra đảo", pv.RosterMove.LabelText);
            Assert.IsFalse(pv.RosterMove.Enabled);
            StringAssert.StartsWith("Chờ ", pv.RosterMove.DisabledReasonText);
            Assert.IsFalse(pv.NeedsSwap);
            Assert.AreEqual("ROSTER_MOVE_COOLDOWN", server.Resolve("m2", pv.RosterMove.Endpoint, "DRG_A2", pv.RosterMove.Payload).ErrorCode);

            var later = new FakeServer(s, R, () => Now + 301);
            var back = DragonPresenter.Profile(s, s.AnyDragon("DRG_A2"), Now + 301, Lang.Vi, R).RosterMove;
            Assert.IsTrue(back.Enabled);
            Assert.IsTrue(Send(later, s, "m3", back).Accepted);
            Assert.IsNotNull(s.Dragon("DRG_A2"));
            Assert.AreEqual(6, s.Dragons.Count);
        }

        [Test]
        public void Busy_representative_and_last_dragon_cannot_be_stored()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            var busy = DragonPresenter.Profile(s, s.Dragon("DRG_A1"), Now, Lang.Vi, R).RosterMove;
            Assert.IsFalse(busy.Enabled);
            Assert.AreEqual("Rồng đang bận việc", busy.DisabledReasonText);
            Assert.AreEqual("DRAGON_BUSY", server.Resolve("b1", busy.Endpoint, "DRG_A1", busy.Payload).ErrorCode);

            var rep = DragonPresenter.Profile(s, s.Dragon("DRG_A4"), Now, Lang.Vi, R).RosterMove;
            Assert.AreEqual("Rồng đại diện luôn ở trên đảo", rep.DisabledReasonText);
            Assert.AreEqual("ROSTER_MOVE_BLOCKED", server.Resolve("b2", rep.Endpoint, "DRG_A4", rep.Payload).ErrorCode);

            s.Account.RepresentativeDragonId = null;
            s.Dragons.RemoveAll(d => d.Id != "DRG_A2");
            var last = DragonPresenter.Profile(s, s.Dragon("DRG_A2"), Now, Lang.Vi, R).RosterMove;
            Assert.IsFalse(last.Enabled);
            Assert.AreEqual("ROSTER_MOVE_BLOCKED", server.Resolve("b3", last.Endpoint, "DRG_A2", last.Payload).ErrorCode);

            Assert.AreEqual("NOT_OWNED", server.Resolve("b4", DragonPresenter.RosterMoveEndpoint, "DRG_X",
                "dragon_id=DRG_X&destination=preserved").ErrorCode);
            Assert.AreEqual("VERSION_MISMATCH", server.Resolve("b5", DragonPresenter.RosterMoveEndpoint, "DRG_A2",
                "dragon_id=DRG_A2&destination=preserved&expected_revision=999").ErrorCode);
        }

        [Test]
        public void Full_roster_swaps_atomically()
        {
            var s = FakeIsland.Create(Now);
            s.ActiveCap = 6;
            var server = new FakeServer(s, R, () => Now);
            var pv = DragonPresenter.Profile(s, s.AnyDragon("DRG_P1"), Now, Lang.Vi, R);
            Assert.IsTrue(pv.RosterMove.Enabled);
            Assert.IsTrue(pv.NeedsSwap);
            Assert.AreEqual("ACTIVE_ROSTER_FULL", server.Resolve("s1", pv.RosterMove.Endpoint, "DRG_P1", pv.RosterMove.Payload).ErrorCode);

            var picker = DragonPresenter.SwapPicker(s, "DRG_P1", Now, Lang.Vi, R);
            Assert.AreEqual(6, picker.Options.Count);
            var a1 = picker.Options.Find(o => o.Card.DragonId == "DRG_A1").Pick;
            var a4 = picker.Options.Find(o => o.Card.DragonId == "DRG_A4").Pick;
            Assert.IsFalse(a1.Enabled, "rồng đang làm việc");
            Assert.IsFalse(a4.Enabled, "rồng đại diện");
            Assert.AreEqual("DRAGON_BUSY", server.Resolve("s2", a1.Endpoint, "DRG_P1", a1.Payload).ErrorCode);

            var a2 = picker.Options.Find(o => o.Card.DragonId == "DRG_A2").Pick;
            Assert.AreEqual("Đổi chỗ", a2.LabelText);
            var r = Send(server, s, "s3", a2);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            Assert.IsNotNull(s.Dragon("DRG_P1"));
            Assert.IsTrue(s.IsPreserved("DRG_A2"));
            Assert.AreEqual(6, s.Dragons.Count);
            Assert.AreEqual(1, s.PreservedCount);
            Assert.AreEqual(Now, s.AnyDragon("DRG_A2").LastRosterMoveAt);
            Assert.AreSame(r, server.Resolve("s3", a2.Endpoint, "DRG_P1", a2.Payload), "gửi lại cùng request_id không chuyển lần hai");
        }

        [Test]
        public void Feed_all_skips_preserved()
        {
            var s = FakeIsland.Create(Now);
            var p = s.AnyDragon("DRG_P1");
            p.Satiety = 5;
            var server = new FakeServer(s, R, () => Now);
            var r = server.Resolve("f1", "UI_island_feed_all", null);
            FakeServer.Apply(s, r);
            Assert.AreEqual(5, p.Satiety);
            Assert.IsFalse(r.SatietyAfter.ContainsKey("DRG_P1"));
        }
    }
}
