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
