using System;
using System.Collections.Generic;
using Dravio.Core.Procedural;
using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>Non-interactive decoration, one vertex-colored mesh. Clearance
    /// refers only to rendered model bounds, never a buildable/owned cell claim.
    /// Only rebuild when the visible candidate set changes on a scene sync.</summary>
    public sealed class GroundDetails : MonoBehaviour
    {
        GroundDetail[] _candidates;
        bool[] _shown;
        Mesh _mesh;
        MeshFilter _filter;
        bool _initialized;
        public int VisibleCount { get; private set; }

        public static GroundDetails Create(Transform parent, int size, int span, int seed, Material material)
        {
            var go = new GameObject("GroundDetails");
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<GroundDetails>();
            d._candidates = GroundDetailLayout.Create(size, span, seed);
            d._shown = new bool[d._candidates.Length];
            d._mesh = new Mesh { name = "Ground details (owned)" };
            OrganicIslandMesh.Attach(go, d._mesh, material).receiveShadows = true;
            d._filter = go.GetComponent<MeshFilter>();
            return d;
        }

        public void Refresh(IReadOnlyList<VisualClearance> bounds)
        {
            bool changed = !_initialized;
            for (int i = 0; i < _candidates.Length; i++)
            {
                bool show = GroundDetailLayout.Visible(_candidates[i], bounds);
                changed |= _shown[i] != show;
                _shown[i] = show;
            }
            if (!changed) return;
            _initialized = true;
            VisibleCount = 0;
            var p = new ProcMesh();
            for (int i = 0; i < _candidates.Length; i++)
            {
                if (!_shown[i]) continue;
                VisibleCount++;
                var d = _candidates[i];
                p.Offset = new V3(d.X, .006f, d.Z); p.YawDeg = d.Yaw;
                float s = d.Scale;
                switch (d.Kind)
                {
                    case GroundDetailKind.Grass:
                        for (int blade = -1; blade <= 1; blade++)
                        {
                            var a = new V3(blade * .085f * s - .035f, 0, 0);
                            var b = new V3(blade * .085f * s + .035f, 0, 0);
                            var c = new V3(blade * .15f * s, (.19f - .035f * Math.Abs(blade)) * s, .045f);
                            p.Tri(blade == 0 ? "grassLight" : "grass", a, b, c);
                            p.Tri(blade == 0 ? "grassLight" : "grass", c, b, a);
                        }
                        break;
                    case GroundDetailKind.Flower:
                        p.Cone("grass", V3.Zero, .023f * s, .18f * s, 3);
                        p.Ellipsoid(i % 2 == 0 ? "flower" : "petal", new V3(0,.19f*s,0), new V3(.075f*s,.04f*s,.075f*s), 5, 3);
                        break;
                    default:
                        p.Ellipsoid("pebble", new V3(0,.032f*s,0), new V3(.115f*s,.07f*s,.09f*s), 5, 3);
                        break;
                }
            }
            var next = OrganicIslandMesh.ColoredMesh(p, key =>
            {
                switch (key)
                {
                    case "grass": return WorldKit.Pal("detail_grass", "#6AA440");
                    case "grassLight": return WorldKit.Pal("detail_grass_light", "#B4D96B");
                    case "flower": return WorldKit.Pal("detail_flower", "#FFF1AE");
                    case "petal": return WorldKit.Pal("detail_petal", "#F2B0A0");
                    default: return WorldKit.Pal("detail_pebble", "#CEC4A4");
                }
            }, "Ground details (owned)");
            var old = _mesh; _mesh = next; _filter.sharedMesh = next;
            if (old != null) Destroy(old);
        }
        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
    }
}
