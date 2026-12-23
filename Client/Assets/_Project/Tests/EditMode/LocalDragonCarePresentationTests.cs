using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalDragonCarePresentationTests
    {
        static SliceSnapshot Snapshot() => new SliceSnapshot
        {
            Uid = "00000000-0000-4000-8000-000000000071", Epoch = 1, ConfigVersion = 1,
            Revision = 20, AsOfMilliseconds = 1800000000000, ServerReady = true, HqLevel = 1,
            CompletedSteps = Enumerable.Range(1, 11).Select(i => "TUT_" + i.ToString("D3")).ToArray(),
            Wallet = new[] { "gold", "food", "wood", "stone", "crystal", "diamond" }
                .Select(id => new SliceSnapshot.WalletRow { Id = id, Amount = id == "food" ? 250 : 0 }).ToArray(),
            Buildings = Array.Empty<SliceSnapshot.BuildingRow>(), Eggs = Array.Empty<SliceSnapshot.EggRow>(),
            Jobs = Array.Empty<SliceSnapshot.JobRow>(), Quests = Array.Empty<SliceSnapshot.QuestRow>(),
            OwnedCount = 1, TutorialState = new SliceSnapshot.TutorialRow(),
            ActiveDragons = new[] { new SliceSnapshot.DragonRow { Id = "owned-dragon", SpeciesId = "DRG_001",
                Level = 3, Age = "baby", Activity = "idle", SatietyMilli = 100000,
                EnergyMilli = 100000, HealthMilli = 100000, EquippedSkillIds = Array.Empty<string>() } }
        };

        [TestCase("1", 1L)]
        [TestCase(" 17 ", 17L)]
        [TestCase("0005", 5L)]
        [TestCase("9007199254740991", 9007199254740991L)]
        public void Quantity_is_exact_invariant_positive_integer(string text, long expected)
        {
            Assert.IsTrue(LocalDragonCarePresentation.Quantity(text, out var quantity));
            Assert.AreEqual(expected, quantity);
        }

        [TestCase(null)] [TestCase("")] [TestCase("0")] [TestCase("-1")] [TestCase("+1")]
        [TestCase("1.5")] [TestCase("1,000")] [TestCase("1.000")] [TestCase("1e2")]
        [TestCase("1 2")] [TestCase("１２")] [TestCase("9007199254740992")]
        [TestCase("9999999999999999999999999999")]
        public void Invalid_quantity_cannot_create_a_confirmation(string text)
        {
            Assert.AreEqual(LocalP1Block.InvalidFoodQuantity,
                LocalDragonCarePresentation.Draft(Snapshot(), "owned-dragon", text, out var command));
            Assert.IsNull(command);
        }

        [Test]
        public void Review_keeps_exact_target_checkpoint_and_cost_even_at_full_satiety()
        {
            var s = Snapshot();
            s.Wallet.Single(w => w.Id == "food").Reserved = 233;
            Assert.AreEqual(LocalP1Block.None,
                LocalDragonCarePresentation.Draft(s, "owned-dragon", "17", out var draft));
            var confirmation = draft.Copy();
            draft.FoodQuantity = 1; draft.TargetId = "another-dragon";
            Assert.AreEqual("owned-dragon", confirmation.TargetId);
            Assert.AreEqual(17, confirmation.FoodQuantity);
            Assert.AreEqual(s.Uid, confirmation.Uid); Assert.AreEqual(s.Epoch, confirmation.Epoch);
            Assert.AreEqual(s.ConfigVersion, confirmation.ConfigVersion);
            Assert.AreEqual(s.Revision, confirmation.Revision); Assert.AreEqual(s.AsOfMilliseconds, confirmation.AsOfMilliseconds);
            var cost = LocalDragonCarePresentation.Cost(s, confirmation.FoodQuantity);
            Assert.AreEqual(17, cost.Needed); Assert.AreEqual(17, cost.Available); Assert.IsTrue(cost.Enough);
            Assert.AreEqual(100000, s.ActiveDragons.Single().SatietyMilli);
            Assert.AreEqual(250, s.Wallet.Single(w => w.Id == "food").Amount);
            s.AsOfMilliseconds++;
            Assert.AreEqual(LocalP1Block.StaleCheckpoint, confirmation.Check(s, true),
                "A changed read requires another review, even when revision and balances match.");
        }

        [Test]
        public void Review_reports_only_known_food_and_selected_dragon_constraints()
        {
            var s = Snapshot();
            Assert.AreEqual(LocalP1Block.InsufficientFood,
                LocalDragonCarePresentation.Draft(s, "owned-dragon", "251", out _));
            s.Wallet.Single(w => w.Id == "food").Reserved = 250;
            Assert.AreEqual(LocalP1Block.InsufficientFood,
                LocalDragonCarePresentation.Draft(s, "owned-dragon", "1", out _));
            Assert.AreEqual(LocalP1Block.MissingTarget,
                LocalDragonCarePresentation.Draft(s, "retired-dragon", "1", out _));
            s.ActiveDragons.Single().Activity = "battle_reserved";
            Assert.AreEqual(LocalP1Block.DragonBusy,
                LocalDragonCarePresentation.Draft(s, "owned-dragon", "1", out _));
            s.ActiveDragons.Single().Activity = "idle";
            s.Wallet = s.Wallet.Where(w => w.Id != "food").ToArray();
            Assert.IsFalse(LocalDragonCarePresentation.Cost(s, 1).Known);
            Assert.AreEqual(LocalP1Block.FoodUnavailable,
                LocalDragonCarePresentation.Draft(s, "owned-dragon", "1", out _));
            s.ServerReady = false;
            Assert.AreEqual(LocalP1Block.NotReady,
                LocalDragonCarePresentation.Draft(s, "owned-dragon", "1", out _));
        }

        [Test]
        public void Receipt_describes_one_event_while_current_level_satiety_and_food_remain_from_read()
        {
            var s = Snapshot(); s.ActiveDragons.Single().SatietyMilli = 92000;
            var receipt = new LocalActionReceipt { Uid = s.Uid, Epoch = s.Epoch, ConfigVersion = s.ConfigVersion,
                Revision = s.Revision - 1, Endpoint = "dragon.feed", Committed = true,
                RequestId = "50000000-0000-4000-8000-000000000071",
                Feed = new LocalFeedResult { DragonId = "owned-dragon", ConsumedFood = 17, XpGranted = 17,
                    SatietyBeforeMilli = 94000, SatietyAfterMilli = 98000 } };
            var state = new GameState();
            Assert.IsTrue(state.Apply(new LocalTransportFrame { HasSnapshot = true, Snapshot = s,
                CanStart = true, ActionReceipt = receipt }));
            foreach (var lang in new[] { Lang.Vi, Lang.En })
            {
                var result = LocalConstructionPresentation.Feedback(state.LastAction, lang);
                Assert.IsNotNull(result);
                Assert.IsTrue(result.Body.Contains("owned-dragon"));
                Assert.IsTrue(result.Body.Contains("17"));
                Assert.IsTrue(result.Body.Contains("94%")); Assert.IsTrue(result.Body.Contains("98%"));
                Assert.IsFalse(result.Body.Contains("92%"), "Event values must not be replaced with current values.");
                Assert.AreEqual(Loc.Get("ui.local_care.result_hint", lang), result.Hint);
                Assert.AreEqual(LocalActionDestination.None, result.Destination);
            }
            Assert.AreEqual(250, state.Snapshot.Wallet.Single(w => w.Id == "food").Amount);
            Assert.AreEqual(3, state.Snapshot.ActiveDragons.Single().Level);
            Assert.AreEqual(92000, state.Snapshot.ActiveDragons.Single().SatietyMilli);
            receipt.Feed.SatietyAfterMilli = -1;
            Assert.IsNull(LocalDragonCarePresentation.Feedback(receipt, Lang.En));
            receipt.Feed = null;
            Assert.IsNull(LocalDragonCarePresentation.Feedback(receipt, Lang.En));
        }

        [TestCase("FEATURE_LOCKED", "hint_scope")]
        [TestCase("INSUFFICIENT_FOOD", "hint_food")]
        [TestCase("DRAGON_BUSY", "hint_busy")]
        [TestCase("NOT_OWNED", "hint_target")]
        public void Rejection_keeps_server_copy_and_explains_a_concrete_next_step(string error, string hint)
        {
            var receipt = new LocalActionReceipt { Endpoint = "dragon.feed", ErrorCode = error };
            foreach (var lang in new[] { Lang.Vi, Lang.En })
            {
                var result = LocalConstructionPresentation.Feedback(receipt, lang);
                Assert.AreEqual(Loc.Get("error." + error, lang), result.Body);
                Assert.AreEqual(Loc.Get("ui.local_care." + hint, lang), result.Hint);
                Assert.AreNotEqual("ui.local_care." + hint, result.Hint);
                Assert.AreEqual(LocalActionDestination.None, result.Destination);
            }
            receipt.ErrorCode = "NEW_CODE";
            Assert.IsFalse(LocalDragonCarePresentation.Feedback(receipt, Lang.En).Body.Contains("NEW_CODE"), "không lộ mã lạ");
        }
    }
}
