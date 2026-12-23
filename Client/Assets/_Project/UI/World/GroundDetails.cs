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
        VisualClearance[] _bounds = Array.Empty<VisualClearance>();
        VisualPath[] _paths = Array.Empty<VisualPath>();
        public int PathCount => _paths.Length;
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
            // Syncs can be frequent. Rebuild trail geometry only for a changed
            // rendered footprint set, never for a timer tick or camera motion.
            bool changed = !_initialized || bounds.Count != _bounds.Length;
            if (!changed)
                for (int i = 0; i < bounds.Count; i++)
                    if (bounds[i].X != _bounds[i].X || bounds[i].Z != _bounds[i].Z || bounds[i].Half != _bounds[i].Half)
                    { changed = true; break; }
            if (!changed) return;
            _bounds = new VisualClearance[bounds.Count];
            for (int i = 0; i < bounds.Count; i++) _bounds[i] = bounds[i];
            _paths = VisualPathLayout.Create(_bounds);
            for (int i = 0; i < _candidates.Length; i++)
            {
                bool show = GroundDetailLayout.Visible(_candidates[i], bounds);
                if (show)
                    foreach (var path in _paths)
                        if (path.Covers(_candidates[i])) { show = false; break; }
                _shown[i] = show;
            }
            _initialized = true;
            VisibleCount = 0;
            var p = new ProcMesh();
            // Same opaque batched mesh/material; a lighter narrow center
            // and muted warm shoulders, no collider and no extra draw call.
            foreach (var path in _paths)
            {
                var direction = new Vector2(path.X2-path.X1, path.Z2-path.Z1).normalized;
                var side = new Vector2(-direction.y, direction.x);
                V3 Point(float x, float z, float offset) => new V3(x+side.x*offset, .012f, z+side.y*offset);
                float w = VisualPath.HalfWidth;
                for (int strip = 0; strip < 3; strip++)
                {
                    float l = strip == 0 ? -w : strip == 1 ? -w*.64f : w*.64f;
                    float r = strip == 0 ? -w*.64f : strip == 1 ? w*.64f : w;
                    p.Quad(strip == 1 ? "trail" : "trailEdge", Point(path.X1,path.Z1,l), Point(path.X1,path.Z1,r),
                        Point(path.X2,path.Z2,r), Point(path.X2,path.Z2,l));
                }
            }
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
            // Blend registered world palette entries so any selected skin
            // controls the trail too; do not introduce a parallel palette.
            var trail = Color.Lerp(WorldKit.Pal("sand", "#E6D29E"), WorldKit.Pal("mat.wood", "#9C6B3F"), .32f);
            var edge = Color.Lerp(trail, WorldKit.Pal("ground", "#7BA257"), .42f);
            var next = OrganicIslandMesh.ColoredMesh(p, key =>
            {
                switch (key)
                {
                    case "trail": return trail;
                    case "trailEdge": return edge;
                    case "grass": return WorldKit.Pal("detail_grass", "#86A956");
                    case "grassLight": return WorldKit.Pal("detail_grass_light", "#B9D284");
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
