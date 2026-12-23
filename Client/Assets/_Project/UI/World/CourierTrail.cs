#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using Dravio.Domain.Presenters;
using UnityEngine;

namespace Dravio.UI.World
{
    // A single transparent mesh on the ground, in the same local coordinates
    // as the walking dragon. No colliders, per-step objects or per-frame arrays.
    public sealed class CourierTrail : MonoBehaviour
    {
        const int Sides = 32;
        static readonly Vector3[] Circle = MakeCircle();
        Mesh _mesh;
        Material _material;
        Vector3[] _points, _vertices;
        Color32[] _colors;
        float[] _waypoints;
        Color _outbound, _inbound, _edge;
        int _cursor;

        static Vector3[] MakeCircle()
        {
            var circle = new Vector3[Sides + 1];
            for (int i = 0; i < Sides; i++)
            {
                float a = 2f * Mathf.PI * i / Sides;
                circle[i] = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            }
            circle[Sides] = circle[0];
            return circle;
        }

        internal static CourierTrail Create(Transform parent, LocalDragonVisit route, float[] waypoints)
        {
            var go = new GameObject("CourierTrail");
            go.transform.SetParent(parent, false);
            var trail = go.AddComponent<CourierTrail>();
            trail.Init(route, waypoints);
            return trail;
        }

        void Init(LocalDragonVisit route, float[] waypoints)
        {
            _waypoints = waypoints;
            _points = new Vector3[waypoints.Length];
            for (int i = 0; i < _points.Length; i++)
            {
                var p = route.Sample(waypoints[i], out _);
                // Clear the tops of the island's stepping stones.
                _points[i] = new Vector3(p.X, .072f, p.Z);
            }
            _outbound = WorldKit.Pal("shallow", "#78E1D2");
            _inbound = WorldKit.Pal("select", "#F2C94C");
            _edge = Color.Lerp(WorldKit.Pal("mat.door", "#6B4429"), Color.black, .3f);

            // A small dark rim keeps the arrows readable on grass and on stone.
            int quads = 2 * (_points.Length - 2 + Sides);
            _vertices = new Vector3[4 * quads];
            _colors = new Color32[_vertices.Length];
            var indices = new int[6 * quads];
            for (int i = 0; i < quads; i++)
            {
                int k = 6 * i, v = 4 * i;
                indices[k] = indices[k + 3] = v;
                indices[k + 1] = v + 1;
                indices[k + 2] = indices[k + 4] = v + 2;
                indices[k + 5] = v + 3;
            }
            _mesh = new Mesh { name = "Courier route" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.triangles = indices;
            _material = WorldKit.TransparentMaterial(Color.white);
            _material.name = "Courier route";
            _material.renderQueue = 3001;
            OrganicIslandMesh.Attach(gameObject, _mesh, _material);
        }

        internal void Draw(float elapsed, bool returning, bool sprinting)
        {
            _cursor = 0;
            int last = _points.Length - 1;
            var tint = returning ? _inbound : _outbound;
            float clock = Time.time;
            for (int i = 1; i < last; i++)
            {
                float at = returning ? _waypoints[last] - _waypoints[i] : _waypoints[i];
                float ahead = (at - elapsed) * LocalDragonVisit.Speed;
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((ahead + .48f) / .68f));
                float wave = .5f + .5f * Mathf.Cos(2.4f * ahead - 3f * clock);
                var forward = (_points[returning ? i - 1 : i + 1] - _points[i]).normalized;
                var color = Color.Lerp(tint, Color.white, sprinting ? .75f : .16f + .34f * wave);
                float size = (sprinting ? .25f : .17f + .04f * wave) * fade;
                Arrow(_points[i], forward, size * 1.35f, _edge, .75f * fade);
                Arrow(_points[i], forward, size, color, fade);
            }
            var goal = _points[returning ? 0 : last];
            float radius = .69f + .04f * Mathf.Sin(4f * clock);
            Ring(goal, radius, .096f, _edge, .67f);
            Ring(goal, radius, .054f, Color.Lerp(tint, Color.white, .24f), .97f);
            _mesh.vertices = _vertices;
            _mesh.colors32 = _colors;
            _mesh.RecalculateBounds();
        }

        void Arrow(Vector3 p, Vector3 forward, float size, Color color, float alpha)
        {
            var side = Vector3.Cross(Vector3.up, forward) * size;
            var back = p - forward * (.74f * size);
            Quad(p + forward * size, back + side, p - forward * (.06f * size), back - side, color, alpha);
        }

        void Ring(Vector3 p, float radius, float halfWidth, Color color, float alpha)
        {
            float inner = radius - halfWidth, outer = radius + halfWidth;
            for (int i = 0; i < Sides; i++)
                Quad(p + Circle[i] * inner, p + Circle[i] * outer,
                    p + Circle[i + 1] * outer, p + Circle[i + 1] * inner, color, alpha);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, float alpha)
        {
            // Sprites/Default does not convert mesh vertex colors in Linear.
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
            color.a = alpha;
            int i = _cursor;
            _vertices[i] = a;
            _vertices[i + 1] = b;
            _vertices[i + 2] = c;
            _vertices[i + 3] = d;
            _colors[i] = _colors[i + 1] = _colors[i + 2] = _colors[i + 3] = color;
            _cursor += 4;
        }

        internal void Remove()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
        }
    }
}
#endif
