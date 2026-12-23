#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Procedural;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Tests.Playtester;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    [Category("Gameplay")]
    public sealed class IslandRenderingBudgetTests
    {
        [UnityTest]
        public IEnumerator Audio_listener_stays_on_main_through_disabled_render_camera_and_reuse()
        {
            var camera = MainAudioListener.GetOrCreate(out bool owned);
            var other = new GameObject("SecondaryPreview", typeof(Camera));
            var wasEnabled = camera.enabled;
            try
            {
                var listener = camera.GetComponent<AudioListener>();
                Assert.IsNotNull(listener);
                Assert.IsTrue(listener.isActiveAndEnabled);
                // A separate render camera must never become a listener.
                other.GetComponent<Camera>().enabled = false;
                var legacy = other.AddComponent<AudioListener>();
                MainAudioListener.Bind(camera); // eliminate stray legacy listener synchronously
                Assert.IsFalse(legacy.enabled);
                camera.enabled = false;
                Assert.IsTrue(MainAudioListener.Ready());
                Assert.AreSame(camera, MainAudioListener.GetOrCreate());
                Assert.AreSame(listener, camera.GetComponent<AudioListener>());
                Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>().Count(l => l.isActiveAndEnabled));
                yield return null;
                camera.enabled = true;
                Assert.IsTrue(listener.isActiveAndEnabled);
            }
            finally
            {
                camera.enabled = wasEnabled;
                Object.Destroy(other);
                if (owned) Object.Destroy(camera.gameObject);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Island_palette_has_one_submesh_and_preserves_windows_selection_and_cache()
        {
            var shader = Shader.Find("Dravio/PaintedSolid");
            if (shader == null || !shader.isSupported) Assert.Ignore("Requires the actual island shader");
            var host = new GameObject("PaletteBudget");
            try
            {
                ProcMesh Model()
                {
                    var m = new ProcMesh();
                    m.Box("wall", V3.Zero, new V3(1, 1, 1));
                    m.Box("window", new V3(0, .2f, .51f), new V3(.3f, .2f, .04f));
                    m.Box("roof", new V3(0, .65f, 0), new V3(1.2f, .2f, 1.2f));
                    return m;
                }
                Color Tint(string key) => key == "wall" ? new Color(.8f,.6f,.4f) : Color.blue;
                var a = MeshKit.Spawn("a", host.transform, "single-palette-test", Model, Tint, true);
                var b = MeshKit.Spawn("b", host.transform, "single-palette-test", Model, Tint, true);
                var original = a.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(1, original.subMeshCount);
                Assert.AreEqual(1, a.sharedMaterials.Length);
                Assert.AreSame(original, b.GetComponent<MeshFilter>().sharedMesh);
                Assert.AreSame(a.sharedMaterial, b.sharedMaterial);
                Assert.IsTrue(original.colors.Any(c => c.a == 1f));
                Assert.IsTrue(original.colors.Any(c => c.a == 0f));
                MeshKit.Paint(a, k => MeshKit.Highlight(Tint(k)));
                Assert.AreNotSame(original, a.GetComponent<MeshFilter>().sharedMesh);
                Assert.AreSame(original, b.GetComponent<MeshFilter>().sharedMesh);
                Assert.AreSame(a.sharedMaterial, b.sharedMaterial);
                MeshKit.Paint(a, Tint);
                Assert.AreSame(original, a.GetComponent<MeshFilter>().sharedMesh);
            }
            finally { Object.Destroy(host); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Twelve_building_island_batches_reuses_meshes_and_preserves_picking_roots()
        {
            var shader = Shader.Find("Dravio/PaintedSolid");
            if (shader == null || !shader.isSupported) Assert.Ignore("Requires the actual island shader");
            const long now = PlaytestStage.Start;
            var state = FakeIsland.Create(now);
            var spots = new[] { ("BLD_004",21,30),("BLD_005",38,30),("BLD_010",25,43),("BLD_007",44,37),("BLD_011",44,31) };
            for (int i = 0; i < spots.Length; i++)
            {
                var (type,x,z) = spots[i];
                state.Buildings.Add(new BuildingState { Id = "B_BATCH_" + (char)('A'+i), TypeId = type, Level = 4, X = x, Y = z });
            }
            var rules = P1Rules.Default;
            var buildings = BuildingPresenter.Scene(state, now, Lang.Vi, rules.Buildings);
            var dragons = DragonPresenter.Scene(state, now, Lang.Vi, rules);
            var world = IslandWorld.Create();
            try
            {
                world.Sync(buildings, null);
                world.SyncDragons(dragons, null);
                yield return null;
                var contact = world.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "DragonContactBatch");
                var meshFilter = contact.GetComponent<MeshFilter>();
                var contacts = meshFilter.sharedMesh;
                Assert.Greater(dragons.Count, 1);
                Assert.AreEqual(4 * dragons.Count, contacts.vertexCount);
                Assert.AreEqual(1, contacts.subMeshCount);
                Assert.AreEqual(ShadowCastingMode.Off, contact.shadowCastingMode);
                foreach (var dragon in world.GetComponentsInChildren<WorldDragon>())
                {
                    var original = dragon.transform.Find("Shadow").GetComponent<MeshRenderer>();
                    Assert.IsFalse(original.enabled);
                    Assert.AreSame(original.sharedMaterial, contact.sharedMaterial);
                }
                world.SyncDragons(dragons.Skip(1).ToList(), null);
                yield return null;
                Assert.AreSame(contacts, meshFilter.sharedMesh);
                Assert.AreEqual(4 * (dragons.Count - 1), contacts.vertexCount);
                world.SyncDragons(dragons, null);
                yield return null;
                Assert.AreEqual(4 * dragons.Count, contacts.vertexCount);
                var roots = world.GetComponentsInChildren<WorldBuilding>();
                Assert.AreEqual(12, roots.Length);
                var batches = world.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("BuildingBatch_") && r.enabled).ToArray();
                Assert.AreEqual(1, batches.Length);
                foreach (var batch in batches)
                {
                    Assert.AreEqual(1, batch.GetComponent<MeshFilter>().sharedMesh.subMeshCount);
                    Assert.AreSame(batches[0].sharedMaterial, batch.sharedMaterial);
                }
                foreach (var root in roots)
                {
                    Assert.IsTrue(root.GetComponent<BoxCollider>().enabled);
                    var source = root.transform.Find("Model").GetComponent<MeshRenderer>();
                    Assert.IsNotNull(source, "QA fixture uses procedural buildings");
                    Assert.IsFalse(source.enabled);
                }
                var meshes = batches.Select(b => b.GetComponent<MeshFilter>().sharedMesh).ToArray();
                world.Sync(buildings, null);
                CollectionAssert.AreEqual(meshes, batches.Select(b => b.GetComponent<MeshFilter>().sharedMesh).ToArray());
                // Remove one building and select another: geometry updates without
                // duplicating the renderer or dropping the collider/selection.
                world.Sync(buildings.Skip(1).ToList(), buildings[1].BuildingId);
                yield return null;
                Assert.AreEqual(11, world.GetComponentsInChildren<WorldBuilding>().Length);
                var listener = world.Camera.Cam.GetComponent<AudioListener>();
                Assert.IsNotNull(listener);
                world.SetSceneVisible(false);
                Assert.IsTrue(listener.isActiveAndEnabled, "UI-only screen retains main listener");
                Assert.IsFalse(batches.Any(b => b.gameObject.activeInHierarchy));
                world.SetSceneVisible(true);
                // Count opaque/transparent 3D draw units, conservatively including
                // one shadow-caster pass at medium. Not device profiler counters.
                foreach (float distance in new[] { 32f, 100f, 175f, 205f, 32f })
                {
                    world.Camera.MoveTo(world.Camera.Focus, distance, true);
                    yield return null;
                    Assert.AreEqual(!world.OverviewActive, contact.enabled);
                    Assert.AreSame(contacts, meshFilter.sharedMesh);
                    int color = 0, shadow = 0;
                    foreach (var r in world.GetComponentsInChildren<Renderer>())
                    {
                        if (!r.enabled || r.forceRenderingOff) continue;
                        var mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                        if (mesh == null || mesh.vertexCount == 0) continue;
                        if (r.shadowCastingMode != ShadowCastingMode.ShadowsOnly) color += mesh.subMeshCount;
                        if (r.shadowCastingMode != ShadowCastingMode.Off) shadow += mesh.subMeshCount;
                    }
                    Assert.Less(color + shadow, 120, "Structural 3D budget at " + distance + "m; actual QA includes UI");
                }
            }
            finally { Object.Destroy(world.gameObject); }
            yield return null;
        }

        [TestCase("low")]
        [TestCase("medium")]
        public void Island_zoom_target_is_strict_for_both_tiers(string tier)
        {
            var sample = new PerfSample(60) { Count = 60 };
            var idle = new PerfSample(60) { Count = 60 };
            for (int i = 0; i < 60; i++)
            {
                sample.Ms[i] = 10;
                sample.Draw[i] = 120;
                sample.SetPass[i] = 35;
                idle.Gc[i] = sample.Gc[i] = 1;
            }
            Assert.AreEqual(Verdict.Fail, PerfGate.Judge("island_zoom", tier, sample, idle, null).Verdict);
            for (int i = 0; i < 60; i++) sample.Draw[i] = 119;
            Assert.AreEqual(Verdict.Pass, PerfGate.Judge("island_zoom", tier, sample, idle, null).Verdict);
        }
    }
}
#endif
