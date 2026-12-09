using System.Linq;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class BreedTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        /// <summary>Hai rồng Dực long trưởng thành (Sét, Hoàng Hôn) đủ điều kiện lai.</summary>
        static IslandState Ready()
        {
            var s = FakeIsland.Create(Now);
            var a4 = s.Dragon("DRG_A4");
            a4.Health = 90;
            a4.Satiety = 80;
            var a6 = s.Dragon("DRG_A6");
            a6.Satiety = 80;
            a6.Energy = 60;
            return s;
        }

        [Test]
        public void Catalog_pairs_same_family_only()
        {
            Assert.AreEqual(90, R.Breed.Pairs.Count);
            Assert.IsNotNull(R.Breed.Outcomes("DRG_010", "DRG_008"), "thứ tự bố mẹ không quan trọng");
            Assert.IsNull(R.Breed.Outcomes("DRG_001", "DRG_006"), "khác họ không lai");
            Assert.AreEqual(1, BreedCatalog.EraByHq[4]);
            Assert.AreEqual(2, BreedCatalog.EraByHq[5]);
        }

        [Test]
        public void Candidates_show_first_reason_and_filter_by_family()
        {
            var s = FakeIsland.Create(Now);
            var vm = BreedPresenter.Screen(s, null, null, Now, Lang.Vi, R);
            Assert.AreEqual(6, vm.Candidates.Count);
            string Reason(string id) => vm.Candidates.Single(c => c.DragonId == id).ReasonText;
            Assert.AreEqual("Đang bận", Reason("DRG_A1"));
            Assert.AreEqual("Chưa trưởng thành", Reason("DRG_A2"));
            Assert.AreEqual("Đói", Reason("DRG_A4"), "no 40 < 50 đứng trước sức khỏe 32");
            Assert.AreEqual("Đói", Reason("DRG_A6"));
            Assert.IsFalse(vm.Start.Enabled);
            Assert.AreEqual("Chọn đủ bố và mẹ", vm.Start.DisabledReasonText);
            Assert.AreEqual("Kho trứng 3/7", vm.StorageText);

            s = Ready();
            var one = BreedPresenter.Screen(s, "DRG_A4", null, Now, Lang.Vi, R);
            CollectionAssert.AreEquivalent(new[] { "DRG_A2", "DRG_A4", "DRG_A6" }, one.Candidates.Select(c => c.DragonId).ToArray(), "chỉ cùng họ Dực long");
            Assert.AreEqual("Chỉ hiện rồng cùng họ Dực long", one.FilterText);
            Assert.IsTrue(one.Candidates.Single(c => c.DragonId == "DRG_A6").Eligible);

            s.Dragon("DRG_A6").ParentIds = new[] { "DRG_A4", "DRG_X" };
            var kin = BreedPresenter.Screen(s, "DRG_A4", null, Now, Lang.Vi, R);
            Assert.AreEqual("Huyết thống gần", kin.Candidates.Single(c => c.DragonId == "DRG_A6").ReasonText);
        }

        [Test]
        public void Forecast_uses_tables_for_odds_cost_time_and_rest()
        {
            var s = Ready();
            var vm = BreedPresenter.Screen(s, "DRG_A4", "DRG_A6", Now, Lang.Vi, R);
            Assert.AreEqual(2, vm.Outcomes.Count);
            Assert.AreEqual("50%", vm.Outcomes[0].PercentText);
            Assert.AreEqual(new[] { "Legendary", "Mythic", "Primordial" }, vm.Rarities.Select(r => r.Id).ToArray(), "bậc TB Sử thi + Huyền thoại → dời 4 bậc");
            Assert.AreEqual("70%", vm.Rarities[0].PercentText);
            Assert.AreEqual(2, vm.Elements.Count);
            Assert.AreEqual(2250, vm.Cost.Single(c => c.ResourceId == "food").Need);
            Assert.AreEqual(1350, vm.Cost.Single(c => c.ResourceId == "gold").Need);
            Assert.AreEqual("Thời gian lai 2g 0p", vm.TimeText);
            Assert.AreEqual("Bố mẹ nghỉ 18g 0p sau khi lai", vm.RestText);
            Assert.AreEqual("Xác suất dựa trên gen đã biết. Không đảm bảo.", vm.DisclaimerText);
            Assert.IsTrue(vm.Start.Enabled, vm.Start.DisabledReasonText);
            Assert.AreEqual(3, vm.ConfirmLines.Length);

            s.CodexSpecies.Remove("DRG_010");
            var unseen = BreedPresenter.Screen(s, "DRG_A4", "DRG_A6", Now, Lang.Vi, R);
            Assert.AreEqual("???", unseen.Outcomes.Single(o => o.Id == "DRG_010").NameText, "loài chưa thấy trong Codex");
        }

        [Test]
        public void Breeding_reserves_slot_then_lays_hidden_egg()
        {
            var s = Ready();
            var server = new FakeServer(s, R, () => Now);
            long gold = s.Balance("gold");
            var vm = BreedPresenter.Screen(s, "DRG_A4", "DRG_A6", Now, Lang.Vi, R);
            var r = server.Resolve("b1", BreedPresenter.ConfirmEndpoint, null, vm.Start.Payload);
            FakeServer.Apply(s, r);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            Assert.AreEqual(gold - 1350, s.Balance("gold"));
            Assert.AreEqual(4, BreedPresenter.EggUsed(s), "giữ 1 ô kho trứng");
            Assert.AreEqual("breed", s.Dragon("DRG_A4").Task.Kind);
            Assert.AreEqual("Đang bận", BreedPresenter.Screen(s, null, null, Now, Lang.Vi, R).Candidates.Single(c => c.DragonId == "DRG_A4").ReasonText);
            Assert.AreEqual("BUSY", server.Resolve("b2", BreedPresenter.ConfirmEndpoint, null, vm.Start.Payload).ErrorCode);

            var done = server.AdvanceTo(Now + 7200);
            Assert.IsTrue(done.Single().Breed);
            var egg = s.Eggs.Last();
            Assert.AreEqual("breed", egg.Source);
            Assert.IsNull(egg.SpeciesId, "loài chưa lộ trước khi nở");
            Assert.That(new[] { "DRG_008", "DRG_010" }, Does.Contain(egg.HiddenSpeciesId));
            Assert.IsNull(s.Dragon("DRG_A4").Task);
            Assert.AreEqual(1, s.Quests.Lifetime["breed_eggs"]);
            StringAssert.StartsWith("Cần nghỉ thêm", BreedPresenter.Screen(s, null, null, Now + 7200, Lang.Vi, R)
                .Candidates.Single(c => c.DragonId == "DRG_A4").ReasonText);
        }

        [Test]
        public void Full_egg_storage_blocks_breeding()
        {
            var s = Ready();
            for (int i = 0; i < 4; i++) s.Eggs.Add(new EggState { Id = "EGG_X" + i, SpeciesId = "DRG_001" });
            var vm = BreedPresenter.Screen(s, "DRG_A4", "DRG_A6", Now, Lang.Vi, R);
            Assert.IsFalse(vm.Start.Enabled);
            Assert.AreEqual("Kho trứng đầy", vm.Start.DisabledReasonText);
            var server = new FakeServer(s, R, () => Now);
            Assert.AreEqual("EGG_CAP_FULL", server.Resolve("f1", BreedPresenter.ConfirmEndpoint, null,
                "parent_a_id=DRG_A4&parent_b_id=DRG_A6&preview_id=pv").ErrorCode);
            s.Dragon("DRG_A1").Task = null;
            Assert.AreEqual("PAIR_INVALID", server.Resolve("f2", BreedPresenter.ConfirmEndpoint, null,
                "parent_a_id=DRG_A4&parent_b_id=DRG_A1&preview_id=pv").ErrorCode);
        }
    }
}
