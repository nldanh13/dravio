using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalDragonVisitTests
    {
        const string Dragon = BattleTestData.Dragon;

        static SliceSnapshot Read()
        {
            var s = BattleTestData.Snapshot();
            s.HqLevel = 10;
            var d = s.ActiveDragons[0];
            d.Age = "baby";
            d.SpeciesId = "DRG_001";
            d.Level = 2;
            d.SatietyMilli = d.HealthMilli = d.EnergyMilli = 100000;
            s.Buildings = new[] {
                new SliceSnapshot.BuildingRow { Id = "hq", DefinitionId = "BLD_001", X = -6, Y = 0, Level = 10 },
                new SliceSnapshot.BuildingRow { Id = "nest", DefinitionId = "BLD_003", X = 0, Y = 0, Level = 1 },
                new SliceSnapshot.BuildingRow { Id = "farm", DefinitionId = "BLD_004", X = 6, Y = 0, Level = 1,
                    BufferResource = "food", BufferAmount = 200 }
            };
            s.Jobs = new[] { new SliceSnapshot.JobRow { Id = "hatch", Kind = "hatch", TargetId = "egg", State = "started" } };
            return s;
        }

        static List<SceneDragonVM> Models(SliceSnapshot s)
        {
            var buildings = new List<SceneBuildingVM>();
            foreach (var b in s.Buildings)
                if (AuthoritativeIslandProjection.TryBuilding(s, b, Lang.Vi, out var vm)) buildings.Add(vm);
            return AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.Vi);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Canvas_farm_round_trip_avoids_all_footprints_and_keeps_the_read_unchanged(bool withScenery)
        {
            var s = Read();
            var dragons = Models(s);
            var home = new V3(dragons.Single().X, 0, dragons.Single().Z);
            var garden = withScenery ? LocalIslandLandscape.Plan(s, dragons) : null;
            if (withScenery) Assert.IsNotNull(garden);
            var route = LocalDragonVisit.Plan(s, dragons, Dragon, "farm", garden);
            Assert.IsNotNull(route);
            var pickup = LocalDragonVisit.PlanCourier(s, dragons, Dragon, "farm", garden);
            Assert.IsNotNull(pickup);
            Assert.AreEqual(home, route.Sample(0, out _));
            Assert.AreEqual(route.Destination, route.Sample(route.WalkSeconds, out _));
            Assert.AreEqual(new V3(39.5f, 0, 33.5f), route.LookAt);
            Assert.LessOrEqual((route.Destination - route.LookAt).Length, 3.2f);
            var prior = home;
            for (int i = 0; i <= 300; i++)
            {
                var p = route.Sample(i * route.WalkSeconds / 300, out var direction);
                Assert.AreEqual(p, pickup.Sample(i * pickup.WalkSeconds / 300, out _));
                Assert.Greater(direction.Length, .1f);
                Assert.LessOrEqual((p - prior).Length, 2.81f * route.WalkSeconds / 300);
                prior = p;
                foreach (var b in s.Buildings)
                {
                    LocalBuildPlacement.TryFootprint(b.DefinitionId, out int width);
                    float x = p.X - 32 - b.X, z = p.Z - 32 - b.Y;
                    Assert.IsTrue(x <= -1 || x >= width + 1 || z <= -1 || z >= width + 1);
                }
                if (garden != null)
                    foreach (var plant in garden.Plants)
                        if (plant.Kind != NatureKind.Flowers)
                            Assert.IsTrue(Math.Abs(p.X - plant.X) > 1 || Math.Abs(p.Z - plant.Z) > 1);
            }
            Assert.IsFalse(dragons.Single().Working);
            Assert.AreEqual(home, route.Sample(-1, out _));
            Assert.AreEqual(200, s.Buildings[2].BufferAmount);
            Assert.AreEqual("idle", s.ActiveDragons[0].Activity);
            Assert.AreEqual(100000, s.ActiveDragons[0].EnergyMilli);
            Assert.AreEqual("hatch", s.Jobs.Single().Kind);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Tutorial_farm_north_of_the_hall_is_reachable_with_the_builder_hut(bool withScenery)
        {
            var s = Read();
            // local-tutorial-account.mjs and game.local_farm_cell put the
            // farm six cells north of the hall, across a one-cell gap.
            s.HqLevel = 1;
            s.Buildings[0].Level = 1;
            s.Buildings[1].X = 6;
            s.Buildings[2].X = -6;
            s.Buildings[2].Y = 6;
            s.Buildings[2].BufferAmount = 0;
            s.Buildings = s.Buildings.Append(new SliceSnapshot.BuildingRow {
                Id = "hut", DefinitionId = "BLD_002", Level = 1, X = 0, Y = 0
            }).ToArray();
            s.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            var dragons = Models(s);
            var garden = withScenery ? LocalIslandLandscape.Plan(s, dragons) : null;
            var route = LocalDragonVisit.Plan(s, dragons, Dragon, "farm", garden);
            Assert.IsNotNull(route);
            Assert.AreEqual(new V3(27.5f, 0, 39.5f), route.LookAt);
            Assert.AreEqual(0, s.Buildings[2].BufferAmount);
            Assert.IsNull(LocalDragonVisit.PlanCourier(s, dragons, Dragon, "farm", garden));
            s.Buildings[2].BufferAmount = 1440;
            var delivery = LocalDragonVisit.PlanCourier(s, dragons, Dragon, "farm", garden);
            Assert.IsNotNull(delivery);
            Assert.AreEqual(route.Destination, delivery.Destination);
            Assert.IsNull(LocalDragonVisit.Plan(s, dragons, Dragon, "farm", garden));
        }

        [TestCase("BLD_005", "wood", -16, -16)]
        [TestCase("BLD_006", "stone", 13, 13)]
        [TestCase("BLD_007", "gold", -16, 13)]
        public void Edge_sites_stay_on_the_island_and_a_meshless_hut_still_blocks_the_path(
            string definition, string resource, int x, int z)
        {
            var s = Read();
            var target = s.Buildings[2];
            target.DefinitionId = definition;
            target.BufferResource = resource;
            target.X = x; target.Y = z;
            s.Buildings[1].DefinitionId = "BLD_002";
            var route = LocalDragonVisit.Plan(s, Models(s), Dragon, "farm");
            Assert.IsNotNull(route);
            for (int i = 0; i <= 100; i++)
            {
                var p = route.Sample(i * route.WalkSeconds / 100, out _);
                Assert.That(p.X, Is.InRange(16.5f, 47.5f));
                Assert.That(p.Z, Is.InRange(16.5f, 47.5f));
                Assert.IsTrue(p.X <= 31 || p.X >= 35 || p.Z <= 31 || p.Z >= 35);
            }
        }

        [Test]
        public void No_path_for_unpublished_busy_or_inconsistent_targets()
        {
            var s = Read();
            var dragons = Models(s);
            Assert.IsNull(LocalDragonVisit.Plan(s, dragons, Dragon, "hq"));
            Assert.IsNull(LocalDragonVisit.Plan(s, dragons, "other", "farm"));
            Assert.IsNull(LocalDragonVisit.Plan(s, dragons, Dragon, "missing"));
            void Reject(Action<SliceSnapshot> edit)
            {
                var read = Read();
                edit(read);
                Assert.IsNull(LocalDragonVisit.Plan(read, dragons, Dragon, "farm"));
            }
            Reject(r => r.Jobs = new[] { new SliceSnapshot.JobRow { Kind = "build", State = "started", TargetId = "farm", Id = "job" } });
            Reject(r => r.Jobs = new[] { new SliceSnapshot.JobRow { Kind = "build", State = "started", TargetId = "hidden", Id = "job" } });
            Reject(r => r.ActiveDragons[0].Activity = "battle");
            Reject(r => r.ActiveDragons[0].SatietyMilli = 24999);
            Reject(r => r.ActiveDragons[0].EnergyMilli = 19999);
            Reject(r => r.Buildings[2].BufferAmount = 1440);
            Reject(r => r.ConfigVersion = 2);
            Reject(r => r.ServerReady = false);
            Reject(r => r.Buildings[2].X = int.MaxValue);
            Reject(r => r.Buildings[2].X = 1);
            Reject(r => r.CompletedSteps = new string[10]);
            dragons[0].X = float.NaN;
            Assert.IsNull(LocalDragonVisit.Plan(s, dragons, Dragon, "farm"));
        }

        [Test]
        public void No_shortcut_through_a_wall_or_another_dragons_home()
        {
            var s = Read();
            var models = Models(s);
            models.Add(new SceneDragonVM { DragonId = "other", X = 39, Z = 30 });
            var route = LocalDragonVisit.Plan(s, models, Dragon, "farm");
            Assert.IsNotNull(route);
            for (int i = 0; i <= 100; i++)
            {
                var p = route.Sample(i * route.WalkSeconds / 100, out _);
                Assert.IsTrue(Math.Abs(p.X - 39) >= 2.5f || Math.Abs(p.Z - 30) >= 2.5f);
            }
            // Sixteen adjacent two-cell footprints form an impassable barrier.
            s.Buildings = s.Buildings.Concat(Enumerable.Range(0, 16).Select(i => new SliceSnapshot.BuildingRow {
                Id = "wall" + i, DefinitionId = "BLD_002", Level = 1, X = 4, Y = 2 * i - 16
            })).ToArray();
            Assert.IsNull(LocalDragonVisit.Plan(s, models, Dragon, "farm"));
            Assert.IsNull(LocalDragonVisit.PlanCourier(s, models, Dragon, "farm"));
        }
    }
}
