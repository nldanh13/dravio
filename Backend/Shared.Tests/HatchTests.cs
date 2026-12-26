using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class HatchTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Egg_sort_ties_use_newest_then_id_without_reordering_the_inventory()
        {
            var s = FakeIsland.Create(Now);
            s.Eggs.Clear();
            EggState Egg(string id, long received, string rarity = "Rare") =>
                new EggState { Id = id, SpeciesId = "DRG_004", Rarity = rarity, ReceivedAt = received };
            s.Eggs.AddRange(new[]
            {
                Egg("EGG_1", Now - 10), Egg("EGG_3", Now - 1), Egg("EGG_2", Now - 1), Egg("EGG_4", Now - 5, "Common")
            });
            foreach (var mode in HatchPresenter.Sorts)
            {
                var expected = mode switch
                {
                    "rarity" => new[] { "EGG_2", "EGG_3", "EGG_1", "EGG_4" },
                    "time" => new[] { "EGG_4", "EGG_2", "EGG_3", "EGG_1" },
                    _ => new[] { "EGG_2", "EGG_3", "EGG_4", "EGG_1" }
                };
                CollectionAssert.AreEqual(expected, HatchPresenter.Sorted(s, mode, R).Select(e => e.Id), mode);
            }
            CollectionAssert.AreEqual(new[] { "EGG_1", "EGG_3", "EGG_2", "EGG_4" }, s.Eggs.Select(e => e.Id));
        }

        [Test]
        public void Hatch_time_follows_rarity_and_size_with_clamp()
        {
            Assert.AreEqual(30, R.Species.All.Count);
            Assert.AreEqual(1800, R.Species.HatchSeconds("DRG_021", "Common"), "cỡ nhỏ, Phổ thông: 30 phút");
            Assert.AreEqual(5400, R.Species.HatchSeconds("DRG_006", "Uncommon"), "cỡ vừa × Khá: 45 phút × 2");
            Assert.AreEqual(86400, R.Species.HatchSeconds("DRG_011", "Primordial"), "chặn 24 giờ");
            Assert.AreEqual(7, SpeciesCatalog.EggCap(2));
            Assert.AreEqual(26, SpeciesCatalog.EggCap(60));
            Assert.AreEqual(24, R.OwnedCap(4));
        }

        [Test]
        public void Screen_shows_caps_slot_and_eggs()
        {
            var s = FakeIsland.Create(Now);
            var vm = HatchPresenter.Screen(s, null, "newest", Now, Lang.Vi, R);
            Assert.AreEqual("Sở hữu 7/24 · Hoạt động 6/8 · Kho trứng 3/7", vm.CapsText);
            Assert.AreEqual(1, vm.Slots.Count, "P1 chỉ 1 ô ấp");
            Assert.AreEqual(HatchSlotState.Ready, vm.Slots[0].State);
            Assert.AreEqual("Trứng Rồng Gió", vm.Slots[0].EggText);
            Assert.AreEqual(HatchPresenter.ClaimEndpoint, vm.Slots[0].Claim.Endpoint);
            CollectionAssert.AreEqual(new[] { "EGG_2", "EGG_3", "EGG_1" }, vm.Eggs.Select(e => e.EggId).ToArray());
            Assert.AreEqual("?", vm.Eggs[1].SpeciesText);
            Assert.IsTrue(vm.Eggs[0].Selected);
            Assert.AreEqual("Trứng Rồng Tuyết", vm.Detail.TitleText);
            Assert.AreEqual("Khá", vm.Detail.RarityText);
            Assert.AreEqual("Thời gian ấp 1g 0p", vm.Detail.TimeText);
            Assert.AreEqual("Họ Vũ long", vm.Detail.FamilyText);
            Assert.AreEqual("Nguồn: nhiệm vụ", vm.Detail.SourceText);
            Assert.IsFalse(vm.Start.Enabled);
            Assert.AreEqual("Không còn ô ấp trống", vm.Start.DisabledReasonText);

            var byRarity = HatchPresenter.Screen(s, "EGG_3", "rarity", Now, Lang.Vi, R);
            Assert.AreEqual("EGG_3", byRarity.Eggs[0].EggId);
            Assert.AreEqual("Trứng lai chưa rõ loài", byRarity.Detail.TitleText);
            Assert.AreEqual("Sắp: Độ hiếm", byRarity.SortText);
            var byTime = HatchPresenter.Screen(s, null, "time", Now, Lang.Vi, R);
            Assert.AreEqual("EGG_1", byTime.Eggs[0].EggId);
        }

        [Test]
        public void Claim_then_start_uses_the_single_nest()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            var job = s.Jobs.Single(j => j.Kind == JobKind.Incubate).Id;
            var r = server.Resolve("h1", HatchPresenter.ClaimEndpoint, job, "job_id=" + job);
            FakeServer.Apply(s, r);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            Assert.AreEqual(7, s.Dragons.Count);
            Assert.AreEqual(AgeStage.Baby, r.NewDragon.Age);
            Assert.IsTrue(r.CodexFirst);
            Assert.IsFalse(r.HatchPreserved);
            Assert.AreEqual(1, s.Quests.Lifetime["hatch_eggs"]);
            Assert.AreEqual("NOT_OWNED", server.Resolve("h2", HatchPresenter.ClaimEndpoint, job, "job_id=" + job).ErrorCode, "không nhận lần hai");

            var reveal = HatchPresenter.Reveal(r.NewDragon, r.HatchPreserved, r.CodexFirst, Lang.Vi, R);
            Assert.AreEqual("Rồng Gió", reveal.NameText);
            Assert.AreEqual("Mới trong Sách rồng", reveal.NewCodexText);
            Assert.AreEqual("dragon_profile?id=" + r.NewDragon.Id, reveal.Profile.Target);
            Assert.IsFalse(reveal.Preserved);
            Assert.AreEqual("Đã vào Đàn hoạt động", reveal.DestinationText);

            var vm = HatchPresenter.Screen(s, "EGG_1", "newest", Now, Lang.Vi, R);
            Assert.AreEqual(HatchSlotState.Empty, vm.Slots[0].State);
            Assert.IsTrue(vm.Start.Enabled);
            var start = server.Resolve("h3", HatchPresenter.StartEndpoint, "EGG_1", vm.Start.Payload);
            FakeServer.Apply(s, start);
            Assert.IsTrue(start.Accepted, start.ErrorCode);
            Assert.IsNull(s.Egg("EGG_1"));
            var running = HatchPresenter.Screen(s, null, "newest", Now + 60, Lang.Vi, R).Slots[0];
            Assert.AreEqual(HatchSlotState.Running, running.State);
            Assert.AreEqual("29:00", running.TimeText);
            Assert.AreEqual("HATCH_SLOT_FULL", server.Resolve("h4", HatchPresenter.StartEndpoint, "EGG_2",
                "egg_id=EGG_2&slot_id=1&preview_id=pv").ErrorCode);
        }

        [Test]
        public void Active_full_goes_to_sanctuary_and_owned_full_blocks_start()
        {
            var s = FakeIsland.Create(Now);
            s.ActiveCap = 6;
            var server = new FakeServer(s, R, () => Now);
            Assert.AreEqual("Đàn hoạt động đầy: rồng mới sẽ vào khu bảo tồn",
                HatchPresenter.Screen(s, null, "newest", Now, Lang.Vi, R).ActiveFullText);
            var r = server.Resolve("p1", HatchPresenter.ClaimEndpoint, "JOB_2", "job_id=JOB_2");
            FakeServer.Apply(s, r);
            Assert.IsTrue(r.HatchPreserved);
            Assert.AreEqual(6, s.Dragons.Count);
            Assert.AreEqual(2, s.PreservedCount, "1 rồng bảo tồn mẫu + rồng mới nở");
            var reveal = HatchPresenter.Reveal(r.NewDragon, true, false, Lang.Vi, R);
            Assert.IsTrue(reveal.Preserved);
            Assert.AreEqual("Đàn đầy, đã vào Khu bảo tồn", reveal.DestinationText);
            Assert.AreEqual("dragon_profile?id=" + r.NewDragon.Id, reveal.Profile.Target, "rồng bảo tồn vẫn có hồ sơ");
            Assert.IsNull(reveal.NewCodexText);

            // 6 hoạt động + 18 bảo tồn = 24 = owned cap HQ4.
            for (int i = s.PreservedCount; i < 18; i++) s.Preserved.Add(new DragonState { Id = "DRG_PX" + i, SpeciesId = "DRG_001" });
            var vm = HatchPresenter.Screen(s, null, "newest", Now, Lang.Vi, R);
            Assert.AreEqual("Sức chứa sở hữu đã đầy (24/24). Trứng vẫn an toàn.", vm.CapFullText);
            Assert.IsFalse(vm.Start.Enabled);
            Assert.AreEqual("DRAGON_CAP_FULL", server.Resolve("p2", HatchPresenter.StartEndpoint, "EGG_1",
                "egg_id=EGG_1&slot_id=1&preview_id=pv").ErrorCode);
            Assert.AreEqual(3, s.StoredEggs, "trứng không mất");
        }

        [Test]
        public void Earned_eggs_enter_storage_with_source()
        {
            var s = FakeIsland.Create(Now);
            s.Eggs.Clear();
            var empty = HatchPresenter.Screen(s, null, "newest", Now, Lang.Vi, R);
            Assert.AreEqual("Chưa có trứng. Trứng kiếm từ PvE lần đầu thắng và lai tạo.", empty.EmptyText);
            Assert.AreEqual("pve", empty.EmptyGo.Target);
            Assert.AreEqual("Chọn một trứng", empty.Start.DisabledReasonText);

            var server = new FakeServer(s, R, () => Now);
            var r = server.Resolve("w1", PvePresenter.ResolveEndpoint, "PVE_004", PvePresenter.Payload("PVE_004", new[] { "DRG_A2", "DRG_A3" }, "nearest", R));
            FakeServer.Apply(s, r);
            var egg = s.Eggs.Single();
            Assert.AreEqual("DRG_005", egg.SpeciesId);
            Assert.AreEqual("pve", egg.Source);
            Assert.AreEqual(Now, egg.ReceivedAt);
        }
    }
}
