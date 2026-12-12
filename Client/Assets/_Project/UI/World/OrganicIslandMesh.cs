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
        public IslandVisualGeometry Geometry { get; private set; }
        public Material LandMaterial { get; private set; }

        public static Material MaterialFor(string resource)
        {
            // Resources reference keeps these shaders in Android/player builds.
            var shader = Resources.Load<Shader>(resource);
            if (shader == null) throw new InvalidOperationException("Missing island shader: " + resource);
            return new Material(shader) { name = resource };
        }

        public static MeshRenderer Attach(GameObject go, Mesh mesh, Material material)
        {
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
            var mesh = visual.BuildSurface(open, out var water, out var rocks);
            visual._meshes.Add(mesh);
            Attach(go, mesh, visual.LandMaterial).receiveShadows = true;
            visual.OwnPart(parent, "IslandWater", water, waterMaterial, false, false);
            visual.OwnPart(parent, "ShoreRocks", rocks, visual.LandMaterial, true, true);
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
                m.SetVertices(_v); m.SetColors(_c); m.SetTriangles(_tri, 0);
                m.RecalculateNormals(); m.RecalculateBounds();
                return m;
            }
        }

        Mesh BuildSurface(int open, out Mesh water, out Mesh rockMesh)
        {
            var g = Geometry;
            var forest = WorldKit.Pal("ground", "#629E48");
            var meadow = WorldKit.Pal("lawn", "#98CB58");
            var rock = WorldKit.Pal("mat.rock", "#B6B3A0");
            var sand = WorldKit.Pal("sand", "#E6D29E");
            var sea = WorldKit.Pal("sea", "#258FBC");
            var shallow = WorldKit.Pal("shallow", "#78E1D2");
            Color Tone(Color c, V3 p, float strength)
            {
                var noise = IslandVisualGeometry.Noise(p.X * .18f, p.Z * .18f, g.Seed + 3);
                var col = c * (1f + noise * strength); col.a = 1f; return col;
            }
            Color Grass(V3 p) => Tone(Color.Lerp(forest, meadow,
                IslandVisualGeometry.MeadowWeight(p.X, p.Z, g.Size, open, g.Seed)), p, .11f);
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
            for (int i = 0; i < 11; i++)
            {
                int k = (i * IslandVisualGeometry.Segments / 11 + rng.Next(0, 5)) % IslandVisualGeometry.Segments;
                var p = V3.Lerp(g.Grass[k], g.Cliff[k], .45f + .25f * (float)rng.NextDouble());
                rocks.Offset = p;
                float r = .36f + .48f * (float)rng.NextDouble();
                rocks.Ellipsoid("rock", new V3(0, .12f, 0), new V3(r, r * .72f, r * .83f), 5, 3, rng.Next(0, 360));
            }
            foreach (var part in rocks.Parts.Values)
                for (int i = 0; i < part.Count; i += 3)
                    buf.Tri(part[i], part[i + 1], part[i + 2], Rock(part[i]), Rock(part[i + 1]), Rock(part[i + 2]));
            rockMesh = buf.Finish();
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
        GameObject OwnPart(Transform parent, string name, Mesh mesh, Material mat, bool cast, bool receive)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            _meshes.Add(mesh); _parts.Add(go);
            var r = Attach(go, mesh, mat);
            r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = receive;
            return go;
        }

        // One vertex-colored forest draw and one batched contact-shadow draw.
        // No per-tree GameObjects, colliders, or additional materials.
        public void CreateNature(Transform parent, IReadOnlyList<NatureItem> items)
        {
            OwnPart(parent, "Nature", ColoredMesh(NatureShapes.Build(items), MeshKit.Nature, "Island forest"),
                LandMaterial, true, true);
            var vertices = new List<Vector3>(); var uv = new List<Vector2>(); var indices = new List<int>();
            foreach (var it in items)
            {
                if (it.Kind == NatureKind.Flowers) continue;
                float r = (it.Kind == NatureKind.Pine || it.Kind == NatureKind.RoundTree ? .88f : .48f) * it.Scale;
                float x = it.X + .12f, z = it.Z + .12f; int k = vertices.Count;
                vertices.Add(new Vector3(x-r,.018f,z-r)); vertices.Add(new Vector3(x-r,.018f,z+r));
                vertices.Add(new Vector3(x+r,.018f,z+r)); vertices.Add(new Vector3(x+r,.018f,z-r));
                uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one); uv.Add(Vector2.right);
                indices.Add(k); indices.Add(k+1); indices.Add(k+2); indices.Add(k); indices.Add(k+2); indices.Add(k+3);
            }
            var shadows = new Mesh { name = "Nature contact shadows" };
            shadows.SetVertices(vertices); shadows.SetUVs(0, uv); shadows.SetTriangles(indices, 0); shadows.RecalculateBounds();
            OwnPart(parent, "NatureContactShadows", shadows, WorldKit.ContactShadowMaterial(), false, false);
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
