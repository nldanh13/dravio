using System;
using System.Linq;
using Dravio.Core.Procedural;
using NUnit.Framework;
namespace Dravio.Tests
{
    public sealed class IslandLightingPlanTests
    {
        [TestCase("Very Low", IslandShadowTier.Blob, 0, 1)]
        [TestCase("Low", IslandShadowTier.Blob, 0, 1)]
        [TestCase("Medium", IslandShadowTier.Hard, 1024, 1)]
        [TestCase("High", IslandShadowTier.Soft, 2048, 2)]
        [TestCase("Ultra", IslandShadowTier.Soft, 2048, 2)]
        [TestCase("unknown", IslandShadowTier.Blob, 0, 1)]
        public void Tier_limits(string name, IslandShadowTier tier, int map, int cascades)
        {
            var p = IslandLightingPlan.Shadows(name);
            Assert.AreEqual(tier, p.Tier); Assert.AreEqual(map, p.Resolution); Assert.AreEqual(cascades, p.Cascades);
            Assert.AreEqual(0f, IslandLightingPlan.RealtimeWeight(p, 240f));
            Assert.AreEqual(tier == IslandShadowTier.Blob ? 0f : 1f, IslandLightingPlan.RealtimeWeight(p, 28f));
        }
        [TestCase(28f)] [TestCase(64f)] [TestCase(240f)]
        public void Fog_leaves_camera_focus_clear(float distance)
        {
            Assert.Greater(IslandLightingPlan.FogStart(distance), distance);
            Assert.GreaterOrEqual(IslandLightingPlan.FogStart(distance), 140);
            Assert.GreaterOrEqual(IslandLightingPlan.FogEnd(distance) - IslandLightingPlan.FogStart(distance), 220);
        }
        [Test]
        public void Decorative_paths_are_stable_trimmed_and_avoid_other_footprints()
        {
            var a = new VisualClearance(10, 10, 2);
            var b = new VisualClearance(22, 10, 2);
            var middle = new VisualClearance(16, 10, 1);
            var clear = VisualPathLayout.Create(new[] { a, b });
            Assert.AreEqual(1, clear.Length);
            Assert.Greater(clear[0].X1, 12);
            Assert.Less(clear[0].X2, 20);
            Assert.IsTrue(clear[0].Covers(new GroundDetail(GroundDetailKind.Grass, 16, 10, 1, 0)));
            Assert.IsFalse(clear[0].Covers(new GroundDetail(GroundDetailKind.Grass, 16, 12, 1, 0)));
            var obstructed = VisualPathLayout.Create(new[] { b, middle, a });
            Assert.AreEqual(2, obstructed.Length);
            Assert.IsFalse(obstructed.Any(p => p.X1 < 15 && p.X2 > 17), "No trail through third building");
            var reordered = VisualPathLayout.Create(new[] { a, middle, b });
            CollectionAssert.AreEqual(obstructed, reordered);
            Assert.IsEmpty(VisualPathLayout.Create(new[] { a }));
            Assert.LessOrEqual(VisualPathLayout.Create(Enumerable.Range(0, 30)
                .Select(i => new VisualClearance(i % 6 * 4, i / 6 * 4, 1)).ToArray()).Length, VisualPathLayout.Limit);
        }

        [Test]
        public void Oval_stones_follow_the_building_network_without_hard_junctions_or_footprint_overlap()
        {
            // Actual demo-like HQ, gold mine, lumber mill, farm and nest.
            var footprints = new[] {
                new VisualClearance(32.5f, 32.5f, 2.5f),
                new VisualClearance(39.5f, 24.5f, 1.5f),
                new VisualClearance(22.5f, 39.5f, 1.5f),
                new VisualClearance(22.5f, 24.5f, 1.5f),
                new VisualClearance(32.5f, 40.5f, 1.5f)
            };
            var paths = VisualPathLayout.Create(footprints);
            Assert.AreEqual(footprints.Length - 1, paths.Length);
            var stones = VisualStoneLayout.Create(paths);
            CollectionAssert.AreEqual(stones, VisualStoneLayout.Create(VisualPathLayout.Create(footprints.Reverse().ToArray())));
            Assert.Greater(stones.Length, paths.Length * 2);
            Assert.Greater(stones.Select(s => s.Tone).Distinct().Count(), 1);
            Assert.Greater(stones.Select(s => s.Along).Distinct().Count(), 1);
            foreach (var s in stones)
            {
                Assert.That(s.Along, Is.GreaterThan(0f));
                Assert.That(s.Across, Is.GreaterThan(0f));
                Assert.That(s.Height, Is.InRange(.03f, .06f));
                Assert.IsTrue(paths.Any(p => {
                    float dx = p.X2-p.X1, dz = p.Z2-p.Z1;
                    float t = Math.Max(0, Math.Min(1, ((s.X-p.X1)*dx + (s.Z-p.Z1)*dz)/(dx*dx+dz*dz)));
                    float x = s.X-p.X1-t*dx, z = s.Z-p.Z1-t*dz;
                    return Math.Sqrt(x*x+z*z) + s.Radius <= VisualPath.HalfWidth + .0001;
                }), "Whole oval stays inside a previously cleared corridor");
                foreach (var b in footprints)
                    Assert.IsTrue(Math.Abs(s.X-b.X) > b.Half+s.Radius ||
                                  Math.Abs(s.Z-b.Z) > b.Half+s.Radius, "No stone under a model");
            }
            for (int i = 0; i < stones.Length; i++)
            for (int j = i+1; j < stones.Length; j++)
            {
                var a = stones[i]; var b = stones[j];
                float dx = a.X-b.X, dz = a.Z-b.Z;
                Assert.GreaterOrEqual(Math.Sqrt(dx*dx+dz*dz) + .0001, a.Radius+b.Radius, "No overlapping stones at V joins");
            }

            var mesh = new ProcMesh();
            VisualStoneLayout.AppendMesh(mesh, stones);
            Assert.AreEqual(stones.Length * VisualStoneLayout.Sides * 3, mesh.TriangleCount);
            Assert.IsFalse(mesh.Keys.Contains("trail"));
            Assert.IsTrue(mesh.Keys.Contains("stoneEdge"));
            foreach (var key in mesh.Keys)
            {
                var vertices = mesh.Parts[key];
                for (int i = 0; i < vertices.Count; i += 3)
                {
                    var a = vertices[i]; var b = vertices[i+1]; var c = vertices[i+2];
                    Assert.Greater(V3.Cross(b-a,c-a).Y, 0, "Top and bevel face up");
                    foreach (var v in new[] { a, b, c })
                    {
                        Assert.That(v.Y, Is.InRange(.012f, .06f));
                        foreach (var box in footprints)
                            Assert.IsTrue(Math.Abs(v.X-box.X) > box.Half || Math.Abs(v.Z-box.Z) > box.Half);
                    }
                }
            }
            Assert.AreEqual(V3.Zero, mesh.Offset);
            Assert.AreEqual(0f, mesh.YawDeg);
        }

        [Test]
        public void V_junction_reuses_clearance_instead_of_stacking_two_stones()
        {
            var a = new VisualPath(10, 10, 15, 14);
            var b = new VisualPath(10, 10, 15, 6);
            var first = VisualStoneLayout.Create(new[] { a });
            var second = VisualStoneLayout.Create(new[] { b });
            var joined = VisualStoneLayout.Create(new[] { a, b });
            Assert.Less(joined.Length, first.Length + second.Length, "Shared end is not drawn twice");
            Assert.Greater(joined.Length, Math.Max(first.Length, second.Length), "Both arms remain visible");
            Assert.AreEqual(first[0], joined[0]);
            for (int i = 0; i < joined.Length; i++)
            for (int j = i+1; j < joined.Length; j++)
            {
                float dx = joined[i].X-joined[j].X, dz = joined[i].Z-joined[j].Z;
                Assert.GreaterOrEqual(Math.Sqrt(dx*dx+dz*dz) + .0001, joined[i].Radius+joined[j].Radius);
            }
        }

        [Test]
        public void Short_and_dense_paths_keep_a_fixed_stone_and_triangle_budget()
        {
            Assert.IsEmpty(VisualStoneLayout.Create(Array.Empty<VisualPath>()));
            var tiny = VisualStoneLayout.Create(new[] { new VisualPath(2, 2, 2.2f, 2), new VisualPath(5, 5, 5, 5) });
            Assert.AreEqual(1, tiny.Length);
            // Long diagonal corridors across a synthetic dense layout.
            var paths = Enumerable.Range(0, 30).Select(i =>
                new VisualPath(i*3, 0, i*3+17, 17)).ToArray();
            var stones = VisualStoneLayout.Create(paths);
            Assert.Greater(stones.Length, 0);
            Assert.LessOrEqual(stones.Length, VisualPathLayout.Limit * VisualStoneLayout.MaxPerPath);
            var mesh = new ProcMesh();
            VisualStoneLayout.AppendMesh(mesh, stones);
            Assert.LessOrEqual(mesh.TriangleCount, VisualStoneLayout.TriangleLimit);
        }

        [TestCase(32)] [TestCase(64)]
        public void Decoration_is_deterministic_bounded_and_clears_visual_footprints(int span)
        {
            var a = GroundDetailLayout.Create(64, span, 20261234);
            var b = GroundDetailLayout.Create(64, span, 20261234);
            Assert.AreEqual(GroundDetailLayout.Total, a.Length);
            Assert.AreEqual(144, a.Count(x => x.Kind == GroundDetailKind.Grass));
            Assert.AreEqual(40, a.Count(x => x.Kind == GroundDetailKind.Flower));
            Assert.AreEqual(28, a.Count(x => x.Kind == GroundDetailKind.Pebble));
            var bounds = new[] { new VisualClearance(32,32,6), new VisualClearance(26,32,3) };
            int hidden = 0;
            for (int i=0; i<a.Length; i++)
            {
                Assert.AreEqual(a[i].X,b[i].X); Assert.AreEqual(a[i].Z,b[i].Z);
                Assert.That(a[i].X,Is.InRange(32-span/2f,32+span/2f));
                Assert.That(a[i].Z,Is.InRange(32-span/2f,32+span/2f));
                bool visible = GroundDetailLayout.Visible(a[i], bounds);
                if (!visible) hidden++;
                else foreach (var box in bounds) Assert.IsFalse(box.Covers(a[i]));
            }
            Assert.Greater(hidden,0); Assert.Less(hidden,a.Length);
        }
    }
}
