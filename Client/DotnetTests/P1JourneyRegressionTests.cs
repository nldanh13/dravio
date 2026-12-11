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
        public void Snapshot_focus_accepts_actual_instance_ids_and_rejects_missing_targets()
        {
            var s = BattleTestData.Snapshot();
            s.Buildings = new[] { new SliceSnapshot.BuildingRow { Id = "server&farm", DefinitionId = "BLD_004" } };
            s.Jobs = new[] { new SliceSnapshot.JobRow { Id = "job:1", TargetId = "server&farm", Kind = "build" } };
            foreach (var target in new[] { ("building", "server&farm"), ("job", "job:1"), ("dragon", BattleTestData.Dragon) })
                Assert.IsTrue(IslandPresenter.HasSnapshotFocus(s, DeepLink.Parse(DeepLink.IslandFocus(target.Item1, target.Item2))));
            Assert.IsFalse(IslandPresenter.HasSnapshotFocus(s, DeepLink.Parse("island?focus=building:BLD_004")));
            s.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            Assert.IsFalse(IslandPresenter.HasSnapshotFocus(s, DeepLink.Parse(DeepLink.IslandFocus("job", "job:1"))));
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
            Assert.IsEmpty(SystemPresenter.SnapshotWelcome(s, 0, Dravio.Core.Text.Lang.En, 25));
            Assert.IsEmpty(SystemPresenter.SnapshotWelcome(s, now - 14400, Dravio.Core.Text.Lang.En, 25));
            var lines = SystemPresenter.SnapshotWelcome(s, now - 14401, Dravio.Core.Text.Lang.En, 25);
            CollectionAssert.AreEqual(new[] { "1 jobs finished", "1 dragons hungry" }, lines);
            s.ServerReady = false;
            Assert.IsEmpty(SystemPresenter.SnapshotWelcome(s, now - 14401, Dravio.Core.Text.Lang.En, 25));
        }

        [Test]
        public void Foreground_last_seen_uses_server_clock_and_reanchors_after_pause()
        {
            double realtime = 5;
            var clock = new Dravio.Core.ServerSyncedClock(() => realtime, 100000);
            realtime += 14400;
            long lastSeen = clock.NowSeconds;
            Assert.AreEqual(114400, lastSeen, "Active play is not absence");
            realtime += 14401; // background: caller retains lastSeen, then uses a fresh read
            clock.Sync(lastSeen + 14401);
            Assert.AreEqual(14401, clock.NowSeconds - lastSeen);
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
        public void Ready_island_never_hides_boot_receipt_focus_or_session_challenge()
        {
            // The merged 3D view and the receipt/navigation flow share one
            // owner. A constructed scene must not make an early draw return
            // skip the boot or the reward from the just-finished collection.
            Assert.AreEqual(AuthoritativeSurface.Boot,
                AuthoritativeSurfacePolicy.Select(false, false, true, true, false, true));
            Assert.AreEqual(AuthoritativeSurface.Modal,
                AuthoritativeSurfacePolicy.Select(true, false, true, true, false, true));
            Assert.AreEqual(AuthoritativeSurface.Focus,
                AuthoritativeSurfacePolicy.Select(true, false, false, true, false, true));
            Assert.AreEqual(AuthoritativeSurface.Island,
                AuthoritativeSurfacePolicy.Select(true, false, false, false, false, true));
            Assert.AreEqual(AuthoritativeSurface.Diagnostics,
                AuthoritativeSurfacePolicy.Select(true, false, false, false, true, true));
            Assert.AreEqual(AuthoritativeSurface.SessionChallenge,
                AuthoritativeSurfacePolicy.Select(true, true, true, true, false, true));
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
