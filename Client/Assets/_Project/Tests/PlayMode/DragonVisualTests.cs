#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using Dravio.Core.Skin;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    [Category("Gameplay")]
    public sealed class DragonVisualTests
    {
        const string Flag = "DRAVIO_GREYBOX", Ally = "DRG_A4";

        [UnityTest]
        public IEnumerator Greybox_follows_family_size_and_zoom_without_changing_the_worker()
        {
            string previous = System.Environment.GetEnvironmentVariable(Flag);
            bool reduced = DisplaySettings.ReducedMotion;
            IslandWorld world = null;
            try
            {
                System.Environment.SetEnvironmentVariable(Flag, "1");
                DisplaySettings.ReducedMotion = true;
                world = IslandWorld.Create();
                var worker = new SceneDragonVM
                {
                    DragonId = Ally, FamilyId = "FAM_003", ElementId = "earth",
                    X = 32, Z = 32, Working = true, Size = AgeSize.Large
                };
                world.SyncDragons(new List<SceneDragonVM> { worker }, Ally);
                var actor = world.transform.Find("Dragons/Drg_" + Ally).GetComponent<WorldDragon>();
                var body = actor.transform.Find("Model/Body");
                var mesh = body.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual("dragon:greybox", mesh.name);
                Assert.AreEqual(0, mesh.bounds.min.y, .0001f);
                Assert.AreEqual(SkinCatalog.Get("model.dragon.FAM_003").SizeM,
                    mesh.bounds.size.z * body.localScale.z, .0001f);
                Assert.IsEmpty(body.GetComponentsInChildren<Collider>(true));
                var camera = world.Camera;
                camera.MoveTo(camera.Focus, IslandCamera.OverviewEnter + 2, true);
                yield return null;
                Assert.IsFalse(body.gameObject.activeInHierarchy);
                Assert.IsTrue(actor.isActiveAndEnabled && actor.Working);
                camera.MoveTo(camera.Focus, IslandCamera.NearDistance, true);
                yield return null;
                Assert.IsTrue(body.gameObject.activeInHierarchy);
                Assert.AreSame(actor, world.transform.Find("Dragons/Drg_" + Ally).GetComponent<WorldDragon>());
                Assert.AreEqual(actor.Home, actor.transform.localPosition);
            }
            finally
            {
                if (world != null) Object.Destroy(world.gameObject);
                System.Environment.SetEnvironmentVariable(Flag, previous);
                DisplaySettings.ReducedMotion = reduced;
            }
            yield return null;
        }

        static Transform CheckLayer(string path, int layer)
        {
            var root = GameObject.Find(path);
            Assert.IsNotNull(root, path);
            var part = root.transform.Find("Body/Mesh/Part");
            Assert.IsNotNull(part, path);
            Assert.AreEqual(layer, part.gameObject.layer);
            Assert.IsTrue(part.GetComponent<Renderer>().enabled);
            Assert.IsFalse(part.TryGetComponent<Collider>(out var collider) && collider.enabled);
            return part;
        }

        [UnityTest]
        public IEnumerator One_approved_slot_serves_all_stages_without_revealing_the_egg_or_driving_damage()
        {
            string previous = System.Environment.GetEnvironmentVariable(Flag), skin = Skin.Id;
            bool reduced = DisplaySettings.ReducedMotion;
            var state = FakeIsland.Create(1800000000);
            var dragon = state.Dragon(Ally);
            string species = dragon.SpeciesId, family = SpeciesCatalog.P1.Get(species).FamilyId;
            string slot = "model.dragon." + family;
            var panel = new GameObject("VisualTest", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.sizeDelta = new Vector2(480, 360);
            var prefab = new GameObject("Approved");
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Part";
            cube.transform.SetParent(prefab.transform, false);
            cube.transform.localPosition = Vector3.up * .5f;
            var idle = new AnimationClip { name = "Example@idle" };
            var curve = UnityEditor.EditorCurveBinding.FloatCurve("Part", typeof(Transform), "m_LocalPosition.x");
            UnityEditor.AnimationUtility.SetEditorCurve(idle, curve, AnimationCurve.Linear(0, 0, 1, .1f));
            int loads = 0, released = 0;
            var provider = Skin.SetModelProvider((id, approval) =>
            {
                if (approval.Slot != slot) return null;
                loads++;
                return new SkinModel { Prefab = prefab, Clips = new[] { idle }, Slot = slot, OnRelease = () => released++ };
            });
            try
            {
                System.Environment.SetEnvironmentVariable(Flag, null);
                DisplaySettings.ReducedMotion = false;
                Skin.Load("dravio_v2", save: false);
                Skin.Manifest.Approvals[slot] = new SkinApproval { Slot = slot, Tris = 12 };
                var vm = new SceneDragonVM { DragonId = Ally, FamilyId = family, ElementId = dragon.ElementPrimary,
                    Size = AgeSize.Large, Working = true };
                var actor = WorldDragon.Create(panel, vm);
                actor.Bind(vm, false);
                var body = CheckLayer("VisualTest/Drg_" + Ally + "/Model", 0);
                Assert.AreEqual(SkinCatalog.Get(slot).SizeM, body.parent.localScale.z, .0001f);
                Assert.AreEqual(0, body.GetComponent<Renderer>().bounds.min.y - actor.transform.position.y, .0001f);

                var result = new BattleOutcome { StageId = "PVE_006", EnemyId = "ENM_005",
                    EnemyHpMax = 100, Seconds = 4, Win = true };
                result.Team.Add(Ally);
                result.HpMax.Add(Ally, 120);
                result.Portraits = DemoReplay.Capture(state, result);
                result.Log.Add(new BattleEvent { Tick = 8, Actor = Ally, Target = "enemy", EnemyIndex = 0, Amount = 70 });
                var replay = DemoReplay.Playback(result, P1Rules.Default);
                using (var pair = new IslandPairStage(panel, species, null))
                using (var hatch = new IslandHatchStage(panel, species))
                using (var arena = new IslandBattleArena(panel, replay, null, result.Portraits))
                {
                    pair.Greet(0, false);
                    pair.Render(.2f);
                    CheckLayer("PairPortrait/ParentA", 28);
                    hatch.Render(3, false, 1);
                    Assert.IsNull(GameObject.Find("HatchPortrait/Hatchling"));
                    hatch.Render(3, true, 1);
                    CheckLayer("HatchPortrait/Hatchling", 29);
                    var part = CheckLayer("ReplayStage/Dragon_0/Model", 30);
                    arena.Render(replay.AdvanceTo(2), 0);
                    float paused = part.localPosition.x;
                    Assert.AreEqual(.02f, paused, .001f);
                    yield return null;
                    Assert.AreEqual(paused, part.localPosition.x, .0001f);
                    arena.Render(replay.AdvanceTo(8), 0);
                    Assert.AreEqual(30, replay.Units[1].Hp, "Missing attack clip cannot delay damage");
                    arena.Render(replay.AdvanceTo(2), 0);
                    Assert.AreEqual(100, replay.Units[1].Hp);
                    Assert.AreEqual(paused, part.localPosition.x, .0001f);
                    DisplaySettings.ReducedMotion = true;
                    arena.Render(null, 0);
                    Assert.AreEqual(0, part.localPosition.x, .0001f);
                    Assert.AreEqual(1, loads);
                    Skin.Load(SkinCatalog.Placeholder, save: false);
                    Assert.AreEqual(0, released, "Existing views still own the model");
                }
            }
            finally
            {
                Skin.SetModelProvider(provider);
                Skin.Load(skin, save: false);
                System.Environment.SetEnvironmentVariable(Flag, previous);
                DisplaySettings.ReducedMotion = reduced;
                Object.Destroy(panel.gameObject);
                Object.Destroy(prefab);
                Object.Destroy(idle);
            }
            yield return null;
            Assert.AreEqual(1, released);
        }
    }
}
#endif
