using System;
using System.Collections.Generic;
using Dravio.Core.Procedural;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dravio.UI.World
{
    /// <summary>Vertex-colored land and rock meshes, with separate unlit, non-shadowed water.
    /// A separate unchanged square collider belongs to IslandWorld, not to this visual mesh.</summary>
    public sealed class OrganicIslandMesh : MonoBehaviour
    {
        readonly List<Mesh> _meshes = new List<Mesh>();
        readonly List<Material> _materials = new List<Material>();
        readonly List<GameObject> _parts = new List<GameObject>();
        MeshRenderer _nature, _natureContacts, _treeIcons;
        Material _treeMaterial;
        public IslandVisualGeometry Geometry { get; private set; }
        public Material LandMaterial { get; private set; }
        internal Material TreeMaterial
        {
            get
            {
                if (_treeMaterial != null) return _treeMaterial;
                _treeMaterial = MaterialFor("DravioOverview");
                _materials.Add(_treeMaterial);
                return _treeMaterial;
            }
        }

        public static Material MaterialFor(string resource)
        {
            // Resources reference keeps these shaders in Android/player builds.
            var shader = Resources.Load<Shader>(resource);
            if (shader == null) throw new InvalidOperationException("Missing island shader: " + resource);
            return new Material(shader) { name = resource };
        }

        public static MeshRenderer Attach(GameObject go, Mesh mesh, Material material)
        {
            // The replay's private procedural opaque models share one shader.
            // Select lit geometry only; do not touch markers, impact, bolts,
            // replay/animation logic, or imported meshes.
            if (material.shader.name == "Hidden/Dravio/IslandBattle")
                switch (mesh.name)
                {
                    case "Battle_Battleground":
                    case "Battle_Torso": case "Battle_Head": case "Battle_Jaw":
                    case "Battle_Tail": case "Battle_WingL": case "Battle_WingR":
                        MeshKit.SoftenTriangleNormals(mesh); break;
                }
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        public static OrganicIslandMesh Create(Transform parent, int size, int open, int seed)
        {
            var go = new GameObject("OrganicSurface");
            go.transform.SetParent(parent, false);
            var visual = go.AddComponent<OrganicIslandMesh>();
            visual.Geometry = new IslandVisualGeometry(size, seed);
            visual.LandMaterial = MaterialFor("DravioOrganicSurface");
            visual._materials.Add(visual.LandMaterial);
            var waterMaterial = MaterialFor("DravioIslandWater");
            visual._materials.Add(waterMaterial);
            var mesh = visual.BuildSurface(open, out var water, out var rocks, out var rockContacts);
            visual._meshes.Add(mesh);
            Attach(go, mesh, visual.LandMaterial).receiveShadows = true;
            visual.OwnPart(parent, "IslandWater", water, waterMaterial, false, false);
            visual.OwnPart(parent, "ShoreRocks", rocks, visual.LandMaterial, true, true);
            visual.OwnPart(parent, "ShoreRockContacts", rockContacts, WorldKit.ContactShadowMaterial(), false, false);
            return visual;
        }

        sealed class Buffer
        {
            readonly List<Vector3> _v = new List<Vector3>();
            readonly List<Color> _c = new List<Color>();
            readonly List<int> _tri = new List<int>();
            public void Tri(V3 a, V3 b, V3 c, Color ca, Color cb, Color cc)
            {
                int i = _v.Count;
                _v.Add(new Vector3(a.X, a.Y, a.Z)); _v.Add(new Vector3(b.X, b.Y, b.Z)); _v.Add(new Vector3(c.X, c.Y, c.Z));
                _c.Add(ca); _c.Add(cb); _c.Add(cc);
                _tri.Add(i); _tri.Add(i + 1); _tri.Add(i + 2);
            }
            public void Quad(V3 a, V3 b, V3 c, V3 d, Color ca, Color cb, Color cc, Color cd)
            {
                Tri(a, b, c, ca, cb, cc); Tri(a, c, d, ca, cc, cd);
            }
            public Mesh Finish()
            {
                var m = new Mesh { name = "Organic island V2" };
                if (_v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(_v); m.SetColors(_c); m.SetTriangles(_tri, 0);
                m.RecalculateNormals(); m.RecalculateBounds();
                return m;
            }
        }

        const float BuiltAreaLift = 0.025f; // nhẹ: vùng nhà sáng hơn chút, không thành mảng xanh chanh

        Mesh BuildSurface(int open, out Mesh water, out Mesh rockMesh, out Mesh rockContacts)
        {
            var g = Geometry;
            var forest = WorldKit.Pal("ground", "#7BA257");
            var meadow = WorldKit.Pal("lawn", "#AECB70");
            var rock = WorldKit.Pal("mat.rock", "#B6B3A0");
            var sand = WorldKit.Pal("sand", "#E6D29E");
            var sea = WorldKit.Pal("sea", "#258FBC");
            var shallow = WorldKit.Pal("shallow", "#78E1D2");
            Color Tone(Color c, V3 p, float strength)
            {
                var noise = IslandVisualGeometry.Noise(p.X * .18f, p.Z * .18f, g.Seed + 3);
                var col = c * (1f + noise * strength); col.a = 1f; return col;
            }
            Color Grass(V3 p)
            {
                float w = IslandVisualGeometry.MeadowWeight(p.X, p.Z, g.Size, open, g.Seed);
                var c = Color.Lerp(forest, meadow, w);
                // Vùng đã mở (nơi có nhà) sáng hơn rừng quanh nó một chút để mắt tìm ra ngay.
                // Bản authoritative không biết vùng mở (open = 0) nên giữ một màu trung tính.
                if (open > 0) c *= 1f + BuiltAreaLift * w;
                return Tone(c, p, .07f);
            }
            Color Rock(V3 p) => Tone(rock, p, .16f);
            Color Sand(V3 p) => Tone(sand, p, .13f);
            var buf = new Buffer();
            const int n = IslandVisualGeometry.GroundDivisions;
            float step = g.Size / (float)n;
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                var a = new V3(x * step, 0, z * step);
                var b = new V3(x * step, 0, (z + 1) * step);
                var c = new V3((x + 1) * step, 0, (z + 1) * step);
                var d = new V3((x + 1) * step, 0, z * step);
                buf.Quad(a, b, c, d, Grass(a), Grass(b), Grass(c), Grass(d));
            }
            void Ring(V3[] inner, V3[] outer, Func<V3, Color> ci, Func<V3, Color> co)
            {
                for (int i = 0; i < inner.Length; i++)
                {
                    int j = (i + 1) % inner.Length;
                    buf.Quad(inner[i], outer[i], outer[j], inner[j], ci(inner[i]), co(outer[i]), co(outer[j]), ci(inner[j]));
                }
            }
            Ring(g.Boundary, g.Grass, Grass, Grass);
            Ring(g.Grass, g.Cliff, p => Color.Lerp(Grass(p), Sand(p), .55f), Sand);
            Ring(g.Cliff, g.Shore, Sand, Sand);
            var land = buf.Finish();
            buf = new Buffer();
            // The shallow apron is flat at water level, using the exact same
            // shoreline xz loop as the sand and foam.
            var waterEdge = Array.ConvertAll(g.Shore, p => new V3(p.X, IslandVisualGeometry.WaterY, p.Z));
            Ring(waterEdge, g.Shallows, p => shallow, p => sea);
            float lo = g.Size / 2f - 450f, hi = g.Size / 2f + 450f;
            buf.Quad(new V3(lo, IslandVisualGeometry.DeepWaterY, lo), new V3(lo, IslandVisualGeometry.DeepWaterY, hi), new V3(hi, IslandVisualGeometry.DeepWaterY, hi), new V3(hi, IslandVisualGeometry.DeepWaterY, lo), sea, sea, sea, sea);
            water = buf.Finish();
            buf = new Buffer();
            // Seed-stable beach clusters and offshore rocks, separate from water.
            var rng = new System.Random(g.Seed + 9);
            var rocks = new ProcMesh();
            for (int i = 0; i < 9; i++)
            {
                int index = (i * IslandVisualGeometry.Segments / 9 + rng.Next(0, 5)) % IslandVisualGeometry.Segments;
                rocks.Offset = g.Offshore(index, 2.5f + (float)rng.NextDouble() * 2.7f, IslandVisualGeometry.WaterY + .06f);
                float r = .55f + (float)rng.NextDouble() * .65f;
                rocks.Ellipsoid("rock", new V3(0, .13f, 0), new V3(r, r * .68f, r * .77f), 5, 3, rng.Next(0, 360));
            }
            var beachShadows = new ContactBuffer();
            for (int i = 0; i < 11; i++)
            {
                int k = (i * IslandVisualGeometry.Segments / 11 + rng.Next(0, 5)) % IslandVisualGeometry.Segments;
                int j = (k + 1) % IslandVisualGeometry.Segments;
                // Match the exact two triangles used by Ring, including slope.
                // Patch corners stay inside that quad; no terrain raycasts.
                var a = g.Grass[k]; var b = g.Cliff[k]; var c = g.Cliff[j]; var d = g.Grass[j];
                V3 Surface(float u, float v) => u <= v
                    ? a * (1-v) + b * (v-u) + c * u
                    : a * (1-u) + c * v + d * (u-v);
                float t = .46f + .12f * (float)rng.NextDouble();
                rocks.Offset = Surface(.5f, t);
                float r = .36f + .38f * (float)rng.NextDouble();
                rocks.Ellipsoid("rock", new V3(0, .12f, 0), new V3(r, r * .72f, r * .83f), 5, 3, rng.Next(0, 360));
                // A small 4x4 contact patch tessellated across the diagonal,
                // lifted just above the slope to avoid z-fighting.
                const int sub = 4;
                for (int v = 0; v < sub; v++)
                for (int u = 0; u < sub; u++)
                {
                    float u0 = u/(float)sub, u1 = (u+1)/(float)sub;
                    float v0 = v/(float)sub, v1 = (v+1)/(float)sub;
                    V3 Point(float x, float y) => Surface(.10f + .80f*x, .10f + .80f*y) + V3.Up*.018f;
                    beachShadows.Quad(Point(u0,v0), Point(u0,v1), Point(u1,v1), Point(u1,v0),
                        new Vector2(u0,v0), new Vector2(u0,v1), new Vector2(u1,v1), new Vector2(u1,v0));
                }
            }
            foreach (var part in rocks.Parts.Values)
                for (int i = 0; i < part.Count; i += 3)
                    buf.Tri(part[i], part[i + 1], part[i + 2], Rock(part[i]), Rock(part[i + 1]), Rock(part[i + 2]));
            rockMesh = buf.Finish();
            rockContacts = beachShadows.Finish("Beach rock contact shadows");
            return land;
        }

        internal static Mesh ColoredMesh(ProcMesh source, Func<string, Color> palette, string name)
        {
            var buf = new Buffer();
            foreach (string key in source.Keys)
            {
                var part = source.Parts[key]; Color c = palette(key);
                for (int i = 0; i < part.Count; i += 3) buf.Tri(part[i], part[i + 1], part[i + 2], c, c, c);
            }
            var mesh = buf.Finish(); mesh.name = name; return mesh;
        }
        MeshRenderer OwnPart(Transform parent, string name, Mesh mesh, Material mat, bool cast, bool receive)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            _meshes.Add(mesh); _parts.Add(go);
            var r = Attach(go, mesh, mat);
            r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = receive;
            return r;
        }

        sealed class ContactBuffer
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<int> indices = new List<int>();
            public void Quad(V3 a,V3 b,V3 c,V3 d,Vector2 ua,Vector2 ub,Vector2 uc,Vector2 ud)
            {
                int k = vertices.Count;
                foreach (var p in new[] { a,b,c,d })
                { vertices.Add(new Vector3(p.X,p.Y,p.Z)); colors.Add(new Color32(255,255,255,255)); }
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                indices.Add(k); indices.Add(k+1); indices.Add(k+2); indices.Add(k); indices.Add(k+2); indices.Add(k+3);
            }
            public Mesh Finish(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(vertices); m.SetUVs(0,uv); m.SetColors(colors); m.SetTriangles(indices,0); m.RecalculateBounds();
                return m;
            }
        }

        // The same scatter drives both meshes. Only one forest LOD draws at a time.
        public void CreateNature(Transform parent, IReadOnlyList<NatureItem> items)
        {
            _nature = OwnPart(parent, "Nature", ColoredMesh(NatureShapes.Build(items), MeshKit.Nature, "Island forest"),
                LandMaterial, true, true);
            var shadows = new ContactBuffer();
            foreach (var it in items)
            {
                if (it.Kind == NatureKind.Flowers) continue;
                float r = (it.Kind == NatureKind.Pine || it.Kind == NatureKind.RoundTree ? .88f : .48f) * it.Scale;
                float x = it.X + .12f, z = it.Z + .12f;
                shadows.Quad(new V3(x-r,.018f,z-r),new V3(x-r,.018f,z+r),new V3(x+r,.018f,z+r),new V3(x+r,.018f,z-r),
                    Vector2.zero,Vector2.up,Vector2.one,Vector2.right);
            }
            _natureContacts = OwnPart(parent, "NatureContactShadows", shadows.Finish("Nature contact shadows"),
                WorldKit.ContactShadowMaterial(), false, false);
            _treeIcons = OwnPart(parent, "ForestIcons", TreeIconMesh.Build(items), TreeMaterial, false, false);
            _treeIcons.enabled = false;
        }

        // Scene visibility still owns the GameObjects. Changing the detail level
        // while hidden must never resurrect terrain behind a full-screen view.
        internal void SetOverview(bool overview)
        {
            if (_nature == null) return;
            _nature.enabled = _natureContacts.enabled = !overview;
            _treeIcons.enabled = overview;
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
            foreach (var part in _parts) if (part != null) part.SetActive(visible);
        }

        public Renderer CreateGrid(Transform parent, int open)
        {
            float lo = (Geometry.Size - open) / 2f, hi = lo + open;
            var go = new GameObject("Grid");
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = "Contextual grid" };
            mesh.vertices = new[] { new Vector3(lo, .025f, lo), new Vector3(lo, .025f, hi),
                new Vector3(hi, .025f, hi), new Vector3(hi, .025f, lo) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, open), new Vector2(open, open), new Vector2(open, 0) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            var mat = MaterialFor("DravioContextualGrid");
            mat.mainTexture = WorldKit.GridTexture();
            _meshes.Add(mesh); _materials.Add(mat);
            var renderer = Attach(go, mesh, mat);
            renderer.enabled = false;
            return renderer;
        }

        void OnDestroy()
        {
            foreach (var mesh in _meshes) if (mesh != null) Destroy(mesh);
            foreach (var material in _materials) if (material != null) Destroy(material);
        }
    }
}
