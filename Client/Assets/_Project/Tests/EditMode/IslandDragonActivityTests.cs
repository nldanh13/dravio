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
    public sealed class IslandDragonActivityTests
    {
        [TestCase(40000, 25000, 20000, DragonIdleStyle.Playful, DragonBadge.None)]
        [TestCase(40000, 24999, 20000, DragonIdleStyle.Hungry, DragonBadge.Hungry)]
        [TestCase(40000, 10000, 20000, DragonIdleStyle.Hungry, DragonBadge.Hungry)]
        [TestCase(40000, 9999, 20000, DragonIdleStyle.Rest, DragonBadge.Hungry)]
        [TestCase(40000, 25000, 19999, DragonIdleStyle.Rest, DragonBadge.None)]
        [TestCase(40000, 25000, 0, DragonIdleStyle.Rest, DragonBadge.Tired)]
        [TestCase(40000, 24999, 0, DragonIdleStyle.Rest, DragonBadge.Hungry)]
        [TestCase(39999, 24999, 100000, DragonIdleStyle.Rest, DragonBadge.Sick)]
        public void Only_the_island_pose_tracks_verified_biology(int health, int satiety, int energy,
            DragonIdleStyle style, DragonBadge badge)
        {
            var snapshot = BattleTestData.Snapshot();
            var row = snapshot.ActiveDragons.Single();
            row.SpeciesId = "DRG_001";
            row.HealthMilli = health;
            row.SatietyMilli = satiety;
            row.EnergyMilli = energy;
            var hq = new SliceSnapshot.BuildingRow { Id = "hq", DefinitionId = "BLD_001", X = -6, Level = 1 };
            snapshot.Buildings = new[] { hq };
            Assert.IsTrue(AuthoritativeIslandProjection.TryBuilding(snapshot, hq, Lang.Vi, out var home));
            var buildings = new List<SceneBuildingVM> { home };
            var actor = AuthoritativeIslandProjection.IslandDragons(snapshot, buildings, Lang.Vi).Single();
            Assert.AreEqual(style, actor.IdleStyle);
            Assert.AreEqual(badge, actor.Badge);
            Assert.IsTrue(AuthoritativeIslandProjection.TryDragonPreview(snapshot, row, out var preview));
            Assert.AreEqual(DragonIdleStyle.Default, preview.IdleStyle);
            Assert.AreEqual((health, satiety, energy), (row.HealthMilli, row.SatietyMilli, row.EnergyMilli));
            row.Activity = "working";
            Assert.IsEmpty(AuthoritativeIslandProjection.IslandDragons(snapshot, buildings, Lang.Vi));
        }

        [Test]
        public void The_poseable_model_keeps_the_original_anchors_and_all_geometry_at_rest()
        {
            foreach (var family in DragonShapes.Families)
            for (int age = 0; age <= 2; age++)
            {
                var model = DragonShapes.Build(family, age, poseableHead: true);
                var original = DragonShapes.Build(family, age);
                Assert.IsNull(original.Head);
                Assert.IsNull(original.Jaw);
                Assert.AreEqual(original.HeadTop, model.HeadTop);
                Assert.AreEqual(original.Middle, model.Middle);
                Assert.AreEqual(original.Body.TriangleCount,
                    model.Body.TriangleCount + model.Head.TriangleCount + model.Jaw.TriangleCount);
                Assert.IsFalse(model.Body.Parts.ContainsKey("eye"));
                Assert.IsTrue(model.Head.Parts.ContainsKey("eye"));
                Assert.IsTrue(model.Jaw.Parts.ContainsKey("belly"));
                Assert.IsTrue(model.HeadPivot.Y > model.Middle.Y);
                Assert.IsTrue(model.JawPivot.Z > 0);
                foreach (var part in new[] { (model.Head, model.HeadPivot), (model.Jaw, model.HeadPivot + model.JawPivot) })
                foreach (var color in part.Item1.Keys)
                {
                    var body = original.Body.Parts[color];
                    foreach (var vertex in part.Item1.Parts[color])
                        Assert.IsTrue(body.Any(p => (p - vertex - part.Item2).Length < 0.00001f), family);
                }
            }
        }
    }
}
