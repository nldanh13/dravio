using System;
using Dravio.Core.Procedural;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class DragonRoutineTests
    {
        const long Now = 1800000000;
        readonly P1Rules _rules = P1Rules.Default;
        IslandState _state;
        DragonState _dragon;
        DragonRoutineMap _map;
        V3 _home;

        [SetUp]
        public void FirstIsland()
        {
            _state = FakeIsland.CreateCampaign(Now, "dragon-life-test");
            _state.Account.TutorialDone = true;
            var cell = TutorialPresenter.FarmCell(_state);
            _state.Buildings.Add(new BuildingState { Id = TutorialPresenter.FarmId,
                TypeId = TutorialPresenter.FarmType, X = cell.X, Y = cell.Y, Level = 1 });
            _dragon = new DragonState { Id = "test", SpeciesId = TutorialPresenter.FirstSpecies, Age = AgeStage.Baby,
                Satiety = 100, Health = 100, Energy = 100 };
            _state.Dragons.Add(_dragon);
            var actor = DragonPresenter.Scene(_state, Now, Lang.Vi, _rules)[0];
            _home = new V3(actor.X, 0, actor.Z);
            _map = new DragonRoutineMap(_state, _rules.Buildings);
        }

        LocalDragonVisit Route(DragonRoutine activity, int turn = 0) =>
            _map.Plan(_home, activity, turn, V3.Zero, Array.Empty<V3>());

        [Test]
        public void Replanning_keeps_old_walks_and_does_not_allocate_a_grid_per_walk()
        {
            var first = Route(DragonRoutine.SeekFood);
            var original = first.Sample(first.WalkSeconds / 2, out _);
            Route(DragonRoutine.Shelter);
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++) Route(DragonRoutine.Shelter);
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            Assert.Less(bytes, 64L * 1024, "Only the short path and its owner should escape");
            Assert.AreEqual(original, first.Sample(first.WalkSeconds / 2, out _));
        }

        [TestCase(DragonRoutine.Tend)]
        [TestCase(DragonRoutine.SeekFood)]
        [TestCase(DragonRoutine.Shelter)]
        [TestCase(DragonRoutine.Wander)]
        public void Walks_avoid_buildings_and_do_not_change_the_save(DragonRoutine activity)
        {
            var before = IslandSnapshotCodec.Encode(_state);
            var route = Route(activity);
            Assert.IsNotNull(route);
            Assert.Greater(route.WalkSeconds, 0);
            Assert.Less((_home - route.Sample(0, out _)).Length, .001f);
            for (int i = 0; i <= 100; i++)
            {
                var p = route.Sample(route.WalkSeconds * i / 100f, out _);
                foreach (var b in _state.Buildings)
                {
                    int size = _rules.Buildings.Get(b.TypeId).Footprint;
                    Assert.IsTrue(p.X < b.X || p.Z < b.Y || p.X > b.X + size || p.Z > b.Y + size);
                }
            }
            if (activity == DragonRoutine.SeekFood || activity == DragonRoutine.Tend)
                Assert.AreEqual(37.5f, route.LookAt.X);
            if (activity == DragonRoutine.Shelter) Assert.AreEqual(32.5f, route.LookAt.X);
            CollectionAssert.AreEqual(before, IslandSnapshotCodec.Encode(_state));
            Assert.IsNull(_dragon.Task);
        }

        [Test]
        public void A_second_producer_is_visited_but_hungry_dragons_only_seek_food()
        {
            _state.Buildings.Add(new BuildingState { Id = "mill", TypeId = "BLD_005", X = 39, Y = 38, Level = 1 });
            Assert.IsFalse(_map.Matches(_state));
            _map = new DragonRoutineMap(_state, _rules.Buildings);
            Assert.AreEqual(40.5f, Route(DragonRoutine.Tend, 1).LookAt.X);
            Assert.AreEqual(37.5f, Route(DragonRoutine.SeekFood, 1).LookAt.X);
            _state.Jobs.Add(new JobState { Kind = JobKind.Upgrade, TargetId = TutorialPresenter.FarmId });
            Assert.IsFalse(_map.Matches(_state));
            _map = new DragonRoutineMap(_state, _rules.Buildings);
            Assert.IsNull(Route(DragonRoutine.SeekFood));
            Assert.AreEqual(40.5f, Route(DragonRoutine.Tend).LookAt.X);
            _state.Buildings[0].X = int.MaxValue;
            Assert.IsFalse(_map.Matches(_state));
            _map = new DragonRoutineMap(_state, _rules.Buildings);
            Assert.IsNull(Route(DragonRoutine.Wander));
        }

        [Test]
        public void A_greeting_stops_facing_the_friend_and_avoids_claimed_stops()
        {
            var friend = new V3(26.5f, 0, 33.5f);
            var first = _map.Plan(_home, DragonRoutine.Socialize, 0, friend, new[] { friend });
            Assert.IsNotNull(first);
            Assert.AreEqual(friend, first.LookAt);
            Assert.That((first.Destination - friend).Length, Is.InRange(1.8f, 3.2f));
            var second = _map.Plan(_home, DragonRoutine.Socialize, 0, friend, new[] { friend, first.Destination });
            Assert.IsNotNull(second);
            Assert.GreaterOrEqual((second.Destination - first.Destination).Length, 1.8f);
        }

        [Test]
        public void Task_reservations_and_rest_override_hunger_and_socializing()
        {
            DragonIdleStyle Pose() => IslandPresenter.CampaignPose(_dragon, _rules);
            Assert.AreEqual(DragonIdleStyle.Playful, Pose());
            _dragon.Satiety = _rules.HungerNormalMin - 1;
            Assert.AreEqual(DragonIdleStyle.Hungry, Pose());
            _dragon.Energy = 0;
            Assert.AreEqual(DragonIdleStyle.Rest, Pose());
            _dragon.Energy = 100;
            _dragon.Task = new DragonTask { Kind = "expedition", EndAt = Now - 1 };
            Assert.AreEqual(DragonIdleStyle.Rest, Pose());
            Assert.IsEmpty(DragonPresenter.Scene(_state, Now, Lang.Vi, _rules));
            _dragon.Task.Kind = "core";
            Assert.AreEqual(DragonIdleStyle.Rest, Pose());
            _dragon.Task = null;
            _dragon.Satiety = _rules.HungerStarvingMax;
            Assert.AreEqual(DragonIdleStyle.Rest, Pose());
        }
    }
}
