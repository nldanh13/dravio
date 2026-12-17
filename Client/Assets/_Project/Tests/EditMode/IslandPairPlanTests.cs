using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;
using Dragon = Dravio.Core.Network.SliceSnapshot.DragonRow;

namespace Dravio.Tests
{
    public sealed class IslandPairPlanTests
    {
        static Dragon Adult(string id, string species) => new Dragon
        {
            Id = id, SpeciesId = species, Age = "adult", Activity = "idle", Level = 1,
            SatietyMilli = 50000, EnergyMilli = 40000, HealthMilli = 80000,
            EquippedSkillIds = Array.Empty<string>()
        };

        static SliceSnapshot Read(params Dragon[] dragons)
        {
            var read = BattleTestData.Snapshot();
            read.ActiveDragons = dragons;
            read.OwnedCount = dragons.Length;
            return read;
        }

        [Test]
        public void Visible_checks_use_exact_milli_thresholds_and_identify_unavailable_data()
        {
            var a = Adult("a", "DRG_001");
            var b = Adult("b", "DRG_002");
            Assert.AreEqual(IslandPairIssue.None, IslandPairPlan.Check(a, b));
            Assert.AreEqual(IslandPairIssue.Missing, IslandPairPlan.Check(null, b));
            Assert.AreEqual(IslandPairIssue.Same, IslandPairPlan.Check(a, Adult("a", "DRG_002")));
            Assert.AreEqual(IslandPairIssue.Family, IslandPairPlan.Check(a, Adult("x", "DRG_021")));
            b.HealthMilli--;
            Assert.AreEqual(IslandPairIssue.Health, IslandPairPlan.Check(a, b));
            b.EnergyMilli--;
            Assert.AreEqual(IslandPairIssue.Tired, IslandPairPlan.Check(a, b));
            b.SatietyMilli--;
            Assert.AreEqual(IslandPairIssue.Hungry, IslandPairPlan.Check(a, b));
            b.Activity = "battle_reserved";
            Assert.AreEqual(IslandPairIssue.Busy, IslandPairPlan.Check(a, b));
            b.Age = "juvenile";
            Assert.AreEqual(IslandPairIssue.Age, IslandPairPlan.Check(a, b));
            b.HealthMilli = 100001;
            Assert.AreEqual(IslandPairIssue.Unknown, IslandPairPlan.Check(a, b));
            Assert.AreEqual(IslandPairIssue.Unknown, IslandPairPlan.Check(Adult("x", "DRG_NONE")));
        }

        [Test]
        public void Juveniles_and_babies_can_be_compared_but_never_appear_ready()
        {
            var a = Adult("a", "DRG_001");
            var b = Adult("b", "DRG_002");
            a.Age = "juvenile";
            b.Age = "baby";
            var plan = new IslandPairPlan();
            plan.Reconcile(Read(a, b, Adult("c", "DRG_002"), Adult("d", "DRG_006")));
            Assert.IsFalse(plan.Pick(null));
            Assert.IsFalse(plan.Pick("outside"));
            Assert.IsTrue(plan.Pick("a"));
            Assert.IsTrue(plan.Pick("b"));
            Assert.AreEqual(IslandPairIssue.Age, plan.Issue);
            CollectionAssert.AreEqual(new[] { ("DRG_001", 5000), ("DRG_002", 5000) }, plan.Outcomes);
            Assert.IsFalse(plan.Pick("d"));
            Assert.AreEqual("b", plan.B.Id);
            Assert.IsTrue(plan.Pick("a"));
            Assert.AreEqual("b", plan.A.Id);
            Assert.IsNull(plan.B);
            Assert.IsEmpty(plan.Outcomes);
            Assert.IsTrue(plan.Pick("c"));
            CollectionAssert.AreEqual(new[] { ("DRG_002", 10000) }, plan.Outcomes);
            Assert.IsTrue(plan.Pick("a"));
            Assert.AreEqual("a", plan.B.Id);
            Assert.IsTrue(plan.Pick("a"));
            Assert.AreEqual(IslandPairIssue.Missing, plan.Issue);
            Assert.AreEqual("baby", b.Age);
        }

        [Test]
        public void Every_same_family_pair_uses_the_bidirectional_catalog_and_no_hybrid_table()
        {
            var plan = new IslandPairPlan();
            var all = SpeciesCatalog.P1.All;
            int tables = 0;
            foreach (var a in all)
            foreach (var b in all)
            {
                plan.Clear();
                plan.Reconcile(Read(Adult("a", a.Id), Adult("b", b.Id)));
                Assert.IsTrue(plan.Pick("a"));
                if (a.FamilyId != b.FamilyId)
                {
                    Assert.IsFalse(plan.Pick("b"));
                    Assert.IsEmpty(plan.Outcomes);
                    continue;
                }
                Assert.IsTrue(plan.Pick("b"));
                CollectionAssert.AreEqual(BreedCatalog.P1.Outcomes(b.Id, a.Id), plan.Outcomes);
                Assert.AreEqual(10000, plan.Outcomes.Sum(o => o.bp));
                if (string.CompareOrdinal(a.Id, b.Id) <= 0) ++tables;
            }
            Assert.AreEqual(90, tables);
        }

        [Test]
        public void Suggest_prefers_two_ready_members_or_respects_the_pinned_dragon()
        {
            var young = Adult("a", "DRG_001");
            young.Age = "baby";
            var plan = new IslandPairPlan();
            plan.Reconcile(Read(young, Adult("b", "DRG_002"), Adult("c", "DRG_003"), Adult("d", "DRG_021")));
            Assert.IsTrue(plan.Suggest());
            Assert.AreEqual("b", plan.A.Id);
            Assert.AreEqual("c", plan.B.Id);
            plan.Clear();
            Assert.IsTrue(plan.Pick("a"));
            Assert.IsTrue(plan.Suggest());
            Assert.AreEqual("a", plan.A.Id);
            Assert.AreEqual("b", plan.B.Id);
            Assert.AreEqual(IslandPairIssue.Age, plan.Issue);
            plan.Clear();
            Assert.IsTrue(plan.Pick("d"));
            Assert.IsFalse(plan.Suggest());
            Assert.AreEqual("d", plan.A.Id);
            Assert.IsNull(plan.B);
        }

        [Test]
        public void Refresh_rebinds_ids_drops_absent_dragons_and_fences_other_sessions()
        {
            var plan = new IslandPairPlan();
            plan.Reconcile(Read(Adult("a", "DRG_001"), Adult("b", "DRG_002")));
            Assert.IsTrue(plan.Suggest());
            var changed = Read(Adult("b", "DRG_002"), Adult("a", "DRG_001"));
            changed.Revision++;
            changed.ActiveDragons[1].Activity = "assigned";
            plan.Reconcile(changed);
            Assert.AreEqual("a", plan.A.Id);
            Assert.AreEqual(IslandPairIssue.Busy, plan.Issue);
            changed.ActiveDragons = changed.ActiveDragons.Take(1).ToArray();
            changed.PreservedCount++;
            plan.Reconcile(changed);
            Assert.AreEqual("b", plan.A.Id);
            Assert.IsNull(plan.B);
            Assert.IsEmpty(plan.Outcomes);
            Assert.IsFalse(plan.Pick("a"));
            changed.Epoch++;
            plan.Reconcile(changed);
            Assert.IsNull(plan.A);
            Assert.IsTrue(plan.Pick("b"));
            changed.Uid = Guid.NewGuid().ToString("D");
            plan.Reconcile(changed);
            Assert.IsNull(plan.A);
            changed.ConfigVersion++;
            plan.Reconcile(changed);
            Assert.IsEmpty(plan.Dragons);
            Assert.IsEmpty(plan.Species());
            plan.Reconcile(null);
            Assert.IsFalse(plan.Suggest());
        }

        [Test]
        public void A_refresh_can_remove_a_species_disclosure_or_make_a_candidate_unknown()
        {
            var plan = new IslandPairPlan();
            plan.Reconcile(Read(Adult("a", "DRG_001"), Adult("b", "DRG_002")));
            Assert.IsTrue(plan.Suggest());
            var next = Read(Adult("a", "unrecognized"), Adult("b", "DRG_002"));
            next.Revision++;
            plan.Reconcile(next);
            Assert.IsFalse(plan.Pick("a"));
            Assert.IsFalse(plan.Suggest());
            Assert.IsEmpty(plan.Outcomes);
            Assert.AreEqual("b", plan.A.Id);
            Assert.IsNull(plan.B);
            Assert.IsNull(plan.Species().Single(c => c.SpeciesId == "DRG_001").Def);
            next.ServerReady = false;
            plan.Reconcile(next);
            Assert.IsEmpty(plan.Species());
            Assert.IsEmpty(plan.Dragons);
            Assert.IsNull(plan.A);
        }

        [Test]
        public void Cards_show_only_named_eggs_and_active_species_with_local_reward_sources()
        {
            var read = Read(Adult("a", "DRG_001"), Adult("b", "DRG_001"));
            read.Eggs = new[] { new SliceSnapshot.EggRow { Id = "x", SpeciesId = "DRG_002" },
                new SliceSnapshot.EggRow { Id = "y", SpeciesId = "DRG_002" }, new SliceSnapshot.EggRow { Id = "z" } };
            read.Quests = new[] {
                new SliceSnapshot.QuestRow { Id = "QST_001", PeriodId = "lifetime", Claimed = true },
                new SliceSnapshot.QuestRow { Id = "QST_002", PeriodId = "lifetime", Claimable = true },
                new SliceSnapshot.QuestRow { Id = "QST_003", PeriodId = "other", Claimable = true }
            };
            var plan = new IslandPairPlan();
            plan.Reconcile(read);
            var cards = plan.Species().ToDictionary(c => c.SpeciesId);
            Assert.AreEqual(30, cards.Count);
            Assert.AreEqual(5, plan.Species("FAM_001").Count());
            Assert.IsEmpty(plan.Species("unknown"));
            Assert.AreEqual(2, cards.Values.Count(c => c.Known));
            Assert.AreEqual("a", cards["DRG_001"].DragonId);
            Assert.AreEqual(2, cards["DRG_001"].ActiveCount);
            Assert.AreEqual("x", cards["DRG_002"].EggId);
            Assert.AreEqual(2, cards["DRG_002"].EggCount);
            Assert.AreEqual("DRG_002", cards["DRG_002"].Def.Id);
            Assert.IsNull(cards["DRG_003"].Def);
            CollectionAssert.AreEquivalent(new[] { "PVE_001", "PVE_002", "PVE_003", "PVE_004" },
                cards.Values.Select(c => c.StageId).Where(id => id != null));
            Assert.AreEqual(2, cards["DRG_004"].RequiredHq);
            Assert.AreEqual("QST_001", cards["DRG_021"].QuestId);
            Assert.IsTrue(cards["DRG_021"].QuestClaimed);
            Assert.IsNull(cards["DRG_021"].Def, "A claimed quest is not an active-roster read");
            Assert.AreEqual(3, cards["DRG_022"].RequiredHq);
            Assert.IsTrue(cards["DRG_022"].QuestVisible && cards["DRG_022"].QuestClaimable);
            Assert.IsFalse(cards["DRG_023"].QuestVisible || cards["DRG_023"].QuestClaimable);
        }
    }
}
