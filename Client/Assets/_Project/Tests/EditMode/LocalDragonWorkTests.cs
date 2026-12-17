using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalDragonWorkTests
    {
        static SliceSnapshot Read()
        {
            var s = BattleTestData.Snapshot();
            var dragon = s.ActiveDragons[0];
            dragon.SpeciesId = "DRG_001";
            dragon.Age = "juvenile";
            dragon.Level = 2;
            dragon.EnergyMilli = dragon.SatietyMilli = 100000;
            s.Buildings = new[] {
                new SliceSnapshot.BuildingRow { Id = "farm", DefinitionId = "BLD_004", Level = 1,
                    BufferResource = "food", BufferAmount = 200 }
            };
            return s;
        }

        [TestCase("DRG_001", "baby", 3, 150)]
        [TestCase("DRG_001", "juvenile", 3, 225)]
        [TestCase("DRG_001", "adult", 3, 300)]
        [TestCase("DRG_003", "adult", 4, 400)]
        public void Species_and_age_reference_is_independent_of_skill_slots_and_wallet(string species, string age,
            int stars, int permille)
        {
            var s = Read();
            var d = s.ActiveDragons[0];
            d.SpeciesId = species;
            d.Age = age;
            d.EquippedSkillIds = new[] { "SKL_006" };
            var work = LocalDragonWork.Inspect(s, d);
            Assert.AreEqual(stars, work.Stars);
            Assert.AreEqual(permille, work.BonusPermille);
            Assert.AreEqual(WorkPreviewBlock.None, work.At(LocalProductionOverview.Build(s).Single()));
            Assert.AreEqual(180, LocalProductionPresentation.Build(s, s.Buildings[0]).BasePerHour);
            Assert.AreEqual(200, s.Buildings[0].BufferAmount);
            Assert.AreEqual(0, s.Wallet.Single(w => w.Id == "food").Amount);
            Assert.AreEqual("idle", d.Activity);
            Assert.AreEqual(100000, d.EnergyMilli);
            Assert.IsEmpty(s.Jobs);
        }

        [Test]
        public void Starter_potential_uses_local_decimal_separator()
        {
            var read = Read();
            var profile = LocalDragonWork.Inspect(read, read.ActiveDragons[0]);
            StringAssert.Contains("+22,5%", profile.Potential(Lang.Vi));
            StringAssert.Contains("+22.5%", profile.Potential(Lang.En));
        }

        [TestCase(25000, 20000, WorkPreviewBlock.None)]
        [TestCase(24999, 100000, WorkPreviewBlock.Hungry)]
        [TestCase(100000, 19999, WorkPreviewBlock.Tired)]
        [TestCase(9999, 0, WorkPreviewBlock.Hungry)]
        [TestCase(50000, 39999, WorkPreviewBlock.None)]
        public void Check_milli_values_before_formatting_and_keep_battle_gates_separate(int satiety, int energy, WorkPreviewBlock expected)
        {
            var s = Read();
            var d = s.ActiveDragons[0];
            d.SatietyMilli = satiety;
            d.EnergyMilli = energy;
            d.HealthMilli = 39000;
            Assert.AreEqual(expected, LocalDragonWork.Inspect(s, d).Block);
            var vitals = LocalDragonWork.Vitals(d, Lang.Vi);
            if (satiety == 24999) StringAssert.Contains("<25%", vitals);
            if (energy == 19999) StringAssert.Contains("<20%", vitals);
            d.Activity = "battle_reserved";
            Assert.AreEqual(WorkPreviewBlock.Busy, LocalDragonWork.Inspect(s, d).Block);
        }

        [Test]
        public void Full_and_upgrading_sites_still_allow_a_separate_normal_harvest()
        {
            var s = Read();
            var profile = LocalDragonWork.Inspect(s, s.ActiveDragons[0]);
            s.Buildings[0].BufferAmount = 1440;
            Assert.AreEqual(WorkPreviewBlock.Full, profile.At(LocalProductionOverview.Build(s).Single()));
            s.Jobs = new[] { new SliceSnapshot.JobRow { Kind = "build", TargetId = "farm", State = "started" } };
            Assert.AreEqual(WorkPreviewBlock.Upgrading, profile.At(LocalProductionOverview.Build(s).Single()));
            var collect = LocalP1Command.At(s, LocalP1Action.CollectBuilding, "farm");
            Assert.AreEqual(LocalP1Block.None, collect.Check(s, true));
            Assert.AreEqual("building.collect", collect.Endpoint);
            s.Revision++;
            Assert.AreEqual(LocalP1Block.StaleCheckpoint, collect.Check(s, true));
        }

        [Test]
        public void Unknown_or_stale_data_never_yields_a_species_estimate()
        {
            var s = Read();
            var d = s.ActiveDragons[0];
            Assert.IsNull(LocalDragonWork.Inspect(Read(), d));
            d.EnergyMilli = 100001;
            Assert.IsNull(LocalDragonWork.Inspect(s, d));
            d.EnergyMilli = 40000;
            d.Age = "unknown";
            Assert.IsNull(LocalDragonWork.Inspect(s, d));
            d.Age = "adult";
            d.SpeciesId = "DRG_999";
            Assert.IsNull(LocalDragonWork.Inspect(s, d));
            d.SpeciesId = "DRG_001";
            s.ConfigVersion = 2;
            Assert.IsNull(LocalDragonWork.Inspect(s, d));
            s.ConfigVersion = 1;
            s.ServerReady = false;
            Assert.IsNull(LocalDragonWork.Inspect(s, d));
            s.ServerReady = true;
            s.CompletedSteps = Array.Empty<string>();
            Assert.IsNull(LocalDragonWork.Inspect(s, d));
        }
    }
}
