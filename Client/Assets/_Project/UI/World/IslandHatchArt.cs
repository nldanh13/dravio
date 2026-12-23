#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using Dravio.Core.Procedural;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    public sealed partial class IslandHatchStage
    {
        const float Tau = 2 * Mathf.PI;
        static V3 P(float x, float y, float z) => new V3(x, y, z);
        static V3 Radial(float a) => P(Mathf.Sin(a), 0, -Mathf.Cos(a));
        static Color Glow(Color c) { c.a = 0; return c; }

        // A camera-facing gradient with a diffuse pool of shadow beneath the nest.
        void Backdrop()
        {
            var m = new ProcMesh();
            V3 Corner(int i, int j) => P(i * .20f, j * .10f, 0);
            for (int i = -22; i < 22; i++)
            for (int j = -22; j < 22; j++)
                m.Quad("sky", Corner(i, j), Corner(i, j + 1), Corner(i + 1, j + 1), Corner(i + 1, j));
            // Concentric arcs broken with glints and directional marks.
            V3 Arc(float a, float r) => P(r * Mathf.Sin(a), .1f + r * Mathf.Cos(a), -.03f);
            for (int i = 0; i < 120; i++)
            {
                float a = i * Tau / 120;
                if (i % 10 != 0)
                    m.Sheet("arc", Arc(a, 1.31f), Arc(a, 1.318f),
                        Arc(a + Tau / 120, 1.318f), Arc(a + Tau / 120, 1.31f));
                if (i % 2 == 0)
                    m.Sheet("arc", Arc(a - .005f, 1.35f), Arc(a + .005f, 1.35f),
                        Arc(a, i % 10 == 0 ? 1.45f : 1.38f));
            }
            var shade = Tokens.BgPanelOpaque;
            var twilight = Color.Lerp(Tokens.Info, _element, .34f);
            var light = Color.Lerp(twilight, Color.white, .26f);
            Color Sky(string key, V3 p)
            {
                if (key == "arc") return Glow(Color.Lerp(twilight, Tokens.Warning, .5f));
                float height = p.Y + 1.06f, x2 = p.X * p.X;
                float halo = Mathf.Exp(-.74f * x2 - 1.1f * p.Y * p.Y);
                float shadow = Mathf.Exp(-.72f * x2 - 15 * height * height);
                var sky = Color.Lerp(shade, twilight, .24f * Mathf.Exp(-.25f * x2 - .4f * height * height));
                return Glow(Color.Lerp(Color.Lerp(sky, light, halo), Color.black, .68f * shadow));
            }
            var backdrop = Part(_stage, "Moonlight", m, Sky);
            backdrop.localRotation = _camera.transform.localRotation;
            backdrop.localPosition = Vector3.up * Focus + _camera.transform.forward * 4;
        }

        Transform Sparkles(bool burst)
        {
            var m = new ProcMesh();
            for (int i = 0; i < (burst ? 20 : 30); i++)
            {
                float a = i * 2.4f;
                float x = (.95f + i * .068f) * (i % 2 == 0 ? 1 : -1);
                var p = P(x, .79f * Mathf.Sin(a), .44f);
                if (burst)
                {
                    var dir = P(Mathf.Sin(a), Mathf.Cos(a), 0);
                    var edge = P(dir.Y, -dir.X, 0) * .045f;
                    p = dir * (1.19f + i % 3 * .16f);
                    m.Sheet(i % 2 == 0 ? "sun" : "light", dir * .52f, dir * .81f + edge,
                        p * .91f, dir * .81f - edge);
                }
                float r = burst ? .064f : i % 3 == 0 ? .072f : .029f;
                var side = P(r * .61f, 0, 0);
                var up = V3.Up * r;
                m.Sheet("sun", p + up, p - side * .48f, p - up, p + side * .48f);
                m.Sheet("sun", p + side, p + up * .31f, p - side, p - up * .31f);
            }
            var tint = Color.Lerp(_element, Color.white, .46f);
            var honey = Tokens.Element("light");
            var stars = Part(_stage, burst ? "FirstLight" : "Fireflies", m,
                (k, p) => Glow(k == "light" ? tint : honey));
            if (burst) stars.localPosition = new Vector3(0, 1.05f, 1);
            return stars;
        }

        void Nest()
        {
            var m = new ProcMesh();
            m.Ellipsoid("bark", P(0, .17f, 0), P(1.24f, .157f, 1.08f), 28, 6);
            // A soft contact shadow darkens the woven grass where the egg rests.
            for (int i = 0; i < 36; i++)
            {
                var root = V3.Up * .34f;
                var dir = Radial(Tau * i / 36);
                var next = Radial(Tau * (i + 1) / 36);
                m.Tri("straw", root, root + next * 1.08f, root + dir * 1.08f);
                var outside = dir * 1.09f + V3.Up * .36f;
                var inside = root + next * (.74f + .085f * Mathf.Cos(i * 2.4f));
                m.Segment(i % 2 == 0 ? "wood" : "gold", outside, inside, .041f, .009f, 4);
            }
            // Three interwoven strands; the lower strand rests on the ground.
            for (int j = 0; j < 3; j++)
            {
                V3 Twig(float a)
                {
                    float k = 8 * a + j * Tau / 3;
                    return Radial(a) * (1.16f + .081f * Mathf.Cos(k)) + V3.Up * (.29f + .095f * Mathf.Sin(k));
                }
                for (int i = 0; i < 64; i++)
                    m.Segment(j == 0 ? "wood" : j == 1 ? "bark" : "gold",
                        Twig(i * Tau / 64), Twig((i + 1) * Tau / 64), .086f, .09f, 6);
            }
            for (int j = 0; j < 38; j++)
            {
                float a = Tau * j / 38, length = .41f + .17f * Mathf.Cos(j * 2.3f);
                var axis = Radial(a);
                var side = Radial(a + Mathf.PI * .5f);
                var root = axis * .96f + V3.Up * .14f;
                var tip = root + axis * length + side * .34f + V3.Up * (.21f + axis.Z * .29f);
                var mid = V3.Lerp(root, tip, .52f);
                var edge = mid + V3.Up * .13f;
                foreach (int sign in new[] { -1, 1 })
                {
                    var rim = mid + side * (.2f * sign);
                    string key = sign == 1 ? "fern" : "leaf";
                    m.Sheet(key, root, rim, edge);
                    m.Sheet(key, rim, tip, edge);
                }
                m.Segment("vein", root, edge, .018f, .012f, 4);
            }
            foreach (float a in new[] { -.93f, -.72f, .58f, 1.02f, 1.23f })
            {
                var bud = Radial(a) * 1.31f + V3.Up * .365f;
                float s = a == -.93f || a == 1.02f ? 1 : .68f;
                for (int j = 0; j < 5; j++)
                {
                    float k = j * Tau / 5;
                    var p = bud + P(Mathf.Cos(k), Mathf.Sin(k), 0) * (.097f * s);
                    m.Ellipsoid(s == 1 ? "pink" : "ivory", p, P(.078f, .081f, .054f) * s, 6, 4);
                }
                m.Ellipsoid("pollen", bud - P(0, 0, .065f), P(.063f, .064f, .049f) * s, 6, 4);
            }
            var bark = MeshKit.Nature("trunk");
            var straw = MeshKit.Building("straw", bark, bark);
            var leaf = MeshKit.Nature("leaf");
            var fern = Color.Lerp(MeshKit.Nature("leaf2"), Tokens.Element("water"), .39f);
            var pink = MeshKit.Nature("flower");
            var ivory = MeshKit.Dragon("horn", _element);
            var pollen = Tokens.Warning;
            Color PaintNest(string key, V3 p)
            {
                switch (key)
                {
                    case "bark": return bark;
                    case "wood": return Color.Lerp(bark, straw, .39f);
                    case "gold": return Color.Lerp(bark, straw, .79f);
                    case "straw": return Color.Lerp(Color.Lerp(bark, Color.black, .78f), straw, p.Length - .34f);
                    case "leaf": return leaf;
                    case "fern": return fern;
                    case "vein": return Color.Lerp(leaf, straw, .5f);
                    case "pink": return pink;
                    case "ivory": return ivory;
                    default: return pollen;
                }
            }
            Part(_stage, "WovenNest", m, PaintNest);
        }

        // Portrait-scale detail attached to the existing poseable baby head.
        void Portrait(DragonModel rig)
        {
            var m = rig.Head;
            float s = DragonShapes.HeadScale(0) * (rig.FamilyId == "FAM_003" ? 1.1f : 1);
            foreach (int side in new[] { -1, 1 })
            {
                var eye = P(.156f * side, .056f, .201f) * s;
                m.Ellipsoid("accent", eye, P(.078f, .09f, .065f) * s, 9, 6);
                m.Ellipsoid("eye", eye + P(.006f * side, .004f, .027f) * s, P(.063f, .077f, .056f) * s, 10, 7);
                m.Ellipsoid("glint", eye + P(.018f, .034f, .074f) * s, P(.019f, .021f, .015f) * s, 8, 5);
                m.Ellipsoid("glint", eye + P(-.024f, -.016f, .078f) * s, P(.007f, .008f, .006f) * s, 6, 4);
                m.Ellipsoid("cheek", P(.181f * side, -.031f, .162f) * s,
                    P(.042f, .021f, .02f) * s, 8, 5, 49 * side);
                m.Cone("horn", P(.061f * side, -.122f, .367f) * s, .018f * s, .058f * s, 6, V3.Up * -1);
            }
            m.Ellipsoid("accent", P(0, .135f, .19f) * s, P(.034f, .047f, .027f) * s);
            rig.Jaw.Ellipsoid("cheek", P(0, .027f, .115f) * s, P(.059f, .014f, .076f) * s);
        }

        // Sample both sides of a jagged seam on exactly the same egg surface.
        static V3 Surface(float a, float lat)
        {
            float y = Mathf.Sin(lat);
            return Radial(a) * (.743f * Mathf.Cos(lat) * (1 - .19f * y)) + V3.Up * (.98f * y);
        }

        static float Seam(float a) => .074f + .14f * Mathf.Sin(10 * a) + .05f * Mathf.Cos(4 * a);
        static V3 PiecePivot(int i) => Radial((i + .5f) * Tau / 6) * .47f + V3.Up * (i < 6 ? .51f : -.42f);

        static void Mark(ProcMesh m, string key, float a, float y, float r, bool hollow)
        {
            V3 Spot(float angle, float size) => Surface(a + Mathf.Cos(angle) * size,
                y + Mathf.Sin(angle) * size * .69f) * 1.012f;
            for (int i = 0; i < 12; i++)
            {
                float u = i * Tau / 12, v = (i + 1) * Tau / 12;
                if (hollow)
                    m.Sheet(key, Spot(u, r), Spot(v, r), Spot(v, r * .56f), Spot(u, r * .56f));
                else m.Sheet(key, Spot(u, r), Spot(v, r), Spot(u, 0));
            }
        }

        void Shell()
        {
            var pearl = MeshKit.Dragon("horn", _element);
            var gold = Tokens.Warning;
            var dark = Color.Lerp(_element, Tokens.BgPanelOpaque, .41f);
            var cap = Color.Lerp(_element, pearl, .64f);
            string pattern = _species?.EggPattern;
            var seams = new[] { new ProcMesh(), new ProcMesh(), new ProcMesh() };
            const int slices = 48;
            for (int i = 0; i < _pieces.Length; i++)
            {
                var pivot = PiecePivot(i);
                var m = new ProcMesh { Offset = pivot * -1 };
                bool top = i < 6;
                float start = (i % 6) * Tau / 6;
                for (int k = 0; k < 8; k++)
                {
                    float a = start + k * Tau / slices, b = a + Tau / slices;
                    V3 Point(float angle, int j) => Surface(angle,
                        Mathf.Lerp(Seam(angle), top ? Tau / 4 : -Tau / 4, j / 10f));
                    for (int j = 0; j < 10; j++)
                    {
                        var p = Point(a, j);
                        var q = Point(b, j);
                        var r = Point(b, j + 1);
                        var s = Point(a, j + 1);
                        string key = pattern == "sọc" && k < 2 ? "mark" : "shell";
                        m.TriOut(key, p, q, r, V3.Zero);
                        if (j < 9) m.TriOut(key, p, r, s, V3.Zero);
                        m.TriOut("inside", p, q, r, p * 2);
                        if (j < 9) m.TriOut("inside", p, r, s, p * 2);
                    }
                    if (top)
                    {
                        var p = Point(a, 0);
                        var q = Point(b, 0);
                        int step = i == 0 || i == 5 ? 0 : i == 1 || i == 4 ? 1 : 2;
                        seams[step].Segment("light", p, q, .027f, .027f, 5);
                    }
                    float Ridge(float theta) => (top ? .89f : -.7f) + .1f * Mathf.Cos(theta * 6);
                    var from = Surface(a, Ridge(a)) * 1.007f;
                    var to = Surface(b, Ridge(b)) * 1.007f;
                    m.Segment("gold", from, to, .023f, .023f, 5);
                }
                if (pattern == "chấm" || pattern == "vòng")
                    Mark(m, "mark", start + .54f, top ? .53f : -.34f, .21f, pattern == "vòng");
                if (pattern == "vảy")
                    for (int j = 0; j < 3; j++)
                    {
                        float a = start + .18f + j * .34f, y = top ? .51f : -.33f;
                        m.Sheet("mark", Surface(a, y - .15f) * 1.014f, Surface(a - .14f, y) * 1.014f,
                            Surface(a, y + .11f) * 1.014f, Surface(a + .14f, y) * 1.014f);
                    }
                if (pattern != "trơn")
                {
                    Mark(m, "gold", start + .17f, top ? .37f : -.47f, .068f, false);
                    Mark(m, "pearl", start + .86f, top ? .61f : -.24f, .09f, false);
                }
                Color Tint(string key, V3 p)
                {
                    switch (key)
                    {
                        case "mark": return top ? dark : pearl;
                        case "pearl": return Color.white;
                        case "inside": return pearl;
                        case "gold": return gold;
                        default: return Color.Lerp(_element, cap, .35f + (p.Y + pivot.Y) * .83f);
                    }
                }
                _pieces[i] = Part(_egg, "Shell_" + i, m, Tint, pivot);
            }
            for (int i = 0; i < seams.Length; i++)
                _cracks[i] = Part(_egg, "Crack_" + i, seams[i], (key, p) => Glow(Color.Lerp(gold, Color.white, .71f)));
        }
    }
}
#endif
