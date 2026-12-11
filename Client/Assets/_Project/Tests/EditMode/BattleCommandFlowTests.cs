using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Dravio.Core.Network;
using NUnit.Framework;

namespace Dravio.Tests
{
    // Synthetic read model for logic tests only, not evidence of a live account.
    internal static class BattleTestData
    {
        internal const string Uid = "00000000-0000-4000-8000-000000000031";
        internal const string Dragon = "server-dragon";
        internal static SliceSnapshot Snapshot(long revision = 10, long epoch = 1, bool ready = true, long gold = 100)
        {
            return new SliceSnapshot
            {
                Uid = Uid, Epoch = epoch, ConfigVersion = 1, Revision = revision, AsOfMilliseconds = 1800000000000L + revision,
                ServerReady = ready, HqLevel = 4,
                CompletedSteps = Enumerable.Range(1, 11).Select(i => "TUT_" + i.ToString("D3")).ToArray(),
                Wallet = new[] { "gold", "food", "wood", "stone", "crystal", "diamond" }
                    .Select(id => new SliceSnapshot.WalletRow { Id = id, Amount = id == "gold" ? gold : 0 }).ToArray(),
                Buildings = Array.Empty<SliceSnapshot.BuildingRow>(),
                ActiveDragons = new[] { new SliceSnapshot.DragonRow { Id = Dragon, Age = "adult", Activity = "idle", HealthMilli = 40000,
                    EquippedSkillIds = new[] { "SKL_001" } } },
                OwnedCount = 1, Eggs = Array.Empty<SliceSnapshot.EggRow>(), Jobs = Array.Empty<SliceSnapshot.JobRow>(),
                Quests = Array.Empty<SliceSnapshot.QuestRow>(), TutorialState = new SliceSnapshot.TutorialRow()
            };
        }

        internal static BattleSelection Selection(string stage = "PVE_001") => new BattleSelection
        {
            StageId = stage, Team = new[] { new BattleSelection.Member { DragonId = Dragon, Position = 0,
                TargetPriority = "nearest", SkillOrder = new[] { "SKL_001" } } }
        };

        internal sealed class Store : IPendingCommandStore
        {
            internal PendingCommand Row;
            public PendingCommand Load(string uid) => Row;
            public void Save(PendingCommand command) { if (Row != null) throw new InvalidOperationException(); Row = command; }
            public void Delete(string uid, string requestId)
            {
                if (Row == null || Row.Uid != uid || Row.RequestId != requestId) throw new InvalidOperationException();
                Row = null;
            }
        }

        internal sealed class Validator : IPendingPayloadValidator
        {
            public void Validate(string endpoint, byte[] exactPayload)
            {
                Assert.AreEqual("battle.resolve", endpoint);
                Assert.IsNotEmpty(exactPayload);
            }
        }

        internal static void Ready(SessionBarrier gate, long rev = 10, bool ready = true) =>
            Assert.IsTrue(gate.AcceptRead(gate.Stamp, 1, rev, ready));
    }

    public sealed class BattleCommandFlowTests
    {
        [Test]
        public void Tutorial_default_never_admits_or_recovers_battle()
        {
            var store = new BattleTestData.Store();
            var gate = new SessionBarrier(store);
            gate.InstallVerifiedBinding(BattleTestData.Uid, 1);
            BattleTestData.Ready(gate);
            Assert.IsFalse(gate.TryStart("battle.resolve", BattleTestData.Selection().BuildPayload(BattleTestData.Snapshot())));
            var approved = new SessionBarrier(store, allowBattle: true);
            approved.InstallVerifiedBinding(BattleTestData.Uid, 1);
            BattleTestData.Ready(approved);
            Assert.IsTrue(approved.TryStart("battle.resolve", BattleTestData.Selection().BuildPayload(BattleTestData.Snapshot())));
            gate.InstallVerifiedBinding(BattleTestData.Uid, 2);
            BattleTestData.Ready(gate);
            Assert.IsTrue(gate.StorageBlocked);
            Assert.IsFalse(gate.CanStart);
            Assert.IsFalse(gate.TryDispatch(out _));
            Assert.IsNotNull(store.Row);
        }

        [TestCase("PVE_005")]
        [TestCase("PVP_001")]
        [TestCase("")]
        public void Outside_slice_stage_is_rejected(string stage)
        {
            Assert.Throws<InvalidOperationException>(() => BattleTestData.Selection(stage).BuildPayload(BattleTestData.Snapshot()));
        }

        [Test]
        public void Roster_and_tactics_must_match_authoritative_snapshot()
        {
            var s = BattleTestData.Snapshot();
            var pick = BattleTestData.Selection();
            var body = Encoding.UTF8.GetString(pick.BuildPayload(s));
            Assert.IsTrue(body.Contains("\"lineup\":[{\"dragon_id\":\"server-dragon\",\"position\":0}]"));
            Assert.IsFalse(body.Contains("grant"));
            s.ActiveDragons[0].Age = "baby";
            Assert.Throws<InvalidOperationException>(() => pick.BuildPayload(s));
            s.ActiveDragons[0].Age = "juvenile"; s.ActiveDragons[0].HealthMilli = 39999;
            Assert.Throws<InvalidOperationException>(() => pick.BuildPayload(s));
            s.ActiveDragons[0].HealthMilli = 40000;
            pick.Team[0].SkillOrder = new[] { "not-equipped" };
            Assert.Throws<InvalidOperationException>(() => pick.BuildPayload(s));
            pick.Team[0].SkillOrder = Array.Empty<string>();
            pick.Team = new[] { pick.Team[0], pick.Team[0] };
            Assert.Throws<InvalidOperationException>(() => pick.BuildPayload(s));
        }

        [Test]
        public void Pending_busy_and_aborted_wait_for_ready_and_preserve_identity()
        {
            var store = new BattleTestData.Store();
            var gate = new SessionBarrier(store, allowBattle: true);
            long now = 100;
            var flow = new BattleCommandFlow(gate, new BattleTestData.Validator(), () => now);
            gate.InstallVerifiedBinding(BattleTestData.Uid, 1);
            BattleTestData.Ready(gate);
            Assert.IsTrue(flow.TryStart(BattleTestData.Selection(), BattleTestData.Snapshot()));
            Assert.IsTrue(flow.TryDispatch(out var first));
            var id = first.Command.RequestId;
            Assert.IsTrue(flow.Accept(first, new VerifiedBattleReply { RequestId = id, Status = "pending", BattleId = "battle-1", RetryAfterMs = 500 }));
            Assert.AreEqual(BattlePhase.Waiting, flow.Phase);
            Assert.IsFalse(flow.CanStart);
            Assert.IsFalse(flow.TryDispatch(out _));
            BattleTestData.Ready(gate);
            now = 599;
            Assert.IsFalse(flow.TryDispatch(out _));
            now = 600;
            Assert.IsTrue(flow.TryDispatch(out var second));
            Assert.AreEqual(id, second.Command.RequestId);
            Assert.AreEqual(first.Command.CopyPayload(), second.Command.CopyPayload());
            Assert.IsFalse(flow.Accept(first, new VerifiedBattleReply { RequestId = id, Status = "committed", DurableTerminal = true, BattleId = "battle-1", Outcome = "win", Revision = 11 }));
            Assert.IsTrue(flow.Accept(second, new VerifiedBattleReply { RequestId = id, Status = "rejected", ErrorCode = "BATTLE_BUSY", Revision = 10 }));
            Assert.AreEqual(BattlePhase.Busy, flow.Phase);
            Assert.IsNotNull(store.Row);
            now = 1600; BattleTestData.Ready(gate);
            Assert.IsTrue(flow.TryDispatch(out var third));
            Assert.AreEqual(id, third.Command.RequestId);
            Assert.IsTrue(flow.Accept(third, new VerifiedBattleReply { RequestId = id, Status = "rejected", ErrorCode = "BATTLE_ABORTED", DurableTerminal = true, Revision = 12 }));
            Assert.AreEqual(BattlePhase.Aborted, flow.Phase);
            Assert.IsNull(flow.Outcome);
            Assert.IsFalse(flow.CanStart);
            Assert.IsNotNull(store.Row);
            BattleTestData.Ready(gate, 12, false);
            Assert.IsNotNull(store.Row);
            BattleTestData.Ready(gate, 12, true);
            Assert.IsNull(store.Row);
            Assert.IsTrue(flow.CanStart);
        }

        [Test]
        public void Restart_recovers_only_original_pending_and_ignores_retired_ticket()
        {
            var store = new BattleTestData.Store();
            var gate = new SessionBarrier(store, allowBattle: true);
            var flow = new BattleCommandFlow(gate, new BattleTestData.Validator(), () => 100);
            gate.InstallVerifiedBinding(BattleTestData.Uid, 1);
            BattleTestData.Ready(gate);
            Assert.IsTrue(flow.TryStart(BattleTestData.Selection(), BattleTestData.Snapshot()));
            Assert.IsTrue(flow.TryDispatch(out var first));
            Assert.IsTrue(flow.Unknown(first));

            var nextGate = new SessionBarrier(store, allowBattle: true);
            var next = new BattleCommandFlow(nextGate, new BattleTestData.Validator(), () => 10);
            nextGate.InstallVerifiedBinding(BattleTestData.Uid, 2);
            Assert.IsFalse(next.TryDispatch(out _));
            Assert.IsFalse(nextGate.AcceptRead(nextGate.Stamp, 1, 9, true));
            BattleTestData.Ready(nextGate);
            next.ObserveRead();
            Assert.AreEqual(BattlePhase.Recovering, next.Phase);
            Assert.IsNull(next.BattleId);
            Assert.IsTrue(next.TryDispatch(out var retry));
            Assert.AreEqual(first.Command.RequestId, retry.Command.RequestId);
            Assert.AreEqual(first.Command.ConfigVersion, retry.Command.ConfigVersion);
            Assert.AreEqual(first.Command.ExpectedRevision, retry.Command.ExpectedRevision);
            Assert.AreEqual(first.Command.CopyPayload(), retry.Command.CopyPayload());
            Assert.AreEqual(2, retry.Binding.Epoch);
            var receipt = new VerifiedBattleReply { RequestId = retry.Command.RequestId, Status = "committed",
                BattleId = "battle-1", Outcome = "loss", DurableTerminal = true, Revision = 11 };
            Assert.IsFalse(next.Accept(first, receipt));
            Assert.IsTrue(next.Accept(retry, receipt));
            Assert.IsNotNull(store.Row);
            BattleTestData.Ready(nextGate, 10);
            Assert.IsNotNull(store.Row);
            BattleTestData.Ready(nextGate, 11);
            Assert.IsNull(store.Row);
            Assert.IsTrue(next.CanStart);
        }

        [Test]
        public void Changed_battle_id_or_conflict_never_clears_pending()
        {
            var store = new BattleTestData.Store();
            var gate = new SessionBarrier(store, allowBattle: true);
            long now = 0;
            var flow = new BattleCommandFlow(gate, new BattleTestData.Validator(), () => now);
            gate.InstallVerifiedBinding(BattleTestData.Uid, 1); BattleTestData.Ready(gate);
            Assert.IsTrue(flow.TryStart(BattleTestData.Selection(), BattleTestData.Snapshot()));
            Assert.IsTrue(flow.TryDispatch(out var ticket));
            var id = ticket.Command.RequestId;
            Assert.IsTrue(flow.Accept(ticket, new VerifiedBattleReply { RequestId = id, Status = "pending", BattleId = "old", RetryAfterMs = 1 }));
            now = 2; BattleTestData.Ready(gate);
            Assert.IsTrue(flow.TryDispatch(out var retry));
            Assert.IsFalse(flow.Accept(retry, new VerifiedBattleReply { RequestId = id, Status = "committed", BattleId = "new", Outcome = "win", DurableTerminal = true, Revision = 11 }));
            Assert.IsNotNull(store.Row);
            BattleTestData.Ready(gate);
            Assert.IsTrue(flow.TryDispatch(out var again));
            Assert.IsFalse(flow.Accept(again, new VerifiedBattleReply { RequestId = id, Status = "rejected", ErrorCode = "REQUEST_CONFLICT", DurableTerminal = true, Revision = 10 }));
            Assert.IsFalse(flow.CanStart);
            Assert.IsNotNull(store.Row);
        }
    }
}
