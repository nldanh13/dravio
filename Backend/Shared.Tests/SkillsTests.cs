using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class SkillsTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        static FakeReceipt Send(FakeServer server, IslandState s, string req, WingsToLight.Domain.ViewModels.ActionVM a)
        {
            var r = server.Resolve(req, a.Endpoint, a.TargetId, a.Payload);
            FakeServer.Apply(s, r);
            return r;
        }

        [Test]
        public void Catalog_and_slot_unlocks()
        {
            Assert.AreEqual(52, R.Skills.All.Count, "chỉ kỹ năng P1");
            Assert.AreEqual("SKL_010", R.Skills.ByScroll("ITM_030").Id);
            Assert.AreEqual(2, SkillCatalog.SlotsAt(1));
            Assert.AreEqual(3, SkillCatalog.SlotsAt(15));
            Assert.AreEqual(5, SkillCatalog.SlotsAt(40));
            Assert.AreEqual(25, SkillCatalog.UnlockLevel(4));
        }

        [Test]
        public void Screen_shows_slots_known_and_detail_without_advice()
        {
            var s = FakeIsland.Create(Now);
            var vm = SkillsPresenter.Screen(s, "DRG_A1", null, Lang.Vi, R);
            Assert.AreEqual("Kỹ năng · Lá Non", vm.TitleText);
            Assert.AreEqual("Sách: 3", vm.BooksText);
            Assert.AreEqual("Đã học 3/8", vm.KnownText);
            Assert.AreEqual(5, vm.Slots.Count);
            Assert.AreEqual("Nhựa sống", vm.Slots[0].NameText);
            Assert.IsFalse(vm.Slots[2].Locked, "cấp 12: 3 ô");
            Assert.AreEqual("Ô trống", vm.Slots[2].NameText);
            Assert.IsTrue(vm.Slots[3].Locked);
            Assert.AreEqual("Mở ở cấp 25", vm.Slots[3].LockText);

            var d = vm.Detail;
            Assert.AreEqual("Cấp 2/5", d.LevelText);
            Assert.AreEqual("Chủ động", d.KindText);
            Assert.AreEqual("Chiến đấu", d.ContextText);
            Assert.AreEqual("Hồi 13,5% HP tối đa", d.EffectNow);
            Assert.AreEqual("Hồi 15% HP tối đa", d.EffectNext);
            Assert.AreEqual("Bẩm sinh", d.SourceText);
            Assert.AreEqual("3/2 sách", d.BooksText);
            Assert.AreEqual("Tháo", vm.Equip.LabelText);
            Assert.AreEqual("Nâng cấp · 2 sách", vm.Upgrade.LabelText);

            var work = SkillsPresenter.Screen(s, "DRG_A1", "SKL_007", Lang.Vi, R);
            Assert.AreEqual("Công việc", work.Detail.ContextText);
            Assert.AreEqual("Trang bị", work.Equip.LabelText);
            Assert.AreEqual("dragon_id=DRG_A1&skill_ids=SKL_004,SKL_006,SKL_007", work.Equip.Payload, "vào ô trống đầu tiên, gửi cả danh sách");

            var en = SkillsPresenter.Screen(s, "DRG_A1", null, Lang.En, R);
            Assert.AreEqual("Heal 13.5% max HP", en.Detail.EffectNow);
        }

        [Test]
        public void Skills_without_an_effect_yet_say_so_before_books_or_scrolls_are_spent()
        {
            const string note = "Bản này chưa áp dụng hiệu ứng.";
            var s = FakeIsland.Create(Now);
            StringAssert.DoesNotContain(note, SkillsPresenter.Screen(s, "DRG_A1", "SKL_007", Lang.Vi, R).Detail.DescText);
            StringAssert.DoesNotContain(note, SkillsPresenter.Screen(s, "DRG_A1", "SKL_004", Lang.Vi, R).Detail.DescText);
            s.Inventory["ITM_023"] = 1; // slow
            s.Inventory["ITM_056"] = 1; // dodge
            var options = SkillsPresenter.Screen(s, "DRG_A4", null, Lang.Vi, R).LearnOptions;
            StringAssert.EndsWith(note, options.Single(o => o.ItemId == "ITM_023").DescText);
            StringAssert.DoesNotContain(note, options.Single(o => o.ItemId == "ITM_056").DescText);
            CollectionAssert.AreEquivalent(
                new[] { "slow_duration", "accuracy_pct" },
                R.Skills.All.Where(SkillsPresenter.NotApplied).Select(d => d.Effect).Distinct().ToArray());
        }

        [Test]
        public void Learn_needs_scroll_and_never_auto_equips()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            var vm = SkillsPresenter.Screen(s, "DRG_A4", null, Lang.Vi, R);
            Assert.IsTrue(vm.LearnSlot.Enabled);
            var already = vm.LearnOptions.Single(o => o.ItemId == "ITM_030");
            Assert.IsFalse(already.Learn.Enabled, "rồng đã có Vồ nhanh bẩm sinh");
            var opt = vm.LearnOptions.Single(o => o.ItemId == "ITM_071");
            var r = Send(server, s, "l1", opt.Learn);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            var d = s.Dragon("DRG_A4");
            Assert.AreEqual(2, d.Skills.Count);
            Assert.AreEqual(0, d.Skills.Single(k => k.Id == "SKL_051").Slot, "học không tự trang bị");
            Assert.IsFalse(s.Inventory.ContainsKey("ITM_071") && s.Inventory["ITM_071"] > 0);

            for (int i = 0; i < 6; i++) d.Skills.Add(new DragonSkill { Id = "SKL_0" + (21 + i) });
            var full = SkillsPresenter.Screen(s, "DRG_A4", null, Lang.Vi, R);
            Assert.IsFalse(full.LearnSlot.Enabled);
            Assert.AreEqual("Đã đủ 8 kỹ năng", full.LearnSlot.DisabledReasonText);
        }

        [Test]
        public void A_dragon_teaches_its_family_for_gold_and_keeps_the_skill()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            var teacher = s.Dragon("DRG_A4");
            var pupil = s.Dragon("DRG_A6");
            pupil.SpeciesId = teacher.SpeciesId;
            pupil.Skills.Clear();
            teacher.Task = pupil.Task = null;
            teacher.Skills.Clear();
            teacher.Skills.Add(new DragonSkill { Id = "SKL_010", Level = 2, Slot = 1 });
            int n = 0;
            FakeReceipt Teach(string to, string by, string skill = "SKL_010") =>
                server.Resolve("t" + ++n, SkillsPresenter.TeachEndpoint, to, $"dragon_id={to}&skill_id={skill}&teacher_id={by}");
            void Refused(string error, FakeReceipt r) => Assert.AreEqual(error, r.ErrorCode);

            Refused("TARGET_INVALID", Teach(pupil.Id, teacher.Id)); // level 2 is not enough
            teacher.Skills[0].Level = 3;
            Refused("TARGET_INVALID", Teach(pupil.Id, teacher.Id, "SKL_011"));
            Refused("TARGET_INVALID", Teach(teacher.Id, teacher.Id));
            Refused("NOT_OWNED", Teach(pupil.Id, "nobody"));
            string species = teacher.SpeciesId;
            teacher.SpeciesId = R.Species.Get(species).FamilyId == "FAM_001" ? "DRG_024" : "DRG_001";
            Refused("TARGET_INVALID", Teach(pupil.Id, teacher.Id));
            teacher.SpeciesId = species;
            teacher.Task = new DragonTask { Kind = "production", EndAt = Now + 60 };
            Refused("DRAGON_BUSY", Teach(pupil.Id, teacher.Id));
            teacher.Task = null;
            s.Account.HqLevel = 10;
            long price = SkillTeaching.Price(10);
            s.Balances["gold"] = price - 1;
            Refused("INSUFFICIENT", Teach(pupil.Id, teacher.Id));
            s.Balances["gold"] = price;

            var r = Teach(pupil.Id, teacher.Id);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            FakeServer.Apply(s, r);
            Assert.AreEqual(0, s.Balance("gold"));
            Assert.AreEqual((1, 0), (pupil.Skills.Single().Level, pupil.Skills[0].Slot));
            Assert.AreEqual((3, 1), (teacher.Skills.Single().Level, teacher.Skills[0].Slot));
            Refused("ALREADY_LEARNED", Teach(pupil.Id, teacher.Id));
            Assert.AreEqual(new long[] { 300, 600, 1350, 5100, 15900 }, new[] { 1, 5, 10, 18, 25 }.Select(SkillTeaching.Price).ToArray());
        }

        [Test]
        public void Equip_swaps_whole_slot_list_and_upgrade_spends_books()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            var vm = SkillsPresenter.Screen(s, "DRG_A1", "SKL_007", Lang.Vi, R);
            Assert.IsTrue(Send(server, s, "e1", vm.Equip).Accepted);
            Assert.AreEqual(3, s.Dragon("DRG_A1").Skills.Single(k => k.Id == "SKL_007").Slot);
            var full = SkillsPresenter.Screen(s, "DRG_A1", "SKL_007", Lang.Vi, R);
            Assert.AreEqual("Tháo", full.Equip.LabelText);

            Assert.AreEqual("DUPLICATE_SKILL", server.Resolve("e2", SkillsPresenter.EquipEndpoint, "DRG_A1",
                "dragon_id=DRG_A1&skill_ids=SKL_004,SKL_004,").ErrorCode);
            Assert.AreEqual("SLOT_CAP", server.Resolve("e3", SkillsPresenter.EquipEndpoint, "DRG_A1",
                "dragon_id=DRG_A1&skill_ids=SKL_004,SKL_006,SKL_007,,").ErrorCode);

            var up = SkillsPresenter.Screen(s, "DRG_A1", "SKL_004", Lang.Vi, R).Upgrade;
            var r = Send(server, s, "u1", up);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            Assert.AreEqual(3, s.Dragon("DRG_A1").Skills[0].Level);
            Assert.AreEqual(1, s.Inventory["ITM_001"]);
            var next = SkillsPresenter.Screen(s, "DRG_A1", "SKL_004", Lang.Vi, R).Upgrade;
            Assert.IsFalse(next.Enabled);
            Assert.AreEqual("Thiếu 2 sách", next.LabelText);
            Assert.AreEqual("LEVEL_INVALID", server.Resolve("u2", SkillsPresenter.UpgradeEndpoint, "DRG_A1",
                "dragon_id=DRG_A1&skill_id=SKL_004&target_level=5").ErrorCode);

        }
    }
}
