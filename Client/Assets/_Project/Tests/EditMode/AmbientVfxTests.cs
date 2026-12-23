using System;
using System.Linq;
using Dravio.Core.Media;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class AmbientVfxTests
    {
        static readonly V3 Right = new V3(1, 0, 0), Up = new V3(0, 1, 0);

        static void CheckDots(VfxBuffer dots, int tints)
        {
            for (int i = 0; i < dots.Count; i++)
            {
                var d = dots.Dots[i];
                Assert.That(d.Core, Is.InRange(0f, 1f));
                Assert.That(d.Edge, Is.InRange(0f, d.Core + .0001f));
                Assert.That(d.Tint, Is.InRange(0, tints - 1));
                Assert.IsFalse(float.IsNaN(d.At.X + d.At.Y + d.At.Z + d.Right.X + d.Up.Y));
            }
        }

        [Test]
        public void Chimney_smoke_starts_at_the_modelled_chimney_for_every_hall_level()
        {
            for (int level = 1; level <= 12; level++)
            {
                var mouth = BuildingShapes.HallChimney(5, level);
                var stone = BuildingShapes.Build(BuildingCatalog.Hq, 5, level).Parts["stone"];
                float top = stone.Where(p => Math.Abs(p.X - mouth.X) < .3f && Math.Abs(p.Z - mouth.Z) < .3f).Max(p => p.Y);
                Assert.AreEqual(top, mouth.Y, .01f, "level " + level);
            }
        }

        [Test]
        public void Smoke_is_thin_rises_and_never_pops()
        {
            var dots = new VfxBuffer(IslandLife.Capacity);
            var chimney = new V3(30, 3, 30);
            for (float t = 0; t < 12; t += .05f)
            {
                dots.Clear();
                IslandLife.AddSmoke(dots, chimney, t, 1, Right, Up);
                Assert.LessOrEqual(dots.Count, IslandLife.Puffs);
                CheckDots(dots, IslandLife.Tints);
                for (int i = 0; i < dots.Count; i++)
                {
                    Assert.Less(dots.Dots[i].Core, .45f);
                    float rise = dots.Dots[i].At.Y - chimney.Y;
                    Assert.That(rise, Is.InRange(0f, 1.76f));
                    if (rise < .02f || rise > 1.70f) Assert.Less(dots.Dots[i].Core, .06f);
                }
            }
        }

        [Test]
        public void Petals_stay_over_the_island_and_fade_before_wrapping()
        {
            var dots = new VfxBuffer(IslandLife.Capacity);
            foreach (var focus in new[] { new V3(32, 0, 32), new V3(2, 0, 60), new V3(0, 0, 0) })
                for (float t = 0; t < 300; t += .7f)
                {
                    dots.Clear();
                    IslandLife.AddPetals(dots, focus, BuildingCatalog.IslandSize, t, 1, Right, Up);
                    Assert.LessOrEqual(dots.Count, IslandLife.Petals);
                    CheckDots(dots, IslandLife.Tints);
                    for (int i = 0; i < dots.Count; i++)
                    {
                        var at = dots.Dots[i].At;
                        Assert.That(at.X, Is.InRange(-.4f, BuildingCatalog.IslandSize + .4f));
                        Assert.That(at.Z, Is.InRange(0f, (float)BuildingCatalog.IslandSize));
                        float edge = IslandLife.PetalField / 2 - Math.Max(Math.Abs(at.X - focus.X), Math.Abs(at.Z - focus.Z));
                        if (edge < .1f) Assert.Less(dots.Dots[i].Core, .2f);
                    }
                }
        }

        [Test]
        public void Panning_the_camera_leaves_a_petal_where_it_was()
        {
            var a = new VfxBuffer(IslandLife.Capacity);
            var b = new VfxBuffer(IslandLife.Capacity);
            IslandLife.AddPetals(a, new V3(32, 0, 32), BuildingCatalog.IslandSize, 5, 1, Right, Up);
            IslandLife.AddPetals(b, new V3(33, 0, 31), BuildingCatalog.IslandSize, 5, 1, Right, Up);
            int same = 0;
            for (int i = 0; i < a.Count; i++)
                for (int j = 0; j < b.Count; j++)
                    if ((a.Dots[i].At - b.Dots[j].At).Length < .001f) same++;
            Assert.Greater(same, IslandLife.Petals / 2);
        }

        [Test]
        public void A_full_island_never_overflows_the_shared_buffer()
        {
            var dots = new VfxBuffer(IslandLife.Capacity);
            IslandLife.AddSmoke(dots, V3.Zero, 2, 1, Right, Up);
            for (int i = 0; i < IslandLife.MaxHarvests; i++) IslandLife.AddHarvest(dots, V3.Zero, 1.4f, 2, 1.3f, Right, Up);
            IslandLife.AddPetals(dots, new V3(32, 0, 32), BuildingCatalog.IslandSize, 2, 1, Right, Up);
            Assert.LessOrEqual(dots.Count, IslandLife.Capacity);
            CheckDots(dots, IslandLife.Tints);
            for (int i = 0; i < 500; i++) dots.Add(V3.Zero, Right, Up, 1, 1, 0);
            Assert.AreEqual(IslandLife.Capacity, dots.Count);
        }

        static BattleReplayV1.Event Hit(int skill = 0, int flags = 0, long amount = 20, bool counter = false) =>
            new BattleReplayV1.Event { Kind = BattleReplayV1.Kind.Hit, Amount = amount, Skill = skill, Flags = flags, Counter = counter };

        [Test]
        public void Only_recorded_facts_choose_a_battle_cue()
        {
            Assert.AreEqual(BattleVfx.Kind.Hit, BattleVfx.Choose(Hit(), 0));
            Assert.AreEqual(BattleVfx.Kind.Skill, BattleVfx.Choose(Hit(1), 0));
            Assert.AreEqual(BattleVfx.Kind.Counter, BattleVfx.Choose(Hit(1, counter: true), 0));
            Assert.AreEqual(BattleVfx.Kind.Hit, BattleVfx.Choose(Hit(5, BattleReplayV1.HitReflect, counter: true), 0));
            Assert.AreEqual(BattleVfx.Kind.Hit, BattleVfx.Choose(Hit(0, BattleReplayV1.HitDot), 0));
            Assert.AreEqual(BattleVfx.Kind.Hit, BattleVfx.Choose(Hit(901), 0), "a boss phase is not a skill");
            Assert.AreEqual(BattleVfx.Kind.None, BattleVfx.Choose(Hit(36, BattleReplayV1.HitMiss), 0));
            Assert.AreEqual(BattleVfx.Kind.None, BattleVfx.Choose(Hit(0, BattleReplayV1.HitShielded, 0), 0));
            var heal = new BattleReplayV1.Event { Kind = BattleReplayV1.Kind.Heal, Amount = 12 };
            Assert.AreEqual(BattleVfx.Kind.Heal, BattleVfx.Choose(heal, 0));
            Assert.AreEqual(BattleVfx.Kind.LifeSap, BattleVfx.Choose(heal, 4), "server heal after casting SKL_004");
            heal.Skill = 4;
            Assert.AreEqual(BattleVfx.Kind.LifeSap, BattleVfx.Choose(heal, 0));
            heal.Shield = true;
            Assert.AreEqual(BattleVfx.Kind.None, BattleVfx.Choose(heal, 4));
            Assert.AreEqual(BattleVfx.Kind.None, BattleVfx.Choose(new BattleReplayV1.Event { Kind = BattleReplayV1.Kind.Cast }, 4));
        }

        [Test]
        public void Nine_elements_have_their_own_tint()
        {
            var ids = new[] { "fire", "wood", "earth", "lightning", "water", "ice", "wind", "light", "dark" };
            Assert.AreEqual(ids.Length, BattleVfx.ElementCount);
            CollectionAssert.AreEquivalent(Enumerable.Range(0, 9), ids.Select(BattleVfx.Tint));
            foreach (var id in ids) Assert.AreEqual(id, BattleVfx.ElementId(BattleVfx.Tint(id)));
            Assert.AreEqual(BattleVfx.Neutral, BattleVfx.Tint(null));
            foreach (var enemy in PveCatalog.P1.Enemies.Values)
                Assert.AreNotEqual(BattleVfx.Neutral, BattleVfx.Tint(enemy.Element), enemy.Id);
        }

        [Test]
        public void Battle_cues_fit_their_budget_and_end_on_time()
        {
            foreach (BattleVfx.Kind kind in Enum.GetValues(typeof(BattleVfx.Kind)))
            {
                float life = BattleVfx.Duration(kind);
                for (float age = -1; age < life + 2; age += .1f)
                    foreach (var source in new[] { new V3(-4, 1, 0), new V3(0, 1, 0) })
                    {
                        var dots = new VfxBuffer(200);
                        BattleVfx.Add(dots, kind, 3, 11, age, V3.Zero, new V3(0, 1, 0), source, 1.2f, Right, Up);
                        Assert.LessOrEqual(dots.Count, BattleVfx.MaxDots, kind.ToString());
                        CheckDots(dots, BattleVfx.Tints);
                        if (age < 0 || age >= life) Assert.AreEqual(0, dots.Count);
                    }
            }
        }

        [Test]
        public void Shake_and_flash_stay_within_the_game_feel_limits()
        {
            float widest = 0;
            for (float age = -1; age < 4; age += .01f)
            {
                BattleVfx.Shake(age, out float x, out float y);
                widest = Math.Max(widest, Math.Max(Math.Abs(x), Math.Abs(y)));
                if (age <= 0 || age >= BattleVfx.ShakeTicks) Assert.AreEqual(0f, x + y);
                Assert.That(BattleVfx.Flash(age), Is.InRange(0f, 1f));
            }
            Assert.That(widest, Is.InRange(.02f, .06f));
            Assert.AreEqual(0f, BattleVfx.Flash(BattleVfx.FlashTicks));
            Assert.IsTrue(BattleVfx.Shakes(BattleVfx.Kind.Skill) && BattleVfx.Shakes(BattleVfx.Kind.Counter));
            Assert.IsFalse(BattleVfx.Shakes(BattleVfx.Kind.Hit) || BattleVfx.Shakes(BattleVfx.Kind.LifeSap));
        }

        [Test]
        public void Demo_projection_names_the_skill_and_counter_without_changing_health()
        {
            var b = new BattleOutcome { StageId = "PVE_006", EnemyId = "ENM_005", EnemyHpMax = 100, Seconds = 4, Win = true };
            b.Team.Add("A");
            b.HpMax.Add("A", 120);
            b.Log.Add(new BattleEvent { Tick = 3, Actor = "A", Target = "enemy", Amount = 31, Counter = true, SkillId = "SKL_001" });
            b.Log.Add(new BattleEvent { Tick = 5, Actor = "enemy", Target = "A", Amount = 17 });
            b.Log.Add(new BattleEvent { Tick = 9, Actor = "A", Target = "A", Amount = 14, Heal = true, SkillId = "SKL_004" });
            var play = DemoReplay.Playback(b, P1Rules.Default);
            var cues = play.AdvanceTo(9).Select(ev => BattleVfx.Choose(ev, 0)).ToArray();
            CollectionAssert.AreEqual(new[] { BattleVfx.Kind.Counter, BattleVfx.Kind.Hit, BattleVfx.Kind.LifeSap }, cues);
            Assert.AreEqual(69, play.Units[1].Hp);
            Assert.AreEqual(117, play.Units[0].Hp);
        }
    }
}
