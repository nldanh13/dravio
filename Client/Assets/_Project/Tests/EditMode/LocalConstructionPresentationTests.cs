using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalConstructionPresentationTests
    {
        static SliceSnapshot Snapshot()
        {
            var s = BattleTestData.Snapshot(gold: 300);
            s.HqLevel = 1;
            s.Buildings = new[] {
                new SliceSnapshot.BuildingRow { Id = "hq", DefinitionId = "BLD_001", Level = 1 },
                new SliceSnapshot.BuildingRow { Id = "farm", DefinitionId = "BLD_004", Level = 1, BufferResource = "food" }
            };
            return s;
        }

        [TestCase("-32", -32)]
        [TestCase("−32", -32)]
        [TestCase(" +31 ", 31)]
        [TestCase("0", 0)]
        public void Numeric_input_preserves_signed_server_coordinates(string text, int expected)
        {
            Assert.IsTrue(LocalConstructionPresentation.Coordinate(text, out var value));
            Assert.AreEqual(expected, value);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("-33")]
        [TestCase("32")]
        [TestCase("1.5")]
        [TestCase("1,000")]
        [TestCase("1e1")]
        [TestCase("--2")]
        [TestCase("99999999999999999")]
        public void Invalid_position_never_produces_a_command_or_clamps_to_another_cell(string text)
        {
            var s = Snapshot();
            Assert.AreEqual(LocalBuildInput.InvalidX, LocalConstructionPresentation.Draft(s, "BLD_005", text, "0", 0, out var command));
            Assert.IsNull(command);
            Assert.AreEqual(LocalBuildInput.InvalidY, LocalConstructionPresentation.Draft(s, "BLD_005", "0", text, 0, out command));
            Assert.IsNull(command);
        }

        [Test]
        public void Draft_requires_definition_rotation_and_exact_checkpoint_without_scene_offset()
        {
            var s = Snapshot();
            Assert.AreEqual(LocalBuildInput.ChooseDefinition, LocalConstructionPresentation.Draft(s, null, "0", "0", 0, out _));
            Assert.AreEqual(LocalBuildInput.InvalidRotation, LocalConstructionPresentation.Draft(s, "BLD_005", "0", "0", 45, out _));
            Assert.AreEqual(LocalBuildInput.None, LocalConstructionPresentation.Draft(s, "BLD_005", "−16", "+15", 270, out var command));
            Assert.AreEqual(-16, command.X); Assert.AreEqual(15, command.Y); Assert.AreEqual(270, command.Rotation);
            Assert.AreEqual(s.Uid, command.Uid); Assert.AreEqual(s.Epoch, command.Epoch);
            Assert.AreEqual(s.Revision, command.Revision); Assert.AreEqual(s.AsOfMilliseconds, command.AsOfMilliseconds);
            Assert.AreEqual(LocalP1Block.None, command.Check(s, true));
            var state = new GameState();
            Assert.IsTrue(state.Apply(new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = true }));
            var confirmed = state.Snapshot;
            Assert.IsTrue(LocalBuildingQuote.TryGet(confirmed, command, out var quote));
            Assert.IsTrue(LocalConstructionPresentation.CanAfford(confirmed, quote));
            s.Revision++; s.AsOfMilliseconds++;
            Assert.IsTrue(state.Apply(new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = true }));
            Assert.AreEqual(LocalP1Block.StaleCheckpoint, command.Check(state.Snapshot, state.CanWrite));
            Assert.AreEqual(300, state.Snapshot.Wallet.First(w => w.Id == "gold").Amount);
        }

        [Test]
        public void Construction_budget_uses_available_balance_and_never_spends_reserved_funds()
        {
            var s = Snapshot();
            LocalConstructionPresentation.Draft(s, "BLD_005", "0", "0", 0, out var command);
            Assert.IsTrue(LocalBuildingQuote.TryGet(s, command, out var quote));
            Assert.AreEqual(150, quote.Cost.Single().amount);
            var gold = s.Wallet.Single(w => w.Id == "gold");
            gold.Reserved = 151;
            var cost = LocalConstructionPresentation.Costs(s, quote).Single();
            Assert.AreEqual(149, cost.Available); Assert.IsFalse(cost.Enough);
            Assert.IsFalse(LocalConstructionPresentation.CanAfford(s, quote));
            gold.Reserved = 150;
            Assert.IsTrue(LocalConstructionPresentation.CanAfford(s, quote));
            Assert.AreEqual(300, gold.Amount); Assert.AreEqual(150, gold.Reserved);
            gold.Reserved = 301;
            Assert.IsFalse(LocalConstructionPresentation.Costs(s, quote).Single().Known);
            Assert.IsFalse(LocalConstructionPresentation.CanAfford(s, quote));
            s.Wallet = s.Wallet.Where(w => w.Id != "gold").ToArray();
            Assert.IsFalse(LocalConstructionPresentation.CanAfford(s, quote));
        }

        [Test]
        public void Quote_explains_HQ_instance_unknown_job_and_unavailable_level_without_price_invention()
        {
            var s = Snapshot();
            LocalConstructionPresentation.Draft(s, "BLD_010", "0", "0", 0, out var command);
            Assert.IsFalse(LocalBuildingQuote.TryGet(s, command, out _, out var block));
            Assert.AreEqual(LocalQuoteBlock.HqRequired, block);
            command.DefinitionId = "BLD_004";
            Assert.IsFalse(LocalBuildingQuote.TryGet(s, command, out _, out block));
            Assert.AreEqual(LocalQuoteBlock.InstanceLimit, block);
            command.DefinitionId = "unmapped";
            Assert.IsFalse(LocalBuildingQuote.TryGet(s, command, out _, out block));
            Assert.AreEqual(LocalQuoteBlock.UnknownDefinition, block);
            command.DefinitionId = "BLD_005";
            s.Jobs = new[] { new SliceSnapshot.JobRow { Id = "job", Kind = "build", State = "started", TargetId = "unpublished" } };
            Assert.IsFalse(LocalBuildingQuote.TryGet(s, command, out _, out block));
            Assert.AreEqual(LocalQuoteBlock.UnpublishedConstruction, block);
            s.Jobs = Array.Empty<SliceSnapshot.JobRow>(); s.HqLevel = 25; s.Buildings[1].Level = 12;
            command = LocalP1Command.At(s, LocalP1Action.UpgradeBuilding, "farm");
            Assert.IsFalse(LocalBuildingQuote.TryGet(s, command, out _, out block));
            Assert.AreEqual(LocalQuoteBlock.LevelUnavailable, block);
            s.ConfigVersion = 2; command = LocalP1Command.At(s, LocalP1Action.UpgradeBuilding, "farm");
            Assert.IsFalse(LocalBuildingQuote.TryGet(s, command, out _, out block));
            Assert.AreEqual(LocalQuoteBlock.UnsupportedVersion, block);
        }

        [Test]
        public void Quest_display_and_claim_are_bound_to_server_right_and_period_not_inferred_progress()
        {
            var s = Snapshot();
            var first = new SliceSnapshot.QuestRow { Id = "QST_021", PeriodId = "lifetime", Progress = 100000, Claimable = false };
            var second = new SliceSnapshot.QuestRow { Id = "QST_021", PeriodId = "another-period", Progress = 0, Claimable = true };
            s.Quests = new[] { first, second };
            Assert.AreNotEqual(first.Id, LocalConstructionPresentation.QuestName(s, first, Lang.En));
            Assert.AreEqual("Trọn đời", LocalConstructionPresentation.QuestPeriod(first.PeriodId, Lang.Vi));
            Assert.AreEqual("2026-12-12", LocalConstructionPresentation.QuestPeriod("2026-12-12", Lang.En));
            Assert.AreEqual(Loc.Get("ui.local_p1.quest_in_progress", Lang.Vi), LocalConstructionPresentation.QuestState(first, Lang.Vi));
            var command = LocalP1Command.At(s, LocalP1Action.ClaimQuest, first.Id); command.PeriodId = first.PeriodId;
            Assert.AreEqual(LocalP1Block.NotClaimable, command.Check(s, true));
            command.PeriodId = second.PeriodId;
            Assert.AreEqual(LocalP1Block.None, command.Check(s, true));
            second.Claimed = true;
            Assert.AreEqual(Loc.Get("ui.local_p1.claimed", Lang.En), LocalConstructionPresentation.QuestState(second, Lang.En));
            Assert.AreEqual(LocalP1Block.NotClaimable, command.Check(s, true));
            s.ConfigVersion = 2;
            Assert.AreEqual(first.Id, LocalConstructionPresentation.QuestName(s, first, Lang.En));
        }

        [Test]
        public void Actual_receipt_error_copy_is_preserved_and_follow_up_is_only_navigation()
        {
            var receipt = new LocalActionReceipt { Endpoint = "building.create", ErrorCode = "CELL_OCCUPIED" };
            foreach (var lang in new[] { Lang.Vi, Lang.En })
            {
                var feedback = LocalConstructionPresentation.Feedback(receipt, lang);
                Assert.AreEqual(Loc.Get("error.CELL_OCCUPIED", lang), feedback.Body);
                Assert.AreEqual(LocalActionDestination.Build, feedback.Destination);
                Assert.IsFalse(receipt.Committed);
                receipt.ErrorCode = "NO_BUILDER";
                feedback = LocalConstructionPresentation.Feedback(receipt, lang);
                Assert.AreEqual(Loc.Get("error.NO_BUILDER", lang), feedback.Body);
                Assert.AreEqual(LocalActionDestination.Jobs, feedback.Destination);
                receipt.ErrorCode = "CELL_OCCUPIED";
            }
            receipt.ErrorCode = "NEW_CODE";
            Assert.IsTrue(LocalConstructionPresentation.Feedback(receipt, Lang.En).Body.Contains("NEW_CODE"));
            receipt.ErrorCode = null; receipt.Committed = true;
            Assert.AreEqual(LocalActionDestination.Jobs, LocalConstructionPresentation.Feedback(receipt, Lang.Vi).Destination);
            receipt.Endpoint = "tutorial.complete";
            Assert.IsNull(LocalConstructionPresentation.Feedback(receipt, Lang.En));
        }

        [Test]
        public void Every_form_and_quote_block_has_copy_in_both_languages()
        {
            foreach (var prefixAndValues in new[] {
                ("ui.local_p1.input.", Enum.GetNames(typeof(LocalBuildInput))),
                ("ui.local_p1.quote.", Enum.GetNames(typeof(LocalQuoteBlock))) })
                foreach (var value in prefixAndValues.Item2.Where(x => x != "None"))
                    foreach (var lang in new[] { Lang.Vi, Lang.En })
                    {
                        string key = prefixAndValues.Item1 + value;
                        Assert.IsTrue(Loc.Has(key)); Assert.AreNotEqual(key, Loc.Get(key, lang));
                    }
        }
    }
}
