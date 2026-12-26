using System;
using System.Collections.Generic;
using System.Linq;
using WingsToLight.Core.Navigation;
using WingsToLight.Core.Network;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public sealed class AuthoritativeIslandTests
    {
        static SliceSnapshot Snapshot(int step)
        {
            var s = BattleTestData.Snapshot();
            s.CompletedSteps = Enumerable.Range(1, step).Select(i => "TUT_" + i.ToString("D3")).ToArray();
            s.Buildings = new[] {
                new SliceSnapshot.BuildingRow { Id = "hq-server", DefinitionId = "BLD_001", X = -6, Y = 0, Level = 1, Rotation = 90 },
                new SliceSnapshot.BuildingRow { Id = "unknown-server", DefinitionId = "BLD_002", X = 0, Y = 0, Level = 1 },
                new SliceSnapshot.BuildingRow { Id = "nest-server", DefinitionId = "BLD_003", X = 6, Y = 0, Level = 1 },
                new SliceSnapshot.BuildingRow { Id = "farm-server", DefinitionId = "BLD_004", X = -6, Y = 6, Level = 1, BufferAmount = 200, BufferResource = "food" }
            };
            s.ActiveDragons[0].SpeciesId = "DRG_001"; s.ActiveDragons[0].Age = "baby";
            s.Eggs = new[] { new SliceSnapshot.EggRow { Id = "egg-server", SpeciesId = "DRG_001" } };
            s.Jobs = new[] { new SliceSnapshot.JobRow { Id = "hatch-server", Kind = "hatch", State = "ready", TargetId = "egg-server" } };
            s.TutorialState = new SliceSnapshot.TutorialRow { HasIntroStartedAt = true,
                IntroStartedAtMilliseconds = s.AsOfMilliseconds - 3000, StarterEggId = "egg-server",
                StarterHatchJobId = "hatch-server", StarterFarmId = "farm-server", StarterDragonId = BattleTestData.Dragon };
            return s;
        }

        static GameState State(SliceSnapshot s, bool ready = true)
        {
            var state = new GameState();
            Assert.IsTrue(state.Apply(new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = ready }));
            return state;
        }

        static LocalTransportFrame ClockFrame(SliceSnapshot s, long sample, long serverTime)
            => new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = true,
                HasServerTime = true, ServerTimeSample = sample, ServerTimeMilliseconds = serverTime };

        [Test]
        public void Collection_needs_a_real_buffer_and_the_same_checkpoint()
        {
            var snapshot = Snapshot(11);
            var hq = snapshot.Buildings.First();
            var collect = LocalP1Command.At(snapshot, LocalP1Action.CollectBuilding, hq.Id);
            foreach (string value in new[] { null, "", "  ", "unknown" })
            {
                hq.BufferResource = value;
                Assert.IsFalse(LocalP1Command.HasProductionBuffer(snapshot, hq));
                Assert.AreEqual(LocalP1Block.InvalidInput, collect.Check(snapshot, true));
            }
            var farm = snapshot.Buildings.Single(b => b.Id == "farm-server");
            collect = LocalP1Command.At(snapshot, LocalP1Action.CollectBuilding, farm.Id);
            Assert.AreEqual(LocalP1Block.None, collect.Check(snapshot, true));
            farm.BufferAmount = -1;
            Assert.AreEqual(LocalP1Block.InvalidInput, collect.Check(snapshot, true));
            farm.BufferAmount = 0;
            Assert.AreEqual(LocalP1Block.None, collect.Check(snapshot, true), "Server settles elapsed production on collection");
            Assert.AreEqual(LocalP1Block.NotReady, collect.Check(snapshot, false));
            snapshot.Revision++;
            Assert.AreEqual(LocalP1Block.StaleCheckpoint, collect.Check(snapshot, true));
        }
    }
}
