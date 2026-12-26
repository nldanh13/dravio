using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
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
            Assert.AreEqual(new[] { "Rare", "Epic", "Legendary" }, vm.Rarities.Select(r => r.Id).ToArray(), "D07 §3.3 lấy phần nguyên và chặn ở Huyền thoại");
            Assert.AreEqual(new[] { "8%", "62%", "30%" }, vm.Rarities.Select(r => r.PercentText).ToArray());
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
            Assert.AreEqual(r.StartedJob.EggId, egg.Id);
            CollectionAssert.AreEqual(new[] { "DRG_A4", "DRG_A6" }, egg.ParentIds);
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

        [Test]
        public void Rarity_is_symmetric_capped_and_shows_fractional_odds()
        {
            var s = Ready();
            var a = s.Dragon("DRG_A4");
            var b = s.Dragon("DRG_A6");
            foreach (string ra in SpeciesCatalog.Rarities)
                foreach (string rb in SpeciesCatalog.Rarities)
                {
                    a.Rarity = ra;
                    b.Rarity = rb;
                    var distribution = BreedPresenter.ChildRarity(a, b);
                    Assert.AreEqual(1f, distribution.Sum(), 0.00001f);
                    Assert.AreEqual(0, distribution.Skip(5).Sum());
                    CollectionAssert.AreEqual(distribution, BreedPresenter.ChildRarity(b, a));
                }
            a.Rarity = b.Rarity = "Common";
            a.ElementPrimary = b.ElementPrimary = "wind";
            var vm = BreedPresenter.Screen(s, a.Id, b.Id, Now, Lang.Vi, R);
            CollectionAssert.AreEqual(new[] { "70%", "22%", "6,5%", "1,3%", "0,2%" },
                vm.Rarities.Select(row => row.PercentText).ToArray());
            Assert.AreEqual("wind", vm.Elements.Single().Id);
            Assert.AreEqual("100%", vm.Elements.Single().PercentText);
        }

        [Test]
        public void Kinship_includes_preserved_and_released_grandparents_but_not_older_generations()
        {
            var s = Ready();
            var a = s.Dragon("DRG_A4");
            var b = s.Dragon("DRG_A6");
            a.ParentIds = new[] { "PARENT" };
            var p = new DragonState { Id = "PARENT", ParentIds = new[] { b.Id } };
            s.Preserved.Add(p);
            Assert.AreEqual("KINSHIP_BLOCKED", BreedPresenter.PairError(s, a, b, Now, R));
            s.Preserved.Remove(p);
            s.Lineage[p.Id] = new LineageNode { Id = p.Id, ParentIds = new[] { "G" }, Released = true };
            b.ParentIds = new[] { "OTHER" };
            s.Lineage["OTHER"] = new LineageNode { Id = "OTHER", ParentIds = new[] { "G" }, Released = true };
            Assert.IsTrue(BreedPresenter.Kin(s, a, b));
            s.Lineage["OTHER"].ParentIds = new[] { "G2" };
            s.Lineage["G2"] = new LineageNode { Id = "G2", ParentIds = new[] { "G" } };
            Assert.IsFalse(BreedPresenter.Kin(s, a, b));
        }

        [Test]
        public void Changed_preview_cannot_spend_or_reserve_a_slot()
        {
            var s = Ready();
            var server = new FakeServer(s, R, () => Now);
            long gold = s.Balance("gold");
            var action = BreedPresenter.Screen(s, "DRG_A4", "DRG_A6", Now, Lang.Vi, R).Start;
            s.Dragon("DRG_A6").Rarity = "Rare";
            var stale = server.Resolve("stale", action.Endpoint, null, action.Payload);
            Assert.AreEqual("PREVIEW_EXPIRED", stale.ErrorCode);
            FakeServer.Apply(s, stale);
            Assert.AreEqual(gold, s.Balance("gold"));
            Assert.AreEqual(3, BreedPresenter.EggUsed(s));
            Assert.IsNull(s.Dragon("DRG_A4").Task);
        }

        [Test]
        public void Bred_egg_keeps_locked_traits_and_both_parents_through_retries_and_claim()
        {
            var s = Ready();
            s.Jobs.Clear();
            var a = s.Dragon("DRG_A4");
            var b = s.Dragon("DRG_A6");
            a.KnownGenes["base_color"] = "palette_a";
            b.KnownGenes["base_color"] = "palette_b";
            a.KnownGenes["horn"] = b.KnownGenes["horn"] = "variant";
            a.ParentIds = new[] { "GRANDPARENT" };
            a.ElementPrimary = b.ElementPrimary = "wind";
            a.ElementSecondary = b.ElementSecondary = new[] { "earth", "wind", "earth" };
            long clock = Now, gold = s.Balance("gold");
            var server = new FakeServer(s, R, () => clock);
            var action = BreedPresenter.Screen(s, a.Id, b.Id, clock, Lang.Vi, R).Start;
            var start = server.Resolve("start", action.Endpoint, null, action.Payload);
            Assert.IsTrue(start.Accepted, start.ErrorCode);
            FakeServer.Apply(s, start);
            FakeServer.Apply(s, server.Resolve("start", action.Endpoint, null, action.Payload));
            Assert.AreEqual("REQUEST_CONFLICT", server.Resolve("start", action.Endpoint, null, "changed").ErrorCode);
            Assert.AreEqual(gold - 1350, s.Balance("gold"));
            Assert.AreEqual(1, s.Jobs.Count);
            StringAssert.Contains("4/7", HatchPresenter.Screen(s, null, "newest", clock, Lang.Vi, R).StorageText);
            var ids = new[] { a.Id, b.Id };
            CollectionAssert.AreEqual(ids, start.StartedJob.ParentIds);
            Assert.IsNull(start.StartedJob.SpeciesId);

            // Thay đổi trạng thái sau khi lai không thể đổi kết quả đã chốt.
            a.KnownGenes["base_color"] = "palette_b";
            a.ElementPrimary = b.ElementPrimary = "fire";
            a.ParentIds = null;
            clock = start.StartedJob.EndAt;
            server.AdvanceTo(clock);
            Assert.IsEmpty(server.AdvanceTo(clock));
            var egg = s.Egg(start.StartedJob.EggId);
            CollectionAssert.AreEqual(ids, egg.ParentIds);
            Assert.IsNull(egg.SpeciesId);
            var vm = HatchPresenter.Screen(s, egg.Id, "newest", clock, Lang.Vi, R);
            Assert.IsNull(vm.Detail.ElementId);
            var wrong = server.Resolve("wrong", vm.Start.Endpoint, egg.Id,
                "egg_id=" + egg.Id + "&slot_id=1&preview_id=pv_EGG_1");
            Assert.AreEqual("PREVIEW_EXPIRED", wrong.ErrorCode);
            var incubate = server.Resolve("incubate", vm.Start.Endpoint, egg.Id, vm.Start.Payload);
            Assert.IsTrue(incubate.Accepted, incubate.ErrorCode);
            FakeServer.Apply(s, incubate);
            FakeServer.Apply(s, incubate);
            var job = s.Jobs.Single();
            Assert.IsNull(s.Egg(egg.Id));
            Assert.IsNull(job.SpeciesId);
            CollectionAssert.AreEqual(ids, job.ParentIds);
            Assert.AreEqual("NOT_READY", server.Resolve("early", HatchPresenter.ClaimEndpoint, job.Id).ErrorCode);

            clock = job.EndAt;
            var claim = server.Resolve("claim", HatchPresenter.ClaimEndpoint, job.Id);
            Assert.IsTrue(claim.Accepted, claim.ErrorCode);
            FakeServer.Apply(s, claim);
            FakeServer.Apply(s, server.Resolve("claim", HatchPresenter.ClaimEndpoint, job.Id));
            Assert.AreEqual(7, s.Dragons.Count);
            Assert.AreEqual(1, s.Quests.Lifetime["hatch_eggs"]);
            var baby = claim.NewDragon;
            CollectionAssert.AreEqual(ids, baby.ParentIds);
            Assert.That(new[] { "DRG_008", "DRG_010" }, Does.Contain(baby.SpeciesId));
            Assert.AreEqual(egg.Rarity, baby.Rarity);
            Assert.AreEqual(R.Species.HatchSeconds(baby.SpeciesId, baby.Rarity), job.EndAt - job.StartAt);
            Assert.AreEqual("wind", HatchPresenter.Reveal(baby, false, false, Lang.Vi, R).ElementId);
            Assert.IsTrue(baby.ElementSecondary.Length == 0 || baby.ElementSecondary.SequenceEqual(new[] { "earth" }));
            Assert.AreEqual("palette_a+palette_b", baby.KnownGenes["base_color"]);
            Assert.AreEqual("variant", baby.KnownGenes["horn"]);
            Assert.AreEqual(10, baby.KnownGenes.Count);
            Assert.IsFalse(baby.KnownGenes.ContainsKey("atk"));
            Assert.IsTrue(baby.Skills.Single().Innate);
            Assert.AreEqual(1, baby.Skills.Single().Level);
            Assert.AreEqual(1, baby.Level);
            Assert.AreEqual(0, baby.Exp);
            Assert.IsTrue(BreedPresenter.Kin(s, baby, a));
            Assert.IsTrue(BreedPresenter.Kin(s, baby, new DragonState { Id = "GRANDPARENT" }));
        }

        [Test]
        public void Second_generation_keeps_alleles_when_parent_profile_is_partial()
        {
            var s = FakeIsland.CreateBreeding(Now);
            long clock = Now;
            var server = new FakeServer(s, R, () => clock);
            DragonState Breed(string a, string b, string prefix)
            {
                var start = BreedPresenter.Screen(s, a, b, clock, Lang.En, R).Start;
                var r = server.Resolve(prefix + "breed", start.Endpoint, null, start.Payload);
                Assert.IsTrue(r.Accepted, r.ErrorCode);
                FakeServer.Apply(s, r);
                server.AdvanceTo(clock = r.StartedJob.EndAt);
                var id = r.StartedJob.EggId;
                var hatch = HatchPresenter.Screen(s, id, "newest", clock, Lang.En, R).Start;
                var incubate = server.Resolve(prefix + "hatch", hatch.Endpoint, id, hatch.Payload);
                Assert.IsTrue(incubate.Accepted, incubate.ErrorCode);
                FakeServer.Apply(s, incubate);
                clock = incubate.StartedJob.EndAt;
                var claim = server.Resolve(prefix + "claim", HatchPresenter.ClaimEndpoint, incubate.StartedJob.Id);
                Assert.IsTrue(claim.Accepted, claim.ErrorCode);
                FakeServer.Apply(s, claim);
                return claim.NewDragon;
            }

            s.Dragon("DRG_A6").KnownGenes["base_color"] = "palette_a";
            var child = Breed("DRG_A4", "DRG_A6", "first");
            Assert.AreEqual("palette_a", child.KnownGenes["base_color"]);
            child.Age = AgeStage.Adult;
            child.KnownGenes.Clear();
            var mate = s.Dragon("DRG_A2");
            mate.KnownGenes["base_color"] = "palette_b";
            mate.KnownGenes["horn"] = "variant";
            var grandchild = Breed(child.Id, mate.Id, "second");
            Assert.AreEqual("palette_a+palette_b", grandchild.KnownGenes["base_color"]);
            Assert.AreEqual("variant", grandchild.KnownGenes["horn"]);
            Assert.IsEmpty(child.KnownGenes);
            Assert.IsTrue(BreedPresenter.Kin(s, grandchild, s.Dragon("DRG_A6")));
        }
    }
}
