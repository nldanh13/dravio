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
            // Start from the same parchment/wood/olive palette as the island.
            // Later biomes keep a restrained elemental tint, not neon triangles.
            var sand = Color.Lerp(WorldKit.Pal("mat.straw", "#E3C26B"), trim, .56f);
            var meadow = Color.Lerp(MeshKit.Nature("bush"), sand, .26f);
            var path = zone == 0 ? sand : zone == 1 ? Color.Lerp(sand, trim, .18f) :
                zone == 2 ? Color.Lerp(sand, rock, .32f) :
                zone == 3 ? Color.Lerp(sand, Tokens.Element("ice"), .22f) : Color.Lerp(sand, rock, .32f);
            var grass = zone == 0 ? meadow : zone == 1 ? Color.Lerp(meadow, leaf, .25f) :
                zone == 2 ? Color.Lerp(meadow, dark, .36f) :
                zone == 3 ? Color.Lerp(meadow, Tokens.Element("ice"), .30f) : Color.Lerp(meadow, rock, .26f);
            var gem = zone == 2 ? Tokens.Element("fire") : zone == 3 ? Tokens.Element("ice") : Tokens.Element("light");
            if (number == 2) grass = Color.Lerp(grass, Tokens.Element("water"), .13f);
            if (number == 3) { path = Color.Lerp(sand, rock, .18f); grass = Color.Lerp(meadow, leaf, .24f); }
            if (number == 4) path = Color.Lerp(sand, Tokens.Element("earth"), .18f);
            Color Tint(string key)
            {
                switch (key)
                {
                    case "ground": return path;
                    case "moss": return Color.Lerp(path, grass, .40f);
                    case "red": return Tokens.Element("fire");
                    case "white": return Color.white;
                    case "shadow": return Color.Lerp(grass, dark, .16f);
                    case "deep": return Color.Lerp(grass, dark, .18f);
                    case "etch": return Color.Lerp(path, trim, .18f);
                    case "edge": return Color.Lerp(grass, path, .38f);
                    case "ledge": return Color.Lerp(rock, trim, .42f);
                    case "stone": return Color.Lerp(rock, trim, .24f);
                    case "gold": return Tokens.BrandPrimary;
                    case "gem": return gem;
                    case "crown": return zone == 1 ? leaf : grass;
                    case "tip": return Color.Lerp(grass, gem, .19f);
                    case "flower": return MeshKit.Nature("flower");
                    case "trunk": return MeshKit.Nature("trunk");
                    default: return trim;
                }
            }

            var m = new ProcMesh();
            // One floor color key; the actual color is computed per vertex
            // after Part builds the existing single submesh. Identical shared
            // corner positions get identical colors, even across a diagonal.
            for (int z = -12; z < 12; z++)
            for (int x = -18; x < 18; x++)
                m.Quad("ground", P(x,0,z), P(x,0,z+1), P(x+1,0,z+1), P(x+1,0,z));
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
            // Low warm stones and rounded shrub clumps only outside the
            // recorded battle corridor. Fewer, smoother shapes, not scattered
            // triangle confetti. Foreground foliage remains below the actors.
            for (int i = -10; i <= 10; i++)
            {
                float x = i * .88f + Range(-.13f,.13f);
                m.Offset = P(x, 0, rim + Range(-.10f,.20f));
                m.YawDeg = Range(-18,18);
                m.Ellipsoid("shadow", P(.10f,-.024f,0), P(.67f,.030f,.47f), 8, 3);
                m.Ellipsoid(i % 2 == 0 ? "edge" : "deep", P(0,.10f,0), P(.55f,.30f,.40f), 10, 4);
                m.Ellipsoid("crown", P(-.14f,.22f,.15f), P(.39f,.26f,.34f), 8, 4);
                m.Ellipsoid("tip", P(.19f,.17f,.08f), P(.28f,.19f,.26f), 8, 3);
                m.Offset = P(x, 0, i % 2 == 0 ? front - Range(1.63f,2.15f) : rim - Range(.15f,.36f));
                m.Ellipsoid("stone", P(.03f,.035f,0), P(.24f,.105f,.17f), 8, 3);
                if (i % 3 != 0) continue;
                // Small two-flower groups, not an extra transparent effect.
                for (int j = -1; j <= 1; j += 2)
                {
                    var p = P(j * .12f,.10f,Range(-.05f,.08f));
                    m.Ellipsoid("crown", p * .6f, P(.070f,.062f,.075f), 6, 3);
                    m.Ellipsoid(j < 0 ? "flower" : "gold", p, P(.066f,.038f,.066f), 6, 3);
                }
            }
            // The front edge stays low so the camera never looks through a tree.
            for (int i = 0; i < 36; i++)
            {
                int side = i % 4;
                float x = side < 2 ? Range(-10, 10) : (side == 2 ? 1 : -1) * Range(7.3f, 8.6f);
                float z = side < 2 ? (side == 0 ? rim + Range(1.02f, 1.94f) : front - Range(2, 2.8f)) : Range(-6, 6);
                m.Offset = P(x, 0, z);
                float s = Range(.56f, 1.22f);
                m.YawDeg = Range(0, 360);
                m.Ellipsoid("stone", P(0,.10f,0), P(.64f,.29f,.54f) * s, 8, 4);
                m.Ellipsoid("crown", P(.32f,.19f,.28f), P(.57f,.31f,.46f) * s, 8, 4);
                if (side != 0 || i % 8 != 0) continue;
                if (zone <= 1 || zone == 3)
                {
                    m.Cylinder("trunk", V3.Zero, .16f * s, 1.3f * s, 6);
                    m.Ellipsoid("deep", P(-.21f,1.22f,0) * s, P(.76f,.72f,.64f) * s, 9, 4);
                    m.Ellipsoid("crown", P(.27f,1.40f,.08f) * s, P(.66f,.73f,.60f) * s, 9, 4);
                    m.Ellipsoid("tip", P(.03f,1.86f,.02f) * s, P(.58f,.48f,.55f) * s, 8, 3);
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
            var terrain = Part(_stage, "Battleground", m, Tint);
            var mesh = terrain.GetComponent<MeshFilter>().sharedMesh;
            var colors = mesh.colors32;
            var ground = m.Parts["ground"]; // first key, same Part vertex order
            for (int i = 0; i < ground.Count; i++)
            {
                var p = ground[i];
                float edge = BattleGroundBlend.Edge(p.X, p.Z, front, back);
                float wash = BattleGroundBlend.Wash(p.X, p.Z);
                colors[i] = Color.Lerp(Color.Lerp(path, grass, edge), trim, wash);
            }
            mesh.colors32 = colors; // sRGB; same shared battle shader and material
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
                    m.Ellipsoid("stone", P(0,h*.38f,0), P(.75f,h*.46f,.43f), 8, 4);
                    m.Ellipsoid("edge", P(-.10f,h*.73f,.04f), P(.54f,h*.26f,.37f), 8, 3);
                    m.Ellipsoid("gem", P(.24f,.20f,-.34f), P(.15f,.22f,.12f), 6, 3);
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
