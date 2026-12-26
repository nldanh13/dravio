using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class TutorialTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        static FakeReceipt Send(FakeServer server, IslandState s, TutorialStepVM vm, string id)
        {
            var r = server.Resolve(id, vm.Endpoint, vm.TargetId, vm.Payload);
            Assert.IsTrue(r.Accepted, vm.Def.Id + ": " + r.ErrorCode);
            FakeServer.Apply(s, r);
            return r;
        }

        [Test]
        public void Done_island_has_no_tutorial()
        {
            Assert.IsNull(TutorialPresenter.Current(FakeIsland.Create(Now), Now, 0, Lang.Vi, R));
        }

        [Test]
        public void Walks_ten_steps_with_server_flags()
        {
            long now = Now;
            var s = FakeIsland.CreateNew(now);
            var server = new FakeServer(s, R, () => now);

            var vm = TutorialPresenter.Current(s, now, 2, Lang.Vi, R);
            Assert.AreEqual("TUT_002", vm.Def.Id);
            Assert.IsFalse(vm.Scrim, "cảnh cập đảo không phủ");
            Assert.IsFalse(vm.AutoSend);
            Assert.IsTrue(TutorialPresenter.Current(s, now, 15, Lang.Vi, R).AutoSend, "15 giây thì tự xong");
            vm.Payload = "mode=skip";
            Send(server, s, vm, "t1");

            vm = TutorialPresenter.Current(s, now, 0, Lang.Vi, R);
            Assert.AreEqual(TutorialAnchor.Screen, vm.Anchor);
            Assert.AreEqual("leader_create", vm.AnchorId);
            FakeServer.Apply(s, server.Resolve("t2", LeaderCreatePresenter.Endpoint, null, "template=m&name=Bảo An"));
            Assert.IsTrue(s.Account.TutorialFlags.Contains("leader_created"));

            vm = TutorialPresenter.Current(s, now, 0, Lang.Vi, R);
            Assert.AreEqual("TUT_004", vm.Def.Id);
            Assert.AreEqual(TutorialAnchor.Cell, vm.Anchor);
            Assert.AreEqual((24, 36), (vm.CellX, vm.CellY));
            Assert.IsNull(vm.BubbleText, "bước tìm trứng không có chữ");
            Send(server, s, vm, "t3");
            Assert.AreEqual(1, s.StoredEggs);
            Assert.IsNull(s.TutorialBush);

            vm = TutorialPresenter.Current(s, now, 0, Lang.Vi, R);
            Assert.AreEqual("TUT_005", vm.Def.Id);
            Assert.AreEqual("B_NEST", vm.AnchorId);
            Send(server, s, vm, "t4");

            vm = TutorialPresenter.Current(s, now, 0, Lang.Vi, R);
            Assert.AreEqual("TUT_006", vm.Def.Id);
            Assert.AreEqual(7, vm.SecondsLeft);
            Assert.IsFalse(vm.Tappable);
            Assert.IsFalse(vm.AutoSend);
            Assert.AreEqual("NOT_READY", server.Resolve("t5x", vm.Endpoint, null, vm.Payload).ErrorCode);
            now += 7;
            vm = TutorialPresenter.Current(s, now, 0, Lang.Vi, R);
            Assert.IsTrue(vm.AutoSend);
            Send(server, s, vm, "t5");
            Assert.AreEqual(1, s.Dragons.Count);

            vm = TutorialPresenter.Current(s, now, 0, Lang.Vi, R);
            Assert.AreEqual("TUT_007", vm.Def.Id);
            Assert.AreEqual(s.Dragons[0].Id, vm.AnchorId);
            Assert.LessOrEqual(vm.BubbleText.Length, 60);
            Send(server, s, vm, "t6");

            vm = TutorialPresenter.Current(s, now, 0, Lang.Vi, R);
            Assert.AreEqual("TUT_008", vm.Def.Id);
            Assert.AreEqual((36, 30), (vm.CellX, vm.CellY));
            Send(server, s, vm, "t7");
            Assert.IsNotNull(s.Building(TutorialPresenter.FarmId));

            vm = TutorialPresenter.Current(s, now, 0, Lang.Vi, R);
            Assert.AreEqual("TUT_009", vm.Def.Id);
            Assert.AreEqual("UI_building_collect", vm.Endpoint);
            Send(server, s, vm, "t8");
            Assert.GreaterOrEqual(s.Balance("food"), TutorialPresenter.FeedFood);

            vm = TutorialPresenter.Current(s, now, 0, Lang.Vi, R);
            Assert.AreEqual("TUT_010", vm.Def.Id);
            long food = s.Balance("food");
            Send(server, s, vm, "t9");
            Assert.AreEqual(food - 50, s.Balance("food"));
            Assert.AreEqual(2, s.Dragons[0].Level);

            vm = TutorialPresenter.Current(s, now, 0, Lang.Vi, R);
            Assert.AreEqual("TUT_011", vm.Def.Id);
            Assert.AreEqual(10, vm.Def.Number);
            Send(server, s, vm, "t10");
            Assert.IsTrue(s.Account.TutorialDone);
            Assert.IsNull(TutorialPresenter.Current(s, now, 0, Lang.Vi, R));
        }

        [Test]
        public void Wrong_step_is_rejected()
        {
            var s = FakeIsland.CreateNew(Now);
            var server = new FakeServer(s, R, () => Now);
            Assert.AreEqual("NOT_READY", server.Resolve("a", "tutorial.find_egg", null, null).ErrorCode);
            FakeServer.Apply(s, server.Resolve("b", "intro.complete_or_skip", null, "mode=complete"));
            Assert.AreEqual("ALREADY_CLAIMED", server.Resolve("c", "intro.complete_or_skip", null, "mode=complete").ErrorCode);
        }

        [Test]
        public void Bubbles_fit_60_chars()
        {
            foreach (var d in TutorialPresenter.Steps)
                if (d.BubbleKey != null)
                    foreach (var lang in new[] { Lang.Vi, Lang.En })
                        Assert.LessOrEqual(Loc.Get(d.BubbleKey, lang).Length, 60, d.BubbleKey);
        }
    }
}
