using Dravio.Core.Procedural;
using Dravio.Domain.State;
using UnityEngine;

namespace Dravio.UI.World
{
    // Generated only on a new tutorial milestone, phase, result or skin.
    internal sealed class IslandCoreGeometry
    {
        readonly int _step;
        readonly bool _sleeping, _icy, _storm, _victory, _shelter;
        readonly Color _base, _gold, _frost;
        public readonly Color Glow;

        public IslandCoreGeometry(CorePhase phase, int step, string result)
        {
            _step = step;
            _sleeping = phase == CorePhase.Dormant;
            _storm = phase == CorePhase.Storm;
            _icy = _storm || result == "missed" || result == "lost";
            _victory = result == "won";
            _shelter = result == "sheltered";
            _base = WorldKit.Pal("core.basalt", "#30566C");
            _gold = WorldKit.Pal("core.gold", "#FFCB65");
            _frost = WorldKit.Pal("core.frost", "#87DFFF");
            Glow = _sleeping ? Color.Lerp(_base, _frost, step * .14f) :
                _icy ? _frost : _victory || phase == CorePhase.Tending ? _gold :
                phase == CorePhase.Warning ? WorldKit.Pal("core.alert", "#FF7963") :
                _shelter ? WorldKit.Pal("core.protected", "#C7ABFF") :
                WorldKit.Pal("core.jade", "#60F8D6");
        }

        Color Palette(string key)
        {
            switch (key)
            {
                case "stone": return _base;
                case "metal": return _sleeping ? Color.Lerp(_base, _gold, .5f) : _gold;
                case "shade": return Color.Lerp(Glow, _base, .48f);
                case "glint": return Color.Lerp(Glow, Color.white, .75f);
                case "glow": return Glow;
                case "root": return _icy ? _frost : MeshKit.Nature("trunk");
                default: return MeshKit.Nature(key);
            }
        }

        static V3 Radial(float angle) => new V3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        const float Turn = 2 * Mathf.PI;

        public Mesh Heart()
        {
            // A cut stone with a sloped crown and alternating dark/light facets.
            var m = new ProcMesh();
            float r = _sleeping ? .19f : .36f;
            for (int i = 0; i < 6; i++)
            {
                var a = Radial(Turn * i / 6) * r;
                var b = Radial(Turn * (i + 1) / 6) * r;
                var c = (a + V3.Up * r) * .68f;
                var d = (b + V3.Up * r) * .68f;
                m.TriOut(i % 2 == 0 ? "glow" : "shade", a, b, V3.Up * (-1.3f * r), V3.Zero);
                m.QuadOut(i % 2 == 0 ? "glint" : "glow", a, c, d, b, V3.Zero);
                m.TriOut("glint", c, d, V3.Up * (1.5f * r), V3.Zero);
            }
            return OrganicIslandMesh.ColoredMesh(m, Palette, "Core gem (owned)");
        }

        public Mesh Orbit()
        {
            var m = new ProcMesh();
            int count = _victory ? 8 : _shelter ? 6 : 4;
            for (int i = 0; i < count; i++)
            {
                var p = Radial(i * Turn / count) * .56f;
                var tangent = new V3(-p.Z, 0, p.X) * .12f;
                var h = V3.Up * (_victory ? .17f : .11f);
                m.Quad("glint", p - tangent, p + h, p + tangent, p - h);
                // Interrupted filigree arcs, rendered with the unlit material.
                for (int j = 1; j <= 5; j++)
                {
                    var a = Radial((i + j / 7f) * Turn / count);
                    var b = Radial((i + (j + 1) / 7f) * Turn / count);
                    m.Quad("glow", a * .545f, b * .545f, b * .58f, a * .58f);
                }
            }
            return OrganicIslandMesh.ColoredMesh(m, Palette, "Core orbit (owned)");
        }

        public Mesh Grove()
        {
            var m = new ProcMesh();
            m.Segment("stone", V3.Zero, V3.Up * .22f, .52f, .38f, 8);
            m.Cylinder("metal", V3.Up * .22f, .43f, .07f);
            m.Segment("stone", V3.Up * .29f, V3.Up * .47f, .30f, .44f, 8);
            m.Cylinder("glow", V3.Up * .47f, .39f, .05f);
            for (int i = 0; i < 6; i++)
            {
                var p = Radial(i * Turn / 6);
                m.Cone("metal", p * .37f + V3.Up * .47f, .115f, .39f, 4, V3.Up + p * .24f);
            }

            // Grow around the front and west edges, away from the building.
            int count = _sleeping ? 2 : 6;
            for (int i = 0; i < count; i++)
            {
                var dir = Radial(2.07f + i * .63f);
                var side = new V3(-dir.Z, 0, dir.X);
                var start = dir * .35f;
                float reach = .82f + _step * (.33f + .06f * (i % 3));
                for (int j = 1; j <= 4; j++)
                {
                    float u = j / 4f;
                    var tip = dir * Mathf.Lerp(.35f, reach, u) +
                        side * (.33f * Mathf.Sin(i * 3f + j * 1.93f) * u) + V3.Up * .025f;
                    float width = Mathf.Lerp(.13f, .036f, u);
                    m.Segment("root", start, tip, width + .024f, width, 5, caps: false);
                    if (!_sleeping)
                    {
                        m.Segment("glow", start + V3.Up * (width + .024f), tip + V3.Up * width,
                            .033f, .022f, 3, caps: false);
                        if (j == 3)
                        {
                            var fork = tip + (dir + side * (i % 2 == 0 ? 1f : -1f)) * .65f;
                            m.Cone("root", tip, .078f, (fork - tip).Length, 4, fork - tip);
                            if (_step >= 7) Sprout(m, fork, i + 3);
                        }
                    }
                    start = tip;
                }
                if (!_sleeping) Sprout(m, start, i);
            }
            return OrganicIslandMesh.ColoredMesh(m, Palette, "Core grove (owned)");
        }

        void Sprout(ProcMesh m, V3 at, int seed)
        {
            for (int k = 0; k < 3; k++)
            {
                var d = Radial(seed + k * Turn / 3);
                if (_icy)
                {
                    m.Cone(k == 0 ? "glint" : "glow", at + d * .14f, .15f,
                        (k == 0 ? .86f : .54f) * (_storm ? 1f : .54f), 5, V3.Up + d * .35f);
                }
                else
                {
                    m.Cone(k == 0 ? "leaf" : "leaf2", at + d * .08f, .13f,
                        .42f, 4, V3.Up + d * 1.3f);
                }
            }
            if (_icy || _step < 8) return;
            m.Ellipsoid(_victory ? "metal" : seed % 2 == 0 ? "flower" : "flower2",
                at + V3.Up * .32f, new V3(.155f, .14f, .155f), 5, 3);
        }

        public Mesh Mist()
        {
            // Wavy annulus with feathered edges. The controller recedes it as
            // progress advances. Global fog and the day/night owner stay intact.
            const int n = 48;
            var positions = new Vector3[n * 3];
            var colors = new Color[n * 3];
            var indices = new int[n * 12];
            var tint = Color.Lerp(_frost, Color.white, _icy ? .15f : .75f);
            float alpha = _storm ? .54f : _icy ? .38f : .34f - .02f * _step;
            for (int i = 0; i < n; i++)
            {
                float a = Turn * i / n;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                float r = 1f + Mathf.Cos(a * 5) * .09f + Mathf.Sin(a * 9) * .055f;
                int k = i * 3;
                positions[k] = dir * (r * .65f) + Vector3.up * .09f;
                positions[k + 1] = dir * (r * 1.35f) + Vector3.up * (1.3f + .48f * Mathf.Cos(6 * a));
                positions[k + 2] = dir * (r * 2.5f) + Vector3.up * .22f;
                tint.a = 0;
                colors[k] = colors[k + 2] = tint;
                tint.a = alpha;
                colors[k + 1] = tint;
                for (int j = 0; j < 2; j++)
                {
                    int p = i * 12 + j * 6, x = k + j, y = (x + 3) % positions.Length;
                    indices[p] = x; indices[p + 1] = y; indices[p + 2] = x + 1;
                    indices[p + 3] = y; indices[p + 4] = y + 1; indices[p + 5] = x + 1;
                }
            }
            return new Mesh { name = "Core mist (owned)", vertices = positions, colors = colors, triangles = indices };
        }
    }
}
