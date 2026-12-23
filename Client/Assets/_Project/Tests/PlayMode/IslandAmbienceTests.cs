#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    [Category("Gameplay")]
    public sealed class IslandAmbienceTests
    {
        const long Now = 1800000000;
        IslandWorld _world;
        bool _motion;
        float _night;
        float? _forced;

        [SetUp]
        public void SetUp()
        {
            _motion = DisplaySettings.ReducedMotion;
            _night = NightBorder.Level;
            _forced = DayNightLight.Forced;
            DayNightLight.Forced = 0f;
            DisplaySettings.ReducedMotion = false;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_world != null) Object.Destroy(_world.gameObject);
            yield return null;
            DisplaySettings.ReducedMotion = _motion;
            DayNightLight.Forced = _forced;
            NightBorder.Level = _night;
            MeshKit.SetNight(_night);
        }

        [UnityTest]
        public IEnumerator Full_producers_glow_until_collected_and_reduced_motion_keeps_only_a_still_cue()
        {
            var rules = P1Rules.Default;
            var buildings = BuildingPresenter.Scene(FakeIsland.Create(Now), Now, Lang.Vi, rules.Buildings);
            foreach (var b in buildings) b.BubbleFull = b.BubblePending = false;
            _world = IslandWorld.Create();
            _world.Sync(buildings, null);
            yield return null;
            yield return null;
            var life = _world.GetComponentInChildren<IslandAmbience>();
            var renderer = life.GetComponent<MeshRenderer>();
            Assert.AreEqual(0, life.HarvestCount);
            Assert.Greater(life.DotCount, 0, "smoke and petals");
            Assert.IsTrue(renderer.enabled);
            Assert.IsEmpty(life.GetComponentsInChildren<Collider>());

            var hq = buildings.Single(b => b.TypeId == BuildingCatalog.Hq);
            hq.BubbleFull = true; // Any framed building will do; only the flag matters here.
            _world.Sync(buildings, null);
            yield return null;
            Assert.AreEqual(1, life.HarvestCount);
            hq.BubblePending = true;
            _world.Sync(buildings, null);
            yield return null;
            Assert.AreEqual(0, life.HarvestCount, "a pending harvest stops the cue");

            hq.BubblePending = false;
            _world.Sync(buildings, null);
            DisplaySettings.ReducedMotion = true;
            yield return null;
            Assert.AreEqual(1, life.HarvestCount);
            Assert.AreEqual(2 * Dravio.Core.Media.IslandLife.Motes, life.DotCount, "no smoke or petals");
            var mesh = life.GetComponent<MeshFilter>().sharedMesh;
            var first = mesh.vertices[0];
            yield return null;
            Assert.AreEqual(first, mesh.vertices[0]);

            _world.SetSceneVisible(false);
            yield return null;
            Assert.IsFalse(renderer.enabled);
        }

        [UnityTest]
        public IEnumerator Battle_cues_follow_the_log_and_reduced_motion_removes_them()
        {
            var host = new GameObject("VfxTest", typeof(RectTransform), typeof(Canvas));
            try
            {
                var panel = Ui.Node("Panel", host.transform);
                panel.sizeDelta = new Vector2(640, 360);
                var state = FakeIsland.CreateGrowth(Now);
                const string ally = "DRG_A4";
                var result = new BattleOutcome { StageId = "PVE_006", EnemyId = "ENM_005", EnemyHpMax = 100, Seconds = 4, Win = true };
                result.Team.Add(ally);
                result.HpMax.Add(ally, 120);
                result.Portraits = DemoReplay.Capture(state, result);
                result.Log.Add(new BattleEvent { Tick = 8, Actor = ally, Target = "enemy", Amount = 31, Counter = true });
                var replay = DemoReplay.Playback(result, P1Rules.Default);
                using (var arena = new IslandBattleArena(panel, replay, null, result.Portraits))
                {
                    arena.Render(replay.AdvanceTo(2), 0);
                    var effects = GameObject.Find("ReplayStage/Effects").GetComponent<MeshRenderer>();
                    var camera = GameObject.Find("ReplayStage/ReplayCamera").transform;
                    Assert.IsFalse(effects.enabled);
                    arena.Render(replay.AdvanceTo(8), 0);
                    var shells = GameObject.Find("ReplayStage/Foe_1").GetComponentsInChildren<MeshRenderer>(true)
                        .Where(r => r.name == "Flash").ToArray();
                    Assert.IsTrue(effects.enabled);
                    Assert.IsNotEmpty(shells);
                    Assert.IsTrue(shells.All(r => r.enabled));
                    Assert.AreEqual(1, shells.Select(r => r.sharedMaterial).Distinct().Count(), "one shared material");
                    var rest = camera.localPosition;
                    arena.Render(replay.AdvanceTo(8), .02f);
                    Assert.Less(Vector3.Distance(rest, camera.localPosition), .12f);
                    arena.Render(replay.AdvanceTo(20), 0);
                    Assert.IsTrue(shells.All(r => !r.enabled), "the flash ends");
                    arena.Render(replay.AdvanceTo(2), 0);
                    Assert.IsFalse(effects.enabled, "rewinding clears future cues");
                    DisplaySettings.ReducedMotion = true;
                    arena.Render(replay.AdvanceTo(8), 0);
                    Assert.IsFalse(effects.enabled);
                    Assert.IsTrue(shells.All(r => !r.enabled));
                    Assert.AreEqual(69, replay.Units[1].Hp);
                }
            }
            finally { Object.Destroy(host); }
            yield return null;
        }
    }
}
#endif
