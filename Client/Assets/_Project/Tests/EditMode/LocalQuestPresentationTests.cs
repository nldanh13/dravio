using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalQuestPresentationTests
    {
        static SliceSnapshot.QuestRow Row(string id, string period, long progress, bool ready = true, bool claimed = false)
            => new SliceSnapshot.QuestRow { Id = id, PeriodId = period, Progress = progress, Claimable = ready, Claimed = claimed };

        [Test]
        public void Only_published_rights_appear_and_earlier_resets_lead_the_ready_group()
        {
            var s = BattleTestData.Snapshot();
            Assert.IsEmpty(LocalQuestPresentation.Build(s, Lang.Vi));
            s.Quests = new[] {
                Row("DLY_04", "day:2026-12-16", 200, claimed: true),
                Row("QST_021", "lifetime", 100),
                Row("QST_022", "lifetime", 100, ready: false),
                Row("WKL_04", "week:2026-12-14", 5),
                Row("DLY_04", "day:2026-12-17", 200)
            };
            var cards = LocalQuestPresentation.Build(s, Lang.En);
            CollectionAssert.AreEqual(new[] { "DLY_04", "WKL_04", "QST_021", null, null },
                cards.Select(c => c.Claim?.TargetId));
            Assert.AreEqual("day:2026-12-17", cards[0].Claim.PeriodId);
            Assert.AreEqual(LocalP1Block.None, cards[0].Claim.Check(s, true));
            Assert.AreEqual(LocalP1Block.NotReady, cards[0].Claim.Check(s, false));
            Assert.AreEqual("diamond", cards[1].RewardResource);
            Assert.AreEqual(LocalQuestGroup.Waiting, cards[3].Group);
            Assert.AreEqual(.5f, cards[3].Fill01);
            Assert.AreEqual(LocalQuestGroup.Claimed, cards[4].Group);
            Assert.IsNull(cards[4].RewardText);
            Assert.IsTrue(s.Quests[0].Claimed, "Sorting must leave the checkpoint intact");
            s.Revision++;
            Assert.AreEqual(LocalP1Block.StaleCheckpoint, cards[0].Claim.Check(s, true));
        }

        [Test]
        public void Localized_preview_preserves_exact_progress_and_never_unlocks_a_full_meter()
        {
            var s = BattleTestData.Snapshot();
            s.Quests = new[] { Row("QST_021", "lifetime", 100, ready: false) };
            var vi = LocalQuestPresentation.Build(s, Lang.Vi).Single();
            var en = LocalQuestPresentation.Build(s, Lang.En).Single();
            Assert.AreEqual("100 / 100", vi.Progress);
            Assert.AreEqual(1f, vi.Fill01);
            Assert.IsNull(vi.Claim);
            Assert.AreEqual("gold", vi.RewardResource);
            StringAssert.Contains("50 Vàng", vi.RewardText);
            StringAssert.Contains("25 Leader XP", en.RewardText);
            StringAssert.Contains("food", en.Goal);
            Assert.AreNotEqual(vi.Title, en.Title);
            Assert.AreEqual(100, s.Wallet.Single(w => w.Id == "gold").Amount);
        }

        [TestCase("DLY_04", "day:2026-12-17", 200, "20 Gold")]
        [TestCase("DAILY_COMPLETE_3", "day:2026-12-17", 3, "Skill Book")]
        [TestCase("WKL_01", "week:2026-12-14", 1, "5-Minute Speedup")]
        [TestCase("QST_001", "lifetime", 2, "Wind Dragon egg")]
        public void Preview_uses_reviewed_rewards_and_keeps_the_wire_period(string id, string period, long amount, string expected)
        {
            var s = BattleTestData.Snapshot();
            s.Quests = new[] { Row(id, period, amount) };
            var card = LocalQuestPresentation.Build(s, Lang.En).Single();
            StringAssert.Contains(expected, card.RewardText);
            Assert.AreEqual(period, card.Claim.PeriodId);
            Assert.AreEqual(id, card.Claim.TargetId);
        }

        [TestCase("QST_021", "lifetime", 2)]
        [TestCase("QST_021", "once", 1)]
        [TestCase("DLY_04", "day:2026-02-30", 1)]
        [TestCase("WKL_02", "week:2026-12-17", 1)]
        [TestCase("WEEKLY_MATERIALS", "week:2026-12-14", 1)]
        [TestCase("unknown", "server-period", 1)]
        public void Unknown_data_falls_back_to_reported_facts_without_losing_the_server_action(string id, string period, long version)
        {
            var s = BattleTestData.Snapshot();
            s.ConfigVersion = version;
            s.Quests = new[] { Row(id, period, 1) };
            var card = LocalQuestPresentation.Build(s, Lang.En).Single();
            Assert.AreEqual(id, card.Title);
            StringAssert.Contains("1", card.Progress);
            Assert.IsNull(card.RewardText);
            Assert.IsNull(card.Fill01);
            Assert.AreEqual(period, card.Claim.PeriodId);
            Assert.AreEqual(LocalP1Block.None, card.Claim.Check(s, true));
            s.CompletedSteps = Array.Empty<string>();
            Assert.AreEqual(LocalP1Block.NeedTutorial, card.Claim.Check(s, true));
        }
    }
}
