using System;
using System.Linq;
using System.Text;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalIslandHarvestTests
    {
        const string Endpoint = "building.collect_all";

        static SliceSnapshot Read()
        {
            var s = BattleTestData.Snapshot();
            s.Buildings = new[] {
                new SliceSnapshot.BuildingRow { Id = "farm-a", DefinitionId = "BLD_004", Level = 1, BufferResource = "food", BufferAmount = 131 },
                new SliceSnapshot.BuildingRow { Id = "mill", DefinitionId = "BLD_005", Level = 1, BufferResource = "wood", BufferAmount = 20 },
                new SliceSnapshot.BuildingRow { Id = "farm-b", DefinitionId = "BLD_004", Level = 1, BufferResource = "food", BufferAmount = 200 }
            };
            return s;
        }

        static LocalTransportFrame Settled()
        {
            var s = Read();
            s.HqLevel = 10;
            string id = Guid.NewGuid().ToString("D");
            var rows = s.Buildings.Select(b => new RewardReceipt.Entry { Kind = "resource", Id = b.BufferResource,
                Amount = b.BufferAmount, BuildingId = b.Id }).ToArray();
            foreach (var b in s.Buildings) b.BufferAmount = 0;
            s.Wallet.Single(w => w.Id == "food").Amount = 810;
            s.Wallet.Single(w => w.Id == "wood").Amount = 100;
            return new LocalTransportFrame
            {
                SupportsCollectAll = true, HasSnapshot = true, Snapshot = s, CanStart = true,
                ActionReceipt = new LocalActionReceipt { Epoch = s.Epoch, ConfigVersion = s.ConfigVersion,
                    Uid = s.Uid, Endpoint = Endpoint, RequestId = id, Committed = true, Revision = s.Revision },
                Rewards = new RewardReceipt { RequestId = id, Endpoint = Endpoint, Revision = s.Revision, Entries = rows }
            };
        }

        [Test]
        public void Island_harvest_uses_the_pinned_action_and_a_fresh_post_tutorial_read()
        {
            var read = Read();
            var cmd = LocalP1Command.At(read, LocalP1Action.CollectAll);
            Assert.AreEqual("UI_island_harvest_all", cmd.ActionId);
            Assert.AreEqual(Endpoint, cmd.Endpoint);
            Assert.AreEqual(Endpoint, P1ActionRouter.Find(cmd.ActionId).Endpoint);
            Assert.IsTrue(P1ActionRouter.Find(cmd.ActionId).HasWireContract);
            Assert.AreEqual(LocalP1Block.None, cmd.Check(read, true));
            Assert.AreEqual(LocalP1Block.NotReady, cmd.Check(read, false));
            foreach (Action<LocalP1Command> inject in new Action<LocalP1Command>[] {
                x => x.TargetId = "farm-a", x => x.FoodQuantity = 1, x => x.Rotation = 90, x => x.X = 1,
                x => x.Y = 1, x => x.DefinitionId = "BLD_004", x => x.PeriodId = "lifetime" })
            {
                var forged = cmd.Copy();
                inject(forged);
                Assert.AreEqual(LocalP1Block.InvalidInput, forged.Check(read, true));
            }
            foreach (var b in read.Buildings) b.BufferAmount = 0;
            Assert.AreEqual(LocalP1Block.MissingTarget, cmd.Check(read, true));
            read.Revision++;
            Assert.AreEqual(LocalP1Block.StaleCheckpoint, cmd.Check(read, true));
            read.CompletedSteps = read.CompletedSteps.Take(10).ToArray();
            Assert.AreEqual(LocalP1Block.NeedTutorial, cmd.Check(read, true));
        }

        [Test]
        public void Capability_is_not_inferred_from_tutorial_or_protocol_and_does_not_survive_a_failed_read()
        {
            var frame = Settled();
            var state = new GameState();
            frame.SupportsCollectAll = false;
            Assert.IsTrue(state.Apply(frame));
            Assert.IsTrue(state.CanWrite);
            Assert.IsFalse(state.CanCollectAll);
            Assert.IsNull(state.LastAction);
            Assert.IsNull(state.TakeReward());
            frame.SupportsCollectAll = true;
            Assert.IsTrue(state.Apply(frame));
            Assert.IsTrue(state.CanCollectAll);
            state.BlockWrites("disconnected");
            Assert.IsFalse(state.CanCollectAll);
            Assert.IsTrue(state.Apply(frame));
            Assert.IsFalse(state.Apply(null));
            Assert.IsFalse(state.CanCollectAll);
        }

        [Test]
        public void One_receipt_preserves_the_sources_but_sums_matching_resources_for_display_only()
        {
            var frame = Settled();
            var state = new GameState();
            Assert.IsTrue(state.Apply(frame));
            Assert.IsTrue(state.Apply(frame));
            var receipt = state.TakeReward();
            Assert.IsNull(state.TakeReward());
            var cells = LocalRewardPresentation.DisplayEntries(receipt);
            CollectionAssert.AreEqual(new[] { "food", "wood" }, cells.Select(c => c.Id));
            CollectionAssert.AreEqual(new long[] { 331, 20 }, cells.Select(c => c.Amount));
            Assert.AreEqual("Đã thu từ 3 công trình", LocalRewardPresentation.Sources(receipt, Lang.Vi));
            Assert.AreEqual("Island harvest collected", LocalRewardPresentation.Title(Endpoint, Lang.En));
            CollectionAssert.AreEqual(new[] { "farm-a", "mill", "farm-b" }, receipt.Entries.Select(c => c.BuildingId));
            Assert.AreEqual(810, state.Snapshot.Wallet.Single(w => w.Id == "food").Amount);
            Assert.AreEqual(100, state.Snapshot.Wallet.Single(w => w.Id == "wood").Amount);
        }

        [Test]
        public void Invalid_bulk_grants_never_open_a_dialog_or_consume_a_future_verified_receipt()
        {
            foreach (Action<LocalTransportFrame> corrupt in new Action<LocalTransportFrame>[] {
                f => f.ActionReceipt = null, f => f.ActionReceipt.Uid = "foreign", f => f.ActionReceipt.Committed = false,
                f => f.ActionReceipt.RequestId = Guid.NewGuid().ToString("D"), f => f.ActionReceipt.Revision--,
                f => f.Rewards.Entries[0].Id = "stone", f => f.Rewards.Entries[0].Kind = "item",
                f => f.Rewards.Entries[0].BuildingId = "farm-b", f => f.Rewards.Entries[1].BuildingId = "foreign",
                f => f.Rewards.Entries[0].Amount = SessionBarrier.MaxWireInteger, f => f.Rewards.Entries[0].Amount = 0,
                f => f.Rewards.Entries[0] = null, f => f.Rewards.Entries = Array.Empty<RewardReceipt.Entry>() })
            {
                var frame = Settled();
                var original = frame.Rewards.Copy();
                var action = frame.ActionReceipt.Copy();
                var state = new GameState();
                corrupt(frame);
                Assert.IsTrue(state.Apply(frame));
                Assert.IsNull(state.TakeReward());
                frame.ActionReceipt = action;
                frame.Rewards = original;
                Assert.IsTrue(state.Apply(frame));
                Assert.IsNotNull(state.TakeReward());
            }
        }

        [Test]
        public void Unsupported_session_cannot_start_or_resend_a_saved_bulk_harvest()
        {
            var store = new BattleTestData.Store();
            const string uid = BattleTestData.Uid;
            byte[] payload = Encoding.UTF8.GetBytes("{}");
            var gate = new SessionBarrier(store, allowLocalP1: true, allowCollectAll: true);
            Assert.IsTrue(gate.AcceptRead(gate.InstallVerifiedBinding(uid, 1), 1, 73, true));
            Assert.IsTrue(gate.TryStart(Endpoint, payload));
            Assert.IsTrue(gate.TryDispatch(out var original));
            Assert.IsTrue(gate.TransportUnknown(original));
            foreach (var legacy in new[] { new SessionBarrier(store, allowLocalP1: true),
                new SessionBarrier(store, allowBattle: true), new SessionBarrier(store, allowCollectAll: true) })
            {
                legacy.InstallVerifiedBinding(uid, 2);
                Assert.IsTrue(legacy.StorageBlocked);
                Assert.IsFalse(legacy.TryDispatch(out _));
                Assert.AreEqual(original.Command.RequestId, store.Row.RequestId);
            }
            var resumed = new SessionBarrier(store, allowLocalP1: true, allowCollectAll: true);
            Assert.IsTrue(resumed.AcceptRead(resumed.InstallVerifiedBinding(uid, 3), 1, 80, true));
            Assert.IsTrue(resumed.TryDispatch(out var retry));
            Assert.AreEqual(original.Command.RequestId, retry.Command.RequestId);
            Assert.AreEqual(73, retry.Command.ExpectedRevision);
            Assert.IsTrue(resumed.AcceptTerminal(retry, retry.Command.RequestId, 74));
            Assert.IsTrue(resumed.AcceptRead(resumed.Stamp, 1, 80, true));
            Assert.IsNull(store.Row);
            var old = new SessionBarrier(store, allowLocalP1: true);
            Assert.IsTrue(old.AcceptRead(old.InstallVerifiedBinding(uid, 4), 1, 80, true));
            Assert.IsFalse(old.TryStart(Endpoint, payload));
        }
    }
}
