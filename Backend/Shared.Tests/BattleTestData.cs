using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using WingsToLight.Core.Network;
using NUnit.Framework;

namespace WingsToLight.Tests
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

        internal static void Ready(SessionBarrier gate, long rev = 10, bool ready = true) =>
            Assert.IsTrue(gate.AcceptRead(gate.Stamp, 1, rev, ready));
    }

    public sealed class BattleCommandFlowTests
    {
    }
}
