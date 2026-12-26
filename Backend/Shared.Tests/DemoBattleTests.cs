using System;
using System.Linq;
using WingsToLight.Core.Network;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public sealed class DemoBattleTests
    {
        const long Now = 1800000000;
        const string Child = FakeIsland.GrowthChildId;
        static readonly P1Rules Rules = P1Rules.Default;

        static FakeReceipt Fight(IslandState s, string stage, string request, params string[] ids)
        {
            using var server = new FakeServer(s, Rules, () => Now, replaySeed: 123u);
            string payload = PvePresenter.Payload(stage, ids, "nearest", Rules);
            return server.Resolve(request, PvePresenter.ResolveEndpoint, stage, payload);
        }

        static IslandState Family()
        {
            var s = FakeIsland.CreateGrowth(Now);
            var d = s.Dragon(Child);
            d.Age = AgeStage.Juvenile;
            d.Skills.Add(new DragonSkill { Id = "SKL_001", Slot = 2, Level = 2 });
            return s;
        }

        [Test]
        public void Juvenile_battles_beside_parent_then_levels_only_on_receipt()
        {
            var s = FakeIsland.CreateGrowth(Now);
            Assert.AreEqual("DRAGON_INELIGIBLE", Fight(s, "PVE_001", "baby", Child).ErrorCode);
            s = Family();
            var d = s.Dragon(Child);
            var r = Fight(s, "PVE_004", "family", "DRG_A4", null, null, Child);
            Assert.IsTrue(r.Accepted && r.Battle.Win);
            var o = r.Battle;
            Assert.AreEqual(3, o.Portraits.Get(Child).Slot);
            Assert.AreEqual(AgeStage.Juvenile, o.Portraits.Get(Child).Age);
            Assert.IsTrue(o.Log.Any(x => x.Actor == Child && x.SkillId == "SKL_001" && x.Amount > 0));
            Assert.AreEqual((1, 2, 240), o.Progress[Child]);
            Assert.AreEqual(1, d.Level);
            Assert.AreEqual(0, d.Exp);
            FakeServer.Apply(s, r);
            Assert.AreEqual(2, d.Level);
            Assert.AreEqual(Child, s.Pve.LastLineup[3]);
            Assert.IsNull(s.Pve.LastLineup[1]);
            Assert.AreEqual(140, d.Exp);
            Assert.AreEqual(254, d.NextXp);
            long gold = s.Balance("gold");
            FakeServer.Apply(s, r);
            Assert.AreEqual(gold, s.Balance("gold"));
            Assert.AreEqual(140, d.Exp);
            d.Age = AgeStage.Adult;
            Assert.AreEqual(AgeStage.Juvenile, o.Portraits.Get(Child).Age);
            Assert.IsNotNull(DemoReplay.Playback(o, Rules));
        }

        [Test]
        public void Age_and_equipped_level_change_actual_hit_and_hp_without_changing_biology()
        {
            var s = Family();
            var d = s.Dragon(Child);
            var breath = d.Skills.Single(k => k.Id == "SKL_001");
            BattleOutcome Play() => Fight(s, "PVE_001", "fixed", Child).Battle;
            int Hit(BattleOutcome o) => o.Log.First(e => e.Actor == Child && e.SkillId == "SKL_001").Amount;
            var juvenile = Play();
            d.Age = AgeStage.Adult;
            var adult = Play();
            Assert.Greater(adult.HpMax[Child], juvenile.HpMax[Child]);
            Assert.Greater(Hit(adult), Hit(juvenile));
            breath.Level = 5;
            Assert.Greater(Hit(Play()), Hit(adult));
            breath.Slot = 0;
            Assert.IsFalse(Play().Log.Any(e => e.Actor == Child && e.SkillId == breath.Id));
            Assert.AreEqual(100, d.Health);
            Assert.AreEqual(100, d.Energy);
            Assert.AreEqual(100, d.Satiety);
        }

        [Test]
        public void Rarity_cap_discards_excess_xp_and_reports_actual_credit()
        {
            var s = Family();
            var d = s.Dragon(Child);
            d.Rarity = "Common";
            d.Level = 39;
            d.NextXp = (long)Math.Floor(100 * Math.Pow(d.Level, 1.35));
            d.Exp = d.NextXp.Value - 3;
            var r = Fight(s, "PVE_001", "cap", Child);
            Assert.AreEqual((39, 40, 3), r.Battle.Progress[Child]);
            FakeServer.Apply(s, r);
            Assert.AreEqual(40, d.Level);
            Assert.IsNull(d.NextXp);
            Assert.AreEqual(0, d.Exp);
            var result = PvePresenter.Result(s, r.Battle, Now, Lang.En, Rules);
            Assert.AreEqual("+3 XP", result.Xp.Single().Item2);
            var second = Fight(s, "PVE_001", "again", Child);
            Assert.AreEqual((40, 40, 0), second.Battle.Progress[Child]);
            FakeServer.Apply(s, second);
            Assert.AreEqual(0, d.Exp);
        }

        [Test]
        public void Equipped_river_dragon_can_outlast_one_shell_guard_but_not_a_pair_of_enemies()
        {
            var s = FakeIsland.Create(Now);
            s.Pve.FirstWins.Add("PVE_004");
            s.Pve.FirstWins.Add("PVE_005");
            var tank = Fight(s, "PVE_005", "l1", "DRG_A3").Battle;
            var pair = Fight(s, "PVE_006", "l1", "DRG_A3").Battle;
            Assert.IsTrue(tank.Win);
            Assert.IsTrue(tank.Log.Any(h => h.SkillId == "SKL_014" && h.Actor == "DRG_A3"));
            Assert.IsTrue(tank.Log.Any(h => h.SkillId == "SKL_025" && h.Cast));
            Assert.IsFalse(pair.Win);
        }

        // Same requests and team, with one passive learned at level 5 on the only dragon.
        static BattleOutcome[] Duels(string skill, string stage = "PVE_005", int count = 200)
        {
            var s = FakeIsland.Create(Now);
            s.Pve.FirstWins.Add("PVE_004");
            var d = s.Dragon("DRG_A3");
            d.Level = 25;
            d.Skills.Clear();
            if (skill != null) d.Skills.Add(new DragonSkill { Id = skill, Slot = 1, Level = 5 });
            string payload = PvePresenter.Payload(stage, new[] { "DRG_A3" }, "nearest", Rules);
            return Enumerable.Range(0, count).Select(i =>
            {
                using var server = new FakeServer(s, Rules, () => Now, replaySeed: unchecked(2654435761u * (uint)(i + 1)));
                return server.Resolve("duel-" + i, PvePresenter.ResolveEndpoint, stage, payload).Battle;
            }).ToArray();
        }

        [Test]
        public void Evasive_instinct_avoids_its_stated_share_of_direct_hits_and_replays_as_a_miss()
        {
            Assert.IsFalse(Duels(null, count: 20).Any(o => o.Log.Any(e => e.Dodged)));
            var fights = Duels("SKL_036");
            var attacks = fights.SelectMany(o => o.Log).Where(e => e.Actor == "enemy" && !e.Cast && !e.Heal).ToArray();
            var dodged = attacks.Where(e => e.Dodged).ToArray();
            Assert.That(attacks.Length, Is.GreaterThan(1000));
            Assert.That(dodged.Length / (double)attacks.Length, Is.InRange(.064, .104), "level 5 is 8.4%");
            Assert.IsTrue(dodged.All(e => e.Amount == 0 && !e.Crit && !e.Defeat && e.Target == "DRG_A3"));

            var fight = fights.First(o => o.Log.Any(e => e.Dodged));
            var dodge = fight.Log.First(e => e.Dodged);
            Assert.IsTrue(DemoReplay.Playback(fight, Rules).AdvanceTo(dodge.Tick)
                .Any(e => e.Tick == dodge.Tick && e.Flags == BattleReplayV1.HitMiss));
            var frame = ReplayPresenter.Frame(FakeIsland.Create(Now), fight, dodge.Tick - 1, dodge.Tick, Lang.Vi, Rules);
            Assert.IsTrue(frame.Floats.Any(f => f.Text == "Né"));
        }

        [Test]
        public void Retaliation_returns_a_share_of_the_hit_once_per_cooldown_and_never_chains()
        {
            var fights = Duels("SKL_005");
            Assert.IsTrue(fights.Any(o => o.Log.Any(e => e.Reflected)));
            foreach (var o in fights)
            {
                int ready = 0;
                for (int i = 0; i < o.Log.Count; i++)
                {
                    var e = o.Log[i];
                    if (!e.Reflected) continue;
                    var hit = o.Log[i - 1];
                    Assert.IsTrue(hit.Actor == "enemy" && hit.Target == e.Actor && hit.Tick == e.Tick && !hit.Reflected);
                    Assert.AreEqual("enemy", e.Target);
                    Assert.IsFalse(e.Crit);
                    // No shield on this dragon, so the recorded hit is the whole incoming damage.
                    if (!e.Defeat && e.Amount > 0) Assert.AreEqual(Math.Max(1, hit.Amount * 30 / 100), e.Amount);
                    Assert.GreaterOrEqual(e.Tick, ready);
                    ready = e.Tick + 50;
                }
                Assert.AreEqual(o.Win, o.EnemyHpMax <= o.Log.Where(e => e.Target == "enemy" && !e.Heal && !e.Cast).Sum(e => e.Amount));
                Assert.IsNotNull(DemoReplay.Playback(o, Rules));
            }
        }

        [Test]
        public void Quickened_rhythm_shortens_basic_attacks_but_not_skill_cooldowns()
        {
            int Gap(string skill)
            {
                var ticks = Duels(skill, count: 1)[0].Log.Where(e => e.Actor == "DRG_A3" && e.SkillId == null).Select(e => e.Tick).ToArray();
                return ticks[1] - ticks[0];
            }
            Assert.AreEqual(20, Gap(null));
            Assert.AreEqual(19, Gap("SKL_039"), "ceil(20 / 1.084)");

            int[] Casts()
            {
                var s = FakeIsland.Create(Now);
                s.Pve.FirstWins.Add("PVE_004");
                var d = s.Dragon("DRG_A3");
                d.Level = 10;
                d.Skills.Clear();
                d.Skills.Add(new DragonSkill { Id = "SKL_014", Slot = 1, Level = 1 });
                d.Skills.Add(new DragonSkill { Id = "SKL_039", Slot = 2, Level = 5 });
                return Fight(s, "PVE_005", "cast", "DRG_A3").Battle.Log
                    .Where(e => e.Actor == "DRG_A3" && e.SkillId == "SKL_014").Select(e => e.Tick).ToArray();
            }
            float cooldown = Rules.Skills.Get("SKL_014").Cooldowns[0] * 10;
            var hasted = Casts();
            Assert.Greater(hasted.Length, 1);
            for (int i = 1; i < hasted.Length; i++) Assert.GreaterOrEqual(hasted[i] - hasted[i - 1], cooldown);
        }

        [Test]
        public void Every_pinned_stage_resolves_from_five_slots_with_a_consistent_replay()
        {
            var s = Family();
            s.Account.HqLevel = 25;
            foreach (var stage in Rules.Pve.Stages)
            {
                var r = Fight(s, stage.Id, "team-" + stage.Id, "DRG_A1", "DRG_A2", Child, "DRG_A4", "DRG_A6");
                Assert.IsTrue(r.Accepted, r.ErrorCode);
                var o = r.Battle;
                Assert.AreEqual(stage.Enemies.Length, o.EnemyMaxima.Count);
                Assert.AreEqual(o.EnemyMaxima.Sum(), o.EnemyHpMax);
                Assert.AreEqual(5, o.Team.Count);
                Assert.That(o.Seconds, Is.InRange(1, PveCatalog.TimeoutSeconds));
                Assert.IsNotNull(DemoReplay.Playback(o, Rules));
                CollectionAssert.IsOrdered(o.Log.Select(h => h.Tick).ToArray());
                var hp = o.EnemyMaxima.ToArray();
                foreach (var e in o.Log.Where(e => e.Target == "enemy"))
                {
                    Assert.Greater(hp[e.EnemyIndex], 0);
                    hp[e.EnemyIndex] += e.Heal ? e.Amount : -e.Amount;
                    Assert.That(hp[e.EnemyIndex], Is.InRange(0, o.EnemyMaxima[e.EnemyIndex]));
                    Assert.AreEqual(hp[e.EnemyIndex] == 0, e.Defeat);
                }
                Assert.AreEqual(o.Win, hp.All(x => x == 0));
                if (!o.Win) Assert.IsEmpty(r.DragonXp);
                s.Pve.FirstWins.Add(stage.Id);
            }
        }
    }
}
