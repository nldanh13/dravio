using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class DemoGrowthTests
    {
        const long Now = 1_800_000_000;
        const int Hour = 3600;
        static IslandState Island(out DragonState d, string species = "DRG_001", int satiety = 100,
            AgeStage age = AgeStage.Baby, int energy = 100, int health = 100, bool preserved = false)
        {
            var s = new IslandState();
            d = new DragonState
            {
                Id = "test", SpeciesId = species, Age = age, BornAt = Now,
                Satiety = satiety, Health = health, Energy = energy
            };
            (preserved ? s.Preserved : s.Dragons).Add(d);
            DemoGrowth.Begin(d, Now, preserved);
            return s;
        }

        [TestCase(3600, "age=Baby&food=2", 2)]
        [TestCase(4860, "age=Juvenile&food=4", 4)]
        public void Manual_feed_rechecks_the_displayed_quote_after_hunger_or_growth(int delay, string fresh, int food)
        {
            var s = Island(out var d, satiety: 99);
            s.Balances["food"] = 100;
            var rules = P1Rules.Default;
            var server = new FakeServer(s, rules, () => Now + delay);
            string shown = DragonPresenter.GrowthFeedQuote(d, rules);
            Assert.AreEqual("age=Baby&food=1", shown);
            var stale = server.Resolve("first", "UI_dragon_profile_feed", d.Id, shown);
            Assert.False(stale.Accepted);
            Assert.AreEqual("PREVIEW_EXPIRED", stale.ErrorCode);
            Assert.IsEmpty(stale.BalanceDelta);
            Assert.AreEqual(100, s.Balance("food"));
            Assert.AreEqual(fresh, DragonPresenter.GrowthFeedQuote(d, rules));
            var accepted = server.Resolve("second", "UI_dragon_profile_feed", d.Id, fresh);
            Assert.True(accepted.Accepted);
            FakeServer.Apply(s, accepted);
            Assert.AreEqual(100 - food, s.Balance("food"));
            Assert.AreEqual(100, d.Satiety);
            Assert.AreSame(accepted, server.Resolve("second", "UI_dragon_profile_feed", d.Id, fresh));
        }

        [Test]
        public void Food_given_by_hand_is_experience_also_when_the_dragon_is_full()
        {
            var s = Island(out var d, satiety: 90, age: AgeStage.Adult);
            s.Balances["food"] = 1000;
            var server = new FakeServer(s, P1Rules.Default, () => Now);
            int sent = 0;
            FakeReceipt Feed(string payload)
            {
                var r = server.Resolve("r" + ++sent, "UI_dragon_profile_feed", d.Id, payload);
                if (r.Accepted) FakeServer.Apply(s, r);
                return r;
            }
            // Level 1 needs 100. The meal of 30 fills the dragon and teaches 30.
            Assert.True(Feed(DragonPresenter.GrowthFeedQuote(d, P1Rules.Default)).Accepted);
            Assert.AreEqual((970L, 100, 1, 30L), (s.Balance("food"), d.Satiety, d.Level, d.Exp));
            Assert.True(Feed("nourish=75").Accepted);
            Assert.AreEqual((895L, 100, 2, 5L), (s.Balance("food"), d.Satiety, d.Level, d.Exp));
            Assert.AreEqual("INSUFFICIENT_FOOD", Feed("nourish=896").ErrorCode);
            Assert.AreEqual("INVALID_QUANTITY", Feed("nourish=0").ErrorCode);
            Assert.AreEqual("INVALID_QUANTITY", Feed("nourish=2000000000").ErrorCode, "more than the level cap can use");
            d.Evolving = true;
            Assert.AreEqual("BUSY", Feed("nourish=1").ErrorCode);
            Assert.AreEqual(895, s.Balance("food"));
        }

        [Test]
        public void Extra_food_also_fills_a_hungry_dragon_but_never_past_full()
        {
            var s = Island(out var d, satiety: 98, age: AgeStage.Adult);
            s.Balances["food"] = 1000;
            var server = new FakeServer(s, P1Rules.Default, () => Now);
            FakeServer.Apply(s, server.Resolve("a", "UI_dragon_profile_feed", d.Id, "nourish=3"));
            Assert.AreEqual((99, 3L), (d.Satiety, d.Exp));
            FakeServer.Apply(s, server.Resolve("b", "UI_dragon_profile_feed", d.Id, "nourish=50"));
            Assert.AreEqual((100, 53L), (d.Satiety, d.Exp));
        }

        [Test]
        public void Research_slows_hunger_and_speeds_rest_without_losing_short_ticks()
        {
            var ticking = Island(out var a, energy: 0);
            var jumping = Island(out var b, energy: 0);
            foreach (var s in new[] { ticking, jumping })
            {
                s.Research.Levels["TEC_005"] = 3; // hunger -15%
                s.Research.Levels["TEC_007"] = 3; // rest +15%
            }
            for (int i = 1; i <= 4 * Hour; i++) DemoGrowth.Advance(ticking, Now + i);
            DemoGrowth.Advance(jumping, Now + 4 * Hour);
            Assert.AreEqual((b.Satiety, b.Energy, b.Age), (a.Satiety, a.Energy, a.Age));
            Assert.AreEqual(69, a.Energy, "15 points an hour plus 15%");
            for (int i = 1; i <= 16; i++) DemoGrowth.Advance(ticking, Now + (4 + i) * Hour);
            Assert.AreEqual(83, a.Satiety, "17 points in 20 hours instead of 20");
        }

        [Test]
        public void Growth_research_shortens_the_stage_already_running()
        {
            var s = Island(out var d);
            DemoGrowth.Advance(s, Now + 4300);
            s.Research.Levels["TEC_028"] = 3; // 5400 s / 1.15, minus the well-fed 10% = 4226 s
            DemoGrowth.Advance(s, Now + 4301);
            Assert.AreEqual(AgeStage.Juvenile, d.Age);
            long next = DemoGrowth.NextAt(d);
            Assert.That(next - Now - 4300, Is.InRange(25356, 25358), "32400 s / 1.15, minus 10%");
            DemoGrowth.Advance(s, next - 1);
            Assert.AreEqual(AgeStage.Juvenile, d.Age);
            DemoGrowth.Advance(s, next);
            Assert.AreEqual(AgeStage.Adult, d.Age);
        }

        [TestCase("DRG_001", 4860, 29160)]
        [TestCase("DRG_006", 6480, 38880)]
        [TestCase("DRG_011", 9720, 58320)]
        public void Well_fed_hatchlings_match_verified_idle_boundaries(string id, int baby, int juvenile)
        {
            var s = Island(out var d, id);
            Assert.True(DemoGrowth.WellFed(d));
            Assert.AreEqual(Now + baby, DemoGrowth.NextAt(d));
            DemoGrowth.Advance(s, Now + baby - 1);
            Assert.AreEqual(AgeStage.Baby, d.Age);
            Assert.AreEqual(baby - 1, DemoGrowth.Elapsed(d));
            DemoGrowth.Begin(d, Now + baby - 1);
            Assert.AreEqual(Now + baby, DemoGrowth.NextAt(d), "A second registration cannot restart growth.");
            Assert.True(DemoGrowth.Advance(s, Now + baby));
            Assert.AreEqual(AgeStage.Juvenile, d.Age);
            Assert.AreEqual(0, DemoGrowth.Elapsed(d));
            Assert.AreEqual(juvenile, DemoGrowth.Duration(d));
            DemoGrowth.Advance(s, Now + baby + juvenile - 1);
            Assert.AreEqual(AgeStage.Juvenile, d.Age);
            Assert.True(DemoGrowth.Advance(s, Now + baby + juvenile));
            Assert.AreEqual(AgeStage.Adult, d.Age);
            Assert.AreEqual(0, DemoGrowth.NextAt(d));
            Assert.False(DemoGrowth.WellFed(d));
            Assert.AreEqual(Now, d.BornAt);
            Assert.AreEqual(100 - (baby + juvenile) / Hour, d.Satiety);
        }

        [TestCase(0, 4860)]
        [TestCase(1, 5400)]
        public void Feeding_after_a_dip_below_75_only_helps_the_following_stage(int extraSeconds, int expected)
        {
            var s = Island(out var d, satiety: 76);
            Assert.AreEqual(Now + 5400, DemoGrowth.NextAt(d), "Forecast accounts for hunger before the deadline.");
            DemoGrowth.Advance(s, Now + Hour + extraSeconds);
            Assert.AreEqual(75, d.Satiety);
            DemoGrowth.SetSatiety(d, 100);
            Assert.AreEqual(Now + expected, DemoGrowth.NextAt(d));
            DemoGrowth.Advance(s, Now + expected);
            Assert.AreEqual(AgeStage.Juvenile, d.Age);
            Assert.True(DemoGrowth.WellFed(d));
            Assert.AreEqual(Now + expected + 29160, DemoGrowth.NextAt(d));
        }

        [Test]
        public void Repeated_ticks_match_one_jump_past_work_growth_recovery_and_conservation()
        {
            var left = Island(out var a, "DRG_011", energy: 90, health: 55);
            var right = Island(out var b, "DRG_011", energy: 90, health: 55);
            foreach (var d in new[] { a, b })
                d.Task = new DragonTask { Kind = "production", EndAt = Now + 5 * Hour + 103 };
            const long stop = Now + 94 * Hour;
            DemoGrowth.Advance(left, stop);
            for (long t = Now; t < stop; t += 239) DemoGrowth.Advance(right, t);
            DemoGrowth.Advance(right, stop);
            Assert.AreEqual(AgeStage.Adult, a.Age);
            Assert.AreEqual(0, a.Satiety);
            Assert.AreEqual(100, a.Energy);
            Assert.Less(a.Health, 100);
            Assert.AreEqual((a.Age, a.Satiety, a.Health, a.Energy), (b.Age, b.Satiety, b.Health, b.Energy));
            Assert.False(DemoGrowth.Advance(right, stop));
            Assert.False(DemoGrowth.Advance(right, stop - Hour));
            DemoGrowth.Advance(right, long.MaxValue);
            Assert.AreEqual(30, b.Health);
            Assert.AreEqual(1, right.Dragons.Count);
            Assert.AreEqual(0, b.Exp);
        }

        [Test]
        public void Rest_heals_only_until_satiety_50_and_evolution_does_not_catch_up()
        {
            var s = Island(out var d, satiety: 51, energy: 12, health: 60);
            DemoGrowth.Advance(s, Now + 2 * Hour);
            Assert.AreEqual((49, 42, 65), (d.Satiety, d.Energy, d.Health));
            d.Evolving = true;
            Assert.AreEqual(0, DemoGrowth.NextAt(d));
            Assert.False(DemoGrowth.Advance(s, Now + 100 * Hour));
            d.Evolving = false;
            Assert.AreEqual(Now + 98 * Hour + 5400 + 32400, DemoGrowth.NextAt(d));
            Assert.AreEqual((49, 42, 65), (d.Satiety, d.Energy, d.Health));
        }

        [Test]
        public void Storing_and_resuming_settles_entry_freezes_every_meter_and_preserves_cooldowns()
        {
            var s = Island(out var d, energy: 20, health: 50);
            d.BreedReadyAt = Now + Hour;
            DemoGrowth.SetPreserved(d, true, Now + Hour);
            s.Dragons.Remove(d);
            s.Preserved.Add(d);
            Assert.AreEqual((99, 35, 55), (d.Satiety, d.Energy, d.Health));
            Assert.AreEqual(0, DemoGrowth.NextAt(d));
            Assert.AreEqual(Hour, DemoGrowth.Elapsed(d));
            Assert.False(DemoGrowth.Advance(s, Now + 48 * Hour));
            DemoGrowth.SetSatiety(d, 100);
            s.Preserved.Clear();
            s.Dragons.Add(d);
            DemoGrowth.SetPreserved(d, false, Now + 48 * Hour);
            Assert.AreEqual(Now + Hour, d.BreedReadyAt);
            Assert.AreEqual((99, 35, 55), (d.Satiety, d.Energy, d.Health));
            Assert.AreEqual(Now + 47 * Hour + 4860, DemoGrowth.NextAt(d));
            DemoGrowth.Advance(s, DemoGrowth.NextAt(d));
            Assert.AreEqual(AgeStage.Juvenile, d.Age);
        }

        [Test]
        public void Newborn_in_storage_waits_for_activation_and_legacy_islands_do_not_age()
        {
            var s = Island(out var d, preserved: true);
            Assert.AreEqual(0, DemoGrowth.NextAt(d));
            s.Preserved.Remove(d);
            s.Dragons.Add(d);
            DemoGrowth.SetPreserved(d, false, Now + 50 * Hour);
            Assert.AreEqual(Now + 50 * Hour + 4860, DemoGrowth.NextAt(d));

            var legacy = FakeIsland.Create(Now);
            var original = legacy.Dragon("DRG_A5");
            Assert.False(DemoGrowth.IsTracked(original));
            Assert.False(DemoGrowth.Advance(legacy, Now + 30 * 86400));
            Assert.AreEqual(AgeStage.Baby, original.Age);
            var unknown = new DragonState { SpeciesId = "unknown" };
            DemoGrowth.Begin(unknown, Now);
            Assert.False(DemoGrowth.IsTracked(unknown));
            Assert.Zero(DemoGrowth.NextAt(unknown));
            Assert.Zero(DemoGrowth.NextAt(null));
        }

        [Test]
        public void Fake_server_roster_moves_pause_the_stage_and_resume_before_combat()
        {
            long now = Now;
            var s = FakeIsland.CreateGrowth(now);
            var server = new FakeServer(s, P1Rules.Default, () => now);
            var child = s.Dragon(FakeIsland.GrowthChildId);
            long original = DemoGrowth.NextAt(child);
            long food = s.Balance("food");
            Assert.IsNotNull(PvePresenter.Ineligible(child, now));
            now += 1800;
            void Move(string destination)
            {
                var receipt = server.Resolve("move-" + destination, DragonPresenter.RosterMoveEndpoint,
                    child.Id, "dragon_id=" + child.Id + "&destination=" + destination);
                Assert.True(receipt.Accepted, receipt.ErrorCode);
                FakeServer.Apply(s, receipt);
            }
            Move("preserved");
            Assert.AreEqual(1800, DemoGrowth.Elapsed(child));
            now += 24 * Hour;
            server.AdvanceTo(now);
            Assert.AreEqual(0, DemoGrowth.NextAt(child));
            Assert.AreEqual(100, child.Satiety);
            Move("active");
            Assert.AreEqual(original + 24 * Hour, DemoGrowth.NextAt(child));
            now = DemoGrowth.NextAt(child);
            Assert.True(server.AdvanceTo(now).Exists(c => c.Biology));
            Assert.IsNull(PvePresenter.Ineligible(child, now));
            Assert.AreEqual(AgeStage.Juvenile, child.Age);
            Assert.AreEqual(food, s.Balance("food"));
            Assert.AreEqual(0, child.Exp);
            Assert.False(server.AdvanceTo(now).Exists(c => c.Biology));
        }

        [Test]
        public void All_species_catch_up_to_the_same_state_in_one_jump_or_many_ticks()
        {
            foreach (var def in SpeciesCatalog.P1.All)
            {
                var left = Island(out var a, def.Id);
                var right = Island(out var b, def.Id);
                long next = DemoGrowth.NextAt(a);
                DemoGrowth.Advance(left, next);
                Assert.AreEqual(AgeStage.Juvenile, a.Age, def.Id);
                long adult = DemoGrowth.NextAt(a);
                for (long t = next + 177; t < adult; t += 177) DemoGrowth.Advance(left, t);
                DemoGrowth.Advance(left, adult);
                DemoGrowth.Advance(right, adult);
                Assert.AreEqual(AgeStage.Adult, a.Age, def.Id);
                Assert.AreEqual((a.Age, a.Satiety, a.Energy, a.Health), (b.Age, b.Satiety, b.Energy, b.Health), def.Id);
            }
        }
    }
}
