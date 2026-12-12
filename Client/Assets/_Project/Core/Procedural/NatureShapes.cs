using System;
using System.Collections.Generic;

namespace Dravio.Core.Procedural
{
    public enum NatureKind { Pine, RoundTree, Bush, Rock, Flowers }

    /// <summary>Một vật trang trí trên đảo: tâm (m), góc quay và cỡ.</summary>
    public struct NatureItem
    {
        public NatureKind Kind;
        public float X, Z, Yaw, Scale;
    }

    /// <summary>
    /// Cây, bụi, đá, hoa low-poly cho phần đảo chưa mở (ART_BIBLE §4: cỏ ấm, đá tròn cạnh). Rải theo hạt giống cố định
    /// nên mọi lần mở game đảo trông như nhau; không đặt vào vùng đã mở (nơi xây) và chừa một ô quanh mép vùng đó.
    /// Khóa màu: trunk, leaf, leaf2 (cây kim), bush, rock, flower, flower2.
    /// </summary>
    public static class NatureShapes
    {
        static V3 P(float x, float y, float z) => new V3(x, y, z);

        /// <summary>Rải vật trang trí trong vành đảo giữa vùng đã mở (cạnh <paramref name="open"/>, ở giữa) và mép đảo.</summary>
        public static List<NatureItem> Scatter(int islandSize, int open, int seed, int count = 280, float spacing = 1.5f, bool organicEdge = false)
        {
            var rng = new Random(seed);
            var items = new List<NatureItem>();
            float lo = (islandSize - open) / 2f - 1f, hi = (islandSize + open) / 2f + 1f;
            int tries = 0;
            while (items.Count < count && tries++ < count * 40)
            {
                float x = 1.2f + (float)rng.NextDouble() * (islandSize - 2.4f);
                float z = 1.2f + (float)rng.NextDouble() * (islandSize - 2.4f);
                if (!organicEdge && x > lo && x < hi && z > lo && z < hi) continue;
                float signed = IslandVisualGeometry.SignedEdge(x, z, islandSize, open);
                if (organicEdge && signed < .48f) continue;
                bool clash = false;
                foreach (var it in items)
                {
                    float dx = it.X - x, dz = it.Z - z;
                    if (dx * dx + dz * dz < spacing * spacing) { clash = true; break; }
                }
                if (clash) continue;
                double r = rng.NextDouble();
                // Rừng dày hơn ở xa vùng đã mở: gần mép thì nhiều cây kim, gần vùng xây thì bụi và hoa.
                float edge = Math.Min(Math.Min(x, islandSize - x), Math.Min(z, islandSize - z)) / ((islandSize - open) / 2f);
                var kind = r < 0.12 ? NatureKind.Rock
                    : r < 0.24 ? NatureKind.Flowers
                    : r < 0.40 ? NatureKind.Bush
                    : edge < 0.5f ? (r < 0.8 ? NatureKind.Pine : NatureKind.RoundTree)
                    : (r < 0.62 ? NatureKind.Pine : NatureKind.RoundTree);
                float yaw = (float)(rng.NextDouble() * 360);
                float scale = 0.8f + (float)rng.NextDouble() * 0.45f;
                // Near the boundary, low decoration follows an irregular band.
                // Tree centers/canopies retain clearance; never move a collider or a cell.
                if (organicEdge)
                {
                    float edgeNoise = IslandVisualGeometry.Noise(x * .38f, z * .38f, seed) * .45f;
                    if (signed < 1.25f + edgeNoise)
                    {
                        if (kind == NatureKind.Pine || kind == NatureKind.RoundTree) kind = NatureKind.Bush;
                        scale = Math.Min(scale, .70f);
                    }
                }
                items.Add(new NatureItem { Kind = kind, X = x, Z = z, Yaw = yaw, Scale = scale });
            }
            return items;
        }

        /// <summary>Gộp mọi vật thành một lưới (một draw call mỗi màu).</summary>
        public static ProcMesh Build(IEnumerable<NatureItem> items)
        {
            var m = new ProcMesh();
            foreach (var it in items)
            {
                m.Offset = P(it.X, 0, it.Z);
                m.YawDeg = it.Yaw;
                Add(m, it.Kind, it.Scale);
            }
            m.Offset = V3.Zero;
            m.YawDeg = 0;
            return m;
        }

        public static void Add(ProcMesh m, NatureKind kind, float s)
        {
            switch (kind)
            {
                case NatureKind.Pine:
                    m.Cylinder("trunk", P(0, 0, 0), 0.12f * s, 0.5f * s, 5);
                    m.Cone("leaf2", P(0, 0.4f * s, 0), 0.75f * s, 1.0f * s, 6);
                    m.Cone("leaf2", P(0, 0.95f * s, 0), 0.55f * s, 0.85f * s, 6, null, 30);
                    m.Cone("leaf2", P(0, 1.45f * s, 0), 0.35f * s, 0.7f * s, 6);
                    break;
                case NatureKind.RoundTree:
                    m.Segment("trunk", P(0, 0, 0), P(0.05f * s, 0.9f * s, 0), 0.14f * s, 0.1f * s, 5);
                    m.Ellipsoid("leaf", P(0, 1.25f * s, 0), P(0.7f, 0.6f, 0.7f) * s, 7, 4);
                    m.Ellipsoid("leaf", P(0.35f * s, 1.0f * s, 0.15f * s), P(0.42f, 0.38f, 0.42f) * s, 6, 3, 40);
                    break;
                case NatureKind.Bush:
                    m.Ellipsoid("bush", P(0, 0.28f * s, 0), P(0.45f, 0.32f, 0.4f) * s, 6, 3);
                    m.Ellipsoid("bush", P(0.3f * s, 0.2f * s, 0.12f * s), P(0.28f, 0.22f, 0.26f) * s, 5, 3, 30);
                    break;
                case NatureKind.Rock:
                    m.Ellipsoid("rock", P(0, 0.18f * s, 0), P(0.42f, 0.3f, 0.34f) * s, 5, 3, 20);
                    m.Ellipsoid("rock", P(0.32f * s, 0.1f * s, 0.18f * s), P(0.2f, 0.16f, 0.18f) * s, 5, 2, 60);
                    break;
                case NatureKind.Flowers:
                    for (int i = 0; i < 5; i++)
                    {
                        double a = i * 2.4;
                        float r = 0.12f + 0.07f * i;
                        var c = P((float)Math.Cos(a) * r * s, 0, (float)Math.Sin(a) * r * s);
                        m.Segment("bush", c, c + P(0, 0.22f * s, 0), 0.02f * s, 0.02f * s, 3);
                        m.Ellipsoid(i % 2 == 0 ? "flower" : "flower2", c + P(0, 0.25f * s, 0), P(0.07f, 0.05f, 0.07f) * s, 5, 2);
                    }
                    break;
            }
        }
    }
}
