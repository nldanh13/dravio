using System.Collections;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    [Category("Gameplay")]
    public sealed class IslandZoomTests
    {
        const long Now = 1800000000;
        IslandWorld _world;
        bool _motion;
        float _night;
        float? _forced;

        [SetUp]
        public void SetUp()
        {
            _night = NightBorder.Level;
            _forced = DayNightLight.Forced;
            _motion = DisplaySettings.ReducedMotion;
            DayNightLight.Forced = 0f;
            DisplaySettings.ReducedMotion = true;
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

        Transform Part(string path)
        {
            var part = _world.transform.Find(path);
            Assert.IsNotNull(part, path);
            return part;
        }

        // Count active geometry independently of camera frustum and editor display state.
        // This is a geometry budget check, not a GPU timing measurement.
        static long Triangles(Transform parent)
        {
            long count = 0;
            foreach (var r in parent.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.activeInHierarchy || !r.enabled || r.forceRenderingOff) continue;
                var mesh = r is SkinnedMeshRenderer skinned ? skinned.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null) continue;
                for (int i = 0; i < mesh.subMeshCount; i++)
                    if (mesh.GetTopology(i) == MeshTopology.Triangles) count += mesh.GetIndexCount(i) / 3;
            }
            return count;
        }

        Mesh CheckIcons(string path, long detailed)
        {
            var node = Part(path);
            var renderer = node.GetComponent<MeshRenderer>();
            Assert.IsEmpty(node.GetComponentsInChildren<Collider>(true), path);
            Assert.AreEqual(ShadowCastingMode.Off, renderer.shadowCastingMode);
            Assert.IsFalse(renderer.receiveShadows);
            Assert.AreEqual("Dravio/Overview", renderer.sharedMaterial.shader.name);
            var mesh = node.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(1, mesh.subMeshCount);
            long icons = Triangles(node);
            Assert.Greater(icons, 0L, path);
            Assert.Less(icons, detailed, path);
            Debug.Log($"Island zoom {path} · {detailed} detailed triangles → {icons} icon triangles");
            return mesh;
        }

        [UnityTest]
        public IEnumerator Initial_island_frames_buildings_and_paths_reuse_mesh_until_footprints_change()
        {
            var state = FakeIsland.CreateNew(Now);
            var buildings = BuildingPresenter.Scene(state, Now, Lang.Vi, P1Rules.Default.Buildings);
            _world = IslandWorld.Create();
            var camera = _world.Camera;
            camera.Cam.aspect = 16f / 9f;
            _world.Sync(buildings, null);
            yield return null;
            var bounds = buildings.Select(b => new Vector3(b.X + b.Footprint / 2f, 0, b.Y + b.Footprint / 2f)).ToArray();
            var mean = bounds.Aggregate(Vector3.zero, (sum, point) => sum + point) / bounds.Length;
            var screen = camera.Cam.WorldToViewportPoint(mean);
            Assert.That(screen.x, Is.InRange(.24f, .58f), "Buildings stay in central/left free region");
            Assert.That(screen.y, Is.InRange(.23f, .76f));
            var detail = Part("GroundDetails");
            var mesh = detail.GetComponent<MeshFilter>().sharedMesh;
            Assert.Greater(detail.GetComponent<GroundDetails>().PathCount, 0);
            Assert.Greater(detail.GetComponent<GroundDetails>().StoneCount, 0);
            Assert.AreEqual(1, mesh.subMeshCount, "Round stones share the existing ground-detail material");
            Assert.IsNull(detail.GetComponent<Collider>());
            Assert.IsTrue(detail.GetComponent<Renderer>().receiveShadows);
            _world.Sync(buildings, null);
            Assert.AreSame(mesh, detail.GetComponent<MeshFilter>().sharedMesh);
            _world.SetGridEmphasis(true);
            Assert.IsFalse(detail.gameObject.activeSelf);
            _world.SetGridEmphasis(false);
            Assert.IsTrue(detail.gameObject.activeSelf);
            _world.Sync(buildings.Take(1).ToList(), null);
            Assert.AreEqual(0, detail.GetComponent<GroundDetails>().PathCount);
            Assert.AreEqual(0, detail.GetComponent<GroundDetails>().StoneCount);
            Assert.AreNotSame(mesh, detail.GetComponent<MeshFilter>().sharedMesh);
        }

        [UnityTest]
        public IEnumerator Overview_reduces_geometry_and_preserves_actor_identity_through_both_zoom_thresholds()
        {
            var state = FakeIsland.Create(Now);
            var rules = P1Rules.Default;
            var dragons = DragonPresenter.Scene(state, Now, Lang.Vi, rules);
            var buildings = BuildingPresenter.Scene(state, Now, Lang.Vi, rules.Buildings);
            byte[] prior = IslandSnapshotCodec.Encode(state);
            _world = IslandWorld.Create();
            _world.Sync(buildings, null);
            _world.SyncDragons(dragons, null);
            var camera = _world.Camera;
            camera.MoveTo(camera.Focus, IslandCamera.NearDistance, true);
            yield return null;
            var actor = Part("Dragons/Drg_DRG_A1").GetComponent<WorldDragon>();
            var builder = Part("Buildings/Bld_B_HQ/Scaffold/Builder");
            var leader = Part("Leader/Body");
            var forest = Part("Nature");
            long trees = Triangles(forest);
            long actors = Triangles(Part("Dragons")) + Triangles(leader) + Triangles(builder);
            Assert.Greater(Triangles(leader), 0L);
            Assert.Greater(Triangles(builder), 0L);
            Assert.Greater(Triangles(Part("GroundDetails")), 0L);
            Assert.AreEqual(0L, Triangles(Part("ForestIcons")));
            Assert.AreEqual(0, _world.OverviewMarkerCount);

            camera.MoveTo(camera.Focus, IslandCamera.OverviewEnter, true);
            yield return null;
            Assert.IsFalse(_world.OverviewActive);
            var center = camera.Cam.pixelRect.center;
            camera.ZoomAt(center, 1.05f);
            yield return null;
            Assert.IsTrue(_world.OverviewActive);
            Assert.AreEqual(dragons.Count + 2, _world.OverviewMarkerCount, "Each active dragon, one leader and one busy builder");
            Assert.AreEqual(0L, Triangles(forest));
            Assert.AreEqual(0L, Triangles(Part("NatureContactShadows")));
            Assert.AreEqual(0L, Triangles(Part("GroundDetails")));
            Assert.AreEqual(0L, Triangles(leader));
            Assert.AreEqual(0L, Triangles(builder));
            foreach (var d in dragons)
                Assert.AreEqual(0L, Triangles(Part("Dragons/Drg_" + d.DragonId + "/Model")));
            Assert.IsTrue(actor.isActiveAndEnabled);
            Assert.IsTrue(actor.Working);
            Assert.IsTrue(Part("Ground").GetComponent<BoxCollider>().enabled);
            Assert.Greater(Triangles(Part("OrganicSurface")), 0L);
            var icons = CheckIcons("UnitIcons", actors);
            var canopy = CheckIcons("ForestIcons", trees);

            camera.MoveTo(camera.Focus, IslandCamera.OverviewExit, true);
            yield return null;
            Assert.IsTrue(_world.OverviewActive);
            Assert.AreSame(icons, Part("UnitIcons").GetComponent<MeshFilter>().sharedMesh);
            Assert.AreSame(canopy, Part("ForestIcons").GetComponent<MeshFilter>().sharedMesh);
            camera.ZoomAt(center, .95f);
            yield return null;
            Assert.IsFalse(_world.OverviewActive);
            Assert.AreEqual(0L, Triangles(Part("UnitIcons")));
            Assert.AreEqual(0L, Triangles(Part("ForestIcons")));
            Assert.AreEqual(trees, Triangles(forest));
            Assert.AreEqual(actors, Triangles(Part("Dragons")) + Triangles(leader) + Triangles(builder));
            Assert.AreSame(actor, Part("Dragons/Drg_DRG_A1").GetComponent<WorldDragon>());
            CollectionAssert.AreEqual(prior, IslandSnapshotCodec.Encode(state));
        }

        [UnityTest]
        public IEnumerator Hidden_island_reconciles_new_actors_and_finished_jobs_before_returning_to_overview()
        {
            var state = FakeIsland.Create(Now);
            var rules = P1Rules.Default;
            var dragons = DragonPresenter.Scene(state, Now, Lang.En, rules);
            var buildings = BuildingPresenter.Scene(state, Now, Lang.En, rules.Buildings);
            _world = IslandWorld.Create();
            _world.Sync(buildings, null);
            _world.SyncDragons(dragons.Take(1).ToList(), null);
            _world.Camera.MoveTo(_world.Camera.Focus, IslandCamera.FarDistance, true);
            yield return null;
            Assert.AreEqual(3, _world.OverviewMarkerCount);
            _world.SetSceneVisible(false);
            buildings.Single(b => b.Busy).Busy = false;
            _world.Sync(buildings, null);
            var remaining = dragons.Skip(1).ToList();
            _world.SyncDragons(remaining, null);
            yield return null;
            Assert.AreEqual(0, _world.OverviewMarkerCount);
            Assert.AreEqual(0L, Triangles(Part("UnitIcons")));
            Assert.AreEqual(0L, Triangles(Part("ForestIcons")));
            Assert.AreEqual(0L, Triangles(Part("Nature")));
            _world.SetSceneVisible(true);
            yield return null;
            Assert.AreEqual(remaining.Count + 1, _world.OverviewMarkerCount, "Remaining dragons and leader only");
            Assert.Greater(Triangles(Part("ForestIcons")), 0L);
            Assert.Greater(Triangles(Part("UnitIcons")), 0L);
            var model = Part("Dragons/Drg_DRG_A2/Model");
            Assert.AreEqual(0L, Triangles(model));
            _world.SetGridEmphasis(true);
            _world.Camera.MoveTo(_world.Camera.Focus, IslandCamera.MidDistance, true);
            yield return null;
            Assert.Greater(Triangles(model), 0L);
            Assert.AreEqual(0L, Triangles(Part("GroundDetails")), "Placement still suppresses fine details");
            Assert.AreEqual(0L, Triangles(Part("Buildings/Bld_B_HQ/Scaffold/Builder")));
            _world.SetGridEmphasis(false);
            Assert.Greater(Triangles(Part("GroundDetails")), 0L);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator Published_garden_shows_only_planned_trees_and_suspends_butterflies_at_distance()
        {
            DisplaySettings.ReducedMotion = false;
            var snapshot = new SliceSnapshot
            {
                ServerReady = true, ConfigVersion = 1, CompletedSteps = new string[11],
                Buildings = new[]
                {
                    new SliceSnapshot.BuildingRow { Id = "hq", DefinitionId = "BLD_001", Level = 1, X = -6 },
                    new SliceSnapshot.BuildingRow { Id = "hut", DefinitionId = "BLD_002", Level = 1 },
                    new SliceSnapshot.BuildingRow { Id = "nest", DefinitionId = "BLD_003", Level = 1, X = 6 },
                    new SliceSnapshot.BuildingRow { Id = "farm", DefinitionId = "BLD_004", Level = 1, X = -6, Y = 6 },
                },
                Jobs = new SliceSnapshot.JobRow[0]
            };
            var plan = LocalIslandLandscape.Plan(snapshot, new SceneDragonVM[0]);
            _world = IslandWorld.Create(authoritative: true);
            var garden = IslandLandscapeMesh.Create(_world);
            garden.Refresh(plan);
            yield return null;
            long detailed = Triangles(garden.transform);
            var flight = Part("LocalGarden/MeadowButterflies").GetComponent<MeshRenderer>();
            Assert.IsTrue(flight.enabled);
            _world.Camera.MoveTo(_world.Camera.Focus, IslandCamera.FarDistance, true);
            yield return null;
            Assert.IsNull(_world.transform.Find("ForestIcons"), "No placeholder forest on a server island");
            Assert.IsFalse(flight.enabled);
            Assert.IsFalse(garden.GetComponent<MeshRenderer>().enabled);
            var icons = CheckIcons("LocalGarden/GardenIcons", detailed);
            // Trunk corners 0 and 3 straddle the root of each symbol. Match by
            // position because the batch is sorted back to front, not by plan ID.
            var trees = plan.Plants.Where(p => p.Kind == NatureKind.Pine || p.Kind == NatureKind.RoundTree).ToList();
            var vertices = icons.vertices;
            int offset = 0;
            while (offset < vertices.Length)
            {
                var root = (vertices[offset] + vertices[offset + 3]) * .5f;
                int index = trees.FindIndex(p => Mathf.Abs(p.X - root.x) < .001f && Mathf.Abs(p.Z - root.z) < .001f);
                Assert.GreaterOrEqual(index, 0, "Unexpected or duplicated tree");
                offset += trees[index].Kind == NatureKind.Pine ? 16 : 24;
                trees.RemoveAt(index);
            }
            Assert.AreEqual(icons.vertexCount, offset);
            Assert.IsEmpty(trees);
            garden.gameObject.SetActive(false);
            Assert.AreEqual(0L, Triangles(garden.transform));
            _world.Camera.MoveTo(_world.Camera.Focus, IslandCamera.MidDistance, true);
            garden.gameObject.SetActive(true);
            garden.Refresh(plan);
            yield return null;
            Assert.AreEqual(0L, Triangles(Part("LocalGarden/GardenIcons")));
            Assert.IsTrue(flight.enabled);
            Assert.AreEqual(detailed, Triangles(garden.transform));
        }
#endif
    }
}
