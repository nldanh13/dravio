using Dravio.Core.Procedural;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    public sealed partial class IslandPairStage
    {
        const float Tau = 2 * Mathf.PI;
        static V3 P(float x, float y, float z) => new V3(x, y, z);
        static Color Glow(Color c) { c.a = 0; return c; }

        static ProcMesh Portrait(DragonModel model, int age)
        {
            // Replace the island-distance pupils and their glints together so both blink.
            var face = model.Head;
            face.Parts["eye"].Clear();
            face.Parts["horn"].Clear();
            var body = model.Body;
            bool winged = model.FamilyId == "FAM_002";
            var eyes = new ProcMesh();
            float s = DragonShapes.HeadScale(age) * (model.FamilyId == "FAM_003" ? 1.1f : 1);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var center = P(.151f * sign, 0, .19f) * s;
                face.Ellipsoid("accent", center + V3.Up * (.056f * s), P(.079f, .092f, .063f) * s, 9, 6);
                eyes.Ellipsoid("iris", center + P(.01f * sign, 0, .029f) * s, P(.068f, .078f, .057f) * s, 10, 7);
                eyes.Ellipsoid("eye", center + P(.018f * sign, .011f, .043f) * s, P(.054f, .061f, .052f) * s, 9, 6);
                eyes.Ellipsoid("glint", center + P(.042f * sign, .036f, .079f) * s, P(.02f, .022f, .018f) * s, 7, 4);
                eyes.Ellipsoid("glint", center + P(.002f * sign, -.014f, .087f) * s, P(.009f, .009f, .009f) * s, 6, 4);
                face.Ellipsoid("cheek", P(.18f * sign, -.036f, .168f) * s, P(.044f, .018f, .023f) * s, 7, 4, 48 * sign);
                face.Cone("horn", P(.069f * sign, -.121f, .367f) * s, .017f * s, .049f * s, 6, V3.Up * -1);
                if (winged)
                {
                    var root = P(.113f * sign, .125f, -.079f) * s;
                    var mid = root + P(.042f * sign, .137f, -.067f) * s;
                    face.Segment("scales", root, mid, .079f * s, .045f * s, 6);
                    face.Cone("horn", mid, .047f * s, .15f * s, 6, P(.36f * sign, .74f, -.74f));
                }
                for (int j = 0; j < 3; j++)
                    face.Ellipsoid("scales", P((.22f - .014f * j) * sign, .025f + .041f * j, .071f - .048f * j) * s,
                        P(.024f, .025f, .026f) * ((1 - .17f * j) * s), 5, 4);

                // Wider shoulders, clawed paws and flanks on the two small quadruped rigs.
                if (!winged && model.FamilyId != "FAM_001") continue;
                float x = sign * (winged ? .2f : .26f);
                for (int leg = 0; leg < 2; leg++)
                {
                    float z = leg == 0 ? .3f : -.28f;
                    body.Ellipsoid("main", P(x, winged ? .47f : .35f, z), P(.14f, .208f, .17f), 8, 5);
                    body.Ellipsoid("accent", P(x, .108f, z + .042f), P(.121f, .096f, .145f), 8, 5);
                    for (int toe = -1; toe <= 1; toe++)
                        body.Ellipsoid("horn", P(x + .067f * toe, .053f, z + .16f - .017f * toe * toe), P(.038f, .042f, .063f), 6, 4);
                }
                for (int j = 0; j < 3; j++)
                    body.Ellipsoid("scales", P((winged ? .309f : .38f) * sign, model.Middle.Y + .052f * (j % 2), .125f - .14f * j),
                        P(.044f, .054f, .048f), 5, 4);
                for (int j = 0; j < 4; j++)
                {
                    float z = -.12f - .16f * j;
                    model.Tail.Cone("accent", P(.037f * sign, .074f + z * .21f, z), .055f, .145f + z * .12f, 5,
                        P(.58f * sign, .86f, -.86f));
                }
            }
            if (winged)
                for (int j = 0; j < 3; j++)
                    body.Ellipsoid("belly", P(0, .79f + .082f * j, .493f + .044f * j), P(.114f, .051f, .065f), 8, 4);
            face.Ellipsoid("accent", P(0, .134f, .19f) * s, P(.034f, .045f, .026f) * s);
            model.Jaw.Ellipsoid("cheek", P(0, .028f, .115f) * s, P(.061f, .015f, .075f) * s);
            return eyes;
        }

        void Sunset()
        {
            var m = new ProcMesh();
            V3 Point(int x, int y) => P(.2f * x, .16f * y, 0);
            for (int i = -25; i < 25; i++)
            for (int j = -24; j < 24; j++)
                m.Quad("sky", Point(i, j), Point(i, j + 1), Point(i + 1, j + 1), Point(i + 1, j));

            // Layer distant tree lines in camera space so the silhouettes never cross the actors.
            for (int j = 0; j < 3; j++)
            {
                float z = -.03f * (j + 1);
                V3 Ridge(int i)
                {
                    float x = i * .14f;
                    float y = -.48f - .16f * j + .21f * Mathf.Abs(x) + .09f * Mathf.Sin(i * .37f + 2 * j)
                        + .03f * Mathf.Sin(i * 2.4f + j);
                    return P(x, y, z);
                }
                for (int i = -36; i < 36; i++)
                {
                    var a = Ridge(i);
                    var b = Ridge(i + 1);
                    m.Quad("ridge", a, b, P(b.X, -4, z), P(a.X, -4, z));
                    if (j == 0 || Mathf.Abs(i) < 12) continue;
                    float h = .34f + .16f * Mathf.Cos(i * 2.4f);
                    m.Sheet("ridge", a - P(.12f, .09f, 0), a + V3.Up * h, a + P(.12f, -.09f, 0));
                }
            }
            var dark = Tokens.Element("dark");
            var violet = Color.Lerp(dark, Tokens.Info, .35f);
            var sunset = Color.Lerp(MeshKit.Nature("flower"), Tokens.Warning, .4f);
            var light = Color.Lerp(Tokens.Element("light"), Color.white, .47f);
            Color Sky(string key, V3 p)
            {
                float x2 = p.X * p.X, height = p.Y + .19f;
                float halo = Mathf.Exp(-.19f * x2 - 1.36f * height * height);
                if (key == "ridge")
                    return Glow(Color.Lerp(Tokens.BgPanelOpaque, violet, halo * 1.24f + p.Z * 6));
                var sky = Color.Lerp(Tokens.BgPanelOpaque, violet, Mathf.Exp(-.045f * x2 - .23f * p.Y * p.Y));
                float bloom = Mathf.Exp(-.68f * x2 - 2.1f * height * height);
                return Glow(Color.Lerp(Color.Lerp(sky, sunset, halo), light, bloom));
            }
            var backdrop = Part(_stage, "Dusk", m, Sky);
            backdrop.localRotation = _camera.transform.localRotation;
            backdrop.localPosition = Vector3.up * Focus + _camera.transform.forward * 5;
        }

        void Garden()
        {
            var m = new ProcMesh();
            bool empty = _a == null && _b == null;
            V3 Rim(float a) => P(2.62f * Mathf.Sin(a), 0, -1.36f * Mathf.Cos(a));
            for (int i = 0; i < 52; i++)
            {
                var a = Rim(i * Tau / 52);
                var b = Rim((i + 1) * Tau / 52);
                m.Tri("grass", V3.Zero, b * .0625f, a * .0625f);
                for (int j = 1; j < 16; j++)
                {
                    float r = j / 16f, s = (j + 1) / 16f;
                    m.Quad("grass", a * r, b * r, b * s, a * s);
                }
                m.Quad("bank", a, b, b * .98f - V3.Up * .15f, a * .98f - V3.Up * .15f);
                m.Quad("earth", a * .98f - V3.Up * .15f, b * .98f - V3.Up * .15f,
                    b * .82f - V3.Up * .48f, a * .82f - V3.Up * .48f);
                float h = .16f + .092f * Mathf.Cos(i * 2.4f);
                var root = a * .92f;
                var tip = a * 1.08f + V3.Up * h;
                var center = (root + tip) * .5f + V3.Up * .083f;
                m.Sheet("leaf", root, b * .98f + V3.Up * .063f, tip, center);
                m.Sheet("fern", root, (a + a - b) * .98f + V3.Up * .069f, tip, center);
                if (i % 3 != 1 || a.Z > 0) continue;
                var bud = root + V3.Up * h;
                m.Segment("fern", root, bud, .015f, .008f, 4);
                for (int k = 0; k < 5; k++)
                    m.Ellipsoid(i % 2 == 0 ? "blush" : "cream",
                        bud + P(.06f * Mathf.Sin(k * Tau / 5), .058f * Mathf.Cos(k * Tau / 5), 0),
                        P(.05f, .047f, .035f), 5, 3);
                m.Ellipsoid("sun", bud - P(0, 0, .045f), P(.043f, .043f, .026f), 6, 3);
            }
            // The nest is empty until the server actually awards an egg. Solo mode is a portrait.
            if (_pair || empty)
            {
                float r = empty ? .94f : .43f;
                var center = P(0, 0, empty ? 0 : -.59f);
                m.Ellipsoid("straw", center + V3.Up * (.19f * r), P(1, .19f, .9f) * r, 26, 5);
                for (int j = 0; j < 3; j++)
                {
                    V3 Weave(float a)
                    {
                        float k = a * 7 + Tau * j / 3;
                        float radius = r * (.96f + .076f * Mathf.Sin(k));
                        return center + P(radius * Mathf.Sin(a), r * (.31f + .1f * Mathf.Cos(k)), -.89f * radius * Mathf.Cos(a));
                    }
                    for (int i = 0; i < 48; i++)
                        m.Segment(j == 0 ? "bark" : j == 1 ? "twig" : "gold", Weave(i * Tau / 48),
                            Weave((i + 1) * Tau / 48), r * .091f, r * .096f, 5);
                }
            }
            var grass = Color.Lerp(MeshKit.Nature("leaf"), Tokens.Element("wind"), .32f);
            var fern = Color.Lerp(MeshKit.Nature("leaf2"), Tokens.Element("water"), .45f);
            var bark = MeshKit.Nature("trunk");
            var straw = MeshKit.Building("straw", bark, bark);
            var shade = Tokens.BgPanelOpaque;
            var pink = MeshKit.Nature("flower");
            var honey = Tokens.Warning;
            var cream = Color.Lerp(straw, Color.white, .8f);
            Color PaintGarden(string key, V3 p)
            {
                switch (key)
                {
                    case "grass":
                        float Shadow(float x, float z, float r)
                        {
                            float dx = p.X - x, dz = p.Z - z;
                            return Mathf.Exp(-(3 * dx * dx + 8 * dz * dz) / (r * r));
                        }
                        float d = _pair ? Shadow(0, -.59f, .72f) : empty ? Shadow(0, 0, 1.61f) : 0;
                        if (_a != null) d += Shadow(-_a.Offset, 0, _a.Scale);
                        if (_b != null) d += Shadow(_b.Offset, 0, _b.Scale);
                        return Color.Lerp(Color.Lerp(grass, fern, p.Length * .27f), shade, d * .74f);
                    case "leaf": return grass;
                    case "fern": return fern;
                    case "bank": return Color.Lerp(fern, shade, .4f);
                    case "earth": return Color.Lerp(bark, shade, .3f - p.Y);
                    case "straw": return Color.Lerp(bark, straw, .2f);
                    case "bark": return bark;
                    case "twig": return Color.Lerp(bark, straw, .49f);
                    case "gold": return straw;
                    case "blush": return pink;
                    case "cream": return cream;
                    default: return honey;
                }
            }
            Part(_stage, "Garden", m, PaintGarden);
        }

        static void Spark(ProcMesh m, string key, V3 center, float r)
        {
            var up = V3.Up * r;
            var side = P(.68f * r, 0, 0);
            m.Sheet(key, center + up, center - side * .39f, center - up, center + side * .39f);
            m.Sheet(key, center + side, center + up * .27f, center - side, center - up * .27f);
        }

        Transform Fireflies(Color left, Color right, bool burst)
        {
            var m = new ProcMesh();
            for (int i = 0; i < 34; i++)
            {
                float a = i * 2.4f;
                var p = P(Mathf.Sin(a), Mathf.Cos(a), 0);
                if (burst)
                {
                    p = p * (.64f + .21f * (i % 4));
                    if (i % 4 == 1)
                    {
                        var edge = P(p.Y, -p.X, 0) * .042f;
                        m.Sheet(i % 3 == 0 ? "left" : "right", p * .62f, p * .86f + edge, p, p * .86f - edge);
                    }
                }
                else p = P((i % 2 == 0 ? 1 : -1) * (.17f + i * .086f), -.54f + p.Y * .99f, 2.05f);
                Spark(m, i % 3 == 0 ? "warm" : p.X < 0 ? "left" : "right", p, i % 3 == 0 ? .073f : .032f);
            }
            var gold = Color.Lerp(Tokens.Warning, Color.white, .59f);
            left = Color.Lerp(left, Color.white, .58f);
            right = Color.Lerp(right, Color.white, .58f);
            var stars = Part(_stage, burst ? "Confetti" : "Fireflies", m,
                (key, p) => Glow(key == "warm" ? gold : key == "left" ? left : right));
            if (burst) stars.localPosition = new Vector3(0, .86f, .56f);
            return stars;
        }

        Transform Blossom(Color left, Color right)
        {
            var m = new ProcMesh();
            V3 Heart(float a)
            {
                float x = Mathf.Sin(a);
                float y = 13 * Mathf.Cos(a) - 5 * Mathf.Cos(2 * a) - 2 * Mathf.Cos(3 * a) - Mathf.Cos(4 * a);
                return P(.21f * x * x * x, .013f * y, 0);
            }
            for (int i = 0; i < 28; i++)
            {
                var a = Heart(i * Tau / 28);
                var b = Heart((i + 1) * Tau / 28);
                m.Tri("heart", a, b, P(0, 0, -.106f));
                m.Quad("rim", a, a * 1.14f, b * 1.14f, b);
            }
            Spark(m, "glint", P(-.093f, .116f, -.122f), .047f);
            Spark(m, "glint", P(.234f, .128f, 0), .069f);
            var rose = Color.Lerp(MeshKit.Nature("flower"), Tokens.Element("fire"), .28f);
            var gold = Tokens.Warning;
            var rim = Color.Lerp(left, right, .5f);
            return Part(_stage, "Heart", m, (key, p) => key == "heart" ? Color.Lerp(rose, gold, .15f + p.Y)
                : Glow(key == "rim" ? Color.Lerp(rim, Color.white, .7f) : Color.white));
        }
    }
}
