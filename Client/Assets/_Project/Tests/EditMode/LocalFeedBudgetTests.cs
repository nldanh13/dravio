using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalFeedBudgetTests
    {
        [TestCase(1L, 16L, null)]
        [TestCase(17L, 0L, null)]
        [TestCase(50L, null, 33L)]
        [TestCase(SessionBarrier.MaxWireInteger, null, SessionBarrier.MaxWireInteger - 17)]
        [TestCase(0L, null, null)]
        [TestCase(long.MinValue, null, null)]
        [TestCase(SessionBarrier.MaxWireInteger + 1, null, null)]
        public void Preview_only_spends_available_food_and_never_mutates_the_read(long quantity, long? remaining, long? shortage)
        {
            var read = BattleTestData.Snapshot();
            var food = read.Wallet.Single(w => w.Id == "food");
            food.Amount = 100;
            food.Reserved = 83;
            var budget = new LocalFeedBudget(read, quantity);
            Assert.AreEqual(17, budget.Available);
            Assert.AreEqual(remaining, budget.Remaining);
            Assert.AreEqual(shortage, budget.Shortage);
            Assert.AreEqual(100, food.Amount);
            Assert.AreEqual(83, food.Reserved);
        }

        [Test]
        public void Unknown_or_inconsistent_balances_do_not_look_like_a_zero_wallet()
        {
            var read = BattleTestData.Snapshot();
            read.Wallet.Single(w => w.Id == "food").Reserved = 1;
            foreach (var snapshot in new[] { read, null })
            {
                var budget = new LocalFeedBudget(snapshot, 10);
                Assert.IsNull(budget.Available);
                Assert.IsNull(budget.Remaining);
                Assert.IsNull(budget.Shortage);
            }
        }

        [TestCase(Lang.Vi)]
        [TestCase(Lang.En)]
        public void Vitals_do_not_round_a_low_value_up_to_a_threshold(Lang lang)
        {
            foreach (int limit in new[] { 25, 20, 40 })
            {
                string exact = Fmt.Percent(limit, lang);
                Assert.AreEqual("<" + exact, LocalDragonWork.Meter(limit * 1000 - 1, limit, lang));
                Assert.AreEqual(exact, LocalDragonWork.Meter(limit * 1000, limit, lang));
            }
        }
    }
}
