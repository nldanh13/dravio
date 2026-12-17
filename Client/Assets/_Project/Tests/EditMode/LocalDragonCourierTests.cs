using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalDragonCourierTests
    {
        const string Dragon = BattleTestData.Dragon, Site = "producer";

        static SliceSnapshot Read(string definition = "BLD_004", string resource = "food")
        {
            var s = BattleTestData.Snapshot();
            var d = s.ActiveDragons.Single();
            d.SpeciesId = "DRG_001";
            d.Level = 2;
            d.Age = "baby";
            d.SatietyMilli = 25000;
            d.EnergyMilli = 20000;
            s.Buildings = new[] { new SliceSnapshot.BuildingRow
            {
                Id = Site, DefinitionId = definition, Level = 1, BufferResource = resource, BufferAmount = 7
            } };
            return s;
        }

        static LocalTransportFrame Collected(SliceSnapshot read)
        {
            read.Revision++;
            read.AsOfMilliseconds += 60000;
            var row = read.Buildings.Single();
            row.BufferAmount = 0;
            read.Wallet.Single(w => w.Id == row.BufferResource).Amount = 103;
            string request = Guid.NewGuid().ToString("D");
            return new LocalTransportFrame
            {
                CanStart = true, HasSnapshot = true, Snapshot = read,
                ActionReceipt = new LocalActionReceipt { Uid = read.Uid, Epoch = read.Epoch, ConfigVersion = 1,
                    Revision = read.Revision, RequestId = request, Endpoint = "building.collect", Committed = true },
                Rewards = new RewardReceipt { RequestId = request, Endpoint = "building.collect", Revision = read.Revision,
                    Entries = new[] { new RewardReceipt.Entry { Kind = "resource", Id = row.BufferResource, Amount = 9, BuildingId = Site } } }
            };
        }

        [TestCase("BLD_004", "food")]
        [TestCase("BLD_005", "wood")]
        [TestCase("BLD_006", "stone")]
        [TestCase("BLD_007", "gold")]
        public void Arrival_sends_one_pickup_and_only_the_verified_grant_fills_the_basket(string definition, string resource)
        {
            var state = new GameState();
            Assert.IsTrue(state.Apply(new LocalTransportFrame
                { HasSnapshot = true, CanStart = true, Snapshot = Read(definition, resource) }));
            var trip = LocalDragonCourier.Begin(state.Snapshot, Dragon, Site);
            Assert.IsTrue(trip.Outbound);
            Assert.AreEqual(Dragon, trip.DragonId);
            Assert.AreEqual(Site, trip.BuildingId);
            var frame = Collected(state.Snapshot);
            Assert.IsFalse(trip.Accept(frame.Snapshot, frame.ActionReceipt, frame.Rewards));

            var command = trip.Dispatch(state.Snapshot, state.CanWrite);
            Assert.AreEqual("building.collect", command.Endpoint);
            Assert.AreEqual(Site, command.TargetId);
            Assert.AreEqual(LocalP1Block.None, command.Check(state.Snapshot, state.CanWrite));
            Assert.IsTrue(trip.AwaitingReceipt);
            Assert.IsFalse(trip.Cancel());
            Assert.IsNull(trip.Dispatch(state.Snapshot));
            Assert.IsTrue(state.Apply(new LocalTransportFrame { Pending = true }));
            Assert.AreEqual(7, state.Snapshot.Buildings.Single().BufferAmount);
            Assert.AreEqual(0, trip.Amount);
            Assert.IsNull(state.TakeReward());
            Assert.IsNull(trip.Dispatch(state.Snapshot));

            Assert.IsTrue(state.Apply(frame));
            Assert.IsTrue(trip.Accept(state.Snapshot, state.LastAction, state.TakeReward()));
            Assert.IsTrue(trip.Returning);
            Assert.AreEqual(resource, trip.Resource);
            Assert.AreEqual(9, trip.Amount);
            Assert.AreEqual(103, state.Snapshot.Wallet.Single(w => w.Id == resource).Amount);
            Assert.AreEqual(20000, state.Snapshot.ActiveDragons.Single().EnergyMilli);
            Assert.IsFalse(trip.Accept(state.Snapshot, state.LastAction, frame.Rewards));
            Assert.IsNull(trip.Dispatch(state.Snapshot));
            Assert.IsTrue(state.Apply(frame));
            Assert.IsNull(state.TakeReward());
        }

        [Test]
        public void Cancel_or_loss_of_permission_before_arrival_is_final()
        {
            var read = Read();
            var trip = LocalDragonCourier.Begin(read, Dragon, Site);
            Assert.IsTrue(trip.Cancel());
            Assert.IsFalse(trip.Cancel());
            Assert.IsNull(trip.Dispatch(read));
            var interrupted = LocalDragonCourier.Begin(read, Dragon, Site);
            Assert.IsNull(interrupted.Dispatch(read, false));
            Assert.IsNull(interrupted.Dispatch(read, true));
        }

        [Test]
        public void A_stale_or_changed_selection_cannot_be_dispatched_on_arrival()
        {
            void Reject(Action<SliceSnapshot> change)
            {
                var trip = LocalDragonCourier.Begin(Read(), Dragon, Site);
                var current = Read();
                change(current);
                Assert.IsFalse(trip.Matches(current));
                Assert.IsNull(trip.Dispatch(current));
                Assert.IsNull(trip.Dispatch(Read()));
            }
            Reject(s => s.Uid = Guid.NewGuid().ToString("D"));
            Reject(s => s.Epoch++);
            Reject(s => s.Revision++);
            Reject(s => s.AsOfMilliseconds++);
            Reject(s => s.ConfigVersion++);
            Reject(s => s.ServerReady = false);
            Reject(s => s.CompletedSteps = new string[10]);
            Reject(s => s.ActiveDragons[0].Activity = "battle_reserved");
            Reject(s => s.ActiveDragons[0].EnergyMilli--);
            Reject(s => s.ActiveDragons[0].SatietyMilli--);
            Reject(s => s.ActiveDragons = Array.Empty<SliceSnapshot.DragonRow>());
            Reject(s => s.Buildings[0].X++);
            Reject(s => s.Buildings[0].BufferAmount = 0);
            Reject(s => s.Buildings[0].BufferResource = "wood");
            Reject(s => s.Jobs = new[] { new SliceSnapshot.JobRow
                { Id = "upgrade", Kind = "build", State = "started", TargetId = Site } });
        }

        [Test]
        public void A_grant_for_another_source_request_or_session_cannot_animate_a_return()
        {
            void Reject(Action<LocalTransportFrame> change)
            {
                var trip = LocalDragonCourier.Begin(Read(), Dragon, Site);
                Assert.IsNotNull(trip.Dispatch(Read()));
                var frame = Collected(Read());
                change(frame);
                Assert.IsFalse(trip.Accept(frame.Snapshot, frame.ActionReceipt, frame.Rewards));
                Assert.AreEqual(0, trip.Amount);
                Assert.IsFalse(trip.Returning);
            }
            Reject(f => f.Rewards.Entries[0].BuildingId = "other-farm");
            Reject(f => f.Rewards.Entries[0].Id = "gold");
            Reject(f => f.Rewards.RequestId = Guid.NewGuid().ToString("D"));
            Reject(f => f.ActionReceipt.Committed = false);
            Reject(f => f.Snapshot.Epoch++);
            Reject(f => f.Snapshot.Revision++);
            Reject(f => f.Snapshot.ActiveDragons = Array.Empty<SliceSnapshot.DragonRow>());
        }
    }
}
