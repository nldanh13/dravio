using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalBuilderRouteTests
    {
        static SliceSnapshot.BuildingRow Site(string id, string def, int x, int y, int angle = 0) =>
            new SliceSnapshot.BuildingRow { Id = id, DefinitionId = def, X = x, Y = y, Rotation = angle, Level = 1 };

        static SliceSnapshot Read(bool busy) => new SliceSnapshot {
            Uid = "player", Epoch = 1, ConfigVersion = 1, Revision = busy ? 2 : 1, ServerReady = true,
            CompletedSteps = new string[11],
            Buildings = new[] { Site("hut", "BLD_002", 0, 0), Site("hq", "BLD_001", -6, 0) },
            Jobs = busy ? new[] { Job("upgrade", "hq") } : Array.Empty<SliceSnapshot.JobRow>()
        };

        static SliceSnapshot.JobRow Job(string id, string target) =>
            new SliceSnapshot.JobRow { Id = id, Kind = "build", State = "started", TargetId = target };

        [Test]
        public void Only_a_new_job_in_a_continuous_read_can_start_a_walk()
        {
            var before = Read(false);
            var next = Read(true);
            var first = LocalBuilderRoute.Plan(before, next)["hq"];
            Assert.IsTrue(first.Depart);
            Assert.IsFalse(LocalBuilderRoute.Plan(null, next)["hq"].Depart);
            Assert.IsFalse(LocalBuilderRoute.Plan(next, next)["hq"].Depart);
            next.Revision++;
            var rebind = LocalBuilderRoute.Plan(Read(true), next)["hq"];
            Assert.IsFalse(rebind.Depart);
            Assert.IsTrue(first.SameWalk(rebind));
            next.Epoch++;
            Assert.IsFalse(first.SameWalk(LocalBuilderRoute.Plan(Read(true), next)["hq"]));
            next.Epoch--;
            next.Buildings[1].Rotation = 90;
            Assert.IsFalse(first.SameWalk(LocalBuilderRoute.Plan(Read(true), next)["hq"]));
            next.Buildings[1].Rotation = 0;
            next.Jobs[0].Id = "upgrade-2";
            Assert.IsFalse(first.SameWalk(LocalBuilderRoute.Plan(Read(true), next)["hq"]));
            before.Epoch++;
            Assert.IsFalse(LocalBuilderRoute.Plan(before, next)["hq"].Depart);
            before = Read(false);
            before.Uid = "other";
            Assert.IsFalse(LocalBuilderRoute.Plan(before, next)["hq"].Depart);
            before = Read(false);
            before.ServerReady = false;
            Assert.IsFalse(LocalBuilderRoute.Plan(before, next)["hq"].Depart);
        }

        [Test]
        public void Unpublished_reservations_or_missing_geometry_never_produce_a_route()
        {
            var next = Read(true);
            next.Jobs = next.Jobs.Append(Job("new", "invisible")).ToArray();
            Assert.IsNull(LocalBuilderRoute.Plan(Read(false), next));
            next = Read(true); next.Jobs[0].State = "pending";
            Assert.IsNull(LocalBuilderRoute.Plan(Read(false), next));
            next = Read(true); next.Buildings = next.Buildings.Skip(1).ToArray();
            Assert.IsNull(LocalBuilderRoute.Plan(Read(false), next));
            next = Read(true); next.Buildings[1].X = 15;
            Assert.IsNull(LocalBuilderRoute.Plan(Read(false), next));
            next = Read(true); next.CompletedSteps = new string[10];
            Assert.IsNull(LocalBuilderRoute.Plan(Read(false), next));
            next = Read(true); next.ServerReady = false;
            Assert.IsNull(LocalBuilderRoute.Plan(Read(false), next));
        }

        [TestCase(-6, 0, 0)]
        [TestCase(-16, -16, 90)]
        [TestCase(11, 11, 180)]
        [TestCase(7, -10, 270)]
        public void Travel_stays_on_free_cells_and_finishes_beside_the_target(int x, int y, int angle)
        {
            var before = Read(false);
            var next = Read(true);
            foreach (var s in new[] { before, next })
                s.Buildings = new[] { s.Buildings[0], Site("hq", "BLD_001", x, y, angle), Site("farm", "BLD_004", -4, -3) };
            var route = LocalBuilderRoute.Plan(before, next)["hq"];
            Assert.IsTrue(route.Depart);
            Assert.That(route.Seconds, Is.InRange(.5f, 3f));
            const int origin = BuildingCatalog.IslandSize / 2;
            for (int frame = 0; frame <= route.Seconds * 60; frame++)
            {
                float scale = route.Sample(frame / 60f, out var point, out var forward);
                Assert.That(scale, Is.InRange(0f, 1f));
                Assert.That(forward.X * forward.Z, Is.EqualTo(0), "four-way movement");
                float px = point.X - origin, py = point.Z - origin;
                Assert.That(px, Is.InRange(-15.5f, 15.5f));
                Assert.That(py, Is.InRange(-15.5f, 15.5f));
                foreach (var row in next.Buildings)
                {
                    LocalBuildPlacement.TryFootprint(row.DefinitionId, out int size);
                    Assert.IsFalse(px > row.X - .5f && px < row.X + size + .5f &&
                        py > row.Y - .5f && py < row.Y + size + .5f, "walk crossed " + row.Id);
                }
            }
            Assert.AreEqual(1f, route.Sample(10f, out var end, out _));
            Assert.AreEqual(route.Destination, end);
            Assert.AreEqual(3f, Math.Max(Math.Abs(end.X - origin - x - 2.5f), Math.Abs(end.Z - origin - y - 2.5f)));
        }

        [Test]
        public void Two_upgrades_use_distinct_work_spots_and_reordering_keeps_both_stable()
        {
            var before = Read(false);
            var next = Read(true);
            foreach (var s in new[] { before, next })
                s.Buildings = s.Buildings.Append(Site("farm", "BLD_004", -6, -4)).ToArray();
            next.Jobs = next.Jobs.Append(Job("farm-upgrade", "farm")).ToArray();
            var routes = LocalBuilderRoute.Plan(before, next);
            Assert.AreEqual(2, routes.Count);
            Assert.AreNotEqual(routes["hq"].Destination, routes["farm"].Destination);
            Array.Reverse(next.Buildings);
            Array.Reverse(next.Jobs);
            var rebound = LocalBuilderRoute.Plan(before, next);
            foreach (var route in routes) Assert.IsTrue(route.Value.SameWalk(rebound[route.Key]));
        }

        [Test]
        public void Split_builder_reuses_the_static_mesh_triangle_budget()
        {
            int count = CharacterShapes.BuilderTorso().TriangleCount + CharacterShapes.BuilderArm(false).TriangleCount +
                CharacterShapes.BuilderArm(true).TriangleCount + 2 * CharacterShapes.BuilderLeg().TriangleCount +
                CharacterShapes.BuilderTool().TriangleCount;
            Assert.AreEqual(CharacterShapes.Builder().TriangleCount, count);
        }
    }
}
