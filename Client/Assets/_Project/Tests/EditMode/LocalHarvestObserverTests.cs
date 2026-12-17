using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalHarvestObserverTests
    {
        static SceneDragonVM Dragon(string id) =>
            new SceneDragonVM { DragonId = id, IdleStyle = DragonIdleStyle.Playful };

        [Test]
        public void Nearest_playful_bystander_wins_with_stable_ties()
        {
            var pick = new LocalHarvestObserver();
            pick.Consider(Dragon("far"), 0, 16);
            Assert.AreEqual("far", pick.DragonId);
            pick.Consider(Dragon("b"), 3, 4);
            pick.Consider(Dragon("a"), -4, 3);
            pick.Consider(Dragon("z"), -5, 0);
            pick.Consider(Dragon("further"), 4, 4);
            Assert.AreEqual("a", pick.DragonId);
        }

        [Test]
        public void No_reaction_to_a_distant_or_invalid_position()
        {
            var pick = new LocalHarvestObserver();
            var dragon = Dragon("idle");
            pick.Consider(dragon, 0, 0);
            pick.Consider(dragon, float.NaN, 0);
            pick.Consider(dragon, 16, 1);
            pick.Consider(dragon, -12, -12);
            pick.Consider(null, 2, 1);
            pick.Consider(Dragon(""), 2, 1);
            Assert.IsNull(pick.DragonId);
        }

        [TestCase(DragonIdleStyle.Default, DragonBadge.None, false)]
        [TestCase(DragonIdleStyle.Rest, DragonBadge.None, false)]
        [TestCase(DragonIdleStyle.Hungry, DragonBadge.Hungry, false)]
        [TestCase(DragonIdleStyle.Playful, DragonBadge.Tired, false)]
        [TestCase(DragonIdleStyle.Playful, DragonBadge.Sick, false)]
        [TestCase(DragonIdleStyle.Playful, DragonBadge.None, true)]
        public void Other_activities_and_needs_take_priority(DragonIdleStyle style, DragonBadge badge, bool busy)
        {
            var pick = new LocalHarvestObserver();
            var actor = Dragon("near");
            actor.Badge = badge;
            actor.Working = busy;
            actor.IdleStyle = style;
            pick.Consider(actor, 1, 1);
            Assert.IsNull(pick.DragonId);
        }

        [Test]
        public void Starter_farm_is_visible_to_the_idle_founder_at_its_default_home()
        {
            var read = BattleTestData.Snapshot();
            var row = read.ActiveDragons[0];
            row.SpeciesId = "DRG_001";
            row.Activity = "idle";
            row.Age = "juvenile";
            row.HealthMilli = row.EnergyMilli = row.SatietyMilli = 100000;
            read.ActiveDragons = new[] { row };
            read.Buildings = new[] {
                new SliceSnapshot.BuildingRow { Id = "hq", DefinitionId = "BLD_001", X = -6, Level = 1 },
                new SliceSnapshot.BuildingRow { Id = "hut", DefinitionId = "BLD_002", Level = 1 },
                new SliceSnapshot.BuildingRow { Id = "nest", DefinitionId = "BLD_003", X = 6, Level = 1 },
                new SliceSnapshot.BuildingRow { Id = "farm", DefinitionId = "BLD_004", X = -6, Y = 6, Level = 1 }
            };
            var buildings = read.Buildings.Select(b =>
                AuthoritativeIslandProjection.TryBuilding(read, b, Lang.Vi, out var vm) ? vm : null)
                .Where(b => b != null).ToList();
            var farm = buildings.Single(b => b.BuildingId == "farm");
            var actor = AuthoritativeIslandProjection.IslandDragons(read, buildings, Lang.Vi).Single();
            var pick = new LocalHarvestObserver();
            pick.Consider(actor, farm.X + farm.Footprint * .5f - actor.X, farm.Y + farm.Footprint * .5f - actor.Z);
            Assert.AreEqual(row.Id, pick.DragonId);
            Assert.AreEqual(100000, row.SatietyMilli);
            Assert.AreEqual("idle", row.Activity);
        }
    }
}
