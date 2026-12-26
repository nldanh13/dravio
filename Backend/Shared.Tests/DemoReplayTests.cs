using System.Linq;
using WingsToLight.Core.Network;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class DemoReplayTests
    {
        static readonly P1Rules Rules = P1Rules.Default;
        const long Now = 1_800_000_000;
        const string Ally = "DRG_A4";

        static BattleOutcome TwoFoes()
        {
            var battle = new BattleOutcome
            {
                StageId = "PVE_006", EnemyId = "ENM_005", EnemyHpMax = 300, Seconds = 4, Win = true,
            };
            battle.Team.Add(Ally);
            battle.HpMax.Add(Ally, 120);
            battle.EnemyMaxima.AddRange(new[] { 100, 200 });
            return battle;
        }

        [Test]
        public void Portrait_freezes_position_age_and_visible_traits_when_the_roster_changes()
        {
            var state = FakeIsland.CreateGrowth(Now);
            var hero = state.Dragon(Ally);
            hero.Nickname = "Gió";
            hero.Age = AgeStage.Juvenile;
            hero.KnownGenes["base_color"] = "palette_a";
            hero.KnownGenes["atk"] = "7";
            var battle = TwoFoes();
            battle.Portraits = DemoReplay.Capture(state, battle, new[] { null, null, null, null, Ally });
            var before = battle.Portraits.Get(Ally);
            hero.KnownGenes.Clear();
            hero.Age = AgeStage.Adult;
            hero.Nickname = "Mây";
            Assert.AreEqual(AgeStage.Juvenile, before.Age);
            Assert.AreEqual("palette_a", before.Traits["base_color"]);
            Assert.IsFalse(before.Traits.ContainsKey("atk"));
            Assert.AreEqual(4, DemoReplay.Playback(battle, Rules).Units[0].Position);
            var card = ReplayPresenter.Frame(state, battle, -1, 0, Lang.Vi, Rules).Cards.Single();
            Assert.AreEqual("Gió", card.NameText);
            Assert.AreEqual(before.Element, card.ElementId);
        }

        [Test]
        public void Casting_healing_blocking_and_knockouts_keep_each_foe_distinct()
        {
            var state = FakeIsland.Create(Now);
            var b = TwoFoes();
            b.Log.Add(new BattleEvent { Tick = 5, Actor = Ally, Target = "enemy", EnemyIndex = 1, Amount = 70, Crit = true });
            b.Log.Add(new BattleEvent { Tick = 7, Actor = "enemy", EnemyActorIndex = 0, Target = "enemy", EnemyIndex = 1, Amount = 30, Heal = true });
            b.Log.Add(new BattleEvent { Tick = 9, Actor = Ally, Target = Ally, Cast = true, SkillId = "SKL_057" });
            b.Log.Add(new BattleEvent { Tick = 15, Actor = Ally, Target = "enemy", EnemyIndex = 0, Amount = 100, Defeat = true });
            b.Log.Add(new BattleEvent { Tick = 17, Actor = "enemy", EnemyIndex = 1, Target = Ally, Amount = 0 });
            b.Log.Add(new BattleEvent { Tick = 30, Actor = Ally, Target = "enemy", EnemyIndex = 1, Amount = 160, Defeat = true });
            var replay = DemoReplay.Playback(b, Rules);
            Assert.AreEqual("ENM_005", replay.Units[1].Ref);
            Assert.AreEqual("ENM_006", replay.Units[2].Ref);
            Assert.AreEqual(BattleReplayV1.HitCrit, replay.AdvanceTo(5).Single().Flags);
            var heal = replay.AdvanceTo(7).Single();
            Assert.AreEqual(BattleReplayV1.Kind.Heal, heal.Kind);
            Assert.AreEqual(1, heal.Source);
            Assert.AreEqual(2, heal.Entity);
            Assert.AreEqual(100, replay.Units[1].Hp);
            Assert.AreEqual(160, replay.Units[2].Hp);
            Assert.AreEqual(BattleReplayV1.Kind.Cast, replay.AdvanceTo(9).Single().Kind);
            var actions = ReplayPresenter.Frame(state, b, 5, 9, Lang.En, Rules).Floats;
            Assert.AreEqual("+30", actions[0].Text);
            Assert.AreEqual(Rules.Skills.Get("SKL_057").Name.Get(Lang.En), actions[1].Skill);
            Assert.IsEmpty(actions[1].Text);
            var blocked = replay.AdvanceTo(17).Last();
            Assert.AreEqual(BattleReplayV1.HitShielded, blocked.Flags);
            Assert.AreEqual(120, replay.Units[0].Hp);
            Assert.IsTrue(replay.Units[1].Defeated);
            Assert.AreEqual(160f / 300f, ReplayPresenter.Frame(state, b, 9, 17, Lang.En, Rules).EnemyHp01);
            Assert.IsEmpty(replay.AdvanceTo(17));
            replay.AdvanceTo(40);
            Assert.IsTrue(replay.Finished);
            Assert.IsTrue(replay.Units[2].Defeated);
            replay.AdvanceTo(5);
            Assert.IsFalse(replay.Units[1].Defeated);
            Assert.AreEqual(130, replay.Units[2].Hp);
        }

        [Test]
        public void Grown_child_and_parent_replay_the_settled_demo_at_any_speed_without_granting_xp_again()
        {
            long now = Now;
            var state = FakeIsland.CreateGrowth(now);
            var child = state.Dragon(FakeIsland.GrowthChildId);
            var server = new FakeServer(state, Rules, () => now);
            now = DemoGrowth.NextAt(child);
            server.AdvanceTo(now);
            const string stage = "PVE_004";
            var payload = PvePresenter.Payload(stage, new[] { child.Id, Ally }, "nearest", Rules);
            var result = server.Resolve("family-replay", PvePresenter.ResolveEndpoint, stage, payload);
            Assert.IsTrue(result.Accepted, result.ErrorCode);
            var b = result.Battle;
            var snapshot = b.Portraits.Get(child.Id);
            Assert.AreEqual(AgeStage.Juvenile, snapshot.Age);
            Assert.AreEqual(child.SpeciesId, snapshot.SpeciesId);
            Assert.IsTrue(b.Log.Any(e => e.Actor == child.Id && e.SkillId != null));
            var xp = child.Exp;
            var replay = DemoReplay.Playback(b, Rules);
            foreach (int step in ReplayPresenter.Speeds)
            {
                replay.Reset();
                int previous = -1, count = 0;
                while (!replay.Finished)
                {
                    replay.AdvanceTo(previous + step);
                    var frame = ReplayPresenter.Frame(state, b, previous, replay.Tick, Lang.Vi, Rules);
                    for (int i = 0; i < b.Team.Count; i++)
                        Assert.AreEqual(replay.Units[i].Hp01, frame.Cards[i].Hp01);
                    Assert.AreEqual(replay.Units.Last().Hp01, frame.EnemyHp01);
                    count += frame.Floats.Count;
                    previous = replay.Tick;
                }
                Assert.AreEqual(b.Log.Count, count);
            }
            Assert.AreEqual(xp, child.Exp);
        }

        [Test]
        public void Invalid_positions_or_unordered_events_never_reach_the_arena()
        {
            var b = TwoFoes();
            b.Log.Add(new BattleEvent { Tick = 5, Actor = Ally, Target = "enemy", EnemyIndex = 2 });
            Assert.IsNull(DemoReplay.Playback(b, Rules));
            b.Log[0].EnemyIndex = 1;
            b.Log.Add(new BattleEvent { Tick = 4, Actor = Ally, Target = "enemy" });
            Assert.IsNull(DemoReplay.Playback(b, Rules));
            b.Log.Clear();
            b.EnemyHpMax++;
            Assert.IsNull(DemoReplay.Playback(b, Rules));
        }
    }
}
