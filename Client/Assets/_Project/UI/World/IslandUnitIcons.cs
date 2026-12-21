using System.Collections.Generic;
using Dravio.Domain.ViewModels;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dravio.UI.World
{
    // One unlit, non-interactive mesh for the whole moving roster. Geometry and
    // colours are reused until a badge changes. A moving unit only updates positions.
    internal sealed class IslandUnitIcons : MonoBehaviour
    {
        enum Glyph { Dragon, Hammer, Crown }

        struct Marker
        {
            public Vector3 Center;
            public Color32 Tint;
            public Glyph Glyph;
            public bool Selected;
            public DragonBadge Badge;
            public int End;
        }

        static readonly Color32 Ink = new Color32(28, 41, 53, 255);
        static readonly Color32 Gold = new Color32(255, 211, 87, 255);
        static readonly Color32 Clay = new Color32(255, 159, 103, 255);
        static readonly Color32 Ready = new Color32(112, 240, 171, 255);
        static readonly Color32 Alert = new Color32(255, 104, 91, 255);
        static readonly Color32 Paper = new Color32(255, 251, 224, 255);
        // Unit circle in the camera plane. The octagonal rim remains legible
        // when there are only a few screen pixels per tile.
        static readonly Vector2[] Rim =
        {
            new Vector2(-.41f,1), new Vector2(.41f,1), new Vector2(1,.41f), new Vector2(1,-.41f),
            new Vector2(.41f,-1), new Vector2(-.41f,-1), new Vector2(-1,-.41f), new Vector2(-1,.41f),
        };

        readonly List<Marker> _units = new List<Marker>(48);
        readonly List<Vector2> _offsets = new List<Vector2>(2048);
        readonly List<Vector3> _positions = new List<Vector3>(2048);
        readonly List<Color32> _colors = new List<Color32>(2048);
        readonly List<int> _indices = new List<int>(4608);
        IslandWorld _world;
        MeshRenderer _renderer;
        Mesh _mesh;
        Material _material;
        bool _styleChanged, _moved;
        Vector3 _eye;
        public int Count { get; private set; }

        public static IslandUnitIcons Create(IslandWorld world)
        {
            var go = new GameObject("UnitIcons");
            go.transform.SetParent(world.transform, false);
            var batch = go.AddComponent<IslandUnitIcons>();
            batch._world = world;
            batch._material = OrganicIslandMesh.MaterialFor("DravioOverview");
            // Bring the silhouettes in front of tall roofs without changing any
            // scene layers, colliders or the camera used for picking.
            batch._material.SetInt("_ZTest", (int)CompareFunction.Always);
            batch._material.renderQueue = 3020;
            batch._mesh = new Mesh { name = "Island unit markers" };
            batch._mesh.MarkDynamic();
            batch._renderer = OrganicIslandMesh.Attach(go, batch._mesh, batch._material);
            return batch;
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
        }

        internal void Leader(Vector3 at) => Add(at, Glyph.Crown, Gold);
        internal void Builder(Vector3 at) => Add(at, Glyph.Hammer, Clay);
        internal void Dragon(WorldDragon dragon) => Add(dragon.Middle, Glyph.Dragon,
            dragon.IconColor, dragon.Selected, dragon.Badge);

        void Add(Vector3 center, Glyph glyph, Color32 tint, bool selected = false, DragonBadge badge = DragonBadge.None)
        {
            if (Count == _units.Count) { _units.Add(default); _styleChanged = true; }
            var old = _units[Count];
            if (old.Glyph != glyph || old.Selected != selected || old.Badge != badge ||
                old.Tint.r != tint.r || old.Tint.g != tint.g || old.Tint.b != tint.b)
                _styleChanged = true;
            if (old.Center != center) _moved = true;
            _units[Count++] = new Marker
            {
                Center = center, Glyph = glyph, Tint = tint, Selected = selected, Badge = badge, End = old.End,
            };
        }

        void LateUpdate() => Refresh();

        internal void Refresh()
        {
            if (_world == null || _world.Camera == null) return;
            var cameraTransform = _world.Camera.transform;
            int prior = Count;
            Count = 0;
            _world.CollectIcons(this);
            _styleChanged |= prior != Count;
            _moved |= _eye != cameraTransform.position;
            if (!_styleChanged && !_moved) return;

            _renderer.enabled = Count != 0;
            if (_styleChanged)
            {
                _mesh.Clear();
                _positions.Clear();
                _colors.Clear();
                _offsets.Clear();
                _indices.Clear();
                for (int i = 0; i < Count; i++)
                {
                    var marker = _units[i];
                    Stamp(marker);
                    marker.End = _offsets.Count;
                    _units[i] = marker;
                }
            }
            // The island uses fixed pitch, yaw and FOV. Scale with depth to
            // keep a 14 dp marker at both edges of the perspective view.
            _eye = cameraTransform.position;
            float radius = 14f / 432f * Mathf.Tan(IslandCamera.FieldOfView * .5f * Mathf.Deg2Rad);
            var local = transform.worldToLocalMatrix;
            var right = local.MultiplyVector(cameraTransform.right) * radius;
            var up = local.MultiplyVector(cameraTransform.up) * radius;
            var forward = cameraTransform.forward;
            int vertex = 0;
            for (int i = 0; i < Count; i++)
            {
                var marker = _units[i];
                var center = local.MultiplyPoint3x4(marker.Center);
                float depth = Vector3.Dot(marker.Center - _eye, forward);
                for (; vertex < marker.End; vertex++)
                {
                    Vector2 p = _offsets[vertex];
                    _positions[vertex] = center + depth * (right * p.x + up * p.y);
                }
            }
            if (Count > 0)
            {
                _mesh.SetVertices(_positions);
                if (_styleChanged)
                {
                    _mesh.SetColors(_colors);
                    _mesh.SetTriangles(_indices, 0, false);
                }
                _mesh.RecalculateBounds();
            }
            _styleChanged = _moved = false;
        }

        // All faces are convex, drawn in painter order by the same submesh.
        void Point(Vector2 at, Color32 color)
        {
            _offsets.Add(at);
            _positions.Add(default);
            _colors.Add(color);
        }

        void Face(int a, int b, int c)
        {
            _indices.Add(a); _indices.Add(b); _indices.Add(c);
        }

        void Disk(Vector2 origin, float radius, Color32 color)
        {
            int first = _positions.Count;
            foreach (var p in Rim) Point(origin + p * radius, color);
            for (int i = 2; i < Rim.Length; i++) Face(first, first + i - 1, first + i);
        }

        void Tri(Vector2 a, Vector2 b, Vector2 c, Color32 color)
        {
            int v = _positions.Count;
            Point(a, color); Point(b, color); Point(c, color);
            Face(v, v + 1, v + 2);
        }

        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
        {
            int v = _positions.Count;
            Point(a, color); Point(b, color); Point(c, color); Point(d, color);
            Face(v, v + 1, v + 2); Face(v, v + 2, v + 3);
        }

        void Stamp(Marker m)
        {
            if (m.Selected) Disk(Vector2.zero, 1.27f, Gold);
            Disk(Vector2.zero, 1, Ink);
            if (m.Glyph == Glyph.Dragon)
            {
                // Element-coloured rim, two swept wings and tapered head.
                Disk(Vector2.zero, .85f, Color.Lerp(m.Tint, Ink, .28f));
                Tri(new Vector2(-.77f,.38f), new Vector2(-.11f,.14f), new Vector2(-.34f,-.22f), Paper);
                Tri(new Vector2(.77f,.38f), new Vector2(.11f,.14f), new Vector2(.34f,-.22f), Paper);
                Quad(new Vector2(0,.52f), new Vector2(.24f,.06f), new Vector2(0,-.65f), new Vector2(-.24f,.06f), Paper);
            }
            else if (m.Glyph == Glyph.Crown)
            {
                Tri(new Vector2(-.74f,.36f), new Vector2(0,-.21f), new Vector2(-.53f,-.38f), Gold);
                Tri(new Vector2(.74f,.36f), new Vector2(0,-.21f), new Vector2(.53f,-.38f), Gold);
                Tri(new Vector2(0,.67f), new Vector2(.48f,-.29f), new Vector2(-.48f,-.29f), Gold);
                Quad(new Vector2(-.55f,-.21f), new Vector2(.55f,-.21f), new Vector2(.49f,-.49f), new Vector2(-.49f,-.49f), Gold);
            }
            else
            {
                Quad(new Vector2(-.61f,-.44f), new Vector2(-.40f,-.65f), new Vector2(.37f,.2f), new Vector2(.19f,.37f), Clay);
                Quad(new Vector2(-.24f,.47f), new Vector2(.05f,.76f), new Vector2(.76f,.05f), new Vector2(.47f,-.24f), Paper);
            }
            if (m.Badge == DragonBadge.None) return;
            var tip = new Vector2(.76f, .76f);
            Disk(tip, .43f, Ink);
            Disk(tip, .29f, m.Badge == DragonBadge.Done || m.Badge == DragonBadge.Evolving ? Ready : Alert);
        }
    }
}
