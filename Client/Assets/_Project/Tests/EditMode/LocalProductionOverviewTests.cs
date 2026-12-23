using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalProductionOverviewTests
    {
        static SliceSnapshot Read()
        {
            var snapshot = BattleTestData.Snapshot();
            snapshot.HqLevel = 10;
            snapshot.Buildings = new[] {
                new SliceSnapshot.BuildingRow { Id = "mill", DefinitionId = "BLD_005", Level = 1,
                    BufferResource = "wood", BufferAmount = 400 },
                new SliceSnapshot.BuildingRow { Id = "hq", DefinitionId = "BLD_001", Level = 10 },
                new SliceSnapshot.BuildingRow { Id = "farm-b", DefinitionId = "BLD_004", Level = 2,
                    BufferResource = "food", BufferAmount = 890 },
                new SliceSnapshot.BuildingRow { Id = "farm-a", DefinitionId = "BLD_004", Level = 1,
                    BufferResource = "food", BufferAmount = 0 },
                new SliceSnapshot.BuildingRow { Id = "quarry", DefinitionId = "BLD_006", Level = 1,
                    BufferResource = "stone", BufferAmount = 640 }
            };
            return snapshot;
        }

        [Test]
        public void Empty_producers_request_one_read_per_sample_without_crediting_an_estimate()
        {
            var snapshot = Read();
            var refresh = new LocalStockRefresh();
            long at = snapshot.AsOfMilliseconds + 1000;
            snapshot.Buildings[0].BufferAmount = 0; // wood, slower than the empty level-one farm
            Assert.IsFalse(refresh.TakeDue(snapshot, 1, at, at + 19999));
            Assert.IsTrue(refresh.TakeDue(snapshot, 1, at, at + 20000));
            Assert.IsFalse(refresh.TakeDue(snapshot, 1, at, at + 60000));
            Assert.AreEqual(0, snapshot.Buildings[3].BufferAmount);
            Assert.AreEqual(0, snapshot.Wallet.Single(w => w.Id == "wood").Amount);
            snapshot.Buildings[3].BufferAmount = 1;
            at += 60000;
            Assert.IsFalse(refresh.TakeDue(snapshot, 2, at, at + 35999));
            Assert.IsTrue(refresh.TakeDue(snapshot, 2, at, at + 36000));
            snapshot.Buildings[0].BufferAmount = 1;
            Assert.IsFalse(refresh.TakeDue(snapshot, 3, at, at + 100000));
        }

        [Test]
        public void No_passive_stock_read_with_unsafe_clock_tutorial_upgrade_or_unverified_rate()
        {
            var snapshot = Read();
            var refresh = new LocalStockRefresh();
            long at = snapshot.AsOfMilliseconds + 10;
            Assert.IsFalse(refresh.TakeDue(snapshot, 0, at, at + 60000));
            Assert.IsFalse(refresh.TakeDue(snapshot, 1, at - 20, at + 60000));
            snapshot.ServerReady = false;
            Assert.IsFalse(refresh.TakeDue(snapshot, 1, at, at + 60000));
            snapshot.ServerReady = true;
            snapshot.Jobs = new[] { new SliceSnapshot.JobRow
                { Kind = "build", State = "started", TargetId = "farm-a" } };
            Assert.IsFalse(refresh.TakeDue(snapshot, 2, at, at + 60000));
            snapshot.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            snapshot.Buildings[3].Level = 99;
            Assert.IsFalse(refresh.TakeDue(snapshot, 3, at, at + 60000));
            snapshot.Buildings[3].Level = 1;
            snapshot.CompletedSteps = new string[10];
            Assert.IsFalse(refresh.TakeDue(snapshot, 4, at, at + 60000));
        }

        [Test]
        public void Picker_orders_published_buffers_by_fill_then_id_without_reordering_the_read()
        {
            var snapshot = Read();
            var choices = LocalProductionOverview.Build(snapshot);
            CollectionAssert.AreEqual(new[] { "quarry", "farm-b", "mill", "farm-a" }, choices.Select(c => c.Row.Id));
            Assert.AreSame(snapshot.Buildings[0], choices[2].Row);
            Assert.IsTrue(choices[0].Production.Full);
            Assert.AreEqual(0, choices[0].Room);
            Assert.AreEqual(400, choices[2].Room);
            Assert.IsTrue(choices[2].HasStoredUnits);
            Assert.AreEqual(1440, choices[3].Room);
            Assert.IsFalse(choices[3].HasStoredUnits);
            Assert.AreEqual(0, snapshot.Wallet.Single(w => w.Id == "wood").Amount);
        }

        [Test]
        public void Same_resource_instances_keep_independent_levels_rates_and_buffers()
        {
            var snapshot = Read();
            var farms = LocalProductionOverview.Build(snapshot, "food");
            CollectionAssert.AreEqual(new[] { "farm-b", "farm-a" }, farms.Select(c => c.Row.Id));
            CollectionAssert.AreEqual(new long[] { 212, 180 }, farms.Select(c => c.Production.BasePerHour));
            CollectionAssert.AreEqual(new long[] { 890, 0 }, farms.Select(c => c.Production.Amount));
            Assert.IsEmpty(LocalProductionOverview.Build(snapshot, "gold"));
            Assert.IsEmpty(LocalProductionOverview.Build(snapshot, ""));
        }

        [TestCase("started")]
        [TestCase("ready")]
        public void Upgrade_keeps_the_published_production_until_the_next_read(string state)
        {
            var snapshot = Read();
            snapshot.Jobs = new[] {
                new SliceSnapshot.JobRow { Kind = "build", State = state, TargetId = "farm-a",
                    HasEndAt = true, EndAtMilliseconds = snapshot.AsOfMilliseconds - 1000 },
                new SliceSnapshot.JobRow { Kind = "build", State = "started", TargetId = "unpublished" }
            };
            var farms = LocalProductionOverview.Build(snapshot, "food");
            Assert.AreEqual(2, farms.Length);
            Assert.IsFalse(farms[0].Upgrading);
            Assert.IsTrue(farms[1].Upgrading);
            Assert.AreEqual(180, farms[1].Production.BasePerHour);
            Assert.AreEqual(0, farms[1].Production.Amount);

            var next = Read();
            next.Buildings.Single(b => b.Id == "farm-a").Level = 2;
            var settled = LocalProductionOverview.Build(next, "food").Single(f => f.Row.Id == "farm-a");
            Assert.IsFalse(settled.Upgrading);
            Assert.AreEqual(212, settled.Production.BasePerHour);
            Assert.AreEqual(1780, settled.Room);
        }

        [Test]
        public void Unknown_or_inconsistent_rows_do_not_gain_rates_from_other_instances()
        {
            var snapshot = Read();
            snapshot.Buildings[0].BufferAmount = 801;
            snapshot.Buildings[2].Level = 26;
            snapshot.Buildings[3].BufferResource = "wood";
            Assert.AreEqual("quarry", LocalProductionOverview.Build(snapshot).Single().Row.Id);
        }

        [Test]
        public void No_picker_for_unverified_or_ambiguous_reads()
        {
            Assert.IsEmpty(LocalProductionOverview.Build(null));
            void Hidden(Action<SliceSnapshot> change)
            {
                var snapshot = Read();
                change(snapshot);
                Assert.IsEmpty(LocalProductionOverview.Build(snapshot));
            }
            Hidden(s => s.ServerReady = false);
            Hidden(s => s.ConfigVersion = 2);
            Hidden(s => s.CompletedSteps = new string[10]);
            Hidden(s => s.Buildings[0].Id = "farm-a");
            Hidden(s => s.Jobs = null);
            Hidden(s => s.Wallet = null);
        }
    }
}
