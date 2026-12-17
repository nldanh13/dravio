#if UNITY_EDITOR
using Dravio.Domain.Presenters;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    // One owned mesh sharing the island's vertex-colour material. No colliders,
    // picking, independent actor updates or per-plant objects.
    public sealed class IslandLandscapeMesh : MonoBehaviour
    {
        LocalIslandLandscape _last;
        string _skin;
        Mesh _mesh;
        MeshFilter _filter;

        public static IslandLandscapeMesh Create(IslandWorld world)
        {
            var go = new GameObject("LocalGarden");
            go.transform.SetParent(world.transform, false);
            var land = world.GetComponentInChildren<OrganicIslandMesh>(true);
            IslandAtmosphere.Caster(OrganicIslandMesh.Attach(go, null, land.LandMaterial), true);
            var view = go.AddComponent<IslandLandscapeMesh>();
            view._filter = go.GetComponent<MeshFilter>();
            return view;
        }

        public void Refresh(LocalIslandLandscape plan)
        {
            if (_skin == Skin.Id && plan == _last) return;
            bool rebuild = _skin != Skin.Id || !plan.SameLayout(_last);
            _last = plan;
            _skin = Skin.Id;
            if (!rebuild) return;
            var prior = _mesh;
            _mesh = OrganicIslandMesh.ColoredMesh(plan.BuildMesh(), Palette, "Local garden (owned)");
            _filter.sharedMesh = _mesh;
            if (prior != null) Destroy(prior);
        }

        static Color Palette(string key)
        {
            if (key == "slate") return MeshKit.Building("paving", Color.white, Color.white);
            if (key == "sandstone") return WorldKit.Pal("sand", "#E6D29E");
            return MeshKit.Nature(key);
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
    }
}
#endif
