using System;
using System.Collections.Generic;
using Dravio.Core.Procedural;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dravio.UI.World
{
    /// <summary>
    /// Đổi <see cref="ProcMesh"/> (Core, không Unity) thành Mesh Unity: mỗi khóa màu một submesh, pháp tuyến phẳng
    /// (mỗi tam giác đỉnh riêng) để có mặt cắt low-poly. Mesh được giữ lại theo khóa dựng (loại nhà + cỡ + cấp,
    /// họ rồng + tuổi…) nên nhiều công trình/rồng cùng dáng dùng chung một mesh.
    /// Màu đi qua bảng màu skin (<c>color.world.mat.*</c>, <c>color.world.hum.*</c>…), art thay màu không cần sửa mã.
    /// </summary>
    public static class MeshKit
    {
        sealed class Entry { public Mesh Mesh; public string[] Keys; }

        static readonly Dictionary<string, Entry> Cache = new Dictionary<string, Entry>();

        static Entry Get(string cacheKey, Func<ProcMesh> build)
        {
            if (cacheKey != null && Cache.TryGetValue(cacheKey, out var e) && e.Mesh != null) return e;
            var pm = build();
            var mesh = new Mesh { name = cacheKey ?? "proc" };
            var verts = new List<Vector3>();
            var keys = new List<string>();
            foreach (var k in pm.Keys)
                foreach (var p in pm.Parts[k]) verts.Add(new Vector3(p.X, p.Y, p.Z));
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.subMeshCount = pm.Keys.Count;
            int start = 0, sub = 0;
            foreach (var k in pm.Keys)
            {
                int n = pm.Parts[k].Count;
                var idx = new int[n];
                for (int i = 0; i < n; i++) idx[i] = start + i;
                mesh.SetTriangles(idx, sub++, false);
                keys.Add(k);
                start += n;
            }
            SoftenTriangleNormals(mesh);
            mesh.RecalculateBounds();
            e = new Entry { Mesh = mesh, Keys = keys.ToArray() };
            if (cacheKey != null) Cache[cacheKey] = e;
            return e;
        }

        // Only procedural meshes whose topology is a sequential triangle list.
        // Never mutate imported FBX or rig data; cache once per shape on island.
        internal static void SoftenTriangleNormals(Mesh mesh)
        {
            var verts = mesh.vertices;
            var points = new V3[verts.Length];
            for (int i = 0; i < verts.Length; i++) points[i] = new V3(verts[i].x, verts[i].y, verts[i].z);
            var normals = PaintedNormals.Calculate(points);
            for (int i = 0; i < verts.Length; i++) verts[i] = new Vector3(normals[i].X, normals[i].Y, normals[i].Z);
            mesh.normals = verts;
        }

        /// <summary>Tạo GameObject có MeshFilter + MeshRenderer, màu từng khóa lấy qua <paramref name="color"/>.</summary>
        public static MeshRenderer Spawn(string name, Transform parent, string cacheKey, Func<ProcMesh> build, Func<string, Color> color, bool islandShadow = false)
        {
            var e = Get(cacheKey, build);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = e.Mesh;
            var r = go.AddComponent<MeshRenderer>();
            IslandAtmosphere.Caster(r, islandShadow);
            Paint(r, e.Keys, color);
            return r;
        }

        /// <summary>Tô lại (đổi màu khi chọn) mà không dựng lại mesh.</summary>
        public static void Paint(MeshRenderer r, Func<string, Color> color)
        {
            var mesh = r.GetComponent<MeshFilter>().sharedMesh;
            foreach (var e in Cache.Values)
                if (e.Mesh == mesh) { Paint(r, e.Keys, color); return; }
        }

        static void Paint(MeshRenderer r, string[] keys, Func<string, Color> color)
        {
            var mats = new Material[keys.Length];
            for (int i = 0; i < keys.Length; i++) mats[i] = keys[i] == "window" ? Window() : WorldKit.SolidMaterial(color(keys[i]));
            r.sharedMaterials = mats;
        }

        static Material _window;
        static float _night = -1;

        /// <summary>Vật liệu cửa sổ dùng chung: ban đêm sáng đèn vàng ấm (phát sáng), ban ngày là kính xanh.</summary>
        static Material Window()
        {
            if (_window == null)
            {
                _window = new Material(WorldKit.SolidMaterial(WorldKit.Pal("mat.window", "#9ED4E8"))) { name = "dravio_window" };
                _night = -1;
                SetNight(Mathf.Max(0, Dravio.UI.Kit.NightBorder.Level));
            }
            return _window;
        }

        /// <summary>Mức đêm 0 … 1 cho cửa sổ nhà (gọi từ <see cref="DayNightLight"/>).</summary>
        public static void SetNight(float level)
        {
            if (_window == null || Mathf.Abs(level - _night) < 0.002f) return;
            _night = level;
            var glow = WorldKit.Pal("window_glow", "#FFD27A");
            _window.color = Color.Lerp(WorldKit.Pal("mat.window", "#9ED4E8"), glow, level);
            if (_window.HasProperty("_EmissionColor"))
            {
                // PaintedSolid has an always-present zero-by-default emission
                // property. The fallback Standard shader still needs its keyword.
                if (_window.shader.name != "Dravio/PaintedSolid")
                {
                    if (level > 0.01f) _window.EnableKeyword("_EMISSION"); else _window.DisableKeyword("_EMISSION");
                }
                _window.SetColor("_EmissionColor", glow * (0.9f * level));
            }
        }

        // ── Bảng màu ────────────────────────────────────────────────────────────

        /// <summary>Màu vật liệu nhà: tường/mái theo loại công trình (đã có trong bảng skin), còn lại dùng chung.</summary>
        public static Color Building(string key, Color wall, Color roof)
        {
            switch (key)
            {
                case "wall": return wall;
                case "roof": return roof;
                case "trim": return WorldKit.Pal("mat.trim", "#F4EBD3");
                case "door": return WorldKit.Pal("mat.door", "#6B4429");
                case "window": return WorldKit.Pal("mat.window", "#9ED4E8");
                case "stone": return WorldKit.Pal("mat.stone", "#9AA3A8");
                case "paving": return Color.Lerp(WorldKit.Pal("mat.stone", "#9AA3A8"),
                    WorldKit.Pal("mat.trim", "#F4EBD3"), 0.55f);
                case "wood": return WorldKit.Pal("mat.wood", "#9C6B3F");
                case "straw": return WorldKit.Pal("mat.straw", "#E3C26B");
                case "crop": return WorldKit.Pal("mat.crop", "#6DB54A");
                case "leaf": return WorldKit.Pal("mat.leaf", "#4E8C3A");
                case "gold": return WorldKit.Pal("mat.gold", "#F2C94C");
                case "flag": return WorldKit.Pal("mat.flag", "#D9483B");
                case "metal": return WorldKit.Pal("mat.metal", "#5E6870");
                case "crystal": return WorldKit.Pal("mat.crystal", "#B79CF2");
                default: return wall;
            }
        }

        /// <summary>Màu cây, bụi, đá, hoa trên đảo.</summary>
        public static Color Nature(string key)
        {
            switch (key)
            {
                case "trunk": return WorldKit.Pal("mat.trunk", "#7A5235");
                case "leaf": return WorldKit.Pal("mat.leaf", "#78B84C");
                case "leaf2": return WorldKit.Pal("mat.leaf2", "#4F9D52");
                case "bush": return WorldKit.Pal("mat.bush", "#82B950");
                case "rock": return WorldKit.Pal("mat.rock", "#B6B3A0");
                case "flower": return WorldKit.Pal("mat.flower", "#F2A0B6");
                case "flower2": return WorldKit.Pal("mat.flower2", "#F7E27A");
                default: return WorldKit.Pal("mat.leaf", "#4E8C3A");
            }
        }

        /// <summary>Màu rồng: suy ra từ màu nguyên tố chính; sừng và mắt dùng màu chung.</summary>
        public static Color Dragon(string key, Color main)
        {
            switch (key)
            {
                case "belly": return Color.Lerp(main, Color.white, 0.45f);
                case "accent": return Color.Lerp(main, Color.white, 0.25f);
                case "dark": return Color.Lerp(main, Color.black, 0.45f);
                case "membrane": return Color.Lerp(main, Color.black, 0.2f);
                case "horn": return WorldKit.Pal("drg.horn", "#EFE6CF");
                case "eye": return WorldKit.Pal("drg.eye", "#1E2A33");
                default: return main;
            }
        }

        /// <summary>Màu người chibi: thủ lĩnh áo choàng, thợ xây áo cam mũ bảo hộ.</summary>
        public static Color Human(string key, bool builder)
        {
            switch (key)
            {
                case "skin": return WorldKit.Pal("hum.skin", "#F1C9A0");
                case "hair": return WorldKit.Pal("hum.hair", "#4A3426");
                case "hat": return WorldKit.Pal("hum.hat", "#F2C94C");
                case "tool": return WorldKit.Pal("hum.tool", "#9C6B3F");
                case "dark": return WorldKit.Pal("hum.dark", "#3A2E2A");
                case "cloth2": return builder ? WorldKit.Pal("hum.builder_pants", "#4F6D8A") : WorldKit.Pal("hum.leader_cape", "#B23A48");
                default: return builder ? WorldKit.Pal("hum.builder", "#E58A3A") : WorldKit.Pal("hum.leader", "#3F6FB5");
            }
        }

        public static Color Highlight(Color c) => Color.Lerp(c, Color.white, 0.25f);
    }
}
