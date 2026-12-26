using System;
using System.Collections.Generic;
using System.Linq;
using WingsToLight.Core.Navigation;
using WingsToLight.Core.Network;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.Fixtures;
using NUnit.Framework;

namespace WingsToLight.Tests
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
        public void Welcome_requires_more_than_four_hours_and_actual_ready_job()
        {
            var s = BattleTestData.Snapshot();
            long now = s.AsOfMilliseconds / 1000;
            s.Jobs = new[] {
                new SliceSnapshot.JobRow { Id = "ready", State = "ready", HasEndAt = true, EndAtMilliseconds = (now - 10) * 1000 },
                new SliceSnapshot.JobRow { Id = "started", State = "started", HasEndAt = true, EndAtMilliseconds = (now - 5) * 1000 }
            };
            s.ActiveDragons[0].SatietyMilli = 24000;
            Assert.IsEmpty(SystemPresenter.SnapshotWelcome(s, 0, WingsToLight.Core.Text.Lang.En, 25));
            Assert.IsEmpty(SystemPresenter.SnapshotWelcome(s, now - 14400, WingsToLight.Core.Text.Lang.En, 25));
            var lines = SystemPresenter.SnapshotWelcome(s, now - 14401, WingsToLight.Core.Text.Lang.En, 25);
            CollectionAssert.AreEqual(new[] { "1 jobs finished", "1 dragons hungry" }, lines);
            s.ServerReady = false;
            Assert.IsEmpty(SystemPresenter.SnapshotWelcome(s, now - 14401, WingsToLight.Core.Text.Lang.En, 25));
        }

        [Test]
        public void Collection_popup_is_receipt_only_deduplicated_and_never_applies_wallet_delta()
        {
            var state = new GameState();
            var s = BattleTestData.Snapshot();
            var receipt = new RewardReceipt { RequestId = "30000000-0000-4000-8000-000000000001", Revision = s.Revision, Endpoint = "building.collect",
                Entries = new[] { new RewardReceipt.Entry { Kind = "resource", Id = "gold", Amount = 7 } } };
            var frame = new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = true, Rewards = receipt };
            Assert.IsTrue(state.Apply(frame));
            var view = state.TakeReward();
            Assert.AreEqual(7, view.Entries.Single().Amount);
            Assert.AreEqual(100, state.Snapshot.Wallet.Single(w => w.Id == "gold").Amount);
            Assert.IsTrue(state.Apply(frame));
            Assert.IsNull(state.TakeReward());
            receipt.RequestId = "30000000-0000-4000-8000-000000000002";
            receipt.Revision = s.Revision + 1;
            Assert.IsTrue(state.Apply(frame));
            Assert.IsNull(state.TakeReward(), "Future receipt requires a matching verified read");
        }
    }
}
