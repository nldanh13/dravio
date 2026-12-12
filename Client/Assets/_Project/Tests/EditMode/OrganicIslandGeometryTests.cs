using System;
using System.Linq;
using Dravio.Core.Procedural;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class OrganicIslandGeometryTests
    {
        [Test]
        public void Seed_is_deterministic_and_coast_rings_never_shrink_the_logical_square()
        {
            int size = BuildingCatalog.IslandSize;
            Assert.AreEqual(64, size);
            Assert.AreEqual(32, BuildingCatalog.UnlockedGrid);
            var a = new IslandVisualGeometry(size, 20261211);
            var b = new IslandVisualGeometry(size, 20261211);
            var other = new IslandVisualGeometry(size, 17);
            Assert.AreEqual(128, a.Shore.Length);
            bool different = false;
            var center = new V3(size / 2f, 0, size / 2f);
            float Radius(V3 p) => new V3(p.X - center.X, 0, p.Z - center.Z).Length;
            for (int i = 0; i < a.Shore.Length; i++)
            {
                Assert.AreEqual(a.Shore[i].X, b.Shore[i].X);
                Assert.AreEqual(a.Shore[i].Z, b.Shore[i].Z);
                different |= a.Shore[i].X != other.Shore[i].X;
                Assert.AreEqual(0f, a.Boundary[i].Y);
                Assert.AreEqual(0f, a.Grass[i].Y);
                Assert.Greater(Radius(a.Grass[i]), Radius(a.Boundary[i]));
                Assert.Greater(Radius(a.Cliff[i]), Radius(a.Grass[i]));
                Assert.Greater(Radius(a.Shore[i]), Radius(a.Cliff[i]));
                Assert.Greater(Radius(a.Shallows[i]), Radius(a.Shore[i]));
                Assert.Greater(Radius(a.Offshore(i, 2, 0)), Radius(a.Shore[i]));
                int j = (i + 1) % a.Shore.Length;
                // The two triangles of each projected strip face upwards,
                // including the closing segment and corners.
                var inner = a.Boundary[i]; var outer = a.Grass[i]; var next = a.Grass[j];
                Assert.Greater(V3.Cross(outer - inner, next - inner).Y, 0);
                Assert.Greater(V3.Cross(next - inner, a.Boundary[j] - inner).Y, 0);
            }
            Assert.IsTrue(different);
        }

        [Test]
        public void Meadow_blends_only_known_local_extent_and_nature_keeps_tree_clearance()
        {
            Assert.AreEqual(1f, IslandVisualGeometry.MeadowWeight(32, 32, 64, 32, 7));
            Assert.AreEqual(0f, IslandVisualGeometry.MeadowWeight(2, 2, 64, 32, 7));
            float edge = IslandVisualGeometry.MeadowWeight(16, 32, 64, 32, 7);
            Assert.That(edge, Is.InRange(.01f, .99f));
            Assert.AreEqual(.55f, IslandVisualGeometry.MeadowWeight(2, 2, 64, 0, 7));
            Assert.AreEqual(.55f, IslandVisualGeometry.MeadowWeight(32, 32, 64, 0, 7));
            var plants = NatureShapes.Scatter(64, 32, 7, organicEdge: true);
            Assert.GreaterOrEqual(plants.Count, 250);
            foreach (var p in plants)
            {
                float signed = IslandVisualGeometry.SignedEdge(p.X, p.Z, 64, 32);
                Assert.GreaterOrEqual(signed, .48f);
                if (p.Kind == NatureKind.Pine || p.Kind == NatureKind.RoundTree)
                    Assert.GreaterOrEqual(signed, .8f);
            }
            Assert.IsTrue(plants.Any(p => IslandVisualGeometry.SignedEdge(p.X, p.Z, 64, 32) < 1.25f));
            Assert.AreEqual(6f, IslandVisualGeometry.GridRadius(1));
            Assert.AreEqual(7f, IslandVisualGeometry.GridRadius(3));
            Assert.AreEqual(10f, IslandVisualGeometry.GridRadius(20));
        }
    }
}
