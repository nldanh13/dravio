using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>
    /// Sóng vỗ bờ: ba vệt bọt trắng hình vuông quanh bãi cát, lần lượt loang ra ngoài rồi mờ dần (chu kỳ 6 s, lệch 2 s).
    /// Ban đêm bọt dịu đi theo mức đêm. Giảm chuyển động thì chỉ còn một vệt đứng yên sát bờ.
    /// </summary>
    public sealed class ShoreWaves : MonoBehaviour
    {
        const int Layers = 3;
        const float Period = 6f, Spread = 7f;

        readonly Transform[] _rings = new Transform[Layers];
        readonly Material[] _mats = new Material[Layers];
        float _shore;
        Color _foam;

        public static ShoreWaves Create(Transform parent, Vector3 center, float shore)
        {
            var go = new GameObject("ShoreWaves");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            var w = go.AddComponent<ShoreWaves>();
            w._shore = shore;
            w._foam = WorldKit.Pal("foam", "#F4FBFF");
            for (int i = 0; i < Layers; i++)
            {
                var q = WorldKit.Flat("Foam" + i, go.transform, Vector3.up * (0.002f * i), shore, w._foam, Texture());
                w._rings[i] = q.transform;
                w._mats[i] = q.GetComponent<Renderer>().sharedMaterial;
            }
            w.Update();
            return w;
        }

        static Texture2D _tex;

        /// <summary>Viền vuông mảnh mềm ở sát mép ảnh (bọt sóng); trong lòng trong suốt.</summary>
        static Texture2D Texture()
        {
            if (_tex != null) return _tex;
            const int n = 512;
            _tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "dravio_foam", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                float e = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                float a = Mathf.Clamp01(1f - Mathf.Abs(e - 0.006f) / 0.006f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
            _tex.SetPixels32(px);
            _tex.Apply();
            return _tex;
        }

        void Update()
        {
            float night = Mathf.Clamp01(NightBorder.Level);
            float strength = 1f - 0.55f * night;
            for (int i = 0; i < Layers; i++)
            {
                float k;
                if (DisplaySettings.ReducedMotion) k = i == 0 ? 0.15f : -1f;
                else k = Mathf.Repeat(Time.time / Period + i / (float)Layers, 1f);
                bool on = k >= 0;
                _rings[i].gameObject.SetActive(on);
                if (!on) continue;
                float size = _shore + 0.6f + k * Spread;
                _rings[i].localScale = new Vector3(size, size, 1f);
                // Hiện nhanh ở bờ, mờ dần khi loang ra.
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, k * 6f)) * (1f - k) * 0.75f * strength;
                _mats[i].color = new Color(_foam.r, _foam.g, _foam.b, a);
            }
        }
    }
}
