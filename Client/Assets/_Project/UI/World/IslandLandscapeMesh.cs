#if UNITY_EDITOR
using Dravio.Domain.Presenters;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    // One static garden and a single tiny moving mesh share the land material.
    // No colliders, picking, independent actor updates or per-plant objects.
    public sealed class IslandLandscapeMesh : MonoBehaviour
    {
        LocalIslandLandscape _last;
        string _skin;
        Mesh _mesh, _icons;
        MeshFilter _filter, _iconFilter;
        MeshRenderer _detail, _overview;
        IslandWorld _world;
        MeshRenderer _flight;
        Mesh _wings;
        Vector3[] _vertices;
        const int VerticesPerButterfly = 12;

        public static IslandLandscapeMesh Create(IslandWorld world)
        {
            var go = new GameObject("LocalGarden");
            go.transform.SetParent(world.transform, false);
            var land = world.GetComponentInChildren<OrganicIslandMesh>(true);
            var view = go.AddComponent<IslandLandscapeMesh>();
            view._detail = OrganicIslandMesh.Attach(go, null, land.LandMaterial);
            IslandAtmosphere.Caster(view._detail, true);
            var icons = new GameObject("GardenIcons");
            icons.transform.SetParent(go.transform, false);
            view._overview = OrganicIslandMesh.Attach(icons, null, land.TreeMaterial);
            view._overview.enabled = false;
            view._iconFilter = icons.GetComponent<MeshFilter>();
            view._filter = go.GetComponent<MeshFilter>();
            view._world = world;
            return view;
        }

        public void Refresh(LocalIslandLandscape plan)
        {
            ApplyDetailLevel();
            if (_skin == Skin.Id && plan == _last) return;
            bool rebuild = _skin != Skin.Id || !plan.SameLayout(_last);
            _last = plan;
            _skin = Skin.Id;
            if (!rebuild) return;
            var prior = _mesh;
            _mesh = OrganicIslandMesh.ColoredMesh(plan.BuildMesh(), Palette, "Local garden (owned)");
            _filter.sharedMesh = _mesh;
            if (prior != null) Destroy(prior);
            if (_icons != null) Destroy(_icons);
            _icons = TreeIconMesh.Build(plan.Plants);
            _iconFilter.sharedMesh = _icons;
            PrepareFlight();
        }

        static Color Palette(string key)
        {
            if (key == "slate") return MeshKit.Building("paving", Color.white, Color.white);
            if (key == "sandstone") return WorldKit.Pal("sand", "#E6D29E");
            if (key == "turf" || key == "turfSun")
                return Color.Lerp(WorldKit.Pal("lawn", "#98CB58"), MeshKit.Nature("leaf2"),
                    key == "turf" ? .47f : .33f);
            if (key == "pollen") return MeshKit.Nature("flower2");
            if (key == "daisy") return Color.Lerp(Color.white, MeshKit.Nature("flower"), .15f);
            return MeshKit.Nature(key);
        }

        void PrepareFlight()
        {
            int count = Mathf.Min(3, _last.Meadows.Count);
            if (count == 0)
            {
                if (_flight != null) _flight.enabled = false;
                return;
            }
            if (_flight == null)
            {
                var go = new GameObject("MeadowButterflies");
                go.transform.SetParent(transform, false);
                _wings = new Mesh { name = "Meadow wings (owned)" };
                _wings.MarkDynamic();
                _flight = OrganicIslandMesh.Attach(go, _wings, GetComponent<MeshRenderer>().sharedMaterial);
            }
            _flight.enabled = false;
            _wings.Clear();
            _vertices = new Vector3[count * VerticesPerButterfly];
            var colors = new Color[_vertices.Length];
            var indices = new int[_vertices.Length];
            for (int i = 0; i < count; i++)
            {
                Color tint = Palette(i == 0 ? "flower2" : i == 1 ? "flower" : "daisy");
                for (int j = 0; j < VerticesPerButterfly; j++)
                {
                    int k = i * VerticesPerButterfly + j;
                    indices[k] = k;
                    colors[k] = j % 3 == 0 ? MeshKit.Nature("trunk") : tint;
                }
            }
            _wings.vertices = _vertices;
            _wings.colors = colors;
            _wings.triangles = indices;
        }

        void ApplyDetailLevel()
        {
            bool far = _world.Camera != null && _world.Camera.Overview;
            if (_overview.enabled == far) return;
            _overview.enabled = far;
            _detail.enabled = !far;
            if (far && _flight != null) _flight.enabled = false;
        }

        void LateUpdate()
        {
            ApplyDetailLevel();
            if (_flight == null || _overview.enabled) return;
            _flight.enabled = _last.Meadows.Count > 0 && !DisplaySettings.ReducedMotion &&
                !_world.WorkPreviewActive && !_world.CourierActive;
            if (!_flight.enabled) return;

            // Both the looping flight and the folding wings stay inside each
            // reserved 2x2 clearing. Only 36 vertices at most change per frame.
            for (int i = 0; i < _vertices.Length / VerticesPerButterfly; i++)
            {
                var p = _last.Meadows[i];
                float t = Time.time * (1.16f + i * .13f) + i * 2.4f;
                var body = new Vector3(p.X + .49f * Mathf.Cos(t), .65f + .18f * Mathf.Sin(3 * t),
                    p.Z + .36f * Mathf.Sin(2 * t));
                var forward = new Vector3(-.49f * Mathf.Sin(t), 0, .72f * Mathf.Cos(2 * t)).normalized;
                var right = Vector3.Cross(Vector3.up, forward);
                float flap = .55f + .52f * Mathf.Sin(16 * t);
                int k = i * VerticesPerButterfly;
                for (int side = -1; side <= 1; side += 2)
                {
                    var span = right * (side * Mathf.Cos(flap)) + Vector3.up * Mathf.Sin(flap);
                    var top = body + span * .24f + forward * .17f;
                    var tip = body + span * .21f;
                    var tail = body + span * .15f - forward * .14f;
                    _vertices[k++] = body;
                    _vertices[k++] = side > 0 ? top : tip;
                    _vertices[k++] = side > 0 ? tip : top;
                    _vertices[k++] = body;
                    _vertices[k++] = side > 0 ? tip : tail;
                    _vertices[k++] = side > 0 ? tail : tip;
                }
            }
            _wings.vertices = _vertices;
            _wings.RecalculateNormals();
            _wings.RecalculateBounds();
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_icons != null) Destroy(_icons);
            if (_wings != null) Destroy(_wings);
        }
    }
}
#endif
