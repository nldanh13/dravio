#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using Dravio.Core.Procedural;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    [Category("Gameplay")]
    public sealed class PaintedSurfacePlayModeTests
    {
        [UnityTest]
        public IEnumerator Shared_procedural_palette_does_not_add_renderer_or_material_per_instance()
        {
            var host = new GameObject("PaintedSurfaceTest");
            try
            {
                var shader = Shader.Find("Dravio/PaintedSolid");
                Assert.IsNotNull(shader);
                ProcMesh Model()
                {
                    var m = new ProcMesh();
                    m.Box("wall", V3.Zero, new V3(1, 1, 1));
                    m.Ellipsoid("roof", new V3(0,.55f,0), new V3(.65f,.32f,.7f), 8, 4);
                    return m;
                }
                Color Tint(string key) => key == "wall" ? Color.white : new Color(.7f,.5f,.3f);
                var a = MeshKit.Spawn("a", host.transform, "paint-test-shared", Model, Tint);
                var b = MeshKit.Spawn("b", host.transform, "paint-test-shared", Model, Tint);
                Assert.AreSame(a.GetComponent<MeshFilter>().sharedMesh, b.GetComponent<MeshFilter>().sharedMesh);
                Assert.AreEqual(2, a.sharedMaterials.Length);
                for (int i = 0; i < 2; i++) Assert.AreSame(a.sharedMaterials[i], b.sharedMaterials[i]);
                Assert.AreEqual(2, host.GetComponentsInChildren<MeshRenderer>().Length);
                if (shader.isSupported)
                {
                    Assert.AreEqual(shader, a.sharedMaterials[0].shader);
                    Assert.AreEqual(SystemInfo.supportsInstancing, a.sharedMaterials[0].enableInstancing);
                }
            }
            finally { Object.Destroy(host); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Crab_arena_has_one_battleground_material_and_continuous_floor_colors()
        {
            var panel = new GameObject("PaintedBattleTest", typeof(RectTransform));
            try
            {
                const string ally = "DRG_A4";
                var state = FakeIsland.Create(1800000000);
                var result = new BattleOutcome { StageId = "PVE_004", EnemyId = "ENM_004",
                    EnemyHpMax = 100, Seconds = 4, Win = true };
                result.Team.Add(ally);
                result.HpMax.Add(ally, 120);
                result.Portraits = DemoReplay.Capture(state, result);
                result.Log.Add(new BattleEvent { Tick = 8, Actor = ally, Target = "enemy", EnemyIndex = 0, Amount = 70 });
                using (var arena = new IslandBattleArena(panel.GetComponent<RectTransform>(),
                    DemoReplay.Playback(result, P1Rules.Default), null, result.Portraits))
                {
                    var ground = GameObject.Find("ReplayStage/Battleground");
                    Assert.IsNotNull(ground);
                    var renderer = ground.GetComponent<MeshRenderer>();
                    var mesh = ground.GetComponent<MeshFilter>().sharedMesh;
                    Assert.AreEqual(1, renderer.sharedMaterials.Length);
                    Assert.AreEqual(1, mesh.subMeshCount);
                    Assert.Less(mesh.triangles.Length / 3, 14000);
                    var vertices = mesh.vertices;
                    var colors = mesh.colors32;
                    var unique = new Dictionary<Vector3, Color32>();
                    var distinct = new HashSet<Color32>();
                    for (int i = 0; i < 36 * 24 * 6; i++)
                    {
                        if (unique.TryGetValue(vertices[i], out var color)) Assert.AreEqual(color, colors[i]);
                        else unique[vertices[i]] = colors[i];
                        distinct.Add(colors[i]);
                    }
                    Assert.Greater(distinct.Count, 10);
                    Assert.AreEqual(1, ground.GetComponentsInChildren<MeshRenderer>().Length);
                    var s = Shader.Find("Hidden/Dravio/IslandBattle");
                    if (s != null && s.isSupported) Assert.AreEqual(s, renderer.sharedMaterial.shader);
                }
            }
            finally { Object.Destroy(panel); }
            yield return null;
        }
    }
}
#endif
