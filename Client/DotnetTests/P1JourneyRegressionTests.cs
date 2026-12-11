using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Navigation;
using Dravio.Core.Network;
using Dravio.Domain.Presenters;
using Dravio.Domain.Fixtures;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class P1JourneyRegressionTests
    {
        [TestCase("building", "server&farm?=1")]
        [TestCase("job", "server:job 1")]
        [TestCase("dragon", "rồng/1")]
        public void Island_focus_roundtrips_opaque_ids(string kind, string id)
        {
            var link = DeepLink.Parse(DeepLink.IslandFocus(kind, id));
            Assert.IsTrue(link.TryIslandFocus(out var actualKind, out var actualId));
            Assert.AreEqual(kind, actualKind);
            Assert.AreEqual(id, actualId);
            Assert.AreEqual(id, DeepLink.Parse(DeepLink.Destination("building", id)).Arg("id"));
        }

        [TestCase("island")]
        [TestCase("island?focus=building:")]
        [TestCase("island?focus=job")]
        [TestCase("island?focus=unknown:one")]
        [TestCase("island?focus=dragon:%20")]
        [TestCase("quest?focus=building:one")]
        public void Invalid_focus_does_not_create_target(string value)
        {
            Assert.IsFalse(DeepLink.Parse(value).TryIslandFocus(out _, out _));
        }

        [Test]
        public void Back_closes_dialogs_then_screens_then_panel_and_exit()
        {
            var stack = new ScreenStack();
            stack.Open(DeepLink.Parse("dragon_list"));
            stack.Open(DeepLink.Parse("dragon_profile?id=A"));
            stack.Open(DeepLink.Parse("skills?id=A"));
            var dialogs = new DialogQueue<string>();
            dialogs.Enqueue("welcome_back");
            dialogs.Enqueue("reward_popup");
            Assert.AreEqual(BackTarget.Blocked, BackPolicy.Decide(true, true, true, stack.Count, true));
            Assert.AreEqual(BackTarget.Blocked, BackPolicy.Decide(false, true, false, stack.Count, true));
            foreach (var expected in new[] { "welcome_back", "reward_popup" })
            {
                Assert.AreEqual(BackTarget.Dialog, BackPolicy.Decide(false, dialogs.Current != null, true, stack.Count, true));
                Assert.AreEqual(expected, dialogs.Current);
                dialogs.CloseCurrent();
            }
            Assert.AreEqual(BackTarget.Screen, BackPolicy.Decide(false, false, true, stack.Count, true));
            Assert.AreEqual("skills", stack.Pop().ScreenId);
            Assert.AreEqual(BackTarget.Screen, BackPolicy.Decide(false, false, true, stack.Count, true));
            Assert.AreEqual("dragon_list", stack.Pop().ScreenId);
            Assert.AreEqual(BackTarget.Panel, BackPolicy.Decide(false, false, true, 0, true));
            Assert.AreEqual(BackTarget.ExitConfirm, BackPolicy.Decide(false, false, true, 0, false));
        }

        [Test]
        public void Boot_never_advances_on_timer_or_retry()
        {
            var boot = new AuthoritativeBootProgress();
            boot.Begin(0);
            Assert.IsFalse(boot.ShowRetry(10, false));
            Assert.IsTrue(boot.ShowRetry(10.01, false));
            Assert.AreEqual(BootStep.Version, boot.Step);
            boot.Presented();
            Assert.AreEqual(BootStep.Version, boot.Step);
            boot.Begin(11);
            Assert.IsFalse(boot.ShowRetry(12, false));
            boot.CheckpointReady();
            Assert.AreEqual(BootStep.Island, boot.Step);
            boot.Begin(13);
            Assert.AreEqual(BootStep.Island, boot.Step);
            boot.Presented();
            Assert.AreEqual(BootStep.Done, boot.Step);
            Assert.IsFalse(boot.ShowRetry(100, true));
        }

        [Test]
        public void Collection_popup_is_receipt_only_deduplicated_and_never_applies_wallet_delta()
        {
            var state = new GameState();
            var s = BattleTestData.Snapshot();
            var receipt = new CollectionReceipt { RequestId = "30000000-0000-4000-8000-000000000001", Revision = s.Revision,
                Entries = new[] { new CollectionReceipt.Entry { ResourceId = "gold", Amount = 7 } } };
            var frame = new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = true, Collection = receipt };
            Assert.IsTrue(state.Apply(frame));
            var view = state.TakeCollection();
            Assert.AreEqual(7, view.Entries.Single().Amount);
            Assert.AreEqual(100, state.Snapshot.Wallet.Single(w => w.Id == "gold").Amount);
            Assert.IsTrue(state.Apply(frame));
            Assert.IsNull(state.TakeCollection());
            receipt.RequestId = "30000000-0000-4000-8000-000000000002";
            receipt.Revision = s.Revision + 1;
            Assert.IsTrue(state.Apply(frame));
            Assert.IsNull(state.TakeCollection(), "Future receipt requires a matching verified read");
        }
    }
}
