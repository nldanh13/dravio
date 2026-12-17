using System.Linq;
using Dravio.Core.Network;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalBuildCatalogTests
    {
        static SliceSnapshot.BuildingRow Row(string type, string id) =>
            new SliceSnapshot.BuildingRow { Id = id, DefinitionId = type, Level = 1 };

        static LocalBuildCard Card(SliceSnapshot s, string type) =>
            LocalBuildCard.Build(s).Single(c => c.Definition.TypeId == type);

        [Test]
        public void Free_first_farm_then_second_farm_and_gold_mine_only_at_their_real_hall_gates()
        {
            var s = BattleTestData.Snapshot(gold: 900);
            Assert.IsEmpty(Card(s, "BLD_004").Quote.Cost);
            s.Buildings = new[] { Row("BLD_004", "farm"), Row("BLD_007", "mine"), Row("BLD_008", "store") };
            var farm = Card(s, "BLD_004");
            Assert.AreEqual("farm", farm.Existing.Single().Id);
            Assert.AreEqual(1, farm.Limit);
            Assert.AreEqual(10, farm.RequiredHq);
            Assert.IsNull(farm.Quote);
            Assert.AreEqual(10, Card(s, "BLD_010").RequiredHq);
            Assert.AreEqual(18, Card(s, "BLD_007").RequiredHq);
            s.HqLevel = 10;
            farm = Card(s, "BLD_004");
            Assert.IsTrue(farm.Affordable);
            Assert.AreEqual(2, farm.Limit);
            Assert.AreEqual(("gold", 900L), farm.Quote.Cost.Single());
            Assert.AreEqual(120, farm.Seconds);
            s.HqLevel = 18;
            CollectionAssert.AreEquivalent(new[] { ("wood", 1700L), ("stone", 1700L) }, Card(s, "BLD_007").Quote.Cost);
            Assert.AreEqual(0, Card(s, "BLD_008").RequiredHq);
            Assert.IsNull(Card(s, "BLD_008").Quote);
            s.Buildings = s.Buildings.Append(Row("BLD_004", "farm2")).ToArray();
            Assert.AreEqual(0, Card(s, "BLD_004").RequiredHq);
            Assert.AreEqual(LocalQuoteBlock.InstanceLimit, Card(s, "BLD_004").Block);
        }

        [Test]
        public void Catalogue_prioritizes_spendable_quotes_and_never_adjusts_the_wallet()
        {
            var s = BattleTestData.Snapshot(gold: 150);
            var cards = LocalBuildCard.Build(s);
            Assert.AreEqual(7, cards.Length);
            Assert.IsFalse(cards.Any(c => c.Definition.Prebuilt));
            Assert.IsTrue(Card(s, "BLD_005").Affordable);
            s.Wallet[0].Reserved = 1;
            var mill = Card(s, "BLD_005");
            Assert.IsFalse(mill.Affordable);
            Assert.AreEqual(149, LocalConstructionPresentation.Costs(s, mill.Quote).Single().Available);
            Assert.AreEqual(150, s.Wallet[0].Amount);
            Assert.AreEqual(1, s.Wallet[0].Reserved);
            Assert.AreEqual("BLD_004", LocalBuildCard.Build(s).First().Definition.TypeId);
            Assert.AreEqual("BLD_011", LocalBuildCard.Build(s).Last().Definition.TypeId);
        }

        [Test]
        public void Unknown_construction_and_untrusted_checkpoints_never_publish_a_price()
        {
            var s = BattleTestData.Snapshot();
            s.Jobs = new[] { new SliceSnapshot.JobRow { Id = "job", Kind = "build", TargetId = "new" } };
            Assert.IsTrue(LocalBuildCard.Build(s).All(c => c.Quote == null && !c.Affordable &&
                c.Block == LocalQuoteBlock.UnpublishedConstruction));
            s.ServerReady = false;
            Assert.IsEmpty(LocalBuildCard.Build(s));
            s.ServerReady = true;
            s.ConfigVersion = 2;
            Assert.IsEmpty(LocalBuildCard.Build(s));
            s.ConfigVersion = 1;
            s.Buildings = new[] { Row("BLD_004", "x"), Row("BLD_005", "x") };
            Assert.IsEmpty(LocalBuildCard.Build(s));
            Assert.IsEmpty(LocalBuildCard.Build(null));
        }
    }
}
