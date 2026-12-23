#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Domain.State;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    public sealed partial class IslandBattleArena
    {
        static V3 P(float x, float y, float z) => new V3(x, y, z);

        static void Ring(ProcMesh m, string key, float r, float width, float y, int n, float arc = 1f)
        {
            V3 At(float angle, float radius) => P(radius * Mathf.Cos(angle), y, radius * Mathf.Sin(angle));
            float step = 2 * Mathf.PI / n;
            for (int i = 0; i < n; i++)
            {
                float a = i * step, b = (i + arc) * step;
                m.Quad(key, At(a, r - width), At(b, r - width), At(b, r), At(a, r));
            }
        }

        // pve_stages: four encounters per setting. Decoration around the edges
        // of a clear 12 x 8 floor, in one mesh with a single material.
        void Landscape(string stageId)
        {
            int number = PveCatalog.P1.Get(stageId)?.Number ?? 1;
            int zone = (number - 1) / 4;
            var rng = new System.Random(number);
            float Range(float lo, float hi) => Mathf.Lerp(lo, hi, (float)rng.NextDouble());
            // A duel often uses just the first lane. Bring the painted forest
            // backdrop up behind that lane, keeping every recorded position clear.
            float back = -4, front = 4;
            void Include(long y)
            {
                float z = Mathf.Clamp(y * .001f - 4, -4, 4);
                back = Mathf.Max(back, z);
                front = Mathf.Min(front, z);
            }
            foreach (var e in _playback.Replay.Entities) Include(e.Y);
            foreach (var ev in _playback.Replay.Events)
                if (ev.Kind == BattleReplayV1.Kind.Move) Include(ev.Y);
            float rim = back + 1.95f;
            var leaf = MeshKit.Nature("leaf");
            var rock = MeshKit.Nature("rock");
            var dark = Tokens.Element("dark");
            var trim = MeshKit.Building("trim", rock, rock);
            var sand = Color.Lerp(Tokens.Element("earth"), trim, .61f);
            var path = zone == 0 ? Color.Lerp(sand, leaf, .4f) : zone == 1 ? sand :
                zone == 2 ? Color.Lerp(dark, rock, .3f) : zone == 3 ? Color.Lerp(rock, Tokens.Element("ice"), .46f) : rock;
            var grass = zone == 0 ? MeshKit.Nature("leaf2") : zone == 1 ? Tokens.Element("wind") :
                zone == 2 ? dark : zone == 3 ? Tokens.Element("water") : MeshKit.Nature("bush");
            var gem = zone == 2 ? Tokens.Element("fire") : zone == 3 ? Tokens.Element("ice") : Tokens.Element("light");
            if (number == 2)
            {
                path = Color.Lerp(sand, Tokens.Element("wind"), .74f);
                grass = Color.Lerp(grass, Tokens.Element("water"), .34f);
            }
            if (number == 3)
            {
                path = Color.Lerp(rock, Tokens.Element("ice"), .25f);
                grass = Color.Lerp(leaf, Tokens.Element("dark"), .35f);
            }
            if (number == 4)
            {
                path = Color.Lerp(sand, Tokens.Element("earth"), .42f);
                grass = Color.Lerp(Tokens.Element("fire"), Tokens.BrandPrimary, .45f);
            }
            Color Tint(string key)
            {
                switch (key)
                {
                    case "land": return path;
                    case "dust": return Color.Lerp(path, trim, .12f);
                    case "moss": return Color.Lerp(path, grass, .40f);
                    case "red": return Tokens.Element("fire");
                    case "white": return Color.white;
                    case "shadow": return Color.Lerp(path, dark, .30f);
                    case "deep": return Color.Lerp(grass, dark, .47f);
                    case "etch": return Color.Lerp(path, trim, .30f);
                    case "edge": return Color.Lerp(grass, path, .38f);
                    case "ledge": return Color.Lerp(rock, trim, .42f);
                    case "stone": return Color.Lerp(rock, dark, zone == 2 ? .63f : .31f);
                    case "gold": return Tokens.BrandPrimary;
                    case "gem": return gem;
                    case "crown": return zone == 1 ? leaf : grass;
                    case "tip": return Color.Lerp(grass, gem, .37f);
                    case "trunk": return MeshKit.Nature("trunk");
                    default: return trim;
                }
            }

            var m = new ProcMesh();
            // Shared edge points form a gently mottled floor without tile seams.
            for (int z = -12; z < 12; z++)
            for (int x = -18; x < 18; x++)
            {
                V3 Tile(int u, int v) => P(u + .27f * Mathf.Sin(v * 5 + u), 0, v + .24f * Mathf.Cos(u + v * 7));
                bool outside = Mathf.Abs(x + .5f) > 6f || z + .5f > rim || z + .5f < front - 1.8f;
                var a = Tile(x, z); var b = Tile(x, z + 1); var c = Tile(x + 1, z + 1); var d = Tile(x + 1, z);
                m.Tri(outside ? "deep" : rng.Next(4) == 0 ? "dust" : "land", a, b, c);
                m.Tri(outside ? "edge" : rng.Next(5) == 0 ? "dust" : "land", a, c, d);
            }
            m.Offset = P(0, 0, .5f * (front + back));
            Ring(m, "etch", 2.5f, .038f, .003f, 64);
            Ring(m, "etch", 2.39f, .056f, .003f, 32, .72f);
            for (int i = 0; i < 8; i++)
            {
                m.YawDeg = i * 45;
                m.Quad("etch", P(0,.003f,2.24f), P(.14f,.003f,1.85f),
                    P(0,.003f,1.67f), P(-.14f,.003f,1.85f));
            }
            m.YawDeg = 0;
            for (int i = 0; i < 155; i++)
            {
                float x = Range(-6.5f, 6.5f), z = Range(-4.5f, 4.5f);
                float s = Range(.04f, .17f);
                m.Offset = P(x, 0, z);
                m.YawDeg = Range(0, 360);
                m.Tri("moss", P(-s, .002f, 0), P(0, .002f, s * .5f), P(s, .002f, 0));
            }
            // A low, irregular verge casts a painted shadow along the forest,
            // while the clear foreground silhouettes both teams at close range.
            for (int i = -20; i <= 20; i++)
            {
                m.Offset = P(i * .46f, 0, rim + Range(-.18f, .14f));
                m.YawDeg = Range(-15, 15);
                m.Ellipsoid("shadow", P(.13f, -.015f, 0), P(.71f, .035f, .57f), 8, 4);
                m.Ellipsoid(i % 2 == 0 ? "edge" : "deep", V3.Zero, P(.57f, .24f, .39f), 7, 4);
                m.Ellipsoid("crown", P(-.1f,.18f,.14f), P(.47f, .18f, .3f), 7, 4);
                bool near = i % 2 == 0;
                m.Offset = P(i * .46f, 0, near ? front - Range(1.50f, 2.05f) : rim - Range(.23f,.55f));
                m.Ellipsoid("moss", V3.Zero, P(.27f,.045f,.21f), 6, 3);
                if (number == 2)
                {
                    m.Cylinder("white", V3.Zero, .044f, .18f, 5);
                    m.Ellipsoid("red", P(0,.19f,0), P(.16f,.093f,.16f), 7, 4);
                    m.Ellipsoid("white", P(.04f,.255f,-.06f), P(.037f,.022f,.037f), 5, 3);
                }
                else
                {
                    for (int j = -1; j <= 1; j++)
                    {
                        var tip = P(.14f * j, Range(.095f, .29f), Range(-.07f,.08f));
                        m.Cone("crown", V3.Zero, .056f, tip.Length, 4, tip);
                        if (number != 3) m.Ellipsoid(j == 0 ? "white" : "gold", tip, P(.072f,.052f,.072f), 5, 3);
                    }
                }
            }
            // The front edge stays low so the camera never looks through a tree.
            for (int i = 0; i < 76; i++)
            {
                int side = i % 4;
                float x = side < 2 ? Range(-10, 10) : (side == 2 ? 1 : -1) * Range(6.6f, 8);
                float z = side < 2 ? (side == 0 ? rim + Range(1.02f, 1.94f) : front - Range(2, 2.8f)) : Range(-6, 6);
                m.Offset = P(x, 0, z);
                float s = Range(.56f, 1.22f);
                m.YawDeg = Range(0, 360);
                m.Ellipsoid("stone", V3.Zero, P(.64f, .36f, .54f) * s, 6, 3);
                m.Ellipsoid("crown", P(.32f,.19f,.28f), P(.57f, .31f, .46f) * s, 6, 3);
                if (side == 1 || z < front || i % 5 == 0) continue;
                if (zone <= 1 || zone == 3)
                {
                    m.Cylinder("trunk", V3.Zero, .16f * s, 1.3f * s, 6);
                    for (int h = 0; h < 3; h++)
                        m.Cone(h == 2 ? "tip" : "crown", P(0, (.62f + h * .55f) * s, 0),
                            (.91f - h * .14f) * s, 1.34f * s, 7);
                }
                else if (zone == 2)
                {
                    for (int b = -1; b <= 1; b++)
                        m.Cone(b == 0 ? "gem" : "stone", P(b * .3f, 0, 0), .31f * s,
                            (b == 0 ? 2.1f : 1.3f) * s, 5, P(b * .32f, 1, .15f));
                }
                else
                {
                    m.Cylinder("stone", V3.Zero, .40f, s * 2, 8);
                    m.Cylinder("gold", P(0, 2 * s, 0), .43f, .09f, 8);
                    m.Box("trim", P(0, 2 * s + .21f, 0), P(1, .24f, 1));
                }
            }
            if (zone == 0) ForestLandmark(m, number, rim);
            Part(_stage, "Battleground", m, Tint);
        }

        static void ForestLandmark(ProcMesh m, int number, float rim)
        {
            m.YawDeg = 0;
            for (int i = -4; i <= 4; i++)
            {
                float x = i * 1.64f;
                m.Offset = P(x, 0, rim - .14f);
                if (number == 1)
                {
                    // A low timber fence leads through the sunlit meadow.
                    m.Cylinder("trunk", V3.Zero, .105f, .83f, 7);
                    m.Cylinder("trim", P(0,.64f,0), .111f, .09f, 7);
                    m.Cone("gold", P(0,.83f,0), .11f, .12f, 7);
                    if (i < 4) m.Box("trunk", P(.82f,.53f,0), P(1.64f,.14f,.13f));
                }
                else if (number == 2)
                {
                    m.Ellipsoid("deep", P(0,.12f,.88f), P(1.1f,.82f,.81f), 8, 4);
                    m.Ellipsoid("crown", P(.4f,.64f,.88f), P(.88f,.61f,.68f), 8, 4);
                    // Moss-covered cairns punctuate the mushroom path.
                    for (int j = 0; j < 3; j++)
                        m.Ellipsoid(j == 2 ? "tip" : "stone", P(.055f * j,.22f + j * .265f,0),
                            P(.55f - j * .105f, .24f - j * .036f, .43f), 7, 4);
                }
                else if (number == 3)
                {
                    float h = i % 2 == 0 ? 1.58f : .76f;
                    m.Box("stone", P(0,h*.5f,0), P(1.54f,h,.73f));
                    m.Box("ledge", P(0,h,0), P(1.58f,.14f,.80f));
                    for (int j = -1; j <= 1; j++)
                        m.Cone("gem", P(.26f * j,.09f,-.34f), .18f, j == 0 ? .75f : .5f, 5, P(j*.34f,1,-.26f));
                }
                else
                {
                    // Gilded combs, crimson pennants and eggs at the beetle nest.
                    m.Cylinder("trunk", V3.Zero, .11f, 1.72f, 6);
                    m.Segment("gold", P(0,.98f,-.12f), P(0,.98f,-.24f), .51f, .51f, 6);
                    m.Segment("trunk", P(0,.98f,-.24f), P(0,.98f,-.25f), .40f, .40f, 6);
                    m.Ellipsoid("gold", P(0,.94f,-.25f), P(.17f,.23f,.13f), 7, 4);
                    m.Box("trunk", P(.78f,1.47f,0), P(1.59f,.08f,.13f));
                    m.Sheet("red", P(.43f,1.5f,-.07f), P(1.18f,1.5f,-.07f),
                        P(1.18f,.71f,-.07f), P(.81f,.44f,-.07f), P(.43f,.71f,-.07f));
                    m.Box("gold", P(.81f,.96f,-.09f), P(.15f,.42f,.03f));
                }
            }
        }
    }
}
#endif
