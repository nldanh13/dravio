using System;
using Dravio.Core.Network;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalProductionPresentationTests
    {
        static SliceSnapshot Snapshot(string definition = "BLD_004", string resource = "food", long level = 1, long amount = 200)
        {
            var snapshot = BattleTestData.Snapshot();
            snapshot.HqLevel = 12;
            snapshot.Buildings = new[] { new SliceSnapshot.BuildingRow {
                Id = "producer", DefinitionId = definition, BufferResource = resource, Level = level, BufferAmount = amount
            } };
            return snapshot;
        }

        [TestCase("BLD_004", "food", 1, 180, 1440)]
        [TestCase("BLD_004", "food", 2, 212, 1780)]
        [TestCase("BLD_005", "wood", 1, 100, 800)]
        [TestCase("BLD_006", "stone", 1, 80, 640)]
        [TestCase("BLD_007", "gold", 12, 741, 9188)]
        public void Uses_the_published_level_and_audited_release_values(string definition, string resource,
            int level, int rate, int capacity)
        {
            var snapshot = Snapshot(definition, resource, level, capacity / 2);
            var production = LocalProductionPresentation.Build(snapshot, snapshot.Buildings[0]);
            Assert.IsNotNull(production);
            Assert.AreEqual(rate, production.BasePerHour);
            Assert.AreEqual(capacity, production.Capacity);
            Assert.AreEqual(.5f, production.Fill01);
            Assert.IsFalse(production.Full);
        }

        [TestCase(0, false)]
        [TestCase(1439, false)]
        [TestCase(1440, true)]
        public void Neither_elapsed_time_nor_an_upgrade_job_changes_the_published_fill(long amount, bool full)
        {
            var snapshot = Snapshot(amount: amount);
            var row = snapshot.Buildings[0];
            snapshot.Jobs = new[] { new SliceSnapshot.JobRow { Kind = "build", State = "started", TargetId = row.Id,
                HasEndAt = true, EndAtMilliseconds = snapshot.AsOfMilliseconds + 1 } };
            var first = LocalProductionPresentation.Build(snapshot, row);
            snapshot.AsOfMilliseconds += 86400000;
            var later = LocalProductionPresentation.Build(snapshot, row);
            Assert.AreEqual(amount, first.Amount);
            Assert.AreEqual(amount, later.Amount);
            Assert.AreEqual(amount / 1440f, later.Fill01);
            Assert.AreEqual(full, later.Full);
            Assert.AreEqual(180, later.BasePerHour);
            Assert.AreEqual(amount, row.BufferAmount);
        }

        [TestCase("BLD_004", "food", 0, 1)]
        [TestCase("BLD_004", "food", 26, 1)]
        [TestCase("BLD_004", "food", 4294967297L, 1)]
        [TestCase("BLD_004", "food", 1, -1)]
        [TestCase("BLD_004", "food", 1, 1441)]
        [TestCase("BLD_004", "wood", 1, 1)]
        [TestCase("BLD_001", "food", 1, 1)]
        [TestCase("unknown", "food", 1, 1)]
        public void Unverified_rate_or_capacity_has_no_meter(string definition, string resource, long level, long amount)
        {
            var snapshot = Snapshot(definition, resource, level, amount);
            Assert.IsNull(LocalProductionPresentation.Build(snapshot, snapshot.Buildings[0]));
        }

        [Test]
        public void Presentation_requires_one_ready_post_tutorial_snapshot_with_a_known_resource()
        {
            var snapshot = Snapshot();
            var row = snapshot.Buildings[0];
            Assert.IsNull(LocalProductionPresentation.Build(Snapshot(), row));
            snapshot.ConfigVersion = 2;
            Assert.IsNull(LocalProductionPresentation.Build(snapshot, row));
            snapshot.ConfigVersion = 1;
            snapshot.ServerReady = false;
            Assert.IsNull(LocalProductionPresentation.Build(snapshot, row));
            snapshot.ServerReady = true;
            snapshot.Wallet = Array.Empty<SliceSnapshot.WalletRow>();
            Assert.IsNull(LocalProductionPresentation.Build(snapshot, row));
            snapshot = Snapshot();
            snapshot.CompletedSteps = new string[10];
            Assert.IsNull(LocalProductionPresentation.Build(snapshot, snapshot.Buildings[0]));
        }
    }
}
