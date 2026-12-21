using UnityEngine;

namespace Dravio.UI.World
{
    // One bounded, camera-relative volume of windblown crystals. Use a local
    // seed so rendering never consumes gameplay or island-generation randoms.
    internal sealed class CoreSnow
    {
        const int Count = 108;
        readonly Vector4[] _seeds = new Vector4[Count];
        readonly Vector3[] _points = new Vector3[Count * 4];
        readonly int[] _indices = new int[Count * 6];
        int _visible;
        public readonly Mesh Mesh = new Mesh { name = "Core snow (owned)" };

        public CoreSnow()
        {
            var random = new System.Random(12071);
            float Next() => (float)random.NextDouble();
            var colors = new Color32[_points.Length];
            for (int i = 0; i < Count; i++)
            {
                _seeds[i] = new Vector4(Next(), Next(), Next(), Next());
                int v = i * 4, j = i * 6;
                colors[v] = colors[v + 2] = new Color32(205, 240, 255, 155);
                colors[v + 1] = new Color32(255, 255, 255, 245);
                colors[v + 3] = new Color32(177, 228, 255, 12);
                _indices[j] = v; _indices[j + 1] = v + 1; _indices[j + 2] = v + 2;
                _indices[j + 3] = v; _indices[j + 4] = v + 2; _indices[j + 5] = v + 3;
            }
            Mesh.MarkDynamic();
            Mesh.vertices = _points;
            Mesh.colors32 = colors;
        }

        public void Draw(IslandCamera camera, Transform node, float time, bool storm)
        {
            int count = storm ? Count : Count / 4;
            float half = camera.Distance * Mathf.Tan(.5f * IslandCamera.FieldOfView * Mathf.Deg2Rad);
            float aspect = camera.Cam.aspect;
            node.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
            for (int i = 0; i < count; i++)
            {
                var s = _seeds[i];
                float t = time * (.10f + s.w * .13f);
                float depth = .69f + s.z * .29f;
                float x = Mathf.Repeat(s.x + (storm ? .78f : .21f) * t / aspect, 1f) - .5f;
                float y = Mathf.Repeat(s.y - t, 1f) - .5f;
                var p = new Vector3(x * aspect, y, 0) * (half * depth * 2.1f) + Vector3.forward * (camera.Distance * depth);
                float r = half * (.003f + s.z * .003f);
                var drift = new Vector3(storm ? .85f : .24f, -1, 0) * r;
                var cross = new Vector3(-drift.y, drift.x, 0);
                int v = i * 4;
                _points[v] = p - cross;
                _points[v + 1] = p + drift;
                _points[v + 2] = p + cross;
                _points[v + 3] = p - drift * (storm ? 4f : 1.5f);
            }
            Mesh.vertices = _points;
            if (count != _visible)
            {
                Mesh.SetTriangles(_indices, 0, count * 6, 0, false);
                _visible = count;
            }
            Mesh.bounds = new Bounds(Vector3.forward * (camera.Distance * .83f),
                new Vector3(half * aspect * 2.3f, half * 2.3f, camera.Distance * .4f));
        }
    }
}
