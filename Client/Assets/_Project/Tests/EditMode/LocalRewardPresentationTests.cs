using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalRewardPresentationTests
    {
        [TestCase("quest.claim", "Đã nhận thưởng nhiệm vụ", "Quest rewards received")]
        [TestCase("battle.resolve", "Đã nhận thưởng trận đấu", "Battle rewards received")]
        [TestCase("building.collect", "Đã thu hoạch", "Harvest collected")]
        public void Receipt_title_identifies_the_completed_action(string endpoint, string vi, string en)
        {
            Assert.AreEqual(vi, LocalRewardPresentation.Title(endpoint, Lang.Vi));
            Assert.AreEqual(en, LocalRewardPresentation.Title(endpoint, Lang.En));
        }

        [Test]
        public void Resource_amount_is_exact_and_does_not_change_the_grant()
        {
            var row = new RewardReceipt.Entry { Kind = "resource", Id = "gold", Amount = 9007199254740991 };
            var vi = LocalRewardPresentation.Cell(row, 1, Lang.Vi);
            var en = LocalRewardPresentation.Cell(row, 1, Lang.En);
            Assert.AreEqual("gold", vi.Resource);
            Assert.AreEqual("Vàng", vi.Name);
            Assert.AreEqual("+9.007.199.254.740.991", vi.Amount);
            Assert.AreEqual("+9,007,199,254,740,991", en.Amount);
            Assert.AreEqual(9007199254740991, row.Amount);
        }

        [TestCase("item", "ITM_001", 1, "Skill Book")]
        [TestCase("item", "ITM_001", 2, "Item")]
        [TestCase("item", "future-id", 1, "Item")]
        [TestCase("gear", "instance-id", 1, "Gear")]
        [TestCase("entitlement", "entitlement-id", 1, "Entitlement")]
        [TestCase("resource", "future-id", 1, "Reward")]
        public void Only_known_definitions_get_catalog_names(string kind, string id, long config, string name)
        {
            var row = new RewardReceipt.Entry { Kind = kind, Id = id, Amount = 1 };
            var cell = LocalRewardPresentation.Cell(row, config, Lang.En);
            Assert.AreEqual(name, cell.Name);
            Assert.AreEqual("+1", cell.Amount);
            Assert.IsNull(cell.Resource);
        }
    }
}
