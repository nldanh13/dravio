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
        int _starterX, _starterY;
        bool _fallen;
        internal void Starter(HashSet<string> flags)
        {
            bool paved = flags != null && flags.Contains(Dravio.Domain.Presenters.JourneyPresenter.Paved);
            bool fallen = paved && !flags.Contains("fallen_tree_cleared");
            if (paved == (_starterX > 0) && fallen == _fallen) return;
            _starterX = 0;
            _fallen = fallen;
            _initialized = false;
            if (!paved) return;
            foreach (string flag in flags)
            {
                if (!flag.StartsWith("OBS_002:", StringComparison.Ordinal)) continue;
                var xy = flag.Split(':');
                if (xy.Length == 3 &&
                    int.TryParse(xy[1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int end) &&
                    int.TryParse(xy[2], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out _starterY))
                    _starterX = end - 5;
                break;
            }
        }
        VisualClearance[] _bounds = Array.Empty<VisualClearance>();
        VisualPath[] _paths = Array.Empty<VisualPath>();
        public int PathCount => _paths.Length;
        public int StoneCount { get; private set; }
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
            // Rounded stepping stones share this opaque, vertex-colored mesh.
            // The curved/staggered silhouettes leave small patches of lawn
            // between them; no extra material, collider or object per stone.
            var stones = VisualStoneLayout.Create(_paths);
            StoneCount = stones.Length;
            VisualStoneLayout.AppendMesh(p, stones);
            if (_starterX > 0)
            {
                p.YawDeg = 0;
                for (int i = 0; i < 5; i++)
                {
                    p.Offset = new V3(_starterX + i + .5f, .022f, _starterY + .5f);
                    p.Ellipsoid("stoneSand", V3.Zero, new V3(.52f,.036f,.41f), 10, 4);
                }
                if (_fallen)
                {
                    p.Offset = new V3(_starterX + 5.5f, .15f, _starterY + .5f);
                    p.YawDeg = 28;
                    p.Ellipsoid("fallen", V3.Zero, new V3(.52f,.15f,.16f), 8, 4);
                    p.Ellipsoid("grass", new V3(.31f,.09f,0), new V3(.25f,.21f,.22f), 7, 4);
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
            // Sample the existing skin's stone, warm sand and lawn colors;
            // do not change the grass material, sun or ambient lighting.
            var rock = WorldKit.Pal("mat.rock", "#B6B3A0");
            var sand = WorldKit.Pal("sand", "#E6D29E");
            var ground = WorldKit.Pal("ground", "#7BA257");
            var stone = Color.Lerp(Color.Lerp(rock, sand, .37f), ground, .13f);
            var next = OrganicIslandMesh.ColoredMesh(p, key =>
            {
                switch (key)
                {
                    case "fallen": return WorldKit.Pal("mat.wood", "#AB7552");
                    case "stoneWarm": return stone;
                    case "stoneSand": return Color.Lerp(stone, sand, .16f);
                    case "stonePale": return Color.Lerp(stone, rock, .20f);
                    case "stoneEdge": return Color.Lerp(stone, ground, .28f);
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
