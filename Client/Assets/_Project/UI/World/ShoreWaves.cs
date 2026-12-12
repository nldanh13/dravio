using Dravio.Core.Procedural;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>One static UV strip follows the organic shoreline. Only phase
    /// and night opacity change; reduced motion freezes the phase.</summary>
    public sealed class ShoreWaves : MonoBehaviour
    {
        Mesh _mesh;
        Material _material;
        Color _foam;

        public static ShoreWaves Create(Transform parent, IslandVisualGeometry geometry)
        {
            var go = new GameObject("ShoreWaves");
            go.transform.SetParent(parent, false);
            var waves = go.AddComponent<ShoreWaves>();
            int n = IslandVisualGeometry.Segments;
            var vertices = new Vector3[(n + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var indices = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                int j = i % n, k = i * 2;
                var a = geometry.Offshore(j, .08f, IslandVisualGeometry.FoamY);
                var b = geometry.Offshore(j, 2.6f, IslandVisualGeometry.FoamY);
                vertices[k] = new Vector3(a.X, a.Y, a.Z);
                vertices[k + 1] = new Vector3(b.X, b.Y, b.Z);
                uv[k] = new Vector2(i / (float)n, 0);
                uv[k + 1] = new Vector2(i / (float)n, 1);
                if (i == n) continue;
                int t = i * 6;
                indices[t] = k; indices[t + 1] = k + 1; indices[t + 2] = k + 3;
                indices[t + 3] = k; indices[t + 4] = k + 3; indices[t + 5] = k + 2;
            }
            waves._mesh = new Mesh { name = "Organic shore foam" };
            waves._mesh.vertices = vertices; waves._mesh.uv = uv; waves._mesh.triangles = indices;
            waves._mesh.RecalculateBounds();
            waves._material = OrganicIslandMesh.MaterialFor("DravioShoreFoam");
            waves._foam = WorldKit.Pal("foam", "#F4FBFF");
            OrganicIslandMesh.Attach(go, waves._mesh, waves._material);
            waves.Update();
            return waves;
        }
        void Update()
        {
            if (_material == null) return;
            float phase = DisplaySettings.ReducedMotion ? .2f : Mathf.Repeat(Time.time / 6f, 1f);
            _material.SetFloat("_Phase", phase);
            _material.color = new Color(_foam.r, _foam.g, _foam.b, 1f - .55f * Mathf.Clamp01(NightBorder.Level));
        }
        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
        }
    }
}
