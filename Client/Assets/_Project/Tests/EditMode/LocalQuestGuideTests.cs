using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalQuestGuideTests
    {
        static SliceSnapshot Read()
        {
            var s = BattleTestData.Snapshot(gold: 1500);
            s.HqLevel = 1;
            s.TutorialState.StarterDragonId = BattleTestData.Dragon;
            s.ActiveDragons[0].SpeciesId = "DRG_001";
            s.Wallet.Single(w => w.Id == "food").Amount = 650;
            s.Wallet.Single(w => w.Id == "wood").Amount = 1000;
            s.Wallet.Single(w => w.Id == "stone").Amount = 600;
            s.Buildings = new[]
            {
                new SliceSnapshot.BuildingRow { Id = "hall", DefinitionId = "BLD_001", Level = 1, X = -6 },
                new SliceSnapshot.BuildingRow { Id = "nest", DefinitionId = "BLD_003", Level = 1 },
                new SliceSnapshot.BuildingRow { Id = "farm", DefinitionId = "BLD_004", Level = 1,
                    X = 6, BufferResource = "food", BufferAmount = 200 }
            };
            return s;
        }

        static SliceSnapshot.QuestRow Earned(string id, long progress, bool claimed = false) =>
            new SliceSnapshot.QuestRow { Id = id, PeriodId = "lifetime", Progress = progress,
                Claimable = !claimed, Claimed = claimed };

        static LocalQuestGuide Find(SliceSnapshot s, string trigger) =>
            LocalQuestGuide.Build(s).SingleOrDefault(g => g.Quest.Event == trigger);

        static void Target(SliceSnapshot s, string trigger, string quest, LocalQuestDestination destination, string id)
        {
            var guide = Find(s, trigger);
            Assert.NotNull(guide, trigger);
            Assert.AreEqual(quest, guide.Quest.Id);
            Assert.AreEqual(destination, guide.Destination);
            Assert.AreEqual(id, guide.TargetId);
        }

        [Test]
        public void Next_steps_never_invent_published_progress_or_rewards()
        {
            var s = Read();
            var guides = LocalQuestGuide.Build(s);
            CollectionAssert.AreEquivalent(new[] { "QST_001", "QST_011", "QST_021", "QST_031",
                "QST_041", "QST_051", "QST_061" }, guides.Select(g => g.Quest.Id));
            Assert.AreEqual(LocalQuestDestination.Collect, guides.First().Destination);
            Target(s, "hq_level", "QST_001", LocalQuestDestination.Upgrade, "hall");
            Target(s, "collect_food", "QST_021", LocalQuestDestination.Collect, "farm");
            Target(s, "collect_wood", "QST_031", LocalQuestDestination.Build, "BLD_005");
            Target(s, "collect_stone", "QST_041", LocalQuestDestination.Build, "BLD_006");
            Target(s, "collect_gold", "QST_011", LocalQuestDestination.Build, "BLD_007");
            Assert.IsEmpty(s.Quests);
            Assert.IsEmpty(LocalQuestPresentation.Build(s, Lang.Vi));
            Assert.IsEmpty(s.Jobs);
            Assert.AreEqual(1500, s.Wallet.Single(w => w.Id == "gold").Amount);
            Assert.AreEqual(200, s.Buildings[2].BufferAmount);
        }

        [Test]
        public void Only_a_claimed_predecessor_reveals_the_next_lifetime_goal()
        {
            var s = Read();
            s.Quests = new[] { Earned("QST_021", 100), Earned("DLY_04", 200) };
            s.Quests[1].PeriodId = "day:2026-12-17";
            Assert.IsNull(Find(s, "collect_food"));
            Assert.AreEqual(2, LocalQuestPresentation.Build(s, Lang.En).Count(c => c.Claim != null));
            s.Quests[0] = Earned("QST_021", 100, true);
            Target(s, "collect_food", "QST_022", LocalQuestDestination.Collect, "farm");
            var pending = Earned("QST_022", 123);
            pending.Claimable = false;
            s.Quests = new[] { pending, s.Quests[0] };
            Target(s, "collect_food", "QST_022", LocalQuestDestination.Collect, "farm");
            Assert.AreEqual(123, pending.Progress);
            pending.Progress = 200;
            Assert.IsNull(Find(s, "collect_food"), "A full meter cannot imply a claim or another task");
            pending.Claimed = true;
            Target(s, "collect_food", "QST_023", LocalQuestDestination.Collect, "farm");
        }

        [Test]
        public void Published_partial_lifetime_cards_match_guides_by_wire_identity_without_granting_claims()
        {
            var s = Read();
            s.Quests = new[]
            {
                Earned("QST_021", 100, true), Earned("QST_022", 200, true),
                new SliceSnapshot.QuestRow { Id = "QST_023", PeriodId = "lifetime", Progress = 215 },
                new SliceSnapshot.QuestRow { Id = "QST_031", PeriodId = "lifetime", Progress = 0 }
            };
            var guides = LocalQuestGuide.Build(s);
            foreach (var language in new[] { Lang.Vi, Lang.En })
            {
                var cards = LocalQuestPresentation.Build(s, language).Where(c => c.Group == LocalQuestGroup.Waiting).ToArray();
                Assert.AreEqual(2, cards.Length);
                foreach (var card in cards)
                {
                    Assert.AreEqual("lifetime", card.PeriodId);
                    Assert.IsNull(card.Claim);
                    var quest = guides.Single(g => g.Quest.Id == card.QuestId).Quest;
                    Assert.AreEqual(quest.Name.Value.Get(language), card.Title);
                }
                Assert.AreEqual("215 / 400", cards[0].Progress);
                Assert.AreEqual("0 / 100", cards[1].Progress);
            }
        }

        [Test]
        public void Malformed_or_gapped_history_hides_only_the_affected_chain()
        {
            var s = Read();
            void Hidden(params SliceSnapshot.QuestRow[] rows)
            {
                s.Quests = rows;
                Assert.IsNull(Find(s, "collect_food"));
                Assert.NotNull(Find(s, "feed_food"));
            }
            Hidden(Earned("QST_022", 200, true));
            Hidden(Earned("QST_021", 99, true));
            Hidden(Earned("QST_021", 100, true), Earned("QST_021", 100, true));
            Hidden(new SliceSnapshot.QuestRow { Id = "QST_021", PeriodId = "week:2026-12-14" });
        }

        [Test]
        public void Harvest_targets_the_fullest_matching_buffer_and_does_not_build_an_empty_farms_duplicate()
        {
            var s = Read();
            s.HqLevel = 10;
            s.Buildings[0].Level = 10;
            s.Buildings = s.Buildings.Append(new SliceSnapshot.BuildingRow { Id = "farm2", Level = 2,
                DefinitionId = "BLD_004", X = 10, BufferResource = "food", BufferAmount = 1779 }).ToArray();
            Target(s, "collect_food", "QST_021", LocalQuestDestination.Collect, "farm2");
            s.Buildings[3].BufferResource = "stone";
            Target(s, "collect_food", "QST_021", LocalQuestDestination.Collect, "farm");
            s.Buildings[2].BufferAmount = 0;
            Assert.IsNull(Find(s, "collect_food"));
        }

        [Test]
        public void Feed_only_opens_the_idle_starter_with_unreserved_food()
        {
            var s = Read();
            Target(s, "feed_food", "QST_051", LocalQuestDestination.Feed, BattleTestData.Dragon);
            s.ActiveDragons[0].Activity = "working";
            Assert.IsNull(Find(s, "feed_food"));
            s.ActiveDragons[0].Activity = "idle";
            s.TutorialState.StarterDragonId = "someone-else";
            Assert.IsNull(Find(s, "feed_food"));
            s.TutorialState.StarterDragonId = BattleTestData.Dragon;
            s.Wallet.Single(w => w.Id == "food").Reserved = 650;
            Assert.IsNull(Find(s, "feed_food"));
        }

        [Test]
        public void A_job_is_inspected_by_job_id_and_unpublished_sites_do_not_gain_build_quotes()
        {
            var s = Read();
            s.Jobs = new[]
            {
                new SliceSnapshot.JobRow { Id = "upgrade", Kind = "build", State = "started", TargetId = "hall",
                    HasEndAt = true, EndAtMilliseconds = s.AsOfMilliseconds + 5000 },
                new SliceSnapshot.JobRow { Id = "construction", Kind = "build", State = "started", TargetId = "new",
                    HasEndAt = true, EndAtMilliseconds = s.AsOfMilliseconds - 5000 }
            };
            Target(s, "build_steps", "QST_061", LocalQuestDestination.Jobs, "construction");
            Target(s, "hq_level", "QST_001", LocalQuestDestination.Jobs, "upgrade");
            Assert.IsNull(Find(s, "collect_gold"));
            s.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            s.HqLevel = 2;
            s.Buildings[0].Level = 2;
            Assert.IsNull(Find(s, "hq_level"), "Wait for publication and claim before suggesting another upgrade");
            s.Quests = new[] { Earned("QST_001", 2, true) };
            Target(s, "hq_level", "QST_002", LocalQuestDestination.Upgrade, "hall");
        }

        [Test]
        public void Unaffordable_builds_and_upgrades_are_not_shortcuts()
        {
            var s = Read();
            foreach (var wallet in s.Wallet) wallet.Reserved = wallet.Amount;
            Assert.AreEqual("farm", LocalQuestGuide.Build(s).Single().TargetId);
        }

        [Test]
        public void Unsupported_or_ambiguous_snapshots_expose_no_guides()
        {
            Assert.IsEmpty(LocalQuestGuide.Build(null));
            void Hidden(Action<SliceSnapshot> change)
            {
                var s = Read();
                change(s);
                Assert.IsEmpty(LocalQuestGuide.Build(s));
            }
            Hidden(s => s.ConfigVersion = 2);
            Hidden(s => s.ServerReady = false);
            Hidden(s => s.CompletedSteps = new string[10]);
            Hidden(s => s.Quests = null);
            Hidden(s => s.Buildings[2].Id = "hall");
            Hidden(s => s.HqLevel = 4);
            Hidden(s => s.Wallet[2].Id = "food");
        }
    }
}
