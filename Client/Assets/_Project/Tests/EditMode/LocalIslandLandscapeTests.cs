using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalIslandLandscapeTests
    {
        const int Origin = BuildingCatalog.IslandSize / 2;
        static readonly SceneDragonVM[] Empty = Array.Empty<SceneDragonVM>();
        static SliceSnapshot.BuildingRow Site(string id, string def, int x, int z) =>
            new SliceSnapshot.BuildingRow { Id = id, DefinitionId = def, X = x, Y = z, Level = 1 };

        static SliceSnapshot Read() => new SliceSnapshot {
            ServerReady = true, ConfigVersion = 1, CompletedSteps = new string[11],
            Buildings = new[] { Site("hq", "BLD_001", -6, 0), Site("hut", "BLD_002", 0, 0),
                Site("nest", "BLD_003", 6, 0), Site("farm", "BLD_004", -6, 6) },
            Jobs = Array.Empty<SliceSnapshot.JobRow>()
        };

        [Test]
        public void Only_complete_published_geometry_can_show_the_garden()
        {
            void Hidden(Action<SliceSnapshot> change)
            {
                var s = Read();
                change(s);
                Assert.IsNull(LocalIslandLandscape.Plan(s, Empty));
            }
            Hidden(s => s.ServerReady = false);
            Hidden(s => s.ConfigVersion = 2);
            Hidden(s => s.CompletedSteps = new string[10]);
            Hidden(s => s.Buildings = s.Buildings.Skip(1).ToArray());
            Hidden(s => s.Buildings[1].X = -3); // Overlapping footprints.
            Hidden(s => s.Buildings[1].DefinitionId = "unknown");
            Hidden(s => s.Buildings[1].Y = int.MaxValue);
            Hidden(s => s.Jobs = new[] { new SliceSnapshot.JobRow {
                Id = "job", State = "started", Kind = "build", TargetId = "unpublished"
            } });
            Assert.IsNull(LocalIslandLandscape.Plan(Read(), null));
        }

        [Test]
        public void Starter_buildings_share_one_connected_walk_and_repaints_leave_the_layout_unchanged()
        {
            var s = Read();
            var plan = LocalIslandLandscape.Plan(s, Empty);
            Assert.IsTrue(plan.Plants.Any(p => p.Kind == NatureKind.Pine));
            Assert.IsTrue(plan.Plants.Any(p => p.Kind == NatureKind.Rock));
            var seen = new HashSet<V3> { new V3(Origin - 3.5f, 0, Origin - .5f) };
            Assert.IsTrue(plan.Stones.Contains(seen.Single()));
            int before;
            do
            {
                before = seen.Count;
                foreach (var p in plan.Stones)
                    if (seen.Any(q => Math.Abs(p.X - q.X) + Math.Abs(p.Z - q.Z) == 1)) seen.Add(p);
            } while (seen.Count != before);
            Assert.AreEqual(plan.Stones.Count, seen.Count);
            Assert.IsTrue(seen.Contains(new V3(Origin + 7.5f, 0, Origin - .5f)));
            Assert.IsTrue(seen.Contains(new V3(Origin - 4.5f, 0, Origin + 5.5f)));
            Assert.IsTrue(LocalBuildPlacement.TryAnchor(plan.Plants[0].X, plan.Plants[0].Z, out int x, out int z));
            Assert.AreEqual(LocalPlacementState.Clear, LocalBuildPlacement.Check(s, "BLD_002", x, z, 0, out _));
            Array.Reverse(s.Buildings);
            s.Revision++;
            s.Buildings[0].BufferAmount = 200;
            Assert.IsTrue(plan.SameLayout(LocalIslandLandscape.Plan(s, Empty)));
        }

        [TestCase(0)]
        [TestCase(90)]
        [TestCase(180)]
        [TestCase(270)]
        public void Mesh_stays_inside_the_map_and_clear_of_all_footprints_and_dragon_homes(int angle)
        {
            var s = Read();
            s.Buildings = s.Buildings.Append(Site("edge", "BLD_005", 13, -16)).ToArray();
            foreach (var b in s.Buildings) b.Rotation = angle;
            var home = new SceneDragonVM { X = Origin + 3, Z = Origin + 8 };
            var plan = LocalIslandLandscape.Plan(s, new[] { home });
            Assert.IsFalse(plan.SameLayout(LocalIslandLandscape.Plan(s, Empty)));
            Assert.That(plan.Stones.Count, Is.InRange(1, LocalIslandLandscape.MaxStones));
            var mesh = plan.BuildMesh();
            Assert.Less(mesh.TriangleCount, 8000);
            foreach (var p in mesh.Parts.Values.SelectMany(points => points))
            {
                float x = p.X - Origin, z = p.Z - Origin;
                if (Math.Abs(x) > 16 || Math.Abs(z) > 16) Assert.Fail("Outside map " + p);
                if (Math.Abs(p.X - home.X) < 3 && Math.Abs(p.Z - home.Z) < 3) Assert.Fail("Inside home " + p);
                foreach (var b in s.Buildings)
                {
                    LocalBuildPlacement.TryFootprint(b.DefinitionId, out int size);
                    if (x >= b.X && x < b.X + size && z >= b.Y && z < b.Y + size)
                        Assert.Fail("Inside " + b.Id + " at " + p);
                }
            }
        }

        [Test]
        public void Wildflowers_leave_the_paths_clear_and_do_not_claim_buildable_cells()
        {
            var s = Read();
            var plan = LocalIslandLandscape.Plan(s, Empty);
            Assert.That(plan.Meadows.Count, Is.InRange(12, 32));
            foreach (var p in plan.Meadows)
            {
                Assert.IsFalse(plan.Stones.Any(q => Math.Abs(p.X - q.X) < 1 && Math.Abs(p.Z - q.Z) < 1));
                Assert.IsFalse(plan.Meadows.Any(q => !p.Equals(q) && Math.Abs(p.X - q.X) < 2 && Math.Abs(p.Z - q.Z) < 2));
            }
            var first = plan.Meadows.First();
            int x = (int)first.X - Origin - 1, z = (int)first.Z - Origin - 1;
            Assert.AreEqual(LocalPlacementState.Clear, LocalBuildPlacement.Check(s, "BLD_002", x, z, 0, out _));
            s.Buildings = s.Buildings.Append(Site("other", "BLD_002", x, z)).ToArray();
            var after = LocalIslandLandscape.Plan(s, Empty);
            Assert.IsFalse(after.Meadows.Contains(first));
            Assert.IsFalse(plan.SameLayout(after));
            var mesh = plan.BuildMesh();
            Assert.That(mesh.Parts["daisy"].Count, Is.EqualTo(12 * plan.Meadows.Count));
            Assert.That(mesh.TriangleCount, Is.LessThan(8000));
        }

        [Test]
        public void A_new_home_removes_nearby_clusters_without_turning_the_remaining_trees()
        {
            var s = Read();
            var garden = LocalIslandLandscape.Plan(s, Empty);
            var first = garden.Plants[0];
            var changed = LocalIslandLandscape.Plan(s, new[] { new SceneDragonVM { X = first.X, Z = first.Z } });
            Assert.IsFalse(changed.Plants.Contains(first));
            Assert.IsNotEmpty(changed.Plants);
            CollectionAssert.IsSubsetOf(changed.Plants, garden.Plants);
            foreach (var p in changed.Meadows)
                Assert.IsTrue(Math.Abs(p.X - first.X) >= 4 || Math.Abs(p.Z - first.Z) >= 4);
        }

        [Test]
        public void An_upgrade_keeps_its_worker_route_clear_of_trees()
        {
            var s = Read();
            s.Buildings = s.Buildings.Append(Site("work", "BLD_005", 12, -5)).ToArray();
            s.Jobs = new[] { new SliceSnapshot.JobRow { Id = "job", State = "started", Kind = "build", TargetId = "work" } };
            var route = LocalBuilderRoute.Plan(null, s)["work"];
            var plan = LocalIslandLandscape.Plan(s, Empty);
            Assert.IsTrue(route.SameWalk(LocalBuilderRoute.Plan(null, s)["work"]));
            for (int i = 0; i <= 120; i++)
            {
                route.Sample(i * route.Seconds / 120, out var point, out _);
                Assert.IsTrue(plan.Plants.All(p => Math.Abs(p.X - point.X) > 1 || Math.Abs(p.Z - point.Z) > 1));
                Assert.IsTrue(plan.Meadows.All(p => Math.Abs(p.X - point.X) >= 1 || Math.Abs(p.Z - point.Z) >= 1));
            }
        }
    }
}
