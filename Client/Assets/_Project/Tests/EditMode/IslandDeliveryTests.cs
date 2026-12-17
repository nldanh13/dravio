using System;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class IslandDeliveryTests
    {
        const string Farm = TutorialPresenter.FarmId;
        readonly P1Rules _rules = P1Rules.Default;
        long _now;
        IslandState _s;

        [SetUp]
        public void NewIsland()
        {
            _now = 1800000000;
            _s = FakeIsland.CreateCampaign(_now, "campaign-courier");
            var server = new FakeServer(_s, _rules, () => _now);
            foreach (var step in TutorialPresenter.Steps)
            {
                var vm = TutorialPresenter.Current(_s, _now, 15, Lang.Vi, _rules);
                _now += vm.SecondsLeft;
                server.AdvanceTo(_now);
                var receipt = server.Resolve(Guid.NewGuid().ToString("N"), step.Endpoint,
                    vm.TargetId, vm.Endpoint == null ? "template=m&name=Minh An" : vm.Payload);
                Assert.IsTrue(receipt.Accepted, step.Endpoint);
                FakeServer.Apply(_s, receipt);
            }
            _now += 600;
            server.AdvanceTo(_now);
        }

        IslandDelivery Plan() => IslandDelivery.Plan(_s, Farm, _now, _rules,
            DragonPresenter.Scene(_s, _now, Lang.Vi, _rules));

        [Test]
        public void First_farm_trip_avoids_buildings_and_collects_only_on_the_normal_receipt()
        {
            long oldFood = _s.Balance("food");
            var trip = Plan();
            Assert.IsNotNull(trip);
            Assert.AreEqual(_s.Dragons[0].Id, trip.Dragon);
            var actor = DragonPresenter.Scene(_s, _now, Lang.En, _rules)[0];
            var start = trip.Route.Sample(0, out _);
            Assert.AreEqual(actor.X, start.X, .001);
            Assert.AreEqual(actor.Z, start.Z, .001);
            Assert.Greater(trip.Route.WalkSeconds, .3f);
            for (int t = 0; t <= 100; t++)
            {
                var p = trip.Route.Sample(trip.Route.WalkSeconds * t / 100, out _);
                foreach (var b in _s.Buildings)
                {
                    int width = _rules.Buildings.Get(b.TypeId).Footprint;
                    Assert.IsTrue(p.X < b.X || p.X > b.X + width || p.Z < b.Y || p.Z > b.Y + width);
                }
            }
            var server = new FakeServer(_s, _rules, () => _now);
            var result = server.Resolve(Guid.NewGuid().ToString("N"), BuildingPresenter.CollectEndpoint, trip.Building);
            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(trip.Resource, result.CollectedResource);
            Assert.Greater(result.CollectedAmount, 0);
            Assert.AreEqual(oldFood, _s.Balance("food"));
            FakeServer.Apply(_s, result);
            Assert.AreEqual(oldFood + result.CollectedAmount, _s.Balance("food"));
            Assert.IsFalse(trip.Current(_s, _now, _rules));
            Assert.IsNull(Plan());
        }

        [Test]
        public void Trip_cannot_start_or_collect_offline_busy_or_with_a_changed_island()
        {
            var trip = Plan();
            Assert.IsNotNull(trip);
            _s.Online = false;
            Assert.IsNull(Plan());
            Assert.IsFalse(trip.Current(_s, _now, _rules));
            _s.Online = true;
            _s.Pending.Add("another");
            Assert.IsNull(Plan());
            Assert.IsFalse(trip.Current(_s, _now, _rules));
            _s.Pending.Clear();
            _s.Syncing = true;
            Assert.IsFalse(trip.Current(_s, _now, _rules));
            _s.Syncing = false;
            _s.NotifyChanged();
            Assert.IsFalse(trip.Current(_s, _now, _rules));
            trip = Plan();
            _s.Dragons[0].Satiety = 0;
            Assert.IsFalse(trip.Current(_s, _now, _rules));
            Assert.IsNull(Plan());
            Assert.IsNotNull(BuildingPresenter.Panel(_s, Farm, _now, Lang.En, _rules.Buildings).Collect);
        }
    }
}
